$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
$csc = Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (!(Test-Path -LiteralPath $csc)) { throw '64-bit .NET Framework C# compiler not found.' }
& $csc /nologo /target:winexe /platform:x64 /optimize+ /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /out:ReplayNotify.exe ReplayNotify.cs
if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
Write-Host 'Built ReplayNotify.exe. Keep it alongside ReplayNotify.lua.'
