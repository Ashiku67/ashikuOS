using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace AshikuOS
{
    class DockItem
    {
        public AppInfo App; public bool Sep, Fixed, Pinned, Recent; public IntPtr Min; public FrameworkElement El; public Ellipse Dot;
        public List<Win> Wins = new List<Win>(); public double X, Size, Grow = 1; public ImageSource Small; public bool Gone; public DateTime Bounce = DateTime.MinValue, Made = DateTime.Now;
    }

    class Dock
    {
        const double Gap = 8, Pad = 9, Bottom = 6, WinH = 230;
        public readonly Window W; readonly Canvas cv = new Canvas(); readonly Border shelf, tint, sheen, tip; readonly TextBlock tipText;
        public List<DockItem> Items = new List<DockItem>(); readonly DockItem launchpad, trash;
        string pos = "bottom"; bool hides; double slide, slideGoal, size0; System.Windows.Threading.DispatcherTimer edge; ImageSource glass; Rect glassAt; DockItem sizing;
        bool Hz { get { return pos == "bottom"; } }
        double ML { get { return Hz ? UI.PW : UI.PH - MenuBar.H; } }
        double Main(Point p) { return Hz ? p.X : p.Y; }
        double Cross(Point p) { return Hz ? WinH - p.Y : pos == "left" ? p.X : WinH - p.X; }
        public bool Hides { get { return hides; } }
        public uint Edge { get { return pos == "left" ? 0u : pos == "right" ? 2u : 3u; } }
        double baseSize = 54, max = 92, mag, mx; bool over, run; DockItem hover, drag, press; Point pressAt; bool menuOpen;
        public double Reserved { get { return baseSize + 22 + Bottom + 4; } }

        public Dock()
        {
            W = UI.Bare(); W.ShowActivated = false; W.Content = cv; W.UseLayoutRounding = false;
            shelf = new Border { CornerRadius = new CornerRadius(20), Effect = new DropShadowEffect { BlurRadius = 16, ShadowDepth = 3, Direction = 270, Opacity = .28 } };
            tint = new Border { CornerRadius = new CornerRadius(20), }; sheen = new Border { CornerRadius = new CornerRadius(20), BorderThickness = new Thickness(1), IsHitTestVisible = false }; cv.Children.Add(shelf); cv.Children.Add(tint); cv.Children.Add(sheen);
            tipText = UI.T("", 13, UI.Text); tip = new Border { CornerRadius = new CornerRadius(7), Padding = new Thickness(11, 4, 11, 5), Child = tipText, Visibility = Visibility.Hidden, IsHitTestVisible = false, BorderThickness = new Thickness(1), Effect = new DropShadowEffect { BlurRadius = 9, ShadowDepth = 2, Opacity = .25 } };
            cv.Children.Add(tip); Panel.SetZIndex(tip, 9);
            launchpad = new DockItem { Fixed = true, App = new AppInfo { Id = "launchpad", Name = "Launchpad", Special = true, OnLaunch = delegate { AshikuOS.App.Launchpad(); } } };
            trash = new DockItem { Fixed = true, App = new AppInfo { Id = "trash", Name = "Trash", Special = true, OnLaunch = delegate { Process.Start("explorer.exe", "shell:RecycleBinFolder"); } } };
            cv.MouseMove += delegate(object s, MouseEventArgs e) { Move(e.GetPosition(cv)); };
            cv.MouseLeave += delegate { if (drag == null && sizing == null) { over = false; Start(); } };
            cv.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { press = hover; pressAt = e.GetPosition(cv); size0 = Conf.Num("size", 54); sizing = hover != null && hover.Sep ? hover : null; cv.CaptureMouse(); };
            cv.MouseLeftButtonUp += Up; cv.LostMouseCapture += delegate { press = null; drag = null; sizing = null; };
            cv.MouseRightButtonUp += delegate { if (hover != null && !hover.Sep) Menu(hover); else DockMenu(); };
            N.NoActivate(W); Configure(); Restyle();
        }

        public void Restyle()
        {
            tint.Background = UI.DockTint; sheen.Background = UI.Sheen; sheen.BorderBrush = UI.Rim;
            tip.Background = UI.B(UI.Dark ? "#F02C2D33" : "#F5F7F7F9"); tip.BorderBrush = UI.Line; tipText.Foreground = UI.Text; tipText.FontFamily = UI.Font; tipText.FontSize = UI.Size(13);
            glass = UI.WallBlur; glassAt = new Rect(0, 0, UI.PW, UI.PH); shelf.Background = new ImageBrush(glass) { Stretch = Stretch.Fill };
            foreach (var i in Items) { if (i.Dot != null) i.Dot.Fill = UI.B(UI.Dark ? "#E6FFFFFF" : "#CC1D1D1F"); if (i.Sep) ((Rectangle)i.El).Fill = UI.B(UI.Dark ? "#50FFFFFF" : "#40000000"); }
            Start();
        }

        void Build(DockItem i)
        {
            if (i.Sep) i.El = new Rectangle { Fill = UI.B(UI.Dark ? "#50FFFFFF" : "#40000000") };
            else
            {
                if (i.Min == IntPtr.Zero) Apps.Icon(i.App, true);
                var im = new Image { Source = i.App.Icon, Stretch = Stretch.Uniform }; RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality); i.El = im;
                i.Dot = new Ellipse { Width = 4, Height = 4, Fill = UI.B(UI.Dark ? "#E6FFFFFF" : "#CC1D1D1F"), Visibility = Visibility.Hidden, IsHitTestVisible = false }; cv.Children.Add(i.Dot);
            }
            cv.Children.Add(i.El);
        }

        public void LoadPins()
        {
            var ids = Conf.Dock();
            if (ids == null)
            {
                ids = new List<string>();
                foreach (string n in new[] { "Google Chrome", "Microsoft Edge", "Firefox", "Outlook", "Mail", "Calendar", "Photos", "WhatsApp", "Claude", "Visual Studio Code", "Terminal", "Notepad", "Calculator", "Microsoft Store", "Settings" })
                { var a = Apps.All.Where(x => string.Equals(x.Name, n, StringComparison.OrdinalIgnoreCase)).OrderBy(x => x.Id.Contains("!") ? 0 : 1).FirstOrDefault(); if (a != null) ids.Add(a.Id); }
            }
            foreach (var i in Items) { cv.Children.Remove(i.El); if (i.Dot != null) cv.Children.Remove(i.Dot); }
            Items.Clear(); Items.Add(new DockItem { App = Apps.Finder, Fixed = true }); Items.Add(launchpad);
            foreach (string id in ids) { var a = Apps.ById(id); if (a != null && !Items.Any(z => z.App == a)) Items.Add(new DockItem { App = a, Pinned = true }); }
            Items.Add(new DockItem { Sep = true, Fixed = true }); Items.Add(trash); foreach (var i in Items) Build(i); Fit(); Start();
        }
        void Save() { Conf.SaveDock(Items.Where(i => i.Pinned).Select(i => i.App.Id)); }
        void Fit()
        {
            double n = Items.Count(i => !i.Sep && !i.Gone); baseSize = Math.Min(Conf.Num("size", 54), (ML * .94 - 2 * Pad - 14) / Math.Max(1, n) - Gap); max = Conf.Get("magnify", "1") == "1" ? Math.Min(WinH - 80, Math.Max(baseSize, baseSize * Conf.Num("magsize", 1.7))) : baseSize;
        }

        public void Configure()
        {
            pos = Conf.Get("pos", "bottom"); hides = Conf.Get("autohide", "0") == "1"; W.Width = Hz ? UI.PW : WinH; W.Height = Hz ? WinH : ML; UI.Place(W, pos == "right" ? UI.PW - WinH : 0, Hz ? UI.PH - WinH : MenuBar.H);
            if (!hides) { slideGoal = 0; if (glass != UI.WallBlur) { glass = UI.WallBlur; glassAt = new Rect(0, 0, UI.PW, UI.PH); shelf.Background = new ImageBrush(glass) { Stretch = Stretch.Fill }; } }
            if (hides && edge == null) { edge = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(60) }; edge.Tick += delegate { EdgeCheck(); }; edge.Start(); } else if (!hides && edge != null) { edge.Stop(); edge = null; }
            if (Conf.Get("recents", "1") != "1") foreach (var i in Items) i.Recent = false;
            Fit(); Start();
        }

        // Auto-hide: slide in when the pointer touches the edge, slide away once it leaves.
        void EdgeCheck()
        {
            POINT c; N.GetCursorPos(out c); var p = new Point(c.X / AshikuOS.App.S, c.Y / AshikuOS.App.S); bool inScreen = p.X >= 0 && p.X < UI.PW && p.Y >= 0 && p.Y < UI.PH; double dist = !inScreen ? 9999 : Hz ? UI.PH - p.Y : pos == "left" ? p.X : UI.PW - p.X;
            bool want = slideGoal > .5 ? dist <= 1.5 : dist < baseSize + 34 || over || menuOpen || drag != null; double goal = want ? 0 : 1; if (goal == slideGoal) return;
            if (want && slide > .95) { var r = new Rect(((Point)W.Tag).X, ((Point)W.Tag).Y, W.Width, W.Height); var b = UI.LiveGlass(r.X, r.Y, r.Width, r.Height) as ImageBrush; if (b != null) { glass = b.ImageSource; glassAt = b.ViewboxUnits == BrushMappingMode.RelativeToBoundingBox && b.Viewbox.Width < 1 ? new Rect(0, 0, UI.PW, UI.PH) : r; shelf.Background = new ImageBrush(glass) { Stretch = Stretch.Fill }; } }
            slideGoal = goal; Start();
        }
        public void Redraw(AppInfo a) { foreach (var i in Items) if (i.App == a && i.El is Image) { i.Small = null; ((Image)i.El).Source = a.Icon; quick = false; } Start(); }

        public bool Horizontal { get { return Hz; } }
        // The place in the Dock where a minimised window goes: a small picture of it next to the Trash.
        public Point Slot(IntPtr h, Genie.Snap s)
        {
            var i = Items.FirstOrDefault(z => z.Min == h && !z.Gone);
            if (i == null)
            {
                var a = Apps.Of(h); if (a != null && a.Icon == null) Apps.Icon(a); var pic = Icons.Draw(delegate(DrawingContext d) { double k = Math.Min(116.0 / s.B.PixelWidth, 92.0 / s.B.PixelHeight), w = s.B.PixelWidth * k, t = s.B.PixelHeight * k; var r = new Rect(64 - w / 2, 62 - t / 2, w, t); d.PushClip(new RectangleGeometry(r, 5, 5)); d.DrawImage(s.B, r); d.Pop(); d.DrawRoundedRectangle(null, new Pen(UI.B("#40000000"), 1), r, 5, 5); if (a != null && a.Icon != null) d.DrawImage(a.Icon, new Rect(80, 78, 46, 46)); }, 192);
                i = new DockItem { Min = h, Grow = 0, App = new AppInfo { Id = "min:" + h, Name = N.Text(h), Icon = pic, Special = true } }; Items.Insert(Items.Count - 1, i); Build(i); Fit(); Start();
            }
            Func<DockItem, double> fw = z => z.Gone ? 0 : z.Sep ? 14 : baseSize + Gap; double x = (ML - Items.Sum(fw)) / 2; foreach (var z in Items) { if (z == i) break; x += fw(z); } return new Point(x + fw(i) / 2, UI.PH - Bottom - baseSize * .6);
        }

        void DockMenu()
        {
            Action<string, string> set = (k, v) => { Conf.Set(k, v); AshikuOS.App.DockChanged(); }; bool mg = Conf.Get("magnify", "1") == "1"; var m = new List<MItem> { new MItem(hides ? "Turn Hiding Off" : "Turn Hiding On", "", delegate { set("autohide", hides ? "0" : "1"); }), new MItem(mg ? "Turn Magnification Off" : "Turn Magnification On", "", delegate { set("magnify", mg ? "0" : "1"); }), MItem.S };
            foreach (string s in new[] { "left", "bottom", "right" }) { string q = s; m.Add(new MItem("Position on " + char.ToUpper(s[0]) + s.Substring(1), "", delegate { set("pos", q); }) { Check = pos == s }); }
            m.Add(MItem.S); m.Add(new MItem("Dock Settings…", "", delegate { SettingsWin.Open(); })); Popup(m, mx, baseSize);
        }
        void Popup(List<MItem> m, double at, double sz)
        {
            menuOpen = true; tip.Visibility = Visibility.Hidden; var p = Pop.Menu(m); p.Closed = delegate { menuOpen = false; over = cv.IsMouseOver; Start(); }; double off = Bottom + 22 + Math.Max(sz, baseSize) + 4;
            if (Hz) p.ShowAt(at, UI.PH - off, true, true); else if (pos == "left") p.ShowAt(off, at + MenuBar.H - 20); else p.ShowAt(UI.PW - off, at + MenuBar.H - 20, false, false, true);
        }

        public void Update(List<Win> wins)
        {
            if (Items.Count == 0 || drag != null) return;
            bool ch = false; foreach (var i in Items) i.Wins.Clear();
            foreach (var i in Items.Where(z => !z.Gone && z.Min != IntPtr.Zero && (!N.IsIconic(z.Min) || !Genie.Snaps.ContainsKey(z.Min)) && (DateTime.Now - z.Made).TotalSeconds > 1.5).ToList()) { i.Gone = true; ch = true; }
            foreach (var w in wins)
            {
                var it = Items.FirstOrDefault(i => i.App == w.App);
                if (it == null) { it = new DockItem { App = w.App, Grow = 0 }; Items.Insert(Items.FindIndex(i => i.Sep), it); Build(it); ch = true; }
                if (it.Gone) { it.Gone = false; ch = true; } it.Wins.Add(w);
            }
            if (Conf.Get("recents", "1") == "1") { foreach (var i in Items) if (!i.Fixed && i.Wins.Count > 0) i.Recent = !i.Pinned && !i.App.Id.StartsWith("hwnd:"); var rc = Items.Where(i => i.Recent && i.Wins.Count == 0).ToList(); for (int k = 0; k < rc.Count - 3; k++) rc[k].Recent = false; }
            foreach (var i in Items.Where(i => !i.Gone && i.Min == IntPtr.Zero && !i.Fixed && !i.Pinned && !i.Recent && i.Wins.Count == 0).ToList()) { i.Gone = true; ch = true; }
            foreach (var i in Items) if (i.Dot != null) { i.Dot.Visibility = i.Wins.Count > 0 && Conf.Get("dots", "1") == "1" ? Visibility.Visible : Visibility.Hidden; if (i.Wins.Count > 0 && (DateTime.Now - i.Bounce).TotalSeconds > .7) i.Bounce = DateTime.MinValue; }
            if (ch) { Fit(); Start(); }
        }

        double SlotW(DockItem i) { return i.Sep ? 14 : (baseSize + Gap) * i.Grow; }
        void Move(Point p)
        {
            over = true; mx = Main(p); if (sizing != null) { Conf.Set("size", Conf.S(Math.Max(32, Math.Min(80, size0 + Cross(p) - Cross(pressAt))))); AshikuOS.App.DockChanged(); return; }
            if (press != null && drag == null && press.Pinned && (p - pressAt).Length > 8) drag = press;
            if (drag != null)
            {
                double x = (ML - Items.Sum(i => SlotW(i))) / 2; int from = Items.IndexOf(drag), to = from;
                for (int k = 0; k < Items.Count; k++) { double w = SlotW(Items[k]); if (mx >= x && mx < x + w && Items[k].Pinned) to = k; x += w; }
                if (to != from) { Items.RemoveAt(from); Items.Insert(to, drag); }
                drag.El.Opacity = Cross(p) > 150 ? .35 : 1;
            }
            Start();
        }
        void Up(object s, MouseButtonEventArgs e)
        {
            var d = drag; var p = press; var q = e.GetPosition(cv); drag = null; press = null; cv.ReleaseMouseCapture();
            if (d != null) { d.El.Opacity = 1; if (Cross(q) > 150) { d.Pinned = false; d.Recent = false; } Save(); AshikuOS.App.Tick(); Start(); return; }
            if (p != null && p == hover && !p.Sep) Open(p);
        }

        void Open(DockItem i)
        {
            Pop.CloseAll(); if (i.Min != IntPtr.Zero) { Genie.Restore(i.Min); return; }
            if (i.Wins.Count > 0) { var w = i.Wins.FirstOrDefault(z => !N.IsIconic(z.H)) ?? i.Wins[0]; if (N.IsIconic(w.H)) Genie.Restore(w.H); else N.Activate(w.H); return; }
            if (i != launchpad && Conf.Get("bounce", "1") == "1") { i.Bounce = DateTime.Now; Start(); }
            i.App.Launch();
        }

        void Menu(DockItem i)
        {
            var m = new List<MItem>(); var a = i.App; if (i.Min != IntPtr.Zero) { var q = i.Min; Popup(new List<MItem> { new MItem("Open", "", delegate { Genie.Restore(q); }), new MItem("Close", "", delegate { N.PostMessage(q, 0x10, IntPtr.Zero, IntPtr.Zero); }) }, i.X + i.Size / 2, i.Size); return; }
            if (i == trash) { m.Add(new MItem("Open", "", a.Launch)); m.Add(MItem.S); m.Add(new MItem("Empty Trash…", "", delegate { N.SHEmptyRecycleBin(IntPtr.Zero, null, 0); })); }
            else if (i == launchpad) m.Add(new MItem("Open", "", a.Launch));
            else
            {
                foreach (var w in i.Wins.Take(12)) { var h = w.H; m.Add(new MItem(w.Title, "", delegate { N.Activate(h); })); }
                if (i.Wins.Count > 0) m.Add(MItem.S);
                m.Add(new MItem(i.Wins.Count > 0 ? "New Window" : "Open", "", delegate { if (Conf.Get("bounce", "1") == "1") i.Bounce = DateTime.Now; Start(); a.Launch(); }));
                if (!i.Fixed && !a.Id.StartsWith("hwnd:")) m.Add(new MItem("Keep in Dock", "", delegate
                {
                    if (i.Pinned) { i.Pinned = false; i.Recent = false; } else { i.Pinned = true; }
                    Save(); AshikuOS.App.Tick();
                }) { Check = i.Pinned });
                if (i.Wins.Count > 0)
                {
                    var hs = i.Wins.Select(w => w.H).ToList(); m.Add(MItem.S);
                    m.Add(new MItem("Hide", "", delegate { foreach (var h in hs) if (hs.Count == 1) Genie.Minimize(h); else N.ShowWindowAsync(h, 6); }));
                    m.Add(new MItem("Quit", "", delegate { foreach (var h in hs) N.PostMessage(h, 0x10, IntPtr.Zero, IntPtr.Zero); }));
                }
            }
            m.Add(MItem.S); m.Add(new MItem("Change Icon…", "", delegate { if (IconSet.Choose(a.Name)) { a.Icon = null; Apps.Icon(a, true); Redraw(a); } }));
            if (IconSet.HasCustom(a.Name)) m.Add(new MItem("Reset Icon", "", delegate { IconSet.Reset(a.Name); a.Icon = null; Apps.Icon(a, true); Redraw(a); }));
            Popup(m, i.X + i.Size / 2, i.Size);
        }

        public void Pin(AppInfo a)
        {
            var i = Items.FirstOrDefault(z => z.App == a);
            if (i == null) { i = new DockItem { App = a, Grow = 0 }; Items.Insert(Items.FindIndex(z => z.Sep), i); Build(i); }
            i.Gone = false; if (!i.Fixed) i.Pinned = true; Save(); Fit(); Start();
        }
        public void Unpin(AppInfo a) { var i = Items.FirstOrDefault(z => z.App == a); if (i != null) { i.Pinned = false; i.Recent = false; Save(); AshikuOS.App.Tick(); } }
        public bool IsPinned(AppInfo a) { return Items.Any(z => z.App == a && (z.Pinned || z.Fixed)); }

        bool quick; readonly Stopwatch clock = new Stopwatch(); public static bool TrashFull;
        public void SetTrash(bool full) { if (full == TrashFull) return; TrashFull = full; trash.App.Icon = null; Apps.Icon(trash.App, true); Redraw(trash.App); }
        public void Sweep(double t) { if (t < 0) { over = false; Start(); return; } over = true; double w = Items.Sum(i => SlotW(i)); mx = (ML - w) / 2 + w * (.5 - .5 * Math.Cos(t * Math.PI * 4)); Start(); }
        void Start() { if (!run) { run = true; CompositionTarget.Rendering += Frame; } }
        public void Glance(double u) { over = u >= 0; mag = over ? 1 : 0; double w = Items.Sum(i => SlotW(i)); mx = (ML - w) / 2 + w * u; Frame(null, null); }
        public void Simulate(int index) { over = true; mag = 1; double x = (ML - Items.Sum(i => SlotW(i))) / 2; for (int k = 0; k < index; k++) x += SlotW(Items[k]); mx = x + baseSize / 2 + 4; Frame(null, null); }

        void Frame(object s, EventArgs e)
        {
            double dt = clock.IsRunning ? Math.Min(.05, clock.Elapsed.TotalSeconds) : .016; clock.Restart(); double goal = over || menuOpen ? 1 : 0; mag += (goal - mag) * (1 - Math.Exp(-dt * 17)); bool grew = false;
            foreach (var i in Items.ToList()) { double g = i.Gone ? 0 : 1; if (i.Grow == g) continue; i.Grow += (g - i.Grow) * (1 - Math.Exp(-dt * 12)); grew = true; if (Math.Abs(g - i.Grow) < .01) i.Grow = g; if (i.Gone && i.Grow == 0) { Items.Remove(i); cv.Children.Remove(i.El); cv.Children.Remove(i.Dot); if (hover == i) hover = null; } }
            bool busy = Math.Abs(goal - mag) > .003; if (!busy) mag = goal; if (grew) busy = true; slide += (slideGoal - slide) * .2; if (Math.Abs(slideGoal - slide) > .003) busy = true; else slide = slideGoal; double away = slide * (baseSize + 22 + Bottom + 14);
            // While things move, draw from a half-size copy with the fast filter; settle on the sharp one at rest.
            bool q = s != null && (busy || over); if (q != quick) { quick = q; foreach (var i in Items) { var im = i.El as Image; if (im == null) continue; if (q && i.Small == null) { var src = i.App.Icon; i.Small = Icons.Draw(delegate(DrawingContext d) { d.DrawImage(src, new Rect(0, 0, 128, 128)); }, 128); } im.Source = q ? i.Small : i.App.Icon; RenderOptions.SetBitmapScalingMode(im, q ? BitmapScalingMode.Linear : BitmapScalingMode.HighQuality); } }
            double total = Items.Sum(i => SlotW(i)), left = (ML - total) / 2, R = baseSize * 2.6, m = Math.Max(left, Math.Min(left + total, mx));
            double x = left, y = left, mapped = m; hover = null; var sizes = new double[Items.Count]; var at = new double[Items.Count];
            for (int k = 0; k < Items.Count; k++)
            {
                var i = Items[k]; double w = SlotW(i), d = Math.Abs(m - (x + w / 2)), f = d < R ? Math.Pow(Math.Cos(d / R * Math.PI / 2), 2) : 0;
                double sz = i.Sep ? 0 : baseSize + (max - baseSize) * mag * f, nw = i.Sep ? 14 : (sz + Gap) * i.Grow; sz *= i.Grow; sizes[k] = sz; at[k] = y;
                if (m >= x && m <= x + w) { mapped = y + (m - x) / w * nw; if (over) hover = i; }
                x += w; y += nw;
            }
            double shift = m - mapped, L = left + shift, Rr = y + shift, H = baseSize + 22;
            for (int k = 0; k < Items.Count; k++)
            {
                var i = Items[k]; double px = at[k] + shift;
                if (i.Sep) { Put(i.El, Math.Round(px + 7), Bottom + 11 - away, 1, H - 22); continue; }
                double up = 0; if (i.Bounce != DateTime.MinValue) { double t = (DateTime.Now - i.Bounce).TotalSeconds; if (t > 5) i.Bounce = DateTime.MinValue; else { up = Math.Abs(Math.Sin(t * Math.PI / .62)) * 26; busy = true; } }
                i.Size = sizes[k]; i.X = px + Gap / 2; Put(i.El, i.X, Bottom + 12 + up - away, i.Size, i.Size); Put(i.Dot, i.X + i.Size / 2 - 2, Bottom + 4 - away, 4, 4);
            }
            L -= Pad; Rr += Pad; foreach (var b in new[] { shelf, tint, sheen }) { b.CornerRadius = new CornerRadius(H * .3); Put(b, L, Bottom - away, Math.Max(1, Rr - L), H); }
            var o = (Point)W.Tag; ((ImageBrush)shelf.Background).Viewbox = new Rect((o.X + Canvas.GetLeft(shelf) - glassAt.X) / glassAt.Width, (o.Y + Canvas.GetTop(shelf) - glassAt.Y) / glassAt.Height, shelf.Width / glassAt.Width, shelf.Height / glassAt.Height);
            if (hover != null && !hover.Sep && !menuOpen && mag > .3 && slide < .3)
            {
                tipText.Text = hover.App.Name; tip.Visibility = Visibility.Visible; tip.Measure(new Size(900, 90)); double tw = tip.DesiredSize.Width, th = tip.DesiredSize.Height, mid = hover.X + hover.Size / 2, far = Bottom + 12 + hover.Size + 10; Canvas.SetLeft(tip, Hz ? mid - tw / 2 : pos == "left" ? far : WinH - far - tw); Canvas.SetTop(tip, Hz ? WinH - far - th : mid - th / 2);
            }
            else tip.Visibility = Visibility.Hidden;
            if (!busy && s != null) { run = false; clock.Reset(); CompositionTarget.Rendering -= Frame; }
        }
        // Positions something by distance along the Dock and distance from the screen edge, whichever side the Dock is on.
        void Put(FrameworkElement e, double along, double fromEdge, double len, double deep)
        {
            e.Width = Hz ? len : deep; e.Height = Hz ? deep : len; Canvas.SetLeft(e, Hz ? along : pos == "left" ? fromEdge : WinH - fromEdge - deep); Canvas.SetTop(e, Hz ? WinH - fromEdge - deep : along);
        }
        public void Stop() { if (edge != null) edge.Stop(); CompositionTarget.Rendering -= Frame; W.Close(); }
    }
}
