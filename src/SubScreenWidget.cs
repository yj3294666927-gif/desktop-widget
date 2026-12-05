// SubScreenWidget (HUB) - 极简半透明迷你副屏与桌面快捷悬浮胶囊
// 核心功能：副屏黑幕遮罩 / 副屏真熄屏与恢复 / 主副屏独立亮度 / 悬停滚轮调音+中键静音 / 迷你媒体切歌 / 定时关机 / 游戏模式与恢复服务
// 兼容 Windows 自带 .NET Framework 4.x (C# 5.0 / csc.exe) 零外部依赖编译
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Threading;
using Microsoft.Win32;
using WF = System.Windows.Forms;
using SD = System.Drawing;
using WColor = System.Windows.Media.Color;
using WSolidColorBrush = System.Windows.Media.SolidColorBrush;

namespace SubScreenWidgetApp
{
    // ───────────────────────── Win32 原生 API ─────────────────────────
    internal static class Native
    {
        public const int GWL_EXSTYLE = -20;
        public const int GWLP_HWNDPARENT = -8;
        public const int WS_EX_TRANSPARENT = 0x00000020;
        public const int WS_EX_TOOLWINDOW = 0x00000080;
        public const int WS_EX_NOACTIVATE = 0x08000000;
        public const int WS_EX_LAYERED = 0x00080000;

        public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        public static readonly IntPtr HWND_NOTOPMOST = new IntPtr(-2);
        public static readonly IntPtr HWND_BOTTOM = new IntPtr(1);
        public const uint SWP_NOSIZE = 0x0001;
        public const uint SWP_NOMOVE = 0x0002;
        public const uint SWP_NOZORDER = 0x0004;
        public const uint SWP_NOACTIVATE = 0x0010;
        public const uint SWP_SHOWWINDOW = 0x0040;

        public const int WM_WINDOWPOSCHANGING = 0x0046;
        public const int WM_HOTKEY = 0x0312;
        public const uint MOD_ALT = 0x0001;
        public const uint MOD_CONTROL = 0x0002;
        public const uint MOD_NOREPEAT = 0x4000;
        public const uint GA_ROOT = 2;

        public const byte VK_VOLUME_MUTE = 0xAD;
        public const byte VK_VOLUME_DOWN = 0xAE;
        public const byte VK_VOLUME_UP = 0xAF;
        public const byte VK_MEDIA_NEXT_TRACK = 0xB0;
        public const byte VK_MEDIA_PREV_TRACK = 0xB1;
        public const byte VK_MEDIA_PLAY_PAUSE = 0xB3;
        public const uint KEYEVENTF_KEYUP = 0x0002;

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT { public int Left, Top, Right, Bottom; }

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT { public int X, Y; }

