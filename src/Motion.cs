using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace AshikuOS
{
    // The genie: a picture of the window is poured into the Dock, and back out again.
    static class Genie
    {
        [DllImport("user32.dll")] static extern bool PrintWindow(IntPtr h, IntPtr dc, uint f);
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int n);
        [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int a, out RECT v, int n);
        public class Snap { public BitmapSource B; public Rect R; }
        public static readonly Dictionary<IntPtr, Snap> Snaps = new Dictionary<IntPtr, Snap>();
        public static bool On { get { return Conf.Get("genie", "1") == "1" && !App.Light; } }

        static Snap Take(IntPtr h)
        {
            try
            {
                var own = HwndSource.FromHwnd(h); var ww = own == null ? null : own.RootVisual as Window;
                if (ww != null && ww.AllowsTransparency) { var rt = new RenderTargetBitmap((int)(ww.ActualWidth * App.S), (int)(ww.ActualHeight * App.S), 96 * App.S, 96 * App.S, PixelFormats.Pbgra32); rt.Render((Visual)ww.Content); var fb = BitmapSource.Create(rt.PixelWidth, rt.PixelHeight, 96, 96, PixelFormats.Pbgra32, null, Bytes(rt), rt.PixelWidth * 4); fb.Freeze(); return new Snap { B = fb, R = new Rect(ww.Left, ww.Top, ww.ActualWidth, ww.ActualHeight) }; }
                RECT w, v; N.GetWindowRect(h, out w); if (DwmGetWindowAttribute(h, 9, out v, 16) != 0) v = w; int cw = w.R - w.L, ch = w.B - w.T; if (cw < 40 || ch < 20 || cw > 8000) return null; BitmapSource b;
                using (var bm = new System.Drawing.Bitmap(cw, ch, System.Drawing.Imaging.PixelFormat.Format32bppRgb)) { using (var g = System.Drawing.Graphics.FromImage(bm)) { IntPtr dc = g.GetHdc(); bool ok = PrintWindow(h, dc, 2); g.ReleaseHdc(dc); if (!ok) return null; } IntPtr hb = bm.GetHbitmap(); try { b = Imaging.CreateBitmapSourceFromHBitmap(hb, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()); } finally { N.DeleteObject(hb); } }
                int x = Math.Max(0, v.L - w.L), y = Math.Max(0, v.T - w.T); var c = new CroppedBitmap(b, new Int32Rect(x, y, Math.Min(cw - x, v.R - v.L), Math.Min(ch - y, v.B - v.T))); double S = App.S; RECT ba; var bar = Frames.TitlePicture(h, out ba); var dv = new DrawingVisual();
                using (var d = dv.RenderOpen()) { var full = new Rect(0, 0, c.PixelWidth, c.PixelHeight); double cr = N.IsZoomed(h) ? 0 : 8 * S; d.PushClip(new RectangleGeometry(full, cr, cr)); d.DrawImage(c, full); if (bar != null) d.DrawImage(bar, new Rect(ba.L - v.L, ba.T - v.T, ba.R - ba.L, ba.B - ba.T)); d.Pop(); }
                var pic = new RenderTargetBitmap(c.PixelWidth, c.PixelHeight, 96, 96, PixelFormats.Pbgra32); pic.Render(dv); pic.Freeze(); return new Snap { B = pic, R = new Rect(v.L / S, v.T / S, c.PixelWidth / S, c.PixelHeight / S) };
            }
            catch (Exception e) { Conf.Log(e); return null; }
        }

        static byte[] Bytes(BitmapSource b) { var p = new byte[b.PixelWidth * b.PixelHeight * 4]; b.CopyPixels(p, b.PixelWidth * 4, 0); return p; }
        class Sheet : FrameworkElement
        {
            readonly int Rows; readonly Brush[] br; public Rect R; public Point To; public double T;
            public Sheet(Snap s) { R = s.R; Rows = Math.Max(80, Math.Min(360, s.B.PixelHeight / 2)); br = new Brush[Rows]; for (int i = 0; i < Rows; i++) { var b = new ImageBrush(s.B) { ViewboxUnits = BrushMappingMode.RelativeToBoundingBox, Viewbox = new Rect(0, i / (double)Rows, 1, 1.0 / Rows), Stretch = Stretch.Fill }; b.Freeze(); br[i] = b; } }
            static double E(double x) { x = Math.Max(0, Math.Min(1, x)); return x * x * (3 - 2 * x); }
            protected override void OnRender(DrawingContext d)
            {
                double squeeze = E(T / .45), slide = Math.Pow(Math.Max(0, (T - .25) / .75), 1.7), end = To.Y, span = Math.Max(1, end - R.Top), hw = 22; double rh = R.Height / Rows;
                for (int i = 0; i < Rows; i++)
                {
                    double y = R.Top + i * rh + slide * span, y2 = y + rh; if (y >= end) break; double m = E((y - R.Top) / span) * squeeze, m2 = E((y2 - R.Top) / span) * squeeze; m = (m + m2) / 2; double l = R.Left + (To.X - hw - R.Left) * m, r = R.Right + (To.X + hw - R.Right) * m; d.DrawRectangle(br[i], null, new Rect(l, y, Math.Max(1, r - l), rh + .8));
                }
            }
        }

        static void Play(Snap s, Point to, bool back, Action started, Action done)
        {
            var w = UI.Bare(); w.ShowActivated = false; w.IsHitTestVisible = false; double L = Math.Min(s.R.Left, to.X - 30), T = s.R.Top; w.Width = Math.Max(s.R.Right, to.X + 30) - L; w.Height = Math.Max(s.R.Bottom, to.Y) - T + 2; w.Left = L; w.Top = T; var sh = new Sheet(s) { T = back ? 1 : 0, RenderTransform = new TranslateTransform(-L, -T) }; sh.To = to; w.Content = sh; N.NoActivate(w); w.Show();
            var sw = System.Diagnostics.Stopwatch.StartNew(); bool first = true, over = false; EventHandler f = null; f = delegate
            {
                if (over) return; if (first) { first = false; sw.Restart(); w.Dispatcher.BeginInvoke(DispatcherPriority.Background, started); return; } double t = Math.Min(1, sw.Elapsed.TotalMilliseconds / 420); sh.T = back ? 1 - t : t; sh.InvalidateVisual();
                if (t >= 1) { over = true; CompositionTarget.Rendering -= f; done(); var k = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(back ? 60 : 1) }; k.Tick += delegate { k.Stop(); w.Close(); }; k.Start(); }
            }; CompositionTarget.Rendering += f;
        }
        static void NoAnim(IntPtr h, bool on) { int v = on ? 1 : 0; DwmSetWindowAttribute(h, 3, ref v, 4); }

        public static void Minimize(IntPtr h)
        {
            var s = On && !N.IsIconic(h) ? Take(h) : null; if (s == null) { N.PostMessage(h, 0x112, (IntPtr)0xF020, IntPtr.Zero); return; } if (Snaps.Count > 12) Snaps.Remove(Snaps.Keys.First()); Snaps[h] = s; Point to = App.Dock.Slot(h, s); NoAnim(h, true);
            if (!App.Dock.Horizontal) { N.PostMessage(h, 0x112, (IntPtr)0xF020, IntPtr.Zero); NoAnim(h, false); App.Tick(); return; }
            Play(s, to, false, delegate { N.PostMessage(h, 0x112, (IntPtr)0xF020, IntPtr.Zero); }, delegate { NoAnim(h, false); App.Tick(); App.Soon(); });
        }
        public static void Restore(IntPtr h)
        {
            Snap s; if (!On || !N.IsIconic(h) || !App.Dock.Horizontal || !Snaps.TryGetValue(h, out s)) { N.Activate(h); return; } NoAnim(h, true); Play(s, App.Dock.Slot(h, s), true, delegate { }, delegate { N.Activate(h); NoAnim(h, false); Snaps.Remove(h); App.Tick(); });
        }
    }

    // Alt+Tab and Win+Tab. The key listener has its own thread so typing never waits for the interface.
    static class Keys2
    {
        delegate IntPtr Hook(int c, IntPtr w, IntPtr l); [StructLayout(LayoutKind.Sequential)] struct K { public int vk, scan, flags, time; public IntPtr x; } [StructLayout(LayoutKind.Sequential)] struct MSG { public IntPtr h; public uint m; public IntPtr w, l; public uint t; public POINT p; }
        [DllImport("user32.dll")] static extern IntPtr SetWindowsHookEx(int id, Hook h, IntPtr m, uint t); [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr h); [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h, int c, IntPtr w, IntPtr l); [DllImport("user32.dll")] static extern int GetMessage(out MSG m, IntPtr h, uint a, uint b); [DllImport("user32.dll")] static extern bool PostThreadMessage(uint t, uint m, IntPtr w, IntPtr l); [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId(); [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandle(string n);
        static Hook keep; static uint tid; static volatile bool on; static Dispatcher ui;
        public static void Start()
        {
            if (tid != 0) return; ui = Dispatcher.CurrentDispatcher; var t = new Thread(delegate() { tid = GetCurrentThreadId(); keep = Proc; IntPtr h = SetWindowsHookEx(13, keep, GetModuleHandle(null), 0); MSG m; while (GetMessage(out m, IntPtr.Zero, 0, 0) > 0) { } UnhookWindowsHookEx(h); }) { IsBackground = true, Priority = ThreadPriority.Highest }; t.Start();
        }
        public static void Stop() { if (tid != 0) PostThreadMessage(tid, 0x12, IntPtr.Zero, IntPtr.Zero); tid = 0; }
        static bool Held(int v) { return (N.GetAsyncKeyState(v) & 0x8000) != 0; }
        // The Windows key on its own opens Launchpad. Together with another key it does what it always did, and Ctrl+Esc still opens the Start menu.
        static bool alone; public static bool Win { get { return Conf.Get("winkey", "1") == "1"; } }
        static void Alone(IntPtr w, IntPtr l)
        {
            var k = (K)Marshal.PtrToStructure(l, typeof(K)); int m = (int)w; bool down = m == 0x100 || m == 0x104; if (k.vk == 0xE8) return;
            if (k.vk != 0x5B && k.vk != 0x5C) { if (down) alone = false; return; }
            if (down) { if (!Held(0x5B) && !Held(0x5C)) alone = !Held(16) && !Held(17) && !Held(18); return; }
            if (!alone) return; alone = false; if (App.Calm) return; /* an unused key in between, so that Windows does not see the Windows key on its own */ N.Keys(0xE8); ui.BeginInvoke((Action)App.Launchpad);
        }
        static IntPtr Proc(int c, IntPtr w, IntPtr l)
        {
            if (c >= 0 && Win) Alone(w, l);
            if (c >= 0 && Conf.Get("switcher", "1") == "1")
            {
                var k = (K)Marshal.PtrToStructure(l, typeof(K)); int m = (int)w; bool down = m == 0x100 || m == 0x104;
                if (k.vk == 9 && down && (k.flags & 0x20) != 0 && !Held(17)) { bool back = Held(16); if (!on) { on = true; N.Keys(0xE8); } ui.BeginInvoke((Action)delegate { Switcher.Step(back ? -1 : 1); }); return (IntPtr)1; }
                if (k.vk == 9 && down && (Held(0x5B) || Held(0x5C))) { N.Keys(0xE8); ui.BeginInvoke((Action)Mission.Toggle); return (IntPtr)1; }
                if (on && k.vk == 27 && down) { on = false; ui.BeginInvoke((Action)Switcher.Cancel); return (IntPtr)1; }
                if (on && !down && (k.vk == 0xA4 || k.vk == 0xA5 || k.vk == 0x12)) { on = false; ui.BeginInvoke((Action)Switcher.Commit); }
            }
            return CallNextHookEx(IntPtr.Zero, c, w, l);
        }
    }

    static class Switcher
    {
        static List<IGrouping<AppInfo, Win>> apps; static int sel; static Pop pop; static readonly List<Border> cells = new List<Border>(); static readonly List<TextBlock> names = new List<TextBlock>();
        public static Window Demo() { Step(1); return pop.W; }
        public static void Step(int d)
        {
            if (pop == null)
            {
                apps = Apps.Windows().GroupBy(w => w.App).ToList(); if (apps.Count == 0) return; sel = 0; cells.Clear(); names.Clear(); double sz = Math.Min(104, (UI.PW * .85) / apps.Count - 24); var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(16, 16, 16, 10) };
                for (int i = 0; i < apps.Count; i++) { int k = i; var a = apps[i].Key; if (a.Icon == null) Apps.Icon(a); var im = new Image { Source = a.Icon, Width = sz, Height = sz }; RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality); var b = new Border { Padding = new Thickness(7), CornerRadius = new CornerRadius(20), Child = im }; var t = UI.T(a.Name, 13, UI.Text, FontWeights.Medium); t.HorizontalAlignment = HorizontalAlignment.Center; t.MaxWidth = sz + 14; t.Margin = new Thickness(0, 4, 0, 0); var v = new StackPanel { Background = Brushes.Transparent }; v.Children.Add(b); v.Children.Add(t); v.MouseMove += delegate { if (sel != k) { sel = k; Mark(); } }; UI.Click(v, Commit); cells.Add(b); names.Add(t); row.Children.Add(v); }
                pop = new Pop(row, 28, false); pop.Closed = delegate { pop = null; }; pop.ShowAt(UI.PW / 2, UI.PH / 2 - sz / 2 - 40, false, true);
            }
            sel = (sel + d + apps.Count) % apps.Count; Mark();
        }
        static void Mark() { for (int i = 0; i < cells.Count; i++) { cells[i].Background = i == sel ? UI.B(UI.Dark ? "#38FFFFFF" : "#30000000") : Brushes.Transparent; names[i].Visibility = i == sel ? Visibility.Visible : Visibility.Hidden; } }
        public static void Cancel() { if (pop != null) pop.Close(); }
        public static void Commit() { if (pop == null) return; var g = apps[sel]; pop.Close(); var w = g.FirstOrDefault(z => !N.IsIconic(z.H)) ?? g.First(); if (N.IsIconic(w.H)) Genie.Restore(w.H); else N.Activate(w.H); }
    }

    // Every open window laid out side by side as live pictures.
    static class Mission
    {
        [StructLayout(LayoutKind.Sequential)] struct TP { public uint f; public RECT d, s; public byte op; public bool vis, client; }
        [DllImport("dwmapi.dll")] static extern int DwmRegisterThumbnail(IntPtr d, IntPtr s, out IntPtr t); [DllImport("dwmapi.dll")] static extern int DwmUnregisterThumbnail(IntPtr t); [DllImport("dwmapi.dll")] static extern int DwmUpdateThumbnailProperties(IntPtr t, ref TP p); [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int a, out RECT v, int n);
        class T { public IntPtr Id; public Win W; public Rect From, To; public RECT Src; } class V { public Window W; public List<T> Ts = new List<T>(); public System.Windows.Forms.Screen S; }
        static readonly List<V> open = new List<V>(); static bool busy;
        public static void Toggle() { if (open.Count > 0) Leave(null); else Enter(); }

        static void Enter()
        {
            if (busy) return; Pop.CloseAll(); if (Pad.Current != null) Pad.Current.Close(); var ws = Apps.Windows().Where(w => !N.IsIconic(w.H)).ToList();
            foreach (var s in System.Windows.Forms.Screen.AllScreens)
            {
                var v = new V { S = s }; var cv = new Canvas(); double S = App.S, w = s.Bounds.Width / S, h = s.Bounds.Height / S; v.W = new Window { WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, Topmost = true, Background = Brushes.Black, Width = w, Height = h, Left = s.Bounds.Left / S, Top = s.Bounds.Top / S, WindowStartupLocation = WindowStartupLocation.Manual, Content = cv, Title = "Mission Control", FontFamily = UI.Font }; cv.Children.Add(new Image { Source = UI.On(s).Full, Width = w, Height = h, Stretch = Stretch.UniformToFill }); cv.Children.Add(new Border { Width = w, Height = h, Background = UI.B("#30000000") }); cv.Background = Brushes.Transparent;
                IntPtr hw = new WindowInteropHelper(v.W).EnsureHandle(); N.ToolWindow(v.W); var mine = ws.Where(z => System.Windows.Forms.Screen.FromHandle(z.H).DeviceName == s.DeviceName).Take(24).ToList();
                foreach (var z in mine) { RECT r, o; N.GetWindowRect(z.H, out o); if (DwmGetWindowAttribute(z.H, 9, out r, 16) != 0) r = o; var t = new T { W = z, From = new Rect(r.L - s.Bounds.Left, r.T - s.Bounds.Top, Math.Max(1, r.R - r.L), Math.Max(1, r.B - r.T)), Src = new RECT { L = r.L - o.L, T = r.T - o.T, R = r.R - o.L, B = r.B - o.T } }; if (DwmRegisterThumbnail(hw, z.H, out t.Id) == 0) v.Ts.Add(t); }
                Lay(v.Ts, new Rect(60 * S, 70 * S, s.Bounds.Width - 120 * S, s.Bounds.Height - 190 * S), 34 * S);
                foreach (var t in v.Ts)
                {
                    var q = t; var r = new Rect(t.To.X / S, t.To.Y / S, t.To.Width / S, t.To.Height / S); var glow = new Border { Width = r.Width + 10, Height = r.Height + 10, CornerRadius = new CornerRadius(12), Background = Brushes.Transparent }; Canvas.SetLeft(glow, r.X - 5); Canvas.SetTop(glow, r.Y - 5); cv.Children.Add(glow); if (t.W.App.Icon == null) Apps.Icon(t.W.App);
                    var lab = new StackPanel { Orientation = Orientation.Horizontal, Opacity = 0 }; lab.Children.Add(new Image { Source = t.W.App.Icon, Width = 20, Height = 20 }); var tx = UI.T(t.W.Title, 13, Brushes.White, FontWeights.SemiBold); tx.MaxWidth = Math.Max(120, r.Width - 40); tx.Margin = new Thickness(6, 0, 0, 0); lab.Children.Add(tx); lab.Measure(new Size(2000, 60)); Canvas.SetLeft(lab, r.X + r.Width / 2 - lab.DesiredSize.Width / 2); Canvas.SetTop(lab, r.Bottom + 8); cv.Children.Add(lab); UI.Fade(lab, 0, 1, 300);
                    glow.MouseEnter += delegate { glow.Background = UI.Blue; }; glow.MouseLeave += delegate { glow.Background = Brushes.Transparent; }; UI.Click(glow, delegate { Leave(q.W); });
                }
                cv.MouseLeftButtonUp += delegate { Leave(null); }; v.W.KeyDown += delegate(object o, KeyEventArgs e) { if (e.Key == Key.Escape) Leave(null); }; foreach (var t in v.Ts) Prop(t, 0); v.W.Show(); open.Add(v);
            }
            Frames.Sync();
            if (open.Count > 0) { open[0].W.Activate(); N.SetForegroundWindow(new WindowInteropHelper(open[0].W).Handle); } Run(0, 1, null);
        }
        static void Lay(List<T> ts, Rect a, double gap)
        {
            if (ts.Count == 0) return; ts.Sort((p, q) => (p.From.X + p.From.Width / 2).CompareTo(q.From.X + q.From.Width / 2)); double best = 0; int br = 1;
            for (int rows = 1; rows <= Math.Min(4, ts.Count); rows++) { double k = Scale(ts, rows, a, gap); if (k > best) { best = k; br = rows; } }
            best = Math.Min(best, .85); int per = (ts.Count + br - 1) / br; double tot = 0; for (int r = 0; r < br; r++) tot += ts.Skip(r * per).Take(per).Select(t => t.From.Height).DefaultIfEmpty(0).Max() * best; double y = a.Y + (a.Height - tot - gap * (br - 1)) / 2;
            for (int r = 0; r < br; r++) { var row = ts.Skip(r * per).Take(per).ToList(); if (row.Count == 0) continue; double hh = row.Max(t => t.From.Height) * best, x = a.X + (a.Width - row.Sum(t => t.From.Width) * best - gap * (row.Count - 1)) / 2; foreach (var t in row) { t.To = new Rect(x, y + (hh - t.From.Height * best) / 2, t.From.Width * best, t.From.Height * best); x += t.To.Width + gap; } y += hh + gap; }
        }
        static double Scale(List<T> ts, int rows, Rect a, double gap) { int per = (ts.Count + rows - 1) / rows; double k = 9, hs = 0; for (int r = 0; r < rows; r++) { var row = ts.Skip(r * per).Take(per).ToList(); if (row.Count == 0) continue; k = Math.Min(k, (a.Width - gap * (row.Count - 1)) / row.Sum(t => t.From.Width)); hs += row.Max(t => t.From.Height); } return Math.Min(k, (a.Height - gap * (rows - 1)) / hs); }
        static void Prop(T t, double k) { Func<double, double, double> m = (p, q) => p + (q - p) * k; double x = m(t.From.X, t.To.X), y = m(t.From.Y, t.To.Y), w = m(t.From.Width, t.To.Width), h = m(t.From.Height, t.To.Height); var p2 = new TP { f = 1 | 2 | 4 | 8, d = new RECT { L = (int)x, T = (int)y, R = (int)(x + w), B = (int)(y + h) }, s = t.Src, op = 255, vis = true }; DwmUpdateThumbnailProperties(t.Id, ref p2); }
        static void Run(double from, double to, Action done)
        {
            busy = true; var sw = System.Diagnostics.Stopwatch.StartNew(); EventHandler f = null; f = delegate { double t = Math.Min(1, sw.Elapsed.TotalMilliseconds / 260), e = 1 - Math.Pow(1 - t, 3); foreach (var v in open) foreach (var x in v.Ts) Prop(x, from + (to - from) * e); if (t >= 1) { CompositionTarget.Rendering -= f; busy = false; if (done != null) done(); } }; CompositionTarget.Rendering += f;
        }
        static void Leave(Win w) { if (busy || open.Count == 0) return; if (w != null) N.Activate(w.H); Run(1, 0, delegate { foreach (var v in open) { foreach (var t in v.Ts) DwmUnregisterThumbnail(t.Id); v.W.Close(); } open.Clear(); Frames.Sync(); if (w != null) N.Activate(w.H); }); }
        public static bool Shown { get { return open.Count > 0; } }
    }
}
