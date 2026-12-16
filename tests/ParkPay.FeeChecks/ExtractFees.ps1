# 旧部署不入库。默认读取解决方案上级目录的 旧部署，可用 -LegacyRoot 或 PARK_LEGACY_ROOT 指定。
param([string]$LegacyRoot=$(if($env:PARK_LEGACY_ROOT){$env:PARK_LEGACY_ROOT}else{Join-Path $PSScriptRoot '../../../旧部署'}))
$ErrorActionPreference='Stop'
if(!(Test-Path $LegacyRoot)){throw "找不到旧部署目录：$LegacyRoot"}
Set-Location (Resolve-Path $LegacyRoot)
Add-Type -Path 'C:/Program Files/Microsoft Visual Studio/2022/Enterprise/Common7/IDE/CommonExtensions/Microsoft/VBCSharp/LanguageServices/Core/ICSharpCode.Decompiler.dll'
function Read-ParkSource($d,$lib='Controllers'){
$settings=[ICSharpCode.Decompiler.DecompilerSettings]::new([ICSharpCode.Decompiler.CSharp.LanguageVersion]::CSharp5)
$settings.ThrowOnAssemblyResolveErrors=$false
$file=(Resolve-Path "$d/bin/HaiTunDuoDuo.$lib.dll").Path
$decompiler=[ICSharpCode.Decompiler.CSharp.CSharpDecompiler]::new($file,$settings)
$decompiler.DecompileWholeModuleAsString()
}
$dong='东雅轩-微信官方'
$sets=@{};foreach($d in Get-ChildItem . -Directory){$s=Read-ParkSource $d.Name;$set=@(); foreach($m in [regex]::Matches($s,'(?ms)^\t\tpublic (?:static )?decimal getFee\w*\(.*?^\t\t\}')){$set+=$m.Value.Trim()};$sets[$d.Name]=$set; $d.Name;($set |ForEach-Object {[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes($_))).Substring(0,8)}) -join ' '};
$dir=Join-Path $PSScriptRoot 'obj/Reference'
New-Item -ItemType Directory -Force $dir | Out-Null
$names=@{'东雅轩-微信官方'='Dong';'汇美-直付'='Hui';'荔塘-农商行'='Li';'协晟大厦-农行-新'='Xie'}
foreach($k in $names.Keys){
  $e=Read-ParkSource $k Entity
  $ns=$names[$k]
  $code="using System;`nnamespace $ns {`n"
  foreach($t in 'M_Card','M_FEE'){
    $entity=[regex]::Match($e,"(?ms)^(\t*)public class $t\s*\{.*?^\1\}").Value
    if(!$entity){throw "Missing $t"}
    $code+=$entity
  }
  if($sets[$k].Count -ne 5){throw "Unexpected fee method count"}
  # Exclude unused wrapper, freeze the clock for reproducible fee comparisons.
  $methods=($sets[$k][1..4] -join "`n") -creplace 'DateTime\.Now','nows'
  $code+="public class Fees {`n$methods`n}}"
  if($code -match 'https?://|password|AppSecret|SqlConnection|StoredProcedure'){throw "Unexpected content"}
  Set-Content "$dir/$ns.cs" ($code -replace '\r','') -Encoding utf8BOM
}
