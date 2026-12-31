# Removes Dashlight for the current user. Your settings are kept unless you add -RemoveSettings.
param([switch]$RemoveSettings)
$target = Join-Path $env:LOCALAPPDATA 'Programs\Dashlight'
$exe = Join-Path $target 'Dashlight.exe'
Get-Process Dashlight -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $exe } | ForEach-Object { $_ | Stop-Process -Force; $null = $_.WaitForExit(5000) }
Remove-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' -Name Dashlight -ErrorAction SilentlyContinue
Remove-Item (Join-Path ([Environment]::GetFolderPath('Programs')) 'Dashlight.lnk') -ErrorAction SilentlyContinue
Remove-Item $exe -ErrorAction SilentlyContinue
if ((Test-Path $target) -and -not (Get-ChildItem $target -Force)) { Remove-Item $target }
if ($RemoveSettings) { Remove-Item (Join-Path $env:APPDATA 'Dashlight\settings.ini') -ErrorAction SilentlyContinue }
Write-Host 'Dashlight has been removed.'
