# 把本机 MySQL parkmanage 的全部数据导出为 SQL Server 2008 R2 可执行的 INSERT 脚本（002-data.sql）。
# 只读本机 MySQL，不连接云端，不改任何数据。Windows PowerShell 5.1 与 PowerShell 7 均可运行。
# 依赖：先构建管理 API，使 ParkPay.Admin.Api/Site/bin 中有 MySqlConnector.dll。
#   dotnet build ParkPay.Admin.Api/ParkPay.Admin.Api.csproj
# 输出文件含密码哈希和加密连接串，默认写到 %LOCALAPPDATA%\ParkPay，不要放进仓库或发给他人。
param(
    [string]$OutFile = (Join-Path $env:LOCALAPPDATA 'ParkPay\parkmanage-002-data.sql')
)
$ErrorActionPreference = 'Stop'
$bin = (Resolve-Path (Join-Path $PSScriptRoot '..\..\Site\bin')).Path
if (!(Test-Path (Join-Path $bin 'MySqlConnector.dll'))) {
    throw "找不到 $bin\MySqlConnector.dll，请先构建管理 API。"
}
# MySqlConnector 依赖的 System.Memory 等按文件名从 bin 解析，避免版本绑定失败。
$resolver = [ResolveEventHandler] {
    param($sender, $e)
    $file = Join-Path $bin ((New-Object System.Reflection.AssemblyName($e.Name)).Name + '.dll')
    if (Test-Path $file) { return [System.Reflection.Assembly]::LoadFrom($file) }
    return $null
}
[AppDomain]::CurrentDomain.add_AssemblyResolve($resolver)
[void][System.Reflection.Assembly]::LoadFrom((Join-Path $bin 'MySqlConnector.dll'))

# 依外键顺序导出。PP_Lot 先于 PP_Account（负责人账号引用 LotCode）。
$tables = 'PP_Channel', 'PP_Lot', 'PP_Account', 'PP_LotDomain', 'PP_LotGrant', 'PP_Merchant', 'PP_PayRoute',
    'PP_PayOrder', 'PP_Payment', 'PP_Callback', 'PP_Refund', 'PP_InvoiceProfile', 'PP_Invoice',
    'PP_AdSlot', 'PP_AdDaily', 'PP_Audit'

function ConvertTo-SqlLiteral($value) {
    if ($null -eq $value -or $value -is [System.DBNull]) { return 'NULL' }
    if ($value -is [bool]) { return $(if ($value) { '1' } else { '0' }) }
    if ($value -is [datetime]) { return "'" + $value.ToString('yyyy-MM-ddTHH:mm:ss.fff', [Globalization.CultureInfo]::InvariantCulture) + "'" }
    if ($value -is [byte] -or $value -is [sbyte] -or $value -is [int16] -or $value -is [uint16] -or $value -is [int32] -or
        $value -is [uint32] -or $value -is [int64] -or $value -is [uint64] -or $value -is [decimal] -or $value -is [double] -or $value -is [single]) {
        return ([IFormattable]$value).ToString($null, [Globalization.CultureInfo]::InvariantCulture)
    }
    if ($value -is [byte[]]) { throw '不支持二进制列' }
    return "N'" + ([string]$value).Replace("'", "''") + "'"
}

