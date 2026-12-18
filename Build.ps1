param([string]$RevitDir="$env:ProgramFiles\Autodesk\Revit 2025")
$ErrorActionPreference='Stop'
if (!(Test-Path -LiteralPath (Join-Path $RevitDir 'RevitAPI.dll'))) {throw 'Provide -RevitDir with the Revit 2025 application folder.'}
Push-Location $PSScriptRoot
try {
    dotnet run -c Release --project tests\Checks.csproj
    if ($LASTEXITCODE) {throw 'Tests failed'}
    dotnet build Studio.csproj -c Release "-p:RevitDir=$RevitDir"
    if ($LASTEXITCODE) {throw 'Build failed'}
    dotnet build setup\TrovianSetup.csproj -c Release
    if ($LASTEXITCODE) {throw "Setup build failed"}
    $path = 'bin\Release\net8.0-windows\TrovianStudio.dll'
    & .\Pack.ps1 -Dll $path
} finally {Pop-Location}

