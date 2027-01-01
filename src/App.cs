using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Threading;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

[assembly: System.Reflection.AssemblyTitle("ashikuOS launcher")]
[assembly: System.Reflection.AssemblyProduct("ashikuOS")]
[assembly: System.Reflection.AssemblyVersion("2.9.5.0")]
[assembly: System.Reflection.AssemblyFileVersion("2.9.5.0")]

namespace AshikuOS
{
    static class App
    {
        public const string Version = "2.9.5"; public static bool Test; public static double S = 1; public static readonly uint Pid = (uint)Process.GetCurrentProcess().Id;
        public static Dock Dock; static readonly List<MenuBar> bars = new List<MenuBar>(); public static List<MenuBar> Bars { get { return bars; } } static AppBar dockStrip; static readonly List<Desk> desks = new List<Desk>(); static DateTime iconDay = DateTime.Today; static readonly List<AppBar> strips = new List<AppBar>(); static Application app; static DispatcherTimer tick; static bool keepTaskbar, quitting; static uint cmdMsg, tbMsg; static string file; static string[] frameTest; static int netTick; static IntPtr hot; const string SinkName = "ashikuOS.sink"; static HwndSource sink;
        public static string SpotKey = "Alt+Space";
        static readonly string Exe = typeof(App).Assembly.Location;
        public static string LoginLink { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "ashikuOS.lnk"); } }

        public static int Run(string[] a)
        {
            if (a.Length == 2 && a[0] == "--make-icon") { Icons.WriteIco(a[1]); return 0; }
            if (a.Length == 2 && a[0] == "--pdf") return PdfHost.Run(a[1]);
            if (a.Length == 1 && a[0] == "--restore") { Taskbar.Restore(); Pointer.Restore(); return 0; }
            if (a.Length == 2 && a[0] == "--import") return MacIcons.Import(a[1]) > 0 ? 0 : 1;
            if (a.Length == 2 && a[0] == "--guard") { int code = 0; double ran = 0; try { var p = Process.GetProcessById(int.Parse(a[1])); IntPtr ph = p.Handle; DateTime from = p.StartTime; p.WaitForExit(); ran = (DateTime.Now - from).TotalSeconds; GetExitCodeProcess(ph, out code); } catch { }
                Pointer.Restore(); if (!File.Exists(Path.Combine(Conf.Dir, "taskbar.txt"))) return 0; Taskbar.Restore();
                // It ended by itself: start it again, unless it had only just opened, or someone ended it in Task Manager (code 1).
                if (code != 0 && code != 1 && code != 0x40010004 /* Windows is shutting down */ && ran > 60) { Conf.Log(new Exception("ashikuOS ended unexpectedly, code 0x" + code.ToString("X8") + "; started again")); Process.Start(new ProcessStartInfo(Exe) { UseShellExecute = false }); } return 0;
            }
            if (a.Length == 4 && a[0] == "--frametest") frameTest = a; Test = a.Length == 2 && a[0] == "--selftest"; file = Test ? Path.GetFullPath(a[1]) : null;
            if (Test && a[1].EndsWith("dark")) UI.Dark = true;
            cmdMsg = N.RegisterWindowMessage("ashikuOS.command"); tbMsg = N.RegisterWindowMessage("TaskbarCreated");
            bool first = true; Mutex mx = Test || frameTest != null ? null : new Mutex(true, "ashikuOS.single", out first);
            if (!first && a.Contains("--login")) return 0; if (!first) { int c = a.Contains("--quit") ? 1 : a.Contains("--spotlight") ? 2 : a.Contains("--mission") ? 4 : a.Contains("--finder") ? 5 : a.Contains("--genie") ? 6 : a.Contains("--measure") ? 7 : a.Contains("--settings") ? 8 : 3; IntPtr arg = c == 6 ? (IntPtr)long.Parse(a[1]) : IntPtr.Zero; IntPtr to = N.FindWindow(null, SinkName); if (c > 1) N.AllowSetForegroundWindow(-1); N.PostMessage(to, cmdMsg, (IntPtr)c, arg); return 0; }
            if (a.Contains("--quit")) return 0; if (first && !Test && frameTest == null && Updates.AtStart()) return 0;
            keepTaskbar = a.Contains("--keep-taskbar"); app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            app.DispatcherUnhandledException += delegate(object s, DispatcherUnhandledExceptionEventArgs e) { Conf.Log(e.Exception); e.Handled = true; if (Test) app.Shutdown(1); };
            app.Startup += delegate { Start(); }; app.SessionEnding += delegate { Cleanup(); }; int r = app.Run(); GC.KeepAlive(mx); return r;
        }

        static void Start()
        {
            using (var g = System.Drawing.Graphics.FromHwnd(IntPtr.Zero)) S = g.DpiX / 96.0;
            if (frameTest != null) { FrameTest(); return; }
            if (!Test && !keepTaskbar && Boot.On) { calm = true; StartLog.Mark("start"); Boot.Play(false); StartLog.Mark("startup screen"); } if (!Test) Hurry(true);
            if (Conf.Get("soft", Light ? "1" : "0") == "1") RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;
            Daylight.Begin(); UI.LoadWall(); StartLog.Mark("wallpaper"); Build(); StartLog.Mark("menu bar, desktop, Dock");
            var t = new Thread(delegate()
            {
                bool quickly = !Test && Apps.Remembered(); if (!quickly) try { Apps.Load(); } catch (Exception e) { Conf.Log(e); } StartLog.Mark(quickly ? "apps remembered" : "apps read");
                app.Dispatcher.BeginInvoke((Action)delegate { Dock.LoadPins(); if (Test) SelfTest(); else { foreach (var k in desks) k.Restyle(); Tick(); Frames.Start(); Keys2.Start(); if (Pointer.On) Pointer.Apply(); StartLog.Mark("icons"); app.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, (Action)delegate { filled = true; Reveal(); }); if (calm) After(); else Settled(); Notes.Start(); } });
                while (Settling && !quitting) Thread.Sleep(500); if (quickly) { try { Apps.Load(); } catch (Exception e) { Conf.Log(e); } app.Dispatcher.BeginInvoke((Action)delegate { if (Dock != null && !quitting) Dock.Again(); }); } if (!Test) { KeepLogin(); Application.Current.Dispatcher.BeginInvoke((Action)LockScreen.Keep); Lettering.Tidy(); Apps.Prepare(); Thread.Sleep(4000); GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); N.Trim(); }
            }); t.SetApartmentState(ApartmentState.STA); t.IsBackground = true; t.Start();
            if (Test) return;
            if (!keepTaskbar) { Taskbar.Hide(); Process.Start(new ProcessStartInfo(Exe, "--guard " + Pid) { UseShellExecute = false }); }
            tick = new DispatcherTimer { Interval = Pace }; tick.Tick += delegate { Tick(); }; tick.Start(); if (AppBar.Late) { var w = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) }; w.Tick += delegate { Arrived(); if (!AppBar.Late) { w.Stop(); StartLog.Mark("Windows taskbar put away"); Reveal(); } }; w.Start(); }
            Microsoft.Win32.SystemEvents.DisplaySettingsChanged += delegate { app.Dispatcher.BeginInvoke((Action)Rebuild); };
            Microsoft.Win32.SystemEvents.UserPreferenceChanged += delegate(object s, Microsoft.Win32.UserPreferenceChangedEventArgs e) { if (e.Category == Microsoft.Win32.UserPreferenceCategory.Desktop) app.Dispatcher.BeginInvoke((Action)WallCheck); };
        }
        static bool calm, filled, shown;
        // Right after logging in the taskbar of Windows is not there yet, or too busy to answer. Everything else goes on; this part follows once it is.
        static void Arrived() { if (quitting || !AppBar.Late || !Taskbar.Awake) return; AppBar.Late = false; if (Taskbar.Hidden) Taskbar.Hide(); foreach (var s in strips) s.Set(); }
        // Shows the finished desktop, in one go. The taskbar gets a few seconds to appear first, so that it cannot be seen coming and going.
        static void Reveal()
        {
            if (!filled || shown) return; if (AppBar.Late && Born < 5) { var w = new DispatcherTimer { Interval = TimeSpan.FromSeconds(Math.Max(.1, 5.1 - Born)) }; w.Tick += delegate { w.Stop(); Reveal(); }; w.Start(); return; }
            shown = true; StartLog.Mark("ready"); Boot.Ready(); if (!Boot.Busy) Cover.Close(); var d = new DispatcherTimer { Interval = TimeSpan.FromSeconds(8) }; d.Tick += delegate { if (AppBar.Late) return; d.Stop(); StartLog.Save(Conf.Dir, false); }; d.Start(); Settle();
        }
        // After logging in a dozen programs open at once. Until that is over, whatever can wait does: the list of apps, tidying up, the moving wallpaper. A minute at most.
        static volatile bool settling = true; public static bool Settling { get { return settling && !Test; } }
        [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern bool GetSystemTimes(out long i, out long k, out long u);
        static void Settle()
        {
            var t = new Thread(delegate()
            {
                if (Entry.AtLogin) { int quiet = 0; long i0, k0, u0; GetSystemTimes(out i0, out k0, out u0); for (int n = 0; n < 60 && quiet < 4; n++) { Thread.Sleep(1000); long i, k, u; GetSystemTimes(out i, out k, out u); double busy = 1 - (i - i0) / (double)Math.Max(1, k + u - k0 - u0); i0 = i; k0 = k; u0 = u; quiet = busy < .4 ? quiet + 1 : 0; if (n % 10 == 0) StartLog.Mark("computer " + (int)(busy * 100) + "% busy"); } }
                else Thread.Sleep(3000);
                settling = false; StartLog.Mark("settled"); Hurry(false); app.Dispatcher.BeginInvoke((Action)Tick); Thread.Sleep(20000); StartLog.Save(Conf.Dir, true); app.Dispatcher.BeginInvoke((Action)delegate { if (gap != null) gap.Stop(); });
            }) { IsBackground = true, Priority = ThreadPriority.BelowNormal }; t.Start();
            // Writes down when ashikuOS itself could not answer for a moment.
            var w = Stopwatch.StartNew(); gap = new DispatcherTimer(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(100) }; gap.Tick += delegate { if (w.ElapsedMilliseconds > 400) StartLog.Mark("no answer for " + w.ElapsedMilliseconds + " ms" + (doing == "" ? "" : ", " + doing)); doing = ""; w.Restart(); }; gap.Start();
        }
        static DispatcherTimer gap; static string doing = "";
        static double Born { get { return (DateTime.Now - Process.GetCurrentProcess().StartTime).TotalSeconds; } }
        static void Hurry(bool on) { try { Process.GetCurrentProcess().PriorityClass = on ? ProcessPriorityClass.AboveNormal : ProcessPriorityClass.Normal; } catch (Exception) { } }
        // While the startup screen is up, nothing else may sit above it.
        public static bool Calm { get { return calm; } }
        static void After() { var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(60) }; t.Tick += delegate { if (Boot.Busy) return; t.Stop(); calm = false; StartLog.Mark("startup screen gone"); foreach (var b in bars) b.W.Topmost = true; Dock.W.Topmost = true; Settled(); }; t.Start(); }
        static void Settled() { Updates.Start(); if (Conf.Get("refresh", "") == "") Dialogs.AskRefresh().Closed += delegate { if (!Updates.Asked) Dialogs.AskUpdate(); }; else if (!Updates.Asked) Dialogs.AskUpdate(); }
        // Fewer moving parts for computers with little memory or a slow processor.
        static bool Little { get { double g = new Sys.Mem().TotalGB; return g > 0 && g <= 4.5; } }
        static readonly bool weak = Environment.ProcessorCount <= 2 || Little; public static string LightDefault { get { return weak ? "1" : "0"; } }
        public static bool Light { get { return Conf.Get("light", LightDefault) == "1"; } }
        // Windows tells us when a window opens, closes or comes forward, so the regular look round can be slow.
        static TimeSpan Pace { get { return TimeSpan.FromMilliseconds(Light ? 2000 : 1200); } } static DispatcherTimer soon;
        public static void Soon() { if (quitting || Test || tick == null) return; if (soon == null) { soon = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(90) }; soon.Tick += delegate { soon.Stop(); Tick(); }; } if (!soon.IsEnabled) soon.Start(); }
        public static void LightChanged() { if (tick != null) tick.Interval = Pace; Restyle(); }
        static string wallKey = "";
        static string WallKey() { string p = N.Wallpaper(); return p + (File.Exists(p) ? File.GetLastWriteTimeUtc(p).Ticks.ToString() : ""); }
        static void WallCheck() { string k = WallKey(); if (k == wallKey) return; wallKey = k; if (System.Windows.Forms.Screen.AllScreens.Any(s => Displays.Wall(s) == "Windows")) Repaper(); }
        public static void Repaper() { UI.LoadWall(); Restyle(); LockScreen.Apply(); }

        static void Build()
        {
            built = Layout; wallKey = WallKey(); foreach (var s in System.Windows.Forms.Screen.AllScreens) { if (Test && !s.Primary) continue; var k = new Desk(s); k.Show(); desks.Add(k); } foreach (var s in System.Windows.Forms.Screen.AllScreens.OrderBy(z => z.Primary ? 0 : 1)) { if (Test && !s.Primary) continue; var b = new MenuBar(s); b.W.Show(); bars.Add(b); if (!Test) strips.Add(new AppBar(b.W, 1, s, (int)Math.Ceiling(MenuBar.H * S))); }
            Dock = new Dock(); Dock.W.Show(); dockKey = DockAt(0) + "/" + DockAt(2); if (Test) return;
            foreach (var s in strips) s.Set(); DockStrip();
            if (sink == null) { /* Broadcasts such as TaskbarCreated skip owned windows, so listen on a hidden unowned one. */ sink = new HwndSource(new HwndSourceParameters(SinkName) { Width = 0, Height = 0, WindowStyle = unchecked((int)0x80000000), ExtendedWindowStyle = 0x80 }); sink.AddHook(Hook); } hot = sink.Handle;
            if (!N.RegisterHotKey(hot, 1, 0x4001, 0x20)) { SpotKey = "Ctrl+Alt+Space"; N.RegisterHotKey(hot, 1, 0x4003, 0x20); }
            N.RegisterHotKey(hot, 2, 0x4003, 0x4C);
        }
        static void Teardown() { Pop.CloseAll(); Banner.CloseAll(); if (Pad.Current != null) Pad.Current.Close(); Frames.Stop(); foreach (var s in strips) s.Remove(); strips.Clear(); dockStrip = null; N.UnregisterHotKey(hot, 1); N.UnregisterHotKey(hot, 2); foreach (var b in bars) b.W.Close(); bars.Clear(); foreach (var k in desks) k.Close(); desks.Clear(); Dock.Stop(); }
        static void DockStrip() { if (dockStrip != null) { dockStrip.Remove(); strips.Remove(dockStrip); dockStrip = null; } if (Dock.Hides) return; dockStrip = new AppBar(Dock.W, Dock.Edge, Displays.Dock, (int)Math.Ceiling(Dock.Reserved * S)); strips.Add(dockStrip); dockStrip.Set(); }
        static DispatcherTimer stripSoon;
        // The reserved strip follows the Dock a moment later, so windows don't jump while a slider is being dragged.
        public static void DockChanged() { Dock.Configure(); if (Test) { Clear(); return; } if (stripSoon == null) { stripSoon = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(350) }; stripSoon.Tick += delegate { stripSoon.Stop(); DockStrip(); Clear(); Tick(); }; } stripSoon.Stop(); stripSoon.Start(); }
        // Windows also says "the screens changed" when they only woke up, as after the lock screen. Then everything is where it should be and nothing needs to be built again.
        static string Layout { get { return string.Join(" ", System.Windows.Forms.Screen.AllScreens.Select(s => s.DeviceName + s.Bounds + s.Primary)); } } static string built = "";
        public static Desk MainDesk { get { return desks.FirstOrDefault(k => k.Main); } } public static bool Quitting { get { return quitting; } } public static void FilesChanged() { var k = MainDesk; if (k != null) k.Reread(); }
        static bool InPlace() { if (built != Layout) return false; foreach (var k in desks) { RECT r; var s = System.Windows.Forms.Screen.AllScreens.FirstOrDefault(z => k.On(z)); if (s == null || !N.GetWindowRect(new WindowInteropHelper(k.W).Handle, out r) || r.L != s.Bounds.Left || r.T != s.Bounds.Top || r.R != s.Bounds.Right || r.B != s.Bounds.Bottom) return false; } return true; }
        static void Rebuild() { if (quitting) return; if (InPlace()) { doing = "screens woke up"; Tick(); return; } doing = "screens changed"; Teardown(); UI.LoadWall(); Build(); Dock.LoadPins(); Tick(); Frames.Start(); SettingsWin.Again(); }

        static IntPtr Hook(IntPtr h, int m, IntPtr w, IntPtr l, ref bool done)
        {
            if (m == 0x312) { if ((int)w == 1) Spotlight(); else Launchpad(); done = true; }
            else if ((uint)m == cmdMsg) { int c = (int)w; if (c == 1) app.Dispatcher.BeginInvoke((Action)Quit); else if (c == 2) Spotlight(); else if (c == 4) Mission.Toggle(); else if (c == 5) FinderWin.Open(); else if (c == 7) Feel.Measure(); else if (c == 8) SettingsWin.Open("Text"); else if (c == 6) { if (N.IsIconic(l)) Genie.Restore(l); else Genie.Minimize(l); } else Launchpad(); done = true; }
            else if ((uint)m == tbMsg) { foreach (var s in strips) s.Reset(); if (!keepTaskbar) Taskbar.Hide(); }
            return IntPtr.Zero;
        }

        // A film or a game that fills a screen, also while you work on the other one. Small windows on top of it do not count.
        static bool Film(System.Windows.Forms.Screen s, List<Win> open)
        {
            var b = s.Bounds; foreach (var w in open) { RECT r; if (N.IsIconic(w.H) || !N.GetWindowRect(w.H, out r)) continue; double x = Math.Min(r.R, b.Right) - Math.Max(r.L, b.Left), y = Math.Min(r.B, b.Bottom) - Math.Max(r.T, b.Top); if (x <= 0 || y <= 0 || x * y < b.Width * (double)b.Height * .5) continue; return r.L <= b.Left && r.T <= b.Top && r.R >= b.Right && r.B >= b.Bottom && !FinderWin.Mine(w.H) && !Frames.Stray(w.H); } return false;
        }
        [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern bool GetExitCodeProcess(IntPtr h, out int code);
        static IntPtr last;
        public static void Tick()
        {
            if (quitting || Test || Dock == null) return;
            try
            {
                Daylight.Look(); Arrived(); Taskbar.Enforce(); var open = Apps.Windows(); Dock.Update(open); Frames.Sync(open); if (iconDay != DateTime.Today) { iconDay = DateTime.Today; foreach (var x in Apps.All.Where(z => z.Name.EndsWith("Calendar"))) { x.Icon = null; Apps.Icon(x, true); Dock.Redraw(x); } } IntPtr f = N.GetForegroundWindow(); uint pid; N.GetWindowThreadProcessId(f, out pid); bool own = desks.Any(k => k.Handle == f); if (pid == Pid && !own && !FinderWin.Mine(f)) f = last; own = desks.Any(k => k.Handle == f); last = f;
                string cls = N.Class(f); bool desk = own || f == IntPtr.Zero || cls == "Progman" || cls == "WorkerW" || cls == "Shell_TrayWnd"; var a = desk ? Apps.Finder : Apps.Of(f) ?? Apps.Finder;
                string fs = desk ? null : System.Windows.Forms.Screen.FromHandle(f).DeviceName; var wl = bars.Count > 1 ? open.Where(z => !N.IsIconic(z.H)).ToList() : null;
                if (!desk && pid != Pid) Notes.Saw(a); foreach (var k in desks) k.Watch(open); foreach (var b in bars) { bool here = bars.Count == 1 || (fs == null ? b.Scr.Primary : b.Scr.DeviceName == fs); if (here) b.SetApp(a, desk ? IntPtr.Zero : f); else { var t = wl.FirstOrDefault(z => System.Windows.Forms.Screen.FromHandle(z.H).DeviceName == b.Scr.DeviceName); b.SetApp(t == null ? Apps.Finder : t.App, t == null ? IntPtr.Zero : t.H); } b.Focus(here); b.Clock(); }
                if (netTick++ % 8 == 0) ThreadPool.QueueUserWorkItem(delegate { bool up, wifi; string n; NetState(out up, out wifi, out n); bool full = Feel.TrashFull(); app.Dispatcher.BeginInvoke((Action)delegate { foreach (var b in bars) b.Net(up, wifi); if (Dock != null) Dock.SetTrash(full); }); });
                RECT r; N.GetWindowRect(f, out r); 
                string dockOn = Displays.Dock.DeviceName; foreach (var b in bars) { var s = b.Scr.Bounds; bool full = !desk && pid != Pid && !Frames.Stray(f) && r.L <= s.Left && r.T <= s.Top && r.R >= s.Right && r.B >= s.Bottom || !(desk && b.Scr.Primary) && b.Scr.DeviceName != fs && Film(b.Scr, open); Vis(b.W, !full); if (b.Scr.DeviceName == dockOn) Vis(Dock.W, !full); }
            }
            catch (Exception e) { Conf.Log(e); }
        }
        // Something fills the main screen, so nothing should slide over it.
        public static bool Filled { get { var b = bars.FirstOrDefault(z => z.Scr.Primary); return b != null && b.W.Visibility != Visibility.Visible; } }
        static void Vis(Window w, bool on) { var v = on ? Visibility.Visible : Visibility.Hidden; if (w.Visibility != v) w.Visibility = v; }

        public static void NetState(out bool up, out bool wifi, out string name)
        {
            up = wifi = false; name = "";
            try { foreach (var n in NetworkInterface.GetAllNetworkInterfaces()) { if (n.OperationalStatus != OperationalStatus.Up || n.NetworkInterfaceType == NetworkInterfaceType.Loopback || n.NetworkInterfaceType == NetworkInterfaceType.Tunnel) continue; if (n.GetIPProperties().GatewayAddresses.Count == 0) continue; up = true; name = n.Name; wifi = n.NetworkInterfaceType == NetworkInterfaceType.Wireless80211; if (!wifi) return; } } catch { }
        }

        static DateTime spotAt; static Spot spot;
        public static void Spotlight() { if (Pad.Current != null) Pad.Current.Close(); if (spot != null && Pop.Current != null && Pop.Current.W == spot.W) { Pop.CloseAll(); return; } spotAt = DateTime.Now; spot = new Spot(); N.SetForegroundWindow(new WindowInteropHelper(spot.W).EnsureHandle()); spot.Show(); N.SetForegroundWindow(new WindowInteropHelper(spot.W).Handle); }
        public static void Launchpad() { Pop.CloseAll(); if (Pad.Current != null) { Pad.Current.Close(); return; } var p = new Pad(); N.SetForegroundWindow(new WindowInteropHelper(p.W).Handle); N.SetWindowPos(new WindowInteropHelper(Dock.W).Handle, (IntPtr)(-1), 0, 0, 0, 0, 0x13); }
        // How much of the main screen the Dock takes at an edge (0 left, 2 right), so that nothing on the desktop lies under it.
        public static double DockAt(uint edge) { return Dock == null || Dock.Hides || Dock.Edge != edge || !Displays.Dock.Primary ? 0 : Dock.Reserved; }
        static void Clear() { string k = DockAt(0) + "/" + DockAt(2); if (k == dockKey) return; dockKey = k; foreach (var d in desks) if (d.Main) d.Restyle(); } static string dockKey = "0/0";
        public static void Rewidget() { foreach (var k in desks) k.Widgets(); }
        public static void Restyle() { foreach (var b in bars) b.Restyle(); foreach (var k in desks) k.Restyle(); Dock.Restyle(); Frames.Restyle(); netTick = 0; Tick(); }
        public static void ToggleDark() { UI.Dark = !UI.Dark; Conf.Set("dark", UI.Dark ? "1" : "0"); Daylight.ByHand(); Restyle(); }
        public static void ToggleMagnify() { Conf.Set("magnify", Conf.Get("magnify", "1") == "1" ? "0" : "1"); DockChanged(); }
        public static void ToggleTaskbar() { if (Taskbar.Hidden) { Taskbar.Restore(); keepTaskbar = true; } else { keepTaskbar = false; Taskbar.Hide(); Process.Start(new ProcessStartInfo(Exe, "--guard " + Pid) { UseShellExecute = false }); } }
        public static void ToggleLogin() { SetLogin(!File.Exists(LoginLink)); }
        public static void SetLogin(bool on)
        {
            Conf.Set("login", on ? "1" : "0"); try { if (!on) { Login.Drop(); if (File.Exists(LoginLink)) File.Delete(LoginLink); return; } dynamic sh = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")); dynamic k = sh.CreateShortcut(LoginLink); k.TargetPath = Exe; k.WorkingDirectory = Path.GetDirectoryName(Exe); k.Arguments = "--login"; k.Save(); Login.Keep(Exe); } catch (Exception e) { Conf.Log(e); }
        }
        // Puts the login shortcut back when it was lost, or when the program has moved to another folder.
        static void KeepLogin()
        {
            try { string had = null, args = ""; if (File.Exists(LoginLink)) { dynamic sh = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")); dynamic k = sh.CreateShortcut(LoginLink); had = k.TargetPath; args = k.Arguments; }
                bool mine = string.Equals(had, Exe, StringComparison.OrdinalIgnoreCase); if (Conf.Get("login", "") != "1" && !(mine && Conf.Get("login", "") == "")) return; if (mine && args == "--login") Login.Keep(Exe); else SetLogin(true); } catch (Exception e) { Conf.Log(e); }
        }
        // "/g" and "/sg" are "/r" and "/s" with one more thing: Windows signs in by itself at the next start and locks at once, so ashikuOS gets ready behind the lock screen. The password is still asked.
        public static bool Early { get { return Conf.Get("early", "0") == "1"; } }
        public static void Power(string f) { if (Early) f = f == "/r" ? "/g" : f == "/s" ? "/sg" : f; Process.Start(new ProcessStartInfo("shutdown.exe", f + " /t 0") { UseShellExecute = false, CreateNoWindow = true }); }
        static void Cleanup() { if (quitting) return; quitting = true; Notes.Stop(); if (tick != null) tick.Stop(); Keys2.Stop(); Pointer.Restore(); FinderWin.CloseAll(); try { Teardown(); } catch (Exception e) { Conf.Log(e); } if (Taskbar.Hidden) Taskbar.Restore(); }
        public static void Quit() { Cleanup(); app.Shutdown(); }

        // Draws every surface off-screen onto the wallpaper and saves pictures, so the look can be checked without touching the desktop.
        static void Pump(int ms) { var f = new DispatcherFrame(); var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) }; t.Tick += delegate { t.Stop(); f.Continue = false; }; t.Start(); Dispatcher.PushFrame(f); }
        static void Shot(string name, params Window[] ws)
        {
            Pump(350); var v = new DrawingVisual(); using (var d = v.RenderOpen()) { d.DrawImage(UI.WallFull, new Rect(0, 0, UI.PW, UI.PH)); foreach (var w in new[] { desks[0].W }.Concat(ws)) { var p = (Point)w.Tag; var c = (FrameworkElement)w.Content; var r = new RenderTargetBitmap((int)w.ActualWidth, (int)w.ActualHeight, 96, 96, PixelFormats.Pbgra32); r.Render(c); d.DrawImage(r, new Rect(p.X, p.Y, r.Width, r.Height)); } }
            var o = new RenderTargetBitmap((int)UI.PW, (int)UI.PH, 96, 96, PixelFormats.Pbgra32); o.Render(v); var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(o)); using (var s = File.Create(Path.Combine(file, name + ".png"))) e.Save(s);
        }
        // The pictures for the short film on GitHub, drawn off screen: "--selftest <folder>film".
        public static string User { get { return DemoDesk != null ? "Your Name" : Environment.UserName; } }
        static int cut; static Scenes.Live set; static Window stage; static StreamWriter list;
        static void Stage(string wall) { Conf.Test("wall", wall); UI.LoadWall(); Restyle(); if (stage != null) { set.End(); stage.Close(); } Scenes.Live.Forget(); set = new Scenes.Live(wall, new Rect(0, 0, UI.PW, UI.PH)); stage = UI.Bare(); stage.Width = UI.PW; stage.Height = UI.PH; stage.Left = -9000; stage.Content = set.View; stage.Show(); set.Go(true); Pump(500); }
        static void Cut(string scene, int n, params Window[] ws)
        {
            for (int k = 0; k < n; k++)
            {
                Pump(15); desks[0].Clear(); var v = new DrawingVisual(); using (var d = v.RenderOpen()) { var bg = new RenderTargetBitmap((int)UI.PW, (int)UI.PH, 96, 96, PixelFormats.Pbgra32); bg.Render(set.View); d.DrawImage(bg, new Rect(0, 0, UI.PW, UI.PH)); foreach (var w in new[] { desks[0].W }.Concat(ws)) { var p = (Point)w.Tag; var r = new RenderTargetBitmap((int)w.ActualWidth, (int)w.ActualHeight, 96, 96, PixelFormats.Pbgra32); r.Render((FrameworkElement)w.Content); d.DrawImage(r, new Rect(p.X, p.Y, r.Width, r.Height)); } }
                var o = new RenderTargetBitmap((int)UI.PW, (int)UI.PH, 96, 96, PixelFormats.Pbgra32); o.Render(v); var e = new JpegBitmapEncoder { QualityLevel = 95 }; e.Frames.Add(BitmapFrame.Create(o)); using (var s = File.Create(Path.Combine(file, "f" + cut.ToString("000") + ".jpg"))) e.Save(s); list.WriteLine(cut++ + " " + scene);
            }
        }
        static void Film()
        {
            Conf.Test("autohide", "0"); Dock.Configure(); var b = bars[0]; Window w; string home = Path.Combine(file, "Studio"); list = new StreamWriter(Path.Combine(file, "frames.txt")); Conf.Test("dockfolders", home); Dock.LoadPins(); Stage("Blossom"); Dock.Update(Apps.All.Where(x => x.Name == "Google Chrome" || x.Name == "Paint").Select(x => new Win { App = x, Title = x.Name }).ToList()); for (int i = 0; i < 60; i++) { Dock.Glance(-1); Pump(12); } Pump(900);
            for (int i = 0; i < 26; i++) { double u = i / 25.0; Dock.Glance(.06 + .82 * (u * u * (3 - 2 * u))); Cut("dock", 1, b.W, Dock.W); } Restyle(); Dock.Glance(-3); Pump(400);
            Spot s1 = null; foreach (string q in new[] { "", "1", "12", "12*", "12*3", "12*36", "12*365" }) { Pop.CloseAll(); s1 = new Spot().Show(q); Cut("spotlight", 2, b.W, s1.W, Dock.W); } Cut("spotlight", 7, b.W, s1.W, Dock.W); Pop.CloseAll();
            FinderWin.DemoFile(home, "Brand guide.pdf", "Date Modified", out w); Pump(2200); Cut("finder", 13, b.W, w, Dock.W); w.Close(); FinderWin.DemoFile(home, "Morning hills.jpg", "Date Modified", out w); Pump(900); Cut("finder", 9, b.W, w, Dock.W); w.Close();
            Window fi; FinderWin.DemoFile(home, "Morning hills.jpg", "Date Modified", out fi); fi.Tag = new Point(140, 190); var inf = Info.Show(new List<FI> { FI.Of(Path.Combine(home, "Morning hills.jpg")) }); inf.Tag = new Point(1470, 70); Pump(1500); Cut("info", 15, b.W, fi, inf, Dock.W); Shot("s-info", b.W, fi, inf, Dock.W); inf.Close(); fi.Close();
            // The still pictures for the README and the store.
            Dock.Glance(.5); Shot("s-dock", b.W, Dock.W); Dock.Glance(-1); Pump(200); FinderWin.DemoFile(home, "Brand guide.pdf", "Date Modified", out fi); Pump(2200); Shot("s-finder", b.W, fi, Dock.W); fi.Close(); var s2 = new Spot().Show("12*365"); Shot("s-spotlight", b.W, s2.W, Dock.W); Pop.CloseAll();
            b.Demo("cc"); Shot("s-control", b.W, Pop.Current.W, Dock.W); Pop.CloseAll(); foreach (string pane in new[] { "Wallpaper", "Text" }) { SettingsWin.Open(pane); Pump(900); Shot("s-" + pane, b.W, SettingsWin.W, Dock.W); SettingsWin.W.Close(); } var pv = Viewer.Demo(Path.Combine(home, "Morning hills.jpg")); Pump(1500); Shot("s-preview", b.W, pv, Dock.W); pv.Close();
            Notes.Fake(); Dock.Mark(); b.Demo("clock"); Shot("s-notes", b.W, Pop.Current.W, Dock.W); Pop.CloseAll(); Notes.Clear(Notes.Waiting); Dock.Mark(); Conf.Test("clockface", "digital"); foreach (string n in new[] { "Solar System", "Moon Cat", "Together" }) { if (n == "Together") Conf.Test("widgetlist", "Clock,Date,Computer,Calendar,Note,Battery"); Scenes.Live.Forget(); Conf.Test("wall", n); UI.LoadWall(); Restyle(); Pump(900); Shot("s-" + n, b.W, Dock.W); } Conf.Test("widgetlist", "Clock,Date,Computer");
            Stage("Solar System"); set.Rush(2.2); Cut("solar", 34, b.W, Dock.W); foreach (string n in new[] { "Moon Cat", "Ducks", "Circuit" }) { Stage(n); Cut("wall " + n, 9, b.W, Dock.W); } list.Close(); set.End(); app.Shutdown();
        }
        static void Grab(string name, int x, int y, int w, int h) { using (var b = new System.Drawing.Bitmap(w, h)) { using (var g = System.Drawing.Graphics.FromImage(b)) g.CopyFromScreen(x, y, 0, 0, b.Size); b.Save(Path.Combine(frameTest[3], name + ".png")); } }
        static void FrameTest()
        {
            var std = (IntPtr)long.Parse(frameTest[1]); var own = (IntPtr)long.Parse(frameTest[2]); var o = new List<string>(); Frames.Only = new HashSet<IntPtr> { std, own }; UI.LoadWall(); Frames.Start(); Pump(900); Frames.Sync(); Pump(300);
            foreach (var h in new[] { std, own }) { o.Add(Frames.Info(h)); RECT r; N.GetWindowRect(h, out r); Grab(h == std ? "f-std" : "f-own", r.L - 6, r.T - 34, r.R - r.L + 12, 150); }
            foreach (var h in new[] { std, own })
            {
                RECT r; N.GetWindowRect(h, out r); N.SetWindowPos(h, IntPtr.Zero, r.L + 40, r.T + 60, 0, 0, 0x15); Pump(300); o.Add("moved  " + Frames.Info(h)); Frames.Press(h, 1); Pump(500); o.Add("yellow min=" + N.IsIconic(h) + " " + Frames.Info(h)); N.ShowWindow(h, 4); Pump(700); o.Add("back   " + Frames.Info(h));
                if (h == own) { Frames.Press(h, 2); Pump(700); Frames.Sync(); o.Add("green max=" + N.IsZoomed(h) + " " + Frames.Info(h)); Frames.Press(h, 2); Pump(700); o.Add("green again max=" + N.IsZoomed(h) + " " + Frames.Info(h)); }
                Frames.Press(h, 0); Pump(800); o.Add("red still open=" + N.IsWindowVisible(h));
            }
            File.WriteAllLines(Path.Combine(frameTest[3], "frames.txt"), o); Frames.Stop(); app.Shutdown();
        }
        // With --selftest, a "desktop" folder beside the pictures stands in for the real desktop.
        public static string DemoDesk { get { return Test && file != null && Directory.Exists(Path.Combine(file, "desktop")) ? Path.Combine(file, "desktop") : null; } }
        // The second screen, drawn off screen like the rest: its own wallpaper, menu bar and Dock; and the rules for placing screens and for day and night.
        static void Two(MenuBar b)
        {
            var o = new List<string>(); Action<string, bool> say = (n, ok) => o.Add((ok ? "ok    " : "WRONG ") + n);
            Func<double, double, Rect> S = (x, y) => new Rect(x, y, 1920, 1080); var pair = new[] { S(0, 0), S(1920, 0) }; Func<double, double, Rect> put = (x, y) => Displays.Drop(pair, 1, new Point(x, y))[1];
            say("right, a little low, snaps level", put(2050, 60) == S(1920, 0)); say("left", put(-1700, 30) == S(-1920, 0)); say("above", put(50, -900) == S(0, -1080)); say("below", put(-40, 1000) == S(0, 1080)); say("right and well down stays down", put(1990, 400) == S(1920, 400)); say("dropped on top goes to a side", !Rect.Intersect(put(700, 100), pair[0]).IsEmpty == false || Rect.Intersect(put(700, 100), pair[0]).Width * Rect.Intersect(put(700, 100), pair[0]).Height < 1); say("far away still touches", put(9000, 9000).X == 1920 || put(9000, 9000).Y == 1080);
            var three = Displays.Drop(new[] { S(0, 0), S(1920, 0), S(3840, 0) }, 2, new Point(1800, 0))[2]; say("three screens never overlap", three != S(0, 0) && three != S(1920, 0));
            Func<string, DateTime> at = z => DateTime.Parse("2027-01-05 " + z, System.Globalization.CultureInfo.InvariantCulture); foreach (var z in new[] { "05:59:59|1", "06:00:00|0", "12:00:00|0", "17:59:59|0", "18:00:00|1", "23:59:59|1", "00:00:00|1" }) { var q = z.Split('|'); say("night at " + q[0] + " = " + q[1], Daylight.Night(at(q[0]), 1080, 360) == (q[1] == "1")); }
            say("night after midnight began yesterday", Daylight.Began(at("02:00"), 1080, 360) == at("18:00").AddDays(-1)); say("day began at six", Daylight.Began(at("09:00"), 1080, 360) == at("06:00")); say("dark from 1 to 5 only", Daylight.Night(at("02:00"), 60, 300) && !Daylight.Night(at("20:00"), 60, 300));
            var l = Displays.All; if (l.Count > 1)
            {
                var sc = l.First(z => !z.Primary); say("Windows would swap the main screen", Displays.Arrange(l, l.Select(z => new Rect(z.Bounds.X, z.Bounds.Y, z.Bounds.Width, z.Bounds.Height)).ToArray(), sc, true));
                Conf.Test("wallsplit", "1"); Conf.Test("wall@" + sc.DeviceName, "Moon Cat"); Conf.Test("dockscreen", sc.DeviceName); Restyle(); Dock.Configure(); say("Dock is on the second screen", Displays.Area(sc).Contains((Point)Dock.W.Tag)); say("main keeps its own wallpaper", UI.On(Displays.Primary).Full == UI.WallFull && UI.On(sc).Full != UI.WallFull);
                var k = new Desk(sc); k.Show(); var m = new MenuBar(sc); m.W.Show(); Dock.Simulate(4); Pump(500); var a = Displays.Area(sc); var v = new DrawingVisual(); using (var d = v.RenderOpen()) foreach (var w in new[] { k.W, m.W, Dock.W }) { var p = (Point)w.Tag; var r = new RenderTargetBitmap((int)w.ActualWidth, (int)w.ActualHeight, 96, 96, PixelFormats.Pbgra32); r.Render((FrameworkElement)w.Content); d.DrawImage(r, new Rect(p.X - a.X, p.Y - a.Y, r.Width, r.Height)); }
                var t = new RenderTargetBitmap((int)a.Width, (int)a.Height, 96, 96, PixelFormats.Pbgra32); t.Render(v); var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(t)); using (var s = File.Create(Path.Combine(file, "26-second.png"))) e.Save(s);
                foreach (string pane in new[] { "Displays", "Wallpaper", "Appearance" }) { Conf.Test("autodark", "1"); SettingsWin.Open(pane); Pump(200); Shot("27-two-" + pane, b.W, SettingsWin.W); } SettingsWin.W.Close(); k.Close(); m.W.Close(); Conf.Test("autodark", "0"); Conf.Test("wallsplit", "0"); Conf.Test("dockscreen", ""); Dock.Configure(); Restyle(); say("Dock is back on the main screen", ((Point)Dock.W.Tag).X >= 0 && Displays.Area(Displays.Primary).Contains((Point)Dock.W.Tag));
            }
            File.WriteAllLines(Path.Combine(file, "displays.txt"), o);
        }
        static void SelfTest()
        {
            if (file.EndsWith("walls"))
            {
                Directory.CreateDirectory(file); var took = new List<string>(); foreach (string n in Scenes.Names) { Scenes.Live.Forget(); var tm = Stopwatch.StartNew(); Scenes.Paint(n, 1920, 1080); long p0 = tm.ElapsedMilliseconds; new Scenes.Live(n, new Rect(0, 0, UI.PW, UI.PH)); long p1 = tm.ElapsedMilliseconds; new Scenes.Live(n, new Rect(1920, 0, UI.PW, UI.PH)); took.Add(n + ": picture " + p0 + " ms, moving " + (p1 - p0) + " ms, second screen " + (tm.ElapsedMilliseconds - p1) + " ms, parts " + Scenes.Live.Megabytes + " MB"); File.WriteAllLines(Path.Combine(file, "took.txt"), took); } foreach (string n in Scenes.Names) { var e = new JpegBitmapEncoder { QualityLevel = 90 }; e.Frames.Add(BitmapFrame.Create(Scenes.Paint(n, 1920, 1080))); using (var s1 = File.Create(Path.Combine(file, n + ".jpg"))) e.Save(s1); } app.Shutdown(); return;
            }
            if (file.EndsWith("icons"))
            {
                Directory.CreateDirectory(file); var v = new DrawingVisual(); RenderOptions.SetBitmapScalingMode(v, BitmapScalingMode.HighQuality); var l = Dock.Items.Where(z => z.App != null).Select(z => z.App).Concat(Apps.All).Distinct().ToList(); int h = (l.Count + 14) / 15 * 122; using (var d = v.RenderOpen()) { d.DrawRectangle(UI.B("#5E8FA6"), null, new Rect(0, 0, 1830, h)); for (int i = 0; i < l.Count; i++) { l[i].Icon = null; Apps.Icon(l[i]); d.DrawImage(l[i].Icon, new Rect(i % 15 * 122 + 13, i / 15 * 122 + 4, 96, 96)); d.DrawText(new FormattedText(l[i].Name.Length > 17 ? l[i].Name.Substring(0, 17) : l[i].Name, System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(UI.Font, FontStyles.Normal, FontWeights.Medium, FontStretches.Normal), 12, Brushes.White), new Point(i % 15 * 122 + 6, i / 15 * 122 + 101)); } }
                var o = new RenderTargetBitmap(1830, h, 96, 96, PixelFormats.Pbgra32); o.Render(v); var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(o)); using (var s0 = File.Create(Path.Combine(file, "icons.png"))) e.Save(s0); app.Shutdown(); return;
            }
            if (file.EndsWith("glass"))
            {
                // The widgets on every wallpaper, in one picture. One more picture for dark mode, and one with the other widgets.
                Directory.CreateDirectory(file); Conf.Test("clockface", "digital"); Conf.Test("glass", "0.599"); foreach (string pass in new[] { "light", "dark", "more" })
                {
                    UI.Dark = pass == "dark"; Conf.Test("widgetlist", pass == "more" ? "Calendar,Note,Clock,Battery" : "Clock,Date,Computer"); Conf.Test("clockface", pass == "light" ? "digital" : "analog"); var ns = pass == "light" ? Scenes.Names.Concat(new[] { "Windows" }).ToArray() : Scenes.Names.Where((q, i) => i % 3 == 0).ToArray(); int ch = pass == "more" ? 640 : 350, rows = (ns.Length + 4) / 5; var v = new DrawingVisual();
                    using (var d = v.RenderOpen()) for (int i = 0; i < ns.Length; i++)
                    {
                        Scenes.Live.Forget(); Conf.Test("wall", ns[i]); UI.LoadWall(); desks[0].Restyle(); Pump(120); var c = (FrameworkElement)desks[0].W.Content; var r = new RenderTargetBitmap((int)UI.PW, (int)UI.PH, 96, 96, PixelFormats.Pbgra32); var bg = new DrawingVisual(); using (var q = bg.RenderOpen()) q.DrawImage(UI.WallFull, new Rect(0, 0, UI.PW, UI.PH)); r.Render(bg); r.Render(c); d.DrawImage(new CroppedBitmap(r, new Int32Rect(0, 30, 396, ch)), new Rect(i % 5 * 400, i / 5 * (ch + 4), 396, ch));
                    }
                    var o = new RenderTargetBitmap(2000, rows * (ch + 4), 96, 96, PixelFormats.Pbgra32); o.Render(v); var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(o)); using (var z = File.Create(Path.Combine(file, pass + ".png"))) e.Save(z);
                }
                UI.Dark = false; Conf.Test("clockface", "digital"); Conf.Test("widgetlist", "Clock,Date,Computer,Calendar,Note,Battery"); Conf.Test("autohide", "0"); foreach (string n in new[] { "Together", "Solar System" }) { Scenes.Live.Forget(); Conf.Test("wall", n); UI.LoadWall(); Restyle(); Dock.Configure(); Pump(900); Shot("widgets-" + n, bars[0].W, Dock.W); }
                app.Shutdown(); return;
            }
            if (file.EndsWith("files")) { Directory.CreateDirectory(file); desks[0].Restyle(); Pump(300); File.WriteAllLines(Path.Combine(file, "files.txt"), Steps.Check(Path.Combine(file, "filetest"), Pump, DemoDesk == null ? null : desks[0], DemoDesk)); app.Shutdown(); return; }
            if (file.EndsWith("info")) { Directory.CreateDirectory(file); string td = Path.Combine(file, "Trip"); Directory.CreateDirectory(td); foreach (string q in new[] { "plan.txt", "notes.txt" }) File.WriteAllText(Path.Combine(td, q), new string('x', 5000)); using (var z = File.Create(Path.Combine(td, "Sea.png"))) { var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(Scenes.Paint("Silk", 960, 540))); e.Save(z); } Pump(900); foreach (bool dk in new[] { false, true }) { UI.Dark = dk; Restyle(); var wi = new[] { Info.Show(new List<FI> { FI.Of(Path.Combine(td, "Sea.png")) }), Info.Show(new List<FI> { FI.Of(td) }), Info.Show(new List<FI> { Info.Item("C:\\") }) }; for (int k = 0; k < 3; k++) { wi[k].Tag = new Point(420 + k * 370, 60); } Dock.Update(Apps.All.Where(x => x.Name == "Google Chrome" || x.Name == "Slack" || x.Name == "Paint").Select(x => new Win { App = x, Title = "x" }).ToList()); Pump(1200); for (int k = 0; k < 90; k++) Dock.Glance(-1); Shot("info" + (dk ? "-dark" : ""), bars[0].W, wi[0], wi[1], wi[2], Dock.W); foreach (var x in wi) x.Close(); } app.Shutdown(); return; }
            if (file.EndsWith("dock")) { Directory.CreateDirectory(file); string dd = Path.Combine(file, "stack"); if (Directory.Exists(dd)) Directory.Delete(dd, true); Directory.CreateDirectory(dd); File.WriteAllLines(Path.Combine(file, "dock.txt"), AshikuOS.Dock.Check(Dock, Pump, dd).Concat(Tools.Check(dd, Pump))); app.Shutdown(); return; }
            if (file.EndsWith("film")) { Film(); return; }
            Conf.Test("autohide", "0"); Dock.Configure(); Directory.CreateDirectory(file); var b = bars[0]; desks[0].Restyle(); Pump(1500); Shot("1-desktop", b.W, Dock.W); Dock.Simulate(4); Shot("2-dock-hover", b.W, Dock.W);
            b.Demo("logo"); Shot("3-menu", b.W, Pop.Current.W, Dock.W); b.Demo("cc"); Shot("4-control", b.W, Pop.Current.W, Dock.W); b.Demo("clock"); Shot("5-calendar", b.W, Pop.Current.W, Dock.W); Pop.CloseAll();
            var s = new Spot().Show("c"); Shot("6-spotlight", b.W, s.W, Dock.W); Pop.CloseAll(); var ar = Dialogs.AskRefresh(); Shot("18-refresh", b.W, ar, Dock.W); ar.Close(); var su = Author.Support(); Shot("19-support", b.W, su, Dock.W); su.Close(); { var bf = new Boot.Face { Width = UI.PW, Height = UI.PH }; for (int i = 0; i < 90; i++) bf.Step(i / 40.0, .025, false); var bw = UI.Bare(); bw.Width = UI.PW; bw.Height = UI.PH; bw.Left = -9000; bw.Tag = new Point(0, 0); bw.Content = bf; bw.Show(); Shot("20-startup", bw); bw.Close(); } { var le = new PngBitmapEncoder(); le.Frames.Add(BitmapFrame.Create(LockScreen.Picture(1920, 1080))); using (var ls = File.Create(Path.Combine(file, "21-lock.png"))) le.Save(ls); File.WriteAllBytes(Path.Combine(file, "chime.wav"), Chime.Wav()); } var ab = Dialogs.About(); ((System.Windows.Controls.Grid)ab.Content).Children.OfType<System.Windows.Controls.StackPanel>().Last().RaiseEvent(new System.Windows.Input.MouseEventArgs(System.Windows.Input.Mouse.PrimaryDevice, 0) { RoutedEvent = System.Windows.Input.Mouse.MouseEnterEvent }); Shot("7-about", b.W, ab, Dock.W); ab.Close(); foreach (string sp in new[] { "Desktop & Dock", "Wallpaper", "General", "Network", "Appearance", "Lock Screen", "Text", "Widgets", "Users", "Displays" }) { SettingsWin.Open(sp); Pump(200); Shot("9-settings-" + sp.Split(' ')[0], b.W, SettingsWin.W, Dock.W); } SettingsWin.W.Close(); Conf.Test("pos", "left"); Dock.Configure(); Clear(); Dock.Simulate(4); Shot("10-left", b.W, Dock.W); Conf.Test("pos", "right"); Dock.Configure(); Clear(); Dock.Simulate(4); Shot("11-right", b.W, Dock.W); Conf.Test("pos", "bottom"); Dock.Configure(); Clear();
            Two(b); File.WriteAllLines(Path.Combine(file, "files.txt"), Steps.Check(Path.Combine(file, "filetest"), Pump, DemoDesk == null ? null : desks[0], DemoDesk)); File.WriteAllLines(Path.Combine(file, "notes.txt"), Notes.Check()); { LockScreen.SetCalm(true, delegate { }); string on = LockScreen.TestArgs; Conf.Test("calmmore", "DisableStatusMessages"); LockScreen.SetCalm(false, delegate { }); File.WriteAllLines(Path.Combine(file, "calm.txt"), new[] { on, LockScreen.TestArgs }); Conf.Test("calmmore", ""); } foreach (string nd in Ding.Names) File.WriteAllBytes(Path.Combine(file, "ding-" + nd + ".wav"), Ding.Wav(nd));
            foreach (bool dk in new[] { false, true }) { UI.Dark = dk; Restyle(); string q = dk ? "-dark" : ""; Notes.Fake(); Dock.Mark(); Pump(400); var n1 = Banner.Show(Notes.Waiting[0]); var n2 = Banner.Show(Notes.Waiting[5]); Shot("26-banner" + q, b.W, n1.W, n2.W, Dock.W); Banner.CloseAll(); Dock.Simulate(4); Shot("27-bubbles" + q, b.W, Dock.W); Dock.Glance(-1); b.Demo("clock"); Shot("28-centre" + q, b.W, Pop.Current.W, Dock.W); Pop.CloseAll(); SettingsWin.Open("Notifications"); Pump(200); Shot("29-notes" + q, b.W, SettingsWin.W, Dock.W); SettingsWin.W.Close(); } UI.Dark = false; Restyle();
            Window fi; FinderWin.Demo(Environment.GetFolderPath(Environment.SpecialFolder.Windows), false, out fi); Pump(1500); Shot("12-finder", b.W, fi, Dock.W); fi.Close(); FinderWin.DemoCols("C:\\Windows", out fi); Pump(900); Shot("15-finder-columns", b.W, fi, Dock.W); fi.Close(); if (Directory.Exists(Path.Combine(file, "demo"))) { { var pv = Viewer.Demo(Path.Combine(file, "demo", "Desktop picture.png")); Pump(1500); Shot("17-preview", b.W, pv, Dock.W); pv.Close(); } FinderWin.Demo(Path.Combine(file, "demo"), false, out fi); Pump(1500); Shot("16-finder-files", b.W, fi, Dock.W); fi.Close(); } { string hm = Path.Combine(file, "home"); if (Directory.Exists(hm)) { FinderWin.DemoGo(hm, hm + "\\.c", out fi); Pump(700); Shot("22-goto", b.W, fi, Dock.W); fi.Close(); Conf.Test("hidden", "1"); FinderWin.Demo(hm, false, out fi); Pump(700); Shot("23-hidden", b.W, fi, Dock.W); fi.Close(); Conf.Test("hidden", "0"); int q = 0; foreach (string pf in Directory.GetFiles(hm)) { FinderWin.DemoFile(hm, Path.GetFileName(pf), q++ == 0 ? "Date Modified" : "Name", out fi); Pump(1800); Shot("24-peek-" + Path.GetExtension(pf).TrimStart('.'), b.W, fi, Dock.W); fi.Close(); } FinderWin.DemoFile(hm, null, "Date Modified", out fi); Pump(700); Shot("25-dates", b.W, fi, Dock.W); fi.Close(); } string us = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile); File.WriteAllLines(Path.Combine(file, "paths.txt"), new[] { "\"" + us + "\\.config\"", us.Replace('\\', '/'), "~/.config", "/c/Windows", "file:///C:/Program%20Files", "C:/Program%20Files", "%APPDATA%", "C:", "Web", "7/2", "hello", "C:\\nothing here", "~/.config.json" }.Select(z => z + "  ->  " + Paths.Find(z, null) + "  |  " + Paths.Find(z, "C:\\Windows")).ToArray()); } FinderWin.Demo("C:\\Windows\\Web", true, out fi); Pump(600); Shot("13-finder-list", b.W, fi, Dock.W); fi.Close(); var sw = Switcher.Demo(); Shot("14-switch", b.W, sw, Dock.W); Switcher.Cancel(); Conf.Test("widgetlist", "Clock,Date,Computer,Calendar,Note,Battery,Photo"); Conf.Test("clockface", "digital"); foreach (string wn in new[] { "Sunset", "Together", "Moon Cat" }) { Conf.Test("wall", wn); UI.LoadWall(); Restyle(); Shot("wall-" + wn, b.W, Dock.W); } Conf.Test("wall", "Lake"); UI.LoadWall(); Restyle(); var p = new Pad(); Pump(6000); Shot("8-launchpad", p.W, Dock.W); File.WriteAllText(Path.Combine(file, "report.txt"), "apps=" + Apps.All.Count + " calc=" + Find.Calc("7/2+1") + " files=" + Find.Files("a").Count + "/" + Find.Files("pdf").Count + " vol=" + Audio.Volume); app.Shutdown();
        }
    }
}