        [StructLayout(LayoutKind.Sequential)]
        public struct WINDOWPOS
        {
            public IntPtr hwnd;
            public IntPtr hwndInsertAfter;
            public int x;
            public int y;
            public int cx;
            public int cy;
            public uint flags;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        public struct MONITORINFOEX
        {
            public int cbSize;
            public RECT rcMonitor;
            public RECT rcWork;
            public uint dwFlags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string szDevice;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        public struct PHYSICAL_MONITOR
        {
            public IntPtr hPhysicalMonitor;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string szPhysicalMonitorDescription;
        }

        // ── Windows 原生 CCD (Connecting and Configuring Displays) 显示拓扑结构 ──
        public const uint QDC_ONLY_ACTIVE_PATHS = 0x00000002;
        public const uint DISPLAYCONFIG_PATH_ACTIVE = 0x00000001;
        public const uint DISPLAYCONFIG_PATH_MODE_IDX_INVALID = 0xFFFFFFFF;
        public const uint SDC_TOPOLOGY_EXTEND = 0x00000004;
        public const uint SDC_USE_SUPPLIED_DISPLAY_CONFIG = 0x00000020;
        public const uint SDC_APPLY = 0x00000080;
        public const uint SDC_SAVE_TO_DATABASE = 0x00000200;
        public const uint SDC_ALLOW_CHANGES = 0x00000400;

        [StructLayout(LayoutKind.Sequential)]
        public struct LUID { public uint LowPart; public int HighPart; }

        [StructLayout(LayoutKind.Sequential)]
        public struct DISPLAYCONFIG_PATH_SOURCE_INFO
        {
            public LUID adapterId;
            public uint id;
            public uint modeInfoIdx;
            public uint statusFlags;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct DISPLAYCONFIG_PATH_TARGET_INFO
        {
            public LUID adapterId;
            public uint id;
            public uint modeInfoIdx;
            public uint outputTechnology;
            public uint rotation;
            public uint scaling;
            public uint refreshNum;
            public uint refreshDen;
            public uint scanLineOrdering;
            [MarshalAs(UnmanagedType.Bool)] public bool targetAvailable;
            public uint statusFlags;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct DISPLAYCONFIG_PATH_INFO
        {
            public DISPLAYCONFIG_PATH_SOURCE_INFO sourceInfo;
            public DISPLAYCONFIG_PATH_TARGET_INFO targetInfo;
            public uint flags;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct DISPLAYCONFIG_MODE_INFO
        {
            public uint infoType;
            public uint id;
            public LUID adapterId;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 48)]
            public byte[] pad;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct DISPLAYCONFIG_DEVICE_INFO_HEADER
        {
            public int type;
            public uint size;
            public LUID adapterId;
            public uint id;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct DISPLAYCONFIG_SOURCE_DEVICE_NAME
        {
            public DISPLAYCONFIG_DEVICE_INFO_HEADER header;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string viewGdiDeviceName;
        }

        public delegate bool MonitorEnumProc(IntPtr hMonitor, IntPtr hdc, ref RECT lprc, IntPtr dwData);

        [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr hWnd, int nIndex);
        [DllImport("user32.dll")] public static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);
        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")] private static extern IntPtr SetWindowLongPtr64(IntPtr hWnd, int nIndex, IntPtr dwNewLong);
        [DllImport("user32.dll", EntryPoint = "SetWindowLongW")] private static extern IntPtr SetWindowLong32(IntPtr hWnd, int nIndex, IntPtr dwNewLong);
        [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);
        [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);
        [DllImport("user32.dll")] public static extern bool GetCursorPos(out POINT lpPoint);
        [DllImport("user32.dll")] public static extern IntPtr WindowFromPoint(POINT point);
        [DllImport("user32.dll")] public static extern IntPtr GetAncestor(IntPtr hwnd, uint gaFlags);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindow(string lpClassName, string lpWindowName);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);
        [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        public static IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong)
        {
            return IntPtr.Size == 8 ? SetWindowLongPtr64(hWnd, nIndex, dwNewLong) : SetWindowLong32(hWnd, nIndex, dwNewLong);
        }
        [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);
        [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr hWnd, int id);
        [DllImport("user32.dll")] public static extern bool EnumDisplayMonitors(IntPtr hdc, IntPtr lprc, MonitorEnumProc lpfn, IntPtr dwData);
        [DllImport("user32.dll", CharSet = CharSet.Auto)] public static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFOEX lpmi);
        [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr hIcon);
        [DllImport("user32.dll")] public static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

        [DllImport("dxva2.dll", SetLastError = true)] public static extern bool GetNumberOfPhysicalMonitorsFromHMONITOR(IntPtr hMonitor, out uint count);
        [DllImport("dxva2.dll", SetLastError = true)] public static extern bool GetPhysicalMonitorsFromHMONITOR(IntPtr hMonitor, uint size, [Out] PHYSICAL_MONITOR[] array);
        [DllImport("dxva2.dll", SetLastError = true)] public static extern bool DestroyPhysicalMonitors(uint size, PHYSICAL_MONITOR[] array);
        [DllImport("dxva2.dll", SetLastError = true)] public static extern bool GetMonitorBrightness(IntPtr hMonitor, out uint min, out uint cur, out uint max);
        [DllImport("dxva2.dll", SetLastError = true)] public static extern bool SetMonitorBrightness(IntPtr hMonitor, uint newBrightness);
        [DllImport("dxva2.dll", SetLastError = true)] public static extern bool SetVCPFeature(IntPtr hMonitor, byte bVCPCode, uint dwNewValue);

        [DllImport("user32.dll")] public static extern int GetDisplayConfigBufferSizes(uint flags, out uint numPathArrayElements, out uint numModeInfoArrayElements);
        [DllImport("user32.dll")] public static extern int QueryDisplayConfig(uint flags, ref uint numPathArrayElements, [Out] DISPLAYCONFIG_PATH_INFO[] pathArray, ref uint numModeInfoArrayElements, [Out] DISPLAYCONFIG_MODE_INFO[] modeInfoArray, IntPtr currentTopologyId);
        [DllImport("user32.dll")] public static extern int SetDisplayConfig(uint numPathArrayElements, [In] DISPLAYCONFIG_PATH_INFO[] pathArray, uint numModeInfoArrayElements, [In] DISPLAYCONFIG_MODE_INFO[] modeInfoArray, uint flags);
        [DllImport("user32.dll")] public static extern int DisplayConfigGetDeviceInfo(ref DISPLAYCONFIG_SOURCE_DEVICE_NAME requestPacket);

        public static void SendMediaKey(byte vk)
        {
            keybd_event(vk, 0, 0, UIntPtr.Zero);
            keybd_event(vk, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
        }
    }

    // ───────────────────────── Windows Core Audio 精确音量控制 ─────────────────────────
    internal static class SystemAudio
    {
        [ComImport]
        [Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
        private class MMDeviceEnumeratorCom { }

        [ComImport]
        [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDeviceEnumerator
        {
            int EnumAudioEndpoints(int dataFlow, int dwStateMask, out IntPtr ppDevices);
            int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice ppEndpoint);
        }

        [ComImport]
        [Guid("D666063F-1587-4E43-81F1-B948E807363F")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDevice
        {
            int Activate(ref Guid iid, int dwClsCtx, IntPtr pActivationParams, [MarshalAs(UnmanagedType.IUnknown)] out object ppInterface);
        }

        [ComImport]
        [Guid("5CDF2C82-841E-4546-9722-0CF74078229A")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioEndpointVolume
        {
            int RegisterControlChangeNotify(IntPtr pNotify);
            int UnregisterControlChangeNotify(IntPtr pNotify);
            int GetChannelCount(out uint pnChannelCount);
            int SetMasterVolumeLevel(float fLevelDB, ref Guid pguidEventContext);
            int SetMasterVolumeLevelScalar(float fLevel, ref Guid pguidEventContext);
            int GetMasterVolumeLevel(out float pfLevelDB);
            int GetMasterVolumeLevelScalar(out float pfLevel);
            int SetChannelVolumeLevel(uint nChannel, float fLevelDB, ref Guid pguidEventContext);
            int SetChannelVolumeLevelScalar(uint nChannel, float fLevel, ref Guid pguidEventContext);
            int GetChannelVolumeLevel(uint nChannel, out float pfLevelDB);
            int GetChannelVolumeLevelScalar(uint nChannel, out float pfLevel);
            int SetMute([MarshalAs(UnmanagedType.Bool)] bool bMute, ref Guid pguidEventContext);
            int GetMute([MarshalAs(UnmanagedType.Bool)] out bool pbMute);
        }

        private static IAudioEndpointVolume GetEndpointVolume()
        {
            IMMDeviceEnumerator en = null;
            IMMDevice dev = null;
            try
            {
                en = (IMMDeviceEnumerator)new MMDeviceEnumeratorCom();
                // eRender = 0, eMultimedia = 1
                if (en.GetDefaultAudioEndpoint(0, 1, out dev) != 0 || dev == null) return null;
                Guid iid = typeof(IAudioEndpointVolume).GUID;
                object obj;
                if (dev.Activate(ref iid, 23, IntPtr.Zero, out obj) != 0) return null;
                return obj as IAudioEndpointVolume;
            }
            catch { return null; }
            finally
            {
                if (dev != null) try { Marshal.ReleaseComObject(dev); } catch { }
                if (en != null) try { Marshal.ReleaseComObject(en); } catch { }
            }
        }

        public static bool TryGetVolume(out int percent, out bool muted)
        {
            percent = 50;
            muted = false;
            var vol = GetEndpointVolume();
            if (vol == null) return false;
            try
            {
                float scalar;
                if (vol.GetMasterVolumeLevelScalar(out scalar) == 0)
                    percent = (int)Math.Round(scalar * 100.0f);
                vol.GetMute(out muted);
                return true;
            }
            catch { return false; }
            finally { try { Marshal.ReleaseComObject(vol); } catch { } }
        }

        public static bool StepVolume(int deltaPercent, out int newPercent, out bool muted)
        {
            newPercent = 50;
            muted = false;
            var vol = GetEndpointVolume();
            if (vol == null)
            {
                Native.SendMediaKey(deltaPercent > 0 ? Native.VK_VOLUME_UP : Native.VK_VOLUME_DOWN);
                return false;
            }
            try
            {
                float scalar;
                vol.GetMasterVolumeLevelScalar(out scalar);
                int cur = (int)Math.Round(scalar * 100.0f);
                int next = cur + deltaPercent;
                if (next < 0) next = 0;
                if (next > 100) next = 100;
                Guid ctx = Guid.Empty;
                vol.SetMasterVolumeLevelScalar(next / 100.0f, ref ctx);
                // 调高音量时自动取消静音
                if (deltaPercent > 0) vol.SetMute(false, ref ctx);
                vol.GetMute(out muted);
                newPercent = next;
                return true;
            }
            catch
            {
                Native.SendMediaKey(deltaPercent > 0 ? Native.VK_VOLUME_UP : Native.VK_VOLUME_DOWN);
                return false;
            }
            finally { try { Marshal.ReleaseComObject(vol); } catch { } }
        }

        public static bool ToggleMute(out int curPercent, out bool isNowMuted)
        {
            curPercent = 50;
            isNowMuted = false;
            var vol = GetEndpointVolume();
            if (vol == null)
            {
                Native.SendMediaKey(Native.VK_VOLUME_MUTE);
                return false;
            }
            try
            {
                bool curMute;
                vol.GetMute(out curMute);
                Guid ctx = Guid.Empty;
                vol.SetMute(!curMute, ref ctx);
                float scalar;
                vol.GetMasterVolumeLevelScalar(out scalar);
                curPercent = (int)Math.Round(scalar * 100.0f);
                isNowMuted = !curMute;
                return true;
            }
            catch
            {
                Native.SendMediaKey(Native.VK_VOLUME_MUTE);
                return false;
            }
            finally { try { Marshal.ReleaseComObject(vol); } catch { } }
        }
    }

    // ───────────────────────── 日志与持久化配置 ─────────────────────────
    internal static class AppLog
    {
        private static readonly string LogPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "widget.log");
        private static readonly object Sync = new object();

        public static void Write(string msg)
        {
            try
            {
                lock (Sync)
                {
                    File.AppendAllText(LogPath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss ") + msg + Environment.NewLine, Encoding.UTF8);
                }
            }
            catch { }
        }
    }

    public class WidgetConfig
    {
        public double WindowLeft = -99999;
        public double WindowTop = -99999;
        public double IdleOpacity = 0.0; // 默认 0% 全透明隐身，鼠标触碰浮现，不污染壁纸
        public bool Topmost = false; // 默认仅桌面悬浮，不显示在任何应用窗口之上
        public bool HotkeysEnabled = true;
        public int PrimaryBrightness = 80;
        public int SecondaryBrightness = 100;
        public long ShutdownTargetUtcTicks = 0; // 定时关机目标 UTC Ticks，0 表示未启用
        public string GameModeScript = @"D:\geminai\04_脚本与工具_Scripts\游戏模式\游戏模式.bat";
        public string RestoreServiceScript = @"D:\geminai\04_脚本与工具_Scripts\游戏模式\恢复服务.bat";

        public static string FilePath
        {
            get { return System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config.json"); }
        }

        public static WidgetConfig Load()
        {
            var cfg = new WidgetConfig();
            try
            {
                if (File.Exists(FilePath))
                {
                    string json = File.ReadAllText(FilePath, Encoding.UTF8);
                    var ser = new JavaScriptSerializer();
                    var loaded = ser.Deserialize<WidgetConfig>(json);
                    if (loaded != null) cfg = loaded;
                }
            }
            catch (Exception ex) { AppLog.Write("加载配置失败: " + ex.Message); }
            if (cfg.IdleOpacity < 0.0 || cfg.IdleOpacity > 0.90) cfg.IdleOpacity = 0.0;
            if (string.IsNullOrEmpty(cfg.GameModeScript))
                cfg.GameModeScript = @"D:\geminai\04_脚本与工具_Scripts\游戏模式\游戏模式.bat";
            if (string.IsNullOrEmpty(cfg.RestoreServiceScript))
                cfg.RestoreServiceScript = @"D:\geminai\04_脚本与工具_Scripts\游戏模式\恢复服务.bat";
            // 过期定时自动归零
            if (cfg.ShutdownTargetUtcTicks > 0 && new DateTime(cfg.ShutdownTargetUtcTicks, DateTimeKind.Utc) <= DateTime.UtcNow)
                cfg.ShutdownTargetUtcTicks = 0;
            return cfg;
        }

        public void Save()
        {
            try
            {
                var ser = new JavaScriptSerializer();
                File.WriteAllText(FilePath, ser.Serialize(this), Encoding.UTF8);
            }
            catch (Exception ex) { AppLog.Write("保存配置失败: " + ex.Message); }
        }
    }

    // ───────────────────────── 显示器拓扑与 DDC/CI 亮度管理 ─────────────────────────
    internal class MonitorEntry
    {
        public IntPtr HMonitor;
        public string DeviceName;
        public bool IsPrimary;
        public Native.RECT Bounds;
        public bool SupportsDdc;
        public int CurrentBrightness = 80;
    }

    internal static class MonitorManager
    {
        private static DateTime lastTopologySwitchUtc = DateTime.MinValue;

        /// <summary>
        /// 枚举显示器。默认不探测 DDC/CI 硬件总线，防止周期轮询反复唤醒显卡与副屏导致背光闪烁！
        /// </summary>
        public static List<MonitorEntry> Enumerate(bool probeDdc)
        {
            var list = new List<MonitorEntry>();
            Native.EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, delegate (IntPtr hMon, IntPtr hdc, ref Native.RECT rc, IntPtr data)
            {
                var mi = new Native.MONITORINFOEX();
                mi.cbSize = Marshal.SizeOf(typeof(Native.MONITORINFOEX));
                if (Native.GetMonitorInfo(hMon, ref mi))
                {
                    var item = new MonitorEntry();
                    item.HMonitor = hMon;
                    item.DeviceName = mi.szDevice;
                    item.IsPrimary = (mi.dwFlags & 1) != 0;
                    item.Bounds = mi.rcMonitor;
                    if (probeDdc)
                    {
                        int cur;
                        item.SupportsDdc = TryGetDdcBrightness(hMon, out cur);
                        item.CurrentBrightness = item.SupportsDdc ? cur : 100;
                    }
                    else
                    {
                        item.SupportsDdc = false;
                        item.CurrentBrightness = 100;
                    }
                    list.Add(item);
                }
                return true;
            }, IntPtr.Zero);
            return list;
        }

        public static MonitorEntry GetPrimary(bool probeDdc)
        {
            var all = Enumerate(probeDdc);
            for (int i = 0; i < all.Count; i++) if (all[i].IsPrimary) return all[i];
            return all.Count > 0 ? all[0] : null;
        }

        public static MonitorEntry GetSecondary(bool probeDdc)
        {
            var all = Enumerate(probeDdc);
            for (int i = 0; i < all.Count; i++) if (!all[i].IsPrimary) return all[i];
            return null;
        }

        public static bool TryGetDdcBrightness(IntPtr hMon, out int percent)
        {
            percent = 100;
            uint count = 0;
            if (!Native.GetNumberOfPhysicalMonitorsFromHMONITOR(hMon, out count) || count == 0) return false;
            var arr = new Native.PHYSICAL_MONITOR[count];
            if (!Native.GetPhysicalMonitorsFromHMONITOR(hMon, count, arr)) return false;
            bool ok = false;
            try
            {
                uint mn, cr, mx;
                if (Native.GetMonitorBrightness(arr[0].hPhysicalMonitor, out mn, out cr, out mx) && mx > mn)
                {
                    percent = (int)Math.Round((cr - mn) * 100.0 / (mx - mn));
                    ok = true;
                }
            }
            finally { Native.DestroyPhysicalMonitors(count, arr); }
            return ok;
        }

        public static bool TrySetDdcBrightness(IntPtr hMon, int percent)
        {
            if (percent < 0) percent = 0;
            if (percent > 100) percent = 100;
            uint count = 0;
            if (!Native.GetNumberOfPhysicalMonitorsFromHMONITOR(hMon, out count) || count == 0) return false;
            var arr = new Native.PHYSICAL_MONITOR[count];
            if (!Native.GetPhysicalMonitorsFromHMONITOR(hMon, count, arr)) return false;
            bool ok = false;
            try
            {
                uint mn, cr, mx;
                if (Native.GetMonitorBrightness(arr[0].hPhysicalMonitor, out mn, out cr, out mx) && mx > mn)
                {
                    uint target = (uint)Math.Round(mn + (mx - mn) * (percent / 100.0));
                    ok = Native.SetMonitorBrightness(arr[0].hPhysicalMonitor, target);
                }
            }
            finally { Native.DestroyPhysicalMonitors(count, arr); }
            return ok;
        }

        /// <summary>
        /// 尝试通过 VCP 0xD6 发送一次硬件 DPMS 待机/休眠指令（支持 DDC 的显示器会立刻熄灭背光，不支持则静默忽略）
        /// </summary>
        public static void TrySendMonitorStandbyVcp(IntPtr hMon)
        {
            try
            {
                uint count = 0;
                if (!Native.GetNumberOfPhysicalMonitorsFromHMONITOR(hMon, out count) || count == 0) return;
                var arr = new Native.PHYSICAL_MONITOR[count];
                if (!Native.GetPhysicalMonitorsFromHMONITOR(hMon, count, arr)) return;
                try
                {
                    // VCP 0xD6 Power Mode: 0x04 = Off (DPM), 0x05 = Hard Off
                    Native.SetVCPFeature(arr[0].hPhysicalMonitor, 0xD6, 4);
                }
                finally { Native.DestroyPhysicalMonitors(count, arr); }
            }
            catch { }
        }

        /// <summary>
        /// 使用 Windows 原生 CCD SetDisplayConfig 精确断开副屏或恢复双屏扩展（比 DisplaySwitch /internal 更精准稳定）
        /// </summary>
        public static void SetDisplayTopology(bool secondaryOff)
        {
            // 防抖 1.2 秒，避免连点造成显卡显示管线反复重协商闪烁
            if ((DateTime.UtcNow - lastTopologySwitchUtc).TotalMilliseconds < 1200) return;
            lastTopologySwitchUtc = DateTime.UtcNow;

            try
            {
                if (secondaryOff)
                {
                    // 先对副屏尝试发送一次 VCP DPMS 待机指令（兼容支持 DDC/CI 的副屏）
                    var sec = GetSecondary(false);
                    if (sec != null) TrySendMonitorStandbyVcp(sec.HMonitor);

                    if (DisconnectSecondaryViaCcd())
                    {
                        AppLog.Write("已通过原生 CCD SetDisplayConfig 精准断开副屏信号");
                        return;
                    }
                    // 兜底：若 CCD 失败则降级 DisplaySwitch /internal
                    Process.Start(new ProcessStartInfo("DisplaySwitch.exe", "/internal") { UseShellExecute = true });
                    AppLog.Write("CCD 回退切换: DisplaySwitch.exe /internal");
                }
                else
                {
                    int res = Native.SetDisplayConfig(0, null, 0, null,
                        Native.SDC_APPLY | Native.SDC_TOPOLOGY_EXTEND | Native.SDC_ALLOW_CHANGES);
                    if (res == 0)
                    {
                        AppLog.Write("已通过原生 CCD SetDisplayConfig 恢复双屏扩展");
                        return;
                    }
                    Process.Start(new ProcessStartInfo("DisplaySwitch.exe", "/extend") { UseShellExecute = true });
                    AppLog.Write("CCD 扩展回退 (err=" + res + "): DisplaySwitch.exe /extend");
                }
            }
            catch (Exception ex) { AppLog.Write("切换显示拓扑失败: " + ex.Message); }
        }

        private static bool DisconnectSecondaryViaCcd()
        {
            var pri = GetPrimary(false);
            if (pri == null || string.IsNullOrEmpty(pri.DeviceName)) return false;

            uint pc, mc;
            if (Native.GetDisplayConfigBufferSizes(Native.QDC_ONLY_ACTIVE_PATHS, out pc, out mc) != 0 || pc <= 1)
                return false;

            var paths = new Native.DISPLAYCONFIG_PATH_INFO[pc];
            var modes = new Native.DISPLAYCONFIG_MODE_INFO[mc];
            if (Native.QueryDisplayConfig(Native.QDC_ONLY_ACTIVE_PATHS, ref pc, paths, ref mc, modes, IntPtr.Zero) != 0)
                return false;

            var keepPrimary = new List<Native.DISPLAYCONFIG_PATH_INFO>();
            for (int i = 0; i < pc; i++)
            {
                var sname = new Native.DISPLAYCONFIG_SOURCE_DEVICE_NAME();
                sname.header.type = 1; // DISPLAYCONFIG_DEVICE_INFO_GET_SOURCE_NAME
                sname.header.size = (uint)Marshal.SizeOf(typeof(Native.DISPLAYCONFIG_SOURCE_DEVICE_NAME));
                sname.header.adapterId = paths[i].sourceInfo.adapterId;
                sname.header.id = paths[i].sourceInfo.id;
                if (Native.DisplayConfigGetDeviceInfo(ref sname) == 0 &&
                    string.Equals(sname.viewGdiDeviceName, pri.DeviceName, StringComparison.OrdinalIgnoreCase))
                {
                    var p = paths[i];
                    p.flags |= Native.DISPLAYCONFIG_PATH_ACTIVE;
                    p.sourceInfo.modeInfoIdx = Native.DISPLAYCONFIG_PATH_MODE_IDX_INVALID;
                    p.targetInfo.modeInfoIdx = Native.DISPLAYCONFIG_PATH_MODE_IDX_INVALID;
                    keepPrimary.Add(p);
                }
            }
            if (keepPrimary.Count == 0) return false;

            var arr = keepPrimary.ToArray();
            int r = Native.SetDisplayConfig((uint)arr.Length, arr, 0, null,
                Native.SDC_APPLY | Native.SDC_USE_SUPPLIED_DISPLAY_CONFIG | Native.SDC_ALLOW_CHANGES | Native.SDC_SAVE_TO_DATABASE);
            return r == 0;
        }

        public static bool IsAutoStartEnabled()
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", false))
                    return k != null && k.GetValue("SubScreenWidget") != null;
            }
            catch { return false; }
        }

        public static void SetAutoStart(bool enable)
        {
            try
            {
                using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))
                {
                    if (k == null) return;
                    if (enable)
                    {
                        string exe = Process.GetCurrentProcess().MainModule.FileName;
                        k.SetValue("SubScreenWidget", "\"" + exe + "\"", RegistryValueKind.String);
                    }
                    else k.DeleteValue("SubScreenWidget", false);
                }
            }
            catch { }
        }
    }

