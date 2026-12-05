using System;
using System.IO;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace DeviceBatteryHUD
{
    public static class ConfigService
    {
        private static readonly string ConfigDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "DeviceBatteryHUD");

        private static readonly string ConfigPath = Path.Combine(ConfigDir, "config.json");
        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string AppRunName = "DeviceBatteryHUD";

        public static AppConfig Load()
        {
            try
            {
                if (File.Exists(ConfigPath))
                {
                    string json = File.ReadAllText(ConfigPath);
                    var ser = new JavaScriptSerializer();
                    var cfg = ser.Deserialize<AppConfig>(json);
                    if (cfg != null)
                    {
                        if (cfg.RefreshIntervalSeconds < 5) cfg.RefreshIntervalSeconds = 15;
                        if (cfg.WidgetOpacity < 0.25 || cfg.WidgetOpacity > 1.0) cfg.WidgetOpacity = 0.88;
                        if (cfg.LowBatteryThreshold < 5 || cfg.LowBatteryThreshold > 80) cfg.LowBatteryThreshold = 20;
                        if (cfg.AlertCooldownMinutes < 1) cfg.AlertCooldownMinutes = 30;
                        cfg.AutoStart = IsAutoStartEnabled();
                        return cfg;
                    }
                }
            }
            catch { }

            var def = new AppConfig();
            def.AutoStart = IsAutoStartEnabled();
            return def;
        }

        public static void Save(AppConfig config)
        {
            try
            {
                if (!Directory.Exists(ConfigDir))
                {
                    Directory.CreateDirectory(ConfigDir);
                }
                var ser = new JavaScriptSerializer();
                string json = ser.Serialize(config);
                File.WriteAllText(ConfigPath, json);
                SetAutoStart(config.AutoStart);
            }
            catch { }
        }

        public static bool IsAutoStartEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, false))
                {
                    return key != null && key.GetValue(AppRunName) != null;
                }
            }
            catch { return false; }
        }

        public static void SetAutoStart(bool enable)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, true))
                {
                    if (key == null) return;
                    if (enable)
                    {
                        string exePath = System.Diagnostics.Process.GetCurrentProcess().MainModule.FileName;
                        key.SetValue(AppRunName, "\"" + exePath + "\"");
                    }
                    else
                    {
                        key.DeleteValue(AppRunName, false);
                    }
                }
            }
            catch { }
        }
    }
}
