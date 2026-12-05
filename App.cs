using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Threading;
using Application = System.Windows.Application;

namespace DeviceBatteryHUD
{
    public class App : Application
    {
        private static Mutex _mutex;
        private AppConfig _config;
        private AlertService _alertService;
        private FloatingWidgetWindow _widget;
        private SettingsWindow _settingsWindow;
        private NotifyIcon _trayIcon;
        private DispatcherTimer _pollTimer;
        private List<DeviceInfo> _latestDevices = new List<DeviceInfo>();
        private bool _isPolling = false;

        [STAThread]
        public static void Main()
        {
            bool createdNew;
            _mutex = new Mutex(true, "DeviceBatteryHUD_SingleInstance_Mutex", out createdNew);
            if (!createdNew)
            {
                System.Windows.MessageBox.Show("外设电量悬浮窗已经在运行中（请查看系统托盘图标）。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var app = new App();
            app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
            app.Run();
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            _config = ConfigService.Load();
            _alertService = new AlertService();

            SetupTrayIcon();

            _widget = new FloatingWidgetWindow(
                _config,
                () => RefreshDevicesAsync(),
                () => OpenSettings(),
                () => ExitApp()
            );
            _widget.Show();

            _pollTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(_config.RefreshIntervalSeconds)
            };
            _pollTimer.Tick += (s, args) => RefreshDevicesAsync();
            _pollTimer.Start();

            RefreshDevicesAsync();
        }

        private void SetupTrayIcon()
        {
            _trayIcon = new NotifyIcon
            {
                Icon = CreateBatteryIcon(),
                Text = "外设电量监控 HUD",
                Visible = true
            };

            var menu = new ContextMenuStrip();
            menu.Items.Add("打开详情与设置", null, (s, e) => OpenSettings());
            menu.Items.Add("立即刷新", null, (s, e) => RefreshDevicesAsync());
            menu.Items.Add(new ToolStripSeparator());

            var toggleWidgetItem = new ToolStripMenuItem("显示/隐藏悬浮窗");
            toggleWidgetItem.Click += (s, e) =>
            {
                if (_widget.IsVisible) _widget.Hide();
                else _widget.Show();
            };
            menu.Items.Add(toggleWidgetItem);

            var clickThroughItem = new ToolStripMenuItem("取消鼠标穿透");
            clickThroughItem.Click += (s, e) =>
            {
                _config.ClickThrough = false;
                ConfigService.Save(_config);
                _widget.ApplyConfig();
            };
            menu.Items.Add(clickThroughItem);

            menu.Items.Add("悬浮窗归位右上角", null, (s, e) =>
            {
                _widget.Show();
                _widget.ResetToTopRight();
            });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("退出", null, (s, e) => ExitApp());

            _trayIcon.ContextMenuStrip = menu;
            _trayIcon.DoubleClick += (s, e) => OpenSettings();
        }

        private async void RefreshDevicesAsync()
        {
            if (_isPolling) return;
            _isPolling = true;
            try
            {
                bool showWired = _config.ShowWiredDevices;
                var devices = await Task.Run(() => HidBatteryService.PollAllDevices(showWired));
                _latestDevices = devices;

                _widget.UpdateDevices(devices);
                if (_settingsWindow != null && _settingsWindow.IsVisible)
                {
                    _settingsWindow.UpdateDevices(devices);
                }

                UpdateTrayTooltip(devices);

                _alertService.CheckAndNotify(devices, _config, (title, msg) =>
                {
                    if (_trayIcon != null)
                        _trayIcon.ShowBalloonTip(5000, title, msg, ToolTipIcon.Warning);
                });
            }
            catch { }
            finally
            {
                _isPolling = false;
            }
        }

        private void UpdateTrayTooltip(List<DeviceInfo> devices)
        {
            if (_trayIcon == null) return;
            var parts = new List<string>();
            foreach (var d in devices)
            {
                if (d.BatteryPercent.HasValue && d.IsConnected)
                    parts.Add(string.Format("{0}: {1}%", ShortTag(d.Category), d.BatteryPercent.Value));
            }
            string tip = parts.Count > 0 ? string.Join(" | ", parts) : "外设电量监控 HUD";
            if (tip.Length > 63) tip = tip.Substring(0, 63);
            _trayIcon.Text = tip;
        }

        private static string ShortTag(DeviceCategory cat)
        {
            switch (cat)
            {
                case DeviceCategory.Headset: return "耳机";
                case DeviceCategory.Mouse: return "鼠标";
                case DeviceCategory.Keyboard: return "键盘";
                default: return "设备";
            }
        }

        private void OpenSettings()
        {
            if (_settingsWindow != null && _settingsWindow.IsVisible)
            {
                _settingsWindow.Activate();
                return;
            }

            _settingsWindow = new SettingsWindow(
                _config,
                _latestDevices,
                () =>
                {
                    _widget.ApplyConfig();
                    _pollTimer.Interval = TimeSpan.FromSeconds(_config.RefreshIntervalSeconds);
                },
                () => RefreshDevicesAsync(),
                () =>
                {
                    _widget.Show();
                    _widget.ResetToTopRight();
                },
                () =>
                {
                    _alertService.ShowToast("低电量提醒测试", "Alienware AW920H 电量仅剩 15%，请及时充电！");
                }
            );
            _settingsWindow.Closed += (s, e) => _settingsWindow = null;
            _settingsWindow.Show();
        }

        private void ExitApp()
        {
            if (_pollTimer != null) _pollTimer.Stop();
            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
            }
            Shutdown();
        }

        private static Icon CreateBatteryIcon()
        {
            using (var bmp = new Bitmap(32, 32))
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);

                using (var bgBrush = new SolidBrush(Color.FromArgb(255, 24, 28, 38)))
                using (var borderPen = new Pen(Color.FromArgb(255, 52, 211, 153), 2.2f))
                {
                    g.FillRectangle(bgBrush, 4, 8, 21, 16);
                    g.DrawRectangle(borderPen, 4, 8, 21, 16);
                }
                using (var tipBrush = new SolidBrush(Color.FromArgb(255, 52, 211, 153)))
                {
                    g.FillRectangle(tipBrush, 26, 12, 3, 8);
                    g.FillRectangle(tipBrush, 7, 11, 13, 10);
                }
                return Icon.FromHandle(bmp.GetHicon());
            }
        }
    }
}
