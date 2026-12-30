using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace AshikuOS
{
    // Red, yellow and green buttons for a window that belongs to another app.
    class Lights : StackPanel
    {
        public Func<IntPtr> Target; readonly Ellipse[] e = new Ellipse[3]; readonly Path[] g = new Path[3]; static readonly string[] on = { "#FF5F57", "#FEBC2E", "#28C840" }; bool act = true, mn = true, mx = true;
        public Lights()
        {
            Orientation = Orientation.Horizontal; VerticalAlignment = VerticalAlignment.Center; HorizontalAlignment = HorizontalAlignment.Left; Background = Brushes.Transparent; string[] p = { "M2,2 L7,7 M7,2 L2,7", "M1.5,4.5 L7.5,4.5", "M1.4,1.4 L6,1.4 L1.4,6 Z M7.6,7.6 L3,7.6 L7.6,3 Z" };
            for (int i = 0; i < 3; i++)
            {
                int k = i; e[i] = new Ellipse { Width = 15, Height = 15, Stroke = UI.B("#2A000000"), StrokeThickness = .7 }; g[i] = new Path { Data = Geometry.Parse(p[i]), Stroke = i == 2 ? null : UI.B("#A0000000"), Fill = i == 2 ? UI.B("#A0000000") : null, StrokeThickness = 1.3, Width = 9, Height = 9, Visibility = Visibility.Hidden, IsHitTestVisible = false };
                var c = new Grid { Width = 23, Height = 23, Background = Brushes.Transparent }; c.Children.Add(e[i]); c.Children.Add(g[i]); c.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs m) { m.Handled = true; }; UI.Click(c, delegate { Do(k); }); Children.Add(c);
            }
            MouseEnter += delegate { Paint(); }; MouseLeave += delegate { Paint(); }; Paint();
        }
        public void Do(int k)
        {
            IntPtr h = Target(); if (h == IntPtr.Zero || (k == 1 && !mn) || (k == 2 && !mx)) return; if (k == 1 && App.Dock != null) { Genie.Minimize(h); return; }
            if (k == 2) { Frames.Zoom(h); return; } N.PostMessage(h, 0x112, (IntPtr)(k == 0 ? 0xF060 : 0xF020), IntPtr.Zero);
        }
        public void State(bool active, bool min, bool max) { if (active == act && min == mn && max == mx) return; act = active; mn = min; mx = max; Paint(); }
        void Paint() { bool h = IsMouseOver; for (int i = 0; i < 3; i++) { bool ok = i == 0 || (i == 1 ? mn : mx); e[i].Fill = UI.B(ok && (act || h) ? on[i] : "#C4C5C9"); g[i].Visibility = h && ok ? Visibility.Visible : Visibility.Hidden; } }
    }

    // Draws a macOS title bar over ordinary windows. Apps that paint their own title bar (browsers and so on) get the
    // buttons in that same row, so no space is lost, and always on the left: in the corner when it is empty, in the menu bar when
    // the window reaches it, otherwise on a small tab above the corner. A separate row on top is a choice in Settings.
    static class Frames
    {
        const int StripH = 32, LeftW = 84, TabW = 82, TabH = 24;
        class F { public bool Left, High; public string LKey = ""; public Lights R; public IntPtr H; public Window Bar, Patch; public Border Bg, PatchBg; public Lights L; public TextBlock T; public bool Std; public Color C; public bool Sampled; public string BKey = ""; public int BL, BB, Tries; }
        // Colours found earlier, so a redraw does not lose them while another window lies on top.
        static readonly Dictionary<IntPtr, Color> seen = new Dictionary<IntPtr, Color>();
        static bool Row { get { return Conf.Get("strip", "0") == "1"; } }
        static readonly Dictionary<IntPtr, F> all = new Dictionary<IntPtr, F>(); static readonly List<IntPtr> hooks = new List<IntPtr>(); static EvProc proc; static DispatcherTimer soon, later; static F dragging;
        public static bool On { get { return Conf.Get("lights", "1") == "1"; } }

        delegate void EvProc(IntPtr hook, uint ev, IntPtr h, int obj, int child, uint th, uint t);
        [DllImport("user32.dll")] static extern IntPtr SetWinEventHook(uint a, uint b, IntPtr m, EvProc p, uint pid, uint th, uint f);
        [DllImport("user32.dll")] static extern bool UnhookWinEvent(IntPtr h);
        [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr h, ref POINT p);
        [DllImport("user32.dll", SetLastError = true)] static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] static extern int GetSystemMetrics(int i);
        [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(POINT p);
        [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, uint f);
        [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int a, out RECT v, int n);
        [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
        [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr dc);
        [DllImport("user32.dll")] static extern IntPtr SendMessageTimeout(IntPtr h, uint m, IntPtr w, IntPtr l, uint f, uint ms, out IntPtr r);
        [DllImport("gdi32.dll")] static extern uint GetPixel(IntPtr dc, int x, int y);

        // Test hooks: limit the title bars to given windows, and press a button without the mouse.
        public static HashSet<IntPtr> Only;
        public static string Press(IntPtr h, int k) { F f; if (!all.TryGetValue(h, out f)) return "no frame"; f.L.Do(k); return "pressed"; }
        // The mac title bar we lay over a window, as a picture, so animations can carry it along.
        public static BitmapSource TitlePicture(IntPtr h, out RECT at)
        {
            at = new RECT(); F f; if (!all.TryGetValue(h, out f) || !f.Std || !f.Bar.IsVisible) return null; N.GetWindowRect(Hw(f.Bar), out at); int w = at.R - at.L, t = at.B - at.T; if (w < 1 || t < 1) return null;
            var r = new RenderTargetBitmap(w, t, 96 * App.S, 96 * App.S, PixelFormats.Pbgra32); r.Render((Visual)f.Bar.Content); r.Freeze(); return r;
        }
        public static string Info(IntPtr h) { F f; if (!all.TryGetValue(h, out f)) return "no frame"; RECT b, p = new RECT(), w; N.GetWindowRect(Hw(f.Bar), out b); if (f.Patch != null) N.GetWindowRect(Hw(f.Patch), out p); N.GetWindowRect(h, out w); return (f.Std ? "std" : "custom" + (f.Left ? " left" : " right")) + " win=" + S(w) + " bar=" + S(b) + " " + f.Bar.Visibility + (f.Patch == null ? "" : " patch=" + S(p) + " " + f.Patch.Visibility); }
        static string S(RECT r) { return r.L + "," + r.T + "," + (r.R - r.L) + "x" + (r.B - r.T); }

        public static void Start()
        {
            if (!On || hooks.Count > 0) return; proc = Event;
            foreach (uint[] r in new[] { new uint[] { 3, 3 }, new uint[] { 0x16, 0x17 }, new uint[] { 0x8000, 0x8004 }, new uint[] { 0x800B, 0x800C } }) hooks.Add(SetWinEventHook(r[0], r[1], IntPtr.Zero, proc, 0, 0, 2));
            soon = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(25) }; soon.Tick += delegate { soon.Stop(); Sync(); }; later = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) }; later.Tick += delegate { later.Stop(); Sync(); }; Adopt.Known(); Sync();
        }
        // Give maximised browsers their full height back.
        static void Refill()
        {
            IntPtr fg = N.GetForegroundWindow(); bool any = false; foreach (var p in fills.ToList()) if (N.IsWindowVisible(p.Key) && !N.IsIconic(p.Key) && !N.IsZoomed(p.Key) && Filled(p.Key)) { var o = p.Value.Old; NoAnim(p.Key, true); N.SetWindowPos(p.Key, IntPtr.Zero, o.L, o.T, o.R - o.L, o.B - o.T, 0x14); N.ShowWindow(p.Key, 3); NoAnim(p.Key, false); any = true; }
            foreach (var h in fills.Keys) Flat(h, false); fills.Clear(); if (any && fg != IntPtr.Zero) N.Activate(fg);
        }
        class Full { public RECT Old, At; }
        static readonly Dictionary<IntPtr, Full> fills = new Dictionary<IntPtr, Full>();
        [DllImport("user32.dll")] static extern bool IsHungAppWindow(IntPtr h);
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int n);
        static void NoAnim(IntPtr h, bool on) { int v = on ? 1 : 0; DwmSetWindowAttribute(h, 3, ref v, 4); }
        // Square corners and no outline, so the strip and the window read as one piece.
        static void Flat(IntPtr h, bool on) { int v = on ? 1 : 0; DwmSetWindowAttribute(h, 33, ref v, 4); v = on ? -2 : -1; DwmSetWindowAttribute(h, 34, ref v, 4); }
        static bool Filled(IntPtr h) { Full u; RECT w; if (!fills.TryGetValue(h, out u) || !N.GetWindowRect(h, out w)) return false; return Math.Abs(w.L - u.At.L) + Math.Abs(w.T - u.At.T) + Math.Abs(w.R - u.At.R) + Math.Abs(w.B - u.At.B) < 12; }
        static bool Fill(IntPtr h)
        {
            if (IsHungAppWindow(h)) return false; var a = System.Windows.Forms.Screen.FromHandle(h).WorkingArea; RECT w, v; NoAnim(h, true);
            try
            {
                N.ShowWindow(h, 4); if (N.IsZoomed(h) || !N.GetWindowRect(h, out w) || !Vis(h, out v)) return false; int l = v.L - w.L, r = w.R - v.R, b = w.B - v.B, t = v.T - w.T, sh = (int)(StripH * App.S);
                var at = new RECT { L = a.Left - l, T = a.Top + sh - t, R = a.Right + r, B = a.Bottom + b }; N.SetWindowPos(h, IntPtr.Zero, at.L, at.T, at.R - at.L, at.B - at.T, 0x14); fills[h] = new Full { Old = w, At = at }; Flat(h, true); return true;
            }
            finally { NoAnim(h, false); }
        }
        // The green button: fill the screen, or go back to the size before.
        public static void Zoom(IntPtr h)
        {
            if (Filled(h)) { var o = fills[h].Old; fills.Remove(h); Flat(h, false); N.SetWindowPos(h, IntPtr.Zero, o.L, o.T, o.R - o.L, o.B - o.T, 0x4014); return; }
            N.PostMessage(h, 0x112, (IntPtr)(N.IsZoomed(h) ? 0xF120 : 0xF030), IntPtr.Zero);
        }
        public static void Stop() { Refill(); foreach (var h in hooks) UnhookWinEvent(h); hooks.Clear(); if (soon != null) { soon.Stop(); later.Stop(); } foreach (var f in all.Values.ToList()) Drop(f); foreach (var b in App.Bars) b.SetMax(IntPtr.Zero); }
        public static void Restyle() { foreach (var f in all.Values.ToList()) Drop(f); if (hooks.Count > 0) Sync(); }
        static void Drop(F f) { all.Remove(f.H); f.Bar.Close(); if (f.Patch != null) f.Patch.Close(); }

        static void Event(IntPtr hook, uint ev, IntPtr h, int obj, int child, uint th, uint t)
        {
            if (obj != 0 || child != 0) return; if (ev == 3 || ev == 0x16 || ev == 0x17 || (ev == 0x8001 || ev == 0x8002 || ev == 0x8003) && (N.GetWindow(h, 4) == IntPtr.Zero)) App.Soon(); if (ev == 0x8002) Adopt.Shown(h); F f; bool known = all.TryGetValue(h, out f);
            if (ev == 0x800B) { if (known) Place(f, false); return; }
            if (ev == 0x800C) { if (known && !f.Std) f.LKey = ""; if (known && f.T != null) f.T.Text = N.Text(h); return; }
            if (known || ev == 3 || ev == 0x8002 || ev == 0x17 || ev == 0x16) { soon.Stop(); soon.Start(); if (ev == 3) { later.Stop(); later.Start(); } }
        }

        public static void Sync() { Sync(null); }
        public static void Sync(List<Win> ws)
        {
            if (hooks.Count == 0) return; if (Mission.Shown) { foreach (var f in all.Values) { Hide(f.Bar); Hide(f.Patch); } return; } ws = ws ?? Apps.Windows(); var live = new HashSet<IntPtr>(); IntPtr fg = N.GetForegroundWindow(); var tops = new Dictionary<string, IntPtr>();
            foreach (var w in ws)
            {
                IntPtr h = w.H; if (Only != null && !Only.Contains(h) || FinderWin.Mine(h) || Viewer.Mine(h) || SettingsWin.Mine(h)) continue; int st = N.GetWindowLong(h, -16); if (N.IsIconic(h)) continue; string scr = System.Windows.Forms.Screen.FromHandle(h).DeviceName; bool first = !tops.ContainsKey(scr) && N.IsZoomed(h); if (first) tops[scr] = IntPtr.Zero;
                if (((st & 0xC00000) != 0xC00000 || (st & 0x80000) == 0) && (st & 0x60000) != 0x60000) continue; // framed, or frameless but resizable (Electron apps)
                F f; if (!all.TryGetValue(h, out f)) { if (!PostMessage(h, 0, IntPtr.Zero, IntPtr.Zero) && Marshal.GetLastWin32Error() == 5) continue; f = Make(h); all[h] = f; }
                live.Add(h); f.L.State(h == fg, (st & 0x20000) != 0, (st & 0x10000) != 0); if (f.T != null) f.T.Opacity = h == fg ? 1 : .5; if (f.R != null) f.R.State(h == fg, (st & 0x20000) != 0, (st & 0x10000) != 0); if (!f.Std) { Sample(f); if (!Row) Corner(f, h == fg); } Place(f, true); if (first && !f.Std && (Row ? f.Tries > 4 : !f.Left)) tops[scr] = h; else if (!Row && !f.Std && !f.Left && !tops.ContainsKey(scr) && f.High) tops[scr] = h;
            }
            foreach (var f in all.Values.Where(z => !live.Contains(z.H)).ToList()) Drop(f);
            foreach (var b in App.Bars) { IntPtr h; tops.TryGetValue(b.Scr.DeviceName, out h); b.SetMax(h); }
        }

        static int CapH { get { return GetSystemMetrics(4) + GetSystemMetrics(33) + GetSystemMetrics(92); } }
        static F Make(IntPtr h)
        {
            RECT r; N.GetWindowRect(h, out r); var p = new POINT(); ClientToScreen(h, ref p); var f = new F { H = h, Std = p.Y - r.T >= 22, C = Icons.C(UI.Dark ? "#2C2D31" : "#ECECEF") }; Color was; if (seen.TryGetValue(h, out was)) { f.C = was; f.Sampled = true; } bool z = N.IsZoomed(h); if ((N.GetWindowLong(h, -16) & 0xC00000) != 0xC00000) f.Std = false; if (z && p.Y - r.T < 28) f.Std = false;
            f.Bar = Bare(out f.Bg); var g = new Grid(); f.L = new Lights { Target = delegate { return h; }, Margin = new Thickness(10, 0, 0, 0) }; g.Children.Add(f.L);
            if (f.Std) { f.T = UI.T(N.Text(h), 13, UI.Text, FontWeights.SemiBold); f.T.HorizontalAlignment = HorizontalAlignment.Center; f.T.Margin = new Thickness(88, 0, 88, 0); f.T.IsHitTestVisible = false; g.Children.Add(f.T); }
            f.Bg.Child = g; Drag(f, f.Bg); if (!f.Std) { f.Patch = Bare(out f.PatchBg); f.R = new Lights { Target = delegate { return h; }, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 0, 8, 0) }; f.PatchBg.Child = f.R; Drag(f, f.PatchBg); } return f;
        }
        static Window Bare(out Border b) { var w = UI.Bare(); w.Topmost = false; w.ShowActivated = false; b = new Border(); w.Content = b; w.Left = -9000; w.Width = 10; w.Height = 10; N.NoActivate(w); return w; }

        // Is the left end of the app's own top row free? Asks the app what is there, then looks whether anything is drawn.
        static void Corner(F f, bool front)
        {
            RECT v; if (!front || !Vis(f.H, out v)) return; string key = (v.R - v.L) + "/" + N.IsZoomed(f.H); if (f.LKey == key) return;
            int y = v.T + (int)(17 * App.S), n = (int)(LeftW * App.S); for (int x = 8; x < n; x += 7) { IntPtr r; if (SendMessageTimeout(f.H, 0x84, IntPtr.Zero, (IntPtr)((y << 16) | ((v.L + x) & 0xFFFF)), 2, 60, out r) == IntPtr.Zero) return; if ((int)r != 2) { f.LKey = key; f.Left = false; return; } }
            if (f.Left) { f.LKey = key; return; } foreach (int x in new[] { 8, n / 2, n }) if (GetAncestor(WindowFromPoint(new POINT { X = v.L + x, Y = y }), 2) != f.H) return;
            using (var b = new System.Drawing.Bitmap(n - 6, (int)(22 * App.S))) { using (var g = System.Drawing.Graphics.FromImage(b)) g.CopyFromScreen(v.L + 6, v.T + (int)(5 * App.S), 0, 0, b.Size); int lo = 765, hi = 0; for (int i = 0; i < b.Width; i += 2) for (int j = 0; j < b.Height; j += 2) { var q = b.GetPixel(i, j); int t = q.R + q.G + q.B; lo = Math.Min(lo, t); hi = Math.Max(hi, t); } f.LKey = key; f.Left = hi - lo < 36; }
        }
        static void Sample(F f)
        {
            RECT v, c; if (!Vis(f.H, out v) || !Buttons(f, v, out c)) return; var p = new POINT { X = c.L - 7, Y = v.T + (N.IsZoomed(f.H) ? 5 : 9) }; if (GetAncestor(WindowFromPoint(p), 2) != f.H) return;
            IntPtr dc = GetDC(IntPtr.Zero); uint q = GetPixel(dc, p.X, p.Y); ReleaseDC(IntPtr.Zero, dc); if (q == 0xFFFFFFFF) return; f.C = Color.FromRgb((byte)q, (byte)(q >> 8), (byte)(q >> 16)); f.Sampled = true; if (seen.Count > 60) seen.Clear(); seen[f.H] = f.C;
        }
        static bool Vis(IntPtr h, out RECT v) { if (DwmGetWindowAttribute(h, 9, out v, 16) != 0) return false; if (N.IsZoomed(h)) { var w = System.Windows.Forms.Screen.FromHandle(h).WorkingArea; v.L = Math.Max(v.L, w.Left); v.T = Math.Max(v.T, w.Top); v.R = Math.Min(v.R, w.Right); v.B = Math.Min(v.B, w.Bottom); RECT q; N.GetWindowRect(h, out q); v.T = Math.Max(v.T, q.T + Math.Max(0, Math.Min(14, w.Left - q.L))); } return v.R > v.L; }
        // Where the app's own minimise, maximise and close buttons are.
        static bool Buttons(F f, RECT v, out RECT c)
        {
            if (!Default(f.H, v, out c)) { c = new RECT { L = v.R - (int)(138 * App.S), R = v.R, T = v.T, B = v.T + (int)(30 * App.S) }; if (!IsButton(f.H, v.R - (int)(22 * App.S), v.T + 10)) return false; }
            // Ask the app itself which pixels are its buttons; browsers draw them taller than Windows reports.
            string key = (v.R - v.L) + "x" + (v.B - v.T) + N.IsZoomed(f.H);
            if (f.BKey != key)
            {
                f.BKey = key; f.BL = v.R - c.L; f.BB = c.B - v.T; int x = v.R - (int)(22 * App.S), y = v.T + 10; if (IsButton(f.H, x, y)) { int b = y; while (b < v.T + 60 && IsButton(f.H, x, b + 2)) b += 2; f.BB = Math.Max(f.BB, b + 1 - v.T); int l = x; while (l > v.R - 240 * App.S && IsButton(f.H, l - 4, y)) l -= 4; if (v.R - l > 60) f.BL = v.R - l + 2; }
            }
            c.L = v.R - f.BL; c.B = v.T + f.BB; return true;
        }
        static bool IsButton(IntPtr h, int x, int y) { IntPtr r; if (SendMessageTimeout(h, 0x84, IntPtr.Zero, (IntPtr)((y << 16) | (x & 0xFFFF)), 2, 60, out r) == IntPtr.Zero) return false; int k = (int)r; return k == 8 || k == 9 || k == 20; }
        static bool Default(IntPtr h, RECT v, out RECT c) { RECT w; N.GetWindowRect(h, out w); if (DwmGetWindowAttribute(h, 5, out c, 16) != 0 || c.R - c.L < 30 || c.R - c.L > 260 * App.S) return false; c.L += w.L; c.R = v.R; c.T = v.T; c.B += w.T; return c.B > c.T; }

        static void Place(F f, bool order)
        {
            IntPtr h = f.H; RECT v, w; if (Mission.Shown || N.IsIconic(h) || !N.IsWindowVisible(h) || !Vis(h, out v)) { Hide(f.Bar); Hide(f.Patch); return; }
            N.GetWindowRect(h, out w); bool z = N.IsZoomed(h); bool full = z || Filled(h); if (!full && fills.ContainsKey(h) && dragging == null) { fills.Remove(h); Flat(h, false); } double rad = full ? 0 : 8; IntPtr bar = Hw(f.Bar);
            if (f.Std)
            {
                var p = new POINT(); ClientToScreen(h, ref p); int bottom = Math.Min(p.Y, w.T + CapH); if (bottom - v.T < 12) { Hide(f.Bar); return; }
                f.Bg.CornerRadius = new CornerRadius(rad, rad, 0, 0); f.Bg.Background = new LinearGradientBrush(Icons.C(UI.Dark ? "#3A3B40" : "#F6F6F8"), Icons.C(UI.Dark ? "#2F3034" : "#E9E9EC"), 90); Put(f.Bar, v.L, v.T, v.R - v.L, bottom - v.T); if (order) Above(bar, h); Show(f.Bar); return;
            }
            var br = new SolidColorBrush(f.C); br.Freeze(); int sh = (int)(StripH * App.S); RECT c = v;
            if (!Row)
            {
                if (z && w.T < System.Windows.Forms.Screen.FromHandle(h).WorkingArea.Top - 16) { Hide(f.Bar); Hide(f.Patch); return; } bool own = f.Sampled && Buttons(f, v, out c); if (!own) c = v; int tall = own ? c.B - c.T : (int)(30 * App.S);
                if (f.Left && f.Sampled) { f.Bg.CornerRadius = new CornerRadius(rad, 0, 0, 0); f.Bg.Background = br; f.L.VerticalAlignment = VerticalAlignment.Center; f.L.Margin = new Thickness(8, 0, 0, 0); Put(f.Bar, v.L, v.T, (int)(LeftW * App.S), tall); if (order) Above(bar, h); Show(f.Bar); }
                else
                {
                    int th = (int)(TabH * App.S); f.High = !z && v.T - th < System.Windows.Forms.Screen.FromHandle(h).WorkingArea.Top; if (z || f.High || !f.Sampled) Hide(f.Bar);
                    else { f.Bg.CornerRadius = new CornerRadius(9, 9, 0, 0); f.Bg.Background = br; f.L.VerticalAlignment = VerticalAlignment.Top; f.L.Margin = new Thickness(6, 1, 0, 0); Put(f.Bar, v.L, v.T - th, (int)(TabW * App.S), th + (int)(12 * App.S)); if (order && N.GetWindow(h, 2) != bar) N.SetWindowPos(bar, h, 0, 0, 0, 0, 0x13); Show(f.Bar); }
                }
                if (own) { f.R.Visibility = Visibility.Collapsed; f.PatchBg.Background = br; f.PatchBg.CornerRadius = new CornerRadius(0, rad, 0, 0); Put(f.Patch, c.L, c.T, c.R - c.L, tall); if (order) Above(Hw(f.Patch), h); Show(f.Patch); } else Hide(f.Patch);
                return;
            }
            if (z)
            {
                // Browsers refuse to move while maximised, so do what a Mac does: an ordinary window that fills the screen.
                var a = System.Windows.Forms.Screen.FromHandle(h).WorkingArea; if (w.T < a.Top - 16) { Hide(f.Bar); Hide(f.Patch); return; }
                if (f.Tries <= 4 && order) { if (dragging == null && N.GetAsyncKeyState(1) >= 0 && Fill(h)) { soon.Stop(); soon.Start(); return; } if (dragging == null && N.GetAsyncKeyState(1) >= 0) f.Tries++; later.Stop(); later.Start(); }
                Hide(f.Bar); if (f.Tries <= 4) { Hide(f.Patch); return; }
            }
            else
            {
                var wa = System.Windows.Forms.Screen.FromHandle(h).WorkingArea;
                // Make room for the strip when the window touches the menu bar, but never while a button is held down.
                if (order && dragging == null && v.T - sh < wa.Top && v.T >= wa.Top - 2 && N.GetAsyncKeyState(1) >= 0) { int d = wa.Top + sh - v.T; int nh = w.B - w.T - (v.B + d > wa.Bottom ? d : 0); N.SetWindowPos(h, IntPtr.Zero, w.L, w.T + d, w.R - w.L, nh, 0x4014); }
                f.Bg.CornerRadius = full ? new CornerRadius(0) : new CornerRadius(9, 9, 0, 0); f.Bg.Background = br; Put(f.Bar, v.L, v.T - sh, v.R - v.L, sh + (int)(12 * App.S)); f.L.VerticalAlignment = VerticalAlignment.Top; f.L.Margin = new Thickness(10, 5, 0, 0); if (order && N.GetWindow(h, 2) != bar) N.SetWindowPos(bar, h, 0, 0, 0, 0, 0x13); Show(f.Bar);
            }
            if (f.Sampled && Buttons(f, v, out c)) { f.PatchBg.Background = br; f.PatchBg.CornerRadius = new CornerRadius(0, rad, 0, 0); Put(f.Patch, c.L, c.T, c.R - c.L, c.B - c.T); if (order) Above(Hw(f.Patch), h); Show(f.Patch); } else Hide(f.Patch);
        }
        static IntPtr Hw(Window w) { return new WindowInteropHelper(w).Handle; }
        static void Hide(Window w) { if (w != null && w.Visibility == Visibility.Visible) w.Hide(); }
        static void Show(Window w) { if (w.Visibility != Visibility.Visible) w.Show(); }
        static void Put(Window w, int x, int y, int cx, int cy) { RECT r; IntPtr h = Hw(w); N.GetWindowRect(h, out r); if (r.L == x && r.T == y && r.R - r.L == cx && r.B - r.T == cy) return; N.SetWindowPos(h, IntPtr.Zero, x, y, cx, cy, 0x14); }
        static void Above(IntPtr mine, IntPtr h)
        {
            IntPtr prev = N.GetWindow(h, 3); if (prev == mine) return; bool top = (N.GetWindowLong(h, -20) & 8) != 0; IntPtr after = top ? (IntPtr)(-1) : prev == IntPtr.Zero || (N.GetWindowLong(prev, -20) & 8) != 0 ? IntPtr.Zero : prev; N.SetWindowPos(mine, after, 0, 0, 0, 0, 0x13);
        }

        static void Drag(F f, Border b)
        {
            POINT s = new POINT(); RECT r0 = new RECT(); bool moved = false;
            b.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e)
            {
                N.Activate(f.H); if (e.ClickCount == 2) { if ((N.GetWindowLong(f.H, -16) & 0x10000) != 0) Zoom(f.H); return; }
                N.GetCursorPos(out s); N.GetWindowRect(f.H, out r0); moved = false; dragging = f; b.CaptureMouse();
            };
            b.MouseMove += delegate
            {
                if (dragging != f || !b.IsMouseCaptured) return; POINT p; N.GetCursorPos(out p); if (!moved && Math.Abs(p.X - s.X) + Math.Abs(p.Y - s.Y) < 5) return;
                if (!moved && N.IsZoomed(f.H)) { double k = (p.X - r0.L) / (double)(r0.R - r0.L); N.ShowWindow(f.H, 9); N.GetWindowRect(f.H, out r0); int wd = r0.R - r0.L; r0.L = p.X - (int)(wd * k); r0.T = p.Y - (f.Std ? 12 : 0); s = p; }
                moved = true; var wa = System.Windows.Forms.Screen.FromPoint(new System.Drawing.Point(p.X, p.Y)).WorkingArea; int y = Math.Max(wa.Top + (f.Std || !Row ? 0 : (int)(StripH * App.S)), r0.T + p.Y - s.Y); N.SetWindowPos(f.H, IntPtr.Zero, r0.L + p.X - s.X, y, 0, 0, 0x4015);
            };
            b.MouseLeftButtonUp += delegate { b.ReleaseMouseCapture(); }; b.LostMouseCapture += delegate { if (dragging == f) dragging = null; };
        }
    }
}
