using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
    static class UI
    {
        public static bool Dark = Conf.Get("dark", "0") == "1";
        // Text for reading sizes, Display for titles. Both are Inter without Windows hinting (tools/make-fonts.py).
        public static FontFamily Font = Lettering.Family(Lettering.Name, "Text"), Big = Lettering.Family(Lettering.Name, "Display"); public static readonly FontFamily Mark = Lettering.Family(Lettering.Own, "Text");
        public static void Reletter() { Font = Lettering.Family(Lettering.Name, "Text"); Big = Lettering.Family(Lettering.Name, "Display"); }
        public static readonly FontFamily Sym = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");
        public static readonly Brush Blue = B("#0A7AFF");
        public static Brush B(string h) { var b = new SolidColorBrush(Icons.C(h)); b.Freeze(); return b; }
        public static Brush Text { get { return B(Dark ? "#FFFFFF" : "#111113"); } }
        public static Brush Sub { get { return B(Dark ? "#BDBDC6" : "#55555D"); } }
        static double Clear { get { return Conf.Num("glass", .55); } }
        static Brush A(double a, byte r, byte g, byte b) { var x = new SolidColorBrush(Color.FromArgb((byte)(Math.Max(0, Math.Min(1, a)) * 255), r, g, b)); x.Freeze(); return x; }
        public static Brush Tint { get { return Dark ? A(.80 - .42 * Clear, 24, 25, 30) : A(.86 - .50 * Clear, 248, 249, 252); } }
        public static Brush DockTint { get { return Dark ? A(.55 - .48 * Clear, 22, 23, 28) : A(.42 - .42 * Clear, 255, 255, 255); } }
        // Light caught along the edge of the glass, and a faint sheen across the top.
        public static Brush Rim { get { var b = new LinearGradientBrush(new GradientStopCollection { new GradientStop(Icons.C(Dark ? "#70FFFFFF" : "#B8FFFFFF"), 0), new GradientStop(Icons.C(Dark ? "#22FFFFFF" : "#50FFFFFF"), .45), new GradientStop(Icons.C(Dark ? "#18FFFFFF" : "#38FFFFFF"), .7), new GradientStop(Icons.C(Dark ? "#60FFFFFF" : "#80FFFFFF"), 1) }, new Point(.1, 0), new Point(.9, 1)); b.Freeze(); return b; } }
        public static Brush Sheen { get { var b = new LinearGradientBrush(new GradientStopCollection { new GradientStop(Icons.C(Dark ? "#22FFFFFF" : "#58FFFFFF"), 0), new GradientStop(Icons.C("#00FFFFFF"), .42), new GradientStop(Icons.C("#00FFFFFF"), .8), new GradientStop(Icons.C(Dark ? "#0CFFFFFF" : "#22FFFFFF"), 1) }, 90); b.Freeze(); return b; } }
        // Clear glass for the widgets. It lets as much of the wallpaper through as the words on it can bear: a darker veil where the picture is bright and the words are white, a lighter one the other way round.
        public static Brush Veil(Rect r)
        {
            double lo, hi; Lights(r, out lo, out hi); double a = .30 * (1 - Clear); if (Dark) a = Math.Max(a, hi > 92 ? 1 - 92 / hi : 0); else a = Math.Max(a, lo < 178 ? (178 - lo) / (252 - lo) : 0); return Dark ? A(Math.Min(.8, a), 14, 15, 20) : A(Math.Min(.85, a), 250, 251, 253);
        }
        public static Brush Gleam { get { var b = new LinearGradientBrush(new GradientStopCollection { new GradientStop(Icons.C(Dark ? "#2CFFFFFF" : "#50FFFFFF"), 0), new GradientStop(Icons.C(Dark ? "#14FFFFFF" : "#1CFFFFFF"), .5), new GradientStop(Icons.C(Dark ? "#1CFFFFFF" : "#30FFFFFF"), 1) }, new Point(0, 0), new Point(.75, 1)); b.Freeze(); return b; } }
        public static Brush Edge { get { var b = new LinearGradientBrush(new GradientStopCollection { new GradientStop(Icons.C(Dark ? "#A0FFFFFF" : "#F0FFFFFF"), 0), new GradientStop(Icons.C(Dark ? "#2EFFFFFF" : "#70FFFFFF"), .35), new GradientStop(Icons.C(Dark ? "#22FFFFFF" : "#60FFFFFF"), .68), new GradientStop(Icons.C(Dark ? "#74FFFFFF" : "#D0FFFFFF"), 1) }, new Point(0, 0), new Point(1, 1)); b.Freeze(); return b; } }
        // How dark and how bright the blurred wallpaper gets behind a part of the main screen, leaving out the last tenth at both ends.
        public static void Lights(Rect r, out double lo, out double hi)
        {
            var s = WallBlur; double kx = s.PixelWidth / PW, ky = s.PixelHeight / PH; int x = Math.Max(0, Math.Min(s.PixelWidth - 1, (int)(r.X * kx))), y = Math.Max(0, Math.Min(s.PixelHeight - 1, (int)(r.Y * ky))), w = Math.Max(1, Math.Min(s.PixelWidth - x, (int)(r.Width * kx))), h = Math.Max(1, Math.Min(s.PixelHeight - y, (int)(r.Height * ky)));
            var px = new byte[w * h * 4]; s.CopyPixels(new Int32Rect(x, y, w, h), px, w * 4, 0); var l = new double[w * h]; for (int i = 0; i < l.Length; i++) l[i] = .114 * px[4 * i] + .587 * px[4 * i + 1] + .299 * px[4 * i + 2]; Array.Sort(l); lo = l[l.Length / 10]; hi = l[l.Length - 1 - l.Length / 10];
        }
        public static Brush Card { get { return B(Dark ? "#28FFFFFF" : "#8CFFFFFF"); } }
        public static Brush Line { get { return B(Dark ? "#30FFFFFF" : "#22000000"); } }

        public static BitmapSource Wall, WallBlur, WallFull; public static bool TopIsLight;
        // What one screen shows: the whole wallpaper, the blurred copy that glass is made of, and whether its top is light.
        public class Sheet { public BitmapSource Half, Blur, Full; public bool Light; }
        static Sheet mainSheet; static readonly Dictionary<string, Sheet> others = new Dictionary<string, Sheet>();
        public static Sheet On(System.Windows.Forms.Screen s) { string n = Displays.Wall(s); if (s.Primary || n == Wallpapers.Current) return mainSheet; Sheet z; if (!others.TryGetValue(n, out z)) others[n] = z = Make(n); return z; }
        public static double PW { get { return SystemParameters.PrimaryScreenWidth; } }
        public static double PH { get { return SystemParameters.PrimaryScreenHeight; } }

        // Sizes at which small letters fill whole pixels (see tools/make-fonts.py), so text is sharp and easy to read.
        public static double Size(double z) { return z >= 19 ? z : (z < 10.5 ? 12.25 : z < 12.3 ? 14 : z < 14.3 ? 15.75 : 17.5) + 1.75 * Lettering.Step; }
        // Thin strokes turn grey on an ordinary screen, so small text is never lighter than Medium.
        static FontWeight Heavier(FontWeight w, double size) { int k = Lettering.Weight, o = w.ToOpenTypeWeight(); if (o == 600 && k == 0 && Lettering.Name == "Rubik") return FontWeights.Medium; /* it has no SemiBold, and Bold is too heavy next to thin text */ return size >= 19 ? w : o < 500 ? (k == 0 ? FontWeights.Normal : k == 1 ? FontWeights.Medium : FontWeights.SemiBold) : k == 2 && o < 700 ? FontWeights.Bold : w; }
        public static TextBlock T(string s, double size, Brush b, FontWeight? w = null)
        {
            var t = new TextBlock { Text = s, FontSize = Size(size), Foreground = b, FontFamily = size >= 19 ? Big : Font, FontWeight = Heavier(w ?? FontWeights.Normal, size), VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis }; Lettering.Dress(t); return t;
        }
        public static TextBlock G(int code, double size, Brush b)
        {
            return new TextBlock { Text = ((char)code).ToString(), FontFamily = Sym, FontSize = size, Foreground = b, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
        }

        public static void LoadWall() { others.Clear(); mainSheet = Make(Wallpapers.Current); Wall = mainSheet.Half; WallBlur = mainSheet.Blur; WallFull = mainSheet.Full; TopIsLight = mainSheet.Light; }
        static Sheet Make(string name)
        {
            int w = (int)(PW / 2), h = (int)(PH / 2); BitmapSource src = name == "Windows" ? null : Wallpapers.Paint(name, (int)(PW * App.S), (int)(PH * App.S));
            foreach (string p in new[] { N.Wallpaper(), System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Windows\Themes\TranscodedWallpaper") })
            {
                if (src != null) break; if (string.IsNullOrEmpty(p) || !File.Exists(p)) continue;
                try
                {
                    var b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.CreateOptions = BitmapCreateOptions.IgnoreImageCache; b.DecodePixelWidth = (int)(PW * App.S); b.UriSource = new Uri(p); b.EndInit(); b.Freeze(); src = b; break;
                }
                catch { }
            }
            var v = new DrawingVisual(); RenderOptions.SetBitmapScalingMode(v, BitmapScalingMode.HighQuality);
            using (var d = v.RenderOpen())
            {
                d.DrawRectangle(new LinearGradientBrush(Icons.C("#2B5FA8"), Icons.C("#1A2B52"), 60), null, new Rect(0, 0, w, h));
                if (src != null) { double k = Math.Max(w / (double)src.PixelWidth, h / (double)src.PixelHeight), iw = src.PixelWidth * k, ih = src.PixelHeight * k; d.DrawImage(src, new Rect((w - iw) / 2, (h - ih) / 2, iw, ih)); }
            }
            var r = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32); r.Render(v); r.Freeze(); var blur = Blur(r, w / 2, h / 2, 9);
            int bw = blur.PixelWidth, bh = Math.Max(1, blur.PixelHeight / 36); var px = new byte[bw * bh * 4]; blur.CopyPixels(new Int32Rect(0, 0, bw, bh), px, bw * 4, 0);
            double s = 0; for (int i = 0; i < px.Length; i += 4) s += .114 * px[i] + .587 * px[i + 1] + .299 * px[i + 2];
            return new Sheet { Half = r, Full = src ?? r, Blur = blur, Light = s / (bw * bh) > 150 };
        }

        public static BitmapSource Blur(BitmapSource b, int w, int h, double radius)
        {
            w = Math.Max(8, w); h = Math.Max(8, h);
            var v = new DrawingVisual { Effect = new BlurEffect { Radius = radius, KernelType = KernelType.Gaussian, RenderingBias = RenderingBias.Quality } };
            using (var d = v.RenderOpen()) { double o = radius * 2; d.DrawImage(b, new Rect(-o, -o, w + 2 * o, h + 2 * o)); d.DrawImage(b, new Rect(0, 0, w, h)); }
            var r = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32); r.Render(v);
            // Glass deepens colour as well as blurring it. Without this it turns grey.
            var px = new byte[w * h * 4]; r.CopyPixels(px, w * 4, 0);
            for (int i = 0; i < px.Length; i += 4) { double l = .114 * px[i] + .587 * px[i + 1] + .299 * px[i + 2]; for (int c = 0; c < 3; c++) px[i + c] = (byte)Math.Max(0, Math.Min(255, l + (px[i + c] - l) * 1.35 + 4)); px[i + 3] = 255; }
            var o2 = BitmapSource.Create(w, h, 96, 96, PixelFormats.Pbgra32, null, px, w * 4); o2.Freeze(); return o2;
        }

        // Wallpaper glass for a rectangle given in screen units.
        public static ImageBrush WallGlass(double x, double y, double w, double h)
        {
            var sc = Displays.Primary; var a = new Rect(0, 0, PW, PH); if (!a.Contains(new Point(x + w / 2, y + h / 2))) foreach (var z in System.Windows.Forms.Screen.AllScreens) { var q = Displays.Area(z); if (q.Contains(new Point(x + w / 2, y + h / 2))) { sc = z; a = q; } }
            return new ImageBrush(On(sc).Blur) { Stretch = Stretch.Fill, ViewboxUnits = BrushMappingMode.RelativeToBoundingBox, Viewbox = new Rect((x - a.X) / a.Width, (y - a.Y) / a.Height, w / a.Width, h / a.Height) };
        }

        // Glass made from what is really on screen behind the panel.
        public static Brush LiveGlass(double x, double y, double w, double h)
        {
            if (App.Test || App.Light) return WallGlass(x, y, w, h);
            try
            {
                double S = App.S; int pw = Math.Max(1, (int)(w * S)), ph = Math.Max(1, (int)(h * S));
                using (var bm = new System.Drawing.Bitmap(pw, ph))
                {
                    using (var g = System.Drawing.Graphics.FromImage(bm)) g.CopyFromScreen((int)(x * S), (int)(y * S), 0, 0, bm.Size);
                    IntPtr hb = bm.GetHbitmap();
                    try { return new ImageBrush(Blur(Imaging.CreateBitmapSourceFromHBitmap(hb, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()), pw / 4, ph / 4, 8)) { Stretch = Stretch.Fill }; }
                    finally { N.DeleteObject(hb); }
                }
            }
            catch { return WallGlass(x, y, w, h); }
        }

        public static BitmapSource Screen()
        {
            try { using (var bm = new System.Drawing.Bitmap((int)(PW * App.S), (int)(PH * App.S))) { using (var g = System.Drawing.Graphics.FromImage(bm)) g.CopyFromScreen(0, 0, 0, 0, bm.Size); IntPtr hb = bm.GetHbitmap(); try { var b = Imaging.CreateBitmapSourceFromHBitmap(hb, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()); b.Freeze(); return b; } finally { N.DeleteObject(hb); } } } catch { return WallFull; }
        }
        public static void Fade(UIElement e, double from, double to, int ms, Action done = null)
        {
            var a = new DoubleAnimation(from, to, TimeSpan.FromMilliseconds(App.Test ? 1 : ms)); if (done != null) a.Completed += delegate { done(); };
            e.BeginAnimation(UIElement.OpacityProperty, a);
        }
        public static void Click(FrameworkElement e, Action a) { e.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs m) { m.Handled = true; a(); }; }
        public static void Place(Window w, double x, double y) { w.Tag = new Point(x, y); w.Left = App.Test ? -9000 : x; w.Top = y; }
        public static Window Bare()
        {
            var w = new Window { WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = Brushes.Transparent, ShowInTaskbar = false, Topmost = !App.Calm, ResizeMode = ResizeMode.NoResize, WindowStartupLocation = WindowStartupLocation.Manual, UseLayoutRounding = true, FontFamily = Font, Title = "ashikuOS" }; Lettering.Edge(w); return w;
        }
    }

    class MItem { public string Text, Key = ""; public Action Do; public bool Sep, Off, Check; public static MItem S { get { return new MItem { Sep = true }; } } public MItem() { } public MItem(string t, string k, Action a) { Text = t; Key = k; Do = a; Off = a == null; } }

    // A floating glass panel. It closes on Esc or a click elsewhere, without stealing focus from the app in use.
    class Pop
    {
        public const double M = 26;
        public static Pop Current; public Window W; public Func<Point, bool> Keep; public Action Closed; public bool IsMenu; public double GlassH; // set when the panel grows after opening
        readonly Border glass; readonly FrameworkElement body; DispatcherTimer t; bool activates; double rx, ry, rw, rh; bool wasDown;

        public Pop(FrameworkElement body, double radius, bool activates)
        {
            this.body = body; this.activates = activates; W = UI.Bare(); W.ShowActivated = activates; W.SizeToContent = SizeToContent.WidthAndHeight;
            var cr = new CornerRadius(radius); var g = new Grid { Margin = new Thickness(M) };
            glass = new Border { CornerRadius = cr, Effect = new DropShadowEffect { BlurRadius = 26, ShadowDepth = 7, Direction = 270, Opacity = .36 } };
            g.Children.Add(glass); g.Children.Add(new Border { CornerRadius = cr, Background = UI.Tint }); g.Children.Add(new Border { CornerRadius = cr, Background = UI.Sheen, BorderBrush = UI.Rim, BorderThickness = new Thickness(1.2) });
            g.Children.Add(body); W.Content = g;
        }

        public Pop ShowAt(double x, double y, bool above = false, bool centre = false, bool rightSide = false)
        {
            CloseAll(); Current = this;
            body.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity)); rw = body.DesiredSize.Width; rh = body.DesiredSize.Height;
            if (centre) x -= rw / 2; if (rightSide) x -= rw; if (above) y -= rh;
            double L = SystemParameters.VirtualScreenLeft, R = L + SystemParameters.VirtualScreenWidth;
            var sc = System.Windows.Forms.Screen.FromPoint(new System.Drawing.Point((int)((x + 10) * App.S), (int)((y + 10) * App.S))).Bounds;
            if (!App.Test) { L = sc.Left / App.S; R = sc.Right / App.S; }
            rx = Math.Max(L + 6, Math.Min(x, R - rw - 6)); ry = Math.Max(sc.Top / App.S + 4, Math.Min(y, sc.Bottom / App.S - rh - 6));
            double gh = Math.Max(rh, GlassH); var gb = UI.LiveGlass(rx, ry, rw, gh); if (gh > rh) { ((ImageBrush)gb).ViewportUnits = BrushMappingMode.Absolute; ((ImageBrush)gb).Viewport = new Rect(0, 0, rw, gh); } glass.Background = gb;
            UI.Place(W, rx - M, ry - M); if (!activates) N.NoActivate(W); else N.ToolWindow(W);
            W.Show(); if (activates) { W.Activate(); W.Deactivated += delegate { Close(); }; }
            if (IsMenu) UI.Fade((UIElement)W.Content, .6, 1, 50); else { UI.Fade((UIElement)W.Content, 0, 1, 140); if (!App.Test) { var z = new ScaleTransform(.94, .94); var c0 = (FrameworkElement)W.Content; c0.RenderTransformOrigin = new Point(centre ? .5 : .85, centre ? .5 : 0); c0.RenderTransform = z; var an = new DoubleAnimation(.94, 1, TimeSpan.FromMilliseconds(260)) { EasingFunction = new BackEase { Amplitude = .35, EasingMode = EasingMode.EaseOut } }; z.BeginAnimation(ScaleTransform.ScaleXProperty, an); z.BeginAnimation(ScaleTransform.ScaleYProperty, an); } }
            if (App.Test) return this;
            wasDown = Down(); t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(25) }; t.Tick += delegate { Poll(); }; t.Start();
            return this;
        }
        static bool Down() { return (N.GetAsyncKeyState(1) & 0x8000) != 0 || (N.GetAsyncKeyState(2) & 0x8000) != 0; }
        void Poll()
        {
            if ((N.GetAsyncKeyState(27) & 0x8000) != 0) { Close(); return; }
            bool d = Down(); if (d && !wasDown)
            {
                POINT p; N.GetCursorPos(out p); var q = new Point(p.X / App.S, p.Y / App.S);
                bool inside = q.X >= rx && q.X <= rx + rw && q.Y >= ry && q.Y <= ry + W.ActualHeight - 2 * M;
                if (!inside && (Keep == null || !Keep(q))) { Close(); return; }
            }
            wasDown = d;
        }
        bool dead;
        public void Close() { if (dead) return; dead = true; if (t != null) t.Stop(); if (Current == this) Current = null; if (App.Test || !W.IsVisible) W.Close(); else { W.IsHitTestVisible = false; UI.Fade((UIElement)W.Content, 1, 0, 150, W.Close); } if (Closed != null) Closed(); }
        public static void CloseAll() { if (Current != null) Current.Close(); }

        public static Pop Menu(IEnumerable<MItem> items)
        {
            var sp = new StackPanel { Margin = new Thickness(5), MinWidth = 190 };
            bool checks = items.Any(i => i.Check); Grid.SetIsSharedSizeScope(sp, true);
            foreach (var it in items)
            {
                if (it.Sep) { sp.Children.Add(new Rectangle { Height = 1, Fill = UI.Line, Margin = new Thickness(9, 5, 9, 5) }); continue; }
                var g = new Grid { Margin = new Thickness(9, 0, 9, 0) };
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(checks ? 18 : 0) }); g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto, SharedSizeGroup = "a" });
                g.ColumnDefinitions.Add(new ColumnDefinition()); g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto, SharedSizeGroup = "k" });
                var tx = UI.T(it.Text, 13.5, it.Off ? UI.B(UI.Dark ? "#66FFFFFF" : "#55000000") : UI.Text); tx.MaxWidth = 330; Grid.SetColumn(tx, 1); g.Children.Add(tx);
                var kx = UI.T(it.Key, 12.5, UI.Sub); kx.Margin = new Thickness(28, 0, 0, 0); Grid.SetColumn(kx, 3); g.Children.Add(kx);
                TextBlock ck = null; if (it.Check) { ck = UI.G(0xE73E, 10, UI.Text); ck.HorizontalAlignment = HorizontalAlignment.Left; g.Children.Add(ck); }
                var b = new Border { Height = 27, CornerRadius = new CornerRadius(7), Background = Brushes.Transparent, Child = g };
                if (!it.Off)
                {
                    var act = it.Do;
                    b.MouseEnter += delegate { b.Background = UI.Blue; tx.Foreground = kx.Foreground = Brushes.White; if (ck != null) ck.Foreground = Brushes.White; };
                    b.MouseLeave += delegate { b.Background = Brushes.Transparent; tx.Foreground = UI.Text; kx.Foreground = UI.Sub; if (ck != null) ck.Foreground = UI.Text; };
                    UI.Click(b, delegate { b.Background = Brushes.Transparent; var bl = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(55) }; int bn = 0; bl.Tick += delegate { if (bn++ == 0) { b.Background = UI.Blue; return; } bl.Stop(); CloseAll(); act(); }; bl.Start(); });
                }
                sp.Children.Add(b);
            }
            return new Pop(sp, 11, false) { IsMenu = true };
        }
    }

    // A small macOS-style window with working traffic-light buttons.
    static class Dialogs
    {
        static FrameworkElement Light(string c, string glyph, Action a)
        {
            var g = new Grid { Width = 15, Height = 15, Margin = new Thickness(0, 0, 8, 0), Background = Brushes.Transparent }; g.Children.Add(new Ellipse { Fill = UI.B(c), Stroke = UI.B("#26000000"), StrokeThickness = .7 });
            if (a != null) { g.Children.Add(new System.Windows.Shapes.Path { Data = Geometry.Parse(glyph), Stroke = UI.B("#A0000000"), StrokeThickness = 1.3, Width = 9, Height = 9, Visibility = Visibility.Hidden, IsHitTestVisible = false }); g.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs m) { m.Handled = true; }; UI.Click(g, a); } return g;
        }

        public static Window Panel(FrameworkElement body, double width, bool lights)
        {
            var w = UI.Bare(); w.Width = width + 60; w.SizeToContent = SizeToContent.Height;
            var g = new Grid { Margin = new Thickness(30) };
            g.Children.Add(new Border { CornerRadius = new CornerRadius(12), Background = UI.B(UI.Dark ? "#28292E" : "#F6F6F8"), BorderBrush = UI.Line, BorderThickness = new Thickness(1), Effect = new DropShadowEffect { BlurRadius = 30, ShadowDepth = 9, Direction = 270, Opacity = .4 } });
            g.Children.Add(body);
            if (lights)
            {
                var l = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(13, 13, 0, 0), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
                w.ShowInTaskbar = true; l.Children.Add(Light("#FF5F57", "M2,2 L7,7 M7,2 L2,7", w.Close)); l.Children.Add(Light("#FEBC2E", "M1.5,4.5 L7.5,4.5", delegate { Genie.Minimize(new WindowInteropHelper(w).Handle); })); l.Children.Add(Light("#D0D0D4", "", null)); g.Children.Add(l);
                // The marks show on every button as soon as the pointer is near any of them.
                l.Background = Brushes.Transparent; Action<Visibility> mark = v => { foreach (Grid z in l.Children) if (z.Children.Count > 1) z.Children[1].Visibility = v; }; l.MouseEnter += delegate { mark(Visibility.Visible); }; l.MouseLeave += delegate { mark(Visibility.Hidden); };
            }
            w.Content = g; w.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { /* only the title area: dragging swallows the click that buttons need */ if (e.GetPosition(g).Y < 42) try { w.DragMove(); } catch { } };
            w.KeyDown += delegate(object s, KeyEventArgs e) { if (e.Key == Key.Escape) w.Close(); };
            w.Measure(new Size(width + 60, 2000)); g.Measure(new Size(width + 60, 2000));
            UI.Place(w, (UI.PW - width - 60) / 2, Math.Max(20, (UI.PH - g.DesiredSize.Height) * .36)); if (!lights) N.ToolWindow(w); w.Show(); w.Activate(); return w;
        }

        static Border Button(string t, bool primary, Action a)
        {
            var x = UI.T(t, 13, primary ? Brushes.White : UI.Text, FontWeights.Medium); x.HorizontalAlignment = HorizontalAlignment.Center;
            var b = new Border { Height = 30, CornerRadius = new CornerRadius(7), Background = primary ? UI.Blue : UI.B(UI.Dark ? "#4A4B52" : "#E1E2E6"), Child = x, Margin = new Thickness(4, 0, 4, 0) }; UI.Click(b, a); return b;
        }

        // Asked once, the first time ashikuOS starts. Changed later in System Settings > Desktop & Dock.
        public static bool Refresh { get { return Conf.Get("refresh", "1") == "1"; } }
        public static Window AskRefresh()
        {
            Conf.Set("refresh", "1"); Window w = null; var sp = new StackPanel { Margin = new Thickness(24, 42, 24, 20) }; sp.Children.Add(new Image { Source = Icons.AppIcon(128), Width = 64, Height = 64, Margin = new Thickness(0, 0, 0, 10) });
            Action<string, double, Brush, FontWeight, double> say = (x, z, b, f, gap) => { var t = UI.T(x, z, b, f); t.TextAlignment = TextAlignment.Center; t.TextWrapping = TextWrapping.Wrap; t.TextTrimming = TextTrimming.None; t.Margin = new Thickness(0, 0, 0, gap); sp.Children.Add(t); };
            say("Keep “Refresh” in the right-click menu?", 14, UI.Text, FontWeights.Bold, 6); say("A Mac does not have it. Folders update by themselves and F5 works either way. You can change this any time in System Settings > Desktop & Dock.", 12, UI.Sub, FontWeights.Normal, 16);
            var g = new Grid(); g.ColumnDefinitions.Add(new ColumnDefinition()); g.ColumnDefinitions.Add(new ColumnDefinition()); var no = Button("No", false, delegate { Conf.Set("refresh", "0"); w.Close(); }); var yes = Button("Yes", true, delegate { w.Close(); }); Grid.SetColumn(yes, 1); g.Children.Add(no); g.Children.Add(yes); sp.Children.Add(g);
            w = Panel(sp, 320, true); return w;
        }
        public static Window AskUpdate()
        {
            Conf.Set("update", "0"); Window w = null; var sp = new StackPanel { Margin = new Thickness(24, 42, 24, 20) }; sp.Children.Add(new Image { Source = Icons.AppIcon(128), Width = 64, Height = 64, Margin = new Thickness(0, 0, 0, 10) });
            Action<string, double, Brush, FontWeight, double> say = (x, z, b, f, gap) => { var t = UI.T(x, z, b, f); t.TextAlignment = TextAlignment.Center; t.TextWrapping = TextWrapping.Wrap; t.TextTrimming = TextTrimming.None; t.Margin = new Thickness(0, 0, 0, gap); sp.Children.Add(t); };
            say("Keep ashikuOS up to date by itself?", 14, UI.Text, FontWeights.Bold, 6); say("Once a day it looks on GitHub for a new version and installs it the next time ashikuOS opens. Nothing about you is sent. You can change this any time in System Settings > General.", 12, UI.Sub, FontWeights.Normal, 16);
            var g = new Grid(); g.ColumnDefinitions.Add(new ColumnDefinition()); g.ColumnDefinitions.Add(new ColumnDefinition()); var no = Button("No", false, delegate { w.Close(); }); var yes = Button("Yes", true, delegate { Updates.Set(true); w.Close(); }); Grid.SetColumn(yes, 1); g.Children.Add(no); g.Children.Add(yes); sp.Children.Add(g);
            w = Panel(sp, 320, true); return w;
        }
        // Says that something takes a while; it closes by itself when that is done.
        public static Window Busy(string title, Action stop)
        {
            Window w = null; var sp = new StackPanel { Margin = new Thickness(18, 18, 18, 16) }; var t = UI.T(title, 13, UI.Text, FontWeights.SemiBold); t.TextWrapping = TextWrapping.Wrap; sp.Children.Add(t); sp.Children.Add(new ProgressBar { IsIndeterminate = true, Height = 5, Margin = new Thickness(0, 12, 0, 14), Foreground = UI.Blue, Background = UI.Line, BorderThickness = new Thickness(0) }); var b = Button("Cancel", false, delegate { stop(); w.Close(); }); b.Width = 96; b.HorizontalAlignment = HorizontalAlignment.Right; sp.Children.Add(b); w = Panel(sp, 300, false); return w;
        }
        public static Window Tell(string title, string text)
        {
            Window w = null; var sp = new StackPanel { Margin = new Thickness(18, 20, 18, 16) }; foreach (var t in new[] { UI.T(title, 14, UI.Text, FontWeights.SemiBold), UI.T(text, 12, UI.Sub) }) { t.TextAlignment = TextAlignment.Center; t.TextWrapping = TextWrapping.Wrap; t.TextTrimming = TextTrimming.None; t.Margin = new Thickness(0, 0, 0, 8); sp.Children.Add(t); } sp.Children.Add(Button("OK", true, delegate { w.Close(); })); w = Panel(sp, 280, false); return w;
        }
        public static Window Ask(string title, string text, string yes, Action act)
        {
            Window w = null; var sp = new StackPanel { Margin = new Thickness(18, 20, 18, 16) };
            sp.Children.Add(new Image { Source = Icons.AppIcon(128), Width = 60, Height = 60, Margin = new Thickness(0, 0, 0, 10) });
            foreach (var t in new[] { UI.T(title, 14, UI.Text, FontWeights.SemiBold), UI.T(text, 12, UI.Sub) }) { t.TextAlignment = TextAlignment.Center; t.TextWrapping = TextWrapping.Wrap; t.TextTrimming = TextTrimming.None; t.Margin = new Thickness(0, 0, 0, 7); sp.Children.Add(t); }
            var g = new Grid { Margin = new Thickness(0, 8, 0, 0) }; g.ColumnDefinitions.Add(new ColumnDefinition()); g.ColumnDefinitions.Add(new ColumnDefinition());
            g.Children.Add(Button("Cancel", false, delegate { w.Close(); })); var y = Button(yes, true, delegate { w.Close(); act(); }); Grid.SetColumn(y, 1); g.Children.Add(y); sp.Children.Add(g);
            w = Panel(sp, 280, false); return w;
        }

        public static Window About()
        {
            var sp = new StackPanel { Margin = new Thickness(26, 42, 26, 22) }; Action<string, double, Brush, FontWeight, double> say = (x, z, b, w, gap) => { var t = UI.T(x, z, b, w); t.TextAlignment = TextAlignment.Center; t.TextWrapping = TextWrapping.Wrap; t.TextTrimming = TextTrimming.None; t.Margin = new Thickness(0, 0, 0, gap); sp.Children.Add(t); };
            sp.Children.Add(new Image { Source = Icons.AppIcon(256), Width = 104, Height = 104, Margin = new Thickness(0, 0, 0, 8) }); say("ashikuOS", 25, UI.Text, FontWeights.Bold, 0); say("Launcher " + App.Version + "", 12, UI.Sub, FontWeights.Normal, 14);
            string cpu = "", os = ""; double ram = new Sys.Mem().TotalGB;
            try { using (var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0")) cpu = System.Text.RegularExpressions.Regex.Replace((string)k.GetValue("ProcessorNameString"), @"\((R|TM)\)| CPU| @.*$", "").Trim(); } catch { }
            try { using (var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion")) { int b = int.Parse((string)k.GetValue("CurrentBuild")); os = (b >= 22000 ? "Windows 11 " : "Windows 10 ") + k.GetValue("DisplayVersion") + " (" + b + ")"; } } catch { }
            string disk = "–"; try { var d = new DriveInfo(System.IO.Path.GetPathRoot(Environment.SystemDirectory)); disk = Math.Round(d.AvailableFreeSpace / 1073741824.0) + " GB free of " + Math.Round(d.TotalSize / 1073741824.0) + " GB"; } catch { }
            string scr = string.Join(", ", System.Windows.Forms.Screen.AllScreens.Select(z => z.Bounds.Width + " × " + z.Bounds.Height).ToArray());
            foreach (var p in new[] { new[] { "Name", Environment.MachineName }, new[] { "Chip", cpu }, new[] { "Graphics", Author.Graphics }, new[] { "Memory", Math.Round(ram) + " GB" }, new[] { "Displays", scr }, new[] { "Startup disk", disk }, new[] { "System", os } })
            {
                var g = new Grid { Margin = new Thickness(0, 2, 0, 2) }; g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(102) }); g.ColumnDefinitions.Add(new ColumnDefinition());
                var a = UI.T(p[0], 12, UI.Text, FontWeights.SemiBold); a.HorizontalAlignment = HorizontalAlignment.Right; a.Margin = new Thickness(0, 0, 10, 0); g.Children.Add(a); var c = UI.T(p[1], 12, UI.Sub); Grid.SetColumn(c, 1); g.Children.Add(c); sp.Children.Add(g);
            }
            sp.Children.Add(new Rectangle { Height = 1, Fill = UI.Line, Margin = new Thickness(0, 14, 0, 14) }); say("Made by " + Author.Name, 14, UI.Text, FontWeights.SemiBold, 2); say(Author.Role, 12, UI.Sub, FontWeights.Normal, 10);
            var links = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Center }; foreach (var l in Author.Links) { string u = l[1]; var t = UI.T(l[0], 12, UI.Blue, FontWeights.Medium); var b = new Border { Child = t, Padding = new Thickness(9, 3, 9, 4), CornerRadius = new CornerRadius(6), Background = Brushes.Transparent }; b.MouseEnter += delegate { b.Background = UI.B(UI.Dark ? "#18FFFFFF" : "#0C000000"); }; b.MouseLeave += delegate { b.Background = Brushes.Transparent; }; UI.Click(b, delegate { MenuBar.Raw(u); }); links.Children.Add(b); } sp.Children.Add(links);
            var row = new Grid { Margin = new Thickness(0, 14, 0, 0) }; row.ColumnDefinitions.Add(new ColumnDefinition()); var more = Button("More Info…", false, delegate { SettingsWin.Open("General"); }); row.Children.Add(more); if (Author.CanSupport) { row.ColumnDefinitions.Add(new ColumnDefinition()); var su = Button("Support the dev", true, delegate { Author.Support(); }); Grid.SetColumn(su, 1); row.Children.Add(su); } sp.Children.Add(row);
            return Panel(sp, 380, true);
        }
    }
}

namespace AshikuOS.Sys
{
    class Mem
    {
        [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern bool GetPhysicallyInstalledSystemMemory(out long kb);
        public double TotalGB { get { long k; return GetPhysicallyInstalledSystemMemory(out k) ? k / 1048576.0 : 0; } }
    }
}
