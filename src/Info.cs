using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using P = System.IO.Path;

namespace AshikuOS
{
    // Get Info, in the manner of a Mac: one narrow window per thing, with parts that fold.
    static class Info
    {
        [DllImport("shlwapi.dll", CharSet = CharSet.Unicode)] static extern int AssocQueryStringW(int flags, int what, string assoc, string extra, StringBuilder o, ref int n);
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern bool SHObjectProperties(IntPtr h, uint t, string n, string p);
        static readonly Dictionary<string, Window> open = new Dictionary<string, Window>(StringComparer.OrdinalIgnoreCase);
        static double Grown(double x) { return Math.Round(x * (1 + .125 * Math.Max(0, Lettering.Step))); } static double Wide { get { return Grown(300); } }

        // A disk is marked hidden by Windows, so FI.Of does not give it.
        public static FI Item(string p) { var f = FI.Of(p, true); if (f != null) return f; try { var d = new DirectoryInfo(p); return d.Exists ? new FI { Path = p, Name = d.Name, Dir = true, Mod = d.LastWriteTime } : null; } catch (Exception) { return null; } }
        static bool Disk(FI f) { return f.Path != null && f.Path.Length <= 3 && f.Path.Length > 1 && f.Path[1] == ':'; }
        static string When(DateTime t) { return t.Year < 1971 ? "--" : t.ToString("d MMM yyyy 'at' h:mm tt", CultureInfo.InvariantCulture); }
        static string Exact(long n) { return new FI { Size = n }.SizeText + (n < 1000 ? "" : " (" + n.ToString("N0", CultureInfo.InvariantCulture) + " bytes)"); }
        static string Opener(string name) { try { var o = new StringBuilder(260); int n = o.Capacity; string e = P.GetExtension(name); return e != "" && AssocQueryStringW(0, 4, e, null, o, ref n) == 0 ? o.ToString() : ""; } catch (Exception) { return ""; } }

