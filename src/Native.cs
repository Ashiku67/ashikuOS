using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace AshikuOS
{
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; }
    [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] public struct APPBARDATA { public int cbSize; public IntPtr hWnd; public uint msg; public uint edge; public RECT rc; public IntPtr lParam; }
    [StructLayout(LayoutKind.Sequential)] public struct BMIH { public int size, w, h; public short planes, bits; public int comp, img, x, y, used, imp; }
    [StructLayout(LayoutKind.Sequential)] public struct SIZE { public int w, h; public SIZE(int a, int b) { w = a; h = b; } }
    [StructLayout(LayoutKind.Sequential)] public struct PROPKEY { public Guid g; public int pid; }
    [StructLayout(LayoutKind.Sequential)] public struct PROPVAR { public ushort vt; public ushort r1, r2, r3; public IntPtr p; public IntPtr p2; }

    [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellItemImageFactory { [PreserveSig] int GetImage(SIZE size, int flags, out IntPtr hbm); }

    [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IPropertyStore { int GetCount(out uint c); int GetAt(uint i, out PROPKEY k); [PreserveSig] int GetValue(ref PROPKEY k, out PROPVAR v); }

    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class MMDeviceEnumerator { }
    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDeviceEnumerator { int NotImpl(); [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, out IMMDevice d); }
    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDevice { [PreserveSig] int Activate(ref Guid iid, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o); }
    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioEndpointVolume
    {
        int a(); int b(); int c(); int d();
        [PreserveSig] int SetMasterVolumeLevelScalar(float f, IntPtr ctx);
        int e();
        [PreserveSig] int GetMasterVolumeLevelScalar(out float f);
        int f1(); int f2(); int f3(); int f4();
        [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool m, IntPtr ctx);
        [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool m);
    }

    static class N
    {
        public delegate bool EnumProc(IntPtr h, IntPtr l);
        [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc p, IntPtr l);
        [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] public static extern bool IsZoomed(IntPtr h);
        [DllImport("user32.dll")] public static extern IntPtr GetWindow(IntPtr h, uint c);
        [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h, int i);
        [DllImport("user32.dll")] public static extern int SetWindowLong(IntPtr h, int i, int v);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
        [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] public static extern void SwitchToThisWindow(IntPtr h, bool alt);
        [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int c);
        [DllImport("user32.dll")] public static extern bool ShowWindowAsync(IntPtr h, int c);
        [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
        [DllImport("user32.dll")] public static extern bool GetCursorPos(out POINT p);
        [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int k);
        [DllImport("user32.dll")] public static extern void keybd_event(byte vk, byte scan, uint f, UIntPtr e);
        [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint vk);
        [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr h, int id);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern uint RegisterWindowMessage(string s);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindow(string c, string t);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindowEx(IntPtr p, IntPtr a, string c, string t);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool SystemParametersInfo(int a, int n, StringBuilder s, int f);
        [DllImport("user32.dll")] public static extern bool AllowSetForegroundWindow(int pid);
        [DllImport("user32.dll")] public static extern bool LockWorkStation();
        [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr a, int x, int y, int w, int ht, uint f);
        [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
        [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr dc);
        [DllImport("gdi32.dll")] static extern int GetDIBits(IntPtr dc, IntPtr bmp, uint s, uint n, byte[] bits, ref BMIH bi, uint u);
        [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr h);
        [DllImport("gdi32.dll")] static extern int GetObject(IntPtr h, int n, byte[] b);
        [DllImport("shell32.dll")] public static extern IntPtr SHAppBarMessage(uint m, ref APPBARDATA d);
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHCreateItemFromParsingName(string p, IntPtr bc, ref Guid g, [MarshalAs(UnmanagedType.Interface)] out IShellItemImageFactory o);
        [DllImport("shell32.dll")] static extern int SHGetPropertyStoreForWindow(IntPtr h, ref Guid g, [MarshalAs(UnmanagedType.Interface)] out IPropertyStore s);
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] public static extern int SHEmptyRecycleBin(IntPtr h, string root, uint f);
        [DllImport("ole32.dll")] static extern int PropVariantClear(ref PROPVAR v);
        [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int a, out int v, int n);
        [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint a, bool i, uint pid);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr h, uint f, StringBuilder s, ref int n);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern int GetApplicationUserModelId(IntPtr h, ref int n, StringBuilder s);
        [DllImport("powrprof.dll")] public static extern bool SetSuspendState(bool hib, bool force, bool wake);

        public static string Text(IntPtr h) { var s = new StringBuilder(512); GetWindowText(h, s, 512); return s.ToString(); }
        public static string Class(IntPtr h) { var s = new StringBuilder(256); GetClassName(h, s, 256); return s.ToString(); }
        public static bool Cloaked(IntPtr h) { int v; return DwmGetWindowAttribute(h, 14, out v, 4) == 0 && v != 0; }

        public static void ProcInfo(uint pid, out string path, out string aumid)
        {
            path = ""; aumid = "";
            IntPtr p = OpenProcess(0x1000, false, pid);
            if (p == IntPtr.Zero) return;
            try
            {
                var s = new StringBuilder(1024); int n = 1024;
                if (QueryFullProcessImageName(p, 0, s, ref n)) path = s.ToString();
                var a = new StringBuilder(512); n = 512;
                if (GetApplicationUserModelId(p, ref n, a) == 0) aumid = a.ToString();
            }
            finally { CloseHandle(p); }
        }

        public static string WindowAumid(IntPtr h)
        {
            try
            {
                Guid g = new Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"); IPropertyStore ps;
                if (SHGetPropertyStoreForWindow(h, ref g, out ps) != 0 || ps == null) return "";
                var k = new PROPKEY { g = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"), pid = 5 };
                PROPVAR v; string r = "";
                if (ps.GetValue(ref k, out v) == 0) { if (v.vt == 31) r = Marshal.PtrToStringUni(v.p); PropVariantClear(ref v); }
                Marshal.ReleaseComObject(ps);
                return r ?? "";
            }
            catch { return ""; }
        }

        [DllImport("kernel32.dll")] static extern bool SetProcessWorkingSetSize(IntPtr p, IntPtr a, IntPtr b);
        [DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess();
        // Hands memory that was only needed for starting back to Windows.
        public static void Trim() { SetProcessWorkingSetSize(GetCurrentProcess(), (IntPtr)(-1), (IntPtr)(-1)); }
        public static BitmapSource ShellIcon(string parsing, int px, int flags = 4)
        {
            try
            {
                Guid g = new Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"); IShellItemImageFactory f;
                if (SHCreateItemFromParsingName(parsing, IntPtr.Zero, ref g, out f) != 0 || f == null) return null;
                IntPtr hb; int hr = f.GetImage(new SIZE(px, px), flags, out hb);
                Marshal.ReleaseComObject(f);
                if (hr != 0 || hb == IntPtr.Zero) return null;
                try
                {
                    var bm = new byte[32]; GetObject(hb, 32, bm);
                    int w = BitConverter.ToInt32(bm, 4), h = Math.Abs(BitConverter.ToInt32(bm, 8));
                    if (w <= 0 || h <= 0) return null;
                    var bi = new BMIH { size = 40, w = w, h = -h, planes = 1, bits = 32 };
                    var buf = new byte[w * h * 4]; IntPtr dc = GetDC(IntPtr.Zero);
                    GetDIBits(dc, hb, 0, (uint)h, buf, ref bi, 0); ReleaseDC(IntPtr.Zero, dc);
                    bool any = false; for (int i = 3; i < buf.Length; i += 4) if (buf[i] != 0) { any = true; break; }
                    if (!any) for (int i = 3; i < buf.Length; i += 4) buf[i] = 255;
                    // Straight-alpha sources would overflow a premultiplied format, so clamp.
                    for (int i = 0; i < buf.Length; i += 4) { byte a = buf[i + 3]; if (buf[i] > a) buf[i] = a; if (buf[i + 1] > a) buf[i + 1] = a; if (buf[i + 2] > a) buf[i + 2] = a; }
                    var b = BitmapSource.Create(w, h, 96, 96, PixelFormats.Pbgra32, null, buf, w * 4); b.Freeze(); return b;
                }
                finally { DeleteObject(hb); }
            }
            catch { return null; }
        }

        public static string Wallpaper() { var s = new StringBuilder(520); SystemParametersInfo(0x73, 520, s, 0); return s.ToString(); }

        public static void NoActivate(Window w)
        {
            IntPtr h = new WindowInteropHelper(w).EnsureHandle();
            SetWindowLong(h, -20, GetWindowLong(h, -20) | 0x08000000 | 0x80);
        }
        public static void ToolWindow(Window w)
        {
            IntPtr h = new WindowInteropHelper(w).EnsureHandle();
            SetWindowLong(h, -20, GetWindowLong(h, -20) | 0x80);
        }

        public static void Keys(params int[] vk)
        {
            foreach (int k in vk) keybd_event((byte)k, 0, Ext(k), UIntPtr.Zero);
            for (int i = vk.Length - 1; i >= 0; i--) keybd_event((byte)vk[i], 0, Ext(vk[i]) | 2, UIntPtr.Zero);
        }
        static uint Ext(int k) { return (k == 0x5B || (k >= 0x21 && k <= 0x2E) || k >= 0xA6 && k <= 0xB7) ? 1u : 0u; }

        public static void Activate(IntPtr h)
        {
            if (IsIconic(h)) ShowWindowAsync(h, 9);
            if (!SetForegroundWindow(h) || GetForegroundWindow() != h) SwitchToThisWindow(h, true);
        }
    }

    static class Audio
    {
        static IAudioEndpointVolume Get()
        {
            try
            {
                var e = (IMMDeviceEnumerator)new MMDeviceEnumerator(); IMMDevice d;
                if (e.GetDefaultAudioEndpoint(0, 1, out d) != 0) return null;
                Guid g = new Guid("5CDF2C82-841E-4546-9722-0CF74078229A"); object o;
                return d.Activate(ref g, 23, IntPtr.Zero, out o) == 0 ? (IAudioEndpointVolume)o : null;
            }
            catch { return null; }
        }
        public static double Volume
        {
            get { var v = Get(); float f = 0; if (v != null) v.GetMasterVolumeLevelScalar(out f); return f; }
            set { var v = Get(); if (v == null) return; v.SetMasterVolumeLevelScalar((float)Math.Max(0, Math.Min(1, value)), IntPtr.Zero); if (value > 0) v.SetMute(false, IntPtr.Zero); }
        }
    }

    // Hides the Windows taskbar while the launcher runs and puts it back exactly as it was.
    static class Taskbar
    {
        static string StateFile { get { return System.IO.Path.Combine(Conf.Dir, "taskbar.txt"); } }
        static APPBARDATA D() { var d = new APPBARDATA(); d.cbSize = Marshal.SizeOf(d); d.hWnd = N.FindWindow("Shell_TrayWnd", null); return d; }
        static IEnumerable<IntPtr> Bars()
        {
            IntPtr p = N.FindWindow("Shell_TrayWnd", null); if (p != IntPtr.Zero) yield return p;
            IntPtr s = IntPtr.Zero;
            while ((s = N.FindWindowEx(IntPtr.Zero, s, "Shell_SecondaryTrayWnd", null)) != IntPtr.Zero) yield return s;
        }
        [DllImport("user32.dll")] static extern IntPtr SendMessageTimeout(IntPtr h, uint m, IntPtr w, IntPtr l, uint f, uint ms, out IntPtr r);
        // There, and answering. Talking to it earlier would hold everything up until it does.
        public static bool Awake { get { IntPtr r, h = N.FindWindow("Shell_TrayWnd", null); return h != IntPtr.Zero && SendMessageTimeout(h, 0, IntPtr.Zero, IntPtr.Zero, 2, 80, out r) != IntPtr.Zero; } }
        public static bool Hidden;
        public static void Hide()
        {
            if (!Awake) { Hidden = true; AppBar.Late = true; return; }
            var d = D();
            if (!System.IO.File.Exists(StateFile)) System.IO.File.WriteAllText(StateFile, ((int)N.SHAppBarMessage(4, ref d)).ToString());
            d.lParam = (IntPtr)1; N.SHAppBarMessage(10, ref d);
            Hidden = true; Enforce();
        }
        public static void Enforce() { if (Hidden) foreach (var h in Bars()) if (N.IsWindowVisible(h)) N.ShowWindowAsync(h, 0); }
        public static void Restore()
        {
            Hidden = false;
            if (System.IO.File.Exists(StateFile))
            {
                int s; int.TryParse(System.IO.File.ReadAllText(StateFile), out s);
                var d = D(); d.lParam = (IntPtr)s; N.SHAppBarMessage(10, ref d);
                try { System.IO.File.Delete(StateFile); } catch { }
            }
            foreach (var h in Bars()) N.ShowWindow(h, 8);
        }
    }

    // Reserves a strip of the screen so maximised windows stop at the menu bar and the Dock.
    class AppBar
    {
        readonly IntPtr h; readonly uint edge; readonly System.Drawing.Rectangle scr; readonly int size; bool on; public static bool Late; // something still has to be told to the taskbar
        public AppBar(Window w, uint edge, System.Windows.Forms.Screen s, int px) { h = new WindowInteropHelper(w).EnsureHandle(); this.edge = edge; scr = s.Bounds; size = px; }
        APPBARDATA D() { var d = new APPBARDATA(); d.cbSize = Marshal.SizeOf(d); d.hWnd = h; d.edge = edge; d.msg = 0x8001; return d; }
        public void Set()
        {
            if (!Taskbar.Awake) { Late = true; return; } var d = D(); if (!on) { N.SHAppBarMessage(0, ref d); on = true; }
            d.rc = new RECT { L = scr.Left, R = scr.Right, T = edge == 3 ? scr.Bottom - size : scr.Top, B = edge == 1 ? scr.Top + size : scr.Bottom }; if (edge == 0) d.rc.R = scr.Left + size; if (edge == 2) d.rc.L = scr.Right - size;
            N.SHAppBarMessage(3, ref d);
        }
        public void Reset() { on = false; Set(); }
        public void Remove() { if (!on) return; var d = D(); N.SHAppBarMessage(1, ref d); on = false; }
    }
}
