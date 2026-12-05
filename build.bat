@echo off
setlocal
set CSC="C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
set WPF="C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF"

if not exist %CSC% (
    echo [ERROR] csc.exe not found at %CSC%
    exit /b 1
)

%CSC% /nologo /target:winexe /out:DeviceBatteryHUD.exe /optimize+ ^
  /reference:System.dll ^
  /reference:System.Core.dll ^
  /reference:System.Drawing.dll ^
  /reference:System.Windows.Forms.dll ^
  /reference:System.Web.Extensions.dll ^
  /reference:System.Xaml.dll ^
  /reference:%WPF%\PresentationCore.dll ^
  /reference:%WPF%\PresentationFramework.dll ^
  /reference:%WPF%\WindowsBase.dll ^
  App.cs Models.cs ConfigService.cs HidBatteryService.cs AlertService.cs FloatingWidgetWindow.cs SettingsWindow.cs

if errorlevel 1 (
    echo [ERROR] Build failed!
    exit /b 1
)
echo [OK] Built DeviceBatteryHUD.exe successfully!
