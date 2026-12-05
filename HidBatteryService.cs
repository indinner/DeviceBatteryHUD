using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace DeviceBatteryHUD
{
    public static class HidBatteryService
    {
        #region Win32 Interop
        private const uint DIGCF_PRESENT = 0x02;
        private const uint DIGCF_ALLCLASSES = 0x04;
        private const uint DIGCF_DEVICEINTERFACE = 0x10;
        private const uint GENERIC_READ = 0x80000000;
        private const uint GENERIC_WRITE = 0x40000000;
        private const uint FILE_SHARE_READ = 0x01;
        private const uint FILE_SHARE_WRITE = 0x02;
        private const uint OPEN_EXISTING = 3;
        private const uint FILE_FLAG_OVERLAPPED = 0x40000000;
        private const int HIDP_STATUS_SUCCESS = 0x00110000;

        [DllImport("hid.dll")]
        private static extern void HidD_GetHidGuid(out Guid hidGuid);

        [DllImport("setupapi.dll", SetLastError = true)]
        private static extern IntPtr SetupDiGetClassDevs(ref Guid ClassGuid, IntPtr Enumerator, IntPtr hwndParent, uint Flags);

        [DllImport("setupapi.dll", SetLastError = true)]
        private static extern IntPtr SetupDiGetClassDevs(IntPtr ClassGuid, IntPtr Enumerator, IntPtr hwndParent, uint Flags);

        [DllImport("setupapi.dll", SetLastError = true)]
        private static extern bool SetupDiEnumDeviceInterfaces(IntPtr DeviceInfoSet, IntPtr DeviceInfoData, ref Guid InterfaceClassGuid, uint MemberIndex, ref SP_DEVICE_INTERFACE_DATA DeviceInterfaceData);

        [DllImport("setupapi.dll", SetLastError = true, CharSet = CharSet.Auto)]
        private static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr DeviceInfoSet, ref SP_DEVICE_INTERFACE_DATA DeviceInterfaceData, IntPtr DeviceInterfaceDetailData, uint DeviceInterfaceDetailDataSize, out uint RequiredSize, IntPtr DeviceInfoData);

        [DllImport("setupapi.dll", SetLastError = true)]
        private static extern bool SetupDiEnumDeviceInfo(IntPtr DeviceInfoSet, uint MemberIndex, ref SP_DEVINFO_DATA DeviceInfoData);

        [DllImport("setupapi.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool SetupDiGetDeviceProperty(IntPtr DeviceInfoSet, ref SP_DEVINFO_DATA DeviceInfoData, ref DEVPROPKEY PropertyKey, out uint PropertyType, byte[] PropertyBuffer, uint PropertyBufferSize, out uint RequiredSize, uint Flags);

        [DllImport("setupapi.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool SetupDiGetDeviceRegistryProperty(IntPtr DeviceInfoSet, ref SP_DEVINFO_DATA DeviceInfoData, uint Property, out uint PropertyRegDataType, byte[] PropertyBuffer, uint PropertyBufferSize, out uint RequiredSize);

        [DllImport("setupapi.dll")]
        private static extern bool SetupDiDestroyDeviceInfoList(IntPtr DeviceInfoSet);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        private static extern SafeFileHandle CreateFile(string lpFileName, uint dwDesiredAccess, uint dwShareMode, IntPtr lpSecurityAttributes, uint dwCreationDisposition, uint dwFlagsAndAttributes, IntPtr hTemplateFile);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CancelIoEx(IntPtr hFile, IntPtr lpOverlapped);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool WriteFile(SafeFileHandle hFile, byte[] lpBuffer, uint nNumberOfBytesToWrite, out uint lpNumberOfBytesWritten, IntPtr lpOverlapped);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool ReadFile(SafeFileHandle hFile, byte[] lpBuffer, uint nNumberOfBytesToRead, out uint lpNumberOfBytesRead, IntPtr lpOverlapped);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GetOverlappedResult(SafeFileHandle hFile, IntPtr lpOverlapped, out uint lpNumberOfBytesTransferred, bool bWait);

        private const int ERROR_IO_PENDING = 997;

        [DllImport("hid.dll")]
        private static extern bool HidD_GetPreparsedData(SafeFileHandle HidDeviceObject, out IntPtr PreparsedData);

        [DllImport("hid.dll")]
        private static extern bool HidD_FreePreparsedData(IntPtr PreparsedData);

        [DllImport("hid.dll")]
        private static extern int HidP_GetCaps(IntPtr PreparsedData, out HIDP_CAPS Capabilities);

        [DllImport("hid.dll", SetLastError = true)]
        private static extern bool HidD_GetInputReport(SafeFileHandle HidDeviceObject, byte[] ReportBuffer, int ReportBufferLength);

        [DllImport("hid.dll", CharSet = CharSet.Unicode)]
        private static extern bool HidD_GetProductString(SafeFileHandle HidDeviceObject, StringBuilder Buffer, uint BufferLength);

        [DllImport("hid.dll", CharSet = CharSet.Unicode)]
        private static extern bool HidD_GetManufacturerString(SafeFileHandle HidDeviceObject, StringBuilder Buffer, uint BufferLength);

        [StructLayout(LayoutKind.Sequential)]
        private struct SP_DEVICE_INTERFACE_DATA
        {
            public uint cbSize;
            public Guid InterfaceClassGuid;
            public uint Flags;
            public IntPtr Reserved;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct SP_DEVINFO_DATA
        {
            public uint cbSize;
            public Guid ClassGuid;
            public uint DevInst;
            public IntPtr Reserved;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DEVPROPKEY
        {
            public Guid fmtid;
            public uint pid;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct HIDP_CAPS
        {
            public ushort Usage;
            public ushort UsagePage;
            public ushort InputReportByteLength;
            public ushort OutputReportByteLength;
            public ushort FeatureReportByteLength;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 17)]
            public ushort[] Reserved;
            public ushort NumberLinkCollectionNodes;
            public ushort NumberInputButtonCaps;
            public ushort NumberInputValueCaps;
            public ushort NumberInputDataIndices;
            public ushort NumberOutputButtonCaps;
            public ushort NumberOutputValueCaps;
            public ushort NumberOutputDataIndices;
            public ushort NumberFeatureButtonCaps;
            public ushort NumberFeatureValueCaps;
            public ushort NumberFeatureDataIndices;
        }
        #endregion

        private class HidEndpoint
        {
            public string Path;
            public ushort UsagePage;
            public ushort Usage;
            public ushort InLen;
            public ushort OutLen;
            public string Product;
            public string Manufacturer;
        }

        public static List<DeviceInfo> PollAllDevices(bool includeWired)
        {
            var results = new List<DeviceInfo>();
            var seenIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            DateTime now = DateTime.Now;

            List<HidEndpoint> endpoints = EnumerateHidEndpoints();

            // 1. Logitech HID++ 2.0 (VID_046D, UsagePage 0xFF00, Long Report In=20 Out=20)
            var logiPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var ep in endpoints)
            {
                if (ep.Path.IndexOf("vid_046d", StringComparison.OrdinalIgnoreCase) >= 0 &&
                    ep.UsagePage == 0xFF00 && ep.InLen == 20 && ep.OutLen == 20)
                {
                    if (logiPaths.Add(ep.Path))
                    {
                        foreach (var dev in QueryLogitechDevices(ep.Path, now))
                        {
                            if (seenIds.Add(dev.Id))
                                results.Add(dev);
                        }
                    }
                }
            }

            // 2. Alienware AW920H (VID_413C&PID_A515, UsagePage 0xFF13)
            foreach (var ep in endpoints)
            {
                if (ep.Path.IndexOf("vid_413c", StringComparison.OrdinalIgnoreCase) >= 0 &&
                    ep.Path.IndexOf("pid_a515", StringComparison.OrdinalIgnoreCase) >= 0 &&
                    ep.UsagePage == 0xFF13 && ep.InLen == 62 && ep.OutLen == 62)
                {
                    var aw = QueryAlienwareAW920H(ep.Path, now);
                    if (aw != null && seenIds.Add(aw.Id))
                        results.Add(aw);
                    break;
                }
            }

            // 3. Bluetooth / Windows PnP Battery devices
            foreach (var bt in QueryPnpBatteryDevices(now))
            {
                if (seenIds.Add(bt.Id))
                    results.Add(bt);
            }

            // 4. Wired / Connected Keyboards (e.g. V-Muse65) so keyboard status is always visible
            if (includeWired)
            {
                foreach (var ep in endpoints)
                {
                    // Check physical keyboards (UsagePage 0x0001, Usage 0x0006 or vendor HID 0x0000 with product name)
                    if ((ep.UsagePage == 0x0001 && ep.Usage == 0x0006) ||
                        (ep.Path.IndexOf("vid_19f5", StringComparison.OrdinalIgnoreCase) >= 0 && ep.UsagePage == 0x0001 && ep.Usage == 0x0000))
                    {
                        string prod = (ep.Product ?? "").Trim();
                        if (string.IsNullOrEmpty(prod)) continue;
                        if (prod.IndexOf("Virtual", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                        if (prod.IndexOf("USB Receiver", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                        if (prod.IndexOf("Logitech", StringComparison.OrdinalIgnoreCase) >= 0 && ep.Path.IndexOf("vid_046d", StringComparison.OrdinalIgnoreCase) >= 0) continue;

                        string vidPid = ExtractVidPid(ep.Path);
                        string id = "wired_" + vidPid;
                        if (seenIds.Add(id))
                        {
                            results.Add(new DeviceInfo
                            {
                                Id = id,
                                Name = prod,
                                Category = DeviceCategory.Keyboard,
                                ConnectionType = "有线",
                                IsConnected = true,
                                BatteryPercent = null,
                                IsCharging = false,
                                LastUpdated = now
                            });
                        }
                    }
                }
            }

            // Sort: Headset -> Mouse -> Keyboard -> Other
            results.Sort((a, b) => a.Category.CompareTo(b.Category));
            return results;
        }

        private static string ExtractVidPid(string path)
        {
            int idx = path.IndexOf("vid_", StringComparison.OrdinalIgnoreCase);
            if (idx >= 0 && idx + 17 <= path.Length)
                return path.Substring(idx, 17).ToLowerInvariant();
            return path.GetHashCode().ToString("X");
        }

        private static List<HidEndpoint> EnumerateHidEndpoints()
        {
            var list = new List<HidEndpoint>();
            Guid hidGuid;
            HidD_GetHidGuid(out hidGuid);
            IntPtr devInfo = SetupDiGetClassDevs(ref hidGuid, IntPtr.Zero, IntPtr.Zero, DIGCF_PRESENT | DIGCF_DEVICEINTERFACE);
            if (devInfo == IntPtr.Zero || devInfo == (IntPtr)(-1)) return list;

            try
            {
                var ifData = new SP_DEVICE_INTERFACE_DATA();
                ifData.cbSize = (uint)Marshal.SizeOf(ifData);
                for (uint i = 0; SetupDiEnumDeviceInterfaces(devInfo, IntPtr.Zero, ref hidGuid, i, ref ifData); i++)
                {
                    uint req = 0;
                    SetupDiGetDeviceInterfaceDetail(devInfo, ref ifData, IntPtr.Zero, 0, out req, IntPtr.Zero);
                    if (req == 0) continue;
                    IntPtr buf = Marshal.AllocHGlobal((int)req);
                    try
                    {
                        Marshal.WriteInt32(buf, IntPtr.Size == 8 ? 8 : 6);
                        if (SetupDiGetDeviceInterfaceDetail(devInfo, ref ifData, buf, req, out req, IntPtr.Zero))
                        {
                            string path = Marshal.PtrToStringAuto(IntPtr.Add(buf, 4));
                            // Open with 0 access just to read caps & strings (works even for exclusive kbd/mouse)
                            using (var h = CreateFile(path, 0, FILE_SHARE_READ | FILE_SHARE_WRITE, IntPtr.Zero, OPEN_EXISTING, 0, IntPtr.Zero))
                            {
                                if (!h.IsInvalid)
                                {
                                    var ep = new HidEndpoint { Path = path };
                                    var prod = new StringBuilder(128);
                                    var mfg = new StringBuilder(128);
                                    if (HidD_GetProductString(h, prod, 256)) ep.Product = prod.ToString();
                                    if (HidD_GetManufacturerString(h, mfg, 256)) ep.Manufacturer = mfg.ToString();

                                    IntPtr pp;
                                    if (HidD_GetPreparsedData(h, out pp))
                                    {
                                        HIDP_CAPS caps;
                                        if (HidP_GetCaps(pp, out caps) == HIDP_STATUS_SUCCESS)
                                        {
                                            ep.UsagePage = caps.UsagePage;
                                            ep.Usage = caps.Usage;
                                            ep.InLen = caps.InputReportByteLength;
                                            ep.OutLen = caps.OutputReportByteLength;
                                        }
                                        HidD_FreePreparsedData(pp);
                                    }
                                    list.Add(ep);
                                }
                            }
                        }
                    }
                    finally
                    {
                        Marshal.FreeHGlobal(buf);
                    }
                }
            }
            finally
            {
                SetupDiDestroyDeviceInfoList(devInfo);
            }
            return list;
        }

        private static bool WriteHidOverlapped(SafeFileHandle h, byte[] data, int timeoutMs)
        {
            IntPtr ovPtr = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(NativeOverlapped)));
            try
            {
                using (var ev = new ManualResetEvent(false))
                {
                    var ov = new NativeOverlapped { EventHandle = ev.SafeWaitHandle.DangerousGetHandle() };
                    Marshal.StructureToPtr(ov, ovPtr, false);
                    uint written;
                    if (WriteFile(h, data, (uint)data.Length, out written, ovPtr))
                        return true;
                    if (Marshal.GetLastWin32Error() != ERROR_IO_PENDING)
                        return false;
                    if (ev.WaitOne(timeoutMs))
                    {
                        uint tr;
                        return GetOverlappedResult(h, ovPtr, out tr, false);
                    }
                    CancelIoEx(h.DangerousGetHandle(), ovPtr);
                    uint dummy;
                    GetOverlappedResult(h, ovPtr, out dummy, true);
                    return false;
                }
            }
            finally
            {
                Marshal.FreeHGlobal(ovPtr);
            }
        }

        private static int ReadHidOverlapped(SafeFileHandle h, byte[] buf, int timeoutMs)
        {
            IntPtr ovPtr = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(NativeOverlapped)));
            try
            {
                using (var ev = new ManualResetEvent(false))
                {
                    var ov = new NativeOverlapped { EventHandle = ev.SafeWaitHandle.DangerousGetHandle() };
                    Marshal.StructureToPtr(ov, ovPtr, false);
                    uint read;
                    if (ReadFile(h, buf, (uint)buf.Length, out read, ovPtr))
                        return (int)read;
                    if (Marshal.GetLastWin32Error() != ERROR_IO_PENDING)
                        return -1;
                    if (ev.WaitOne(timeoutMs))
                    {
                        uint tr;
                        if (GetOverlappedResult(h, ovPtr, out tr, false))
                            return (int)tr;
                        return -1;
                    }
                    CancelIoEx(h.DangerousGetHandle(), ovPtr);
                    uint dummy;
                    GetOverlappedResult(h, ovPtr, out dummy, true);
                    return -1;
                }
            }
            finally
            {
                Marshal.FreeHGlobal(ovPtr);
            }
        }

        #region Logitech HID++ 2.0
        private static List<DeviceInfo> QueryLogitechDevices(string path, DateTime now)
        {
            var list = new List<DeviceInfo>();
            using (var h = CreateFile(path, GENERIC_READ | GENERIC_WRITE, FILE_SHARE_READ | FILE_SHARE_WRITE, IntPtr.Zero, OPEN_EXISTING, FILE_FLAG_OVERLAPPED, IntPtr.Zero))
            {
                if (h.IsInvalid) return list;
                foreach (byte devIdx in new byte[] { 0x01, 0x02, 0x03, 0xFF })
                {
                    // Check UnifiedBattery (0x1004) or BatteryStatus (0x1000)
                    byte featUnified = GetLogiFeatureIndex(h, devIdx, 0x1004);
                    byte featLegacy = (featUnified == 0) ? GetLogiFeatureIndex(h, devIdx, 0x1000) : (byte)0;
                    if (featUnified == 0 && featLegacy == 0) continue;

                    int? percent = null;
                    bool charging = false;
                    if (featUnified != 0)
                    {
                        byte[] resp = SendLogiCommand(h, devIdx, featUnified, 1, null);
                        if (resp != null && resp[2] == featUnified)
                        {
                            percent = resp[4];
                            charging = (resp[6] == 1 || resp[6] == 2 || resp[6] == 3 || resp[6] == 4);
                        }
                    }
                    else if (featLegacy != 0)
                    {
                        byte[] resp = SendLogiCommand(h, devIdx, featLegacy, 0, null);
                        if (resp != null && resp[2] == featLegacy)
                        {
                            percent = resp[4];
                            charging = (resp[6] == 1 || resp[6] == 2 || resp[6] == 3);
                        }
                    }

                    if (!percent.HasValue) continue;

                    // Query DeviceNameType (0x0005)
                    string name = "Logitech 无线设备";
                    DeviceCategory cat = DeviceCategory.Mouse;
                    byte featName = GetLogiFeatureIndex(h, devIdx, 0x0005);
                    if (featName != 0)
                    {
                        byte[] lenResp = SendLogiCommand(h, devIdx, featName, 0, null);
                        if (lenResp != null && lenResp[2] == featName)
                        {
                            int nameLen = lenResp[4];
                            if (nameLen > 0 && nameLen <= 64)
                            {
                                var sb = new StringBuilder();
                                for (int offset = 0; offset < nameLen; offset += 16)
                                {
                                    byte[] chunk = SendLogiCommand(h, devIdx, featName, 1, new byte[] { (byte)offset });
                                    if (chunk == null || chunk[2] != featName) break;
                                    int take = Math.Min(16, nameLen - offset);
                                    sb.Append(Encoding.UTF8.GetString(chunk, 4, take));
                                }
                                string parsed = sb.ToString().Trim('\0', ' ');
                                if (!string.IsNullOrEmpty(parsed)) name = parsed;
                            }
                        }
                        byte[] typeResp = SendLogiCommand(h, devIdx, featName, 2, null);
                        if (typeResp != null && typeResp[2] == featName)
                        {
                            byte t = typeResp[4];
                            if (t == 0 || t == 2) cat = DeviceCategory.Keyboard;
                            else if (t == 8) cat = DeviceCategory.Headset;
                            else cat = DeviceCategory.Mouse;
                        }
                    }

                    list.Add(new DeviceInfo
                    {
                        Id = "logi_" + devIdx + "_" + name,
                        Name = name,
                        Category = cat,
                        ConnectionType = (devIdx == 0xFF) ? "有线" : "2.4G",
                        IsConnected = true,
                        BatteryPercent = Math.Max(0, Math.Min(100, percent.Value)),
                        IsCharging = charging,
                        LastUpdated = now
                    });

                    if (devIdx == 0xFF) break;
                }
            }
            return list;
        }

        private static byte GetLogiFeatureIndex(SafeFileHandle h, byte devIdx, ushort featureId)
        {
            byte[] resp = SendLogiCommand(h, devIdx, 0x00, 0, new byte[] { (byte)(featureId >> 8), (byte)(featureId & 0xFF) });
            if (resp != null && resp[2] == 0x00 && resp[4] != 0)
                return resp[4];
            return 0;
        }

        private static byte[] SendLogiCommand(SafeFileHandle h, byte devIdx, byte featIdx, byte funcId, byte[] args)
        {
            const byte swId = 0x0A;
            byte[] req = new byte[20];
            req[0] = 0x11;
            req[1] = devIdx;
            req[2] = featIdx;
            req[3] = (byte)(((funcId & 0x0F) << 4) | swId);
            if (args != null)
            {
                Array.Copy(args, 0, req, 4, Math.Min(args.Length, 16));
            }
            if (!WriteHidOverlapped(h, req, 200)) return null;

            DateTime deadline = DateTime.UtcNow.AddMilliseconds(220);
            while (DateTime.UtcNow < deadline)
            {
                byte[] resp = new byte[20];
                int waitMs = Math.Max(15, (int)(deadline - DateTime.UtcNow).TotalMilliseconds);
                int n = ReadHidOverlapped(h, resp, waitMs);
                if (n <= 0) break;
                if (n < 7) continue;
                if (resp[1] == devIdx && ((resp[3] & 0x0F) == swId || resp[2] == 0xFF))
                {
                    if (resp[2] == 0xFF) return null;
                    return resp;
                }
            }
            return null;
        }
        #endregion

        #region Alienware AW920H
        private static int _awMissedPolls = 0;
        private static int? _awLastBattery = null;
        private static bool _awLastCharging = false;

        private static bool TryReadAwInputReport07(SafeFileHandle h, out int battery, out bool charging)
        {
            battery = 0;
            charging = false;
            byte[] inRep = new byte[62];
            inRep[0] = 0x07;
            if (HidD_GetInputReport(h, inRep, inRep.Length))
            {
                if (inRep[0] == 0x07 && inRep[1] == 0xC0 && inRep[2] == 0x0A)
                {
                    int pct = inRep[6];
                    if (pct > 0 && pct <= 100)
                    {
                        battery = pct;
                        charging = (inRep[7] == 1);
                        return true;
                    }
                }
            }
            return false;
        }

        private static DeviceInfo QueryAlienwareAW920H(string path, DateTime now)
        {
            bool gotReply = false;
            int? battery = null;
            bool charging = false;

            using (var h = CreateFile(path, GENERIC_READ | GENERIC_WRITE, FILE_SHARE_READ | FILE_SHARE_WRITE, IntPtr.Zero, OPEN_EXISTING, FILE_FLAG_OVERLAPPED, IntPtr.Zero))
            {
                if (!h.IsInvalid)
                {
                    int b0; bool c0;
                    if (TryReadAwInputReport07(h, out b0, out c0))
                    {
                        gotReply = true;
                        battery = b0;
                        charging = c0;
                    }
                    else
                    {
                        // Send 06 C0 0A to refresh dongle cache, check 08 C0 09, then re-read Report 07
                        byte[] req = new byte[62];
                        req[0] = 0x06;
                        req[1] = 0xC0;
                        req[2] = 0x0A;
                        byte xor = 0;
                        for (int i = 0; i < 61; i++) xor ^= req[i];
                        req[61] = xor;

                        if (WriteHidOverlapped(h, req, 200))
                        {
                            DateTime deadline = DateTime.UtcNow.AddMilliseconds(350);
                            while (DateTime.UtcNow < deadline)
                            {
                                byte[] resp = new byte[62];
                                int waitMs = Math.Max(20, (int)(deadline - DateTime.UtcNow).TotalMilliseconds);
                                int n = ReadHidOverlapped(h, resp, waitMs);
                                if (n <= 0) break;
                                if (n >= 8 && resp[0] == 0x08 && resp[1] == 0xC0 && resp[2] == 0x09)
                                {
                                    int pct = resp[6];
                                    if (pct > 0 && pct <= 100)
                                    {
                                        gotReply = true;
                                        battery = pct;
                                        charging = (resp[5] == 1);
                                    }
                                    break;
                                }
                            }
                            if (!gotReply && TryReadAwInputReport07(h, out b0, out c0))
                            {
                                gotReply = true;
                                battery = b0;
                                charging = c0;
                            }
                        }
                    }
                }
            }

            if (gotReply)
            {
                _awMissedPolls = 0;
                _awLastBattery = battery;
                _awLastCharging = charging;
            }
            else
            {
                _awMissedPolls++;
            }

            bool connected = gotReply || (_awLastBattery.HasValue && _awMissedPolls < 4);
            int? displayBattery = gotReply ? battery : (connected ? _awLastBattery : null);
            bool displayCharging = gotReply ? charging : (connected ? _awLastCharging : false);

            return new DeviceInfo
            {
                Id = "aw920h_413c_a515",
                Name = "Alienware AW920H",
                Category = DeviceCategory.Headset,
                ConnectionType = "2.4G",
                IsConnected = connected,
                BatteryPercent = displayBattery,
                IsCharging = displayCharging,
                LastUpdated = now
            };
        }
        #endregion

        #region Windows PnP / Bluetooth Battery
        private static List<DeviceInfo> QueryPnpBatteryDevices(DateTime now)
        {
            var list = new List<DeviceInfo>();
            IntPtr devInfo = SetupDiGetClassDevs(IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, DIGCF_PRESENT | DIGCF_ALLCLASSES);
            if (devInfo == IntPtr.Zero || devInfo == (IntPtr)(-1)) return list;

            var keyBattery = new DEVPROPKEY { fmtid = new Guid("104EA319-6EE2-4701-BD47-8DDBF425BBE5"), pid = 2 };
            var keyFriendly = new DEVPROPKEY { fmtid = new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"), pid = 14 }; // DEVPKEY_Device_FriendlyName
            var keyDesc = new DEVPROPKEY { fmtid = new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"), pid = 2 };      // DEVPKEY_Device_DeviceDesc

            try
            {
                var devData = new SP_DEVINFO_DATA();
                devData.cbSize = (uint)Marshal.SizeOf(devData);
                byte[] buf = new byte[512];

                for (uint i = 0; SetupDiEnumDeviceInfo(devInfo, i, ref devData); i++)
                {
                    uint propType, req;
                    if (SetupDiGetDeviceProperty(devInfo, ref devData, ref keyBattery, out propType, buf, (uint)buf.Length, out req, 0) && req >= 1)
                    {
                        int pct = buf[0];
                        if (pct < 0 || pct > 100) continue;

                        string name = ReadPropString(devInfo, ref devData, ref keyFriendly)
                                   ?? ReadPropString(devInfo, ref devData, ref keyDesc)
                                   ?? "蓝牙外设";

                        DeviceCategory cat = DeviceCategory.Other;
                        string lower = name.ToLowerInvariant();
                        if (lower.Contains("head") || lower.Contains("ear") || lower.Contains("pod") || lower.Contains("audio") || lower.Contains("耳机"))
                            cat = DeviceCategory.Headset;
                        else if (lower.Contains("mouse") || lower.Contains("鼠标"))
                            cat = DeviceCategory.Mouse;
                        else if (lower.Contains("key") || lower.Contains("kbd") || lower.Contains("键盘"))
                            cat = DeviceCategory.Keyboard;

                        list.Add(new DeviceInfo
                        {
                            Id = "bt_" + name,
                            Name = name,
                            Category = cat,
                            ConnectionType = "蓝牙",
                            IsConnected = true,
                            BatteryPercent = pct,
                            IsCharging = false,
                            LastUpdated = now
                        });
                    }
                }
            }
            finally
            {
                SetupDiDestroyDeviceInfoList(devInfo);
            }
            return list;
        }

        private static string ReadPropString(IntPtr devInfo, ref SP_DEVINFO_DATA devData, ref DEVPROPKEY key)
        {
            byte[] buf = new byte[512];
            uint propType, req;
            if (SetupDiGetDeviceProperty(devInfo, ref devData, ref key, out propType, buf, (uint)buf.Length, out req, 0) && req >= 2)
            {
                return Encoding.Unicode.GetString(buf, 0, (int)req).TrimEnd('\0');
            }
            return null;
        }
        #endregion
    }
}
