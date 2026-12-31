# Builds the app and runs its self-test. Exits with 1 if anything fails.
$ErrorActionPreference = 'Stop'
& "$PSScriptRoot\build.ps1"
$result = Join-Path ([IO.Path]::GetTempPath()) 'dashlight-selftest.txt'
Remove-Item $result -ErrorAction SilentlyContinue
$p = Start-Process "$PSScriptRoot\bin\Dashlight.exe" -ArgumentList '--selftest', "`"$result`"" -PassThru
$null = $p.Handle # keeps the exit code available
if (-not $p.WaitForExit(60000)) { Stop-Process -Id $p.Id -Force; Write-Host 'The self-test did not finish within a minute.'; exit 1 }
Get-Content $result
exit $p.ExitCode
