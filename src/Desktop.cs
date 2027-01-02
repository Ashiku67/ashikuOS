using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace AshikuOS
{
    // Original layered-hills wallpapers, painted in code. The real Windows wallpaper is never changed.
    static class Wallpapers
    {
        public static readonly string[] Names = { "Solar System", "Circuit", "Orbit", "Code", "Interface", "Bezier", "Silk", "Lake", "Morning", "Sunset", "Dunes", "Glow", "Ribbon", "Hearts", "Blossom", "Together", "Rain", "Moon Cat", "Ducks", "Floating", "Mist", "Tide", "Dusk", "Dawn", "Windows" };
        // Photographs that come with Windows 11, read from where Windows keeps them.
        static readonly Dictionary<string, string> photo = new Dictionary<string, string> { { "Lake", @"ThemeC\img29.jpg" }, { "Morning", @"ThemeC\img28.jpg" }, { "Sunset", @"ThemeC\img30.jpg" }, { "Dunes", @"ThemeC\img31.jpg" }, { "Glow", @"ThemeA\img20.jpg" }, { "Ribbon", @"ThemeB\img26.jpg" } };
        static string FileOf(string n) { string p; if (n.StartsWith("Mine:")) return n.Substring(5); if (n == "Mine") return Conf.Get("wallfile", ""); if (n == "Windows") return N.Wallpaper(); return photo.TryGetValue(n, out p) ? System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), @"Web\Wallpaper", p) : null; }
        public static bool Has(string n) { string f = FileOf(n); return f == null ? pal.ContainsKey(n) || Scenes.Has(n) : File.Exists(f); }
        public static string Current { get { string c = Conf.Get("wall", "Lake"); return c == "Windows" || Has(c) ? c : "Tide"; } }
        public static IEnumerable<string> All() { return Names.Concat(new[] { "Mine" }).Where(Has); }
        static BitmapSource Read(string f, int w) { try { var b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.CreateOptions = BitmapCreateOptions.IgnoreImageCache; b.DecodePixelWidth = w; b.UriSource = new Uri(f); b.EndInit(); b.Freeze(); return b; } catch { return null; } }
        public static BitmapSource Thumb(string n) { string f = FileOf(n); return f != null ? Read(f, 320) : Paint(n, 320, 190); }
        static readonly Dictionary<string, string[]> pal = new Dictionary<string, string[]> {
            { "Tide", new[] { "#0B2A6B", "#3E8FE0", "#4FB6F0", "#1C62C9", "#7ED7F2", "#2A7FDB", "#8E7BF0", "#3B3FC4", "#F29AC8", "#7A45C9", "#FF9E86", "#C23C8E", "#FFC48A", "#E0507A" } },
            { "Dusk", new[] { "#0A0B24", "#2A2A6E", "#3B3A9E", "#17184F", "#5B49C2", "#231F6B", "#8C4FC4", "#3A2079", "#C9529E", "#5A226F", "#EE6F73", "#7A2558", "#FFA066", "#8E2E4B" } },
            { "Dawn", new[] { "#F7C9B8", "#FBE6D2", "#F9B9A8", "#F2937F", "#F6A6B5", "#E0708C", "#C98BD0", "#8F5DBB", "#8FA8F0", "#4F6FD6", "#79C7F0", "#3283CF", "#A5E6E0", "#3FA6B8" } } };
        public static BitmapSource Paint(string name, int w, int h)
        {
            if (Scenes.Has(name)) return Scenes.Paint(name, w, h); string own = FileOf(name); if (own != null) return Read(own, w);
            string file = System.IO.Path.Combine(Conf.Dir, "wall-" + name + "-" + w + "x" + h + ".png"); if (File.Exists(file)) try { var b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.UriSource = new Uri(file); b.EndInit(); b.Freeze(); return b; } catch { }
            var c = pal[name].Select(Icons.C).Select(q => new[] { (double)q.B, q.G, q.R }).ToArray(); int n = c.Length / 2 - 1; var px = new byte[w * h * 4]; double[] ba = { .34, .46, .57, .69, .81, .93 }, am = { .13, .12, .14, .11, .12, .09 }, ph = { .4, 2.5, 4.4, .9, 3.3, 5.4 }, fr = { 3.1, 3.7, 2.9, 4.1, 3.3, 3.9 };
            Parallel.For(0, w, x =>
            {
                double u = x / (double)w; var cy = new double[n]; for (int i = 0; i < n; i++) cy[i] = (ba[i] + am[i] * Math.Sin(u * fr[i] + ph[i]) + .035 * Math.Sin(u * fr[i] * 2.3 + ph[i] * 1.7)) * h; uint r = (uint)(x * 7919 + 1);
                for (int y = 0; y < h; y++)
                {
                    double t = y / (double)h, k0 = Math.Min(1, t / .6); double b = c[0][0] + (c[1][0] - c[0][0]) * k0, g = c[0][1] + (c[1][1] - c[0][1]) * k0, d = c[0][2] + (c[1][2] - c[0][2]) * k0;
                    for (int i = 0; i < n; i++)
                    {
                        double q = y - cy[i]; if (q < -.12 * h) continue; if (q < 0) { double s = 1 - .30 * Math.Exp(q / (h * .032)) - .10 * Math.Exp(q / (h * .006)); b *= s; g *= s; d *= s; }
                        double a = Math.Max(0, Math.Min(1, q + .5)); if (a <= 0) continue; double m = Math.Min(1, Math.Max(0, q) / (h * .30)); m = m * m * (3 - 2 * m); double tilt = .10 * Math.Sin(u * 3.2 + i * 1.3); m = Math.Max(0, Math.Min(1, m + tilt)); double hi = 26 * Math.Exp(-Math.Max(0, q) / (h * .012)); var p = c[2 + i * 2]; var o = c[3 + i * 2];
                        b += (p[0] + (o[0] - p[0]) * m + hi - b) * a; g += (p[1] + (o[1] - p[1]) * m + hi - g) * a; d += (p[2] + (o[2] - p[2]) * m + hi - d) * a;
                    }
                    r ^= r << 13; r ^= r >> 17; r ^= r << 5; double z = (r & 255) / 255.0 - .5; int j = (y * w + x) * 4; px[j] = Cl(b + z); px[j + 1] = Cl(g + z); px[j + 2] = Cl(d + z); px[j + 3] = 255;
                }
            });
            var bm = BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgr32, null, px, w * 4); bm.Freeze(); if (!App.Test) try { var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(bm)); using (var s = File.Create(file)) e.Save(s); } catch { } return bm;
        }
        static byte Cl(double v) { return (byte)Math.Max(0, Math.Min(255, v + .5)); }
    }

    // A window that lives under everything else and shows the wallpaper, the files on the desktop and the widgets.
    class Desk
    {
        public readonly Window W; readonly System.Windows.Forms.Screen scr; readonly Canvas cv = new Canvas(); readonly Canvas files = new Canvas { CacheMode = new BitmapCache(App.S) /* so a moving wallpaper does not draw every icon again */ }, wid = new Canvas(); readonly List<Tile> tiles = new List<Tile>(); readonly List<FileSystemWatcher> fw = new List<FileSystemWatcher>(); readonly DispatcherTimer soon, beat; readonly double w, h; Action tick; readonly Image wall; bool bare; int beats;
        static readonly string Mine = App.DemoDesk ?? Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), All = App.DemoDesk == null ? Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory) : App.DemoDesk + "\\none";
        [StructLayout(LayoutKind.Sequential)] struct WPOS { public IntPtr h, after; public int x, y, cx, cy; public uint f; }

        public Desk(System.Windows.Forms.Screen s)
        {
            scr = s; w = s.Bounds.Width / App.S; h = s.Bounds.Height / App.S; W = new Window { WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, ShowActivated = false, Title = "ashikuOS desktop", Width = w, Height = h, WindowStartupLocation = WindowStartupLocation.Manual, Background = Brushes.Black, FontFamily = UI.Font, UseLayoutRounding = true, AllowDrop = true, Content = cv };
            UI.Place(W, s.Bounds.Left / App.S, s.Bounds.Top / App.S); N.NoActivate(W); HwndSource.FromHwnd(new WindowInteropHelper(W).Handle).AddHook(Stay); wall = new Image { Width = w, Height = h, Stretch = Stretch.UniformToFill }; cv.Children.Add(wall); cv.Children.Add(wid); cv.Children.Add(files); cv.Children.Add(band); W.Focusable = true; W.FocusVisualStyle = null; Paper();
            cv.Background = Brushes.Transparent; cv.MouseLeftButtonUp += delegate { if (drawing) cv.ReleaseMouseCapture(); if (bare && Conf.Get("reveal", "0") == "1") Feel.Reveal(); bare = false; }; cv.MouseLeftButtonDown += delegate { bare = Pop.Current == null; Pop.CloseAll(); Front(); bool add = Keyboard.Modifiers != ModifierKeys.None; if (!add) None(); had = new HashSet<string>(sel); b0 = Mouse.GetPosition(cv); drawing = scr.Primary && cv.CaptureMouse(); }; cv.MouseMove += delegate(object o, MouseEventArgs e) { if (drawing) Draw(e.GetPosition(cv)); }; cv.LostMouseCapture += delegate { drawing = false; band.Visibility = Visibility.Collapsed; }; cv.MouseRightButtonUp += delegate(object o, MouseButtonEventArgs e) { Front(); Blank(e.GetPosition(W)); };
            W.PreviewKeyDown += delegate(object o, KeyEventArgs e) { var m = Keyboard.Modifiers; var k = App.MainDesk; if (k != null) e.Handled = k.Press(e.Key == Key.System ? e.SystemKey : e.Key, (m & ModifierKeys.Control) != 0, (m & ModifierKeys.Shift) != 0, Keyboard.FocusedElement is TextBox); }; /* Alt+F4 must not take the desktop away */ W.Closing += delegate(object o, System.ComponentModel.CancelEventArgs e) { if (!ending && !App.Quitting) e.Cancel = true; }; Spots();
            DragEventHandler over = delegate(object o, DragEventArgs e) { e.Handled = true; var l = Carry.Files(e); e.Effects = Stays(e, l) ? DragDropEffects.Move : Carry.What(e, l, Mine); Carry.Light(null); }; W.DragEnter += over; W.DragOver += over; W.DragLeave += delegate { Carry.Light(null); };
            W.Drop += delegate(object o, DragEventArgs e) { var l = Carry.Files(e); var p = e.GetPosition(cv); if (Stays(e, l)) { e.Handled = true; e.Effects = DragDropEffects.None; Carry.Light(null); Arrange(l, p); return; } if (l != null && scr.Primary && Carry.What(e, l, Mine) != DragDropEffects.None) Expect(l, p); Carry.Drop(e, l, Mine); };
            soon = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) }; soon.Tick += delegate { soon.Stop(); if (drawing || Carry.On || Keyboard.FocusedElement is TextBox && W.IsKeyboardFocusWithin) { soon.Start(); return; } Files(); }; beat = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) }; beat.Tick += delegate { if (tick != null && (!App.Light || ++beats % 5 == 0)) tick(); };
            if (!s.Primary) return; Files(); Widgets(); beat.Start(); foreach (string d in new[] { Mine, All }) try { var f = new FileSystemWatcher(d); FileSystemEventHandler ch = delegate { W.Dispatcher.BeginInvoke((Action)delegate { soon.Stop(); soon.Start(); }); }; f.Created += ch; f.Deleted += ch; f.Renamed += delegate(object a, RenamedEventArgs b) { W.Dispatcher.BeginInvoke((Action)delegate { int[] z; if (spots.TryGetValue(b.OldFullPath, out z) && !Steps.There(b.OldFullPath)) { spots.Remove(b.OldFullPath); spots[b.FullPath] = z; Keep(); } }); ch(a, b); }; f.EnableRaisingEvents = true; fw.Add(f); } catch { }
        }
        static IntPtr Stay(IntPtr h, int m, IntPtr wp, IntPtr lp, ref bool done) { if (m == 0x46) { var p = (WPOS)Marshal.PtrToStructure(lp, typeof(WPOS)); p.after = (IntPtr)1; p.f &= ~4u; Marshal.StructureToPtr(p, lp, false); } return IntPtr.Zero; }
        public void Show() { W.Show(); N.SetWindowPos(new WindowInteropHelper(W).Handle, (IntPtr)1, 0, 0, 0, 0, 0x13); }
        Scenes.Live live; string scene = "";
        static bool Moves { get { return Conf.Get("motion", "1") == "1" && !App.Light && !App.Test; } }
        public void Paper()
        {
            string mine = Displays.Wall(scr), n = Moves && Scenes.Has(mine) ? mine : ""; if (n != scene) { scene = n; if (live != null) { live.End(); cv.Children.Remove(live.View); live = null; } if (n == "") Scenes.Live.Forget(); if (n != "") { live = new Scenes.Live(n, new Rect(scr.Bounds.Left / App.S, scr.Bounds.Top / App.S, w, h)); cv.Children.Insert(1, live.View); live.Go(true); } } wall.Source = live == null ? UI.On(scr).Full : null;
        }
        // For the film: lets the moving wallpaper behind it be seen.
        public void Clear() { wall.Source = null; }
        // How much of a screen windows hide together, looked up at 192 places.
        public static double Hidden(Rect a, List<RECT> rs) { int n = 0; for (int i = 0; i < 16; i++) for (int k = 0; k < 12; k++) { double x = a.X + (i + .5) * a.Width / 16, y = a.Y + (k + .5) * a.Height / 12; foreach (var r in rs) if (x >= r.L && x < r.R && y >= r.T && y < r.B) { n++; break; } } return n / 192.0; }
        [StructLayout(LayoutKind.Sequential)] struct LII { public uint n, t; } [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref LII i);
        // Nobody has touched the computer for five minutes, so nobody is watching.
        static bool Away { get { var i = new LII { n = 8 }; return GetLastInputInfo(ref i) && unchecked((uint)Environment.TickCount - i.t) > 300000; } }
        // Pauses a moving wallpaper while windows hide most of it.
        public void Watch(List<Win> open)
        {
            if (live == null) return; var a = scr.Bounds; var rs = new List<RECT>(); foreach (var z in open) { RECT r; if (!N.IsIconic(z.H) && N.GetWindowRect(z.H, out r) && r.R > a.Left && r.L < a.Right && r.B > a.Top && r.T < a.Bottom) rs.Add(r); }
            bool hid = Away || rs.Count > 0 && Hidden(new Rect(a.Left, a.Top, a.Width, a.Height), rs) > .8; live.Go(!hid && !App.Settling);
        }
        bool ending; public void Close() { ending = true; if (live != null) live.End(); soon.Stop(); beat.Stop(); foreach (var f in fw) f.Dispose(); W.Close(); }
        public bool Main { get { return scr.Primary; } } public bool On(System.Windows.Forms.Screen s) { return s.DeviceName == scr.DeviceName; }
        public void Restyle() { Paper(); if (scr.Primary) { Files(); Widgets(); } }

        // Several files at once: Ctrl and Shift with a click, or a rectangle drawn over them. The choice is kept by name, because the icons are made anew whenever something changes.
        readonly HashSet<string> sel = new HashSet<string>(StringComparer.OrdinalIgnoreCase); HashSet<string> had = new HashSet<string>(); string anchor; bool drawing; Point b0; readonly Border band = new Border { Background = UI.B("#2E0A84FF"), BorderBrush = UI.B("#B00A84FF"), BorderThickness = new Thickness(1), Visibility = Visibility.Collapsed, IsHitTestVisible = false };
        void Paint() { foreach (var t in tiles) t.Select(sel.Contains(t.F.Path)); }
        void None() { sel.Clear(); Paint(); }
        List<FI> Picked { get { return tiles.Where(t => sel.Contains(t.F.Path)).Select(t => t.F).ToList(); } }
        void Pick(Tile t, bool ctrl, bool shift)
        {
            int a = tiles.FindIndex(z => z.F.Path == anchor), b = tiles.IndexOf(t); if (!ctrl) sel.Clear();
            if (shift && a >= 0) { for (int i = Math.Min(a, b); i <= Math.Max(a, b); i++) sel.Add(tiles[i].F.Path); } else { if (!ctrl || !sel.Remove(t.F.Path)) sel.Add(t.F.Path); anchor = t.F.Path; } Paint();
        }
        void Draw(Point p)
        {
            if (band.Visibility != Visibility.Visible && (p - b0).Length < 5) return; bare = false; var r = new Rect(b0, p); band.Visibility = Visibility.Visible; Canvas.SetLeft(band, r.X); Canvas.SetTop(band, r.Y); band.Width = r.Width; band.Height = r.Height;
            sel.Clear(); foreach (var t in tiles) if (new Rect(Canvas.GetLeft(t) + 14, Canvas.GetTop(t), t.Width - 28, Math.Max(40, t.ActualHeight)).IntersectsWith(r) != had.Contains(t.F.Path)) sel.Add(t.F.Path); Paint();
        }
        public IntPtr Handle { get { return new WindowInteropHelper(W).Handle; } }
        // A click on the desktop makes it the place where keys go, as in Windows and on a Mac.
        void Front() { if (App.Test) return; if (N.GetForegroundWindow() != Handle) { N.SetForegroundWindow(Handle); W.Activate(); App.Soon(); } if (!(Keyboard.FocusedElement is TextBox)) Keyboard.Focus(W); }
        void NewFolder() { Fresh(FileOps.NewFolder(Mine)); } void Fresh(string n) { if (n == null) return; Files(); var t = tiles.FirstOrDefault(z => z.F.Path == n); if (t != null) { Pick(t, false, false); Front(); t.Rename(); } }
        public void SelectAll() { Front(); foreach (var t in tiles) sel.Add(t.F.Path); Paint(); }
        public void Copy() { var l = Picked; if (l.Count > 0) FileOps.Clip(l.Select(f => f.Path), false); } public void Paste() { FileOps.Paste(Mine); }
        public void Reread() { soon.Stop(); soon.Start(); }
        // True when the key meant something here.
        public bool Press(Key k, bool c, bool sh, bool typing)
        {
            if (typing) return false; var fs = Picked; var ps = fs.Select(f => f.Path).ToList(); bool by = k == Key.Down || k == Key.Up || k == Key.Left || k == Key.Right;
            if (k == Key.Delete && sh) Tools.Erase(ps); else if (c && k == Key.D) Tools.Duplicate(ps); else if (k == Key.Enter && (Keyboard.Modifiers & ModifierKeys.Alt) != 0 || c && k == Key.I) { if (fs.Count > 0) Info.Show(fs); } else if (k == Key.Delete || c && k == Key.Back) { if (ps.Count > 0) FileOps.Trash(ps); } else if (c && (k == Key.Y || sh && k == Key.Z)) Steps.Redo(); else if (c && k == Key.Z) Steps.Undo(); else if (c && k == Key.A) SelectAll(); else if (c && sh && k == Key.N) NewFolder(); else if (c && sh && k == Key.C) { if (ps.Count > 0) FileOps.CopyPath(ps); }
            else if (c && k == Key.C) Copy(); else if (c && k == Key.X) { if (ps.Count > 0) FileOps.Clip(ps, true); } else if (c && k == Key.V) Paste(); else if (k == Key.Escape) None(); else if (k == Key.F5) Files(); else if (k == Key.Enter && !c) { foreach (var f in fs) f.Open(); } else if (k == Key.Space && fs.Count > 0) QuickLook.Show(fs[0]);
            else if (k == Key.F2) { var t = fs.Count == 1 ? tiles.First(z => z.F == fs[0]) : null; if (t != null) t.Rename(); }
            else if (by && !c && tiles.Count > 0) { var n = tiles.FirstOrDefault(z => z.F.Path == anchor); n = n == null || fs.Count == 0 ? tiles[0] : Next(n, k); if (n != null) Pick(n, false, false); } else return false; return true;
        }
        // For the self-test, with the same code that the mouse and the keys use.
        public void Check(string dir, Action<int> pump, Action wait, Action<string, bool> ok)
        {
            string was = string.Join("|", Directory.GetFileSystemEntries(dir)); Free(dir, pump, wait, ok); foreach (string n in new[] { "zz1.txt", "zz2.txt", "zz3.txt", "zz4.txt" }) File.WriteAllText(System.IO.Path.Combine(dir, n), n); Files(); pump(200); Func<int, Tile> t = i => tiles.First(z => z.F.Name == "zz" + i + ".txt"); Func<int, string> p = i => System.IO.Path.Combine(dir, "zz" + i + ".txt");
            Pick(t(1), false, false); Pick(t(3), true, false); ok("desktop: Ctrl and click", sel.Count == 2 && sel.Contains(p(1)) && sel.Contains(p(3))); Pick(t(3), true, false); ok("desktop: Ctrl and click takes it off again", sel.Count == 1); Pick(t(1), false, false); Pick(t(4), false, true); ok("desktop: Shift and click", sel.Count == 4); None(); had = new HashSet<string>(); b0 = new Point(Canvas.GetLeft(t(2)) + 30, Canvas.GetTop(t(2)) + 20); Draw(new Point(Canvas.GetLeft(t(2)) + 60, Canvas.GetTop(t(2)) + 50)); band.Visibility = Visibility.Collapsed; ok("desktop: draw over one", sel.Count == 1 && sel.Contains(p(2)));
            Pick(t(1), false, false); Pick(t(2), true, false); Press(Key.Delete, false, false, false); wait(); pump(500); ok("desktop: Delete takes both", !File.Exists(p(1)) && !File.Exists(p(2)) && File.Exists(p(3)) && !tiles.Any(z => z.F.Path == p(1)) && Picked.Count == 0); Press(Key.Z, true, false, false); wait(); pump(500); ok("desktop: Ctrl+Z", File.Exists(p(1)) && File.Exists(p(2)) && tiles.Any(z => z.F.Path == p(1))); Press(Key.Y, true, false, false); wait(); ok("desktop: Ctrl+Y", !File.Exists(p(1))); Press(Key.Z, true, true, false); wait(); Press(Key.Z, true, false, false); wait(); pump(500);
            SelectAll(); ok("desktop: select all", Picked.Count == tiles.Count); Press(Key.Escape, false, false, false); ok("desktop: Esc", Picked.Count == 0); for (int i = 1; i <= 4; i++) File.Delete(p(i)); Files(); ok("desktop: everything else untouched", was == string.Join("|", Directory.GetFileSystemEntries(dir)));
        }

        // Where each icon stands: column from the right, row from the top. Empty until the first one is moved by hand; from then on all keep their place.
        readonly Dictionary<string, int[]> spots = new Dictionary<string, int[]>(StringComparer.OrdinalIgnoreCase); Point grip; const double CW = 118, CH = 116, Top = 40;
        static string SpotFile { get { return Path_(Conf.Dir, "places.txt"); } } static string Path_(string a, string b) { return System.IO.Path.Combine(a, b); }
        int Rows { get { return Math.Max(1, (int)((h - Top - 100) / CH)); } } int Cols { get { return Math.Max(1, (int)((w - 124 - App.DockAt(2) - App.DockAt(0)) / CW) + 1); } }
        Point Corner(int[] c) { return new Point(w - 124 - App.DockAt(2) - c[0] * CW, Top + c[1] * CH); }
        int[] Cell(Point corner) { return new[] { Math.Max(0, Math.Min(Cols - 1, (int)Math.Round((w - 124 - App.DockAt(2) - corner.X) / CW))), Math.Max(0, Math.Min(Rows - 1, (int)Math.Round((corner.Y - Top) / CH))) }; }
        void Spots() { if (App.Test || !scr.Primary || !File.Exists(SpotFile)) return; try { foreach (string z in File.ReadAllLines(SpotFile)) { var p = z.Split(new[] { '|' }, 3); int a, b; if (p.Length == 3 && int.TryParse(p[0], out a) && int.TryParse(p[1], out b) && a >= 0 && b >= 0) spots[p[2]] = new[] { a, b }; } } catch (Exception e) { Conf.Log(e); } }
        void Keep() { if (App.Test) return; try { if (spots.Count > 600) foreach (string z in spots.Keys.Where(z => !Steps.There(z)).ToList()) spots.Remove(z); string t = SpotFile + ".new"; File.WriteAllLines(t, spots.Select(z => z.Value[0] + "|" + z.Value[1] + "|" + z.Key)); File.Copy(t, SpotFile, true); File.Delete(t); } catch (Exception e) { Conf.Log(e); } }
        Dictionary<string, int[]> Seats(List<FI> l)
        {
            var r = new Dictionary<string, int[]>(StringComparer.OrdinalIgnoreCase); var used = new HashSet<int>(); int rows = Rows, cols = Cols, next = 0; bool fresh = false;
            foreach (var f in l) { int[] c; if (spots.TryGetValue(f.Path, out c) && c[0] < cols && c[1] < rows && used.Add(c[0] * rows + c[1])) r[f.Path] = c; }
            foreach (var f in l) { if (r.ContainsKey(f.Path)) continue; while (!used.Add(next)) next++; r[f.Path] = new[] { next / rows, next % rows }; if (spots.Count > 0 && !spots.ContainsKey(f.Path)) { spots[f.Path] = r[f.Path]; fresh = true; } } if (fresh) Keep(); return r;
        }
        // The files are on the desktop already and only get another place there.
        bool Stays(DragEventArgs e, string[] l) { return scr.Primary && l != null && l.Length > 0 && (e.KeyStates & DragDropKeyStates.ControlKey) == 0 && l.All(z => tiles.Any(t => string.Equals(t.F.Path, z, StringComparison.OrdinalIgnoreCase))); }
        void Freeze() { foreach (var t in tiles) if (!spots.ContainsKey(t.F.Path)) spots[t.F.Path] = (int[])t.Tag; }
        // The free place nearest to the one wanted.
        int[] Near(int[] c, HashSet<int> used) { int rows = Rows; int[] best = null; double d = 1e9; for (int x = 0; x < Cols + 1; x++) for (int y = 0; y < rows; y++) { double q = (x - c[0]) * (x - c[0]) + (y - c[1]) * (y - c[1]); if (q < d && !used.Contains(x * rows + y)) { d = q; best = new[] { x, y }; } } if (best != null) used.Add(best[0] * rows + best[1]); return best ?? c; }
        void Arrange(string[] l, Point p)
        {
            Freeze(); var go = tiles.Where(t => l.Contains(t.F.Path, StringComparer.OrdinalIgnoreCase)).ToList(); var lead = go.FirstOrDefault(t => t.F.Path == Carry.Held) ?? go[0]; var a = (int[])lead.Tag; var b = Cell(Corner(a) + (p - grip)); int rows = Rows; var used = new HashSet<int>(tiles.Except(go).Select(t => ((int[])t.Tag)[0] * rows + ((int[])t.Tag)[1]));
            foreach (var t in new[] { lead }.Concat(go.Where(t => t != lead))) { var c = (int[])t.Tag; spots[t.F.Path] = Near(new[] { Math.Max(0, c[0] + b[0] - a[0]), Math.Max(0, Math.Min(rows - 1, c[1] + b[1] - a[1])) }, used); } Keep(); Files();
        }
        // Files on their way here from somewhere else will stand where they were let go.
        void Expect(string[] l, Point p) { Freeze(); int rows = Rows; var used = new HashSet<int>(tiles.Select(t => ((int[])t.Tag)[0] * rows + ((int[])t.Tag)[1])); var c = Cell(new Point(p.X - 58, p.Y - 40)); foreach (string z in l) { string n = Path_(Mine, System.IO.Path.GetFileName(z)); if (!Steps.There(n)) spots[n] = Near(c, used); } Keep(); }
        void CleanUp() { spots.Clear(); Keep(); Files(); }
        Tile Next(Tile n, Key k)
        {
            var a = (int[])n.Tag; bool up = k == Key.Up || k == Key.Down; int s = k == Key.Down || k == Key.Left ? 1 : -1, m = up ? 1 : 0; return tiles.Where(t => (((int[])t.Tag)[m] - a[m]) * s > 0 && (!up || ((int[])t.Tag)[0] == a[0])).OrderBy(t => Math.Abs(((int[])t.Tag)[m] - a[m]) + 3 * Math.Abs(((int[])t.Tag)[1 - m] - a[1 - m])).FirstOrDefault();
        }
        void Free(string dir, Action<int> pump, Action wait, Action<string, bool> ok)
        {
            foreach (string n in new[] { "mv1.txt", "mv2.txt" }) File.WriteAllText(Path_(dir, n), n); Directory.CreateDirectory(Path_(dir, "mvdir")); Files(); pump(200); Func<string, Tile> t = n => tiles.First(z => z.F.Name == n); Func<string, string> at = n => string.Join(",", (int[])t(n).Tag); string p1 = Path_(dir, "mv1.txt"), p2 = Path_(dir, "mv2.txt"), d = Path_(dir, "mvdir"); string rest = string.Join(" ", tiles.Where(z => z.F.Path != p1).Select(z => z.F.Name + at(z.F.Name)));
            None(); var got = Carry.Pull(W, t("mv1.txt"), 24, pump); ok("desktop: pressing and pulling takes the file", got.Length == 1 && got[0] == p1); got = Carry.Pull(W, t("mv1.txt"), 3, pump); ok("desktop: a shaky click takes nothing", got.Length == 0); var fw0 = FinderWin.Front; Carry.Click(t("mvdir"), 2); pump(300); var fw1 = FinderWin.Front; ok("desktop: a double click opens the folder", fw1 != null && fw1 != fw0 && fw1.Dir == d); if (fw1 != null && fw1 != fw0) fw1.W.Close(); pump(100);
            Pick(t("mv1.txt"), false, false); Pick(t("mv2.txt"), true, false); got = Carry.Pull(W, t("mv2.txt"), 24, pump); ok("desktop: pulling one of two takes both", got.Length == 2); Carry.Pull(W, t("mv2.txt"), 0, pump); ok("desktop: a plain click on one of two leaves that one", Picked.Count == 1 && Picked[0].Path == p2); None();
            grip = new Point(Canvas.GetLeft(t("mv1.txt")) + 50, Canvas.GetTop(t("mv1.txt")) + 30); var goal = Corner(new[] { 5, 3 }); int r = Carry.Try(W, new[] { p1 }, cv, new Point(goal.X + 50 + 20, goal.Y + 30 - 15), false, p1); pump(200); ok("desktop: an icon stays where it is put", r == 2 && at("mv1.txt") == "5,3" && File.Exists(p1)); ok("desktop: the others keep their place", rest == string.Join(" ", tiles.Where(z => z.F.Path != p1).Select(z => z.F.Name + at(z.F.Name)))); Files(); ok("desktop: also after drawing again", at("mv1.txt") == "5,3");
            string b = at("mv2.txt"); grip = new Point(Canvas.GetLeft(t("mv2.txt")) + 50, Canvas.GetTop(t("mv2.txt")) + 30); Carry.Try(W, new[] { p2 }, cv, new Point(goal.X + 50, goal.Y + 30), false, p2); pump(200); ok("desktop: a taken place is not used twice", at("mv2.txt") != "5,3" && at("mv2.txt") != b && tiles.Select(z => at(z.F.Name)).Distinct().Count() == tiles.Count);
            grip = new Point(Canvas.GetLeft(t("mvdir")) + 50, Canvas.GetTop(t("mvdir")) + 30); r = Carry.Try(W, new[] { d }, t("mvdir"), new Point(60, 40), false, d); pump(200); ok("desktop: a folder let go on itself stays", r == 2 && Directory.Exists(d));
            bool lit = false; r = Carry.Try(W, new[] { p1, p2 }, t("mvdir"), new Point(50, 30), false, p1, delegate { lit = Carry.Lit == t("mvdir"); }); wait(); pump(500); ok("desktop: two dragged onto a folder are moved into it", r == 2 && lit && !File.Exists(p1) && File.Exists(Path_(d, "mv2.txt")) && !tiles.Any(z => z.F.Path == p1)); Steps.Undo(); wait(); pump(500); ok("desktop: undo, back in the same place", File.Exists(p1) && File.Exists(p2) && at("mv1.txt") == "5,3");
            File.WriteAllText(Path_(d, "far.txt"), "far"); goal = Corner(new[] { 7, 2 }); r = Carry.Try(W, new[] { Path_(d, "far.txt") }, cv, new Point(goal.X + 58, goal.Y + 40)); wait(); pump(500); ok("desktop: from a folder to the spot where it is let go", r == 2 && File.Exists(Path_(dir, "far.txt")) && at("far.txt") == "7,2");
            FileOps.Rename(p1, "mv9.txt"); wait(); pump(500); ok("desktop: a new name keeps the place", at("mv9.txt") == "5,3"); anchor = Path_(dir, "mv9.txt"); sel.Add(anchor); Press(Key.Left, false, false, false); ok("desktop: arrow key to the next one on the left", Picked.Count == 1 && at(Picked[0].Name) == "7,2");
            r = Carry.Try(App.Dock.W, new[] { p2 }, App.Dock.TrashEl, new Point(10, 10)); wait(); pump(400); ok("Dock: a file dropped on the Trash goes there", r == 2 && !File.Exists(p2)); Steps.Undo(); wait(); ok("Dock: undo", File.Exists(p2));
            CleanUp(); ok("desktop: Clean Up", spots.Count == 0 && at("mv9.txt") != "5,3"); None(); foreach (string n in new[] { "mv9.txt", "mv2.txt", "far.txt" }) File.Delete(Path_(dir, n)); Directory.Delete(d, true); Files();
        }

        void Blank(Point p)
        {
            Pop.Menu(new[] { Steps.CanUndo ? new MItem(Steps.UndoName, "Ctrl+Z", delegate { Steps.Undo(); }) : null, Steps.CanRedo ? new MItem(Steps.RedoName, "Ctrl+Y", delegate { Steps.Redo(); }) : null, Steps.CanUndo || Steps.CanRedo ? MItem.S : null, new MItem("New Folder", "Ctrl+Shift+N", NewFolder), new MItem("New Text File", "", delegate { Fresh(Tools.NewText(Mine)); }), new MItem("Paste", "Ctrl+V", Paste), new MItem("Select All", "Ctrl+A", SelectAll), spots.Count > 0 ? new MItem("Clean Up", "", CleanUp) : null, Dialogs.Refresh ? new MItem("Refresh", "", delegate { Files(); }) : null, MItem.S, new MItem("Change Wallpaper…", "", delegate { SettingsWin.Open("Wallpaper"); }), new MItem("Edit Widgets…", "", delegate { SettingsWin.Open("Widgets"); }), new MItem("Show Widgets", "", delegate { Conf.Set("widgets", Conf.Get("widgets", "1") == "1" ? "0" : "1"); Widgets(); }) { Check = Conf.Get("widgets", "1") == "1" }, MItem.S, new MItem("Open Desktop in Finder", "", delegate { FinderWin.Open(Mine); }) }.Where(z => z != null).ToArray()).ShowAt(p.X + ((Point)W.Tag).X, p.Y + ((Point)W.Tag).Y);
        }

        // Files run down the right-hand side, newest column to the left, as on a Mac.
        void Files()
        {
            files.Children.Clear(); tiles.Clear(); var l = new List<FI>(); foreach (string d in new[] { Mine, All }) try { l.AddRange(FI.In(d)); } catch { } l = l.OrderBy(z => z.Dir ? 0 : z.Name.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase) ? 2 : 1).ThenBy(z => z.Shown).ToList(); var at_ = Seats(l);
            foreach (var f in l.OrderBy(z => at_[z.Path][0]).ThenBy(z => at_[z.Path][1]))
            {
                var t = new Tile(f, 64, true) { Tag = at_[f.Path] }; var xy = Corner(at_[f.Path]); Canvas.SetLeft(t, xy.X); Canvas.SetTop(t, xy.Y); tiles.Add(t); files.Children.Add(t); Point at = new Point(); bool armed = false, late = false, lateCtrl = false; var g = f; t.MouseLeftButtonUp += delegate { bool z = late && armed; late = armed = false; t.ReleaseMouseCapture(); if (z) Pick(t, lateCtrl, false); };
                t.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; Pop.CloseAll(); Front(); bool ct = (Keyboard.Modifiers & ModifierKeys.Control) != 0, sh = (Keyboard.Modifiers & ModifierKeys.Shift) != 0; /* one of several: they stay selected, so that all can be dragged */ lateCtrl = ct; late = !sh && (ct || sel.Count > 1) && sel.Contains(g.Path); if (!late) Pick(t, ct, sh); at = e.GetPosition(cv); armed = true; if (e.ClickCount == 2) { armed = false; g.Open(); } else /* so that a quick pull does not lose it */ t.CaptureMouse(); };
                t.MouseMove += delegate(object o, MouseEventArgs e) { if (!armed || e.LeftButton != MouseButtonState.Pressed || !Carry.Far(e.GetPosition(cv) - at)) return; armed = late = false; t.ReleaseMouseCapture(); grip = at; Carry.Begin(t, sel.Contains(g.Path) ? Picked.Select(z => z.Path).ToArray() : new[] { g.Path }, g.Path); };
                t.MouseRightButtonUp += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; Front(); if (!sel.Contains(g.Path)) Pick(t, false, false); var p = e.GetPosition(W); Pop.Menu(FileOps.Menu(Picked, delegate { Front(); t.Rename(); })).ShowAt(p.X + ((Point)W.Tag).X, p.Y + ((Point)W.Tag).Y); };
                if (g.Dir)
                {
                    // Not onto itself: then it is only being put somewhere else on the desktop.
                    t.AllowDrop = true; DragEventHandler over = delegate(object o, DragEventArgs e) { var d = Carry.Files(e); if (d == null || Carry.Inside(g.Path, d)) return; e.Handled = true; e.Effects = Carry.What(e, d, g.Path); Carry.Light(e.Effects != DragDropEffects.None ? t : null); };
                    t.DragEnter += over; t.DragOver += over; t.DragLeave += delegate { Carry.Light(null); }; t.Drop += delegate(object o, DragEventArgs e) { var d = Carry.Files(e); if (d != null && !Carry.Inside(g.Path, d)) Carry.Drop(e, d, g.Path); };
                }
            }
            sel.RemoveWhere(z => !tiles.Any(t => string.Equals(t.F.Path, z, StringComparison.OrdinalIgnoreCase))); Paint();
        }

        [StructLayout(LayoutKind.Sequential)] class MEM { public uint len = 64, load; public ulong total, avail, a, b, c, d, e; }
        [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx([In, Out] MEM m);
        [DllImport("kernel32.dll")] static extern bool GetSystemTimes(out long i, out long k, out long u);
        static long li, lt; static double Cpu() { long i, k, u; GetSystemTimes(out i, out k, out u); double r = lt == 0 || k + u == lt ? 0 : 1 - (i - li) / (double)(k + u - lt); li = i; lt = k + u; return Math.Max(0, Math.Min(1, r)); }

        Border Card(double x, double y, double cw, double ch, UIElement body, Action click)
        {
            var g = new Grid { Width = cw, Height = ch }; var cr = new CornerRadius(22); /* drawn once and kept, so the ticking clock does not redraw the shadow and glass */ var under = new Grid { CacheMode = new BitmapCache(App.S), IsHitTestVisible = false }; g.Children.Add(under); under.Children.Add(new Border { CornerRadius = cr, Background = UI.WallGlass(x, y, cw, ch), Effect = new DropShadowEffect { BlurRadius = 26, ShadowDepth = 5, Direction = 270, Opacity = .16 } }); under.Children.Add(new Border { CornerRadius = cr, Background = UI.Veil(new Rect(x, y, cw, ch)) }); under.Children.Add(new Border { CornerRadius = cr, Background = UI.Gleam, BorderBrush = UI.Edge, BorderThickness = new Thickness(1) }); g.Children.Add(body);
            var b = new Border { Child = g, Background = Brushes.Transparent }; bool dn = false; b.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; dn = Pop.Current == null; Pop.CloseAll(); None(); g.Opacity = .82; }; b.MouseLeave += delegate { g.Opacity = 1; dn = false; }; b.MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; g.Opacity = 1; if (dn) click(); dn = false; }; Canvas.SetLeft(b, x); Canvas.SetTop(b, y); wid.Children.Add(b); return b;
        }
        // The widgets there are, in the order Settings shows them. The user's own list is kept in "widgetlist".
        public static readonly string[] Kinds = { "Clock", "Date", "Computer", "Calendar", "Note", "Photo", "Battery" };
        public static List<string> Chosen { get { return Conf.Get("widgetlist", "Clock,Date,Computer").Split(',').Where(z => Kinds.Contains(z)).Distinct().ToList(); } }
        public static void Choose(string k, bool on) { var l = Chosen; l.Remove(k); if (on) l.Add(k); Conf.Set("widgetlist", string.Join(",", l)); if (on) Conf.Set("widgets", "1"); App.Rewidget(); }
        static void Earlier(string k, int by) { var l = Chosen; int i = l.IndexOf(k), j = i + by; if (i < 0 || j < 0 || j >= l.Count) return; l[i] = l[j]; l[j] = k; Conf.Set("widgetlist", string.Join(",", l)); App.Rewidget(); }
        void WidgetMenu(string kind, Point p)
        {
            var m = new List<MItem>(); bool dig = Conf.Get("clockface", "analog") == "digital"; Action<string> face = f => { Conf.Set("clockface", f); App.Rewidget(); };
            if (kind == "Clock") { m.Add(new MItem("Analog", "", delegate { face("analog"); }) { Check = !dig }); m.Add(new MItem("Digital", "", delegate { face("digital"); }) { Check = dig }); m.Add(MItem.S); } if (kind == "Note") { m.Add(new MItem("Edit Note…", "", EditNote)); m.Add(MItem.S); } if (kind == "Photo") { m.Add(new MItem("Choose Photo…", "", PickPhoto)); m.Add(MItem.S); }
            var l = Chosen; if (l.IndexOf(kind) > 0) m.Add(new MItem("Move Earlier", "", delegate { Earlier(kind, -1); })); if (l.IndexOf(kind) < l.Count - 1) m.Add(new MItem("Move Later", "", delegate { Earlier(kind, 1); })); m.Add(new MItem("Remove Widget", "", delegate { Choose(kind, false); })); var left = Kinds.Where(z => !l.Contains(z)).ToList(); if (left.Count > 0) m.Add(MItem.S); foreach (string z in left) { string k = z; m.Add(new MItem("Add " + k, "", delegate { Choose(k, true); })); } Pop.Menu(m.ToArray()).ShowAt(p.X + ((Point)W.Tag).X, p.Y + ((Point)W.Tag).Y);
        }
        public static void PickPhoto() { var f = new Microsoft.Win32.OpenFileDialog { Title = "Choose a photo for the widget", Filter = "Pictures|*.jpg;*.jpeg;*.png;*.bmp" }; if (f.ShowDialog() == true) { Conf.Set("widgetphoto", f.FileName); App.Rewidget(); } }
        static string NoteFile { get { return System.IO.Path.Combine(Conf.Dir, "note.txt"); } }
        static string NoteText { get { try { return !App.Test && File.Exists(NoteFile) ? File.ReadAllText(NoteFile) : ""; } catch { return ""; } } }
        public static void EditNote()
        {
            var sp = new StackPanel { Margin = new Thickness(20, 44, 20, 20) }; var t = UI.T("Note", 16, UI.Text, FontWeights.Bold); t.Margin = new Thickness(2, 0, 0, 10); sp.Children.Add(t); var tb = new TextBox { Text = NoteText, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, Height = 170, FontSize = UI.Size(13), FontFamily = UI.Font, Padding = new Thickness(8), Background = UI.B(UI.Dark ? "#1E1F23" : "#FFFFFF"), Foreground = UI.Text, CaretBrush = UI.Text, BorderBrush = UI.Line, VerticalScrollBarVisibility = ScrollBarVisibility.Auto }; sp.Children.Add(tb);
            var w = Dialogs.Panel(sp, 360, true); w.Title = "Note"; w.Closed += delegate { try { File.WriteAllText(NoteFile, tb.Text); } catch (Exception e) { Conf.Log(e); } App.Rewidget(); }; tb.Focus(); tb.CaretIndex = tb.Text.Length;
        }

        // On a dark wallpaper the widgets are dark glass with white words, whatever the rest looks like. White cards would glare there.
        public void Widgets()
        {
            bool was = UI.Dark, dark = was; if (!was) { double lo, hi; UI.Lights(new Rect(26, 48, 344, 420), out lo, out hi); dark = (lo + hi) / 2 < 128; }
            UI.Dark = dark; try { Fill(); } finally { UI.Dark = was; }
            var t = tick; if (t != null) tick = delegate { bool w = UI.Dark; UI.Dark = dark; try { t(); } finally { UI.Dark = w; } };
        }
        void Fill()
        {
            wid.Children.Clear(); tick = null; if (!scr.Primary || Conf.Get("widgets", "1") != "1") return; const double A = 164, G = 16; var ic = System.Globalization.CultureInfo.InvariantCulture; Action every = null; double x0 = 26 + App.DockAt(0), y0 = 48; bool half = false;
            Action<string> run = nme => { var c = Apps.All.FirstOrDefault(z => z.Name == nme); if (c != null) c.Launch(); };
            // Small widgets sit two to a row and wide ones take a whole row; a full column continues to the right.
            Func<bool, double, Point> place = (wide, tall) => { if (wide && half) { half = false; y0 += A + G; } if (y0 + tall > h - 110 && !half) { x0 += A * 2 + G * 2; y0 = 48; } var p = new Point(half ? x0 + A + G : x0, y0); if (wide) y0 += tall + G; else { if (half) y0 += A + G; half = !half; } return p; };
            foreach (string kind in Chosen)
            {
                if (kind == "Clock" && Conf.Get("clockface", "analog") == "digital")
                {
                    // A breath of the colour of the sky at this hour, big numbers, and a line that fills up with the seconds.
                    var v = new Border { CornerRadius = new CornerRadius(22) }; var g = new Grid { Margin = new Thickness(17, 14, 17, 17) }; v.Child = g; var day = UI.T("", 12, UI.Text, FontWeights.Bold); day.VerticalAlignment = VerticalAlignment.Top; day.Opacity = .9; var ap = UI.T("", 12, UI.Text, FontWeights.Bold); ap.VerticalAlignment = VerticalAlignment.Top; ap.HorizontalAlignment = HorizontalAlignment.Right; ap.Opacity = .9;
                    var hm = UI.T("", 54, UI.Text, FontWeights.SemiBold); hm.Margin = new Thickness(0, 2, 0, 0); var fit = new Viewbox { Child = hm, StretchDirection = StretchDirection.DownOnly, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }; var rail = new Border { Height = 5, CornerRadius = new CornerRadius(2.5), Background = UI.B(UI.Dark ? "#33FFFFFF" : "#22000000"), VerticalAlignment = VerticalAlignment.Bottom }; var fill = new Border { Height = 5, Width = 5, CornerRadius = new CornerRadius(2.5), Background = UI.Text, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Bottom }; foreach (UIElement u in new UIElement[] { day, ap, fit, rail, fill }) g.Children.Add(u);
                    int sky = -1; Put(kind, place(false, A), A, A, v, () => run("Clock")); every += delegate
                    {
                        var n = DateTime.Now; string s = n.ToString("h:mm", ic); if (hm.Text != s) { hm.Text = s; ap.Text = n.ToString("tt", ic); day.Text = n.ToString("ddd d MMM", ic); } int k = n.Hour < 5 || n.Hour >= 20 ? 0 : n.Hour < 8 ? 1 : n.Hour < 17 ? 2 : 3; if (k != sky) { sky = k; v.Background = new LinearGradientBrush(Icons.C(new[] { "#0E4A55C8", "#0EF0705A", "#0E3FA0FF", "#0E8A5CE0" }[k]), Icons.C(new[] { "#0E8A6CF0", "#0EE89A3C", "#0E3FC9F0", "#0EE0705E" }[k]), 65); }
                        double to = 5 + 125 * n.Second / 59.0; if (App.Light || App.Test || to < fill.Width) { fill.BeginAnimation(FrameworkElement.WidthProperty, null); fill.Width = to; } else { var a = new DoubleAnimation(to, TimeSpan.FromMilliseconds(260)) { EasingFunction = new QuadraticEase() }; Timeline.SetDesiredFrameRate(a, 30); fill.BeginAnimation(FrameworkElement.WidthProperty, a); }
                    };
                }
                else if (kind == "Clock")
                {
                    var face = new Canvas { Width = A, Height = A }; var dial = new Ellipse { Width = 132, Height = 132, Fill = UI.B(UI.Dark ? "#1CFFFFFF" : "#70FFFFFF") }; Canvas.SetLeft(dial, 16); Canvas.SetTop(dial, 16); face.Children.Add(dial);
                    for (int i = 1; i <= 12; i++) { double a = i * Math.PI / 6; var t = UI.T(i.ToString(), 13, UI.Text, FontWeights.SemiBold); t.Measure(new Size(50, 50)); Canvas.SetLeft(t, 82 + 53 * Math.Sin(a) - t.DesiredSize.Width / 2); Canvas.SetTop(t, 82 - 53 * Math.Cos(a) - t.DesiredSize.Height / 2); face.Children.Add(t); }
                    Func<double, double, Brush, Line> hand = (len, th, br) => { var l = new Line { X1 = 82, Y1 = 82 + (th < 2 ? 10 : 0), X2 = 82, Y2 = 82 - len, Stroke = br, StrokeThickness = th, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, RenderTransform = new RotateTransform(0, 82, 82) }; face.Children.Add(l); return l; }; var hh = hand(32, 4.5, UI.Text); var mm = hand(47, 3.5, UI.Text); var ss = hand(50, 1.4, UI.B("#FF9500")); ss.Visibility = App.Light ? Visibility.Hidden : Visibility.Visible; var pin = new Ellipse { Width = 7, Height = 7, Fill = UI.B("#FF9500") }; Canvas.SetLeft(pin, 78.5); Canvas.SetTop(pin, 78.5); face.Children.Add(pin);
                    Put(kind, place(false, A), A, A, face, () => run("Clock")); every += delegate { var n = DateTime.Now; ((RotateTransform)hh.RenderTransform).Angle = (n.Hour % 12 + n.Minute / 60.0) * 30; ((RotateTransform)mm.RenderTransform).Angle = (n.Minute + n.Second / 60.0) * 6; ((RotateTransform)ss.RenderTransform).Angle = n.Second * 6; };
                }
                else if (kind == "Date")
                {
                    var v = Sheet(); var g = new Grid { Margin = new Thickness(16, 13, 16, 14) }; v.Child = g; var wd = UI.T("", 14, UI.B(UI.Dark ? "#FF5A50" : "#D3261B"), FontWeights.Bold); wd.VerticalAlignment = VerticalAlignment.Top; var mo = UI.T("", 14, UI.Sub, FontWeights.SemiBold); mo.VerticalAlignment = VerticalAlignment.Top; mo.HorizontalAlignment = HorizontalAlignment.Right; var dn = UI.T("", 74, UI.Text, FontWeights.SemiBold); dn.HorizontalAlignment = HorizontalAlignment.Center; dn.Margin = new Thickness(0, 0, 0, 9); var week = new System.Windows.Controls.Primitives.UniformGrid { Columns = 7, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(-4, 0, -4, 0) }; foreach (UIElement u in new UIElement[] { wd, mo, dn, week }) g.Children.Add(u);
                    var at = place(false, A); Put(kind, at, A, A, v, () => CalendarPop.Make().ShowAt(at.X + ((Point)W.Tag).X, at.Y + A + 8 + ((Point)W.Tag).Y)); every += delegate
                    {
                        var n = DateTime.Now; string s = n.Day.ToString(); if (dn.Text == s) return; wd.Text = n.ToString("ddd", ic).ToUpperInvariant(); dn.Text = s; mo.Text = n.ToString("MMM", ic); week.Children.Clear();
                        for (int q = 0; q < 7; q++) { bool now = q == (int)n.DayOfWeek; var c = new Grid { Height = 19 }; if (now) c.Children.Add(new Ellipse { Width = 19, Height = 19, Fill = UI.B("#FF3B30") }); var t = UI.T("SMTWTFS".Substring(q, 1), 10, now ? Brushes.White : UI.Sub, FontWeights.SemiBold); t.FontSize = 12.25; t.HorizontalAlignment = HorizontalAlignment.Center; c.Children.Add(t); week.Children.Add(c); }
                    };
                }
                else if (kind == "Computer")
                {
                    var sys = new Grid { Margin = new Thickness(14, 0, 14, 0) }; var arcs = new System.Windows.Shapes.Path[3]; var pc = new TextBlock[3]; string[] nm = { "CPU", "Memory", "Disk" }, cl = { "#30D158", "#0A84FF", "#FF9F0A" };
                    for (int i = 0; i < 3; i++) { sys.ColumnDefinitions.Add(new ColumnDefinition()); var c = new Canvas { Width = 72, Height = 72, HorizontalAlignment = HorizontalAlignment.Center }; c.Children.Add(new Ellipse { Width = 72, Height = 72, Stroke = UI.B(UI.Dark ? "#26FFFFFF" : "#18000000"), StrokeThickness = 7 }); arcs[i] = new System.Windows.Shapes.Path { Stroke = UI.B(cl[i]), StrokeThickness = 7, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round }; c.Children.Add(arcs[i]); pc[i] = UI.T("", 15, UI.Text, FontWeights.SemiBold); pc[i].Width = 72; pc[i].TextAlignment = TextAlignment.Center; Canvas.SetTop(pc[i], 25); c.Children.Add(pc[i]); var v = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; v.Children.Add(c); var t = UI.T(nm[i], 11.5, UI.Sub, FontWeights.Medium); t.HorizontalAlignment = HorizontalAlignment.Center; t.Margin = new Thickness(0, 8, 0, 0); v.Children.Add(t); Grid.SetColumn(v, i); sys.Children.Add(v); }
                    Put(kind, place(true, 130), A * 2 + G, 130, sys, () => run("Task Manager")); int beatN = 0; every += delegate
                    {
                        if (beatN++ % 3 != 0) return;
                        var m = new MEM(); GlobalMemoryStatusEx(m); double dk = 0; try { var d = new DriveInfo(System.IO.Path.GetPathRoot(Environment.SystemDirectory)); dk = 1 - d.AvailableFreeSpace / (double)d.TotalSize; } catch { } double[] q = { Cpu(), m.load / 100.0, dk };
                        for (int i = 0; i < 3; i++) { double a = Math.Max(.01, Math.Min(.995, q[i])) * 2 * Math.PI; var e = new Point(36 + 32.5 * Math.Sin(a), 36 - 32.5 * Math.Cos(a)); arcs[i].Data = new PathGeometry(new[] { new PathFigure(new Point(36, 3.5), new[] { new ArcSegment(e, new Size(32.5, 32.5), 0, a > Math.PI, SweepDirection.Clockwise, true) }, false) }); pc[i].Text = Math.Round(q[i] * 100) + "%"; }
                    };
                }
                else if (kind == "Calendar")
                {
                    var sheet = Sheet(); var v = new StackPanel { Margin = new Thickness(16, 13, 16, 10) }; sheet.Child = v; var day = DateTime.MinValue; var at = place(true, 236); Put(kind, at, A * 2 + G, 236, sheet, () => CalendarPop.Make().ShowAt(at.X + ((Point)W.Tag).X, at.Y + 244 + ((Point)W.Tag).Y));
                    every += delegate
                    {
                        if (day == DateTime.Today) return; day = DateTime.Today; v.Children.Clear(); var hd = new Grid { Margin = new Thickness(13, 0, 13, 7) }; hd.Children.Add(UI.T(day.ToString("MMMM", ic), 19, UI.B(UI.Dark ? "#FF5A50" : "#D3261B"), FontWeights.Bold)); var yr = UI.T(day.Year.ToString(), 19, UI.Sub, FontWeights.SemiBold); yr.HorizontalAlignment = HorizontalAlignment.Right; hd.Children.Add(yr); v.Children.Add(hd); var g = new System.Windows.Controls.Primitives.UniformGrid { Columns = 7 }; v.Children.Add(g); var first = new DateTime(day.Year, day.Month, 1); int skip = (int)first.DayOfWeek, count = DateTime.DaysInMonth(day.Year, day.Month); double rh = 170.0 / ((skip + count + 6) / 7 + 1);
                        foreach (string z in "S M T W T F S".Split(' ')) { var q = UI.T(z, 11, UI.Sub, FontWeights.SemiBold); q.HorizontalAlignment = HorizontalAlignment.Center; g.Children.Add(new Border { Height = rh, Child = q }); } for (int i = 0; i < skip; i++) g.Children.Add(new Border());
                        for (int i = 1; i <= count; i++) { bool now = i == day.Day; var c = new Grid { Height = rh }; if (now) c.Children.Add(new Ellipse { Width = Math.Min(rh, 25), Height = Math.Min(rh, 25), Fill = UI.B("#FF3B30") }); bool off = (skip + i - 1) % 7 == 0 || (skip + i - 1) % 7 == 6; var q = UI.T(i.ToString(), 11.5, now ? Brushes.White : off ? UI.Sub : UI.Text, now ? FontWeights.Bold : FontWeights.Medium); q.HorizontalAlignment = HorizontalAlignment.Center; c.Children.Add(q); g.Children.Add(c); }
                    };
                }
                else if (kind == "Note")
                {
                    var v = new Grid(); string s = NoteText.Trim(); var t = UI.T("Note", 13, UI.B(UI.Dark ? "#FFD84D" : "#7A5900"), FontWeights.Bold); t.VerticalAlignment = VerticalAlignment.Top; t.Margin = new Thickness(18, 15, 0, 0); v.Children.Add(t); var b = UI.T(s == "" ? "Click to write something here." : s, 13, s == "" ? UI.Sub : UI.Text); b.TextWrapping = TextWrapping.Wrap; b.VerticalAlignment = VerticalAlignment.Top; b.Margin = new Thickness(18, 44, 16, 14); v.Children.Add(b); Put(kind, place(true, A), A * 2 + G, A, v, EditNote);
                }
                else if (kind == "Photo")
                {
                    string f = Conf.Get("widgetphoto", ""); FrameworkElement v = null; if (File.Exists(f)) try { var i = new BitmapImage(); i.BeginInit(); i.CacheOption = BitmapCacheOption.OnLoad; i.DecodePixelWidth = (int)(520 * App.S); i.UriSource = new Uri(f); i.EndInit(); i.Freeze(); v = new Border { CornerRadius = new CornerRadius(22), Background = new ImageBrush(i) { Stretch = Stretch.UniformToFill } }; } catch { }
                    if (v == null) { var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; var gl = UI.G(0xE91B, 34, UI.Sub); gl.Margin = new Thickness(0, 0, 0, 8); sp.Children.Add(gl); var t = UI.T("Click to choose a photo", 13, UI.Sub); t.HorizontalAlignment = HorizontalAlignment.Center; sp.Children.Add(t); v = sp; } Put(kind, place(true, 200), A * 2 + G, 200, v, delegate { if (File.Exists(f)) Viewer.Open(f); else PickPhoto(); });
                }
                else if (kind == "Battery")
                {
                    var v = new StackPanel { Margin = new Thickness(18, 16, 14, 10) }; var a = UI.T("BATTERY", 12, UI.B(UI.Dark ? "#30D158" : "#1E9E3E"), FontWeights.Bold); var p = UI.T("", 40, UI.Text, FontWeights.SemiBold); var s = UI.T("", 13, UI.Sub); v.Children.Add(a); v.Children.Add(p); v.Children.Add(s); Put(kind, place(false, A), A, A, v, () => MenuBar.Raw("ms-settings:powersleep")); int bn = 0; every += delegate { if (bn++ % 15 != 0) return; var q = System.Windows.Forms.SystemInformation.PowerStatus; bool none = (q.BatteryChargeStatus & System.Windows.Forms.BatteryChargeStatus.NoSystemBattery) != 0; p.Text = none ? "AC" : Math.Round(q.BatteryLifePercent * 100) + "%"; s.Text = none ? "Plugged in" : q.PowerLineStatus == System.Windows.Forms.PowerLineStatus.Online ? "Charging" : "On battery"; };
                }
            }
            tick = every; if (tick != null) tick();
        }
        static Border Sheet() { return new Border { CornerRadius = new CornerRadius(22) }; }
        void Put(string kind, Point p, double cw, double ch, UIElement body, Action click) { var b = Card(p.X, p.Y, cw, ch, body, click); b.MouseRightButtonUp += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; WidgetMenu(kind, e.GetPosition(W)); }; }
    }

    // Black arrow with a white edge while ashikuOS runs. Windows' own pointer comes back on quit.
    static class Pointer
    {
        [DllImport("user32.dll")] static extern bool SetSystemCursor(IntPtr h, uint id);
        [DllImport("user32.dll")] static extern bool SystemParametersInfo(int a, int b, IntPtr c, int d);
        [DllImport("user32.dll")] static extern IntPtr CreateIconIndirect(ref II i);
        [StructLayout(LayoutKind.Sequential)] struct II { public bool icon; public int x, y; public IntPtr mask, color; }
        public static bool On { get { return Conf.Get("cursor", "1") == "1"; } }
        public static void Apply()
        {
            try
            {
                int px = (int)(32 * App.S); var v = new DrawingVisual(); var g = Geometry.Parse("M3,2 L3,20.2 L7.3,16.2 L10.3,23.2 L13.5,21.8 L10.5,15 L16.3,14.8 Z"); using (var d = v.RenderOpen()) { d.PushTransform(new ScaleTransform(App.S, App.S)); d.PushOpacity(.25); d.PushTransform(new TranslateTransform(.6, 1.2)); d.DrawGeometry(null, new Pen(Brushes.Black, 3.4) { LineJoin = PenLineJoin.Round }, g); d.Pop(); d.Pop(); d.DrawGeometry(Brushes.Black, new Pen(Brushes.White, 2.6) { LineJoin = PenLineJoin.Round }, g); d.DrawGeometry(Brushes.Black, null, g); }
                var r = new RenderTargetBitmap(px, px, 96, 96, PixelFormats.Pbgra32); r.Render(v); var c = new FormatConvertedBitmap(r, PixelFormats.Bgra32, null, 0); var b = new byte[px * px * 4]; c.CopyPixels(b, px * 4, 0);
                using (var bm = new System.Drawing.Bitmap(px, px, System.Drawing.Imaging.PixelFormat.Format32bppArgb)) using (var mk = new System.Drawing.Bitmap(px, px, System.Drawing.Imaging.PixelFormat.Format1bppIndexed))
                { var l = bm.LockBits(new System.Drawing.Rectangle(0, 0, px, px), System.Drawing.Imaging.ImageLockMode.WriteOnly, bm.PixelFormat); Marshal.Copy(b, 0, l.Scan0, b.Length); bm.UnlockBits(l); var i = new II { icon = false, x = (int)(3 * App.S), y = (int)(2 * App.S), mask = mk.GetHbitmap(), color = bm.GetHbitmap(System.Drawing.Color.FromArgb(0)) }; IntPtr h = CreateIconIndirect(ref i); N.DeleteObject(i.mask); N.DeleteObject(i.color); if (h != IntPtr.Zero) SetSystemCursor(h, 32512); }
            }
            catch (Exception e) { Conf.Log(e); }
        }
        public static void Restore() { SystemParametersInfo(0x57, 0, IntPtr.Zero, 0); }
    }
}
