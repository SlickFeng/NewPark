$ErrorActionPreference="Stop"
$root=Split-Path $PSScriptRoot
$services=@()
try {
    . "$root/tests/ParkPay.Admin.Api/LocalManagement.ps1"
    $services+=Start-Process "$env:ProgramFiles\IIS Express\iisexpress.exe" -ArgumentList "/path:""$root\ParkPay""","/port:49838","/systray:false" -WindowStyle Hidden -PassThru
    $services+=Start-Process node -WorkingDirectory $PSScriptRoot -ArgumentList "node_modules/vite/bin/vite.js" -WindowStyle Hidden -PassThru
    $services+=Start-Process "$env:ProgramFiles\IIS Express\iisexpress.exe" -ArgumentList "/path:""$root\ParkPay.Admin.Api""","/port:49837","/systray:false" -WindowStyle Hidden -PassThru
    Start-Sleep -Seconds 3
    if($services.Where({$_.HasExited}).Count){throw "Failed to launch a service"}
    foreach($path in 'Admin','Admin/pay','reports/pay','api/reports/pay'){
        try{$r=Invoke-WebRequest "http://localhost:49838/$path" -UseBasicParsing}catch{if(!$_.Exception.Response){throw};$r=[pscustomobject]@{StatusCode=[int]$_.Exception.Response.StatusCode}}
        Write-Output "Parking $path $($r.StatusCode)"
        if($r.StatusCode -ne 404){throw "Expected parking 404"}
    }
    $r=Invoke-WebRequest "http://localhost:5176/" -UseBasicParsing
    if($r.Content -notmatch 'main.jsx'){throw "Frontend missing"}
    $auth=& "$root/tests/ParkPay.Admin.Api/PreviewLogin.ps1" "http://localhost:5176/api"
    foreach($key in 'pay','card','invoice'){
        $data=Invoke-RestMethod -WebSession $auth "http://localhost:5176/api/reports/$key"
        if($data.Key -ne $key -or $data.Summaries.Count -ne 3 -or $null -eq $data.Rows){throw "Invalid report"}
        Write-Output "Frontend -> API $key OK"
    }
} finally {
    foreach ($process in $services){if(!$process.HasExited){$process.Kill()}}
}