        public static List<string[]> Facts(FI f)
        {
            var r = new List<string[]>(); Action<string, string> add = (a, b) => { if (!string.IsNullOrEmpty(b)) r.Add(new[] { a, b }); };
            if (Disk(f)) { var d = new DriveInfo(f.Path); add("Kind", d.DriveType == DriveType.Removable ? "Removable disk" : d.DriveType == DriveType.Network ? "Network disk" : "Disk"); if (d.IsReady) { add("Format", d.DriveFormat); Func<long, string> z = n => new FI { Size = n }.SizeText; add("Capacity", z(d.TotalSize)); add("Available", z(d.AvailableFreeSpace)); add("Used", z(d.TotalSize - d.TotalFreeSpace)); } return r; }
            add("Kind", f.Kind); add("Size", f.Dir ? "Calculating…" : Exact(f.Size)); add("Where", P.GetDirectoryName(f.Path.TrimEnd('\\'))); FileSystemInfo i = f.Dir ? (FileSystemInfo)new DirectoryInfo(f.Path) : new FileInfo(f.Path); add("Created", When(i.CreationTime)); add("Modified", When(i.LastWriteTime)); if (!f.Dir) add("Opened", When(i.LastAccessTime)); return r;
        }
        static List<string[]> More(FI f)
        {
            var r = new List<string[]>(); if (f.Dir) return r; string e = P.GetExtension(f.Name).ToLowerInvariant(); try
            {
                if (new[] { ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp", ".tif", ".tiff", ".heic", ".ico" }.Contains(e)) using (var s = new FileStream(f.Path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) { var b = BitmapDecoder.Create(s, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None).Frames[0]; r.Add(new[] { "Dimensions", b.PixelWidth + " × " + b.PixelHeight }); }
                if (e == ".exe" || e == ".dll") { var v = System.Diagnostics.FileVersionInfo.GetVersionInfo(f.Path); foreach (var x in new[] { new[] { "Version", v.FileVersion }, new[] { "Maker", v.CompanyName }, new[] { "Copyright", v.LegalCopyright } }) if (!string.IsNullOrWhiteSpace(x[1])) r.Add(new[] { x[0], x[1].Trim() }); }
                if (e == ".lnk") { dynamic sh = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")); string t = sh.CreateShortcut(f.Path).TargetPath; if (!string.IsNullOrEmpty(t)) r.Add(new[] { "Original", t }); }
            }
            catch (Exception) { } return r;
        }
        // Adds up everything in folders. Links to other places are not followed, so nothing is counted twice.
        public static void Measure(IEnumerable<string> l, Func<bool> stop, Action<long, long> say, out long bytes, out long files)
        {
            bytes = files = 0; var todo = new Stack<string>(l); int last = Environment.TickCount; while (todo.Count > 0 && !stop())
            {
                string p = todo.Pop(); try { if (!Directory.Exists(p)) { bytes += new FileInfo(p).Length; files++; continue; } foreach (var i in new DirectoryInfo(p).EnumerateFileSystemInfos()) { if (stop()) return; if ((i.Attributes & FileAttributes.ReparsePoint) != 0 && i is DirectoryInfo) continue; var f = i as FileInfo; if (f == null) todo.Push(i.FullName); else { bytes += f.Length; files++; } } } catch (Exception) { }
                if (say != null && Environment.TickCount - last > 300) { last = Environment.TickCount; say(bytes, files); }
            }
        }
        public static bool Flag(string p, FileAttributes a, bool on) { try { var z = File.GetAttributes(p); File.SetAttributes(p, on ? z | a : z & ~a); return true; } catch (Exception e) { Conf.Log(e); return false; } }

        static ImageSource Drive() { return Icons.Draw(d => { d.DrawRoundedRectangle(UI.B("#22000000"), null, new Rect(11, 40, 106, 58), 13, 13); d.DrawRoundedRectangle(Icons.Grad("#F2F3F6", "#B9BDC7"), new Pen(UI.B("#40000000"), 1), new Rect(12, 36, 104, 56), 12, 12); d.DrawRoundedRectangle(Icons.Grad("#D5D8DF", "#9CA1AD"), null, new Rect(12, 68, 104, 24), 10, 10); d.DrawEllipse(UI.B("#30C04F"), null, new Point(102, 80), 3.6, 3.6); for (int i = 0; i < 6; i++) d.DrawRectangle(UI.B("#55000000"), null, new Rect(24 + i * 7, 76, 2.4, 8)); }, 128); }
        static TextBlock Txt(string s, Brush b, FontWeight w) { var t = UI.T(s, 11.5, b, w); t.TextWrapping = TextWrapping.Wrap; t.TextTrimming = TextTrimming.None; return t; }
        static TextBlock Row(Panel to, string a, string b)
        {
            var g = new Grid { Margin = new Thickness(0, 1.5, 0, 1.5) }; g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Grown(92)) }); g.ColumnDefinitions.Add(new ColumnDefinition()); var x = Txt(a + ":", UI.Sub, FontWeights.Normal); x.HorizontalAlignment = HorizontalAlignment.Right; x.VerticalAlignment = VerticalAlignment.Top; x.Margin = new Thickness(0, 0, 7, 0); g.Children.Add(x); var y = Txt(b, UI.Text, FontWeights.Normal); Grid.SetColumn(y, 1); g.Children.Add(y); to.Children.Add(g); return y;
        }
        static FrameworkElement Tick(string t, bool on, Func<bool, bool> set)
        {
            var mark = new System.Windows.Shapes.Path { Data = Geometry.Parse("M1,4.5 L4,7.5 L9,1.5"), Stroke = Brushes.White, StrokeThickness = 1.7, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }; var box = new Border { Width = 16, Height = 16, CornerRadius = new CornerRadius(4), BorderThickness = new Thickness(1), Child = mark }; Action draw = delegate { box.Background = on ? UI.Blue : UI.B(UI.Dark ? "#3A3B41" : "#FFFFFF"); box.BorderBrush = on ? UI.Blue : UI.B(UI.Dark ? "#6A6B72" : "#B8B9BF"); mark.Visibility = on ? Visibility.Visible : Visibility.Hidden; }; draw();
            var s = new StackPanel { Orientation = Orientation.Horizontal, Background = Brushes.Transparent, Margin = new Thickness(Grown(92), 4, 0, 0), HorizontalAlignment = HorizontalAlignment.Left }; s.Children.Add(box); var l = UI.T(t, 11.5, UI.Text); l.Margin = new Thickness(7, 0, 0, 0); s.Children.Add(l); UI.Click(s, delegate { if (set(!on)) { on = !on; draw(); } else System.Media.SystemSounds.Beep.Play(); }); return s;
        }
        static Border Pill(string t, Action a) { var b = new Border { Padding = new Thickness(11, 2, 11, 3), CornerRadius = new CornerRadius(6), Background = UI.B(UI.Dark ? "#4A4B52" : "#E1E2E6"), Child = UI.T(t, 11.5, UI.Text) }; UI.Click(b, a); return b; }
        // A part with a title that folds away. Which ones are folded is remembered.
        static StackPanel Part(Panel to, string name)
        {
            string key = "info-" + name.Split(' ')[0].ToLowerInvariant(); bool on = Conf.Get(key, "1") == "1"; to.Children.Add(new Rectangle { Height = 1, Fill = UI.Line }); var arrow = new System.Windows.Shapes.Path { Data = Geometry.Parse("M0,0 L8,0 L4,5 Z"), Fill = UI.Sub, VerticalAlignment = VerticalAlignment.Center, RenderTransformOrigin = new Point(.5, .5), Width = 8, Height = 5 }; var turn = new RotateTransform(on ? 0 : -90); arrow.RenderTransform = turn;
            var h = new StackPanel { Orientation = Orientation.Horizontal, Background = Brushes.Transparent, Margin = new Thickness(0, 7, 0, 7) }; h.Children.Add(arrow); var t = UI.T(name, 12, UI.Text, FontWeights.SemiBold); t.Margin = new Thickness(7, 0, 0, 0); h.Children.Add(t); to.Children.Add(h); var b = new StackPanel { Margin = new Thickness(0, 0, 0, 10), Visibility = on ? Visibility.Visible : Visibility.Collapsed }; to.Children.Add(b);
            UI.Click(h, delegate { on = !on; turn.Angle = on ? 0 : -90; b.Visibility = on ? Visibility.Visible : Visibility.Collapsed; Conf.Set(key, on ? "1" : "0"); }); return b;
        }

