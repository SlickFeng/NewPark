param([string]$Base)
$login=Get-Content (Join-Path $env:LOCALAPPDATA 'ParkPay/preview-login.txt')
$null=Invoke-RestMethod "$Base/auth/login" -Method Post -Headers @{'X-ParkPay'='manage'} -Body @{user=$login[0];password=$login[1]} -SessionVariable auth -TimeoutSec 30
$auth
