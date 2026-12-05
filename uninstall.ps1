$ErrorActionPreference = "SilentlyContinue"
Get-Process -Name "DeviceBatteryHUD" | Stop-Process -Force
Start-Sleep -Milliseconds 300

# Remove startup registry entry
Remove-ItemProperty -Path "HKCU:\Software\Microsoft\Windows\CurrentVersion\Run" -Name "DeviceBatteryHUD"

# Remove shortcuts
Remove-Item (Join-Path ([Environment]::GetFolderPath("Programs")) "DeviceBatteryHUD.lnk") -Force
Remove-Item (Join-Path ([Environment]::GetFolderPath("Desktop")) "DeviceBatteryHUD.lnk") -Force

# Remove install directory
$installDir = Join-Path $env:LOCALAPPDATA "DeviceBatteryHUD"
if (Test-Path $installDir) {
    Remove-Item $installDir -Recurse -Force
}
Write-Host "[OK] DeviceBatteryHUD uninstalled."
