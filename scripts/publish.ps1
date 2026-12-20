$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$out = Join-Path $root "dist\Wall"
$publish = Join-Path $root "src\Wall\bin\Release\net8.0-windows\win-x64\publish"

Write-Host "Publishing Wall..."
dotnet publish (Join-Path $root "src\Wall\Wall.csproj") -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true `
    -p:DebugType=None -p:DebugSymbols=false

if (Test-Path $out) { Remove-Item $out -Recurse -Force }
New-Item -ItemType Directory -Path $out | Out-Null
Copy-Item (Join-Path $publish "*") $out -Recurse
Copy-Item (Join-Path $root "installer\Install-Wall.ps1") $out
Copy-Item (Join-Path $root "installer\Uninstall-Wall.ps1") $out
Copy-Item (Join-Path $root "installer\Install-Wall.bat") $out
Copy-Item (Join-Path $root "installer\Uninstall-Wall.bat") $out
Copy-Item (Join-Path $root "README.md") $out
Write-Host "Published to $out"
