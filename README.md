# DeviceBatteryHUD

轻量级 Windows 桌面外设电量监控悬浮窗，无需打开多个厂商控制软件即可在屏幕右上角实时查看耳机、鼠标、键盘等外设的电量与连接状态，并支持低电量弹窗提醒与快捷配置。

## 功能特性

- **右上角透明紧凑悬浮窗**：默认锚定右上角，支持半透明调节、紧凑模式（悬停显示操作按钮）、拖拽移动、锁定位置、鼠标穿透及一键归位。
- **原生硬件协议读取**（无需厂商软件）：
  - **Logitech HID++ 2.0**（2.4G Lightspeed / Unifying / Bolt 接收器）：自动识别设备名称、类型、电量百分比与充电状态。
  - **Alienware AW920H**（`413C:A515` 2.4G 无线接收器）：读取实时电量百分比、充电与连接状态。
  - **蓝牙 / Windows PnP 电池设备**：自动读取系统报告电池信息的蓝牙耳机、鼠标、键盘。
  - **有线键盘状态显示**：自动识别物理有线键盘（如 V-Muse65）并显示在线状态。
- **低电量提醒**：支持自定义阈值（5%–50%）与防打扰冷却时间，弹出右下角深色提醒卡片与系统托盘通知。
- **快捷配置面板**：支持开机自启、刷新频率调节、快速跳转 Windows 蓝牙设置 / 声音设备。

## 编译与安装

直接运行 `build.bat`（使用 Windows 自带 .NET Framework 4.x `csc.exe`，无需安装 Visual Studio 或额外 SDK）：

```bat
build.bat
```

安装到本机（安装至 `%LOCALAPPDATA%\DeviceBatteryHUD` 并创建开始菜单与桌面快捷方式）：

```bat
install.bat
```

卸载：

```bat
powershell -ExecutionPolicy Bypass -File uninstall.ps1
```