    // ───────────────────────── 副屏全黑遮罩 & 柔光调暗覆盖层 ─────────────────────────
    internal class ScreenOverlayWindow : Window
    {
        private readonly bool clickThrough;
        private Native.RECT targetRect;
        private TextBlock hintLabel;

        public ScreenOverlayWindow(Native.RECT rect, bool isClickThrough, double initialOpacity, Action onDoubleClickClose)
        {
            this.targetRect = rect;
            this.clickThrough = isClickThrough;
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            Topmost = true;
            Background = new WSolidColorBrush(WColor.FromRgb(0, 0, 0));
            Left = -32000;
            Top = -32000;
            Width = 100;
            Height = 100;

            if (isClickThrough)
            {
                // 半透明柔光调暗层才需要分层透明
                AllowsTransparency = true;
                Opacity = initialOpacity;
            }
            else
            {
                // 纯黑遮罩必须使用实心不透明原生窗体（彻底规避 AMD 显卡 MPO 透明层闪烁！）
                AllowsTransparency = false;
                Cursor = Cursors.Hand;
                hintLabel = new TextBlock
                {
                    Text = "副屏黑幕中  ·  双击此处或按 Ctrl+Alt+B 唤醒",
                    Foreground = new WSolidColorBrush(WColor.FromArgb(60, 255, 255, 255)),
                    FontFamily = new System.Windows.Media.FontFamily("Microsoft YaHei UI"),
                    FontSize = 13,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Bottom,
                    Margin = new Thickness(0, 0, 0, 24),
                    IsHitTestVisible = false,
                    Visibility = Visibility.Collapsed // 平时纯黑无任何发光文字，鼠标移入才轻显提示
                };
                Content = hintLabel;
                MouseEnter += delegate { if (hintLabel != null) hintLabel.Visibility = Visibility.Visible; };
                MouseLeave += delegate { if (hintLabel != null) hintLabel.Visibility = Visibility.Collapsed; };
                MouseDoubleClick += delegate { if (onDoubleClickClose != null) onDoubleClickClose(); };
            }

            SourceInitialized += delegate
            {
                IntPtr hwnd = new WindowInteropHelper(this).Handle;
                int ex = Native.GetWindowLong(hwnd, Native.GWL_EXSTYLE);
                ex |= Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE;
                if (clickThrough) ex |= Native.WS_EX_TRANSPARENT | Native.WS_EX_LAYERED;
                Native.SetWindowLong(hwnd, Native.GWL_EXSTYLE, ex);
                ApplyPhysicalBounds();
            };
        }

        public void UpdateRect(Native.RECT rect)
        {
            this.targetRect = rect;
            ApplyPhysicalBounds();
        }

        private void ApplyPhysicalBounds()
        {
            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd == IntPtr.Zero) return;
            int w = Math.Max(1, targetRect.Right - targetRect.Left);
            int h = Math.Max(1, targetRect.Bottom - targetRect.Top);
            Native.SetWindowPos(hwnd, Native.HWND_TOPMOST, targetRect.Left, targetRect.Top, w, h, Native.SWP_NOACTIVATE | Native.SWP_SHOWWINDOW);
        }
    }

    // ───────────────────────── 半透明迷你 HUB 悬浮胶囊窗体 ─────────────────────────
    internal class FloatingCapsuleWindow : Window
    {
        private readonly WidgetController ctrl;
        private Border capsuleBorder, drawerBorder, customTimerRow;
        private Ellipse statusDot;
        private TextBlock lblHubBrand, lblSecVal, lblPriVal, lblSecTag, lblVolBadge, lblShutdownStatus, lblOpacityVal;
        private Button btnBlackout, btnPower, btnDrawer, btnGameMode, btnRestoreSvc, btnMuteMini, btnCancelShutdown;
        private UniformGrid shutdownPresetRow;
        private TextBox txtCustomMin;
        private Slider sldSecondary, sldPrimary, sldIdleOpacity;
        private CheckBox chkDesktopOnly, chkAutoStart;
        private MenuItem miDesktopOnly;
        private bool isExpanded;
        private bool updatingUi;
        private bool isCurrentlyHovered;
        private bool isClickThroughHidden;
        private DateTime peekUntilUtc = DateTime.MinValue;
        private DateTime leaveTimestampUtc = DateTime.MinValue;
        private IntPtr myHwnd = IntPtr.Zero;
        private IntPtr attachedProgman = IntPtr.Zero;
        private IntPtr cachedProbeRoot = IntPtr.Zero;
        private bool cachedProbeIsDesktop = false;
        private DispatcherTimer priThrottle, secThrottle, pollTimer, volFlashTimer, hoverSenseTimer;
        private int pendingPri = -1, pendingSec = -1;

        public FloatingCapsuleWindow(WidgetController controller)
        {
            this.ctrl = controller;
            Title = "HUB 悬浮控";
            SizeToContent = SizeToContent.WidthAndHeight;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = System.Windows.Media.Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            Topmost = ctrl.Config.Topmost;
            Opacity = 0.94;
            FontFamily = new System.Windows.Media.FontFamily("Microsoft YaHei UI");

            BuildUi();
            BuildContextMenu();
            RestorePosition();

            SourceInitialized += delegate
            {
                myHwnd = new WindowInteropHelper(this).Handle;
                int ex = Native.GetWindowLong(myHwnd, Native.GWL_EXSTYLE);
                ex |= Native.WS_EX_TOOLWINDOW;
                Native.SetWindowLong(myHwnd, Native.GWL_EXSTYLE, ex);

                var src = HwndSource.FromHwnd(myHwnd);
                if (src != null) src.AddHook(DesktopLayerWndProc);

                ApplyLayerMode();
            };

            // 首次启动先短暂显现 2.4 秒提示位置，随后丝滑淡出隐身不污染壁纸
            PeekBriefly(2400);

            // 悬停胶囊本体滚轮调节系统音量 + 中键一键静音
            capsuleBorder.PreviewMouseWheel += HandleCapsuleWheel;
            capsuleBorder.MouseDown += HandleCapsuleMiddleClick;

            // 物理像素热区感应：仅桌面模式下只响应裸露桌面触碰，绝不干扰应用窗口
            hoverSenseTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(55) };
            hoverSenseTimer.Tick += CheckCursorProximity;
            hoverSenseTimer.Start();

            volFlashTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1250) };
            volFlashTimer.Tick += delegate
            {
                volFlashTimer.Stop();
                lblHubBrand.Text = "HUB";
                lblHubBrand.Foreground = B(232, 234, 242, 255);
            };

