$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'

if (-not (Test-Path $csc)) {
    throw "C# compiler not found at $csc"
}

$wrapperSrc = Join-Path $root 'src\RelicCoH2Wrapper.cs'
$wrapperOut = Join-Path $root 'build\RelicCoH2_Wrapper.exe'
$patcherSrc = Join-Path $root 'src\CoH2Patcher.cs'
$patcherOut = Join-Path $root 'Release\CoH2Patcher.exe'
$locZip     = Join-Path $root 'assets\localization_ru_2022.zip'

New-Item -ItemType Directory -Force -Path (Join-Path $root 'build'), (Join-Path $root 'Release') | Out-Null

Write-Host '[1/2] Compiling RelicCoH2_Wrapper.exe...'
& $csc /nologo /target:winexe /optimize+ /utf8output `
    /reference:System.Windows.Forms.dll `
    "/out:$wrapperOut" `
    "$wrapperSrc"
if ($LASTEXITCODE -ne 0) { throw "Failed to compile RelicCoH2_Wrapper.exe" }

Write-Host '[2/2] Compiling CoH2Patcher.exe...'
& $csc /nologo /target:winexe /optimize+ /utf8output `
    /reference:System.Windows.Forms.dll `
    /reference:System.Drawing.dll `
    /reference:System.IO.Compression.dll `
    "/resource:$locZip,localization_ru_2022.zip" `
    "/resource:$wrapperOut,RelicCoH2_Wrapper.exe" `
    "/out:$patcherOut" `
    "$patcherSrc"
if ($LASTEXITCODE -ne 0) { throw "Failed to compile CoH2Patcher.exe" }

Write-Host 'Build succeeded:'
Get-Item $wrapperOut, $patcherOut | Select-Object FullName, Length
