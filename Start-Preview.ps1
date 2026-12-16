# Windows PowerShell 5.1 或 PowerShell 7。在解决方案根目录运行；验收后保持本机预览服务运行。
# 运营库和车场测试库均为云端 SQL Server 2008 R2。连接串写在 ParkPay、ParkPay.Admin.Api 工程目录下的 connectionStrings.config（不入库），
# 示例见同目录 connectionStrings.example.config：
#   PARK_MANAGE_DB      云端运营库 parkmanage（缴费端、管理 API 都需要）
#   PARK_DB_winplus20   云端车场测试库 winplus20（管理 API；该车场已在运营端录入加密连接时可不写）
# 只读检查，不建表、不改数据、不发起扣款，不连接生产车场。
$ErrorActionPreference = 'Stop'

# 5.1 没有 -SkipHttpErrorCheck：统一返回状态码和正文，不因 4xx/5xx 抛错。
function Invoke-ParkRequest([string]$Url, $Session) {
    $arguments = @{ Uri = $Url; UseBasicParsing = $true; TimeoutSec = 20 }
    if ($Session) { $arguments.WebSession = $Session }
    try {
        $r = Invoke-WebRequest @arguments
        # 按 UTF-8 解码：5.1 对未声明字符集的页面会按 Latin-1 解码，中文无法匹配。
        $text = [Text.Encoding]::UTF8.GetString($r.RawContentStream.ToArray())
        return [pscustomobject]@{ StatusCode = [int]$r.StatusCode; Content = $text }
    } catch {
        $response = $_.Exception.Response
        if (!$response) { throw }
        return [pscustomobject]@{ StatusCode = [int]$response.StatusCode; Content = '' }
    }
}
function Find-ParkMSBuild {
    $vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
    if (Test-Path $vswhere) {
        $found = & $vswhere -latest -products * -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\MSBuild.exe' | Select-Object -First 1
        if ($found) { return $found }
    }
    $found = Get-ChildItem "${env:ProgramFiles(x86)}\Microsoft Visual Studio\2017\*\MSBuild\15.0\Bin\MSBuild.exe" -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($found) { return $found.FullName }
    throw '找不到 Visual Studio 的 MSBuild，请安装 VS2017 或更高版本。'
}
function Test-ParkPort([int]$Port) { [bool](Get-NetTCPConnection -LocalPort $Port -State Listen -ErrorAction SilentlyContinue) }
function Start-ParkPreviewSite([int]$Port, [string]$Project) {
    if (Test-ParkPort $Port) { Write-Output "$Port 已在监听，沿用现有服务"; return }
    $site = Join-Path $PSScriptRoot $Project
    Start-Process "$env:ProgramFiles\IIS Express\iisexpress.exe" -ArgumentList "/path:""$site""", "/port:$Port", '/systray:false' -WindowStyle Hidden
}