$secure = Read-Host '请输入本机 MySQL parkmanage 连接串（输入时不显示）' -AsSecureString
$connectionString = (New-Object System.Net.NetworkCredential('', $secure)).Password
if (!$connectionString) { throw '未输入连接串' }
$connection = New-Object MySqlConnector.MySqlConnection($connectionString)
$connection.Open()
try {
    if ($connection.Database -ne 'parkmanage') { throw "连接的库是 $($connection.Database)，应为 parkmanage。" }
    # 本机库里如有脚本未覆盖的表，提示后中止，避免漏迁。
    $command = $connection.CreateCommand()
    $command.CommandText = "SELECT TABLE_NAME FROM information_schema.TABLES WHERE TABLE_SCHEMA=DATABASE() AND TABLE_TYPE='BASE TABLE'"
    $reader = $command.ExecuteReader()
    $existing = @(); while ($reader.Read()) { $existing += $reader.GetString(0) }; $reader.Close()
    $extra = @($existing | Where-Object { $tables -notcontains $_ })
    $missing = @($tables | Where-Object { $existing -notcontains $_ })
    if ($extra.Count) { throw "本机库有未纳入迁移的表：$($extra -join ', ')" }
    if ($missing.Count) { throw "本机库缺少表：$($missing -join ', ')" }

    $lines = New-Object System.Collections.Generic.List[string]
    $lines.Add('-- parkmanage 数据迁移脚本，由 Export-MySqlData.ps1 于 ' + (Get-Date -Format 'yyyy-MM-dd HH:mm') + ' 从本机 MySQL 生成。')
    $lines.Add('-- 先执行 001-schema.sql。本脚本含密码哈希和加密连接串，执行后请删除。')
    $lines.Add('SET NOCOUNT ON;')
    $lines.Add('SET XACT_ABORT ON;')
    $lines.Add('SET DATEFORMAT ymd;')
    $lines.Add('GO')
    $lines.Add("IF DB_NAME() <> N'parkmanage'")
    $lines.Add("BEGIN RAISERROR(N'请在 parkmanage 库中执行本脚本，已中止。', 16, 1); SET NOEXEC ON; END")
    $lines.Add('GO')
    $lines.Add("IF EXISTS (SELECT 1 FROM PP_Lot) OR EXISTS (SELECT 1 FROM PP_Account) OR EXISTS (SELECT 1 FROM PP_Channel)")
    $lines.Add("BEGIN RAISERROR(N'云端 parkmanage 已有数据，本脚本只导入空表，已中止。', 16, 1); SET NOEXEC ON; END")
    $lines.Add('GO')
    $lines.Add('BEGIN TRANSACTION;')
    $counts = @{}
    foreach ($table in $tables) {
        $command.CommandText = "SELECT * FROM ``$table``"
        $reader = $command.ExecuteReader()
        $columns = @(); for ($i = 0; $i -lt $reader.FieldCount; $i++) { $columns += $reader.GetName($i) }
        $prefix = "INSERT INTO $table (" + ($columns -join ',') + ') VALUES ('
        $count = 0
        while ($reader.Read()) {
            $values = @(); for ($i = 0; $i -lt $reader.FieldCount; $i++) { $values += ConvertTo-SqlLiteral $reader.GetValue($i) }
            $lines.Add($prefix + ($values -join ',') + ');')
            $count++
        }
        $reader.Close()
        $counts[$table] = $count
        $lines.Add("-- ${table}：$count 行")
    }
    $lines.Add('COMMIT TRANSACTION;')
    # 执行后核对行数。
    $checks = foreach ($table in $tables) { "SELECT N'$table' AS TableName, COUNT(*) AS ActualRows, $($counts[$table]) AS ExpectedRows FROM $table" }
    $lines.Add(($checks -join "`r`nUNION ALL ") + ';')
    $lines.Add("PRINT N'数据导入完成，请核对上面 ActualRows 与 ExpectedRows 一致。';")
    $lines.Add('GO')
    $lines.Add('SET NOEXEC OFF;')
    $lines.Add('GO')

    New-Item -ItemType Directory -Force (Split-Path $OutFile) | Out-Null
    [IO.File]::WriteAllLines($OutFile, $lines, (New-Object System.Text.UTF8Encoding($true)))
    foreach ($table in $tables) { '{0,-18} {1,6} 行' -f $table, $counts[$table] }
    "已生成：$OutFile"
} finally {
    $connection.Dispose()
    [AppDomain]::CurrentDomain.remove_AssemblyResolve($resolver)
}
