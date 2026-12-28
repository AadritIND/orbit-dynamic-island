$ErrorActionPreference = 'Stop'
Set-Location (Split-Path $PSScriptRoot -Parent)
. .\build.ps1
$process = Start-Process -FilePath .\bin\Orbit.exe -ArgumentList '--verify' -PassThru -WindowStyle Hidden
if (!$process.WaitForExit(30000)) { throw "Window check timed out" }
if ($process.ExitCode) { throw (Get-Content verification-error.txt -Raw) }
Get-Content checks\report.txt
& $compiler /nologo /target:exe /langversion:latest /platform:x64 /codepage:65001 /out:checks\MediaCheck.exe $arguments "/r:$($metadata.FullName)" src\Windows.cs tests\MediaCheck.cs
if ($LASTEXITCODE) { throw "Media check compilation failed" }
& .\checks\MediaCheck.exe
if ($LASTEXITCODE -eq 2) { Write-Warning "Media test skipped" }
elseif ($LASTEXITCODE) { throw "Media check failed" }
