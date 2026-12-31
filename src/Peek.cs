using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Xml;

namespace AshikuOS
{
    // Shows what is inside a file: pictures, PDF pages, text and Word documents. Used beside the columns in Finder and by Quick Look.
    static class Peek
    {
        static readonly HashSet<string> pics = Set(".jpg .jpeg .png .gif .bmp .webp .ico .tif .tiff .heic"), texts = Set(".txt .md .log .json .xml .csv .tsv .js .jsx .ts .tsx .css .scss .html .htm .php .py .cs .c .cpp .h .java .go .rs .rb .sh .ini .cfg .conf .toml .yml .yaml .ps1 .bat .cmd .sql .svg .srt .vtt .tex");
        static HashSet<string> Set(string s) { return new HashSet<string>(s.Split(' ')); }
        static string Ext(FI f) { return Path.GetExtension(f.Name).ToLowerInvariant(); }
        public static bool IsPdf(FI f) { return Ext(f) == ".pdf"; }
        public static bool IsText(FI f) { return texts.Contains(Ext(f)) || Ext(f) == ".docx"; }
        public static bool IsPicture(FI f) { return pics.Contains(Ext(f)); }

        // The panel beside the columns: the content as large as it fits, and what the file is underneath.
        public static FrameworkElement Beside(FI f)
        {
            var d = new DockPanel { Margin = new Thickness(20, 20, 20, 14) }; var v = new StackPanel { Margin = new Thickness(0, 14, 0, 0) }; DockPanel.SetDock(v, System.Windows.Controls.Dock.Bottom); var n = UI.T(f.Shown, 15, UI.Text, FontWeights.SemiBold); n.TextWrapping = TextWrapping.Wrap; n.MaxHeight = 60; v.Children.Add(n);
            var k = UI.T(f.Kind + (f.App == null ? " – " + f.SizeText : ""), 12.5, UI.Sub); k.Margin = new Thickness(0, 2, 0, 0); v.Children.Add(k); if (f.App == null) { var m = UI.T("Modified " + f.Mod.ToString("d MMM yyyy, h:mm tt", System.Globalization.CultureInfo.InvariantCulture), 12.5, UI.Sub); m.Margin = new Thickness(0, 2, 0, 0); v.Children.Add(m); }
            d.Children.Add(v); d.Children.Add(Body(f) ?? Icon(f)); return d;
        }
        static FrameworkElement Icon(FI f) { var im = new Image { MaxWidth = 210, MaxHeight = 210, Stretch = Stretch.Uniform }; RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality); FileIcons.Set(f, im, 256); return im; }
        // Null when there is nothing to show but the icon.
        public static FrameworkElement Body(FI f)
        {
            if (f.Path == null || f.Dir) return null;
            if (IsPicture(f))
            {
                var im = new Image { Stretch = Stretch.Uniform, StretchDirection = StretchDirection.DownOnly }; RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality); FileIcons.Set(f, im, 256); var ui = Dispatcher.CurrentDispatcher; string p = f.Path;
                Work(delegate { try { var b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.CreateOptions = BitmapCreateOptions.IgnoreImageCache; b.UriSource = new Uri(p); int w = Width(p); if (w > 1400) b.DecodePixelWidth = 1400; b.EndInit(); b.Freeze(); ui.BeginInvoke((Action)delegate { im.Source = b; }); } catch (Exception) { /* the icon stays */ } }); return im;
            }
            if (IsPdf(f)) return new PdfPages(f);
            if (IsText(f))
            {
                var t = new TextBox { IsReadOnly = true, FontFamily = Ext(f) == ".docx" || Ext(f) == ".txt" ? UI.Font : new FontFamily("Cascadia Mono, Consolas"), FontSize = UI.Size(12.5), BorderThickness = new Thickness(1), BorderBrush = UI.Line, Background = UI.B(UI.Dark ? "#FF17181A" : "#FFFBFBFC"), Foreground = UI.Text, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, TextWrapping = TextWrapping.Wrap, Padding = new Thickness(12, 10, 8, 10) }; t.Resources.Add(typeof(System.Windows.Controls.Primitives.ScrollBar), FinderWin.BarStyle());
                var ui = Dispatcher.CurrentDispatcher; string p = f.Path; bool doc = Ext(f) == ".docx"; Work(delegate { string s; try { s = doc ? Word(p) : Text(p); } catch (Exception) { s = "This file cannot be shown."; } ui.BeginInvoke((Action)delegate { t.Text = s; }); }); return t;
            }
            return null;
        }
        public static void Work(Action a) { ThreadPool.QueueUserWorkItem(delegate { a(); }); }
        static int Width(string p) { using (var s = Open(p)) return BitmapDecoder.Create(s, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None).Frames[0].PixelWidth; }
        static FileStream Open(string p) { return new FileStream(p, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete); }
        static string Text(string p) { using (var r = new StreamReader(Open(p), Encoding.UTF8, true)) { var c = new char[60000]; int n = r.ReadBlock(c, 0, c.Length); string s = new string(c, 0, n); return s.IndexOf('\0') >= 0 ? "This file cannot be shown." : n == c.Length ? s + "\n…" : s; } }
        static string Word(string p)
        {
            using (var s = Open(p)) using (var z = new ZipArchive(s, ZipArchiveMode.Read)) using (var x = XmlReader.Create(z.GetEntry("word/document.xml").Open(), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit }))
            {
                var b = new StringBuilder(); while (b.Length < 60000 && x.Read()) { if (x.NodeType == XmlNodeType.Element && x.LocalName == "tab") b.Append('\t'); else if (x.NodeType == XmlNodeType.Element && x.LocalName == "br") b.Append('\n'); else if ((x.NodeType == XmlNodeType.Text || x.NodeType == XmlNodeType.SignificantWhitespace) && x.Depth > 1) b.Append(x.Value); else if (x.NodeType == XmlNodeType.EndElement && x.LocalName == "p") b.Append('\n'); } return b.ToString();
            }
        }
    }

    // Draws PDF pages in a process of its own (ashikuOS.exe --pdf file), so a broken file or a graphics driver can never take the desktop down.
    // It says how many pages there are and their shape, then draws each page whose number it is given, until the other side closes.
    static class PdfHost
    {
        static object Get(object o, string n) { return o.GetType().GetProperty(n).GetValue(o, null); }
        public static int Run(string path)
        {
            try
            {
                using (var w = new BinaryWriter(Console.OpenStandardOutput())) using (var r = new BinaryReader(Console.OpenStandardInput()))
                {
                    var sf = LockScreen.Rt("Windows.Storage.StorageFile", "Windows.Storage"); object file = Get(LockScreen.Wait(sf.GetMethod("GetFileFromPathAsync").Invoke(null, new object[] { path }), sf), "Result"); var pd = LockScreen.Rt("Windows.Data.Pdf.PdfDocument", "Windows.Data");
                    object d = Get(LockScreen.Wait(pd.GetMethods().First(z => z.Name == "LoadFromFileAsync" && z.GetParameters().Length == 1).Invoke(null, new[] { file }), pd), "Result"); var page = pd.GetMethod("GetPage"); int n = Math.Min(400, Convert.ToInt32(Get(d, "PageCount"))); w.Write(n);
                    for (int i = 0; i < n; i++) { object g = page.Invoke(d, new object[] { (uint)i }), s = Get(g, "Size"); w.Write((double)Get(s, "Height") / Math.Max(1, (double)Get(s, "Width"))); ((IDisposable)g).Dispose(); } w.Flush();
                    var ot = LockScreen.Rt("Windows.Data.Pdf.PdfPageRenderOptions", "Windows.Data"); var st = LockScreen.Rt("Windows.Storage.Streams.InMemoryRandomAccessStream", "Windows.Storage"); var read = Type.GetType("System.IO.WindowsRuntimeStreamExtensions" + LockScreen.Rtw, true).GetMethods().First(z => z.Name == "AsStream" && z.GetParameters().Length == 1);
                    while (true)
                    {
                        int i = r.ReadInt32(); object g = page.Invoke(d, new object[] { (uint)i }), to = Activator.CreateInstance(st), o = Activator.CreateInstance(ot); ot.GetProperty("DestinationWidth").SetValue(o, (uint)1200, null); LockScreen.Wait(g.GetType().GetMethods().First(z => z.Name == "RenderToStreamAsync" && z.GetParameters().Length == 2).Invoke(g, new[] { to, o }), null);
                        var m = new MemoryStream(); using (var s = (Stream)read.Invoke(null, new[] { to })) { s.Position = 0; s.CopyTo(m); } ((IDisposable)g).Dispose(); w.Write((int)m.Length); m.WriteTo(w.BaseStream); w.Flush();
                    }
                }
            }
            catch (Exception) { /* closed by the other side, or not a PDF it can read */ }
            Process.GetCurrentProcess().Kill(); return 0;
        }
    }

    // The pages of a PDF under each other. Only the pages near the visible part are kept in memory.
    class PdfPages : Grid
    {
        readonly StackPanel col = new StackPanel(); readonly ScrollViewer sv; readonly List<Border> pages = new List<Border>(); readonly HashSet<int> asked = new HashSet<int>(); readonly Queue<int> todo = new Queue<int>(); Process host; bool gone; double[] tall; readonly TextBlock note;
        public PdfPages(FI f)
        {
            sv = new ScrollViewer { Content = col, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false }; sv.Resources.Add(typeof(System.Windows.Controls.Primitives.ScrollBar), FinderWin.BarStyle()); Feel.Glide(sv); note = UI.T("Opening…", 12.5, UI.Sub); note.HorizontalAlignment = HorizontalAlignment.Center; note.VerticalAlignment = VerticalAlignment.Center; Children.Add(note); Children.Add(sv); string p = Path.GetFullPath(f.Path);
            sv.ScrollChanged += delegate { Look(); }; SizeChanged += delegate { Fit(); }; Unloaded += delegate { End(); foreach (var b in pages) b.Child = null; }; new Thread((ThreadStart)delegate { Serve(p, f); }) { IsBackground = true }.Start();
        }
        void End() { lock (todo) { gone = true; Monitor.Pulse(todo); } var h = host; if (h != null) try { h.Kill(); } catch (Exception) { } }
        void Serve(string p, FI f)
        {
            int got = 0; try
            {
                Thread.Sleep(90); if (gone) return; // moving through a list with the arrow keys does not start one for every file
                using (var h = Process.Start(new ProcessStartInfo(typeof(Peek).Assembly.Location, "--pdf \"" + p + "\"") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true }))
                {
                    host = h; if (gone) { h.Kill(); return; } var r = new BinaryReader(h.StandardOutput.BaseStream); var w = new BinaryWriter(h.StandardInput.BaseStream); int n = r.ReadInt32(); var t = new double[n]; for (int i = 0; i < n; i++) t[i] = r.ReadDouble(); got = n;
                    Dispatcher.BeginInvoke((Action)delegate { if (gone) return; tall = t; note.Visibility = Visibility.Collapsed; for (int i = 0; i < n; i++) { var b = new Border { Background = Brushes.White, BorderBrush = UI.Line, BorderThickness = new Thickness(1), Margin = new Thickness(0, 0, 0, 10) }; pages.Add(b); col.Children.Add(b); } Fit(); });
                    while (true)
                    {
                        int i; lock (todo) { while (todo.Count == 0 && !gone) Monitor.Wait(todo); if (gone) break; i = todo.Dequeue(); } w.Write(i); w.Flush(); int size = r.ReadInt32(); var m = new MemoryStream(r.ReadBytes(size)); var b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.StreamSource = m; b.EndInit(); b.Freeze();
                        Dispatcher.BeginInvoke((Action)delegate { if (gone || !asked.Contains(i)) return; var im = new Image { Source = b, Stretch = Stretch.Fill }; RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality); pages[i].Child = im; });
                    }
                }
            }
            catch (Exception) { if (!gone && got == 0) Dispatcher.BeginInvoke((Action)delegate { note.Visibility = Visibility.Collapsed; sv.Visibility = Visibility.Collapsed; var im = new Image { MaxWidth = 190, MaxHeight = 190 }; FileIcons.Set(f, im, 256); Children.Add(im); }); }
            finally { End(); }
        }
        // A single page fits the panel; more of them take its width, up to a comfortable size.
        void Fit() { if (tall == null || ActualWidth < 40) return; double w = Math.Min(860, ActualWidth - 14); if (tall.Length == 1) w = Math.Min(w, Math.Max(120, (ActualHeight - 12) / tall[0])); for (int i = 0; i < pages.Count; i++) { pages[i].Width = w; pages[i].Height = w * tall[i]; } col.UpdateLayout(); Look(); }
        void Look()
        {
            if (tall == null || gone) return; double top = sv.VerticalOffset, end = top + sv.ViewportHeight, y = 0;
            for (int i = 0; i < pages.Count; i++) { double h = pages[i].Height + 10; bool near = y + h > top - 700 && y < end + 700, far = y + h < top - 5000 || y > end + 5000; if (near && pages[i].Child == null && asked.Add(i)) lock (todo) { todo.Enqueue(i); Monitor.Pulse(todo); } else if (far && pages[i].Child != null) { pages[i].Child = null; asked.Remove(i); } y += h; }
        }
    }
}
