$ErrorActionPreference = "Stop"
$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$installDir = Join-Path $env:LOCALAPPDATA "DeviceBatteryHUD"
$exeSrc = Join-Path $scriptDir "DeviceBatteryHUD.exe"
$exeDst = Join-Path $installDir "DeviceBatteryHUD.exe"

# Stop running instance
Get-Process -Name "DeviceBatteryHUD" -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 300

# Build if missing
if (-not (Test-Path $exeSrc)) {
    Push-Location $scriptDir
    & cmd /c build.bat
    Pop-Location
}

if (-not (Test-Path $exeSrc)) {
    throw "DeviceBatteryHUD.exe not found."
}

New-Item -ItemType Directory -Path $installDir -Force | Out-Null
Copy-Item -Path $exeSrc -Destination $exeDst -Force

# Create Start Menu & Desktop shortcuts
$wsh = New-Object -ComObject WScript.Shell
$startMenuLnk = Join-Path ([Environment]::GetFolderPath("Programs")) "DeviceBatteryHUD.lnk"
$desktopLnk = Join-Path ([Environment]::GetFolderPath("Desktop")) "DeviceBatteryHUD.lnk"

foreach ($lnkPath in @($startMenuLnk, $desktopLnk)) {
    $sc = $wsh.CreateShortcut($lnkPath)
    $sc.TargetPath = $exeDst
    $sc.WorkingDirectory = $installDir
    $sc.Description = "外设电量监控悬浮窗"
    $sc.Save()
}

# Launch installed exe
Start-Process $exeDst
Write-Host "[OK] Installed to $exeDst and launched!"
