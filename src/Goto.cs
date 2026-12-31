using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace AshikuOS
{
    // Understands a folder or file written or pasted in any of the usual ways: C:\x, C:/x, "C:\x", ~\x, %APPDATA%\x, /c/x, file:///C:/x.
    static class Paths
    {
        static readonly string Home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        // The path in the way Windows writes it, without looking whether it is there. Null when the text is no path.
        public static string Tidy(string s, string from)
        {
            if (s == null) return null; s = s.Trim().Split('\r', '\n')[0].Trim().Trim('"', '\'', '`').Trim(); if (s == "" || s.Length > 2000) return null;
            try
            {
                if (s.StartsWith("file:", StringComparison.OrdinalIgnoreCase)) s = new Uri(s).LocalPath; s = Environment.ExpandEnvironmentVariables(s); if (s == "~" || s.StartsWith("~/") || s.StartsWith("~\\")) s = Home + s.Substring(1);
                var m = Regex.Match(s, "^/([a-zA-Z])(/.*)?$"); if (m.Success) s = m.Groups[1].Value.ToUpperInvariant() + ":" + (m.Groups[2].Success ? m.Groups[2].Value : "\\"); s = s.Replace('/', '\\'); if (Regex.IsMatch(s, "^[a-zA-Z]:$")) s += "\\";
                if (!Regex.IsMatch(s, @"^([a-zA-Z]:\\|\\\\)")) { if (from == null || !Path.IsPathRooted(from)) return null; s = Path.Combine(from, s.TrimStart('\\')); } return Path.GetFullPath(s);
            }
            catch (Exception) { return null; }
        }
        static bool There(string p) { return p != null && (Directory.Exists(p) || File.Exists(p)); }
        public static string Find(string s, string from) { string p = Tidy(s, from); if (There(p)) return p; if (p != null && p.Contains("%")) try { p = Path.GetFullPath(Uri.UnescapeDataString(p)); if (There(p)) return p; } catch (Exception) { } return null; }
        public static bool Net(string s) { return s != null && s.TrimStart(' ', '"').StartsWith("\\\\"); }
        // Folders that continue what is typed so far, hidden ones too.
        public static List<string> Next(string s, string from)
        {
            var r = new List<string>(); string p = Tidy(s, from); if (p == null || Net(p)) return r; bool end = s.TrimEnd().EndsWith("\\") || s.TrimEnd().EndsWith("/") || s.Trim() == "~"; string dir = end ? p : Path.GetDirectoryName(p), start = end ? "" : Path.GetFileName(p); if (dir == null) { dir = p; start = ""; }
            try { foreach (var d in new DirectoryInfo(dir).EnumerateDirectories()) if (d.Name.StartsWith(start, StringComparison.CurrentCultureIgnoreCase) && (d.Attributes & FileAttributes.System) == 0) { r.Add(d.FullName); if (r.Count >= 60) break; } } catch (Exception) { }
            return r.OrderBy(z => z, new FinderWin.Natural()).Take(6).ToList();
        }
        public static string Clip() { try { return Clipboard.ContainsText() ? Clipboard.GetText() : null; } catch (Exception) { return null; } }
    }

    // The panel that drops down in Finder to type or paste where to go.
    class GoBox : Border
    {
        readonly TextBox tb; readonly StackPanel rows; readonly TextBlock none; readonly Func<string> from; readonly Action<string> go; readonly Action close; List<string> next = new List<string>(); int sel = -1, seq; bool mute;
        public GoBox(Func<string> from, Action<string> go, Action close)
        {
            this.from = from; this.go = go; this.close = close; Width = 480; HorizontalAlignment = HorizontalAlignment.Center; VerticalAlignment = VerticalAlignment.Top; Margin = new Thickness(12, 10, 12, 0); CornerRadius = new CornerRadius(12); Background = UI.B(UI.Dark ? "#FF2E2F34" : "#FFF8F8FA"); BorderBrush = UI.Line; BorderThickness = new Thickness(1); Padding = new Thickness(12, 10, 12, 10); Visibility = Visibility.Collapsed; Panel.SetZIndex(this, 20);
            Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 26, ShadowDepth = 6, Direction = 270, Opacity = .28 };
            var s = new StackPanel(); Child = s; var t = UI.T("Go to Folder", 12, UI.Sub, FontWeights.SemiBold); t.Margin = new Thickness(4, 0, 0, 7); s.Children.Add(t);
            tb = new TextBox { Background = Brushes.Transparent, BorderThickness = new Thickness(0), Foreground = UI.Text, CaretBrush = UI.Text, FontSize = UI.Size(14), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 8, 0) }; var hint = UI.T("Type or paste a folder", 14, UI.Sub); hint.Margin = new Thickness(11, 0, 0, 0); hint.IsHitTestVisible = false; var g = new Grid(); g.Children.Add(hint); g.Children.Add(tb);
            s.Children.Add(new Border { Height = 34, CornerRadius = new CornerRadius(8), Background = UI.B(UI.Dark ? "#FF1E1F22" : "#FFFFFFFF"), BorderBrush = UI.Blue, BorderThickness = new Thickness(1.6), Child = g }); rows = new StackPanel { Margin = new Thickness(0, 6, 0, 0) }; s.Children.Add(rows); none = UI.T("There is no folder or file with that name", 12, UI.Sub); none.Margin = new Thickness(6, 2, 0, 2); none.Visibility = Visibility.Collapsed; s.Children.Add(none);
            tb.TextChanged += delegate { hint.Visibility = tb.Text == "" ? Visibility.Visible : Visibility.Hidden; none.Visibility = Visibility.Collapsed; if (!mute) Look(); };
            tb.PreviewKeyDown += delegate(object o, KeyEventArgs e)
            {
                e.Handled = true; if (e.Key == Key.Escape) close(); else if (e.Key == Key.Enter) Enter(sel >= 0 && sel < next.Count ? next[sel] : tb.Text); else if (e.Key == Key.Down) Pick(sel + 1); else if (e.Key == Key.Up) Pick(sel - 1); else if (e.Key == Key.Tab) { if (next.Count > 0) { tb.Text = next[Math.Max(0, sel)] + "\\"; tb.CaretIndex = tb.Text.Length; } } else e.Handled = false;
            };
        }
        public void Show(string text) { Visibility = Visibility.Visible; tb.Text = text ?? ""; none.Visibility = Visibility.Collapsed; if (tb.Text == "") Look(); tb.Focus(); Keyboard.Focus(tb); tb.SelectAll(); }
        void Enter(string s) { string p = Paths.Find(s, from()); if (p == null) { none.Visibility = Visibility.Visible; rows.Children.Clear(); next.Clear(); sel = -1; return; } close(); go(p); }
        void Pick(int i) { if (next.Count == 0) return; sel = Math.Max(-1, Math.Min(next.Count - 1, i)); Paint(); }
        void Look()
        {
            int my = ++seq; string s = tb.Text, f = from(); if (s.Trim() == "") { Fill(new List<string>()); return; } if (App.Test) { Fill(Paths.Next(s, f)); return; }
            ThreadPool.QueueUserWorkItem(delegate { Thread.Sleep(60); if (my != seq) return; var l = Paths.Next(s, f); Dispatcher.BeginInvoke((Action)delegate { if (my == seq) Fill(l); }); });
        }
        void Fill(List<string> l)
        {
            next = l; sel = -1; rows.Children.Clear();
            foreach (string p in l) { string q = p; var im = new Image { Width = 18, Height = 18, Source = FileIcons.Folder() }; RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality); var t = UI.T(Path.GetFileName(p), 13, UI.Text); t.Margin = new Thickness(8, 0, 10, 0); t.MaxWidth = 240; var w = UI.T(Path.GetDirectoryName(p), 11.5, UI.Sub); w.MaxWidth = 170; var h = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(8, 0, 8, 0) }; h.Children.Add(im); h.Children.Add(t); h.Children.Add(w); var b = new Border { Height = 28, CornerRadius = new CornerRadius(6), Background = Brushes.Transparent, Child = h }; b.MouseEnter += delegate { sel = next.IndexOf(q); Paint(); }; UI.Click(b, delegate { Enter(q); }); rows.Children.Add(b); }
        }
        void Paint() { for (int i = 0; i < rows.Children.Count; i++) { var b = (Border)rows.Children[i]; var h = (StackPanel)b.Child; b.Background = i == sel ? UI.Blue : Brushes.Transparent; ((TextBlock)h.Children[1]).Foreground = i == sel ? Brushes.White : UI.Text; ((TextBlock)h.Children[2]).Foreground = i == sel ? Brushes.White : UI.Sub; } }
    }
}
