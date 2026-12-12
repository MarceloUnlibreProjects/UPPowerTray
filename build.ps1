param([switch]$Stage)
$ErrorActionPreference = 'Stop'
$compilerPath = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$outputPath = Join-Path $PSScriptRoot 'UPPowerTray.exe'
if ($Stage) { $outputPath = Join-Path $PSScriptRoot 'UPPowerTray.new.exe' }
$compilerArgs = @('/nologo', '/target:winexe', '/platform:anycpu', '/optimize+', '/utf8output',
    ('/out:' + $outputPath), ('/win32manifest:' + (Join-Path $PSScriptRoot 'app.manifest')),
    '/reference:System.dll', '/reference:System.Drawing.dll', '/reference:System.Windows.Forms.dll',
    '/reference:System.Core.dll', '/reference:System.Xml.dll',
    (Join-Path $PSScriptRoot 'UPPowerTray.cs'), (Join-Path $PSScriptRoot 'PowerPlans.cs'),
    (Join-Path $PSScriptRoot 'TrayIcons.cs'), (Join-Path $PSScriptRoot 'Controls.cs'),
    (Join-Path $PSScriptRoot 'SettingsWindow.cs'), (Join-Path $PSScriptRoot 'TrayVisibility.cs'))
if (Test-Path (Join-Path $PSScriptRoot 'UPPowerTray.ico')) { $compilerArgs += '/win32icon:' + (Join-Path $PSScriptRoot 'UPPowerTray.ico') }
& $compilerPath @compilerArgs
if ($LASTEXITCODE -ne 0) { throw 'Falha na compilação.' }
Write-Output $outputPath
