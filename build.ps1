$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$framework = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$x86 = [Environment]::GetFolderPath('ProgramFilesX86')
$vs = "$x86\Microsoft Visual Studio\Installer\vswhere.exe"
$compiler = & $vs -latest -products '*' -find 'MSBuild\Current\Bin\Roslyn\csc.exe' | Select-Object -First 1
$metadata = Get-ChildItem "$x86\Windows Kits\10\UnionMetadata\10.*\Windows.winmd" | Sort-Object FullName -Descending | Select-Object -First 1
if (!(Test-Path "$compiler") -or !$metadata) { throw "Install Visual Studio Build Tools with .NET desktop tools and the Windows 10/11 SDK." }
New-Item -ItemType Directory -Force -Path bin | Out-Null
Add-Type -AssemblyName System.Drawing
$img = [Drawing.Bitmap]::new(128,128)
$g = [Drawing.Graphics]::FromImage($img)
$g.SmoothingMode = 'AntiAlias'
$g.FillEllipse([Drawing.Brushes]::Black,1,1,126,126)
$p = [Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(255,129,76))
foreach ($x in @(21,68)) {
    $g.FillEllipse([Drawing.Brushes]::White,$x,31,39,66)
    $g.FillEllipse([Drawing.Brushes]::Black,($x+14),48,22,34)
    $g.FillEllipse($p,($x+21),51,10,10)
}
$memory = [IO.MemoryStream]::new()
$img.Save($memory,[Drawing.Imaging.ImageFormat]::Png)
$writer = [IO.BinaryWriter]::new([IO.File]::Create("$PSScriptRoot\bin\Orbit.ico"))
$writer.Write([byte[]](0,0,1,0,1,0,128,128,0,0,1,0,32,0))
$writer.Write([int]$memory.Length)
$writer.Write([int]22)
$writer.Write($memory.ToArray())
$writer.Dispose()
$g.Dispose()
$img.Dispose()
$p.Dispose()
$memory.Dispose()
$refs = @("WPF\PresentationFramework","WPF\PresentationCore","WPF\WindowsBase","WPF\UIAutomationTypes","System.Runtime","System.Runtime.InteropServices.WindowsRuntime","System.Runtime.WindowsRuntime","System.Xaml","System.Windows.Forms","System.Drawing","System.Xml","System.Core","System.IO.Compression","System.IO.Compression.FileSystem","System")
$arguments = $refs | ForEach-Object { "/r:$framework\$_.dll" }
& $compiler /nologo /target:winexe /langversion:latest /optimize+ /platform:x64 /codepage:65001 /win32icon:bin\Orbit.ico /win32manifest:app.manifest /out:bin\Orbit.exe $arguments "/r:$($metadata.FullName)" src\*.cs
if ($LASTEXITCODE) { throw "Compilation failed" }
Write-Host "Built $PSScriptRoot\bin\Orbit.exe"
