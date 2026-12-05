using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace DeviceBatteryHUD
{
    public class SettingsWindow : Window
    {
        private readonly AppConfig _config;
        private readonly Action _onConfigChanged;
        private readonly Action _onRefreshNow;
        private readonly Action _onResetPosition;
        private readonly Action _onTestAlert;

        private StackPanel _devicesContainer;
        private TextBlock _lastRefreshText;

        public SettingsWindow(
            AppConfig config,
            List<DeviceInfo> initialDevices,
            Action onConfigChanged,
            Action onRefreshNow,
            Action onResetPosition,
            Action onTestAlert)
        {
            _config = config;
            _onConfigChanged = onConfigChanged;
            _onRefreshNow = onRefreshNow;
            _onResetPosition = onResetPosition;
            _onTestAlert = onTestAlert;

            Title = "外设电量监控 - 详情与快捷配置";
            Width = 480;
            Height = 640;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            ResizeMode = ResizeMode.CanMinimize;
            Background = new SolidColorBrush(Color.FromRgb(17, 19, 26));
            FontFamily = new FontFamily("Microsoft YaHei UI");

            BuildUI();
            UpdateDevices(initialDevices);
        }

        private void BuildUI()
        {
            var scroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Padding = new Thickness(18, 16, 18, 18)
            };

            var root = new StackPanel();

            // Header
            var headerDock = new DockPanel { Margin = new Thickness(0, 0, 0, 14) };
            var title = new TextBlock
            {
                Text = "外设电量与连接状态",
                Foreground = Brushes.White,
                FontSize = 18,
                FontWeight = FontWeights.Bold
            };
            _lastRefreshText = new TextBlock
            {
                Text = "",
                Foreground = new SolidColorBrush(Color.FromRgb(156, 163, 175)),
                FontSize = 11.5,
                VerticalAlignment = VerticalAlignment.Bottom,
                HorizontalAlignment = HorizontalAlignment.Right
            };
            DockPanel.SetDock(_lastRefreshText, Dock.Right);
            headerDock.Children.Add(_lastRefreshText);
            headerDock.Children.Add(title);
            root.Children.Add(headerDock);

            // Devices section
            _devicesContainer = new StackPanel { Margin = new Thickness(0, 0, 0, 14) };
            root.Children.Add(_devicesContainer);

            // Quick Actions row
            var quickRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 18) };
            quickRow.Children.Add(CreateActionButton("\u21BB 立即刷新", () => { if (_onRefreshNow != null) _onRefreshNow(); }));
            quickRow.Children.Add(CreateActionButton("蓝牙设置", () => OpenUri("ms-settings:bluetooth")));
            quickRow.Children.Add(CreateActionButton("声音设备", () => OpenUri("ms-settings:sound")));
            root.Children.Add(quickRow);

            // Low Battery Alert Section
            var alertCard = CreateSectionCard("低电量提醒");
            var alertStack = (StackPanel)alertCard.Child;

            var chkAlert = CreateCheckBox("启用低电量弹窗提醒", _config.EnableLowBatteryAlert, val =>
            {
                _config.EnableLowBatteryAlert = val;
                SaveAndNotify();
            });
            alertStack.Children.Add(chkAlert);

            var threshPanel = new DockPanel { Margin = new Thickness(0, 8, 0, 6) };
            var threshLabel = new TextBlock
            {
                Text = string.Format("提醒阈值: {0}%", _config.LowBatteryThreshold),
                Foreground = new SolidColorBrush(Color.FromRgb(229, 231, 235)),
                FontSize = 12.5,
                Width = 100,
                VerticalAlignment = VerticalAlignment.Center
            };
            var threshSlider = new Slider
            {
                Minimum = 5,
                Maximum = 50,
                TickFrequency = 5,
                IsSnapToTickEnabled = true,
                Value = _config.LowBatteryThreshold,
                VerticalAlignment = VerticalAlignment.Center
            };
            threshSlider.ValueChanged += (s, e) =>
            {
                _config.LowBatteryThreshold = (int)threshSlider.Value;
                threshLabel.Text = string.Format("提醒阈值: {0}%", _config.LowBatteryThreshold);
                SaveAndNotify();
            };
            DockPanel.SetDock(threshLabel, Dock.Left);
            threshPanel.Children.Add(threshLabel);
            threshPanel.Children.Add(threshSlider);
            alertStack.Children.Add(threshPanel);

            var testBtn = CreateActionButton("测试低电量弹窗", () => { if (_onTestAlert != null) _onTestAlert(); });
            testBtn.Margin = new Thickness(0, 4, 0, 0);
            testBtn.HorizontalAlignment = HorizontalAlignment.Left;
            alertStack.Children.Add(testBtn);

            root.Children.Add(alertCard);

            // Floating Widget Settings Section
            var widgetCard = CreateSectionCard("右上角悬浮窗设置");
            var widgetStack = (StackPanel)widgetCard.Child;

            var opPanel = new DockPanel { Margin = new Thickness(0, 2, 0, 8) };
            var opLabel = new TextBlock
            {
                Text = string.Format("透明度: {0}%", (int)Math.Round(_config.WidgetOpacity * 100)),
                Foreground = new SolidColorBrush(Color.FromRgb(229, 231, 235)),
                FontSize = 12.5,
                Width = 100,
                VerticalAlignment = VerticalAlignment.Center
            };
            var opSlider = new Slider
            {
                Minimum = 30,
                Maximum = 100,
                Value = Math.Round(_config.WidgetOpacity * 100),
                VerticalAlignment = VerticalAlignment.Center
            };
            opSlider.ValueChanged += (s, e) =>
            {
                _config.WidgetOpacity = Math.Round(opSlider.Value) / 100.0;
                opLabel.Text = string.Format("透明度: {0}%", (int)Math.Round(opSlider.Value));
                SaveAndNotify();
            };
            DockPanel.SetDock(opLabel, Dock.Left);
            opPanel.Children.Add(opLabel);
            opPanel.Children.Add(opSlider);
            widgetStack.Children.Add(opPanel);

            widgetStack.Children.Add(CreateCheckBox("紧凑模式（隐藏标题栏，悬停显示操作按钮）", _config.CompactMode, v => { _config.CompactMode = v; SaveAndNotify(); }));
            widgetStack.Children.Add(CreateCheckBox("始终置顶显示", _config.AlwaysOnTop, v => { _config.AlwaysOnTop = v; SaveAndNotify(); }));
            widgetStack.Children.Add(CreateCheckBox("锁定悬浮窗位置（防止误拖）", _config.LockPosition, v => { _config.LockPosition = v; SaveAndNotify(); }));
            widgetStack.Children.Add(CreateCheckBox("鼠标穿透（点击穿透悬浮窗，可在托盘取消）", _config.ClickThrough, v => { _config.ClickThrough = v; SaveAndNotify(); }));
            widgetStack.Children.Add(CreateCheckBox("显示有线设备（如键盘连接状态）", _config.ShowWiredDevices, v =>
            {
                _config.ShowWiredDevices = v;
                SaveAndNotify();
                if (_onRefreshNow != null) _onRefreshNow();
            }));

            // Refresh interval
            var intPanel = new DockPanel { Margin = new Thickness(0, 8, 0, 6) };
            var intLabel = new TextBlock
            {
                Text = "刷新频率:",
                Foreground = new SolidColorBrush(Color.FromRgb(229, 231, 235)),
                FontSize = 12.5,
                Width = 100,
                VerticalAlignment = VerticalAlignment.Center
            };
            var combo = new ComboBox { Width = 120, HorizontalAlignment = HorizontalAlignment.Left };
            int[] intervals = { 5, 15, 30, 60 };
            foreach (int sec in intervals)
            {
                var item = new ComboBoxItem { Content = sec + " 秒", Tag = sec };
                combo.Items.Add(item);
                if (sec == _config.RefreshIntervalSeconds) combo.SelectedItem = item;
            }
            if (combo.SelectedItem == null) combo.SelectedIndex = 1;
            combo.SelectionChanged += (s, e) =>
            {
                var sel = combo.SelectedItem as ComboBoxItem;
                if (sel != null)
                {
                    _config.RefreshIntervalSeconds = (int)sel.Tag;
                    SaveAndNotify();
                }
            };
            DockPanel.SetDock(intLabel, Dock.Left);
            intPanel.Children.Add(intLabel);
            intPanel.Children.Add(combo);
            widgetStack.Children.Add(intPanel);

            var resetBtn = CreateActionButton("悬浮窗归位右上角", () => { if (_onResetPosition != null) _onResetPosition(); });
            resetBtn.Margin = new Thickness(0, 4, 0, 0);
            resetBtn.HorizontalAlignment = HorizontalAlignment.Left;
            widgetStack.Children.Add(resetBtn);

            root.Children.Add(widgetCard);

            // System Section
            var sysCard = CreateSectionCard("系统设置");
            var sysStack = (StackPanel)sysCard.Child;
            sysStack.Children.Add(CreateCheckBox("开机自动启动", _config.AutoStart, v => { _config.AutoStart = v; SaveAndNotify(); }));
            root.Children.Add(sysCard);

            scroll.Content = root;
            Content = scroll;
        }

        public void UpdateDevices(List<DeviceInfo> devices)
        {
            _devicesContainer.Children.Clear();
            _lastRefreshText.Text = "最后更新: " + DateTime.Now.ToString("HH:mm:ss");

            if (devices == null || devices.Count == 0)
            {
                _devicesContainer.Children.Add(new TextBlock
                {
                    Text = "暂未检测到受支持的外设。",
                    Foreground = new SolidColorBrush(Color.FromRgb(156, 163, 175)),
                    FontSize = 13,
                    Margin = new Thickness(4)
                });
                return;
            }

            foreach (var dev in devices)
            {
                _devicesContainer.Children.Add(CreateDeviceCard(dev));
            }
        }

        private Border CreateDeviceCard(DeviceInfo dev)
        {
            var card = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(27, 31, 42)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(40, 255, 255, 255)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(14, 10, 14, 10),
                Margin = new Thickness(0, 0, 0, 8)
            };

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(36) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var icon = new TextBlock
            {
                Text = dev.CategoryIcon,
                FontSize = 20,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(icon, 0);

            var mid = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            mid.Children.Add(new TextBlock
            {
                Text = dev.Name,
                Foreground = Brushes.White,
                FontSize = 13.5,
                FontWeight = FontWeights.SemiBold
            });

            string statusStr = dev.IsConnected
                ? (dev.IsCharging ? dev.ConnectionType + " · 充电中" : dev.ConnectionType + " · 已连接")
                : dev.ConnectionType + " · 未开机/已断开";
            mid.Children.Add(new TextBlock
            {
                Text = statusStr,
                Foreground = new SolidColorBrush(Color.FromRgb(156, 163, 175)),
                FontSize = 11.5,
                Margin = new Thickness(0, 2, 0, 0)
            });
            Grid.SetColumn(mid, 1);

            var right = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right };
            if (!dev.IsConnected)
            {
                right.Children.Add(new TextBlock
                {
                    Text = "离线",
                    Foreground = new SolidColorBrush(Color.FromRgb(107, 114, 128)),
                    FontSize = 13,
                    FontWeight = FontWeights.SemiBold
                });
            }
            else if (dev.BatteryPercent.HasValue)
            {
                int pct = dev.BatteryPercent.Value;
                Color c = FloatingWidgetWindow.GetBatteryColor(pct, dev.IsCharging, _config.LowBatteryThreshold);
                right.Children.Add(new TextBlock
                {
                    Text = (dev.IsCharging ? "\u26A1 " : "") + pct + "%",
                    Foreground = new SolidColorBrush(c),
                    FontSize = 16,
                    FontWeight = FontWeights.Bold,
                    HorizontalAlignment = HorizontalAlignment.Right
                });

                var barBg = new Border
                {
                    Width = 68,
                    Height = 6,
                    CornerRadius = new CornerRadius(3),
                    Background = new SolidColorBrush(Color.FromArgb(45, 255, 255, 255)),
                    Margin = new Thickness(0, 4, 0, 0)
                };
                barBg.Child = new Border
                {
                    Width = Math.Max(4, 68.0 * pct / 100.0),
                    Height = 6,
                    CornerRadius = new CornerRadius(3),
                    Background = new SolidColorBrush(c),
                    HorizontalAlignment = HorizontalAlignment.Left
                };
                right.Children.Add(barBg);
            }
            else
            {
                right.Children.Add(new TextBlock
                {
                    Text = "在线",
                    Foreground = new SolidColorBrush(Color.FromRgb(52, 211, 153)),
                    FontSize = 13.5,
                    FontWeight = FontWeights.SemiBold
                });
            }
            Grid.SetColumn(right, 2);

            grid.Children.Add(icon);
            grid.Children.Add(mid);
            grid.Children.Add(right);
            card.Child = grid;
            return card;
        }

        private Border CreateSectionCard(string header)
        {
            var card = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(25, 28, 38)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(30, 255, 255, 255)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(14, 12, 14, 12),
                Margin = new Thickness(0, 0, 0, 12)
            };
            var stack = new StackPanel();
            stack.Children.Add(new TextBlock
            {
                Text = header,
                Foreground = new SolidColorBrush(Color.FromRgb(147, 197, 253)),
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 0, 0, 8)
            });
            card.Child = stack;
            return card;
        }

        private CheckBox CreateCheckBox(string text, bool isChecked, Action<bool> onChanged)
        {
            var cb = new CheckBox
            {
                Content = text,
                IsChecked = isChecked,
                Foreground = new SolidColorBrush(Color.FromRgb(229, 231, 235)),
                FontSize = 12.5,
                Margin = new Thickness(0, 4, 0, 4)
            };
            cb.Checked += (s, e) => onChanged(true);
            cb.Unchecked += (s, e) => onChanged(false);
            return cb;
        }

        private Button CreateActionButton(string text, Action onClick)
        {
            var btn = new Button
            {
                Content = text,
                Padding = new Thickness(12, 6, 12, 6),
                Margin = new Thickness(0, 0, 8, 0),
                Background = new SolidColorBrush(Color.FromRgb(45, 52, 70)),
                Foreground = Brushes.White,
                BorderBrush = new SolidColorBrush(Color.FromArgb(60, 255, 255, 255)),
                BorderThickness = new Thickness(1),
                FontSize = 12,
                Cursor = System.Windows.Input.Cursors.Hand
            };
            btn.Click += (s, e) => onClick();
            return btn;
        }

        private void SaveAndNotify()
        {
            ConfigService.Save(_config);
            if (_onConfigChanged != null) _onConfigChanged();
        }

        private static void OpenUri(string uri)
        {
            try { Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true }); }
            catch { }
        }
    }
}