            priThrottle = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(45) };
            priThrottle.Tick += delegate
            {
                priThrottle.Stop();
                if (pendingPri >= 0) { ctrl.SetPrimaryBrightness(pendingPri); pendingPri = -1; }
            };
            secThrottle = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(30) };
            secThrottle.Tick += delegate
            {
                secThrottle.Stop();
                if (pendingSec >= 0) { ctrl.SetSecondaryBrightness(pendingSec); pendingSec = -1; }
            };
            pollTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            pollTimer.Tick += delegate
            {
                if (IsVisible) RefreshFastTick();
            };
            pollTimer.Start();

            Closing += delegate (object s, System.ComponentModel.CancelEventArgs e)
            {
                if (!ctrl.IsExiting) { e.Cancel = true; Hide(); }
            };
        }

        /// <summary>
        /// 拦截窗口层级变化：仅桌面模式下强制保持 HWND_BOTTOM（绝不浮到任何应用窗口之上）
        /// </summary>
        private IntPtr DesktopLayerWndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == Native.WM_WINDOWPOSCHANGING && !ctrl.Config.Topmost)
            {
                var wp = (Native.WINDOWPOS)Marshal.PtrToStructure(lParam, typeof(Native.WINDOWPOS));
                wp.hwndInsertAfter = Native.HWND_BOTTOM;
                wp.flags &= ~Native.SWP_NOZORDER;
                Marshal.StructureToPtr(wp, lParam, false);
            }
            return IntPtr.Zero;
        }

        /// <summary>
        /// 应用层级模式：仅桌面模式通过 Owner=Progman + HWND_BOTTOM 贴合桌面（抗 Win+D 且兼容 Wallpaper Engine）
        /// </summary>
        public void ApplyLayerMode()
        {
            if (myHwnd == IntPtr.Zero) return;
            if (!ctrl.Config.Topmost)
            {
                Topmost = false;
                IntPtr progman = Native.FindWindow("Progman", null);
                if (progman != IntPtr.Zero && attachedProgman != progman)
                {
                    Native.SetWindowLongPtr(myHwnd, Native.GWLP_HWNDPARENT, progman);
                    attachedProgman = progman;
                }
                Native.SetWindowPos(myHwnd, Native.HWND_BOTTOM, 0, 0, 0, 0,
                    Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE);
            }
            else
            {
                if (attachedProgman != IntPtr.Zero)
                {
                    Native.SetWindowLongPtr(myHwnd, Native.GWLP_HWNDPARENT, IntPtr.Zero);
                    attachedProgman = IntPtr.Zero;
                }
                Topmost = true;
                Native.SetWindowPos(myHwnd, Native.HWND_TOPMOST, 0, 0, 0, 0,
                    Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE);
            }
        }

        /// <summary>
        /// 检测指定屏幕物理坐标是否直接位于桌面（壁纸/桌面图标/Wallpaper Engine）或胶囊自身之上
        /// </summary>
        private bool IsPointOverDesktopOrSelf(Native.POINT pt)
        {
            IntPtr hUnder = Native.WindowFromPoint(pt);
            if (hUnder == IntPtr.Zero) return false;
            IntPtr hRoot = Native.GetAncestor(hUnder, Native.GA_ROOT);
            if (hRoot == IntPtr.Zero) hRoot = hUnder;
            if (hUnder == myHwnd || hRoot == myHwnd) return true;

            if (IsDesktopClass(hUnder) || IsDesktopClass(hRoot)) return true;

            if (hRoot == cachedProbeRoot) return cachedProbeIsDesktop;

            bool isDesk = false;
            try
            {
                uint pid;
                Native.GetWindowThreadProcessId(hRoot, out pid);
                if (pid != 0)
                {
                    using (var p = Process.GetProcessById((int)pid))
                    {
                        string pname = (p.ProcessName ?? "").ToLowerInvariant();
                        if (pname.IndexOf("wallpaper") >= 0) isDesk = true;
                    }
                }
            }
            catch { }
            cachedProbeRoot = hRoot;
            cachedProbeIsDesktop = isDesk;
            return isDesk;
        }

        private static bool IsDesktopClass(IntPtr h)
        {
            var sb = new StringBuilder(64);
            if (Native.GetClassName(h, sb, 64) <= 0) return false;
            string c = sb.ToString();
            return c == "Progman" || c == "WorkerW" || c == "SysListView32" || c == "SHELLDLL_DefView";
        }

        private static WSolidColorBrush B(byte a, byte r, byte g, byte b)
        {
            return new WSolidColorBrush(WColor.FromArgb(a, r, g, b));
        }

        private void AnimateOpacity(double target, int ms)
        {
            var anim = new DoubleAnimation(target, TimeSpan.FromMilliseconds(ms));
            anim.EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut };
            BeginAnimation(Window.OpacityProperty, anim);
        }

        private void SetClickThrough(bool enable)
        {
            if (myHwnd == IntPtr.Zero || isClickThroughHidden == enable) return;
            int ex = Native.GetWindowLong(myHwnd, Native.GWL_EXSTYLE);
            if (enable) ex |= Native.WS_EX_TRANSPARENT;
            else ex &= ~Native.WS_EX_TRANSPARENT;
            Native.SetWindowLong(myHwnd, Native.GWL_EXSTYLE, ex);
            isClickThroughHidden = enable;
        }

        public void PeekBriefly(int ms)
        {
            peekUntilUtc = DateTime.UtcNow.AddMilliseconds(ms);
            SetClickThrough(false);
            AnimateOpacity(0.95, 160);
            if (!ctrl.Config.Topmost) ApplyLayerMode();
        }

        public void ApplyIdleOpacityNow()
        {
            if (!isCurrentlyHovered && !isExpanded && (ContextMenu == null || !ContextMenu.IsOpen))
            {
                double idle = ctrl.Config.IdleOpacity;
                AnimateOpacity(idle, 220);
                SetClickThrough(idle <= 0.01);
            }
        }

        private void CheckCursorProximity(object sender, EventArgs e)
        {
            if (!IsVisible || myHwnd == IntPtr.Zero) return;

            bool menuOpen = (ContextMenu != null && ContextMenu.IsOpen);
            bool peeking = DateTime.UtcNow < peekUntilUtc;
            bool desktopOnly = !ctrl.Config.Topmost;

            Native.RECT rc;
            Native.POINT pt;
            bool inside = false;
            bool coveredByApp = false;
            if (Native.GetWindowRect(myHwnd, out rc) && Native.GetCursorPos(out pt))
            {
                bool inBounds = (pt.X >= rc.Left - 4 && pt.X <= rc.Right + 4 && pt.Y >= rc.Top - 4 && pt.Y <= rc.Bottom + 4);
                if (desktopOnly)
                {
                    // 仅桌面模式：先确认鼠标触碰点没有被其他应用窗口挡住，绝不在应用上触发显现或拦截点击
                    inside = inBounds && IsPointOverDesktopOrSelf(pt);

                    // 若抽屉正处于展开状态但有应用窗口切上来覆盖了中心区，自动收起抽屉退回底层
                    if (isExpanded && !inBounds && !menuOpen)
                    {
                        var centerPt = new Native.POINT { X = (rc.Left + rc.Right) / 2, Y = (rc.Top + rc.Bottom) / 2 };
                        if (!IsPointOverDesktopOrSelf(centerPt)) coveredByApp = true;
                    }
                }
                else
                {
                    inside = inBounds;
                }
            }

            if (coveredByApp)
            {
                CollapseDrawer();
            }

            if (inside || (isExpanded && !coveredByApp) || menuOpen || peeking)
            {
                leaveTimestampUtc = DateTime.MinValue;
                if (!isCurrentlyHovered || isClickThroughHidden)
                {
                    isCurrentlyHovered = true;
                    SetClickThrough(false);
                    AnimateOpacity(0.96, 140);
                }
            }
            else
            {
                if (leaveTimestampUtc == DateTime.MinValue)
                    leaveTimestampUtc = DateTime.UtcNow;

                // 鼠标移开后缓冲 320ms 再平滑淡出，防止操作边缘时闪烁
                if ((DateTime.UtcNow - leaveTimestampUtc).TotalMilliseconds >= 320)
                {
                    if (isCurrentlyHovered || (ctrl.Config.IdleOpacity <= 0.01 && !isClickThroughHidden))
                    {
                        isCurrentlyHovered = false;
                        double idle = ctrl.Config.IdleOpacity;
                        AnimateOpacity(idle, 280);
                        SetClickThrough(idle <= 0.01);
                    }
                }
            }
        }

        private void HandleCapsuleWheel(object sender, MouseWheelEventArgs e)
        {
            int step = e.Delta > 0 ? 2 : -2;
            int vol;
            bool muted;
            if (SystemAudio.StepVolume(step, out vol, out muted))
            {
                FlashVolumeOnBrand(vol, muted);
                UpdateDrawerAudioUi(vol, muted);
            }
            else
            {
                FlashBrandText(step > 0 ? "VOL+" : "VOL-", B(255, 125, 211, 252));
            }
            e.Handled = true;
        }

        private void HandleCapsuleMiddleClick(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Middle)
            {
                int vol;
                bool muted;
                if (SystemAudio.ToggleMute(out vol, out muted))
                {
                    FlashVolumeOnBrand(vol, muted);
                    UpdateDrawerAudioUi(vol, muted);
                }
                else
                {
                    FlashBrandText("MUTE", B(255, 251, 146, 60));
                }
                e.Handled = true;
            }
        }

        private void FlashVolumeOnBrand(int vol, bool muted)
        {
            if (muted) FlashBrandText("静音", B(255, 251, 146, 60));
            else FlashBrandText(vol + "%", B(255, 125, 211, 252));
        }

        private void FlashBrandText(string text, WSolidColorBrush color)
        {
            lblHubBrand.Text = text;
            lblHubBrand.Foreground = color;
            volFlashTimer.Stop();
            volFlashTimer.Start();
        }

        private void UpdateDrawerAudioUi(int vol, bool muted)
        {
            if (lblVolBadge == null || btnMuteMini == null) return;
            lblVolBadge.Text = muted ? "已静音" : (vol + "%");
            lblVolBadge.Foreground = muted ? B(230, 251, 146, 60) : B(210, 185, 210, 255);
            btnMuteMini.Content = muted ? "🔇" : "🔊";
        }

        private void BuildUi()
        {
            var outer = new StackPanel { Margin = new Thickness(8) };

            // ── 迷你半透明主胶囊 (尺寸不变，依然极简小巧) ──
            capsuleBorder = new Border
            {
                Height = 34,
                CornerRadius = new CornerRadius(17),
                Background = B(210, 16, 19, 28),
                BorderBrush = B(56, 255, 255, 255),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(9, 0, 7, 0),
                HorizontalAlignment = HorizontalAlignment.Right,
                Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 14, ShadowDepth = 2, Opacity = 0.55 }
            };

            var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

            // 拖动手柄 + 状态微光点 + HUB（滚轮调音时原地闪显百分比）
            var dragArea = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
                Cursor = Cursors.SizeAll,
                Background = System.Windows.Media.Brushes.Transparent,
                Margin = new Thickness(0, 0, 5, 0),
                ToolTip = "拖动位置 · 悬停滚轮调音量 · 中键静音 · 右键菜单"
            };
            dragArea.MouseLeftButtonDown += HandleDragMove;

            statusDot = new Ellipse
            {
                Width = 7,
                Height = 7,
                Fill = B(255, 52, 211, 153),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 5, 0)
            };
            dragArea.Children.Add(statusDot);

            lblHubBrand = new TextBlock
            {
                Text = "HUB",
                MinWidth = 28,
                TextAlignment = TextAlignment.Center,
                Foreground = B(232, 234, 242, 255),
                FontFamily = new System.Windows.Media.FontFamily("Segoe UI"),
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center
            };
            dragArea.Children.Add(lblHubBrand);
            row.Children.Add(dragArea);

            row.Children.Add(new Border { Width = 1, Height = 14, Background = B(40, 255, 255, 255), Margin = new Thickness(0, 0, 4, 0) });

            btnBlackout = MakePillIconButton("🌑", "副屏黑幕遮罩（窗口不乱跑 · Ctrl+Alt+B）");
            btnBlackout.Click += delegate { ctrl.ToggleSecondaryBlackout(); RefreshState(); };

            btnPower = MakePillIconButton("🔌", "断开副屏真熄屏 / 恢复双屏扩展（Ctrl+Alt+P）");
            btnPower.Click += delegate { ctrl.ToggleSecondaryHardwarePower(); RefreshState(); };

            btnDrawer = MakePillIconButton("🔆", "展开 / 收起亮度、切歌与定时关机");
            btnDrawer.Click += delegate { ToggleDrawer(); };

            row.Children.Add(btnBlackout);
            row.Children.Add(btnPower);
            row.Children.Add(btnDrawer);

            row.Children.Add(new Border { Width = 1, Height = 14, Background = B(40, 255, 255, 255), Margin = new Thickness(4, 0, 4, 0) });

            btnGameMode = MakePillIconButton("🎮", "一键开启游戏模式（管理员运行 游戏模式.bat）");
            btnGameMode.Click += delegate { ctrl.RunGameModeScript(); };

            btnRestoreSvc = MakePillIconButton("🔄", "一键恢复系统服务（管理员运行 恢复服务.bat）");
            btnRestoreSvc.Click += delegate { ctrl.RunRestoreServiceScript(); };

            row.Children.Add(btnGameMode);
            row.Children.Add(btnRestoreSvc);

            capsuleBorder.Child = row;
            outer.Children.Add(capsuleBorder);

            // ── 展开迷你小抽屉（默认收起，展开宽仅 230px） ──
            drawerBorder = new Border
            {
                Width = 230,
                CornerRadius = new CornerRadius(13),
                Background = B(232, 18, 22, 32),
                BorderBrush = B(48, 255, 255, 255),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(12, 10, 12, 9),
                Margin = new Thickness(0, 6, 0, 0),
                Visibility = Visibility.Collapsed,
                Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 18, ShadowDepth = 3, Opacity = 0.62 }
            };

            var dStack = new StackPanel();

            // 1. 副屏亮度
            var secRow = new DockPanel();
            lblSecVal = new TextBlock { Text = "100%", Foreground = B(220, 185, 210, 255), FontSize = 11 };
            DockPanel.SetDock(lblSecVal, Dock.Right);
            secRow.Children.Add(lblSecVal);
            lblSecTag = new TextBlock { Text = "🌙 副屏亮度（柔光）", Foreground = B(230, 234, 244, 255), FontSize = 11 };
            secRow.Children.Add(lblSecTag);
            dStack.Children.Add(secRow);

            sldSecondary = new Slider { Minimum = 0, Maximum = 100, Value = 100, Margin = new Thickness(0, 3, 0, 7), IsMoveToPointEnabled = true };
            sldSecondary.ValueChanged += delegate
            {
                int v = (int)Math.Round(sldSecondary.Value);
                lblSecVal.Text = v + "%";
                if (!updatingUi) { pendingSec = v; secThrottle.Stop(); secThrottle.Start(); }
            };
            dStack.Children.Add(sldSecondary);

            // 2. 主屏亮度
            var priRow = new DockPanel();
            lblPriVal = new TextBlock { Text = "80%", Foreground = B(220, 185, 210, 255), FontSize = 11 };
            DockPanel.SetDock(lblPriVal, Dock.Right);
            priRow.Children.Add(lblPriVal);
            priRow.Children.Add(new TextBlock { Text = "☀️ 主屏亮度（硬件）", Foreground = B(230, 234, 244, 255), FontSize = 11 });
            dStack.Children.Add(priRow);

            sldPrimary = new Slider { Minimum = 0, Maximum = 100, Value = 80, Margin = new Thickness(0, 3, 0, 8), IsMoveToPointEnabled = true };
            sldPrimary.ValueChanged += delegate
            {
                int v = (int)Math.Round(sldPrimary.Value);
                lblPriVal.Text = v + "%";
                if (!updatingUi) { pendingPri = v; priThrottle.Stop(); priThrottle.Start(); }
            };
            dStack.Children.Add(sldPrimary);

            // 3. 迷你媒体控制 + 音量显示（悬停胶囊滚轮可直接调音量）
            var mediaHead = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
            lblVolBadge = new TextBlock { Text = "50%", Foreground = B(210, 185, 210, 255), FontSize = 10.8 };
            DockPanel.SetDock(lblVolBadge, Dock.Right);
            mediaHead.Children.Add(lblVolBadge);
            mediaHead.Children.Add(new TextBlock { Text = "🎵 媒体控制（滚轮调音）", Foreground = B(210, 222, 238, 255), FontSize = 10.8 });
            dStack.Children.Add(mediaHead);

            var mediaRow = new UniformGrid { Columns = 4, Margin = new Thickness(0, 0, 0, 9) };
            var btnPrev = MakeMiniDrawerButton("⏮");
            btnPrev.ToolTip = "上一曲";
            btnPrev.Click += delegate { Native.SendMediaKey(Native.VK_MEDIA_PREV_TRACK); };

            var btnPlay = MakeMiniDrawerButton("⏯");
            btnPlay.ToolTip = "播放 / 暂停";
            btnPlay.Click += delegate { Native.SendMediaKey(Native.VK_MEDIA_PLAY_PAUSE); };

            var btnNext = MakeMiniDrawerButton("⏭");
            btnNext.ToolTip = "下一曲";
            btnNext.Click += delegate { Native.SendMediaKey(Native.VK_MEDIA_NEXT_TRACK); };

            btnMuteMini = MakeMiniDrawerButton("🔊");
            btnMuteMini.ToolTip = "静音 / 取消静音";
            btnMuteMini.Click += delegate
            {
                int vol; bool muted;
                if (SystemAudio.ToggleMute(out vol, out muted))
                {
                    FlashVolumeOnBrand(vol, muted);
                    UpdateDrawerAudioUi(vol, muted);
                }
            };
            mediaRow.Children.Add(btnPrev);
            mediaRow.Children.Add(btnPlay);
            mediaRow.Children.Add(btnNext);
            mediaRow.Children.Add(btnMuteMini);
            dStack.Children.Add(mediaRow);

            // 4. 定时关机（30分 / 60分 / 120分 / 自定义 + 实时倒计时 + 一键取消）
            var sdHead = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
            lblShutdownStatus = new TextBlock { Text = "未开启", Foreground = B(160, 175, 195, 220), FontSize = 10.8 };
            DockPanel.SetDock(lblShutdownStatus, Dock.Right);
            sdHead.Children.Add(lblShutdownStatus);
            sdHead.Children.Add(new TextBlock { Text = "⏱️ 定时关机", Foreground = B(210, 222, 238, 255), FontSize = 10.8 });
            dStack.Children.Add(sdHead);

            shutdownPresetRow = new UniformGrid { Columns = 4, Margin = new Thickness(0, 0, 0, 6) };
            var btn30 = MakeMiniDrawerButton("30分");
            btn30.Click += delegate { ctrl.ScheduleShutdownMinutes(30); RefreshShutdownUi(); };
            var btn60 = MakeMiniDrawerButton("1小时");
            btn60.Click += delegate { ctrl.ScheduleShutdownMinutes(60); RefreshShutdownUi(); };
            var btn120 = MakeMiniDrawerButton("2小时");
            btn120.Click += delegate { ctrl.ScheduleShutdownMinutes(120); RefreshShutdownUi(); };
            var btnCustom = MakeMiniDrawerButton("自定");
            btnCustom.Click += delegate
            {
                customTimerRow.Visibility = customTimerRow.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
                if (customTimerRow.Visibility == Visibility.Visible) { txtCustomMin.Focus(); txtCustomMin.SelectAll(); }
            };
            shutdownPresetRow.Children.Add(btn30);
            shutdownPresetRow.Children.Add(btn60);
            shutdownPresetRow.Children.Add(btn120);
            shutdownPresetRow.Children.Add(btnCustom);
            dStack.Children.Add(shutdownPresetRow);

            // 自定义分钟行内输入（点击“自定”才出现）
            customTimerRow = new Border { Visibility = Visibility.Collapsed, Margin = new Thickness(0, 0, 0, 6) };
            var customDock = new DockPanel();
            var btnApplyCustom = MakeMiniDrawerButton("确定");
            btnApplyCustom.Width = 48;
            btnApplyCustom.Click += delegate { ApplyCustomShutdown(); };
            DockPanel.SetDock(btnApplyCustom, Dock.Right);
            customDock.Children.Add(btnApplyCustom);

            txtCustomMin = new TextBox
            {
                Text = "45",
                Height = 24,
                Margin = new Thickness(2, 0, 4, 0),
                Background = B(40, 255, 255, 255),
                Foreground = B(245, 245, 255, 255),
                CaretBrush = B(255, 125, 211, 252),
                BorderBrush = B(60, 255, 255, 255),
                BorderThickness = new Thickness(1),
                VerticalContentAlignment = VerticalAlignment.Center,
                Padding = new Thickness(6, 0, 6, 0),
                FontSize = 11,
                ToolTip = "输入倒计时分钟数后回车"
            };
            txtCustomMin.KeyDown += delegate (object s, KeyEventArgs ke)
            {
                if (ke.Key == Key.Enter) { ApplyCustomShutdown(); ke.Handled = true; }
            };
            customDock.Children.Add(txtCustomMin);
            customTimerRow.Child = customDock;
            dStack.Children.Add(customTimerRow);

            // 取消定时关机按钮（仅当已设定定时时显示）
            btnCancelShutdown = MakeMiniDrawerButton("✕ 取消定时关机");
            btnCancelShutdown.Margin = new Thickness(2, 0, 2, 8);
            btnCancelShutdown.Background = B(95, 220, 38, 38);
            btnCancelShutdown.BorderBrush = B(160, 248, 113, 113);
            btnCancelShutdown.Visibility = Visibility.Collapsed;
            btnCancelShutdown.Click += delegate { ctrl.CancelShutdown(); RefreshShutdownUi(); };
            dStack.Children.Add(btnCancelShutdown);

            // 5. 游戏模式 & 恢复服务快捷双按钮
            var scriptRow = new UniformGrid { Columns = 2, Margin = new Thickness(0, 2, 0, 8) };
            var btnDrawerGame = MakeMiniDrawerButton("🎮 游戏模式");
            btnDrawerGame.Click += delegate { ctrl.RunGameModeScript(); };
            var btnDrawerRestore = MakeMiniDrawerButton("🔄 恢复服务");
            btnDrawerRestore.Click += delegate { ctrl.RunRestoreServiceScript(); };
            scriptRow.Children.Add(btnDrawerGame);
            scriptRow.Children.Add(btnDrawerRestore);
            dStack.Children.Add(scriptRow);

            // 6. 常态透明度滑块（0% 全隐身不污染壁纸 ~ 80%）
            var opRow = new DockPanel();
            lblOpacityVal = new TextBlock { Text = "全隐身", Foreground = B(210, 125, 211, 252), FontSize = 10.8 };
            DockPanel.SetDock(lblOpacityVal, Dock.Right);
            opRow.Children.Add(lblOpacityVal);
            opRow.Children.Add(new TextBlock { Text = "🫧 常态透明度（触碰显现）", Foreground = B(210, 222, 238, 255), FontSize = 10.8 });
            dStack.Children.Add(opRow);

            sldIdleOpacity = new Slider { Minimum = 0, Maximum = 80, Value = 0, Margin = new Thickness(0, 3, 0, 8), IsMoveToPointEnabled = true };
            sldIdleOpacity.ValueChanged += delegate
            {
                int pct = (int)Math.Round(sldIdleOpacity.Value);
                lblOpacityVal.Text = pct == 0 ? "0% 全隐身" : (pct + "%");
                lblOpacityVal.Foreground = pct == 0 ? B(230, 125, 211, 252) : B(210, 185, 210, 255);
                if (!updatingUi)
                {
                    ctrl.Config.IdleOpacity = pct / 100.0;
                    ctrl.Config.Save();
                }
            };
            dStack.Children.Add(sldIdleOpacity);

            // 7. 底部精简小行
            var foot = new DockPanel();
            var btnHideTray = new Button
            {
                Content = "藏入托盘",
                Background = System.Windows.Media.Brushes.Transparent,
                Foreground = B(165, 175, 195, 220),
                BorderThickness = new Thickness(0),
                FontSize = 10.5,
                Cursor = Cursors.Hand,
                Padding = new Thickness(2, 0, 0, 0)
            };
            btnHideTray.Click += delegate { CollapseDrawer(); Hide(); };
            DockPanel.SetDock(btnHideTray, Dock.Right);
            foot.Children.Add(btnHideTray);

            var chkRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            chkDesktopOnly = new CheckBox
            {
                Content = "仅桌面",
                ToolTip = "勾选：仅贴在桌面上悬浮，绝不显示在任何应用之上\n取消勾选：全局置顶显示在应用窗口之上",
                Foreground = B(200, 210, 225, 245),
                FontSize = 10.5,
                Margin = new Thickness(0, 0, 10, 0),
                Cursor = Cursors.Hand
            };
            chkDesktopOnly.Click += delegate
            {
                bool desktopOnly = chkDesktopOnly.IsChecked == true;
                ctrl.Config.Topmost = !desktopOnly;
                ctrl.Config.Save();
                ApplyLayerMode();
                RefreshState();
            };

            chkAutoStart = new CheckBox
            {
                Content = "自启",
                Foreground = B(200, 210, 225, 245),
                FontSize = 10.5,
                Cursor = Cursors.Hand
            };
            chkAutoStart.Click += delegate { MonitorManager.SetAutoStart(chkAutoStart.IsChecked == true); };

            chkRow.Children.Add(chkDesktopOnly);
            chkRow.Children.Add(chkAutoStart);
            foot.Children.Add(chkRow);
            dStack.Children.Add(foot);

            drawerBorder.Child = dStack;
            outer.Children.Add(drawerBorder);

            Content = outer;
        }

        private void ApplyCustomShutdown()
        {
            int mins;
            if (int.TryParse((txtCustomMin.Text ?? "").Trim(), out mins) && mins >= 1 && mins <= 1440)
            {
                ctrl.ScheduleShutdownMinutes(mins);
                customTimerRow.Visibility = Visibility.Collapsed;
                RefreshShutdownUi();
            }
            else
            {
                ctrl.ShowTip("分钟数无效", "请输入 1 ~ 1440 之间的整数分钟数。");
            }
        }

        private Button MakePillIconButton(string glyph, string tooltip)
        {
            var btn = new Button
            {
                Content = glyph,
                Width = 26,
                Height = 24,
                Margin = new Thickness(1.5, 0, 1.5, 0),
                Background = B(0, 255, 255, 255),
                Foreground = B(245, 245, 250, 255),
                BorderThickness = new Thickness(0),
                Cursor = Cursors.Hand,
                FontSize = 12.5,
                ToolTip = tooltip,
                Padding = new Thickness(0)
            };
            var factory = new FrameworkElementFactory(typeof(Border));
            factory.SetValue(Border.CornerRadiusProperty, new CornerRadius(12));
            factory.SetBinding(Border.BackgroundProperty, new System.Windows.Data.Binding("Background") { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) });
            var cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            factory.AppendChild(cp);
            btn.Template = new ControlTemplate(typeof(Button)) { VisualTree = factory };

            btn.MouseEnter += delegate { if (btn.Tag == null) btn.Background = B(42, 255, 255, 255); };
            btn.MouseLeave += delegate { if (btn.Tag == null) btn.Background = B(0, 255, 255, 255); };
            return btn;
        }

        private Button MakeMiniDrawerButton(string text)
        {
            var btn = new Button
            {
                Content = text,
                Height = 25,
                Margin = new Thickness(2, 0, 2, 0),
                Background = B(32, 255, 255, 255),
                Foreground = B(240, 244, 252, 255),
                BorderBrush = B(46, 255, 255, 255),
                BorderThickness = new Thickness(1),
                Cursor = Cursors.Hand,
                FontSize = 10.8,
                Padding = new Thickness(3, 0, 3, 0)
            };
            var factory = new FrameworkElementFactory(typeof(Border));
            factory.SetValue(Border.CornerRadiusProperty, new CornerRadius(7));
            factory.SetBinding(Border.BackgroundProperty, new System.Windows.Data.Binding("Background") { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) });
            factory.SetBinding(Border.BorderBrushProperty, new System.Windows.Data.Binding("BorderBrush") { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) });
            factory.SetBinding(Border.BorderThicknessProperty, new System.Windows.Data.Binding("BorderThickness") { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) });
            var cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            factory.AppendChild(cp);
            btn.Template = new ControlTemplate(typeof(Button)) { VisualTree = factory };

            btn.MouseEnter += delegate { if (btn != btnCancelShutdown) btn.Background = B(62, 255, 255, 255); };
            btn.MouseLeave += delegate { if (btn != btnCancelShutdown) btn.Background = B(32, 255, 255, 255); };
            return btn;
        }

        private void BuildContextMenu()
        {
            var cm = new ContextMenu();

            var miBlackout = new MenuItem { Header = "🌑 切换副屏黑幕遮罩 (Ctrl+Alt+B)" };
            miBlackout.Click += delegate { ctrl.ToggleSecondaryBlackout(); RefreshState(); };
            cm.Items.Add(miBlackout);

            var miPower = new MenuItem { Header = "🔌 断开副屏真熄屏 / 恢复双屏 (Ctrl+Alt+P)" };
            miPower.Click += delegate { ctrl.ToggleSecondaryHardwarePower(); RefreshState(); };
            cm.Items.Add(miPower);

            cm.Items.Add(new Separator());

            var miGame = new MenuItem { Header = "🎮 启动游戏模式" };
            miGame.Click += delegate { ctrl.RunGameModeScript(); };
            cm.Items.Add(miGame);

            var miRestore = new MenuItem { Header = "🔄 恢复系统服务" };
            miRestore.Click += delegate { ctrl.RunRestoreServiceScript(); };
            cm.Items.Add(miRestore);

            cm.Items.Add(new Separator());

            var miTimer = new MenuItem { Header = "⏱️ 定时关机" };
            var t30 = new MenuItem { Header = "30 分钟后关机" }; t30.Click += delegate { ctrl.ScheduleShutdownMinutes(30); RefreshShutdownUi(); };
            var t60 = new MenuItem { Header = "1 小时后关机" }; t60.Click += delegate { ctrl.ScheduleShutdownMinutes(60); RefreshShutdownUi(); };
            var t120 = new MenuItem { Header = "2 小时后关机" }; t120.Click += delegate { ctrl.ScheduleShutdownMinutes(120); RefreshShutdownUi(); };
            var tCancel = new MenuItem { Header = "✕ 取消定时关机" }; tCancel.Click += delegate { ctrl.CancelShutdown(); RefreshShutdownUi(); };
            miTimer.Items.Add(t30);
            miTimer.Items.Add(t60);
            miTimer.Items.Add(t120);
            miTimer.Items.Add(new Separator());
            miTimer.Items.Add(tCancel);
            cm.Items.Add(miTimer);

            var miOpMenu = new MenuItem { Header = "🫧 常态透明度（不污染壁纸）" };
            var op0 = new MenuItem { Header = "全隐身 · 推荐 (0%，鼠标触碰显现)" }; op0.Click += delegate { SetIdleOpacity(0.0); };
            var op1 = new MenuItem { Header = "微弱可见 (15%)" }; op1.Click += delegate { SetIdleOpacity(0.15); };
            var op2 = new MenuItem { Header = "轻透 (35%)" }; op2.Click += delegate { SetIdleOpacity(0.35); };
            var op3 = new MenuItem { Header = "清晰 (60%)" }; op3.Click += delegate { SetIdleOpacity(0.60); };
            miOpMenu.Items.Add(op0);
            miOpMenu.Items.Add(op1);
            miOpMenu.Items.Add(op2);
            miOpMenu.Items.Add(op3);
            cm.Items.Add(miOpMenu);

            var miResetPos = new MenuItem { Header = "📌 复位到主屏右上角" };
            miResetPos.Click += delegate { ResetToDefaultPosition(); };
            cm.Items.Add(miResetPos);

            miDesktopOnly = new MenuItem
            {
                Header = "🖥️ 仅桌面悬浮（不显示在应用上）",
                IsCheckable = true,
                IsChecked = !ctrl.Config.Topmost
            };
            miDesktopOnly.Click += delegate
            {
                bool desktopOnly = miDesktopOnly.IsChecked;
                ctrl.Config.Topmost = !desktopOnly;
                ctrl.Config.Save();
                ApplyLayerMode();
                RefreshState();
            };
            cm.Items.Add(miDesktopOnly);

            var miHide = new MenuItem { Header = "🙈 隐藏悬浮窗至托盘 (Ctrl+Alt+H)" };
            miHide.Click += delegate { CollapseDrawer(); Hide(); };
            cm.Items.Add(miHide);

            cm.Items.Add(new Separator());

            var miUninst = new MenuItem { Header = "🗑️ 一键卸载此组件" };
            miUninst.Click += delegate { ctrl.UninstallAll(); };
            cm.Items.Add(miUninst);

            var miExit = new MenuItem { Header = "退出程序" };
            miExit.Click += delegate { ctrl.ExitApp(); };
            cm.Items.Add(miExit);

            ContextMenu = cm;
        }

        private void SetIdleOpacity(double val)
        {
            ctrl.Config.IdleOpacity = val;
            ctrl.Config.Save();
            RefreshState();
            ApplyIdleOpacityNow();
        }

        private void HandleDragMove(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton != MouseButton.Left) return;
            try
            {
                DragMove();
                ClampToWorkArea();
                ctrl.Config.WindowLeft = Left;
                ctrl.Config.WindowTop = Top;
                ctrl.Config.Save();
            }
            catch { }
        }

        private void ToggleDrawer()
        {
            if (isExpanded) CollapseDrawer();
            else ExpandDrawer();
        }

        private void ExpandDrawer()
        {
            isExpanded = true;
            double oldRight = Left + ActualWidth;
            drawerBorder.Visibility = Visibility.Visible;
            btnDrawer.Tag = "active";
            btnDrawer.Background = B(85, 99, 102, 241);
            UpdateLayout();
            if (oldRight > 0 && ActualWidth > 10) Left = oldRight - ActualWidth;
            ClampToWorkArea();
            AnimateOpacity(0.96, 120);
            RefreshState();
        }

        public void CollapseDrawer()
        {
            if (!isExpanded) return;
            double oldRight = Left + ActualWidth;
            isExpanded = false;
            customTimerRow.Visibility = Visibility.Collapsed;
            drawerBorder.Visibility = Visibility.Collapsed;
            btnDrawer.Tag = null;
            btnDrawer.Background = B(0, 255, 255, 255);
            UpdateLayout();
            if (oldRight > 0 && ActualWidth > 10) Left = oldRight - ActualWidth;
            leaveTimestampUtc = DateTime.MinValue;
        }

        public void ResetToDefaultPosition()
        {
            CollapseDrawer();
            UpdateLayout();
            var wa = SystemParameters.WorkArea;
            double w = ActualWidth > 10 ? ActualWidth : 220;
            Left = wa.Right - w - 18;
            Top = wa.Top + 18;
            ctrl.Config.WindowLeft = Left;
            ctrl.Config.WindowTop = Top;
            ctrl.Config.Save();
        }

        private void RestorePosition()
        {
            double l = ctrl.Config.WindowLeft;
            double t = ctrl.Config.WindowTop;
            double vl = SystemParameters.VirtualScreenLeft;
            double vt = SystemParameters.VirtualScreenTop;
            double vw = SystemParameters.VirtualScreenWidth;
            double vh = SystemParameters.VirtualScreenHeight;
            if (l < vl - 40 || l > vl + vw - 60 || t < vt - 20 || t > vt + vh - 30)
            {
                var wa = SystemParameters.WorkArea;
                Left = wa.Right - 234;
                Top = wa.Top + 18;
            }
            else
            {
                Left = l;
                Top = t;
            }
        }

        private void ClampToWorkArea()
        {
            double vl = SystemParameters.VirtualScreenLeft;
            double vt = SystemParameters.VirtualScreenTop;
            double vr = vl + SystemParameters.VirtualScreenWidth;
            double vb = vt + SystemParameters.VirtualScreenHeight;
            double w = ActualWidth > 10 ? ActualWidth : 220;
            double h = ActualHeight > 10 ? ActualHeight : 50;
            if (Left < vl) Left = vl;
            if (Top < vt) Top = vt;
            if (Left + w > vr) Left = vr - w;
            if (Top + h > vb) Top = vb - h;
        }

        private int fastTickCounter;

        private void RefreshFastTick()
        {
            RefreshShutdownUi();
            fastTickCounter++;
            if (fastTickCounter >= 3)
            {
                fastTickCounter = 0;
                // 周期刷新严禁探测 DDC/CI 硬件总线，防止反复唤醒显卡与已熄屏的副屏！
                RefreshState(false);
            }
        }

        public void RefreshShutdownUi()
        {
            TimeSpan rem = ctrl.GetShutdownRemaining();
            if (rem > TimeSpan.Zero)
            {
                string txt = string.Format("倒计时 {0:D2}:{1:D2}:{2:D2}", (int)rem.TotalHours, rem.Minutes, rem.Seconds);
                lblShutdownStatus.Text = txt;
                lblShutdownStatus.Foreground = B(255, 251, 146, 60);
                btnCancelShutdown.Visibility = Visibility.Visible;
            }
            else
            {
                lblShutdownStatus.Text = "未开启";
                lblShutdownStatus.Foreground = B(160, 175, 195, 220);
                btnCancelShutdown.Visibility = Visibility.Collapsed;
            }
        }

        public void RefreshState()
        {
            RefreshState(isExpanded);
        }

        public void RefreshState(bool probeDdc)
        {
            updatingUi = true;
            try
            {
                var sec = MonitorManager.GetSecondary(false);
                bool hasSec = (sec != null);

                if (ctrl.IsBlackoutActive)
                    statusDot.Fill = B(255, 251, 146, 60);
                else if (hasSec)
                    statusDot.Fill = B(255, 52, 211, 153);
                else
                    statusDot.Fill = B(200, 148, 163, 184);

                btnBlackout.IsEnabled = hasSec;
                btnBlackout.Content = ctrl.IsBlackoutActive ? "☀️" : "🌑";
                btnBlackout.ToolTip = ctrl.IsBlackoutActive ? "唤醒副屏黑幕 (Ctrl+Alt+B)" : "副屏黑幕遮罩 · 窗口不乱跑 (Ctrl+Alt+B)";
                if (ctrl.IsBlackoutActive)
                {
                    btnBlackout.Tag = "active";
                    btnBlackout.Background = B(115, 234, 88, 12);
                }
                else
                {
                    btnBlackout.Tag = null;
                    if (!btnBlackout.IsMouseOver) btnBlackout.Background = B(0, 255, 255, 255);
                }

                btnPower.Content = hasSec ? "🔌" : "🖥️";
                btnPower.ToolTip = hasSec ? "断开副屏硬件真熄屏 (Ctrl+Alt+P)" : "恢复双屏扩展显示 (Ctrl+Alt+P)";
                if (!hasSec)
                {
                    btnPower.Tag = "active";
                    btnPower.Background = B(110, 16, 185, 129);
                }
                else
                {
                    btnPower.Tag = null;
                    if (!btnPower.IsMouseOver) btnPower.Background = B(0, 255, 255, 255);
                }

                if (probeDdc)
                {
                    var pri = MonitorManager.GetPrimary(true);
                    if (pri != null && pri.SupportsDdc && pendingPri < 0)
                    {
                        sldPrimary.Value = pri.CurrentBrightness;
                        lblPriVal.Text = pri.CurrentBrightness + "%";
                    }
                    var secDdc = hasSec ? MonitorManager.GetSecondary(true) : null;
                    if (secDdc != null && secDdc.SupportsDdc)
                    {
                        lblSecTag.Text = "🌙 副屏亮度（硬件）";
                        if (pendingSec < 0) { sldSecondary.Value = secDdc.CurrentBrightness; lblSecVal.Text = secDdc.CurrentBrightness + "%"; }
                    }
                    else
                    {
                        lblSecTag.Text = hasSec ? "🌙 副屏亮度（柔光）" : "🌙 副屏（已断开）";
                        if (pendingSec < 0) { sldSecondary.Value = ctrl.Config.SecondaryBrightness; lblSecVal.Text = ctrl.Config.SecondaryBrightness + "%"; }
                    }
                }
                else
                {
                    lblSecTag.Text = hasSec ? "🌙 副屏亮度（柔光）" : "🌙 副屏（已断开）";
                }
                sldSecondary.IsEnabled = hasSec;

                if (isExpanded)
                {
                    int vol; bool muted;
                    if (SystemAudio.TryGetVolume(out vol, out muted))
                        UpdateDrawerAudioUi(vol, muted);
                }

                RefreshShutdownUi();
                int idlePct = (int)Math.Round(ctrl.Config.IdleOpacity * 100.0);
                if (idlePct < 0) idlePct = 0;
                if (idlePct > 80) idlePct = 80;
                sldIdleOpacity.Value = idlePct;
                lblOpacityVal.Text = idlePct == 0 ? "0% 全隐身" : (idlePct + "%");
                lblOpacityVal.Foreground = idlePct == 0 ? B(230, 125, 211, 252) : B(210, 185, 210, 255);

                chkDesktopOnly.IsChecked = !ctrl.Config.Topmost;
                if (miDesktopOnly != null) miDesktopOnly.IsChecked = !ctrl.Config.Topmost;
                chkAutoStart.IsChecked = MonitorManager.IsAutoStartEnabled();
                if (!ctrl.Config.Topmost) ApplyLayerMode();
            }
            finally { updatingUi = false; }
        }
    }

    // ───────────────────────── 主控制器 & 托盘 ─────────────────────────
    internal class WidgetController : Application
    {
        public WidgetConfig Config;
        public bool IsExiting;
        public bool IsBlackoutActive { get { return blackoutWin != null; } }

        private WF.NotifyIcon tray;
        private FloatingCapsuleWindow capsule;
        private ScreenOverlayWindow blackoutWin;
        private ScreenOverlayWindow secDimWin;
        private Window hotkeyHost;
        private IntPtr hotkeyHwnd;

        public WidgetController()
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            Config = WidgetConfig.Load();
            AppLog.Write("SubScreenWidget HUB 启动");

            SetupTray();
            SetupHotkeysHost();
            if (Config.HotkeysEnabled) RegisterAllHotkeys();

            capsule = new FloatingCapsuleWindow(this);
            capsule.RefreshState(false);
            capsule.Show();

            SystemEvents.DisplaySettingsChanged += delegate
            {
                try { Dispatcher.BeginInvoke(new Action(delegate { if (capsule != null) capsule.RefreshState(false); })); } catch { }
            };

            if (Config.SecondaryBrightness < 99 && MonitorManager.GetSecondary(false) != null)
                SetSecondaryBrightness(Config.SecondaryBrightness);
        }

        public void ShowCapsule()
        {
            if (capsule == null) return;
            capsule.RefreshState(false);
            capsule.Show();
            capsule.PeekBriefly(2200);
            if (Config.Topmost) capsule.Activate();
        }

        public void ToggleCapsuleVisible()
        {
            if (capsule == null) return;
            if (capsule.IsVisible) { capsule.CollapseDrawer(); capsule.Hide(); }
            else ShowCapsule();
        }

        public void ToggleSecondaryBlackout()
        {
            if (blackoutWin != null)
            {
                CloseBlackout();
                // 唤醒黑幕后恢复原有副屏柔光调暗（如有）
                if (Config.SecondaryBrightness < 99 && MonitorManager.GetSecondary(false) != null)
                    SetSecondaryBrightness(Config.SecondaryBrightness);
                return;
            }
            var sec = MonitorManager.GetSecondary(false);
            if (sec == null)
            {
                ShowTip("副屏未连接", "当前只检测到主屏，点击 🖥️ 可恢复双屏扩展。");
                return;
            }
            // 先撤掉透明柔光层，防止双层叠加冲突闪烁
            CloseSecondaryDim();
            blackoutWin = new ScreenOverlayWindow(sec.Bounds, false, 1.0, delegate
            {
                CloseBlackout();
                if (Config.SecondaryBrightness < 99 && MonitorManager.GetSecondary(false) != null)
                    SetSecondaryBrightness(Config.SecondaryBrightness);
                if (capsule != null && capsule.IsVisible) capsule.RefreshState(false);
            });
            blackoutWin.Show();
        }

        private void CloseBlackout()
        {
            if (blackoutWin != null)
            {
                try { blackoutWin.Close(); } catch { }
                blackoutWin = null;
            }
        }

        private void CloseSecondaryDim()
        {
            if (secDimWin != null)
            {
                try { secDimWin.Close(); } catch { }
                secDimWin = null;
            }
        }

        public void ToggleSecondaryHardwarePower()
        {
            var sec = MonitorManager.GetSecondary(false);
            if (sec != null)
            {
                CloseBlackout();
                CloseSecondaryDim();
                MonitorManager.SetDisplayTopology(true);
            }
            else MonitorManager.SetDisplayTopology(false);
        }

        public void ScheduleShutdownMinutes(int minutes)
        {
            if (minutes < 1) minutes = 1;
            int seconds = minutes * 60;
            try
            {
                // 先撤销旧定时再设新定时
                RunHidden("shutdown.exe", "/a");
                RunHidden("shutdown.exe", "/s /t " + seconds);
                Config.ShutdownTargetUtcTicks = DateTime.UtcNow.AddSeconds(seconds).Ticks;
                Config.Save();
                AppLog.Write("已设定定时关机: " + minutes + " 分钟");
                ShowTip("定时关机已设定", "系统将在 " + minutes + " 分钟后自动关机，可随时点「取消定时关机」撤销。");
            }
            catch (Exception ex)
            {
                AppLog.Write("设定定时关机失败: " + ex.Message);
                ShowTip("设定失败", ex.Message);
            }
        }

        public void CancelShutdown()
        {
            try { RunHidden("shutdown.exe", "/a"); } catch { }
            Config.ShutdownTargetUtcTicks = 0;
            Config.Save();
            AppLog.Write("已取消定时关机");
            ShowTip("已取消定时关机", "系统关机倒计时已撤销。");
        }

        public TimeSpan GetShutdownRemaining()
        {
            if (Config.ShutdownTargetUtcTicks <= 0) return TimeSpan.Zero;
            TimeSpan rem = new DateTime(Config.ShutdownTargetUtcTicks, DateTimeKind.Utc) - DateTime.UtcNow;
            if (rem <= TimeSpan.Zero)
            {
                Config.ShutdownTargetUtcTicks = 0;
                return TimeSpan.Zero;
            }
            return rem;
        }

        private static void RunHidden(string fileName, string args)
        {
            var psi = new ProcessStartInfo(fileName, args);
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            var p = Process.Start(psi);
            if (p != null) p.WaitForExit(1500);
        }

        public void RunGameModeScript() { LaunchGameSuiteScript(false); }
        public void RunRestoreServiceScript() { LaunchGameSuiteScript(true); }

        private void LaunchGameSuiteScript(bool restore)
        {
            string batPath = restore ? Config.RestoreServiceScript : Config.GameModeScript;
            string label = restore ? "恢复服务" : "游戏模式";
            try
            {
                string dir = !string.IsNullOrEmpty(batPath) ? System.IO.Path.GetDirectoryName(batPath) : "";
                string psCore = !string.IsNullOrEmpty(dir) ? System.IO.Path.Combine(dir, "核心引擎.ps1") : "";
                if (!string.IsNullOrEmpty(psCore) && File.Exists(psCore))
                {
                    string args = "-NoProfile -ExecutionPolicy Bypass -File \"" + psCore + "\"" + (restore ? " -RestoreServices" : "");
                    var psi = new ProcessStartInfo("powershell.exe", args);
                    psi.WorkingDirectory = dir;
                    psi.UseShellExecute = true;
                    psi.Verb = "runas";
                    Process.Start(psi);
                    AppLog.Write("已提权启动: " + label);
                    return;
                }
                if (!string.IsNullOrEmpty(batPath) && File.Exists(batPath))
                {
                    var psi = new ProcessStartInfo(batPath);
                    psi.WorkingDirectory = dir;
                    psi.UseShellExecute = true;
                    Process.Start(psi);
                    AppLog.Write("已启动脚本: " + batPath);
                    return;
                }
                ShowTip("未找到脚本", "找不到 " + label + " 脚本，请检查路径配置。");
            }
            catch (System.ComponentModel.Win32Exception wex)
            {
                if (wex.NativeErrorCode != 1223) ShowTip("启动失败", label + " 启动失败：" + wex.Message);
            }
            catch (Exception ex)
            {
                AppLog.Write("启动 " + label + " 异常: " + ex.Message);
                ShowTip("启动失败", label + " 启动失败：" + ex.Message);
            }
        }

        public void SetPrimaryBrightness(int percent)
        {
            var pri = MonitorManager.GetPrimary(false);
            if (pri != null && MonitorManager.TrySetDdcBrightness(pri.HMonitor, percent))
            {
                Config.PrimaryBrightness = percent;
                Config.Save();
            }
        }

        public void SetSecondaryBrightness(int percent)
        {
            var sec = MonitorManager.GetSecondary(false);
            if (sec == null) return;
            Config.SecondaryBrightness = percent;
            Config.Save();
            if (MonitorManager.TrySetDdcBrightness(sec.HMonitor, percent))
            {
                CloseSecondaryDim();
                return;
            }
            if (blackoutWin != null) return; // 黑幕遮罩开启期间不叠加半透明柔光层
            if (percent >= 99) { CloseSecondaryDim(); return; }
            double alpha = (100 - percent) / 100.0 * 0.90;
            if (secDimWin == null)
            {
                secDimWin = new ScreenOverlayWindow(sec.Bounds, true, alpha, null);
                secDimWin.Show();
            }
            else
            {
                secDimWin.UpdateRect(sec.Bounds);
                secDimWin.Opacity = alpha;
            }
        }

        private void SetupHotkeysHost()
        {
            hotkeyHost = new Window { Width = 0, Height = 0, WindowStyle = WindowStyle.None, ShowInTaskbar = false, ShowActivated = false };
            var helper = new WindowInteropHelper(hotkeyHost);
            hotkeyHwnd = helper.EnsureHandle();
            HwndSource.FromHwnd(hotkeyHwnd).AddHook(HotkeyWndProc);
        }

        private void RegisterAllHotkeys()
        {
            if (hotkeyHwnd == IntPtr.Zero) return;
            uint mods = Native.MOD_CONTROL | Native.MOD_ALT | Native.MOD_NOREPEAT;
            Native.RegisterHotKey(hotkeyHwnd, 201, mods, (uint)WF.Keys.B);
            Native.RegisterHotKey(hotkeyHwnd, 202, mods, (uint)WF.Keys.P);
            Native.RegisterHotKey(hotkeyHwnd, 203, mods, (uint)WF.Keys.H);
        }

        private void UnregisterAllHotkeys()
        {
            if (hotkeyHwnd == IntPtr.Zero) return;
            Native.UnregisterHotKey(hotkeyHwnd, 201);
            Native.UnregisterHotKey(hotkeyHwnd, 202);
            Native.UnregisterHotKey(hotkeyHwnd, 203);
        }

        private IntPtr HotkeyWndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == Native.WM_HOTKEY)
            {
                int id = wParam.ToInt32();
                if (id == 201) ToggleSecondaryBlackout();
                else if (id == 202) ToggleSecondaryHardwarePower();
                else if (id == 203) ToggleCapsuleVisible();
                if (capsule != null && capsule.IsVisible) capsule.RefreshState();
                handled = true;
            }
            return IntPtr.Zero;
        }

        private static SD.Icon CreateTrayIcon()
        {
            var bmp = new SD.Bitmap(32, 32);
            using (var g = SD.Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var bg = new SD.Drawing2D.LinearGradientBrush(new SD.PointF(0, 0), new SD.PointF(32, 32),
                    SD.Color.FromArgb(255, 30, 41, 59), SD.Color.FromArgb(255, 99, 102, 241)))
                {
                    g.FillEllipse(bg, 2, 2, 28, 28);
                }
                using (var pen = new SD.Pen(SD.Color.White, 2.0f))
                {
                    g.DrawRectangle(pen, 7, 10, 10, 11);
                    g.FillRectangle(SD.Brushes.White, 19, 12, 6, 9);
                }
            }
            IntPtr hIcon = bmp.GetHicon();
            try { return (SD.Icon)SD.Icon.FromHandle(hIcon).Clone(); }
            finally { Native.DestroyIcon(hIcon); bmp.Dispose(); }
        }

        private void SetupTray()
        {
            tray = new WF.NotifyIcon { Icon = CreateTrayIcon(), Text = "HUB 副屏与快捷悬浮窗", Visible = true };
            var m = new WF.ContextMenuStrip();
            m.Items.Add("显示 / 隐藏悬浮胶囊 (Ctrl+Alt+H)", null, delegate { ToggleCapsuleVisible(); });
            m.Items.Add("复位悬浮窗到主屏右上角", null, delegate { ShowCapsule(); if (capsule != null) capsule.ResetToDefaultPosition(); });
            m.Items.Add(new WF.ToolStripSeparator());
            m.Items.Add("🌑 副屏黑幕开/关 (Ctrl+Alt+B)", null, delegate { ToggleSecondaryBlackout(); if (capsule != null && capsule.IsVisible) capsule.RefreshState(); });
            m.Items.Add("🔌 断开副屏 / 恢复双屏 (Ctrl+Alt+P)", null, delegate { ToggleSecondaryHardwarePower(); if (capsule != null && capsule.IsVisible) capsule.RefreshState(); });
            m.Items.Add(new WF.ToolStripSeparator());
            m.Items.Add("🎮 启动游戏模式", null, delegate { RunGameModeScript(); });
            m.Items.Add("🔄 恢复系统服务", null, delegate { RunRestoreServiceScript(); });
            m.Items.Add(new WF.ToolStripSeparator());
            m.Items.Add("⏱️ 30 分钟后关机", null, delegate { ScheduleShutdownMinutes(30); if (capsule != null) capsule.RefreshShutdownUi(); });
            m.Items.Add("⏱️ 1 小时后关机", null, delegate { ScheduleShutdownMinutes(60); if (capsule != null) capsule.RefreshShutdownUi(); });
            m.Items.Add("✕ 取消定时关机", null, delegate { CancelShutdown(); if (capsule != null) capsule.RefreshShutdownUi(); });
            m.Items.Add(new WF.ToolStripSeparator());
            m.Items.Add("🗑️ 一键卸载此组件", null, delegate { UninstallAll(); });
            m.Items.Add("退出", null, delegate { ExitApp(); });
            tray.ContextMenuStrip = m;
            tray.MouseClick += delegate (object s, WF.MouseEventArgs ev) { if (ev.Button == WF.MouseButtons.Left) ToggleCapsuleVisible(); };
        }

        public void ShowTip(string title, string text)
        {
            if (tray != null) tray.ShowBalloonTip(2000, title, text, WF.ToolTipIcon.Info);
        }

        public void UninstallAll()
        {
            var r = MessageBox.Show("将关闭 HUB 悬浮窗、移除开机自启并删除全部组件文件，确认卸载？",
                "卸载 HUB 悬浮窗", MessageBoxButton.OKCancel, MessageBoxImage.Question);
            if (r != MessageBoxResult.OK) return;
            CloseBlackout();
            CloseSecondaryDim();
            string script = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "uninstall.ps1");
            if (File.Exists(script))
            {
                Process.Start(new ProcessStartInfo("powershell.exe",
                    "-NoProfile -ExecutionPolicy Bypass -File \"" + script + "\"") { UseShellExecute = true });
            }
            ExitApp();
        }

        public void ExitApp()
        {
            IsExiting = true;
            UnregisterAllHotkeys();
            CloseBlackout();
            CloseSecondaryDim();
            if (tray != null) { tray.Visible = false; tray.Dispose(); }
            Shutdown();
        }
    }

    public static class Program
    {
        [STAThread]
        public static int Main(string[] args)
        {
            Native.SetProcessDPIAware();
            bool created;
            using (var mutex = new Mutex(true, @"Local\SubScreenWidget_SingleInstance_Mutex", out created))
            using (var showEvt = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\SubScreenWidget_Show_Event"))
            {
                if (!created)
                {
                    showEvt.Set();
                    return 0;
                }
                var app = new WidgetController();
                app.DispatcherUnhandledException += delegate (object s, DispatcherUnhandledExceptionEventArgs e)
                {
                    AppLog.Write("未处理异常: " + e.Exception);
                    e.Handled = true;
                };
                var watcher = new Thread(delegate ()
                {
                    while (true)
                    {
                        showEvt.WaitOne();
                        try { app.Dispatcher.BeginInvoke(new Action(delegate { app.ShowCapsule(); })); } catch { break; }
                    }
                });
                watcher.IsBackground = true;
                watcher.Start();
                return app.Run();
            }
        }
    }
}
