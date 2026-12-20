$ErrorActionPreference = "Stop"
$target = Join-Path $env:LOCALAPPDATA "Programs\Wall"
$startMenu = Join-Path $env:APPDATA "Microsoft\Windows\Start Menu\Programs\Wall.lnk"
$desktop = Join-Path ([Environment]::GetFolderPath("Desktop")) "Wall.lnk"

Get-Process Wall -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 400

Remove-Item $startMenu -ErrorAction SilentlyContinue
Remove-Item $desktop -ErrorAction SilentlyContinue
Remove-Item "HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\Wall" -Recurse -ErrorAction SilentlyContinue
$run = Get-Item "HKCU:\Software\Microsoft\Windows\CurrentVersion\Run" -ErrorAction SilentlyContinue
if ($run -and $run.GetValue("Wall")) { Remove-ItemProperty "HKCU:\Software\Microsoft\Windows\CurrentVersion\Run" -Name "Wall" }

if (Test-Path $target) {
    Remove-Item $target -Recurse -Force
}

Write-Host "Wall uninstalled. Cached images in LocalAppData\Wall and Pictures\Wall were left in place."
