# 本机预览前检查：两个站点工程目录下的 connectionStrings.config 已填写，且运营库指向 parkmanage。
# 只读取配置文件，不连接数据库，不输出连接内容。
$parkRoot = Split-Path (Split-Path $PSScriptRoot)
foreach ($project in 'ParkPay', 'ParkPay.Admin.Api') {
    $file = Join-Path $parkRoot "$project\connectionStrings.config"
    if (!(Test-Path $file)) { throw "缺少 $file，请复制同目录的 connectionStrings.example.config 并填写。" }
    $xml = [xml](Get-Content $file -Raw -Encoding UTF8)
    $entry = @($xml.connectionStrings.add | Where-Object { $_.name -eq 'PARK_MANAGE_DB' })[0]
    if (!$entry -or $entry.connectionString -match '填写') { throw "$file 中 PARK_MANAGE_DB 尚未填写。" }
    $builder = New-Object System.Data.Common.DbConnectionStringBuilder
    $builder.set_ConnectionString($entry.connectionString)
    $catalog = foreach ($key in 'Initial Catalog', 'Database') { if ($builder.ContainsKey($key)) { $builder[$key] } }
    if (@($catalog)[0] -ne 'parkmanage') { throw "$file 中 PARK_MANAGE_DB 必须指向 parkmanage 库。" }
}
