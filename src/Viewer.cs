using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shell;

namespace AshikuOS
{
    // Pictures open here, in the manner of Preview on a Mac. Files are only looked at; turning a picture does not change the file.
    class Viewer
    {
        static readonly string[] kinds = { ".jpg", ".jpeg", ".png", ".bmp", ".tif", ".tiff", ".webp", ".heic", ".jfif" };
        public static bool Can(string p) { return Conf.Get("viewer", "1") == "1" && kinds.Contains(Path.GetExtension(p).ToLowerInvariant()); }
        static readonly List<Viewer> open = new List<Viewer>(); public static bool Mine(IntPtr h) { return open.Any(v => v.h == h); }
        public static readonly AppInfo App_ = new AppInfo { Id = "ashikuos.preview", Name = "Preview", Special = true, OnLaunch = delegate { var f = new Microsoft.Win32.OpenFileDialog { Title = "Open a picture", Filter = "Pictures|" + string.Join(";", kinds.Select(k => "*" + k)) }; if (f.ShowDialog() == true) Open(f.FileName); } };
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int n);

        readonly Window W; readonly IntPtr h; readonly Lights lights; readonly TextBlock title, sub, pct; readonly Image im = new Image { Stretch = Stretch.Fill }; readonly Canvas area = new Canvas { ClipToBounds = true, Background = Brushes.Transparent }; readonly RotateTransform turn = new RotateTransform(); readonly TextBlock fail; readonly Border prev, next;
        List<string> all = new List<string>(); int at; double zoom, x, y, pw, ph; bool fit = true; int gen; Point from; bool drag;

        public static void Open(string path) { try { var v = new Viewer(path); v.W.Show(); v.W.Activate(); N.SetForegroundWindow(v.h); App.Tick(); } catch (Exception e) { Conf.Log(e); } }
        public static Window Demo(string path) { var v = new Viewer(path); v.W.Show(); return v.W; }

