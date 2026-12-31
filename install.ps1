# Builds Dashlight and installs it for the current user. No administrator rights needed.
#   install.ps1              install or update, start with Windows, and run it now
#   install.ps1 -NoStartup   do not start with Windows
#   install.ps1 -NoLaunch    do not run it now
param([switch]$NoStartup, [switch]$NoLaunch)
$ErrorActionPreference = 'Stop'
$target = Join-Path $env:LOCALAPPDATA 'Programs\Dashlight'
$exe = Join-Path $target 'Dashlight.exe'

& "$PSScriptRoot\build.ps1"

# Close a running copy so its file can be replaced
Get-Process Dashlight -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $exe } | ForEach-Object { $_ | Stop-Process -Force; $null = $_.WaitForExit(5000) }

New-Item -ItemType Directory -Force $target | Out-Null
Copy-Item "$PSScriptRoot\bin\Dashlight.exe" $exe -Force

$link = (New-Object -ComObject WScript.Shell).CreateShortcut((Join-Path ([Environment]::GetFolderPath('Programs')) 'Dashlight.lnk'))
$link.TargetPath = $exe
$link.WorkingDirectory = $target
$link.Description = 'Live RAM, VRAM and CPU dials on your taskbar'
$link.Save()

$run = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
if ($NoStartup) { Remove-ItemProperty $run -Name Dashlight -ErrorAction SilentlyContinue }
else { Set-ItemProperty $run -Name Dashlight -Value "`"$exe`"" }

if (-not $NoLaunch) { explorer.exe $exe }
Write-Host "Installed to $target"
Write-Host 'To customize it, double-click its gauge icon near the clock, or open Dashlight from the Start menu.'
