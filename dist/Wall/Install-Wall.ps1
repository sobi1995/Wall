$ErrorActionPreference = "Stop"
$source = Split-Path -Parent $MyInvocation.MyCommand.Path
$target = Join-Path $env:LOCALAPPDATA "Programs\Wall"
$exe = Join-Path $target "Wall.exe"

Write-Host "Installing Wall to $target"
New-Item -ItemType Directory -Force -Path $target | Out-Null
Copy-Item (Join-Path $source "*") $target -Recurse -Force

$shell = New-Object -ComObject WScript.Shell
$startMenu = Join-Path $env:APPDATA "Microsoft\Windows\Start Menu\Programs"
$desktop = [Environment]::GetFolderPath("Desktop")

foreach ($folder in @($startMenu, $desktop)) {
    $lnk = $shell.CreateShortcut((Join-Path $folder "Wall.lnk"))
    $lnk.TargetPath = $exe
    $lnk.WorkingDirectory = $target
    $lnk.IconLocation = $exe
    $lnk.Description = "Wall Dynamic Wallpaper Manager"
    $lnk.Save()
}

$uninstallKey = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\Wall"
New-Item -Path $uninstallKey -Force | Out-Null
Set-ItemProperty $uninstallKey -Name DisplayName -Value "Wall"
Set-ItemProperty $uninstallKey -Name DisplayVersion -Value "1.0.0"
Set-ItemProperty $uninstallKey -Name Publisher -Value "Wall"
Set-ItemProperty $uninstallKey -Name InstallLocation -Value $target
Set-ItemProperty $uninstallKey -Name DisplayIcon -Value $exe
Set-ItemProperty $uninstallKey -Name UninstallString -Value "powershell.exe -ExecutionPolicy Bypass -File `"$target\Uninstall-Wall.ps1`""
Set-ItemProperty $uninstallKey -Name NoModify -Value 1 -Type DWord
Set-ItemProperty $uninstallKey -Name NoRepair -Value 1 -Type DWord

Write-Host "Wall installed. Launching..."
Start-Process $exe