Push-Location $PSScriptRoot
try {
    . "$PSScriptRoot/tests/ParkPay.Admin.Api/LocalManagement.ps1"
    # 工程为 VS2017 经典 Web 项目，用 VS2017（或更高）自带的 MSBuild 构建。
    & (Find-ParkMSBuild) ParkPay.sln /restore /p:Configuration=Debug /v:m /nologo
    if ($LASTEXITCODE) { throw '构建 ParkPay.sln 失败' }
    npm --prefix ParkPay.Admin.Web run build
    if ($LASTEXITCODE) { throw '前端构建失败' }
    if (!(Test-ParkPort 5176)) {
        Start-Process node -WorkingDirectory "$PSScriptRoot\ParkPay.Admin.Web" -ArgumentList 'node_modules/vite/bin/vite.js' -WindowStyle Hidden
    }

    Start-ParkPreviewSite 49838 'ParkPay'
    Start-ParkPreviewSite 49837 'ParkPay.Admin.Api'
    Start-Sleep -Seconds 3

    foreach ($check in @(@{ Url = 'http://localhost:49838/'; Text = 'ParkPay' }, @{ Url = 'http://localhost:5176/'; Text = '锦亮机电车场管理系统' })) {
        $page = Invoke-ParkRequest $check.Url
        if ($page.StatusCode -ne 200 -or $page.Content -notmatch $check.Text) { throw "$($check.Url) 返回异常（$($page.StatusCode)）" }
        Write-Output "$($check.Url) OK"
    }
    # 未登记域名必须 404，不得回退到其他车场。
    $unknown = Invoke-ParkRequest 'http://localhost:49838/?host=unregistered.invalid'
    if ($unknown.StatusCode -ne 404) { throw "未登记域名返回 $($unknown.StatusCode)" }
    Write-Output 'Unknown domain 404 OK'

    $auth = & "$PSScriptRoot/tests/ParkPay.Admin.Api/PreviewLogin.ps1" 'http://localhost:5176/api'
    $session = Invoke-RestMethod -WebSession $auth 'http://localhost:5176/api/ops/session' -TimeoutSec 20
    if (!$session.admin) { throw '本机预览运营账号不可用' }
    foreach ($module in 'lots', 'domains', 'accounts', 'grants', 'channels', 'merchants', 'routes', 'orders', 'payments', 'callbacks', 'refunds', 'issuers', 'invoices', 'slots', 'income', 'audit', 'cards') {
        $list = Invoke-RestMethod -WebSession $auth "http://localhost:5176/api/ops/$module" -TimeoutSec 20
        if (!$list.columns -or $null -eq $list.summary.RowCountValue) { throw "$module 响应缺失" }
    }
    Write-Output '17 management modules OK'
    # 同步日志由脚本 009 创建，未执行时只提示。
    try {
        $legacy = Invoke-RestMethod -WebSession $auth 'http://localhost:5176/api/ops/legacy' -TimeoutSec 20
        $orders = Invoke-RestMethod -WebSession $auth 'http://localhost:5176/api/ops/orders?Origin=legacy' -TimeoutSec 20
        Write-Output "Legacy sync OK（同步记录 $($legacy.summary.RowCountValue) 条，旧系统订单 $($orders.summary.RowCountValue) 条）"
    }
    catch { Write-Warning '同步记录不可用：请确认已执行 Database/SqlServer/009-legacy-sync-log.sql' }
    # 商户、开票密钥的加密主密钥：两站须一致。只比较是否相同，不输出内容。
    $secretKeys = foreach ($site in 'ParkPay', 'ParkPay.Admin.Api') {
        $file = Join-Path $PSScriptRoot "$site/connectionStrings.config"
        $entry = if (Test-Path $file) { ([xml](Get-Content $file -Raw -Encoding UTF8)).connectionStrings.add | Where-Object { $_.name -eq 'PARK_SECRET_KEY' } }
        if ($entry) { $entry.connectionString } else { [Environment]::GetEnvironmentVariable('PARK_SECRET_KEY') }
    }
    if (!$secretKeys[0] -or !$secretKeys[1]) { Write-Warning '缴费端或管理 API 未配置 PARK_SECRET_KEY：运营端不能保存商户密钥' }
    elseif ($secretKeys[0] -ne $secretKeys[1]) { throw '缴费端与管理 API 的 PARK_SECRET_KEY 不一致，缴费端将无法解密商户密钥' }
    else { Write-Output 'Secret key OK（两站一致）' }
    $secretKeys = $null
    # 关键词中的通配符必须按字面匹配。
    $literal = Invoke-RestMethod -WebSession $auth 'http://localhost:5176/api/ops/lots?q=%25' -TimeoutSec 20
    if ($literal.summary.RowCountValue -ne 0) { throw 'LIKE 通配符未转义' }
    Write-Output 'Keyword escaping OK'
    # 已绑定域名时，确认缴费端能识别对应车场。
    $domains = Invoke-RestMethod -WebSession $auth 'http://localhost:5176/api/ops/domains?Enabled=1' -TimeoutSec 20
    $bound = $domains.rows | Select-Object -First 1
    if ($bound) {
        $lot = $session.lots | Where-Object LotCode -eq $bound.LotCode
        $page = Invoke-ParkRequest "http://localhost:49838/?host=$($bound.HostName)"
        if ($lot.Enabled -eq 1 -and ($page.StatusCode -ne 200 -or $page.Content -notmatch [regex]::Escape($lot.DisplayName))) { throw "域名 $($bound.HostName) 未识别" }
        Write-Output "Domain $($bound.HostName) -> $($bound.LotCode) OK"
        # 缴费查询只读车场库：不存在的卡号应返回“未查到”，返回 503 表示车场库连接不可用。
        try {
            $quote = Invoke-RestMethod -Method Post -Headers @{ 'X-ParkPay' = 'pay' } -Body @{ card = '987654321098' } -TimeoutSec 30 "http://localhost:49838/pay/query?host=$($bound.HostName)"
            if ($quote.quote.kind) { Write-Output "Pay query $($bound.LotCode) OK" } else { throw '缴费查询返回格式不对' }
        } catch { Write-Warning "缴费查询 $($bound.LotCode) 失败：$($_.Exception.Message)，请检查车场库连接" }
    } else { Write-Output '云端未绑定域名，跳过域名识别检查' }
    # 报表读取车场业务库：缺少车场连接或业务表不同时如实报告，不视为通过。
    foreach ($key in 'pay', 'card', 'invoice') {
        $report = Invoke-ParkRequest "http://localhost:5176/api/reports/$key" $auth
        if ($report.StatusCode -eq 200 -and ($report.Content | ConvertFrom-Json).Key -eq $key) { Write-Output "report $key OK" }
        else { Write-Warning "report $key 返回 $($report.StatusCode)，请检查车场连接和业务表" }
    }
} finally {
    Pop-Location
}