        public static void Show(string p) { var f = Item(p); if (f != null) Show(new List<FI> { f }); }
        public static Window Show(List<FI> l)
        {
            l = l.Where(x => x != null && x.Path != null).ToList(); if (l.Count == 0) return null; var f = l[0]; string key = string.Join("|", l.Select(x => x.Path)); Window w; if (open.TryGetValue(key, out w)) { if (w.WindowState == WindowState.Minimized) w.WindowState = WindowState.Normal; w.Activate(); return w; } bool many = l.Count > 1, disk = !many && Disk(f), gone = false;
            var sp = new StackPanel { Margin = new Thickness(16, 2, 16, 14) }; var head = new Grid { Margin = new Thickness(0, 0, 0, 12) }; head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(54) }); head.ColumnDefinitions.Add(new ColumnDefinition()); head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); var im = new Image { Width = 44, Height = 44, HorizontalAlignment = HorizontalAlignment.Left }; RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality); if (disk) im.Source = Drive(); else FileIcons.Set(f, im, 256); head.Children.Add(im);
            var nm = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; string shown = many ? l.Count + " items" : disk ? FinderWin.Vol(f.Path) : f.Shown; var n0 = UI.T(shown, 13, UI.Text, FontWeights.SemiBold); n0.TextWrapping = TextWrapping.Wrap; n0.MaxHeight = 40; nm.Children.Add(n0); if (!many && !disk) { var m0 = UI.T("Modified " + f.Mod.ToString("d MMM yyyy", CultureInfo.InvariantCulture), 11, UI.Sub); m0.Margin = new Thickness(0, 2, 0, 0); nm.Children.Add(m0); } Grid.SetColumn(nm, 1); head.Children.Add(nm); var sz = UI.T(many || f.Dir ? "" : f.SizeText, 12, UI.Text, FontWeights.SemiBold); sz.Margin = new Thickness(8, 0, 0, 0); Grid.SetColumn(sz, 2); head.Children.Add(sz); sp.Children.Add(head);
            TextBlock size = null; var gen = Part(sp, "General"); foreach (var x in many ? new List<string[]> { new[] { "Items", string.Join(", ", new[] { Tuple.Create(l.Count(q => q.Dir), "folder"), Tuple.Create(l.Count(q => !q.Dir), "file") }.Where(q => q.Item1 > 0).Select(q => q.Item1 + " " + q.Item2 + (q.Item1 == 1 ? "" : "s"))) }, new[] { "Size", "Calculating…" }, new[] { "Where", l.Select(q => P.GetDirectoryName(q.Path)).Distinct(StringComparer.OrdinalIgnoreCase).Count() == 1 ? P.GetDirectoryName(f.Path) : "Several places" } } : Facts(f)) { var t = Row(gen, x[0], x[1]); if (x[0] == "Size") size = t; }
            if (!many && !disk) { string p = f.Path; if (!f.Dir) gen.Children.Add(Tick("Locked", (File.GetAttributes(p) & FileAttributes.ReadOnly) != 0, v => Flag(p, FileAttributes.ReadOnly, v))); gen.Children.Add(Tick("Hidden", (File.GetAttributes(p) & FileAttributes.Hidden) != 0, v => { bool z = Flag(p, FileAttributes.Hidden, v); FinderWin.Changed(); App.FilesChanged(); return z; })); }
            if (disk) try { var d = new DriveInfo(f.Path); if (d.IsReady) { double u = 1 - d.TotalFreeSpace / (double)d.TotalSize; var bar = new Grid { Height = 9, Margin = new Thickness(0, 9, 0, 2) }; bar.Children.Add(new Border { CornerRadius = new CornerRadius(4.5), Background = UI.B(UI.Dark ? "#3A3B41" : "#DEDFE4") }); bar.Children.Add(new Border { CornerRadius = new CornerRadius(4.5), Background = UI.B(u > .9 ? "#FF453A" : "#0A7AFF"), HorizontalAlignment = HorizontalAlignment.Left, Width = Math.Max(9, (Wide - 32) * u) }); gen.Children.Add(bar); } } catch (Exception) { }
            if (!many) { var mo = More(f); if (mo.Count > 0) { var s = Part(sp, "More Info"); foreach (var x in mo) Row(s, x[0], x[1]); } }
            if (!many && !disk)
            {
                var s = Part(sp, "Name & Extension"); var tb = new TextBox { Text = f.Name, FontFamily = UI.Font, FontSize = UI.Size(11.5), Padding = new Thickness(5, 3, 5, 3), Background = UI.B(UI.Dark ? "#1E1F23" : "#FFFFFF"), Foreground = UI.Text, CaretBrush = UI.Text, BorderBrush = UI.Line }; s.Children.Add(tb); string was = f.Name; Action name = delegate { string n = tb.Text.Trim(); if (n == was) return; if (n == "" || n.IndexOfAny(P.GetInvalidFileNameChars()) >= 0 || Steps.There(P.Combine(P.GetDirectoryName(f.Path), n)) && !string.Equals(n, was, StringComparison.OrdinalIgnoreCase)) { tb.Text = was; System.Media.SystemSounds.Beep.Play(); return; } was = n; FileOps.Rename(f.Path, n); gone = true; if (open.TryGetValue(key, out w)) w.Close(); };
                tb.KeyDown += delegate(object o, KeyEventArgs e) { if (e.Key == Key.Enter) { e.Handled = true; name(); } }; if (!f.Dir) { var hint = UI.T("Press Enter to change the name", 10.5, UI.Sub); hint.Margin = new Thickness(1, 4, 0, 0); s.Children.Add(hint); }
                if (!f.Dir) { string with = Opener(f.Name); var ow = Part(sp, "Open with"); var g = new Grid(); g.Children.Add(UI.T(with == "" ? "No app chosen" : with, 11.5, UI.Text)); var c = Pill("Change…", delegate { FileOps.OpenWith(f.Path); }); c.HorizontalAlignment = HorizontalAlignment.Right; g.Children.Add(c); ow.Children.Add(g); }
                var pv = new Image { MaxHeight = 150, MaxWidth = Wide - 60, HorizontalAlignment = HorizontalAlignment.Center }; RenderOptions.SetBitmapScalingMode(pv, BitmapScalingMode.HighQuality); FileIcons.Set(f, pv, 256); if (!f.Dir) { var s2 = Part(sp, "Preview"); s2.Children.Add(pv); }
            }
            if (!many) { var b = Pill("More in Windows…", delegate { SHObjectProperties(IntPtr.Zero, 2, f.Path, null); }); b.HorizontalAlignment = HorizontalAlignment.Left; b.Margin = new Thickness(0, 4, 0, 0); b.ToolTip = "Security, sharing and details, in the window of Windows itself"; sp.Children.Add(b); }
            var all = new DockPanel(); var title = UI.T(shown + " Info", 12.5, UI.Text, FontWeights.SemiBold); title.HorizontalAlignment = HorizontalAlignment.Center; title.Margin = new Thickness(76, 11, 30, 11); DockPanel.SetDock(title, System.Windows.Controls.Dock.Top); all.Children.Add(title); all.Children.Add(new ScrollViewer { Content = sp, MaxHeight = UI.PH - 170, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
            w = Dialogs.Panel(all, Wide, true); w.Title = shown + " Info"; open[key] = w; int k = open.Count - 1; if (!App.Test && k > 0) { w.Left += k % 8 * 26; w.Top += k % 8 * 26; } w.Closed += delegate { gone = true; open.Remove(key); };
            if (size != null && (many || f.Dir) && !disk) { var ui = w.Dispatcher; var ps = l.Select(x => x.Path).ToList(); Action<long, long, bool> say = (b, c, end) => ui.BeginInvoke((Action)delegate { if (gone) return; size.Text = (b == 0 && c == 0 ? "Empty" : Exact(b) + " for " + c.ToString("N0", CultureInfo.InvariantCulture) + (c == 1 ? " file" : " files")) + (end ? "" : " …"); sz.Text = new FI { Size = b }.SizeText; }); var t = new Thread(delegate() { long b, c; Measure(ps, () => gone, (x, y) => say(x, y, false), out b, out c); if (!gone) say(b, c, true); }) { IsBackground = true, Priority = ThreadPriority.BelowNormal }; t.Start(); }
            return w;
        }
    }
}
