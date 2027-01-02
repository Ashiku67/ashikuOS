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
        public Func<IntPtr> Target; public Action<int> Own; readonly Ellipse[] e = new Ellipse[3]; readonly Path[] g = new Path[3]; static readonly string[] on = { "#FF5F57", "#FEBC2E", "#28C840" }; bool act = true, mn = true, mx = true;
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
            IntPtr h = Target(); if (h == IntPtr.Zero || (k == 1 && !mn) || (k == 2 && !mx)) return; if (Own != null) { Own(k); return; } if (k == 1 && App.Dock != null) { Genie.Minimize(h); return; }
            if (k == 2) { Frames.Zoom(h); return; } N.PostMessage(h, 0x112, (IntPtr)(k == 0 ? 0xF060 : 0xF020), IntPtr.Zero);
        }
        public void State(bool active, bool min, bool max) { if (active == act && min == mn && max == mx) return; act = active; mn = min; mx = max; Paint(); }
        void Paint() { bool h = IsMouseOver; for (int i = 0; i < 3; i++) { bool ok = i == 0 || (i == 1 ? mn : mx); e[i].Fill = UI.B(ok && (act || h) ? on[i] : "#C4C5C9"); g[i].Visibility = h && ok ? Visibility.Visible : Visibility.Hidden; } }
    }

    // Draws a macOS title bar over ordinary windows. Apps that paint their own title bar (browsers, Adobe, Slack and so on)
    // follow one rule, with the buttons always on the left: a window that fills the screen has them in the menu bar and nothing
    // of the app is covered; any other window has them in its corner when that is empty, or else gets a title bar of its own on
    // top, in the colour of the app. An extra row for windows that fill the screen is a choice in Settings.
    static class Frames
    {
        const int StripH = 32, LeftW = 84;
        class F { public bool Slim; public Skin Skin; public int DL, DB, Nudged; public bool Left, High; public string LKey = ""; public bool Busy; public int Looks, LAt, LW, BW, RowH, Free; public bool Named; public TextBlock Name; public Color L1, L2; public bool LS; public Lights R; public IntPtr H; public Window Bar, Patch; public Border Bg, PatchBg; public Lights L; public TextBlock T; public bool Std; public Color C; public bool Sampled; public string BKey = ""; public int BL, BB, BTry, BAt, Tries; }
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
            foreach (uint[] r in new[] { new uint[] { 3, 3 }, new uint[] { 0x16, 0x17 }, new uint[] { 0xB, 0xB }, new uint[] { 0x8000, 0x8004 }, new uint[] { 0x800B, 0x800C } }) hooks.Add(SetWinEventHook(r[0], r[1], IntPtr.Zero, proc, 0, 0, 2));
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
            if (obj != 0 || child != 0) return; if (ev == 3 || ev == 0x16 || ev == 0x17 || (ev == 0x8001 || ev == 0x8002 || ev == 0x8003) && (N.GetWindow(h, 4) == IntPtr.Zero)) App.Soon(); if (ev == 0x8002) Adopt.Shown(h); F f; bool known = all.TryGetValue(h, out f); if (ev == 3) Front(h);
            if (ev == 0x800B) { if (known) Place(f, false); return; }
            if (ev == 0x800C) { if (known && !f.Std) f.LKey = ""; if (known && f.T != null) f.T.Text = N.Text(h); if (known && f.Name != null) f.Name.Text = N.Text(h); return; }
            if (known || ev == 3 || ev == 0x8002 || ev == 0x17 || ev == 0x16) { soon.Stop(); soon.Start(); if (ev == 3) { later.Stop(); later.Start(); } }
        }

        public static void Sync() { Sync(null); }
        public static void Again() { if (hooks.Count > 0) { soon.Stop(); soon.Start(); } }
        // Windows the Dock does not list but a Mac would dress as well: dialogs, tool palettes, and windows that draw everything
        // themselves and belong to a hidden parent.
        static List<IntPtr> Others(HashSet<IntPtr> have)
        {
            var o = new List<IntPtr>(); N.EnumWindows(delegate(IntPtr h, IntPtr l)
            {
                if (!N.IsWindowVisible(h) || have.Contains(h) || N.IsIconic(h)) return true; int st = N.GetWindowLong(h, -16), ex = N.GetWindowLong(h, -20); if ((ex & 0x08000000) != 0 || Ours(h)) return true; RECT r; if (!N.GetWindowRect(h, out r) || r.R - r.L < 120 || r.B - r.T < 40 || N.Cloaked(h)) return true;
                if ((st & 0xC80000) == 0xC80000) { o.Add(h); return true; } if ((st & 0x40000000) != 0 || N.Text(h).Length == 0) return true; IntPtr p = N.GetWindow(h, 4); if (p == IntPtr.Zero ? (ex & 0x80) == 0 : !N.IsWindowVisible(p)) o.Add(h); return true;
            }, IntPtr.Zero); return o;
        }
        static bool Covers(IntPtr h, RECT r) { var s = System.Windows.Forms.Screen.FromHandle(h).Bounds; return r.L <= s.Left && r.T <= s.Top && r.R >= s.Right && r.B >= s.Bottom; }
        // Some apps end up as large as a maximised window without being one, with their title row under the menu bar. That is not
        // full screen: a window in full screen has no frame, or is exactly as large as the screen.
        public static bool Stray(IntPtr h)
        {
            RECT r; if ((N.GetWindowLong(h, -16) & 0xC40000) != 0xC40000 || N.IsZoomed(h) || N.IsIconic(h) || !N.GetWindowRect(h, out r) || !Covers(h, r)) return false; var s = System.Windows.Forms.Screen.FromHandle(h).Bounds; return r.L < s.Left && r.T < s.Top && r.R > s.Right;
        }
        static readonly Dictionary<IntPtr, int> tidied = new Dictionary<IntPtr, int>();
        // Maximises it properly, with a sensible size to go back to. Only the window in front, because this brings a window forward.
        static void Tidy(IntPtr h)
        {
            int n; tidied.TryGetValue(h, out n); if (n >= 5 || dragging != null || N.GetAsyncKeyState(1) < 0 || IsHungAppWindow(h) || !Stray(h)) return; if (tidied.Count > 40) tidied.Clear(); tidied[h] = n + 1;
            var a = System.Windows.Forms.Screen.FromHandle(h).WorkingArea; int w = a.Width * 4 / 5, t = a.Height * 4 / 5; N.SetWindowPos(h, IntPtr.Zero, a.Left + (a.Width - w) / 2, a.Top + (a.Height - t) / 2, w, t, 0x4014); N.ShowWindowAsync(h, 3);
        }
        public static void Sync(List<Win> ws)
        {
            if (hooks.Count == 0) return; if (Mission.Shown) { foreach (var f in all.Values) { Hide(f.Bar); Hide(f.Patch); } return; } ws = ws ?? Apps.Windows(); IntPtr front = N.GetForegroundWindow(); if (front != IntPtr.Zero && !Ours(front)) Tidy(front); var list = ws.Select(z => z.H).ToList(); list.AddRange(Others(new HashSet<IntPtr>(list))); var live = new HashSet<IntPtr>(); IntPtr fg = N.GetForegroundWindow(); var tops = new Dictionary<string, IntPtr>();
            foreach (var h in list)
            {
                if (Only != null && !Only.Contains(h) || FinderWin.Mine(h) || Viewer.Mine(h) || SettingsWin.Mine(h)) continue; int st = N.GetWindowLong(h, -16); if (N.IsIconic(h)) continue; string scr = System.Windows.Forms.Screen.FromHandle(h).DeviceName; bool first = !tops.ContainsKey(scr) && N.IsZoomed(h); if (first) tops[scr] = IntPtr.Zero;
                if (((st & 0xC00000) != 0xC00000 || (st & 0x80000) == 0) && (st & 0x60000) != 0x60000) // neither framed, nor frameless but resizable (Electron apps)
                {
                    RECT r; if ((st & 0x40000000) != 0 || !N.GetWindowRect(h, out r) || Covers(h, r)) continue; var sk = Skin.Of(h); if (sk == null) continue; F y; if (all.TryGetValue(h, out y) && y.Skin != sk) Drop(y);
                    if (!all.TryGetValue(h, out y)) { if (!PostMessage(h, 0, IntPtr.Zero, IntPtr.Zero) && Marshal.GetLastWin32Error() == 5) continue; y = Make(h, sk); all[h] = y; } live.Add(h); y.L.State(h == fg, sk.Min.X != 0, sk.Max.X != 0); if (y.T != null) y.T.Opacity = h == fg ? 1 : .5; if (y.Name != null) y.Name.Opacity = h == fg ? 1 : .5; Place(y, true); continue;
                }
                F f; if (!all.TryGetValue(h, out f)) { if (!PostMessage(h, 0, IntPtr.Zero, IntPtr.Zero) && Marshal.GetLastWin32Error() == 5) continue; f = Make(h); all[h] = f; }
                live.Add(h); f.L.State(h == fg, (st & 0x20000) != 0, (st & 0x10000) != 0); if (f.T != null) f.T.Opacity = h == fg ? 1 : .5; if (f.Name != null) f.Name.Opacity = h == fg ? 1 : .5; if (f.R != null) f.R.State(h == fg, (st & 0x20000) != 0, (st & 0x10000) != 0); if (!f.Std) { Sample(f); if (!Row) Corner(f); } Place(f, true); if (first && !f.Std && (!Row || f.Tries > 4)) tops[scr] = h; else if (!Row && !f.Std && !f.Left && !tops.ContainsKey(scr) && f.High) tops[scr] = h;
            }
            Skin.Forget(new HashSet<IntPtr>(list)); foreach (var f in all.Values.Where(z => !live.Contains(z.H)).ToList()) Drop(f);
            foreach (var b in App.Bars) { IntPtr h; tops.TryGetValue(b.Scr.DeviceName, out h); b.SetMax(h); }
        }

        static int CapH { get { return GetSystemMetrics(4) + GetSystemMetrics(33) + GetSystemMetrics(92); } }
        static F Make(IntPtr h, Skin skin = null)
        {
            RECT r; N.GetWindowRect(h, out r); var p = new POINT(); ClientToScreen(h, ref p); var f = new F { H = h, Std = p.Y - r.T >= 22, C = Icons.C(UI.Dark ? "#2C2D31" : "#ECECEF") }; Color was; if (seen.TryGetValue(h, out was)) { f.C = was; f.Sampled = true; } bool z = N.IsZoomed(h); if ((N.GetWindowLong(h, -16) & 0xC00000) != 0xC00000) f.Std = false; if (z && p.Y - r.T < 28) f.Std = false; if (skin != null) { f.Skin = skin; f.Std = skin.Clear; f.C = skin.C; f.Sampled = true; }
            f.Bar = Bare(out f.Bg); var g = new Grid(); f.L = new Lights { Target = delegate { return h; }, Margin = new Thickness(10, 0, 0, 0) }; if (skin != null) f.L.Own = q => skin.Press(h, q); g.Children.Add(f.L);
            if (f.Std) { f.T = UI.T(N.Text(h), 12, UI.Text, FontWeights.SemiBold); f.T.HorizontalAlignment = HorizontalAlignment.Center; f.T.Margin = new Thickness(88, 0, 88, 0); f.T.IsHitTestVisible = false; g.Children.Add(f.T); }
            else { f.Name = UI.T(N.Text(h), 12, UI.Text); f.Name.HorizontalAlignment = HorizontalAlignment.Left; f.Name.VerticalAlignment = VerticalAlignment.Center; f.Name.Margin = new Thickness(LeftW, 0, 0, 0); f.Name.IsHitTestVisible = false; f.Name.Visibility = Visibility.Collapsed; g.Children.Add(f.Name); }
            f.Bg.Child = g; Drag(f, f.Bg); if (!f.Std) { f.Patch = Bare(out f.PatchBg); f.R = new Lights { Target = delegate { return h; }, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 0, 8, 0) }; f.PatchBg.Child = f.R; Drag(f, f.PatchBg); } return f;
        }
        static Window Bare(out Border b) { var w = UI.Bare(); w.Topmost = false; w.ShowActivated = false; b = new Border(); w.Content = b; w.Left = -9000; w.Width = 10; w.Height = 10; N.NoActivate(w); return w; }

        // What the left end of an app's own title row holds.
        class Found { public bool Left, Named; public int LW, RowH, Free, DL, DB; public Color? C; }
        delegate bool ChildProc(IntPtr h, IntPtr l);
        [DllImport("user32.dll")] static extern bool EnumChildWindows(IntPtr p, ChildProc e, IntPtr l);
        [DllImport("user32.dll")] static extern bool PrintWindow(IntPtr h, IntPtr dc, uint f);
        // Is there room for the buttons? Looks a few times after a window opens or changes size, because apps fill their title
        // row late. Works on another thread: a busy app must not hold up the desktop.
        static void Corner(F f)
        {
            RECT v, w; if (f.Busy || !Vis(f.H, out v)) return; string key = (v.R - v.L) + "/" + N.IsZoomed(f.H); int now = Environment.TickCount; if (f.LKey == key && (f.Looks >= 4 || unchecked(now - f.LAt) < 1200)) return;
            if (f.LKey != key) f.Looks = 0; f.LKey = key; f.LAt = now; f.Looks++; f.Busy = true; N.GetWindowRect(f.H, out w); IntPtr h = f.H; double k = App.S; bool tint = !f.Sampled;
            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                Found r = null; try { if (!IsHungAppWindow(h)) r = Look(h, v, w, k); if (r != null) { RECT c; if (!Default(h, v, out c) && !IsButton(h, v.R - (int)(22 * k), v.T + 10)) Drawn(h, v, w, k, r); if (tint) r.C = Tone(h, v, w, k); } } catch (Exception e) { Conf.Log(e); }
                f.Bar.Dispatcher.BeginInvoke((Action)delegate
                {
                    f.Busy = false; F g; if (!all.TryGetValue(h, out g) || g != f) return; if (r != null) { f.Left = r.Left; f.LW = r.LW; f.RowH = r.RowH; f.Free = r.Free; f.Named = r.Named; f.DL = r.DL; f.DB = r.DB; if (r.C != null && !f.Sampled) { f.C = r.C.Value; f.Sampled = true; } } soon.Stop(); soon.Start();
                    if (f.Looks < 4) { var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1300) }; t.Tick += delegate { t.Stop(); if (hooks.Count > 0) Sync(); }; t.Start(); }
                });
            });
        }
        static int Ask(IntPtr h, int x, int y) { IntPtr r; return SendMessageTimeout(h, 0x84, IntPtr.Zero, (IntPtr)((y << 16) | (x & 0xFFFF)), 2, 60, out r) == IntPtr.Zero ? -1 : (int)r; }
        // Some apps (Adobe's) draw the three buttons themselves and tell Windows nothing. Then the row is title space up to a block
        // at the right end that can be pressed, about as wide as three buttons.
        static void Drawn(IntPtr h, RECT v, RECT w, double k, Found r)
        {
            int y = v.T + (int)(10 * k), x = v.R - (int)(14 * k), end = v.R - (int)(200 * k), q; while (x > end) { q = Ask(h, x, y); if (q < 0) return; if (q == 2) break; x -= 3; }
            if (x <= end || v.R - x < 56 * k) return; int b = y; while (b < v.T + 60 * k && Ask(h, x - 6, b + 1) == 2) b++; r.DL = v.R - x - 1; r.DB = b + 1 - v.T;
            // The row often ends a little sooner than the app says: look for where its colour changes, just left of the buttons.
            int cx = x - 6 - w.L, top = v.T - w.T; using (var m = new System.Drawing.Bitmap(cx + 1, top + r.DB + 1))
            {
                using (var g = System.Drawing.Graphics.FromImage(m)) { IntPtr dc = g.GetHdc(); bool ok = PrintWindow(h, dc, 2); g.ReleaseHdc(dc); if (!ok) return; }
                var c = m.GetPixel(cx, top + (int)(10 * k)); for (int t = (int)(11 * k); t < r.DB; t++) { var q2 = m.GetPixel(cx, top + t); if (Math.Abs(q2.R - c.R) + Math.Abs(q2.G - c.G) + Math.Abs(q2.B - c.B) > 24) { r.DB = t; break; } }
            }
        }
        // The colour of the title row, from the app's own picture of itself.
        static Color? Tone(IntPtr h, RECT v, RECT w, double k)
        {
            int x = v.L - w.L + (int)(5 * k), y = v.T - w.T + (int)(5 * k); if (x < 0 || y < 0) return null;
            using (var b = new System.Drawing.Bitmap(x + 2, y + 2)) { using (var g = System.Drawing.Graphics.FromImage(b)) { IntPtr dc = g.GetHdc(); bool ok = PrintWindow(h, dc, 2); g.ReleaseHdc(dc); if (!ok) return null; } var c = b.GetPixel(x, y); return Color.FromRgb(c.R, c.G, c.B); }
        }
        static Found Look(IntPtr h, RECT v, RECT w, double k)
        {
            int least = (int)(LeftW * k), n = Math.Min((int)(420 * k), (v.R - v.L) / 2), max = (int)(60 * k), y = (int)(17 * k), free = 0, row = 0; var no = new Found(); if (n < least || w.R <= w.L || w.B <= w.T) return no;
            // The app says which parts of the row are empty title space (or its own icon) and which can be pressed.
            for (int x = 8; x < n; x += 7) { int r = Ask(h, v.L + x, v.T + y); if (r < 0) return null; if (r != 2 && r != 3) break; free = x; }
            // Buttons and menus that are windows of their own answer for themselves, so the app calls their place empty.
            EnumChildWindows(h, (c, l) => { RECT q; if (N.IsWindowVisible(c) && N.GetWindowRect(c, out q) && q.R - q.L < (v.R - v.L) * .8 && q.R > v.L + 4 && q.T < v.T + 30 * k && q.B > v.T + 6) free = Math.Min(free, q.L - v.L - 1); return true; }, IntPtr.Zero); if (free < least - 7) return no;
            row = y; while (row < max) { int r = Ask(h, v.L + 14, v.T + row + 1); if (r < 0) return null; if (r != 2 && r != 3) break; row++; } row = row >= max ? 0 : row + 1;
            // Store apps answer "title space" everywhere, so ask for their buttons by name instead.
            if (N.Class(h) == "ApplicationFrameWindow")
            { row = 0;
                var A = System.Windows.Automation.AutomationElement.ControlTypeProperty; var hit = System.Windows.Automation.AutomationElement.FromHandle(h).FindAll(System.Windows.Automation.TreeScope.Descendants, new System.Windows.Automation.OrCondition(new System.Windows.Automation.PropertyCondition(A, System.Windows.Automation.ControlType.Button), new System.Windows.Automation.PropertyCondition(A, System.Windows.Automation.ControlType.Edit)));
                foreach (System.Windows.Automation.AutomationElement e in hit) try { var q = e.Current.BoundingRectangle; if (q.IsEmpty || q.Width < 4 || q.Top > v.T + 32 * k || q.Bottom < v.T + 4) continue; free = Math.Min(free, (int)(q.Left - v.L) - 1); } catch (System.Windows.Automation.ElementNotAvailableException) { } if (free < least) return no;
            }
            // The app's own picture of itself, without anything that lies on top of it.
            int pw = Math.Min(n, free + 7), ox = v.L - w.L, oy = v.T - w.T; var px = new int[pw, max];
            using (var b = new System.Drawing.Bitmap(w.R - w.L, Math.Min(w.B - w.T, oy + max + 2)))
            {
                using (var g = System.Drawing.Graphics.FromImage(b)) { IntPtr dc = g.GetHdc(); bool ok = PrintWindow(h, dc, 2); g.ReleaseHdc(dc); if (!ok) return null; }
                for (int x = 0; x < pw; x++) for (int t = 0; t < max; t++) px[x, t] = ox + x < b.Width && oy + t < b.Height ? b.GetPixel(ox + x, oy + t).ToArgb() : 0;
            }
            int bg = px[(int)(12 * k), (int)(6 * k)]; Func<int, int, bool> ink = (x, t) => { int c = px[x, t]; return Math.Abs((c >> 16 & 255) - (bg >> 16 & 255)) + Math.Abs((c >> 8 & 255) - (bg >> 8 & 255)) + Math.Abs((c & 255) - (bg & 255)) > 24; };
            // Going down: the name first, then an empty line, then whatever lies under the title row.
            if (row == 0)
            {
                bool any = false, seenName = false; int gone = 0; row = (int)(32 * k); for (int t = 3; t < max; t++)
                {
                    bool hit = false; for (int x = 4; x < least && !hit; x++) hit = ink(x, t); if (hit) { if (seenName || !any && t > 36 * k) { row = t; break; } any = true; gone = 0; } else if (any && ++gone >= 3 * k) seenName = true; if (t == max - 1 && any && !seenName) return no;
                }
            }
            // Going right: the icon and the name, up to a clear gap.
            int start = -1, end = 0, gap = (int)(26 * k); for (int x = 4; x < pw; x++) { bool hit = false; for (int t = 3; t < row - 3 && !hit; t++) hit = ink(x, t); if (!hit) { if (start >= 0 && x - end > gap) break; continue; } if (start < 0) start = x; end = x; }
            var f = new Found { Left = true, RowH = row, Free = free, LW = least }; if (start < 0 || start > least + 4) return f; if (end >= free) { if (free < n - 14) return no; end = Math.Min(end, least); }
            f.Named = true; f.LW = Math.Max(least, end + (int)(8 * k)); return f;
        }
        // The app's own name goes next to the buttons, the way a Mac does it, when there is room before the next thing in the row.
        static int Cover(F f)
        {
            int least = Math.Max(f.LW, (int)(LeftW * App.S)); bool show = false; if (f.Named && f.Name.Text != "") { f.Name.Visibility = Visibility.Visible; f.Name.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity)); int need = (int)Math.Ceiling((f.Name.DesiredSize.Width + 10) * App.S); if (need <= f.Free - 4) { f.Name.HorizontalAlignment = HorizontalAlignment.Left; f.Name.VerticalAlignment = VerticalAlignment.Center; f.Name.Margin = new Thickness(LeftW, 0, 0, 0); show = true; least = Math.Max(least, need); } }
            f.Name.Visibility = show ? Visibility.Visible : Visibility.Collapsed; Ink(f); return f.BW = least;
        }
        static void Ink(F f) { f.Name.Foreground = UI.B(f.C.R * .3 + f.C.G * .59 + f.C.B * .11 > 140 ? "#1D1D1F" : "#F2F2F4"); }
        // A title bar of our own on top of the window, in its colour, with the name in the middle.
        static void Strip(F f, RECT v, Brush br, bool order, double rad)
        {
            int sh = (int)(StripH * App.S); IntPtr bar = Hw(f.Bar); f.Bg.CornerRadius = new CornerRadius(rad, rad, 0, 0); f.Bg.Background = br; f.L.VerticalAlignment = VerticalAlignment.Top; f.L.Margin = new Thickness(10, 5, 0, 0);
            f.Name.HorizontalAlignment = HorizontalAlignment.Center; f.Name.VerticalAlignment = VerticalAlignment.Top; f.Name.Margin = new Thickness(LeftW + 4, 7, LeftW + 4, 0); f.Name.Visibility = Visibility.Visible; Ink(f);
            Put(f.Bar, v.L, v.T - sh, v.R - v.L, sh + (int)(12 * App.S)); if (order && N.GetWindow(f.H, 2) != bar) N.SetWindowPos(bar, f.H, 0, 0, 0, 0, 0x13); Show(f.Bar);
        }
        // Makes room for that title bar when the window touches the menu bar, but never while a button is held down.
        static void Nudge(F f, RECT v, RECT w)
        {
            var wa = System.Windows.Forms.Screen.FromHandle(f.H).WorkingArea; int sh = (int)(StripH * App.S); if (v.T - sh >= wa.Top) { f.Nudged = 0; return; } if (dragging != null || v.T < wa.Top - 2 || f.Nudged > 3 || N.GetAsyncKeyState(1) < 0) return;
            f.Nudged++; int d = wa.Top + sh - v.T, nh = w.B - w.T - (v.B + d > wa.Bottom ? d : 0); N.SetWindowPos(f.H, IntPtr.Zero, w.L, w.T + d, w.R - w.L, nh, 0x4014);
        }
        // The colour right beside the cover, at the top and at the bottom, so it cannot be told from the title bar around it.
        static void Beside(F f, RECT v, int tall)
        {
            if (!f.Left || f.BW == 0) return; int x = v.L + f.BW + 3; if (GetAncestor(WindowFromPoint(new POINT { X = x, Y = v.T + tall / 2 }), 2) != f.H) return;
            IntPtr dc = GetDC(IntPtr.Zero); uint a = GetPixel(dc, x, v.T + 4), b = GetPixel(dc, x, v.T + tall - 3); ReleaseDC(IntPtr.Zero, dc); if (a == 0xFFFFFFFF || b == 0xFFFFFFFF) return;
            Color p = Color.FromRgb((byte)a, (byte)(a >> 8), (byte)(a >> 16)), q = Color.FromRgb((byte)b, (byte)(b >> 8), (byte)(b >> 16)); if (Math.Abs(p.R - q.R) + Math.Abs(p.G - q.G) + Math.Abs(p.B - q.B) > 40) q = p; f.L1 = p; f.L2 = q; f.LS = true;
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
            if (!Default(f.H, v, out c)) { c = new RECT { L = v.R - (int)(138 * App.S), R = v.R, T = v.T, B = v.T + (int)(30 * App.S) }; if (!IsButton(f.H, v.R - (int)(22 * App.S), v.T + 10)) { if (f.DL == 0) return false; c.L = v.R - f.DL; c.B = v.T + f.DB; return true; } }
            // Ask the app itself which pixels are its buttons; browsers draw them taller than Windows reports.
            // An app that is still starting or busy gives no answer, so a size that was not measured to the end is looked at again.
            string key = (v.R - v.L) + "x" + (v.B - v.T) + N.IsZoomed(f.H); if (f.BKey != key) { f.BKey = key; f.BL = v.R - c.L; f.BB = c.B - v.T; f.BTry = 0; f.BAt = Environment.TickCount; }
            if (f.BTry < 8 && unchecked(Environment.TickCount - f.BAt) >= 0) { if (Measure(f, v)) f.BTry = 9; else { int wait = 300 << f.BTry++; f.BAt = Environment.TickCount + wait; if (f.BTry < 8) { var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(wait + 20) }; t.Tick += delegate { t.Stop(); F g; if (hooks.Count > 0 && all.TryGetValue(f.H, out g) && g == f) Place(f, true); }; t.Start(); } } }
            c.L = v.R - f.BL; c.B = v.T + f.BB; return true;
        }
        static bool Measure(F f, RECT v)
        {
            int x = v.R - (int)(22 * App.S), y = v.T + 10, b = y, l = x, q = Ask(f.H, x, y); if (!Hit(q)) return false;
            while (b < v.T + 60 * App.S && Hit(q = Ask(f.H, x, b + 2))) b += 2; if (q < 0) return false; while (l > v.R - 240 * App.S && Hit(q = Ask(f.H, l - 4, y))) l -= 4; if (q < 0) return false;
            f.BB = Math.Max(f.BB, b + 1 - v.T); int n = v.R - l + 2; /* a thin line beside the buttons goes with them */ if (v.R - l > 60 && (n > f.BL || f.BL - n > 12 * App.S)) f.BL = n; return true;
        }
        static bool Hit(int hit) { return hit == 8 || hit == 9 || hit == 20; }
        static bool IsButton(IntPtr h, int x, int y) { IntPtr r; if (SendMessageTimeout(h, 0x84, IntPtr.Zero, (IntPtr)((y << 16) | (x & 0xFFFF)), 2, 60, out r) == IntPtr.Zero) return false; int k = (int)r; return k == 8 || k == 9 || k == 20; }
        static bool Default(IntPtr h, RECT v, out RECT c) { RECT w; N.GetWindowRect(h, out w); if (DwmGetWindowAttribute(h, 5, out c, 16) != 0 || c.R - c.L < 30 || c.R - c.L > 260 * App.S) return false; c.L += w.L; c.R = v.R; c.T = v.T; c.B += w.T; return c.B > c.T; }

        static void Place(F f, bool order)
        {
            IntPtr h = f.H; RECT v, w; if (Mission.Shown || N.IsIconic(h) || !N.IsWindowVisible(h) || !Vis(h, out v)) { Hide(f.Bar); Hide(f.Patch); return; }
            N.GetWindowRect(h, out w); bool z = N.IsZoomed(h); bool full = z || Filled(h); if (!full && fills.ContainsKey(h) && dragging == null) { fills.Remove(h); Flat(h, false); } double rad = full ? 0 : 8; IntPtr bar = Hw(f.Bar);
            if (f.Skin != null && !f.Std)
            {
                if (order) Nudge(f, v, w); var sb = new SolidColorBrush(f.C); sb.Freeze(); f.High = w.T - (int)(StripH * App.S) < System.Windows.Forms.Screen.FromHandle(h).WorkingArea.Top; if (f.High) { Hide(f.Bar); Hide(f.Patch); return; } Strip(f, w, sb, order, 9);
                f.R.Visibility = Visibility.Collapsed; f.PatchBg.Background = sb; f.PatchBg.CornerRadius = new CornerRadius(0); Put(f.Patch, w.L + f.Skin.BL, w.T + f.Skin.Side, w.R - w.L - f.Skin.BL - f.Skin.Side, f.Skin.Row - f.Skin.Side); Show(f.Patch); if (order) Above(Hw(f.Patch), h); return;
            }
            if (f.Std)
            {
                bool slim = v.R - v.L < 360 * App.S; if (slim != f.Slim) { f.Slim = slim; f.L.LayoutTransform = slim ? new ScaleTransform(.84, .84) : Transform.Identity; } f.T.FontSize = UI.Size(slim ? 10 : 12); f.T.HorizontalAlignment = slim ? HorizontalAlignment.Left : HorizontalAlignment.Center; f.T.Margin = slim ? new Thickness(LeftW - 10, 0, 8, 0) : new Thickness(88, 0, 88, 0);
                if (f.Skin != null) { int sd = f.Skin.Side; f.Bg.CornerRadius = new CornerRadius(0); f.Bg.Background = new LinearGradientBrush(Icons.C(UI.Dark ? "#3A3B40" : "#F6F6F8"), Icons.C(UI.Dark ? "#2F3034" : "#E9E9EC"), 90); Put(f.Bar, w.L + sd, w.T + sd, w.R - w.L - 2 * sd, f.Skin.Row - sd); Show(f.Bar); if (order) Above(bar, h); return; }
                var p = new POINT(); ClientToScreen(h, ref p); int bottom = Math.Min(p.Y, w.T + CapH); if (bottom - v.T < 12) { Hide(f.Bar); return; }
                f.Bg.CornerRadius = new CornerRadius(rad, rad, 0, 0); f.Bg.Background = new LinearGradientBrush(Icons.C(UI.Dark ? "#3A3B40" : "#F6F6F8"), Icons.C(UI.Dark ? "#2F3034" : "#E9E9EC"), 90); Put(f.Bar, v.L, v.T, v.R - v.L, bottom - v.T); Show(f.Bar); if (order) Above(bar, h); return;
            }
            var br = new SolidColorBrush(f.C); br.Freeze(); int sh = (int)(StripH * App.S); RECT c = v;
            if (!Row)
            {
                if (z && w.T < System.Windows.Forms.Screen.FromHandle(h).WorkingArea.Top - 16) { Hide(f.Bar); Hide(f.Patch); return; } bool own = f.Sampled && Buttons(f, v, out c); if (!own) c = v; int tall = own ? c.B - c.T : (int)(30 * App.S);
                int edge = full ? 0 : 1; // the window keeps its own outline and round corner
                if (z) Hide(f.Bar);
                else if (f.Left && f.Sampled)
                {
                    int rh = f.RowH > 0 ? Math.Max(f.RowH, (int)(28 * App.S)) : tall, cw = Cover(f); if (order) Beside(f, v, rh); Brush lb = br; if (f.LS) { lb = new LinearGradientBrush(f.L1, f.L2, 90); lb.Freeze(); }
                    f.Bg.CornerRadius = new CornerRadius(full ? 0 : 7, 0, 0, 0); f.Bg.Background = lb; f.L.VerticalAlignment = VerticalAlignment.Center; f.L.Margin = new Thickness(8, 0, 0, 0); Put(f.Bar, v.L + edge, v.T + edge, cw - edge, rh - edge); Show(f.Bar); if (order) Above(bar, h);
                }
                else
                {
                    // Wait for the first look at the row, so a window is not moved for a title bar it turns out not to need.
                    if (!f.Sampled || f.Looks == 0 || f.Looks == 1 && f.Busy) { Hide(f.Bar); Hide(f.Patch); return; } if (order) Nudge(f, v, w);
                    f.High = v.T - sh < System.Windows.Forms.Screen.FromHandle(h).WorkingArea.Top; if (f.High) Hide(f.Bar); else Strip(f, v, br, order, 9);
                }
                if (own) { f.R.Visibility = Visibility.Collapsed; f.PatchBg.Background = br; f.PatchBg.CornerRadius = new CornerRadius(0, full ? 0 : 7, 0, 0); Put(f.Patch, c.L, c.T + edge, c.R - c.L - edge, tall - edge); Show(f.Patch); if (order) Above(Hw(f.Patch), h); } else Hide(f.Patch);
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
                if (order) Nudge(f, v, w); Strip(f, v, br, order, full ? 0 : 9);
            }
            if (f.Sampled && Buttons(f, v, out c)) { f.PatchBg.Background = br; f.PatchBg.CornerRadius = new CornerRadius(0, rad, 0, 0); Put(f.Patch, c.L, c.T, c.R - c.L, c.B - c.T); Show(f.Patch); if (order) Above(Hw(f.Patch), h); } else Hide(f.Patch);
        }
        static IntPtr Hw(Window w) { return new WindowInteropHelper(w).Handle; }
        static void Hide(Window w) { if (w != null && w.Visibility == Visibility.Visible) w.Hide(); }
        static void Show(Window w) { if (w.Visibility == Visibility.Visible) return; w.Show(); if (Top(Hw(w))) N.SetWindowPos(Hw(w), (IntPtr)(-2), 0, 0, 0, 0, 0x13); /* showing it lifts it over the Dock; Above finds the right place */ }
        static void Put(Window w, int x, int y, int cx, int cy) { RECT r; IntPtr h = Hw(w); N.GetWindowRect(h, out r); if (r.L == x && r.T == y && r.R - r.L == cx && r.B - r.T == cy) return; N.SetWindowPos(h, IntPtr.Zero, x, y, cx, cy, 0x14); }
        static bool Ours(IntPtr h) { uint p; N.GetWindowThreadProcessId(h, out p); return p == App.Pid; }
        static bool Top(IntPtr h) { return (N.GetWindowLong(h, -20) & 8) != 0; }
        static void Above(IntPtr mine, IntPtr h)
        {
            bool up = Top(mine);
            // Every click brings the window you work in to the front, over our bar, and its own title bar would flash. So the bar
            // of that window waits among the windows that stay on top: under all of them, but where a click cannot lift the app.
            if (h == N.GetForegroundWindow() && !Top(h))
            {
                if (up) return; IntPtr low = IntPtr.Zero; for (IntPtr p = N.GetWindow(h, 3); p != IntPtr.Zero && low == IntPtr.Zero; p = N.GetWindow(p, 3)) if (Top(p) && Ours(p) && N.IsWindowVisible(p)) low = p;
                N.SetWindowPos(mine, (IntPtr)(-1), 0, 0, 0, 0, 0x13); if (low == IntPtr.Zero) return; IntPtr under = N.GetWindow(low, 2);
                // Right under the lowest of ours. If that is the last one that stays on top, Windows would drop the bar to the ordinary windows, so it goes above it first and the two change places.
                if (under != IntPtr.Zero && Top(under)) { N.SetWindowPos(mine, low, 0, 0, 0, 0, 0x13); return; } IntPtr over = N.GetWindow(low, 3); if (over != IntPtr.Zero && over != mine) N.SetWindowPos(mine, over, 0, 0, 0, 0, 0x13); N.SetWindowPos(low, over == mine || over == IntPtr.Zero ? (IntPtr)(-1) : over, 0, 0, 0, 0, 0x13); return;
            }
            if (up && !Top(h)) N.SetWindowPos(mine, (IntPtr)(-2), 0, 0, 0, 0, 0x13);
            IntPtr prev = N.GetWindow(h, 3); if (prev == mine) return; IntPtr after = Top(h) && prev == IntPtr.Zero ? (IntPtr)(-1) : prev; /* after the last window that stays on top means first of the ordinary ones; asking for "first" is refused while another app is in front */ N.SetWindowPos(mine, after, 0, 0, 0, 0, 0x13); if (Top(mine) && !Top(h)) N.SetWindowPos(mine, (IntPtr)(-2), 0, 0, 0, 0, 0x13);
        }
        // Another window came to the front: change places at once, not at the next round.
        static void Front(IntPtr h)
        {
            foreach (var f in all.Values) { if (f.H == h) continue; foreach (var w in new[] { f.Bar, f.Patch }) if (w != null && w.IsVisible && Top(Hw(w)) && !Top(f.H)) Above(Hw(w), f.H); }
            F g; if (all.TryGetValue(h, out g)) Place(g, true);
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
                moved = true; var wa = System.Windows.Forms.Screen.FromPoint(new System.Drawing.Point(p.X, p.Y)).WorkingArea; int y = Math.Max(wa.Top + (f.Std || !Row && f.Left ? 0 : (int)(StripH * App.S)), r0.T + p.Y - s.Y); N.SetWindowPos(f.H, IntPtr.Zero, r0.L + p.X - s.X, y, 0, 0, 0x4015);
            };
            b.MouseLeftButtonUp += delegate { b.ReleaseMouseCapture(); }; b.LostMouseCapture += delegate { if (dragging == f) dragging = null; };
        }
    }
}
