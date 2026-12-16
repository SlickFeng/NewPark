# 管理 API 报表冒烟测试（Windows PowerShell 5.1 或 7）。需先填写 ParkPay.Admin.Api/connectionStrings.config，并在 VS2017 中生成。
$ErrorActionPreference = "Stop"
. "$PSScriptRoot/LocalManagement.ps1"
$site = (Resolve-Path "$PSScriptRoot\..\..\ParkPay.Admin.Api").Path
$server = Start-Process -FilePath "$env:ProgramFiles\IIS Express\iisexpress.exe" -ArgumentList "/path:""$site""","/port:49837","/systray:false" -WindowStyle Hidden -PassThru
try {
    Start-Sleep -Seconds 2
    if ($server.HasExited) { throw "IIS Express failed to start" }
    $auth=& "$PSScriptRoot/PreviewLogin.ps1" "http://localhost:49837"
    foreach ($case in @(
        @{path="pay";status=200}, @{path="card?page=2";status=200},
        @{path="invoice";status=200}, @{path="card?lot=other";status=403},
        @{path="pay?start=2026-05-01&end=2026-05-31";status=200},
        @{path="pay?page=0";status=400}
    )) {
        $url = "http://localhost:49837/reports/" + $case.path
        try { $result = Invoke-WebRequest -WebSession $auth $url -UseBasicParsing -TimeoutSec 20 }
        catch { if (!$_.Exception.Response) { throw }; $result = [pscustomobject]@{ StatusCode = [int]$_.Exception.Response.StatusCode; Content = '' } }
        if ($result.StatusCode -ne $case.status) { throw "$url returned $($result.StatusCode)" }
        if ($case.status -eq 200 -and !($result.Content | ConvertFrom-Json).Summaries) { throw "Missing report" }
        Write-Output "$($case.path) $($result.StatusCode)"
    }
} finally {
    if (!$server.HasExited) { $server.Kill() }
}