        Viewer(string path)
        {
            double ww = Math.Min(1080, UI.PW - 160), wh = Math.Min(760, UI.PH - 170); int n = open.Count % 6; W = new Window { Title = "Preview", Width = ww, Height = wh, MinWidth = 480, MinHeight = 300, FontFamily = UI.Font, UseLayoutRounding = true, WindowStartupLocation = WindowStartupLocation.Manual, Background = UI.B(UI.Dark ? "#1E1F22" : "#ECEDF0") };
            W.Tag = new Point((UI.PW - ww) / 2, 60); W.Left = App.Test ? -9000 : (UI.PW - ww) / 2 + n * 26; W.Top = 60 + n * 26; if (App_.Icon == null) Apps.Icon(App_); W.Icon = App_.Icon as BitmapSource;
            WindowChrome.SetWindowChrome(W, new WindowChrome { CaptionHeight = 0, ResizeBorderThickness = new Thickness(6), GlassFrameThickness = new Thickness(-1), CornerRadius = new CornerRadius(0), UseAeroCaptionButtons = false }); h = new WindowInteropHelper(W).EnsureHandle(); int a = UI.Dark ? 1 : 0; DwmSetWindowAttribute(h, 20, ref a, 4); a = 2; DwmSetWindowAttribute(h, 33, ref a, 4);
            var root = new Grid { Background = W.Background }; root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(54) }); root.RowDefinitions.Add(new RowDefinition()); W.Content = root; var bar = new Grid { Background = UI.B(UI.Dark ? "#2B2C31" : "#FBFBFC") }; root.Children.Add(bar); root.Children.Add(new Border { BorderBrush = UI.Line, BorderThickness = new Thickness(0, 0, 0, 1), IsHitTestVisible = false });
            bar.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs m) { if (m.ClickCount == 2) Big(); else try { W.DragMove(); } catch { } };
            var l = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(15, 0, 0, 0), HorizontalAlignment = HorizontalAlignment.Left }; lights = new Lights { Target = () => h }; l.Children.Add(lights); var tt = new StackPanel { Margin = new Thickness(18, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center }; title = UI.T("", 14.5, UI.Text, FontWeights.Bold); title.MaxWidth = 380; sub = UI.T("", 11.5, UI.Sub); tt.Children.Add(title); tt.Children.Add(sub); l.Children.Add(tt); bar.Children.Add(l);
            var r = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 0, 14, 0) }; bar.Children.Add(r); pct = UI.T("", 12, UI.Sub); pct.Width = 48; pct.TextAlignment = TextAlignment.Center;
            r.Children.Add(FinderWin.Btn(0xE71F, () => Zoom(1 / 1.25))); r.Children.Add(pct); r.Children.Add(FinderWin.Btn(0xE8A3, () => Zoom(1.25))); r.Children.Add(FinderWin.Btn(0xE9A6, Fit)); r.Children.Add(FinderWin.Btn(0xE7AD, Turn)); r.Children.Add(FinderWin.Btn(0xE712, delegate { POINT p; N.GetCursorPos(out p); Pop.Menu(More()).ShowAt(p.X / App.S - 20, p.Y / App.S + 18); }));
            Grid.SetRow(area, 1); root.Children.Add(area); im.RenderTransform = turn; im.RenderTransformOrigin = new Point(.5, .5); RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality); area.Children.Add(im);
            fail = UI.T("This picture could not be opened.", 14, UI.Sub); fail.HorizontalAlignment = HorizontalAlignment.Center; fail.Visibility = Visibility.Collapsed; Grid.SetRow(fail, 1); root.Children.Add(fail);
            prev = Side(0xE76B, HorizontalAlignment.Left, -1); next = Side(0xE76C, HorizontalAlignment.Right, 1); root.Children.Add(prev); root.Children.Add(next);
            area.SizeChanged += delegate { if (fit) Fit(); else Lay(); }; area.MouseWheel += delegate(object s, MouseWheelEventArgs m) { Zoom(m.Delta > 0 ? 1.15 : 1 / 1.15, m.GetPosition(area)); };
            area.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs m) { if (m.ClickCount == 2) { if (fit) { fit = false; Zoom(Math.Max(1, zoom * 2) / zoom, m.GetPosition(area)); } else Fit(); return; } from = m.GetPosition(area); drag = true; area.CaptureMouse(); };
            area.MouseMove += delegate(object s, MouseEventArgs m) { if (!drag) return; var p = m.GetPosition(area); x += p.X - from.X; y += p.Y - from.Y; from = p; Lay(); }; area.MouseLeftButtonUp += delegate { drag = false; area.ReleaseMouseCapture(); };
            area.MouseRightButtonUp += delegate { POINT p; N.GetCursorPos(out p); Pop.Menu(More()).ShowAt(p.X / App.S, p.Y / App.S); };
            W.PreviewKeyDown += Keys; W.Activated += delegate { lights.State(true, true, true); }; W.Deactivated += delegate { lights.State(false, true, true); }; W.StateChanged += delegate { root.Margin = new Thickness(W.WindowState == WindowState.Maximized ? 7 : 0); }; W.Closed += delegate { gen++; open.Remove(this); im.Source = null; }; open.Add(this);
            try { all = Directory.EnumerateFiles(Path.GetDirectoryName(path)).Where(z => kinds.Contains(Path.GetExtension(z).ToLowerInvariant())).OrderBy(z => Path.GetFileName(z), new FinderWin.Natural()).ToList(); } catch { } at = all.FindIndex(z => string.Equals(z, path, StringComparison.OrdinalIgnoreCase)); if (at < 0) { all = new List<string> { path }; at = 0; } Load();
        }
        Border Side(int g, HorizontalAlignment ha, int d) { var b = new Border { Width = 40, Height = 40, CornerRadius = new CornerRadius(20), Background = UI.B(UI.Dark ? "#90333439" : "#B8FFFFFF"), BorderBrush = UI.Line, BorderThickness = new Thickness(.8), HorizontalAlignment = ha, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(16), Child = UI.G(g, 14, UI.Text), Opacity = .75 }; Grid.SetRow(b, 1); b.MouseEnter += delegate { b.Opacity = 1; }; b.MouseLeave += delegate { b.Opacity = .75; }; b.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; Step(d); }; return b; }
        void Big() { W.WindowState = W.WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized; }

        class Pic { public BitmapSource B; public int W, H, Deg; }
        static Pic Read(string p)
        {
            var r = new Pic(); using (var s = new FileStream(p, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) { var f = BitmapDecoder.Create(s, BitmapCreateOptions.DelayCreation | BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.None).Frames[0]; r.W = f.PixelWidth; r.H = f.PixelHeight; try { var m = f.Metadata as BitmapMetadata; object o = m == null ? null : m.GetQuery("/app1/ifd/{ushort=274}"); if (o != null) { int k = Convert.ToInt32(o); r.Deg = k == 3 ? 180 : k == 6 ? 90 : k == 8 ? 270 : 0; } } catch { } }
            using (var s = new FileStream(p, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) { var b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.CreateOptions = BitmapCreateOptions.IgnoreColorProfile; if (Math.Max(r.W, r.H) > 6000) { if (r.W > r.H) b.DecodePixelWidth = 6000; else b.DecodePixelHeight = 6000; } b.StreamSource = s; b.EndInit(); b.Freeze(); r.B = b; } return r;
        }
        void Load()
        {
            string p = all[at]; int g = ++gen; title.Text = Path.GetFileName(p); W.Title = title.Text; sub.Text = all.Count > 1 ? (at + 1) + " of " + all.Count : ""; prev.Visibility = next.Visibility = all.Count > 1 ? Visibility.Visible : Visibility.Collapsed; prev.IsEnabled = at > 0; next.IsEnabled = at < all.Count - 1; prev.Opacity = at > 0 ? .75 : .25; next.Opacity = at < all.Count - 1 ? .75 : .25;
            Task.Factory.StartNew(delegate { Pic q = null; try { q = Read(p); } catch { } W.Dispatcher.BeginInvoke((Action)delegate { if (g != gen) return; fail.Visibility = q == null ? Visibility.Visible : Visibility.Collapsed; im.Source = q == null ? null : q.B; if (q == null) return; pw = q.W; ph = q.H; turn.Angle = q.Deg; bool side = q.Deg % 180 != 0; sub.Text = (all.Count > 1 ? (at + 1) + " of " + all.Count + "  ·  " : "") + (side ? ph : pw) + " × " + (side ? pw : ph); Fit(); }); });
        }
        void Step(int d) { int n = at + d; if (n < 0 || n >= all.Count) return; at = n; Load(); }
        bool Turned { get { return Math.Abs(turn.Angle % 180) > 1; } }
        void Fit() { if (pw == 0 || area.ActualWidth == 0) return; fit = true; double w = Turned ? ph : pw, t = Turned ? pw : ph; zoom = Math.Min(1, Math.Min((area.ActualWidth - 36) / w, (area.ActualHeight - 36) / t)); x = y = 0; Lay(); }
        void Zoom(double k, Point? p = null) { if (pw == 0) return; double z = Math.Max(.03, Math.Min(12, zoom * k)); k = z / zoom; var c = p ?? new Point(area.ActualWidth / 2, area.ActualHeight / 2); double dx = c.X - area.ActualWidth / 2 - x, dy = c.Y - area.ActualHeight / 2 - y; x -= dx * (k - 1); y -= dy * (k - 1); zoom = z; fit = false; Lay(); }
        void Lay()
        {
            double w = pw * zoom, t = ph * zoom, vw = Turned ? t : w, vh = Turned ? w : t, mx = Math.Max(0, (vw - area.ActualWidth) / 2 + 18), my = Math.Max(0, (vh - area.ActualHeight) / 2 + 18); if (vw <= area.ActualWidth) mx = 0; if (vh <= area.ActualHeight) my = 0; x = Math.Max(-mx, Math.Min(mx, x)); y = Math.Max(-my, Math.Min(my, y));
            im.Width = w; im.Height = t; Canvas.SetLeft(im, area.ActualWidth / 2 + x - w / 2); Canvas.SetTop(im, area.ActualHeight / 2 + y - t / 2); pct.Text = Math.Round(zoom * 100) + "%";
        }
        void Turn() { turn.Angle = (turn.Angle + 90) % 360; if (fit) Fit(); else Lay(); }
        string gone; int goneAt;
        void Trash() { string p = all[at]; FileOps.Trash(new[] { p }, delegate { int i = all.IndexOf(p); if (i < 0 || File.Exists(p)) return; gone = p; goneAt = i; all.RemoveAt(i); if (all.Count == 0) { W.Close(); return; } if (i < at) at--; at = Math.Min(at, all.Count - 1); Load(); }); }
        void Undo() { Steps.Undo(delegate { if (gone == null || !File.Exists(gone) || all.Contains(gone)) return; at = Math.Min(goneAt, all.Count); all.Insert(at, gone); gone = null; Load(); }); }
        void Raw() { try { Process.Start(new ProcessStartInfo(all[at]) { UseShellExecute = true }); } catch (Exception e) { Conf.Log(e); } }
        List<MItem> More() { string p = all[at]; return new List<MItem> { new MItem("Actual Size", "Ctrl+0", delegate { Zoom(1 / zoom); }), new MItem("Zoom to Fit", "Ctrl+9", Fit), new MItem("Rotate", "Ctrl+R", Turn), MItem.S, new MItem("Copy", "Ctrl+C", delegate { FileOps.Clip(new[] { p }, false); }), new MItem("Show in Finder", "", delegate { FinderWin.Open(Path.GetDirectoryName(p), p); }), new MItem("Open in Windows App", "", Raw), new MItem("Get Info", "", delegate { FileOps.Props(p); }), MItem.S, new MItem("Move to Trash", "Del", Trash) }; }
        void Keys(object s, KeyEventArgs e)
        {
            bool c = (Keyboard.Modifiers & ModifierKeys.Control) != 0; e.Handled = true; var k = e.Key;
            if (k == Key.Right || k == Key.Down || k == Key.Space) Step(1); else if (k == Key.Left || k == Key.Up) Step(-1); else if (k == Key.Escape || (c && k == Key.W)) W.Close(); else if (k == Key.OemPlus || k == Key.Add) Zoom(1.25); else if (k == Key.OemMinus || k == Key.Subtract) Zoom(1 / 1.25); else if (c && (k == Key.D0 || k == Key.NumPad0)) Zoom(1 / zoom); else if (c && k == Key.D9) Fit(); else if (c && k == Key.R) Turn(); else if (c && k == Key.C) FileOps.Clip(new[] { all[at] }, false); else if (k == Key.Delete || c && k == Key.Back) Trash(); else if (c && k == Key.Z) Undo(); else if (k == Key.F11) Big(); else e.Handled = false;
        }
    }
}
