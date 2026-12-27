# SPDX-License-Identifier: GPL-3.0-only
param([switch]$Preview)

$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
$net = "$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$compiler = Join-Path $net 'csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) {
    throw 'The 64-bit .NET Framework compiler was not found.'
}

$opts = @(
    '/nologo', '/codepage:65001', '/optimize+', '/platform:x64', '/target:winexe',
    "/lib:$net\WPF", '/win32manifest:dpi.manifest',
    '/win32icon:MuseMark.ico', '/resource:MuseMark.ico,Mark',
    '/r:PresentationCore.dll,PresentationFramework.dll,WindowsBase.dll,System.Xaml.dll',
    '/r:System.Management.dll,System.Windows.Forms.dll,System.Drawing.dll',
    '/r:System.IO.Compression.dll,System.IO.Compression.FileSystem.dll'
)
$sources = @(
    'Program.cs', 'View.cs', 'Batch.cs', 'Browser.cs', 'Captions.cs',
    'TileLayout.cs', 'Portrait.cs', 'AvatarPack.cs', 'PackView.cs', 'Accounts.cs'
)
if ($Preview) {
    $opts += '/define:PREVIEW,TEST'
    $sources += 'Check.cs'
    $output = 'Preview.exe'
} else {
    $output = 'MuseDesk.exe'
}

& $compiler @opts "/out:$output" @sources
if ($LASTEXITCODE -ne 0) { throw 'Compilation failed.' }
Write-Output "Built $output"
