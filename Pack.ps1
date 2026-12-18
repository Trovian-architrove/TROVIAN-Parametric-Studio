param([Parameter(Mandatory=$true)][string]$Dll,[string]$SetupDir="$PSScriptRoot\setup\bin\Release\net8.0")
$ErrorActionPreference='Stop'
$root=Join-Path $PSScriptRoot 'dist'
$out=Join-Path $root 'TrovianStudio-Revit2025'
New-Item -ItemType Directory -Force -Path $out | Out-Null
Copy-Item -Path "$PSScriptRoot\package\*" -Destination $out
Copy-Item -LiteralPath "$PSScriptRoot\LICENSE" -Destination $out
Copy-Item -Path "$PSScriptRoot\examples\*.json" -Destination $out
Copy-Item -LiteralPath $Dll -Destination (Join-Path $out 'TrovianStudio.dll')
Copy-Item -LiteralPath "$SetupDir\TrovianSetup.dll","$SetupDir\TrovianSetup.runtimeconfig.json","$PSScriptRoot\docs\Guide.md","$PSScriptRoot\docs\Preview.png" -Destination $out
(Get-FileHash -LiteralPath $Dll).Hash | Set-Content -Encoding ascii (Join-Path $out 'SHA256.txt')
& "$out\Install.cmd" --test
if ($LASTEXITCODE) {throw 'Installer smoke test failed'}
Compress-Archive -LiteralPath $out -DestinationPath "$root\TrovianStudio-Revit2025-v1.0.1.zip" -Force
