using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace AshikuOS
{
    // Who made this, and how to say thanks. Everything About shows about the maker is in this one file.
    static class Author
    {
        public const string Name = "Ashikul Islam", Role = "UI/UX, product and web designer in Dhaka, Bangladesh", Site = "https://ashikul.info/", Source = "https://github.com/Ashiku67/ashikuOS";
        // Leave empty to hide. The Support button only appears when at least one is filled in.
        public const string Mobile = "01841410831", PayPal = "paypal@ashikul.info";
        public static readonly string[][] Links = {
            new[] { "Website", Site }, new[] { "LinkedIn", "https://www.linkedin.com/in/ashikuixx" }, new[] { "Behance", "https://www.behance.net/ashiku67" }, new[] { "Dribbble", "https://dribbble.com/ashiku67" },
            new[] { "Facebook", "https://www.facebook.com/Ashiku67" }, new[] { "Instagram", "https://instagram.com/ashiku67" }, new[] { "Fiverr", "https://www.fiverr.com/obakgd" }, new[] { "GitHub", "https://github.com/Ashiku67" } };
        public static bool CanSupport { get { return Mobile.Length + PayPal.Length > 0; } }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct DD { public int cb; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string name; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string text; public int flags; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string id; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string key; }
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool EnumDisplayDevices(string d, uint i, ref DD dd, uint f);
        public static string Graphics { get { for (uint i = 0; i < 16; i++) { var d = new DD { cb = Marshal.SizeOf(typeof(DD)) }; if (!EnumDisplayDevices(null, i, ref d, 0)) break; if ((d.flags & 4) != 0) return d.text; } return "–"; } }

        static ImageSource Logo(string n) { var b = new System.Windows.Media.Imaging.BitmapImage(); b.BeginInit(); b.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad; b.StreamSource = typeof(Author).Assembly.GetManifestResourceStream(n + ".png"); b.EndInit(); b.Freeze(); return b; }
        // A cup with the maker's mark on it. The steam moves only while this window is open.
        static FrameworkElement Cup()
        {
            var c = new Canvas { Width = 150, Height = 128 }; Action<string, Brush, Pen> add = (d, f, p) => { var q = new System.Windows.Shapes.Path { Data = Geometry.Parse(d), Fill = f }; if (p != null) { q.Stroke = p.Brush; q.StrokeThickness = p.Thickness; q.StrokeStartLineCap = q.StrokeEndLineCap = PenLineCap.Round; } c.Children.Add(q); };
            double[] sx = { 56, 72, 88 }; for (int i = 0; i < 3; i++)
            {
                var st = new System.Windows.Shapes.Path { Data = Geometry.Parse("M0,34 C-9,25 9,19 0,10 C-5,5 -1,2 1,0"), Stroke = UI.B("#E6FFFFFF"), StrokeThickness = 4, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, Opacity = .75 }; Canvas.SetLeft(st, sx[i]); Canvas.SetTop(st, i == 1 ? 0 : 7); c.Children.Add(st); if (App.Test || App.Light) continue;
                var mv = new TranslateTransform(); st.RenderTransform = mv; var span = new Duration(TimeSpan.FromSeconds(2.6)); var at = TimeSpan.FromSeconds(-i * .8); var up = new DoubleAnimation(7, -7, span) { RepeatBehavior = RepeatBehavior.Forever, BeginTime = at }; var fade = new DoubleAnimationUsingKeyFrames { Duration = span, RepeatBehavior = RepeatBehavior.Forever, BeginTime = at }; foreach (var k in new[] { new[] { 0, 0.0 }, new[] { .35, .85 }, new[] { .65, .7 }, new[] { 1, 0.0 } }) fade.KeyFrames.Add(new LinearDoubleKeyFrame(k[1], KeyTime.FromPercent(k[0])));
                Timeline.SetDesiredFrameRate(up, 30); Timeline.SetDesiredFrameRate(fade, 30); mv.BeginAnimation(TranslateTransform.YProperty, up); st.BeginAnimation(UIElement.OpacityProperty, fade);
            }
            add("M22,118 A50,7 0 1 1 122,118 A50,7 0 1 1 22,118 Z", UI.B("#26401C00"), null); add("M106,60 C134,54 134,92 101,90", null, new Pen(UI.B("#FFFFFF"), 8.5));
            add("M34,46 L110,46 L105,98 C104,109 98,114 88,114 L56,114 C46,114 40,109 39,98 Z", Icons.Grad("#FFFFFF", "#F1E4D8"), null); add("M34,46 A38,7.5 0 1 1 110,46 A38,7.5 0 1 1 34,46 Z", UI.B("#FFFFFF"), null); add("M40,46.6 A32,5.2 0 1 1 104,46.6 A32,5.2 0 1 1 40,46.6 Z", Icons.Grad("#5B321A", "#8A5330"), null);
            var lg = new System.Windows.Shapes.Path { Data = Icons.Logo, Fill = UI.B("#3A2415"), Stretch = Stretch.Uniform, Width = 42 }; Canvas.SetLeft(lg, 51); Canvas.SetTop(lg, 70); c.Children.Add(lg); return c;
        }
        public static Window Support()
        {
            var all = new StackPanel { Margin = new Thickness(1) }; var top = new Grid { Height = 176 }; top.Children.Add(new Border { CornerRadius = new CornerRadius(11, 11, 0, 0), Background = new LinearGradientBrush(new GradientStopCollection { new GradientStop(Icons.C("#F6C48B"), 0), new GradientStop(Icons.C("#E0915A"), .6), new GradientStop(Icons.C("#B9653A"), 1) }, new Point(.1, 0), new Point(.9, 1)) });
            top.Children.Add(new System.Windows.Shapes.Ellipse { Width = 250, Height = 250, Fill = new RadialGradientBrush(Icons.C("#59FFFFFF"), Icons.C("#00FFFFFF")), Margin = new Thickness(0, -30, 0, -44), HorizontalAlignment = HorizontalAlignment.Center }); var cup = Cup(); cup.HorizontalAlignment = HorizontalAlignment.Center; cup.VerticalAlignment = VerticalAlignment.Bottom; cup.Margin = new Thickness(8, 0, 0, 14); top.Children.Add(cup); all.Children.Add(top);
            var sp = new StackPanel { Margin = new Thickness(26, 20, 26, 24) }; all.Children.Add(sp); Action<string, double, Brush, FontWeight, double> say = (s, z, b, w, gap) => { var t = UI.T(s, z, b, w); t.TextAlignment = TextAlignment.Center; t.TextWrapping = TextWrapping.Wrap; t.TextTrimming = TextTrimming.None; t.Margin = new Thickness(0, 0, 0, gap); sp.Children.Add(t); };
            say("Buy me a cup of coffee", 22, UI.Text, FontWeights.Bold, 5); say("If ashikuOS made your day nicer, a coffee keeps it going. Any amount is lovely.", 13, UI.Sub, FontWeights.Normal, 18);
            foreach (var p in new[] { new[] { Mobile, "Send money", "bkash", "nagad", "upay" }, new[] { PayPal, "From anywhere", "paypal" } })
            {
                if (p[0] == "") continue; string v = p[0]; var l = new StackPanel { Margin = new Thickness(16, 14, 16, 14) }; var row = new DockPanel { Margin = new Thickness(0, 0, 0, 11) }; var logos = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right }; var cap = UI.T(p[1], 12, UI.Sub, FontWeights.Medium); DockPanel.SetDock(cap, System.Windows.Controls.Dock.Left); row.Children.Add(cap); row.Children.Add(logos); l.Children.Add(row);
                for (int i = 2; i < p.Length; i++) { var im = new Image { Source = Logo(p[i]), Width = 28, Height = 28 }; RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality); logos.Children.Add(new Border { Width = 42, Height = 42, CornerRadius = new CornerRadius(10), Background = Brushes.White, BorderBrush = UI.B("#1A000000"), BorderThickness = new Thickness(.8), Margin = new Thickness(8, 0, 0, 0), ToolTip = p[i] == "bkash" ? "bKash" : p[i] == "nagad" ? "Nagad" : p[i] == "upay" ? "Upay" : "PayPal", Child = im }); }
                var g = new Grid(); g.Children.Add(UI.T(v.Length == 11 ? v.Substring(0, 5) + " " + v.Substring(5) : v, 16.5, UI.Text, FontWeights.SemiBold)); var ct = UI.T("Copy", 13, Brushes.White, FontWeights.SemiBold); ct.HorizontalAlignment = HorizontalAlignment.Center; var c = new Border { MinWidth = 82, Height = 30, CornerRadius = new CornerRadius(15), Background = UI.B("#C46A38"), Child = ct, HorizontalAlignment = HorizontalAlignment.Right };
                var back = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) }; back.Tick += delegate { back.Stop(); ct.Text = "Copy"; c.Background = UI.B("#C46A38"); }; UI.Click(c, delegate { try { Clipboard.SetDataObject(v, true); ct.Text = "Copied"; c.Background = UI.B("#2FA84F"); back.Stop(); back.Start(); } catch (Exception e) { Conf.Log(e); } });
                g.Children.Add(c); l.Children.Add(g); sp.Children.Add(new Border { CornerRadius = new CornerRadius(12), Background = UI.B(UI.Dark ? "#333439" : "#FFFFFF"), BorderBrush = UI.Line, BorderThickness = new Thickness(.8), Child = l, Margin = new Thickness(0, 0, 0, 10) });
            }
            say("Thank you! – " + Name, 12, UI.Sub, FontWeights.Medium, 0); return Dialogs.Panel(all, 400, true);
        }
    }
}
