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
        public AppInfo App; public string Folder; public bool Sep, Fixed, Pinned, Recent; public IntPtr Min; public FrameworkElement El; public Ellipse Dot; public Border Badge; public int Count;
        public List<Win> Wins = new List<Win>(); public double X, Size, Grow = 1; public ImageSource Small; public bool Gone; public DateTime Bounce = DateTime.MinValue, Made = DateTime.Now;
    }

    class Dock
    {
        const double Gap = 8, Pad = 9, Bottom = 6, WinH = 230;
        public readonly Window W; readonly Canvas cv = new Canvas(); readonly Border shelf, tint, sheen, tip; readonly TextBlock tipText;
        public List<DockItem> Items = new List<DockItem>(); readonly DockItem launchpad, trash, sepA = new DockItem { Sep = true, Fixed = true, Grow = 0, Gone = true }, sepB = new DockItem { Sep = true, Fixed = true }; bool leaving, fresh; readonly List<string> lost = new List<string>();
        string pos = "bottom"; Rect A; System.Windows.Forms.Screen scr; bool hides; double slide, slideGoal, size0; System.Windows.Threading.DispatcherTimer edge; ImageSource glass; Rect glassAt; DockItem sizing;
        bool Hz { get { return pos == "bottom"; } }
        double ML { get { return Hz ? A.Width : A.Height - MenuBar.H; } }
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
            // Files dropped on the Trash go there; an app or a folder dropped anywhere else in the Dock stays in it.
            Func<DragEventArgs, bool> bin = e => { var p = e.GetPosition(trash.El); return trash.El != null && p.X >= -4 && p.Y >= -4 && p.X <= trash.El.ActualWidth + 4 && p.Y <= trash.El.ActualHeight + 4 && Carry.Files(e) != null && (e.AllowedEffects & DragDropEffects.Move) != 0; };
            DragEventHandler on = delegate(object s, DragEventArgs e) { e.Handled = true; bool b = bin(e), keep = !b && Keeps(Carry.Files(e)); e.Effects = b ? DragDropEffects.Move : keep ? e.AllowedEffects & DragDropEffects.Copy : DragDropEffects.None; Carry.Light(b ? trash.El : null); }; W.AllowDrop = true; W.DragEnter += on; W.DragOver += on; W.DragLeave += delegate { Carry.Light(null); };
            W.Drop += delegate(object s, DragEventArgs e) { e.Handled = true; Carry.Light(null); var l = Carry.Files(e); if (bin(e)) FileOps.Trash(l); else if (Keeps(l)) Keep(l); e.Effects = DragDropEffects.None; };
            N.NoActivate(W); Configure(); Restyle();
        }

        public void Restyle()
        {
            tint.Background = UI.DockTint; sheen.Background = UI.Sheen; sheen.BorderBrush = UI.Rim;
            tip.Background = UI.B(UI.Dark ? "#F02C2D33" : "#F5F7F7F9"); tip.BorderBrush = UI.Line; tipText.Foreground = UI.Text; tipText.FontFamily = UI.Font; tipText.FontSize = UI.Size(13);
            glass = UI.On(scr).Blur; glassAt = A; shelf.Background = new ImageBrush(glass) { Stretch = Stretch.Fill };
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
                i.Badge = new Border { Background = UI.B("#FF3B30"), IsHitTestVisible = false, Visibility = Visibility.Collapsed, Child = new TextBlock { Foreground = Brushes.White, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } }; Panel.SetZIndex(i.Badge, 5); cv.Children.Add(i.Badge);
            }
            cv.Children.Add(i.El);
        }

        public void LoadPins() { LoadPins(Conf.Dock()); }
        void LoadPins(List<string> ids)
        {
            lost.Clear();
            if (ids == null)
            {
                ids = new List<string>();
                foreach (string n in new[] { "Google Chrome", "Microsoft Edge", "Firefox", "Outlook", "Mail", "Calendar", "Photos", "WhatsApp", "Claude", "Visual Studio Code", "Terminal", "Notepad", "Calculator", "Microsoft Store", "Settings" })
                { var a = Apps.All.Where(x => string.Equals(x.Name, n, StringComparison.OrdinalIgnoreCase)).OrderBy(x => x.Id.Contains("!") ? 0 : 1).FirstOrDefault(); if (a != null) ids.Add(a.Id); }
            }
            foreach (var i in Items) { if (i.El != null) cv.Children.Remove(i.El); if (i.Dot != null) cv.Children.Remove(i.Dot); if (i.Badge != null) cv.Children.Remove(i.Badge); }
            Items.Clear(); Items.Add(new DockItem { App = Apps.Finder, Fixed = true }); Items.Add(launchpad);
            foreach (string id in ids) { var a = Apps.ById(id) ?? Apps.ById(Mended(id)); if (a == null) lost.Add(id); else if (!Items.Any(z => z.App == a)) Items.Add(new DockItem { App = a, Pinned = true }); }
            sepA.Grow = 0; sepA.Gone = true; Items.Add(sepA); Items.Add(sepB); foreach (string f in Folders) Items.Add(Stack(f)); Items.Add(trash); foreach (var i in Items) Build(i); Fit(); Start();
        }
        public FrameworkElement TrashEl { get { return trash.El; } }
        // What is to be written down. An app that cannot be found just now, say in the middle of an update, keeps its place on the list.
        List<string> Kept { get { return Items.Where(i => i.Pinned).Select(i => i.App.Id).Concat(lost).ToList(); } }
        void Save() { Conf.SaveDock(Kept); }
        // Called when the list of apps has been read anew.
        public void Again() { if (lost.Count > 0 && drag == null && lost.Any(z => Apps.ById(z) != null || Mended(z) != z)) { LoadPins(Kept); Save(); AshikuOS.App.Tick(); } }
        // Some programs move to a folder with a new version number when they update. Then the same program next to it is meant.
        public static string Mended(string id)
        {
            if (!id.StartsWith("path:")) return id; string f = id.Substring(5); try { if (System.IO.File.Exists(f)) return id; string n = System.IO.Path.GetFileName(f), up = System.IO.Path.GetDirectoryName(System.IO.Path.GetDirectoryName(f)); if (string.IsNullOrEmpty(up) || !System.IO.Directory.Exists(up)) return id; var z = System.IO.Directory.GetDirectories(up).Select(d => System.IO.Path.Combine(d, n)).Where(System.IO.File.Exists).OrderByDescending(System.IO.File.GetLastWriteTimeUtc).FirstOrDefault(); return z == null ? id : "path:" + z; } catch (Exception) { return id; }
        }

        // Three parts, as on a Mac: what you keep here, what is open or was just used, and folders with the Trash.
        int Part(DockItem i) { return i == sepA ? 1 : i == sepB ? 3 : i == trash ? 6 : i.Folder != null ? 4 : i.Min != IntPtr.Zero ? 5 : i.Fixed || i.Pinned ? 0 : 2; }
        bool Order()
        {
            bool ch = false, some = Items.Any(i => !i.Gone && Part(i) == 2); if (sepA.Gone == some) { sepA.Gone = !some; ch = true; } var l = Items.OrderBy(i => Part(i)).ToList(); if (!l.SequenceEqual(Items)) { Items.Clear(); Items.AddRange(l); ch = true; } return ch;
        }
        static bool Locked { get { return Conf.Get("docklock", "0") == "1"; } }

        static List<string> Folders { get { return Conf.Get("dockfolders", FinderWin.Places[3].Path).Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries).Where(System.IO.Directory.Exists).ToList(); } }
        void SaveFolders() { Conf.Set("dockfolders", string.Join("|", Items.Where(i => i.Folder != null).Select(i => i.Folder))); }
        static DockItem Stack(string f) { string n = System.IO.Path.GetFileName(f.TrimEnd('\\')); return new DockItem { Folder = f, App = new AppInfo { Id = "folder:" + f, Name = n == "" ? f : n, Special = true, Big = true, Icon = FileIcons.Folder(FileIcons.GlyphFor(f)), OnLaunch = delegate { FinderWin.Open(f); } } }; }
        static AppInfo AppOf(string f)
        {
            string e = System.IO.Path.GetExtension(f).ToLowerInvariant(), n = System.IO.Path.GetFileNameWithoutExtension(f); if (e == ".exe") return Apps.All.FirstOrDefault(x => string.Equals(x.Target, f, StringComparison.OrdinalIgnoreCase)) ?? Apps.ById("path:" + f); if (e != ".lnk") return null; var a = Apps.All.FirstOrDefault(x => string.Equals(x.Name, n, StringComparison.OrdinalIgnoreCase)); if (a != null) return a;
            try { dynamic sh = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")); string t = sh.CreateShortcut(f).TargetPath; return t.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && System.IO.File.Exists(t) ? AppOf(t) : null; } catch (Exception) { return null; }
        }
        static bool Keeps(string[] l) { return l != null && l.Length > 0 && l.All(f => f.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase) || System.IO.Directory.Exists(f)); }
        void Keep(string[] l)
        {
            foreach (string f in l) { if (System.IO.Directory.Exists(f)) { if (Items.Any(z => string.Equals(z.Folder, f, StringComparison.OrdinalIgnoreCase))) continue; var i = Stack(f); i.Grow = 0; Items.Add(i); Build(i); Order(); SaveFolders(); } else { var a = AppOf(f); if (a != null) Pin(a); } } Fit(); Start();
        }
        void Fit()
        {
            double n = Items.Count(i => !i.Sep && !i.Gone); baseSize = Math.Min(Conf.Num("size", 54), (ML * .94 - 2 * Pad - 14) / Math.Max(1, n) - Gap); max = Conf.Get("magnify", "1") == "1" ? Math.Min(WinH - 80, Math.Max(baseSize, baseSize * Conf.Num("magsize", 1.7))) : baseSize;
        }

        public void Configure()
        {
            scr = Displays.Dock; bool other = A != Displays.Area(scr); A = Displays.Area(scr); pos = Conf.Get("pos", "bottom"); hides = Conf.Get("autohide", "0") == "1"; W.Width = Hz ? A.Width : WinH; W.Height = Hz ? WinH : ML; UI.Place(W, A.X + (pos == "right" ? A.Width - WinH : 0), A.Y + (Hz ? A.Height - WinH : MenuBar.H));
            if (other && hides) { glass = UI.On(scr).Blur; glassAt = A; shelf.Background = new ImageBrush(glass) { Stretch = Stretch.Fill }; }
            if (!hides) { slideGoal = 0; if (glass != UI.On(scr).Blur || glassAt != A) { glass = UI.On(scr).Blur; glassAt = A; shelf.Background = new ImageBrush(glass) { Stretch = Stretch.Fill }; } }
            if (hides && edge == null) { edge = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(60) }; edge.Tick += delegate { EdgeCheck(); }; edge.Start(); } else if (!hides && edge != null) { edge.Stop(); edge = null; }
            if (Conf.Get("recents", "1") != "1") foreach (var i in Items) i.Recent = false;
            Fit(); Start();
        }

        // Auto-hide: slide in when the pointer touches the edge, slide away once it leaves.
        void EdgeCheck()
        {
            POINT c; N.GetCursorPos(out c); var p = new Point(c.X / AshikuOS.App.S, c.Y / AshikuOS.App.S); bool inScreen = p.X >= A.X && p.X < A.Right && p.Y >= A.Y && p.Y < A.Bottom; double dist = !inScreen ? 9999 : Hz ? A.Bottom - p.Y : pos == "left" ? p.X - A.X : A.Right - p.X;
            bool want = slideGoal > .5 ? dist <= 1.5 : dist < baseSize + 34 || over || menuOpen || drag != null; double goal = want ? 0 : 1; if (goal == slideGoal) return;
            if (want && slide > .95) { var r = new Rect(((Point)W.Tag).X, ((Point)W.Tag).Y, W.Width, W.Height); var b = UI.LiveGlass(r.X, r.Y, r.Width, r.Height) as ImageBrush; if (b != null) { glass = b.ImageSource; glassAt = b.ViewboxUnits == BrushMappingMode.RelativeToBoundingBox && b.Viewbox.Width < 1 ? A : r; shelf.Background = new ImageBrush(glass) { Stretch = Stretch.Fill }; } }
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
                i = new DockItem { Min = h, Grow = 0, App = new AppInfo { Id = "min:" + h, Name = N.Text(h), Icon = pic, Special = true } }; Items.Add(i); Build(i); Order(); Fit(); Start();
            }
            Func<DockItem, double> fw = z => z.Gone ? 0 : z.Sep ? 14 : baseSize + Gap; double x = (ML - Items.Sum(fw)) / 2; foreach (var z in Items) { if (z == i) break; x += fw(z); } return new Point(A.X + x + fw(i) / 2, A.Bottom - Bottom - baseSize * .6);
        }

        void DockMenu()
        {
            Action<string, string> set = (k, v) => { Conf.Set(k, v); AshikuOS.App.DockChanged(); }; bool mg = Conf.Get("magnify", "1") == "1"; var m = new List<MItem> { new MItem(hides ? "Turn Hiding Off" : "Turn Hiding On", "", delegate { set("autohide", hides ? "0" : "1"); }), new MItem(mg ? "Turn Magnification Off" : "Turn Magnification On", "", delegate { set("magnify", mg ? "0" : "1"); }), MItem.S };
            foreach (string s in new[] { "left", "bottom", "right" }) { string q = s; m.Add(new MItem("Position on " + char.ToUpper(s[0]) + s.Substring(1), "", delegate { set("pos", q); }) { Check = pos == s }); }
            var ds = Displays.All; if (ds.Count > 1) { m.Add(MItem.S); for (int k = 0; k < ds.Count; k++) { var z = ds[k]; m.Add(new MItem("Show on Display " + (k + 1), "", delegate { Displays.PutDock(z); }) { Check = z.DeviceName == scr.DeviceName }); } }
            m.Add(MItem.S); var loose = Items.Where(z => Part(z) == 2 && !z.Gone && z.Wins.Count > 0 && !z.App.Id.StartsWith("hwnd:")).ToList(); m.Add(new MItem("Keep Open Apps in Dock", "", loose.Count == 0 ? (Action)null : delegate { foreach (var z in loose) Pin(z.App); })); m.Add(new MItem("Lock Dock", "", delegate { Conf.Set("docklock", Locked ? "0" : "1"); }) { Check = Locked }); m.Add(new MItem("Dock Settings…", "", delegate { SettingsWin.Open(); })); Popup(m, mx, baseSize);
        }
        void Popup(List<MItem> m, double at, double sz)
        {
            menuOpen = true; tip.Visibility = Visibility.Hidden; var p = Pop.Menu(m); p.Closed = delegate { menuOpen = false; over = cv.IsMouseOver; Start(); }; double off = Bottom + 22 + Math.Max(sz, baseSize) + 4;
            if (Hz) p.ShowAt(A.X + at, A.Bottom - off, true, true); else if (pos == "left") p.ShowAt(A.X + off, A.Y + at + MenuBar.H - 20); else p.ShowAt(A.Right - off, A.Y + at + MenuBar.H - 20, false, false, true);
        }

        public void Update(List<Win> wins)
        {
            if (Items.Count == 0 || drag != null) return;
            bool ch = false; foreach (var i in Items) i.Wins.Clear();
            foreach (var i in Items.Where(z => !z.Gone && z.Min != IntPtr.Zero && (!N.IsIconic(z.Min) || !Genie.Snaps.ContainsKey(z.Min)) && (DateTime.Now - z.Made).TotalSeconds > 1.5).ToList()) { i.Gone = true; ch = true; }
            foreach (var w in wins)
            {
                var it = Items.FirstOrDefault(i => i.App == w.App);
                if (it == null) { it = new DockItem { App = w.App, Grow = 0 }; Items.Add(it); Build(it); ch = true; }
                if (it.Gone) { it.Gone = false; ch = true; } it.Wins.Add(w);
            }
            if (Conf.Get("recents", "1") == "1") { foreach (var i in Items) if (!i.Fixed && i.Folder == null && i.Wins.Count > 0) i.Recent = !i.Pinned && !i.App.Id.StartsWith("hwnd:"); var rc = Items.Where(i => i.Recent && i.Wins.Count == 0).ToList(); for (int k = 0; k < rc.Count - 3; k++) rc[k].Recent = false; }
            foreach (var i in Items.Where(i => !i.Gone && i.Min == IntPtr.Zero && i.Folder == null && !i.Fixed && !i.Pinned && !i.Recent && i.Wins.Count == 0).ToList()) { i.Gone = true; ch = true; }
            foreach (var i in Items) if (i.Dot != null) { i.Dot.Visibility = i.Wins.Count > 0 && Conf.Get("dots", "1") == "1" ? Visibility.Visible : Visibility.Hidden; if (i.Wins.Count > 0 && (DateTime.Now - i.Bounce).TotalSeconds > .7) i.Bounce = DateTime.MinValue; }
            if (Order()) ch = true; if (ch) { Fit(); Start(); } Mark();
        }
        // The red bubbles with how much is waiting.
        public void Mark()
        {
            var c = Notes.Counts(Items); bool ch = false; foreach (var i in Items) { if (i.Badge == null) continue; int k; if (i.Fixed || i.Min != IntPtr.Zero || !c.TryGetValue(i.App, out k)) k = 0; if (k == i.Count) continue; i.Count = k; ch = true; ((TextBlock)i.Badge.Child).Text = k < 0 ? "" : k > 999 ? "999+" : k.ToString(); i.Badge.Visibility = k == 0 ? Visibility.Collapsed : Visibility.Visible; } if (ch) Start();
        }

        double SlotW(DockItem i) { return (i.Sep ? 14 : baseSize + Gap) * i.Grow; }
        void Move(Point p)
        {
            over = true; mx = Main(p); if (sizing != null) { Conf.Set("size", Conf.S(Math.Max(32, Math.Min(80, size0 + Cross(p) - Cross(pressAt))))); AshikuOS.App.DockChanged(); return; }
            if (press != null && drag == null && !Locked && !press.Fixed && press.Min == IntPtr.Zero && !press.App.Id.StartsWith("hwnd:") && (p - pressAt).Length > 8) { drag = press; fresh = !drag.Pinned; }
            if (drag != null)
            {
                // An open app pulled over to the left part will be kept there. The other way round nothing gets lost: a kept app goes no further than the end of its part.
                double x = (ML - Items.Sum(i => SlotW(i))) / 2; leaving = Cross(p) > 150; if (!leaving && drag.Folder == null && !drag.Pinned) { double end = x; foreach (var i in Items) { if (i == sepA) break; end += SlotW(i); } if (mx < end + 7) { drag.Pinned = true; drag.Recent = false; Order(); } }
                int from = Items.IndexOf(drag), to = from; for (int k = 0; k < Items.Count; k++) { double w = SlotW(Items[k]); if (mx >= x && mx < x + w && (drag.Folder != null ? Items[k].Folder != null : Items[k].Pinned)) to = k; x += w; }
                if (to != from && (drag.Folder != null || drag.Pinned)) { Items.RemoveAt(from); Items.Insert(to, drag); }
                drag.El.Opacity = leaving ? .35 : 1;
            }
            Start();
        }
        void Up(object s, MouseButtonEventArgs e)
        {
            var d = drag; var p = press; var q = e.GetPosition(cv); drag = null; press = null; cv.ReleaseMouseCapture(); leaving = false;
            if (d != null) { Let(d, Cross(q) > 150); return; }
            if (p != null && p == hover && !p.Sep) Open(p);
        }

        void Let(DockItem d, bool off)
        {
            d.El.Opacity = 1; if (d.Folder != null) { if (off) { d.Gone = true; d.Folder = null; } SaveFolders(); } else { if (off) { d.Pinned = false; d.Recent = false; } Save(); } Order(); AshikuOS.App.Tick(); Fit(); Start();
        }

        void Open(DockItem i)
        {
            Pop.CloseAll(); if (i.Folder != null) { Fan(i); return; } if (i.Min != IntPtr.Zero) { Genie.Restore(i.Min); return; }
            if (i.Wins.Count > 0) { var w = i.Wins.FirstOrDefault(z => !N.IsIconic(z.H)) ?? i.Wins[0]; if (N.IsIconic(w.H)) Genie.Restore(w.H); else N.Activate(w.H); return; }
            if (i != launchpad && Conf.Get("bounce", "1") == "1") { i.Bounce = DateTime.Now; Start(); }
            i.App.Launch();
        }

        // The newest things in a folder, one click away.
        void Fan(DockItem i)
        {
            string f = i.Folder; var m = new List<MItem> { new MItem("Open in Finder", "", delegate { FinderWin.Open(f); }), MItem.S }; try { foreach (var z in new System.IO.DirectoryInfo(f).EnumerateFileSystemInfos().Take(3000).Where(z => (z.Attributes & (System.IO.FileAttributes.Hidden | System.IO.FileAttributes.System)) == 0).OrderByDescending(z => z.LastWriteTimeUtc).Take(12)) { var g = FI.Of(z.FullName); if (g != null) m.Add(new MItem(g.Shown, "", g.Open)); } } catch (Exception e) { Conf.Log(e); }
            if (m.Count == 2) m.Add(new MItem("Empty", "", null)); Popup(m, i.X + i.Size / 2, i.Size);
        }

        void Menu(DockItem i)
        {
            var m = new List<MItem>(); var a = i.App; if (i.Folder != null) { Popup(new List<MItem> { new MItem("Open in Finder", "", a.Launch), MItem.S, new MItem("Remove from Dock", "", delegate { Let(i, true); }) }, i.X + i.Size / 2, i.Size); return; } if (i.Min != IntPtr.Zero) { var q = i.Min; Popup(new List<MItem> { new MItem("Open", "", delegate { Genie.Restore(q); }), new MItem("Close", "", delegate { N.PostMessage(q, 0x10, IntPtr.Zero, IntPtr.Zero); }) }, i.X + i.Size / 2, i.Size); return; }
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
                    Order(); Save(); AshikuOS.App.Tick();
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
            if (i == null) { i = new DockItem { App = a, Grow = 0 }; Items.Add(i); Build(i); }
            i.Gone = false; if (!i.Fixed) i.Pinned = true; Order(); Save(); Fit(); Start();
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
            foreach (var i in Items.ToList()) { double g = i.Gone ? 0 : 1; if (i.Grow == g) continue; i.Grow += (g - i.Grow) * (1 - Math.Exp(-dt * 12)); grew = true; if (Math.Abs(g - i.Grow) < .01) i.Grow = g; if (i.Gone && i.Grow == 0 && i != sepA) { Items.Remove(i); cv.Children.Remove(i.El); cv.Children.Remove(i.Dot); if (i.Badge != null) cv.Children.Remove(i.Badge); if (hover == i) hover = null; } }
            bool busy = Math.Abs(goal - mag) > .003; if (!busy) mag = goal; if (grew) busy = true; slide += (slideGoal - slide) * .2; if (Math.Abs(slideGoal - slide) > .003) busy = true; else slide = slideGoal; double away = slide * (baseSize + 22 + Bottom + 14);
            // While things move, draw from a half-size copy with the fast filter; settle on the sharp one at rest.
            bool q = s != null && (busy || over); if (q != quick) { quick = q; foreach (var i in Items) { var im = i.El as Image; if (im == null) continue; if (q && i.Small == null) { var src = i.App.Icon; i.Small = Icons.Draw(delegate(DrawingContext d) { d.DrawImage(src, new Rect(0, 0, 128, 128)); }, 128); } im.Source = q ? i.Small : i.App.Icon; RenderOptions.SetBitmapScalingMode(im, q ? BitmapScalingMode.Linear : BitmapScalingMode.HighQuality); } }
            double total = Items.Sum(i => SlotW(i)), left = (ML - total) / 2, R = baseSize * 2.6, m = Math.Max(left, Math.Min(left + total, mx));
            double x = left, y = left, mapped = m; hover = null; var sizes = new double[Items.Count]; var at = new double[Items.Count];
            for (int k = 0; k < Items.Count; k++)
            {
                var i = Items[k]; double w = SlotW(i), d = Math.Abs(m - (x + w / 2)), f = d < R ? Math.Pow(Math.Cos(d / R * Math.PI / 2), 2) : 0;
                double sz = i.Sep ? 0 : baseSize + (max - baseSize) * mag * f, nw = (i.Sep ? 14 : sz + Gap) * i.Grow; sz *= i.Grow; sizes[k] = sz; at[k] = y;
                if (m >= x && m <= x + w) { mapped = y + (m - x) / w * nw; if (over) hover = i; }
                x += w; y += nw;
            }
            double shift = m - mapped, L = left + shift, Rr = y + shift, H = baseSize + 22;
            for (int k = 0; k < Items.Count; k++)
            {
                var i = Items[k]; double px = at[k] + shift;
                if (i.Sep) { i.El.Opacity = i.Grow; Put(i.El, Math.Round(px + 7 * i.Grow), Bottom + 11 - away, 1, H - 22); continue; }
                double up = 0; if (i.Bounce != DateTime.MinValue) { double t = (DateTime.Now - i.Bounce).TotalSeconds; if (t > 5) i.Bounce = DateTime.MinValue; else { up = Math.Abs(Math.Sin(t * Math.PI / .62)) * 26; busy = true; } }
                i.Size = sizes[k]; i.X = px + Gap / 2; Put(i.El, i.X, Bottom + 12 + up - away, i.Size, i.Size); Put(i.Dot, i.X + i.Size / 2 - 2, Bottom + 4 - away, 4, 4); if (i.Count != 0) Bubble(i);
            }
            L -= Pad; Rr += Pad; foreach (var b in new[] { shelf, tint, sheen }) { b.CornerRadius = new CornerRadius(H * .3); Put(b, L, Bottom - away, Math.Max(1, Rr - L), H); }
            var o = (Point)W.Tag; ((ImageBrush)shelf.Background).Viewbox = new Rect((o.X + Canvas.GetLeft(shelf) - glassAt.X) / glassAt.Width, (o.Y + Canvas.GetTop(shelf) - glassAt.Y) / glassAt.Height, shelf.Width / glassAt.Width, shelf.Height / glassAt.Height);
            if (hover != null && !hover.Sep && !menuOpen && mag > .3 && slide < .3)
            {
                tipText.Text = drag != null && leaving ? "Remove" : hover.App.Name; tip.Visibility = Visibility.Visible; tip.Measure(new Size(900, 90)); double tw = tip.DesiredSize.Width, th = tip.DesiredSize.Height, mid = hover.X + hover.Size / 2, far = Bottom + 12 + hover.Size + 10; Canvas.SetLeft(tip, Hz ? mid - tw / 2 : pos == "left" ? far : WinH - far - tw); Canvas.SetTop(tip, Hz ? WinH - far - th : mid - th / 2);
            }
            else tip.Visibility = Visibility.Hidden;
            if (!busy && s != null) { run = false; clock.Reset(); CompositionTarget.Rendering -= Frame; }
        }
        // Positions something by distance along the Dock and distance from the screen edge, whichever side the Dock is on.
        void Put(FrameworkElement e, double along, double fromEdge, double len, double deep)
        {
            e.Width = Hz ? len : deep; e.Height = Hz ? deep : len; Canvas.SetLeft(e, Hz ? along : pos == "left" ? fromEdge : WinH - fromEdge - deep); Canvas.SetTop(e, Hz ? WinH - fromEdge - deep : along);
        }
        static void Bubble(DockItem i)
        {
            double h = i.Size * (i.Count < 0 ? .24 : .37); var t = (TextBlock)i.Badge.Child; t.FontFamily = UI.Font; t.FontSize = Math.Max(1, h * .66); double w = t.Text.Length < 2 ? h : h + (t.Text.Length - 1) * h * .42; i.Badge.Width = w; i.Badge.Height = h; i.Badge.CornerRadius = new CornerRadius(h / 2); Canvas.SetLeft(i.Badge, Canvas.GetLeft(i.El) + i.Size - w * .5 - h * .28); Canvas.SetTop(i.Badge, Canvas.GetTop(i.El) - h * .16);
        }
        // For the self-test, with the same code that the mouse uses.
        public static List<string> Check(Dock k, Action<int> pump, string dir)
        {
            var o = new List<string>(); Action<string, bool> ok = (n, v) => o.Add((v ? "ok    " : "WRONG ") + "Dock: " + n); var apps = Apps.All.Where(x => !x.Special && !x.Id.StartsWith("path:")).Take(4).ToList(); if (apps.Count < 4) return o; var ids = apps.Take(2).Select(a => a.Id).Concat(new[] { "Not.Here!App" }).ToList(); Conf.Test("dockfolders", dir); k.LoadPins(ids); pump(100);
            Func<AppInfo, int> at = a => k.Items.FindIndex(i => i.App == a); Func<DockItem, int> ix = i => k.Items.IndexOf(i); Action settle = delegate { for (int i = 0; i < 40; i++) { k.Frame(null, null); pump(12); } }; Func<DockItem, Point> mid = i => { double x = (k.ML - k.Items.Sum(z => k.SlotW(z))) / 2; foreach (var z in k.Items) { if (z == i) break; x += k.SlotW(z); } x += k.SlotW(i) / 2; return k.Hz ? new Point(x, WinH - 30) : new Point(30, x); };
            ok("an app that is missing is not forgotten", k.Kept.SequenceEqual(ids)); ok("nothing open, one line", k.sepA.Gone && ix(k.sepB) > at(apps[1])); ok("folder beside the Trash", k.Items[k.Items.Count - 2].Folder == dir && k.Items.Last() == k.trash);
            k.Update(new List<Win> { new Win { App = apps[2], Title = "x" }, new Win { App = apps[0], Title = "y" } }); settle(); ok("an open app stands between two lines", !k.sepA.Gone && ix(k.sepA) < at(apps[2]) && at(apps[2]) < ix(k.sepB) && at(apps[0]) < ix(k.sepA)); ok("the second line is drawn", k.sepA.Grow == 1);
            Action<AppInfo, Point> pull = (a, to) => { var i = k.Items[at(a)]; k.press = i; k.pressAt = mid(i); k.Move(to); k.Move(to); var d = k.drag; k.drag = null; k.press = null; if (d != null) k.Let(d, k.leaving); k.leaving = false; settle(); };
            pull(apps[0], mid(k.Items[at(apps[1])])); ok("dragging changes the order", at(apps[1]) < at(apps[0])); pull(apps[2], mid(k.Items[at(apps[1])])); ok("an open app dragged to the left is kept", k.Items[at(apps[2])].Pinned && at(apps[2]) < ix(k.sepB) && k.Kept.Contains(apps[2].Id) && k.sepA.Gone); pull(apps[1], mid(k.trash)); ok("a kept app is not lost by dragging it right", k.Items[at(apps[1])].Pinned && at(apps[1]) < ix(k.sepB));
            Conf.Test("docklock", "1"); string was = string.Join("|", k.Kept); pull(apps[1], k.Hz ? new Point(500, 10) : new Point(WinH - 10, 500)); ok("locked: nothing moves", was == string.Join("|", k.Kept)); Conf.Test("docklock", "0"); k.Update(new List<Win>()); settle(); ok("closed apps that are kept stay", at(apps[2]) >= 0 && at(apps[1]) >= 0); pull(apps[1], k.Hz ? new Point(500, 10) : new Point(WinH - 10, 500)); ok("dragged far away it is removed", !k.Kept.Contains(apps[1].Id));
            k.Pin(apps[3]); ok("Keep in Dock", k.Kept.Contains(apps[3].Id)); string v1 = System.IO.Path.Combine(dir, "app-1", "q.exe"), v2 = System.IO.Path.Combine(dir, "app-2", "q.exe"); System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(v2)); System.IO.File.WriteAllText(v2, "x"); ok("found again after an update", Mended("path:" + v1) == "path:" + v2 && Mended("path:C:\\nowhere\\at\\all.exe") == "path:C:\\nowhere\\at\\all.exe"); string sub = System.IO.Path.Combine(dir, "app-2"); ok("only apps and folders are taken", Keeps(new[] { v2, sub }) && !Keeps(new[] { System.IO.Path.Combine(dir, "a.txt") }) && !Keeps(null)); k.Keep(new[] { sub, sub }); ok("a folder dropped here stays, once", k.Items.Count(i => i.Folder == sub) == 1); k.Let(k.Items.First(i => i.Folder == sub), true); settle(); ok("and can be removed", !k.Items.Any(i => i.Folder == sub));
            System.IO.Directory.Delete(sub, true); Conf.Test("dockfolders", FinderWin.Places[3].Path); k.LoadPins(); return o;
        }
        public void Stop() { if (edge != null) edge.Stop(); CompositionTarget.Rendering -= Frame; W.Close(); }
    }
}
