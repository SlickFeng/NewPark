# 已停用：本脚本依赖本机 MySQL，并会自行创建和删除临时库。本机 MySQL 已不再使用，
# 且项目规定不得直接建表，数据库变更一律交由用户执行脚本。保留仅供参考。
throw 'Operations.ps1 已停用（本机 MySQL 不再使用）。'
# Disposable local MySQL database, isolated IIS Express port.
$ErrorActionPreference='Stop'
$mysql='D:/Program Files/MySQL/MySQL Server 8.0/bin/mysql.exe'
if(!$env:MYSQL_PWD){throw 'Set MYSQL_PWD for local schema tests'}
$name='pp_test_'+[guid]::NewGuid().ToString('N')
$old=$env:PARK_MANAGE_DB
function Invoke-LocalSql([string]$query){
    $query | & $mysql -uroot --host=127.0.0.1 --port=3306 --protocol=TCP --default-character-set=utf8mb4 -N
    if($LASTEXITCODE){throw 'MySQL test failed'}
}
function Test-Write($module,$fields,$expected=200) {
    if(!$fields.op){$fields.op='create'}
    $response=Invoke-WebRequest -WebSession $auth "http://localhost:49839/ops/$module" -Method Post -Headers @{'X-ParkPay'='manage'} -Body $fields -SkipHttpErrorCheck
    if($response.StatusCode -ne $expected){throw "$module $($fields.op) status $($response.StatusCode)"}
    if($expected -eq 200 -and !($response.Content|ConvertFrom-Json).saved){throw "$module not saved"}
    Write-Output "$module $($fields.op) $expected"
}
if(Get-NetTCPConnection -LocalPort 49839 -State Listen -ErrorAction SilentlyContinue){throw 'Test port busy'}
Invoke-LocalSql "CREATE DATABASE $name CHARACTER SET utf8mb4;"
$server=$null
try{
    $schema=(Get-Content "$PSScriptRoot/../../Database/Legacy-MySql/001-parkmanage.sql" -Raw).Replace('NVARCHAR(','VARCHAR(').Replace("N'","'")
    $schema+=[Environment]::NewLine+(Get-Content "$PSScriptRoot/../../Database/Legacy-MySql/003-provider.sql" -Raw)
    $seed=Get-Content "$PSScriptRoot/../../Database/Legacy-MySql/local-preview.sql" -Raw
    $migration=Get-Content "$PSScriptRoot/../../Database/Legacy-MySql/002-lot.sql" -Raw
    $pw=[guid]::NewGuid().ToString('N')
    $salt=[Security.Cryptography.RandomNumberGenerator]::GetBytes(16)
    $key=[Security.Cryptography.Rfc2898DeriveBytes]::Pbkdf2($pw,$salt,1300000,'SHA1',20)
    $hash=[Convert]::ToBase64String($salt)+'.'+[Convert]::ToBase64String($key)
    Invoke-LocalSql "USE $name; $schema $seed $migration UPDATE PP_Account SET PasswordHash='$hash',SessionStamp='test';"
    $env:PARK_MANAGE_DB="Server=127.0.0.1;Database=$name;User ID=root;Password=$env:MYSQL_PWD"
    $site=(Resolve-Path "$PSScriptRoot/../../ParkPay.Admin.Api").Path
    $server=Start-Process "$env:ProgramFiles\IIS Express\iisexpress.exe" -ArgumentList "/path:""$site""","/port:49839","/systray:false" -WindowStyle Hidden -PassThru
    Start-Sleep -Seconds 2
    if($server.HasExited){throw 'Test API unavailable'}
    $base='http://localhost:49839'
    $null=Invoke-RestMethod "$base/auth/login" -Method Post -Body @{user='local-preview';password=$pw} -Headers @{'X-ParkPay'='manage'} -SessionVariable auth
    $lot=@{DatabaseType="mysql";DirectEnabled=1;AdsEnabled=0;CardEnabled=1;ConnectionString="Server=127.0.0.1;Database=winplus;User ID=root;Password=$env:MYSQL_PWD";LotCode='GZ01';DisplayName='广州测试';City='广州市';MonthlyEnabled=1;Enabled=1}
    Test-Write lots $lot
    $lot.op='update';$lot.GraceMinutes=15;$lot.ConnectionString=""
    Test-Write lots $lot
    $probe=@{LotCode='GZ01';DatabaseType='mysql';ConnectionString=''}
    $ok=Invoke-RestMethod "$base/ops/connection" -Method Post -WebSession $auth -Headers @{'X-ParkPay'='manage'} -Body $probe
    if(!$ok.ok){throw 'Stored connection test failed'}
    $read=@{LotCode='GZ01';DatabaseType='mysql';op='read'}
    $result=Invoke-RestMethod "$base/ops/connection" -Method Post -WebSession $auth -Headers @{'X-ParkPay'='manage'} -Body $read
    if($result.connectionString -cne "Server=127.0.0.1;Database=winplus;User ID=root;Password=$env:MYSQL_PWD"){throw 'Connection round-trip failed'}
    $lot.DatabaseType='sqlserver'
    Test-Write lots $lot 400
    foreach($type in 'mysql','sqlserver'){
        $sample=$lot.Clone()
        $sample.DatabaseType=$type
        $sample.LotCode='demo_'+$type
        $sample.op='create'
        $sample.ConnectionString=if($type -eq 'mysql'){'Server=db.example.com;Port=3306;Database=test;User ID=park;Password=example;SslMode=VerifyFull;'}else{'Server=tcp:db.example.com,1433;Database=test;User ID=park;Password=example;Encrypt=True;TrustServerCertificate=False;'}
        Test-Write lots $sample
    }
    $list=Invoke-RestMethod "$base/ops/lots" -WebSession $auth
    if(($list|ConvertTo-Json -Depth 5) -match 'db.example.com|ConnectionCipher|Password='){throw 'Connection disclosed'}
    Test-Write domains @{LotCode='GZ01';HostName='park.example.com';Enabled=1}
    $pass=[guid]::NewGuid().ToString('N')
    Test-Write accounts @{AccountName='reviewer';DisplayName='测试';Enabled=1;LotCode='GZ01';NewPassword=$pass}
    Test-Write grants @{LotCode='winplus';AccountName='reviewer'} 403
    Test-Write channels @{ChannelCode='test';DisplayName='测试渠道'}
    Test-Write merchants @{LotCode='GZ01';MerchantKey='demo';ChannelCode='abc';MerchantNo='001';CredentialRef='PARK_ABC';Enabled=1}
    Test-Write routes @{LotCode='GZ01';Wallet='wechat';MerchantKey='demo'}
    Test-Write routes @{LotCode='GZ01';Wallet='wechat';op='remove'}
    Test-Write issuers @{LotCode='GZ01';SellerName='测试';TaxNo='abc';ProviderCode='nuonuo';CredentialRef='PARK_TAX';Enabled=0}
    Test-Write slots @{LotCode='GZ01';Placement='home';NetworkCode='test';UnitCode='ab';Enabled=0}
    Test-Write income @{LotCode='GZ01';Placement='home';StatDay='2026-11-01';Impressions=25;Clicks=2;Revenue='1.2345'}
    Test-Write income @{LotCode='GZ01';Placement='home';StatDay='2026-11-02';Impressions=1;Clicks=2;Revenue='1'} 400
    Test-Write orders @{} 403
    $log=Invoke-RestMethod -WebSession $auth 'http://localhost:49839/ops/audit'
    if($log.summary.RowCountValue -ne 13){throw 'Audit count mismatch'}
    $income=Invoke-RestMethod -WebSession $auth 'http://localhost:49839/ops/income?lot=GZ01&start=2026-11-01&end=2026-11-01&Placement=home'
    if($income.summary.TotalAmount -ne 1.2345){throw 'Revenue mismatch'}
    $operator=$auth
    $null=Invoke-RestMethod "$base/auth/login" -Method Post -Body @{user='reviewer';password=$pass} -Headers @{'X-ParkPay'='manage'} -SessionVariable auth
    $session=Invoke-RestMethod "$base/ops/session" -WebSession $auth
    if($session.admin -or $session.lots.Count -ne 1 -or $session.lots[0].LotCode -ne 'GZ01'){throw 'Scope mismatch'}
    foreach($path in 'ops/accounts','reports/pay?lot=winplus','ops/orders?lot=winplus'){
        if((Invoke-WebRequest "$base/$path" -WebSession $auth -SkipHttpErrorCheck).StatusCode -ne 403){throw "Scope $path"}
    }
    $report=Invoke-RestMethod "$base/reports/pay?lot=GZ01" -WebSession $auth
    if($report.Lot -ne 'GZ01'){throw 'Encrypted connection failed'}
    Test-Write connection $probe 403
    Test-Write connection $read 403
    Test-Write lots $lot 403
    $manager=$auth
    $auth=$operator
    Test-Write accounts @{op='update';AccountName='reviewer';DisplayName='测试';Enabled=0;LotCode='GZ01'}
    if((Invoke-WebRequest "$base/ops/session" -WebSession $manager -SkipHttpErrorCheck).StatusCode -ne 401){throw 'Session not revoked'}
    Write-Output 'Single-lot login, encryption, cross-lot denial and disable OK'
    Write-Output 'Audit, daily revenue and access checks OK'
}finally{
    if($server -and !$server.HasExited){$server.Kill()}
    $env:PARK_MANAGE_DB=$old
    if($name -match '^pp_test_[a-f0-9]{32}$'){Invoke-LocalSql "DROP DATABASE $name;"}
}


