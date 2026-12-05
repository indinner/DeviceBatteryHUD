using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Threading;

namespace DeviceBatteryHUD
{
    public class AlertService
    {
        private readonly Dictionary<string, DateTime> _lastAlerted = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);

        public void CheckAndNotify(List<DeviceInfo> devices, AppConfig config, Action<string, string> trayBalloon)
        {
            if (!config.EnableLowBatteryAlert) return;

            DateTime now = DateTime.Now;
            foreach (var dev in devices)
            {
                if (!dev.IsConnected || !dev.BatteryPercent.HasValue || dev.IsCharging)
                    continue;

                if (dev.BatteryPercent.Value <= config.LowBatteryThreshold)
                {
                    DateTime last;
                    if (_lastAlerted.TryGetValue(dev.Id, out last))
                    {
                        if ((now - last).TotalMinutes < config.AlertCooldownMinutes)
                            continue;
                    }

                    _lastAlerted[dev.Id] = now;
                    string title = "低电量提醒";
                    string msg = string.Format("{0} 电量仅剩 {1}%，请及时充电！", dev.Name, dev.BatteryPercent.Value);
                    ShowToast(title, msg);
                    if (trayBalloon != null) trayBalloon(title, msg);
                }
            }
        }

        public void ShowToast(string title, string message)
        {
            Application.Current.Dispatcher.BeginInvoke(new Action(() =>
            {
                var toast = new LowBatteryToast(title, message);
                toast.Show();
            }));
        }
    }

    public class LowBatteryToast : Window
    {
        public LowBatteryToast(string title, string message)
        {
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ShowActivated = false;
            Width = 310;
            SizeToContent = SizeToContent.Height;

            var card = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(240, 24, 24, 32)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(248, 113, 113)),
                BorderThickness = new Thickness(1.5),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(14, 12, 14, 12),
                Margin = new Thickness(10),
                Effect = new DropShadowEffect
                {
                    Color = Colors.Black,
                    BlurRadius = 16,
                    ShadowDepth = 2,
                    Opacity = 0.55
                }
            };

            var stack = new StackPanel();
            var header = new DockPanel();
            var titleBlock = new TextBlock
            {
                Text = "\u26A0 " + title,
                Foreground = new SolidColorBrush(Color.FromRgb(252, 165, 165)),
                FontWeight = FontWeights.SemiBold,
                FontSize = 13.5,
                FontFamily = new FontFamily("Microsoft YaHei UI")
            };
            var closeBtn = new TextBlock
            {
                Text = "\u2715",
                Foreground = new SolidColorBrush(Color.FromRgb(156, 163, 175)),
                FontSize = 12,
                Cursor = Cursors.Hand,
                HorizontalAlignment = HorizontalAlignment.Right
            };
            closeBtn.MouseLeftButtonUp += (s, e) => Close();
            DockPanel.SetDock(closeBtn, Dock.Right);
            header.Children.Add(closeBtn);
            header.Children.Add(titleBlock);

            var msgBlock = new TextBlock
            {
                Text = message,
                Foreground = new SolidColorBrush(Color.FromRgb(243, 244, 246)),
                FontSize = 12.5,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 6, 0, 0),
                FontFamily = new FontFamily("Microsoft YaHei UI")
            };

            stack.Children.Add(header);
            stack.Children.Add(msgBlock);
            card.Child = stack;
            Content = card;

            Loaded += (s, e) =>
            {
                var wa = System.Windows.Forms.Screen.PrimaryScreen.WorkingArea;
                Left = wa.Right - ActualWidth - 12;
                Top = wa.Bottom - ActualHeight - 12;
            };

            var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(7) };
            timer.Tick += (s, e) => { timer.Stop(); Close(); };
            timer.Start();
        }
    }
}
