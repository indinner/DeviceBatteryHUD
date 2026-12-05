using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace DeviceBatteryHUD
{
    public class FloatingWidgetWindow : Window
    {
        private const int GWL_EXSTYLE = -20;
        private const int WS_EX_TRANSPARENT = 0x00000020;
        private const int WS_EX_TOOLWINDOW = 0x00000080;

        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hwnd, int index);

        [DllImport("user32.dll")]
        private static extern int SetWindowLong(IntPtr hwnd, int index, int newStyle);

        private readonly AppConfig _config;
        private readonly Action _onRefreshRequested;
        private readonly Action _onOpenSettings;
        private readonly Action _onExit;

        private Border _rootBorder;
        private StackPanel _deviceListPanel;
        private DockPanel _headerPanel;
        private TextBlock _statusFooter;

        public FloatingWidgetWindow(AppConfig config, Action onRefreshRequested, Action onOpenSettings, Action onExit)
        {
            _config = config;
            _onRefreshRequested = onRefreshRequested;
            _onOpenSettings = onOpenSettings;
            _onExit = onExit;

            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ShowInTaskbar = false;
            ShowActivated = false;
            SizeToContent = SizeToContent.WidthAndHeight;
            ResizeMode = ResizeMode.NoResize;
            Topmost = _config.AlwaysOnTop;

            BuildUI();
            BuildContextMenu();

            SourceInitialized += (s, e) =>
            {
                ApplyWindowStyles();
                ApplyPosition();
            };

            MouseLeftButtonDown += (s, e) =>
            {
                if (e.ClickCount == 2)
                {
                    if (_onOpenSettings != null) _onOpenSettings();
                    return;
                }
                if (!_config.LockPosition && e.ButtonState == MouseButtonState.Pressed)
                {
                    try
                    {
                        DragMove();
                        _config.WidgetLeft = Left;
                        _config.WidgetTop = Top;
                        ConfigService.Save(_config);
                    }
                    catch { }
                }
            };

            MouseEnter += (s, e) =>
            {
                if (_config.CompactMode && _headerPanel != null)
                    _headerPanel.Visibility = Visibility.Visible;
            };
            MouseLeave += (s, e) =>
            {
                if (_config.CompactMode && _headerPanel != null)
                    _headerPanel.Visibility = Visibility.Collapsed;
            };
        }

        private void BuildUI()
        {
            _rootBorder = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(225, 18, 20, 28)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(55, 255, 255, 255)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(11),
                Padding = new Thickness(10, 8, 10, 8),
                Margin = new Thickness(8),
                MinWidth = 195,
                Opacity = _config.WidgetOpacity,
                Effect = new DropShadowEffect
                {
                    Color = Colors.Black,
                    BlurRadius = 14,
                    ShadowDepth = 2,
                    Opacity = 0.45
                }
            };

            var outer = new StackPanel();

            _headerPanel = new DockPanel
            {
                Margin = new Thickness(0, 0, 0, 6),
                Visibility = _config.CompactMode ? Visibility.Collapsed : Visibility.Visible
            };

            var title = new TextBlock
            {
                Text = "外设电量",
                Foreground = new SolidColorBrush(Color.FromRgb(156, 163, 175)),
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center,
                FontFamily = new FontFamily("Microsoft YaHei UI")
            };

            var btnPanel = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            var refreshBtn = CreateMiniIconButton("\u21BB", "立即刷新", () => { if (_onRefreshRequested != null) _onRefreshRequested(); });
            var settingsBtn = CreateMiniIconButton("\u2699", "设置与详情", () => { if (_onOpenSettings != null) _onOpenSettings(); });
            btnPanel.Children.Add(refreshBtn);
            btnPanel.Children.Add(settingsBtn);

            DockPanel.SetDock(btnPanel, Dock.Right);
            _headerPanel.Children.Add(btnPanel);
            _headerPanel.Children.Add(title);

            _deviceListPanel = new StackPanel();

            _statusFooter = new TextBlock
            {
                Text = "正在扫描设备...",
                Foreground = new SolidColorBrush(Color.FromRgb(107, 114, 128)),
                FontSize = 10,
                Margin = new Thickness(0, 4, 0, 0),
                Visibility = _config.CompactMode ? Visibility.Collapsed : Visibility.Visible,
                FontFamily = new FontFamily("Microsoft YaHei UI")
            };

            outer.Children.Add(_headerPanel);
            outer.Children.Add(_deviceListPanel);
            outer.Children.Add(_statusFooter);

            _rootBorder.Child = outer;
            Content = _rootBorder;
        }

        private TextBlock CreateMiniIconButton(string symbol, string tooltip, Action onClick)
        {
            var tb = new TextBlock
            {
                Text = symbol,
                Foreground = new SolidColorBrush(Color.FromRgb(180, 188, 200)),
                FontSize = 12,
                Margin = new Thickness(6, 0, 0, 0),
                Cursor = Cursors.Hand,
                ToolTip = tooltip
            };
            tb.MouseEnter += (s, e) => tb.Foreground = Brushes.White;
            tb.MouseLeave += (s, e) => tb.Foreground = new SolidColorBrush(Color.FromRgb(180, 188, 200));
            tb.MouseLeftButtonUp += (s, e) => { e.Handled = true; onClick(); };
            return tb;
        }

        private void BuildContextMenu()
        {
            var menu = new ContextMenu();

            var itemOpen = new MenuItem { Header = "打开详情与设置" };
            itemOpen.Click += (s, e) => { if (_onOpenSettings != null) _onOpenSettings(); };

            var itemRefresh = new MenuItem { Header = "立即刷新" };
            itemRefresh.Click += (s, e) => { if (_onRefreshRequested != null) _onRefreshRequested(); };

            var itemCompact = new MenuItem { Header = "紧凑模式", IsCheckable = true, IsChecked = _config.CompactMode };
            itemCompact.Click += (s, e) =>
            {
                _config.CompactMode = itemCompact.IsChecked;
                ConfigService.Save(_config);
                ApplyConfig();
            };

            var itemLock = new MenuItem { Header = "锁定位置", IsCheckable = true, IsChecked = _config.LockPosition };
            itemLock.Click += (s, e) =>
            {
                _config.LockPosition = itemLock.IsChecked;
                ConfigService.Save(_config);
            };

            var itemReset = new MenuItem { Header = "归位右上角" };
            itemReset.Click += (s, e) => ResetToTopRight();

            var itemExit = new MenuItem { Header = "退出程序" };
            itemExit.Click += (s, e) => { if (_onExit != null) _onExit(); };

            menu.Items.Add(itemOpen);
            menu.Items.Add(itemRefresh);
            menu.Items.Add(new Separator());
            menu.Items.Add(itemCompact);
            menu.Items.Add(itemLock);
            menu.Items.Add(itemReset);
            menu.Items.Add(new Separator());
            menu.Items.Add(itemExit);

            ContextMenu = menu;
        }

        public void ApplyConfig()
        {
            Topmost = _config.AlwaysOnTop;
            if (_rootBorder != null)
                _rootBorder.Opacity = _config.WidgetOpacity;
            if (_headerPanel != null)
                _headerPanel.Visibility = _config.CompactMode ? Visibility.Collapsed : Visibility.Visible;
            if (_statusFooter != null)
                _statusFooter.Visibility = _config.CompactMode ? Visibility.Collapsed : Visibility.Visible;
            ApplyWindowStyles();
        }

        private void ApplyWindowStyles()
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd == IntPtr.Zero) return;
            int exStyle = GetWindowLong(hwnd, GWL_EXSTYLE);
            exStyle |= WS_EX_TOOLWINDOW;
            if (_config.ClickThrough)
                exStyle |= WS_EX_TRANSPARENT;
            else
                exStyle &= ~WS_EX_TRANSPARENT;
            SetWindowLong(hwnd, GWL_EXSTYLE, exStyle);
        }

        public void ApplyPosition()
        {
            if (_config.WidgetLeft.HasValue && _config.WidgetTop.HasValue)
            {
                Left = _config.WidgetLeft.Value;
                Top = _config.WidgetTop.Value;
            }
            else
            {
                ResetToTopRight();
            }
        }

        public void ResetToTopRight()
        {
            _config.WidgetLeft = null;
            _config.WidgetTop = null;
            ConfigService.Save(_config);

            UpdateLayout();
            var wa = SystemParameters.WorkArea;
            double w = ActualWidth > 0 ? ActualWidth : 215;
            Left = wa.Right - w - 12;
            Top = wa.Top + 12;
        }

        public void UpdateDevices(List<DeviceInfo> devices)
        {
            _deviceListPanel.Children.Clear();

            if (devices == null || devices.Count == 0)
            {
                _deviceListPanel.Children.Add(new TextBlock
                {
                    Text = "未检测到外设",
                    Foreground = new SolidColorBrush(Color.FromRgb(156, 163, 175)),
                    FontSize = 11.5,
                    FontFamily = new FontFamily("Microsoft YaHei UI")
                });
            }
            else
            {
                foreach (var dev in devices)
                {
                    _deviceListPanel.Children.Add(CreateDeviceRow(dev));
                }
            }

            _statusFooter.Text = "更新于 " + DateTime.Now.ToString("HH:mm:ss");

            // Keep anchored to top-right if user hasn't manually dragged it
            if (!_config.WidgetLeft.HasValue || !_config.WidgetTop.HasValue)
            {
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    var wa = SystemParameters.WorkArea;
                    if (ActualWidth > 0)
                        Left = wa.Right - ActualWidth - 12;
                }));
            }
        }

        private UIElement CreateDeviceRow(DeviceInfo dev)
        {
            var grid = new Grid { Margin = new Thickness(0, 2.5, 0, 2.5) };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(20) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var icon = new TextBlock
            {
                Text = dev.CategoryIcon,
                FontSize = 12,
                Foreground = new SolidColorBrush(Color.FromRgb(209, 213, 219)),
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(icon, 0);

            string shortName = ShortenName(dev.Name);
            var nameBlock = new TextBlock
            {
                Text = shortName,
                ToolTip = dev.Name + " (" + dev.ConnectionType + ")",
                Foreground = new SolidColorBrush(Color.FromRgb(243, 244, 246)),
                FontSize = 11.5,
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis,
                MaxWidth = 105,
                Margin = new Thickness(2, 0, 8, 0),
                FontFamily = new FontFamily("Microsoft YaHei UI")
            };
            Grid.SetColumn(nameBlock, 1);

            var rightPanel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(rightPanel, 2);

            if (!dev.IsConnected)
            {
                rightPanel.Children.Add(new TextBlock
                {
                    Text = "离线",
                    Foreground = new SolidColorBrush(Color.FromRgb(107, 114, 128)),
                    FontSize = 11,
                    FontFamily = new FontFamily("Microsoft YaHei UI")
                });
            }
            else if (dev.BatteryPercent.HasValue)
            {
                int pct = dev.BatteryPercent.Value;
                Color barColor = GetBatteryColor(pct, dev.IsCharging, _config.LowBatteryThreshold);

                // Mini battery bar
                var barBg = new Border
                {
                    Width = 24,
                    Height = 7,
                    CornerRadius = new CornerRadius(3.5),
                    Background = new SolidColorBrush(Color.FromArgb(45, 255, 255, 255)),
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 0, 5, 0)
                };
                var barFill = new Border
                {
                    Width = Math.Max(3, 24.0 * pct / 100.0),
                    Height = 7,
                    CornerRadius = new CornerRadius(3.5),
                    Background = new SolidColorBrush(barColor),
                    HorizontalAlignment = HorizontalAlignment.Left
                };
                barBg.Child = barFill;
                rightPanel.Children.Add(barBg);

                string pctText = (dev.IsCharging ? "\u26A1" : "") + pct + "%";
                rightPanel.Children.Add(new TextBlock
                {
                    Text = pctText,
                    Foreground = new SolidColorBrush(barColor),
                    FontSize = 11.5,
                    FontWeight = FontWeights.SemiBold,
                    MinWidth = 34,
                    TextAlignment = TextAlignment.Right,
                    FontFamily = new FontFamily("Microsoft YaHei UI")
                });
            }
            else
            {
                // Wired device (e.g., V-Muse65 keyboard)
                var dot = new Border
                {
                    Width = 6,
                    Height = 6,
                    CornerRadius = new CornerRadius(3),
                    Background = new SolidColorBrush(Color.FromRgb(52, 211, 153)),
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 0, 4, 0)
                };
                rightPanel.Children.Add(dot);
                rightPanel.Children.Add(new TextBlock
                {
                    Text = dev.ConnectionType,
                    Foreground = new SolidColorBrush(Color.FromRgb(167, 243, 208)),
                    FontSize = 11,
                    FontFamily = new FontFamily("Microsoft YaHei UI")
                });
            }

            grid.Children.Add(icon);
            grid.Children.Add(nameBlock);
            grid.Children.Add(rightPanel);
            return grid;
        }

        private static string ShortenName(string name)
        {
            if (string.IsNullOrEmpty(name)) return "未知设备";
            if (name.StartsWith("Alienware ", StringComparison.OrdinalIgnoreCase))
                return name.Substring("Alienware ".Length);
            if (name.StartsWith("Logitech ", StringComparison.OrdinalIgnoreCase))
                return name.Substring("Logitech ".Length);
            return name;
        }

        public static Color GetBatteryColor(int pct, bool isCharging, int lowThreshold)
        {
            if (isCharging) return Color.FromRgb(96, 165, 250); // Blue
            if (pct <= lowThreshold) return Color.FromRgb(248, 113, 113); // Red
            if (pct <= 45) return Color.FromRgb(251, 191, 36); // Amber
            return Color.FromRgb(52, 211, 153); // Green
        }
    }
}
