# Builds bin\Dashlight.exe with the C# compiler that is already part of Windows. Nothing is downloaded.
$ErrorActionPreference = 'Stop'
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) { throw 'The .NET Framework 4 compiler was not found. It is included with 64-bit Windows 10 and 11.' }
$bin = Join-Path $PSScriptRoot 'bin'
New-Item -ItemType Directory -Force $bin | Out-Null
$options = '/nologo', '/target:winexe', '/platform:x64', '/optimize+', '/warnaserror+', "/out:$bin\Dashlight.exe", "/win32manifest:$PSScriptRoot\src\app.manifest",
  '/r:System.dll', '/r:System.Drawing.dll', '/r:System.Windows.Forms.dll'
$icon = Join-Path $PSScriptRoot 'src\app.ico'
if (Test-Path $icon) { $options += "/win32icon:$icon" }
& $csc $options (Get-ChildItem "$PSScriptRoot\src\*.cs" | ForEach-Object FullName)
if ($LASTEXITCODE -ne 0) { throw 'The build failed. See the messages above.' }
Write-Host "Built $bin\Dashlight.exe"
