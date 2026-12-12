param([string]$Preview, [switch]$Tray, [switch]$TestVisibility)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$output = Join-Path ([IO.Path]::GetTempPath()) ("UPPowerTray.Tests." + [Guid]::NewGuid() + ".exe")
$sources = Get-ChildItem -LiteralPath $root -Filter '*.cs' -File | Select-Object -ExpandProperty FullName
try {
    & $compiler /nologo /target:exe /main:Tests "/out:$output" "/win32manifest:$root\app.manifest" /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Xml.dll $sources "$PSScriptRoot\Tests.cs"
    if ($LASTEXITCODE -ne 0) { throw 'Falha na compilação dos testes.' }
    & $output "--preview=$Preview" "--tray=$Tray" "--visibility=$testVisibility"
    if ($LASTEXITCODE -ne 0) { throw 'Falha nos testes.' }
} finally {
    if (Test-Path -LiteralPath $output) { Remove-Item -LiteralPath $output }
}
