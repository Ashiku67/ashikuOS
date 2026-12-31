using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace AshikuOS
{
    static class Find
    {
        public static List<AppInfo> Apps_(string q)
        {
            q = q.Trim(); var c = StringComparison.CurrentCultureIgnoreCase; if (q == "") return new List<AppInfo>();
            var all = new List<AppInfo> { Apps.Finder }; all.AddRange(Apps.All);
            return all.Select(a => new { a, s = a.Name.StartsWith(q, c) ? 0 : a.Name.Split(' ', '-', '.').Any(w => w.StartsWith(q, c)) ? 1 : a.Name.IndexOf(q, c) >= 0 ? 2 : 9 }).Where(x => x.s < 9).OrderBy(x => x.s).ThenBy(x => x.a.Name.Length).Select(x => x.a).ToList();
        }
        public static string Calc(string q)
        {
            if (!Regex.IsMatch(q, @"^[\d\s.+\-*/()]+$") || !Regex.IsMatch(q, @"\d\s*[+\-*/]\s*[\d(\-.]")) return null;
            try { double v = Convert.ToDouble(new DataTable { Locale = CultureInfo.InvariantCulture }.Compute(Regex.Replace(q, @"(?<![\d.])(\d+)(?![\d.])", "$1.0"), null), CultureInfo.InvariantCulture); return double.IsInfinity(v) || double.IsNaN(v) ? null : v.ToString("#,0.##########", CultureInfo.InvariantCulture); } catch { return null; }
        }
        public static List<string> Files(string q)
        {
            var r = new List<string>(); q = Regex.Replace(q, @"[\[\]%_'""]", "").Trim(); if (q.Length < 2) return r;
            try
            {
                using (var c = new OleDbConnection("Provider=Search.CollatorDSO;Extended Properties='Application=Windows';"))
                {
                    c.Open(); string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile).Replace('\\', '/').Replace("'", "''");
                    using (var k = new OleDbCommand("SELECT TOP 5 System.ItemPathDisplay FROM SYSTEMINDEX WHERE SCOPE='file:" + home + "' AND System.FileName LIKE '%" + q + "%' ORDER BY System.DateModified DESC", c))
                    using (var d = k.ExecuteReader()) while (d.Read()) { string p = d[0] as string; if (p != null) r.Add(p); }
                }
            }
            catch { }
            return r;
        }
    }

    class Spot
    {
        class Row { public string Title, Sub; public ImageSource Icon; public int Glyph; public Action Do; public Border El; }
        readonly Pop pop; readonly TextBox tb; readonly StackPanel list; List<Row> rows = new List<Row>(); int sel, seq; public Window W { get { return pop.W; } }
        public Spot()
        {
            var root = new StackPanel { Width = 680 }; var top = new Grid { Height = 64 }; var g = UI.G(0xE721, 21, UI.Sub); g.HorizontalAlignment = HorizontalAlignment.Left; g.Margin = new Thickness(22, 0, 0, 0); top.Children.Add(g);
            var hint = UI.T("Spotlight Search", 24, UI.Sub); hint.Margin = new Thickness(60, 0, 0, 2); hint.Opacity = .65; hint.IsHitTestVisible = false; top.Children.Add(hint);
            tb = new TextBox { FontSize = 24, FontFamily = UI.Big, Background = Brushes.Transparent, BorderThickness = new Thickness(0), Foreground = UI.Text, CaretBrush = UI.Blue, Margin = new Thickness(58, 0, 16, 2), VerticalAlignment = VerticalAlignment.Center, FocusVisualStyle = null }; top.Children.Add(tb);
            list = new StackPanel { Margin = new Thickness(8, 0, 8, 0) }; root.Children.Add(top); root.Children.Add(list); pop = new Pop(root, 24, true) { GlassH = 740 };
            tb.TextChanged += delegate { hint.Visibility = tb.Text == "" ? Visibility.Visible : Visibility.Hidden; Query(); };
            tb.PreviewKeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Key == Key.Down) { Sel(sel + 1); e.Handled = true; } else if (e.Key == Key.Up) { Sel(sel - 1); e.Handled = true; } else if (e.Key == Key.Escape) pop.Close();
                else if (e.Key == Key.Enter && rows.Count > 0) { var d = rows[sel].Do; pop.Close(); if (d != null) d(); }
            };
        }
        public Spot Show(string text = "") { pop.ShowAt(UI.PW / 2, UI.PH * .22, false, true); tb.Focus(); Keyboard.Focus(tb); tb.Text = text; return this; }
        void Query()
        {
            string q = tb.Text.Trim(); int my = ++seq; var r = new List<Row>(); if (q == "") { Draw(r); return; }
            string c = Find.Calc(q); if (c != null) r.Add(new Row { Title = "= " + c, Sub = "Calculator. Press Enter to copy", Glyph = 0xE8EF, Do = delegate { try { Clipboard.SetText(c); } catch { } } });
            string at = Paths.Net(q) ? null : Paths.Find(q, null); if (at != null) r.Add(new Row { Title = System.IO.Path.GetFileName(at.TrimEnd('\\')) == "" ? at : System.IO.Path.GetFileName(at.TrimEnd('\\')), Sub = "Show in Finder: " + at, Glyph = 0xE838, Do = delegate { FinderWin.Reach(at); } });
            foreach (var a in Find.Apps_(q).Take(6)) { var z = a; if (z.Icon == null) Apps.Icon(z); r.Add(new Row { Title = a.Name, Sub = "Application", Icon = a.Icon, Do = z.Launch }); }
            var web = new Row { Title = "Search the web for “" + q + "”", Sub = "Google", Glyph = 0xE774, Do = delegate { MenuBar.Go("https://www.google.com/search?q=" + Uri.EscapeDataString(q)); } };
            var now = r.ToList(); now.Add(web); Draw(now); if (App.Test) return;
            var ui = Dispatcher.CurrentDispatcher;
            ThreadPool.QueueUserWorkItem(delegate { Thread.Sleep(180); if (my != seq) return; var f = Find.Files(q); if (f.Count == 0) return; ui.BeginInvoke((Action)delegate { if (my != seq) return; foreach (string p in f) { string path = p; r.Add(new Row { Title = System.IO.Path.GetFileName(p), Sub = System.IO.Path.GetDirectoryName(p), Icon = N.ShellIcon(p, 64), Glyph = 0xE8A5, Do = delegate { MenuBar.Go(path); } }); } r.Add(web); int k = sel; Draw(r); Sel(k); }); });
        }
        void Draw(List<Row> r)
        {
            rows = r; list.Children.Clear(); list.Margin = new Thickness(10, 0, 10, r.Count > 0 ? 10 : 0);
            for (int i = 0; i < r.Count; i++)
            {
                var x = r[i]; int k = i; var g = new Grid { Margin = new Thickness(9, 0, 9, 0) }; g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(50) }); g.ColumnDefinitions.Add(new ColumnDefinition());
                if (x.Icon != null) { var im = new Image { Source = x.Icon, Width = 36, Height = 36, HorizontalAlignment = HorizontalAlignment.Left }; RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality); g.Children.Add(im); } else { var gl = UI.G(x.Glyph, 20, UI.Sub); gl.HorizontalAlignment = HorizontalAlignment.Left; gl.Margin = new Thickness(8, 0, 0, 0); g.Children.Add(gl); }
                var v = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; v.Children.Add(UI.T(x.Title, 14, UI.Text, FontWeights.Medium)); v.Children.Add(UI.T(x.Sub, 11, UI.Sub)); Grid.SetColumn(v, 1); g.Children.Add(v);
                x.El = new Border { Height = 54, CornerRadius = new CornerRadius(14), Background = Brushes.Transparent, Child = g }; x.El.MouseMove += delegate { if (sel != k) Sel(k); }; UI.Click(x.El, delegate { pop.Close(); x.Do(); }); list.Children.Add(x.El);
            }
            Sel(0);
        }
        void Sel(int i)
        {
            if (rows.Count == 0) { sel = 0; return; } sel = Math.Max(0, Math.Min(rows.Count - 1, i));
            for (int k = 0; k < rows.Count; k++) { bool on = k == sel; rows[k].El.Background = on ? UI.Blue : Brushes.Transparent; foreach (TextBlock t in ((StackPanel)((Grid)rows[k].El.Child).Children[1]).Children) t.Foreground = on ? Brushes.White : t.FontSize > 12 ? UI.Text : UI.Sub; }
        }
    }

    class Pad
    {
        public static Pad Current; public readonly Window W; readonly Canvas strip = new Canvas(); readonly StackPanel dots; readonly TextBox tb; List<AppInfo> shown = new List<AppInfo>(); int page, pages; const int Cols = 7, Rows = 5; readonly double gw, gh; readonly TranslateTransform tt = new TranslateTransform(); DateTime wheel; bool closing; Grid face; readonly ScaleTransform zoom = new ScaleTransform(1, 1);
        public Pad()
        {
            Current = this; W = App.Test ? UI.Bare() : new Window { WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, Topmost = true, Background = Brushes.Black, WindowStartupLocation = WindowStartupLocation.Manual, UseLayoutRounding = true, FontFamily = UI.Font, Title = "ashikuOS" }; W.Width = UI.PW; W.Height = UI.PH; UI.Place(W, 0, 0); gw = UI.PW * .82; gh = UI.PH - 118 - 108;
            var root = new Grid { Background = new ImageBrush(UI.WallBlur) { Stretch = Stretch.Fill } }; root.Children.Add(new Border { Background = UI.B("#59000000") });
            var sb = new Border { Width = 250, Height = 32, CornerRadius = new CornerRadius(8), Background = UI.B("#33FFFFFF"), BorderBrush = UI.B("#4DFFFFFF"), BorderThickness = new Thickness(1), VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 44, 0, 0) };
            var sg = new Grid(); var gl = UI.G(0xE721, 12, UI.B("#D9FFFFFF")); gl.HorizontalAlignment = HorizontalAlignment.Left; gl.Margin = new Thickness(10, 0, 0, 0); sg.Children.Add(gl); var hint = UI.T("Search", 13, UI.B("#CCFFFFFF")); hint.Margin = new Thickness(32, 0, 0, 0); hint.IsHitTestVisible = false; sg.Children.Add(hint);
            tb = new TextBox { Background = Brushes.Transparent, BorderThickness = new Thickness(0), Foreground = Brushes.White, CaretBrush = Brushes.White, FontSize = UI.Size(13), FontFamily = UI.Font, Margin = new Thickness(30, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center }; sg.Children.Add(tb); sb.Child = sg; root.Children.Add(sb);
            var view = new Border { Width = UI.PW, Height = gh, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 108, 0, 0), ClipToBounds = true, Child = strip }; strip.RenderTransform = tt; root.Children.Add(view);
            dots = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 92) }; root.Children.Add(dots); var hold = new Grid(); if (!App.Test) hold.Children.Add(new Image { Source = UI.Screen(), Stretch = Stretch.Fill }); hold.Children.Add(root); W.Content = hold; face = root;
            root.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e) { if (!sb.IsMouseOver) Close(); };
            W.PreviewMouseWheel += delegate(object s, MouseWheelEventArgs e) { if ((DateTime.Now - wheel).TotalMilliseconds < 320) return; wheel = DateTime.Now; Page(page + (e.Delta < 0 ? 1 : -1)); };
            W.PreviewKeyDown += delegate(object s, KeyEventArgs e) { if (e.Key == Key.Escape) { if (tb.Text != "") tb.Text = ""; else Close(); } else if (e.Key == Key.Enter && tb.Text != "" && shown.Count > 0) Go(shown[0]); else if (e.Key == Key.PageDown || (e.Key == Key.Right && tb.Text == "")) { Page(page + 1); e.Handled = true; } else if (e.Key == Key.PageUp || (e.Key == Key.Left && tb.Text == "")) { Page(page - 1); e.Handled = true; } };
            tb.TextChanged += delegate { hint.Visibility = tb.Text == "" ? Visibility.Visible : Visibility.Hidden; Fill(); }; W.Deactivated += delegate { if (!App.Test && Pop.Current == null) Close(); };
            Fill(); N.ToolWindow(W); W.Show(); W.Activate(); tb.Focus(); UI.Fade(root, 0, 1, 220); if (App.Test) return;
            view.RenderTransform = zoom; zoom.CenterX = UI.PW / 2; zoom.CenterY = gh / 2; var an = new DoubleAnimation(1.22, 1, TimeSpan.FromMilliseconds(380)) { EasingFunction = new QuinticEase { EasingMode = EasingMode.EaseOut } }; var z = zoom; z.BeginAnimation(ScaleTransform.ScaleXProperty, an); z.BeginAnimation(ScaleTransform.ScaleYProperty, an);
        }
        void Go(AppInfo a) { Close(); a.Launch(); }
        void Fill()
        {
            strip.Children.Clear(); shown = tb.Text.Trim() == "" ? new[] { Apps.Finder }.Concat(Apps.All).ToList() : Find.Apps_(tb.Text); double cw = gw / Cols, ch = gh / Rows, x0 = (UI.PW - gw) / 2; double ic = Math.Min(92, ch * .58);
            for (int i = 0; i < shown.Count; i++)
            {
                var a = shown[i]; int pg = i / (Cols * Rows), k = i % (Cols * Rows); var im = new Image { Width = ic, Height = ic, Source = a.Icon }; RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality);
                if (a.Icon == null && i < Cols * Rows && Apps.Quick(a)) { Apps.Icon(a); im.Source = a.Icon; } if (a.Icon == null) { var b = im; W.Dispatcher.BeginInvoke(DispatcherPriority.Background, (Action)delegate { if (closing) return; Apps.Icon(a); b.Source = a.Icon; }); }
                var t = UI.T(a.Name, 13, Brushes.White, FontWeights.Medium); t.HorizontalAlignment = HorizontalAlignment.Center; t.MaxWidth = cw - 26; t.Margin = new Thickness(0, 7, 0, 0);
                var sp = new StackPanel { Background = Brushes.Transparent, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }; sp.Children.Add(im); sp.Children.Add(t);
                sp.MouseLeftButtonDown += delegate { im.Opacity = .6; }; sp.MouseLeave += delegate { im.Opacity = 1; }; UI.Click(sp, delegate { Go(a); });
                sp.MouseRightButtonUp += delegate(object s, MouseButtonEventArgs e) { bool on = App.Dock.IsPinned(a); var p = e.GetPosition(W); Pop.Menu(new[] { new MItem("Open", "", delegate { Go(a); }), new MItem("Keep in Dock", "", delegate { if (on) App.Dock.Unpin(a); else App.Dock.Pin(a); }) { Check = on } }).ShowAt(p.X, p.Y); };
                var cell = new Grid { Width = cw, Height = ch }; cell.Children.Add(sp); Canvas.SetLeft(cell, pg * UI.PW + x0 + (k % Cols) * cw); Canvas.SetTop(cell, (k / Cols) * ch); strip.Children.Add(cell);
            }
            pages = Math.Max(1, (shown.Count + Cols * Rows - 1) / (Cols * Rows)); page = 0; tt.BeginAnimation(TranslateTransform.XProperty, null); tt.X = 0; Dots();
        }
        void Dots() { dots.Children.Clear(); for (int i = 0; i < pages; i++) { int k = i; var h = new Border { Padding = new Thickness(6), Background = Brushes.Transparent, Child = new Ellipse { Width = 8, Height = 8, Fill = UI.B(i == page ? "#FFFFFFFF" : "#66FFFFFF") } }; UI.Click(h, delegate { Page(k); }); dots.Children.Add(h); } }
        void Page(int p) { p = Math.Max(0, Math.Min(pages - 1, p)); if (p == page) return; page = p; tt.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(-page * UI.PW, TimeSpan.FromMilliseconds(380)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } }); Dots(); }
        public void Close() { if (closing) return; closing = true; Current = null; Pop.CloseAll(); var an = new DoubleAnimation(1, 1.16, TimeSpan.FromMilliseconds(200)); zoom.BeginAnimation(ScaleTransform.ScaleXProperty, an); zoom.BeginAnimation(ScaleTransform.ScaleYProperty, an); UI.Fade(face, 1, 0, 200, W.Close); }
    }
}
