param([switch]$Browser)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$root = "$env:LOCALAPPDATA\GreenArtBusinessAI"
$file = "$root\test.dpapi"
$password = [Net.NetworkCredential]::new('', (Get-Content $file | ConvertTo-SecureString)).Password
$env:GREENART_TEST_DB = "Host=127.0.0.1;Port=55433;Database=greenart_business_ai_tests;Username=greenart_test;Password=$password;Timeout=3"
$env:ASPNETCORE_ENVIRONMENT = 'Development'
if (!$Browser) {
    dotnet test
    exit $LASTEXITCODE
}
if (netstat -an | Select-String ':5080 .*LISTENING') { throw 'Stop the local API first.' }
$env:ConnectionStrings__Business = $env:GREENART_TEST_DB
$env:Cors__Origins__2 = 'http://127.0.0.1:18081'
$env:TEST_API_URL = 'http://127.0.0.1:5080'
$env:ASPNETCORE_URLS = $env:TEST_API_URL
Set-Location GreenArt.BusinessAI.Api
$dll = 'bin\Debug\net10.0\GreenArt.BusinessAI.Api.dll'
$env:GREENART_TEST_API_DLL=(Resolve-Path $dll).Path
$output = dotnet $dll provision "Browser User"
if ($LASTEXITCODE -or ($output -join '') -notmatch 'credential privately: ([A-F0-9]{64})') {throw 'Test provisioning failed'}
$env:GREENART_BROWSER_KEY = $Matches[1]
$server = Start-Process -WindowStyle Hidden -PassThru -FilePath (Get-Command dotnet).Source -ArgumentList $dll
try {
    Start-Sleep 4
    if ($server.HasExited -or (Invoke-RestMethod "$env:TEST_API_URL/health/ready").status -ne 'Ready') { throw 'Test API failed' }
    Set-Location ..\..
    npm.cmd test
    $code = $LASTEXITCODE
} finally {
    if (!$server.HasExited) { Stop-Process -Id $server.Id }
    Remove-Item Env:GREENART_BROWSER_KEY
}
exit $code
