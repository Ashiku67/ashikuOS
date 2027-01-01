using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;

namespace AshikuOS
{
    class FI
    {
        public string Path, Name; public bool Dir, Hid, Head; public long Size; public DateTime Mod; public AppInfo App;
        public string Shown { get { return Path != null && (Name.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase) || Name.EndsWith(".url", StringComparison.OrdinalIgnoreCase)) ? Name.Substring(0, Name.Length - 4) : Name; } }
        public string Kind { get { if (App != null) return "Application"; if (Dir) return "Folder"; string e = System.IO.Path.GetExtension(Name).TrimStart('.').ToUpperInvariant(); return e == "" ? "Document" : e == "LNK" ? "Alias" : new[] { "JPG", "JPEG", "PNG", "GIF", "WEBP", "BMP", "HEIC", "SVG" }.Contains(e) ? e + " image" : new[] { "MP4", "MKV", "MOV", "AVI", "WEBM" }.Contains(e) ? e + " movie" : new[] { "MP3", "WAV", "FLAC", "M4A" }.Contains(e) ? e + " audio" : new[] { "ZIP", "RAR", "7Z" }.Contains(e) ? e + " archive" : e + " file"; } }
        public string SizeText { get { if (Dir || App != null) return "--"; string[] u = { "bytes", "KB", "MB", "GB", "TB" }; double s = Size; int i = 0; while (s >= 1000 && i < 4) { s /= 1000; i++; } return s.ToString(i == 0 ? "0" : i == 1 ? "0" : "0.#", System.Globalization.CultureInfo.InvariantCulture) + " " + u[i]; } }
        public static FI Of(string p, bool all = false) { try { var d = new DirectoryInfo(p); if (d.Exists) return Skip(d.Attributes, all) ? null : new FI { Path = p, Name = d.Name, Dir = true, Mod = d.LastWriteTime, Hid = Shy(d) }; var f = new FileInfo(p); if (!f.Exists || Skip(f.Attributes, all)) return null; return new FI { Path = p, Name = f.Name, Size = f.Length, Mod = f.LastWriteTime, Hid = Shy(f) }; } catch { return null; } }
        // Hidden: a name with a dot in front, or marked so by Windows. What belongs to Windows itself is never listed.
        static bool Skip(FileAttributes a, bool all) { return (a & (all ? FileAttributes.System : FileAttributes.Hidden | FileAttributes.System)) != 0; }
        static bool Shy(FileSystemInfo i) { return i.Name.StartsWith(".") || (i.Attributes & FileAttributes.Hidden) != 0; }
        public static bool ShowAll { get { return Conf.Get("hidden", "0") == "1"; } }
        public static List<FI> In(string dir) { var r = new List<FI>(); foreach (var p in Directory.EnumerateFileSystemEntries(dir)) { var f = Of(p, true); if (f != null) r.Add(f); } return r; }
        public void Open()
        {
            if (App != null) { App.Launch(); return; }
            if (Dir) FinderWin.Open(Path); else if (Viewer.Can(Path)) Viewer.Open(Path); else try { Process.Start(new ProcessStartInfo(Path) { UseShellExecute = true, WorkingDirectory = System.IO.Path.GetDirectoryName(Path) }); } catch (System.ComponentModel.Win32Exception) { } catch (Exception e) { Conf.Log(e); }
        }
    }

    // Loads thumbnails and icons on a worker thread so big folders open at once.
    static class FileIcons
    {
        static readonly BlockingCollection<Action> q = new BlockingCollection<Action>(); static readonly ConcurrentDictionary<string, ImageSource> cache = new ConcurrentDictionary<string, ImageSource>(); static Thread t;
        static readonly Dictionary<string, ImageSource> folders = new Dictionary<string, ImageSource>();

        public static ImageSource Folder(int glyph = 0)
        {
            string k = glyph.ToString(); ImageSource r; if (folders.TryGetValue(k, out r)) return r; r = IconSet.Load("Folder"); if (r != null) { folders[k] = r; return r; }
            r = Icons.Draw(delegate(DrawingContext d)
            {
                for (int q = 0; q < 4; q++) d.DrawRoundedRectangle(UI.B("#0E000000"), null, new Rect(6 - q * .6, 30 - q * .4, 116 + q * 1.2, 82 + q), 9, 9);
                d.DrawGeometry(Icons.Grad("#4AABEA", "#2F92DA"), null, Geometry.Parse("M6,28 Q6,18 16,18 L42,18 Q47,18 50,21 L55,26 Q57,28 61,28 L112,28 Q122,28 122,38 L122,90 L6,90 Z"));
                d.DrawGeometry(Icons.Grad("#7FD0FB", "#52B3F0"), null, Geometry.Parse("M6,45 Q6,36 15,36 L113,36 Q122,36 122,45 L122,99 Q122,109 112,109 L16,109 Q6,109 6,99 Z"));
                d.DrawGeometry(null, new Pen(new LinearGradientBrush(Icons.C("#90FFFFFF"), Icons.C("#00FFFFFF"), 90), 1.2), Geometry.Parse("M6.8,56 L6.8,45 Q6.8,36.8 15,36.8 L113,36.8 Q121.2,36.8 121.2,45 L121.2,56"));
                if (glyph != 0) { var f = new FormattedText(((char)glyph).ToString(), System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(UI.Sym, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal), 38, UI.B("#B02E8FD6")); d.DrawText(f, new Point(64 - f.Width / 2, 74 - f.Height / 2)); }
            }, 256); folders[k] = r; return r;
        }
        // A sheet of paper with a folded corner and the file type written on it.
        static readonly Dictionary<string, string> ink = new Dictionary<string, string> { { ".pdf", "#E5382E" }, { ".zip", "#8A8D96" }, { ".rar", "#8A8D96" }, { ".7z", "#8A8D96" }, { ".doc", "#2B6FD6" }, { ".docx", "#2B6FD6" }, { ".xls", "#1E8E4E" }, { ".xlsx", "#1E8E4E" }, { ".csv", "#1E8E4E" }, { ".ppt", "#DA5327" }, { ".pptx", "#DA5327" }, { ".ai", "#F28A00" }, { ".psd", "#1D8FE0" }, { ".mp3", "#F2385A" }, { ".wav", "#F2385A" }, { ".mp4", "#7A52E8" }, { ".mkv", "#7A52E8" }, { ".html", "#E8622C" }, { ".js", "#C99A00" }, { ".php", "#6A73B8" }, { ".css", "#2B7FD6" } };
        static ImageSource Page(string ext)
        {
            string c; if (!ink.TryGetValue(ext, out c)) c = "#8A8D96"; string t = ext.TrimStart('.').ToUpperInvariant(); if (t.Length > 5) t = t.Substring(0, 5);
            return Icons.Draw(delegate(DrawingContext d)
            {
                var g = Geometry.Parse("M26,12 Q26,6 32,6 L78,6 L104,32 L104,116 Q104,122 98,122 L32,122 Q26,122 26,116 Z"); d.PushTransform(new TranslateTransform(0, 1.6)); d.DrawGeometry(UI.B("#22000000"), new Pen(UI.B("#12000000"), 3), g); d.Pop(); d.DrawGeometry(Icons.Grad("#FFFFFF", "#F4F5F7"), new Pen(UI.B("#24000000"), .8), g);
                d.DrawGeometry(Icons.Grad("#FAFAFB", "#D5D8DE"), new Pen(UI.B("#24000000"), .8), Geometry.Parse("M78,6 L78,26 Q78,32 84,32 L104,32 Z")); if (ext == ".txt" || ext == ".md" || ext == ".log") for (int y = 46; y < 90; y += 9) d.DrawLine(new Pen(UI.B("#C9CCD3"), 2.2), new Point(38, y), new Point(y == 82 ? 70 : 92, y));
                if (t != "") { var f = new FormattedText(t, System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(UI.Font, FontStyles.Normal, FontWeights.Bold, FontStretches.Normal), t.Length > 4 ? 15 : 18, UI.B(c)); d.DrawText(f, new Point(65 - f.Width / 2, 97)); }
            }, 256);
        }
        // Previews keep their shape and get a slightly rounded edge and a soft shadow.
        static BitmapSource Decode(string p, string ext) { if (Array.IndexOf(new[] { ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp", ".tif" }, ext) < 0) return null; try { var b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.UriSource = new Uri(p); b.DecodePixelWidth = 256; b.EndInit(); b.Freeze(); return b; } catch { return null; } }
        static ImageSource Framed(BitmapSource b)
        {
            var c4 = new FormatConvertedBitmap(b, PixelFormats.Bgra32, null, 0); var px = new byte[4]; c4.CopyPixels(new Int32Rect(1, 1, 1, 1), px, 4, 0); if (b.PixelWidth > 2 && px[3] < 40) return b;
            return Icons.Draw(delegate(DrawingContext d) { double k = 116.0 / Math.Max(b.PixelWidth, b.PixelHeight), w = b.PixelWidth * k, h = b.PixelHeight * k; var r = new Rect(64 - w / 2, 63 - h / 2, w, h); for (int i = 1; i < 5; i++) d.DrawRoundedRectangle(UI.B("#0E000000"), null, new Rect(r.X - i * .6, r.Y - i * .2 + 1, r.Width + i * 1.2, r.Height + i * .8), 5, 5); d.PushClip(new RectangleGeometry(r, 4, 4)); d.DrawImage(b, r); d.Pop(); d.DrawRoundedRectangle(null, new Pen(UI.B("#26000000"), .8), r, 4, 4); }, 256);
        }
        public static void Reset() { folders.Clear(); cache.Clear(); }
        public static int GlyphFor(string p)
        {
            p = p.TrimEnd('\\'); foreach (var z in FinderWin.Places) if (z.Path != null && string.Equals(z.Path, p, StringComparison.OrdinalIgnoreCase)) return z.Glyph; return 0;
        }

        public static void Set(FI f, Image im, int px)
        {
            if (f.App != null) { if (f.App.Icon == null) Apps.Icon(f.App); im.Source = f.App.Icon; return; }
            if (f.Dir) { im.Source = Folder(GlyphFor(f.Path)); return; }
            if (f.Name.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase)) { var a = Apps.All.FirstOrDefault(x => string.Equals(x.Name, f.Shown, StringComparison.OrdinalIgnoreCase)); if (a != null) { if (a.Icon == null) Apps.Icon(a); im.Source = a.Icon; return; } }
            string key = f.Path + "|" + f.Mod.Ticks + "|" + px; ImageSource r; if (cache.TryGetValue(key, out r)) { im.Source = r; return; }
            if (t == null) { t = new Thread(delegate() { foreach (var a in q.GetConsumingEnumerable()) try { a(); } catch (Exception e) { Conf.Log(e); } }) { IsBackground = true, Priority = ThreadPriority.BelowNormal }; t.SetApartmentState(ApartmentState.STA); t.Start(); }
            var ui = im.Dispatcher; q.Add(delegate
            {
                if (cache.Count > 1500) cache.Clear(); bool link = f.Name.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase); string ext = System.IO.Path.GetExtension(f.Name).ToLowerInvariant(); bool own = link || ext == ".exe" || ext == ".msi" || ext == ".url" || ext == ".ico"; var b = N.ShellIcon(f.Path, own ? 256 : px, own ? 4 : 8); if (b == null && !own) b = Decode(f.Path, ext); ImageSource z = own ? b : b == null ? Page(ext) : Framed(b); if (z == null) return; if (link) z = Icons.Plate(Icons.Sparse(b) ? N.ShellIcon(f.Path, 48) ?? b : b); cache[key] = z;
                ui.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background, (Action)delegate { im.Source = z; });
            });
        }
    }

    static class FileOps
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct OP { public IntPtr h; public uint f; public string from, to; public ushort fl; public bool ab; public IntPtr map; public string t; }
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHFileOperation(ref OP o);
        // Goes through Windows' own copy engine, so progress and questions about equal names look as usual. What came of it is remembered for Ctrl+Z.
        public static void Sh(uint fn, IEnumerable<string> from, IEnumerable<string> to, ushort fl) { var o = new OP { f = fn, from = string.Join("\0", from) + "\0\0", to = to == null ? null : string.Join("\0", to) + "\0\0", fl = fl }; SHFileOperation(ref o); }
        // Each thing to a place of its own: from, to.
        public static void Shift(List<string[]> m) { if (m.Count == 1 && string.Equals(Path.GetDirectoryName(m[0][0]), Path.GetDirectoryName(m[0][1]), StringComparison.OrdinalIgnoreCase)) Sh(4, new[] { m[0][0] }, new[] { m[0][1] }, 0x40); else if (m.Count > 0) Sh(1, m.Select(x => x[0]), m.Select(x => x[1]), 0x40 | 1 | 0x200); }
        public static void Trash(IEnumerable<string> p, Action done = null) { var l = p.ToList(); Steps.Do(() => Steps.Bin(l), done); }
        public static void Copy(IEnumerable<string> p, string to)
        {
            var l = p.ToList(); bool same = l.Any(x => string.Equals(Path.GetDirectoryName(x), to.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase));
            Steps.Do(delegate { var was = new HashSet<string>(Directory.GetFileSystemEntries(to), StringComparer.OrdinalIgnoreCase); Sh(2, l, new[] { to }, (ushort)(0x40 | (same ? 8 : 0))); return new Steps.Step { Name = "Copy", Made = Directory.GetFileSystemEntries(to).Where(x => !was.Contains(x) && l.Any(s => Path.GetFileName(x).StartsWith(Path.GetFileNameWithoutExtension(s), StringComparison.OrdinalIgnoreCase))).ToList() }; }, null);
        }
        public static void Move(IEnumerable<string> p, string to)
        {
            var l = p.Where(x => !string.Equals(Path.GetDirectoryName(x), to.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase) && !string.Equals(x, to, StringComparison.OrdinalIgnoreCase)).Select(x => new[] { x, Path.Combine(to, Path.GetFileName(x)) }).ToList(); if (l.Count == 0) return;
            Steps.Do(delegate { var free = l.Where(m => !Steps.There(m[1])).ToList(); Sh(1, l.Select(m => m[0]), new[] { to }, 0x40); return new Steps.Step { Name = "Move", Moves = free.Where(m => Steps.There(m[1]) && !Steps.There(m[0])).ToList() }; }, null);
        }
        public static void Rename(string p, string name) { if (name == "" || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || name == Path.GetFileName(p)) return; string n = Path.Combine(Path.GetDirectoryName(p), name); Steps.Do(delegate { bool free = !Steps.There(n) || string.Equals(n, p, StringComparison.OrdinalIgnoreCase); Sh(4, new[] { p }, new[] { n }, 0x40); return !free || !Steps.There(n) ? null : new Steps.Step { Name = "Rename", Moves = new List<string[]> { new[] { p, n } } }; }, null); }
        public static string NewFolder(string dir) { string n = Path.Combine(dir, "untitled folder"); int i = 2; while (Directory.Exists(n) || File.Exists(n)) n = Path.Combine(dir, "untitled folder " + i++); try { Directory.CreateDirectory(n); Steps.Did(new Steps.Step { Name = "New Folder", Made = new List<string> { n } }); return n; } catch (Exception e) { Conf.Log(e); return null; } }
        public static void Clip(IEnumerable<string> p, bool cut) { try { var c = new StringCollection(); c.AddRange(p.ToArray()); var d = new DataObject(); d.SetFileDropList(c); d.SetData("Preferred DropEffect", new MemoryStream(new byte[] { (byte)(cut ? 2 : 5), 0, 0, 0 })); Clipboard.SetDataObject(d, true); } catch (Exception e) { Conf.Log(e); } }
        public static void CopyPath(List<string> p) { try { Clipboard.SetText(string.Join("\r\n", p.ToArray())); } catch (Exception e) { Conf.Log(e); } }
        public static void Paste(string dir)
        {
            try { if (!Clipboard.ContainsFileDropList()) return; var l = Clipboard.GetFileDropList().Cast<string>().ToList(); var m = Clipboard.GetData("Preferred DropEffect") as MemoryStream; if (m != null && m.ReadByte() == 2) { Move(l, dir); Clipboard.Clear(); } else Copy(l, dir); } catch (Exception e) { Conf.Log(e); }
        }
        public static void Drop(DragEventArgs e, string dir)
        {
            var l = e.Data.GetData(DataFormats.FileDrop) as string[]; if (l == null || dir == null) return; e.Handled = true; bool copy = (e.KeyStates & DragDropKeyStates.ControlKey) != 0 || !string.Equals(Path.GetPathRoot(l[0]), Path.GetPathRoot(dir), StringComparison.OrdinalIgnoreCase); if (copy) Copy(l, dir); else Move(l, dir);
        }

        public static List<MItem> Menu(List<FI> s, Action<FI> rename)
        {
            var f = s[0]; var ps = s.Where(x => x.Path != null).Select(x => x.Path).ToList(); var m = new List<MItem> { new MItem("Open", "", delegate { foreach (var x in s) x.Open(); }) };
            if (f.App != null) { bool on = App.Dock.IsPinned(f.App); m.Add(new MItem("Keep in Dock", "", delegate { if (on) App.Dock.Unpin(f.App); else App.Dock.Pin(f.App); }) { Check = on }); return m; }
            if (!f.Dir && s.Count == 1) m.Add(new MItem("Open With…", "", delegate { try { Process.Start("rundll32.exe", "shell32.dll,OpenAs_RunDLL " + f.Path); } catch { } }));
            m.Add(new MItem("Quick Look", "Space", delegate { QuickLook.Show(f); })); m.Add(MItem.S); m.Add(new MItem(s.Count > 1 ? "Move " + s.Count + " Items to Trash" : "Move to Trash", "Del", delegate { Trash(ps); })); m.Add(MItem.S);
            if (s.Count == 1) { m.Add(new MItem("Get Info", "", delegate { Props(f.Path); })); m.Add(new MItem("Rename", "F2", delegate { rename(f); })); }
            if (s.Count == 1 && f.Dir) { bool own = Pins.Own.Contains(f.Path, StringComparer.OrdinalIgnoreCase); m.Add(new MItem("Show in Sidebar", "", delegate { Pins.Keep(f.Path, !own); }) { Check = own }); } m.Add(new MItem("Copy", "Ctrl+C", delegate { Clip(ps, false); })); m.Add(new MItem("Copy Path", "Ctrl+Shift+C", delegate { CopyPath(ps); })); m.Add(new MItem("Cut", "Ctrl+X", delegate { Clip(ps, true); })); m.Add(MItem.S); m.Add(new MItem("Show in File Explorer", "", delegate { Adopt.Explorer("/select,\"" + f.Path + "\""); })); return m;
        }
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern bool SHObjectProperties(IntPtr h, uint t, string n, string p);
        public static void Props(string p) { SHObjectProperties(IntPtr.Zero, 2, p, null); }
    }

    // One icon with its name underneath, used on the desktop and in Finder.
    class Tile : StackPanel
    {
        public readonly FI F; public readonly Image Im; readonly Border back, lab; readonly TextBlock tx; readonly bool desk;
        public Tile(FI f, double size, bool desk)
        {
            F = f; this.desk = desk; Width = desk ? 116 : size + 44; Background = Brushes.Transparent; Im = new Image { Width = size, Height = size, Stretch = Stretch.Uniform }; RenderOptions.SetBitmapScalingMode(Im, BitmapScalingMode.HighQuality);
            back = new Border { Padding = new Thickness(5), CornerRadius = new CornerRadius(8), HorizontalAlignment = HorizontalAlignment.Center, Child = Im }; tx = UI.T(f.Shown, desk ? 11.5 : 12, desk ? Brushes.White : UI.Text, desk ? FontWeights.SemiBold : FontWeights.Normal); tx.TextWrapping = TextWrapping.Wrap; tx.TextAlignment = TextAlignment.Center; tx.LineStackingStrategy = LineStackingStrategy.BlockLineHeight; tx.LineHeight = Math.Ceiling(tx.FontSize * 1.22); tx.MaxHeight = tx.LineHeight * 2 + 1;
            lab = new Border { CornerRadius = new CornerRadius(4), Padding = new Thickness(5, 0, 5, 1), Margin = new Thickness(0, 2, 0, 0), HorizontalAlignment = HorizontalAlignment.Center, Background = Plain, Child = tx }; Children.Add(back); Children.Add(lab); FileIcons.Set(f, Im, 256);
        }
        // On the desktop a soft dark plate keeps names readable over any picture.
        Brush Plain { get { return desk ? UI.B("#5C000000") : Brushes.Transparent; } }
        public void Select(bool on) { back.Background = on ? UI.B(desk ? "#50000000" : UI.Dark ? "#30FFFFFF" : "#1C000000") : Brushes.Transparent; lab.Background = on ? UI.Blue : Plain; tx.Foreground = on || desk ? Brushes.White : UI.Text; }
        public void Rename()
        {
            if (F.Path == null) return; bool done = false; var tb = new TextBox { Text = F.Name, FontSize = UI.Size(12), FontFamily = UI.Font, MinWidth = 60, MaxWidth = Width, TextAlignment = TextAlignment.Center, BorderBrush = UI.Blue }; lab.Child = tb; lab.Background = Brushes.White;
            Action<bool> end = ok => { if (done) return; done = true; string n = tb.Text.Trim(); lab.Child = tx; Select(true); if (ok) FileOps.Rename(F.Path, n); }; tb.KeyDown += delegate(object s, KeyEventArgs e) { if (e.Key == Key.Enter) { end(true); e.Handled = true; } else if (e.Key == Key.Escape) { end(false); e.Handled = true; } }; tb.LostKeyboardFocus += delegate { end(true); };
            tb.Focus(); int dot = F.Dir ? -1 : F.Name.LastIndexOf('.'); tb.Select(0, dot > 0 ? dot : F.Name.Length);
        }
    }

    static class QuickLook
    {
        static Window w;
        public static bool Shown { get { return w != null; } }
        public static void Close() { if (w != null) w.Close(); }
        public static void Show(FI f)
        {
            if (w != null) { Close(); return; } if (f.Path == null) return; FrameworkElement body = null; double wd = 560; string e = Path.GetExtension(f.Name).ToLowerInvariant();
            try
            {
                if (new[] { ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp", ".ico", ".tif", ".tiff", ".heic" }.Contains(e)) { var b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.UriSource = new Uri(f.Path); b.DecodePixelWidth = 1400; b.EndInit(); double k = Math.Min(1, Math.Min(UI.PW * .6 / b.PixelWidth, UI.PH * .66 / b.PixelHeight)); wd = Math.Max(300, b.PixelWidth * k); body = new Image { Source = b, Width = b.PixelWidth * k, Height = b.PixelHeight * k }; }
                else if (new[] { ".txt", ".md", ".log", ".json", ".xml", ".csv", ".js", ".ts", ".css", ".html", ".php", ".py", ".cs", ".ini", ".yml", ".ps1", ".bat", ".sql" }.Contains(e)) { string s; using (var r = new StreamReader(f.Path)) { var c = new char[60000]; s = new string(c, 0, r.Read(c, 0, c.Length)); } wd = 720; body = new TextBox { Text = s, IsReadOnly = true, Height = 520, FontFamily = new FontFamily("Cascadia Mono, Consolas"), FontSize = 13, BorderThickness = new Thickness(0), Background = Brushes.Transparent, Foreground = UI.Text, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, TextWrapping = TextWrapping.Wrap, Padding = new Thickness(14, 0, 14, 10) }; }
            }
            catch { }
            if (body == null && (Peek.IsPdf(f) || Peek.IsText(f))) { body = Peek.Body(f); body.Height = UI.PH * .66; body.Margin = new Thickness(14, 0, 14, 6); wd = 720; }
            if (body == null) { var g = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(26, 6, 26, 28) }; var im = new Image { Width = 150, Height = 150 }; FileIcons.Set(f, im, 256); g.Children.Add(im); var v = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(24, 0, 0, 0), Width = 320 }; var n = UI.T(f.Shown, 19, UI.Text, FontWeights.SemiBold); n.TextWrapping = TextWrapping.Wrap; v.Children.Add(n); foreach (string s in new[] { f.Kind + (f.Dir ? "" : ", " + f.SizeText), "Modified " + f.Mod.ToString("d MMM yyyy, h:mm tt", System.Globalization.CultureInfo.InvariantCulture) }) { var t = UI.T(s, 13, UI.Sub); t.Margin = new Thickness(0, 5, 0, 0); v.Children.Add(t); } g.Children.Add(v); body = g; }
            var sp = new StackPanel(); var h = UI.T(f.Shown, 13, UI.Text, FontWeights.SemiBold); h.HorizontalAlignment = HorizontalAlignment.Center; h.Margin = new Thickness(80, 11, 80, 12); sp.Children.Add(h); sp.Children.Add(new Border { Child = body, Margin = new Thickness(0, 0, 0, 8) });
            w = Dialogs.Panel(sp, wd, true); w.Closed += delegate { w = null; }; w.PreviewKeyDown += delegate(object s, KeyEventArgs k) { if (k.Key == Key.Space) { k.Handled = true; Close(); } };
        }
    }
}
