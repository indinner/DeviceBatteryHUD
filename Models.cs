using System;
using System.Collections.Generic;

namespace DeviceBatteryHUD
{
    public enum DeviceCategory
    {
        Headset,
        Mouse,
        Keyboard,
        Other
    }

    public class DeviceInfo
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public DeviceCategory Category { get; set; }
        public string ConnectionType { get; set; } // "2.4G", "Bluetooth", "Wired"
        public bool IsConnected { get; set; }
        public int? BatteryPercent { get; set; } // null for wired devices without battery
        public bool IsCharging { get; set; }
        public DateTime LastUpdated { get; set; }

        public string CategoryIcon
        {
            get
            {
                switch (Category)
                {
                    case DeviceCategory.Headset: return "\uD83C\uDFA7"; // 🎧
                    case DeviceCategory.Mouse: return "\uD83D\uDDB1";   // 🖱
                    case DeviceCategory.Keyboard: return "\u2328";      // ⌨
                    default: return "\uD83D\uDD0B";                     // 🔋
                }
            }
        }
    }

    public class AppConfig
    {
        public int LowBatteryThreshold { get; set; }
        public bool EnableLowBatteryAlert { get; set; }
        public int AlertCooldownMinutes { get; set; }
        public double WidgetOpacity { get; set; }
        public bool AlwaysOnTop { get; set; }
        public bool CompactMode { get; set; }
        public bool LockPosition { get; set; }
        public bool ClickThrough { get; set; }
        public int RefreshIntervalSeconds { get; set; }
        public bool AutoStart { get; set; }
        public bool ShowWiredDevices { get; set; }
        public double? WidgetLeft { get; set; }
        public double? WidgetTop { get; set; }

        public AppConfig()
        {
            LowBatteryThreshold = 20;
            EnableLowBatteryAlert = true;
            AlertCooldownMinutes = 30;
            WidgetOpacity = 0.88;
            AlwaysOnTop = true;
            CompactMode = true;
            LockPosition = false;
            ClickThrough = false;
            RefreshIntervalSeconds = 15;
            AutoStart = false;
            ShowWiredDevices = true;
            WidgetLeft = null;
            WidgetTop = null;
        }
    }
}
