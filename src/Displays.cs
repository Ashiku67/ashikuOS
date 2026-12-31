using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using WScreen = System.Windows.Forms.Screen;

namespace AshikuOS
{
    // More than one screen: which is the main one, how they stand next to each other, where the Dock is and which wallpaper each shows.
    static class Displays
    {
        // In the order of Windows' own numbers, so "Display 1" is the same screen here and there.
        public static List<WScreen> All { get { return WScreen.AllScreens.OrderBy(s => No(s.DeviceName)).ToList(); } }
        static int No(string d) { int n; return int.TryParse(new string(d.Reverse().TakeWhile(char.IsDigit).Reverse().ToArray()), out n) ? n : 99; }
        public static string[] Names { get { return All.Select((s, i) => "Display " + (i + 1)).ToArray(); } }
        public static WScreen Primary { get { return WScreen.PrimaryScreen; } }
        public static Rect Area(WScreen s) { return new Rect(s.Bounds.Left / App.S, s.Bounds.Top / App.S, s.Bounds.Width / App.S, s.Bounds.Height / App.S); }
        // The screen that shows the Dock. When that one is unplugged, the Dock is on the main screen until it is back.
        public static WScreen Dock { get { string d = Conf.Get("dockscreen", ""); return WScreen.AllScreens.FirstOrDefault(s => s.DeviceName == d) ?? Primary; } }
        public static void PutDock(WScreen s) { Conf.Set("dockscreen", s.Primary ? "" : s.DeviceName); App.DockChanged(); }

        public static bool Split { get { return Conf.Get("wallsplit", "0") == "1"; } }
        // The wallpaper of a screen. The main screen always has the ordinary "wall" setting.
        public static string Wall(WScreen s) { if (s.Primary || !Split) return Wallpapers.Current; string w = Conf.Get("wall@" + s.DeviceName, ""); return w != "" && Wallpapers.Has(w) ? w : Wallpapers.Current; }
        public static void SetWall(WScreen s, string w) { Conf.Set(s == null || s.Primary || !Split ? "wall" : "wall@" + s.DeviceName, w); App.Repaper(); }

        // Where a screen lands when it is let go: against the nearest side of another one, without a gap and without covering any.
        public static Rect[] Drop(Rect[] all, int i, Point at)
        {
            var r = new Rect(at, all[i].Size); double best = double.MaxValue; var to = all[i];
            for (int k = 0; k < all.Length; k++)
            {
                if (k == i) continue; var o = all[k]; const double Near = 90; Func<double, double, double, double, double> along = (v, len, from, size) => { foreach (double line in new[] { from, from + size - len, from + (size - len) / 2 }) if (Math.Abs(v - line) < Near) return line; return Math.Max(from - len + 120, Math.Min(v, from + size - 120)); };
                double x = along(r.X, r.Width, o.X, o.Width), y = along(r.Y, r.Height, o.Y, o.Height);
                foreach (var c in new[] { new Rect(o.X - r.Width, y, r.Width, r.Height), new Rect(o.Right, y, r.Width, r.Height), new Rect(x, o.Y - r.Height, r.Width, r.Height), new Rect(x, o.Bottom, r.Width, r.Height) })
                {
                    bool hit = false; for (int q = 0; q < all.Length; q++) if (q != i) { var z = Rect.Intersect(c, all[q]); if (!z.IsEmpty && z.Width > 1 && z.Height > 1) hit = true; }
                    double d = (c.TopLeft - r.TopLeft).Length; if (!hit && d < best) { best = d; to = c; }
                }
            }
            var n = (Rect[])all.Clone(); n[i] = to; return n;
        }

        // Windows' own description of the screens: a list of paths (72 bytes each) and of modes (64 bytes each). Only the place of each screen is changed in it.
        [DllImport("user32.dll")] static extern int GetDisplayConfigBufferSizes(uint f, out int paths, out int modes);
        [DllImport("user32.dll")] static extern int QueryDisplayConfig(uint f, ref int np, [Out] byte[] p, ref int nm, [Out] byte[] m, IntPtr t);
        [DllImport("user32.dll")] static extern int SetDisplayConfig(int np, byte[] p, int nm, byte[] m, uint f);
        [DllImport("user32.dll")] static extern int DisplayConfigGetDeviceInfo([In, Out] byte[] q);
        static string NameOf(byte[] mode, int at) { var q = new byte[84]; BitConverter.GetBytes(1).CopyTo(q, 0); BitConverter.GetBytes(84).CopyTo(q, 4); Array.Copy(mode, at + 8, q, 8, 8); Array.Copy(mode, at + 4, q, 16, 4); return DisplayConfigGetDeviceInfo(q) != 0 ? "" : System.Text.Encoding.Unicode.GetString(q, 20, 64).TrimEnd('\0'); }

        class Before { public string[] Dev; public Rect[] At; public string Main; public Dictionary<string, string> Conf; }
        static Before before; public static bool CanUndo { get { return before != null; } }
        static readonly string[] kept = { "wall", "dockscreen" };
        // Puts the screens at these places (in pixels) with this one as the main screen, all in one go. Never touches the resolution. test: ask Windows whether it would do it, and change nothing.
        public static bool Arrange(List<WScreen> scr, Rect[] at, WScreen main, bool test)
        {
            var o = at[scr.FindIndex(s => s.DeviceName == main.DeviceName)]; int np, nm, code = GetDisplayConfigBufferSizes(2, out np, out nm), set = 0; if (code != 0) return false; var p = new byte[np * 72]; var m = new byte[nm * 64]; code = QueryDisplayConfig(2, ref np, p, ref nm, m, IntPtr.Zero); if (code != 0) return false;
            for (int k = 0; k < nm; k++) { if (BitConverter.ToInt32(m, k * 64) != 1) continue; string dev = NameOf(m, k * 64); int i = scr.FindIndex(s => s.DeviceName == dev); if (i < 0) return false; BitConverter.GetBytes((int)Math.Round(at[i].X - o.X)).CopyTo(m, k * 64 + 28); BitConverter.GetBytes((int)Math.Round(at[i].Y - o.Y)).CopyTo(m, k * 64 + 32); set++; }
            if (set < 2) return false; code = SetDisplayConfig(np, p, nm, m, 0x20u | 0x40u); if (code == 0 && !test) code = SetDisplayConfig(np, p, nm, m, 0x20u | 0x80u | 0x200u | 0x400u);
            if (code != 0 && !test) Conf.Log(new InvalidOperationException("Windows did not accept the arrangement, code " + code)); return code == 0;
        }

        public static void Change(Rect[] at, WScreen main)
        {
            var l = All; var old = new Before { Dev = l.Select(s => s.DeviceName).ToArray(), At = Now(l), Main = Primary.DeviceName, Conf = new Dictionary<string, string>() }; foreach (string k in kept.Concat(old.Dev.Select(d => "wall@" + d))) old.Conf[k] = Conf.Get(k, "");
            var walls = l.ToDictionary(s => s.DeviceName, s => Wall(s)); bool move = main.DeviceName != old.Main; string dock = Dock.DeviceName; bool own = Conf.Get("dockscreen", "") != "";
            if (!Arrange(l, at, main, false)) { SettingsWin.Again(); return; } before = old; if (!move) return;
            // Each screen keeps the wallpaper it had, and a Dock that was put on a screen by hand stays there.
            if (Split) { Conf.Set("wall", walls[main.DeviceName]); foreach (var s in l) Conf.Set("wall@" + s.DeviceName, s.DeviceName == main.DeviceName ? "" : walls[s.DeviceName]); }
            if (own) Conf.Set("dockscreen", dock == main.DeviceName ? "" : dock);
        }
        public static void Undo()
        {
            var b = before; if (b == null) return; before = null; var l = All; if (l.Count != b.Dev.Length || !l.All(s => b.Dev.Contains(s.DeviceName))) return;
            if (Arrange(l, l.Select(s => b.At[Array.IndexOf(b.Dev, s.DeviceName)]).ToArray(), l.First(s => s.DeviceName == b.Main), false)) foreach (var p in b.Conf) Conf.Set(p.Key, p.Value);
        }
        static Rect[] Now(List<WScreen> l) { return l.Select(s => new Rect(s.Bounds.X, s.Bounds.Y, s.Bounds.Width, s.Bounds.Height)).ToArray(); }

        // The screens as small pictures that can be dragged. The one with the white bar is the main screen.
        public static FrameworkElement Map(double wide, double high)
        {
            var l = All; var at = Now(l); var cv = new Canvas { Width = wide, Height = high, ClipToBounds = true, Background = Brushes.Transparent }; var all = at.Aggregate(Rect.Union); double k = Math.Min(wide * .62 / all.Width, high * .66 / all.Height), ox = (wide - all.Width * k) / 2 - all.X * k, oy = (high - all.Height * k) / 2 - all.Y * k;
            for (int n = 0; n < l.Count; n++)
            {
                int i = n; var s = l[n]; double w = at[i].Width * k - 3, h = at[i].Height * k - 3; var pic = Wallpapers.Thumb(Wall(s)); var g = new Grid { Width = w, Height = h, Cursor = l.Count > 1 ? Cursors.SizeAll : null };
                g.Children.Add(new Border { CornerRadius = new CornerRadius(6), Background = pic == null ? (Brush)UI.Blue : new ImageBrush(pic) { Stretch = Stretch.UniformToFill }, BorderBrush = UI.B("#66000000"), BorderThickness = new Thickness(1) }); if (s.Primary) g.Children.Add(new Border { Height = 7, VerticalAlignment = VerticalAlignment.Top, Background = UI.B("#F2FFFFFF"), BorderBrush = UI.B("#80000000"), BorderThickness = new Thickness(0, 0, 0, 1), CornerRadius = new CornerRadius(5, 5, 0, 0), Margin = new Thickness(1, 1, 1, 0) });
                g.Children.Add(new Border { Background = UI.B("#8C000000"), CornerRadius = new CornerRadius(11), Padding = new Thickness(10, 2, 10, 3), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Child = UI.T((i + 1).ToString(), 13, Brushes.White, FontWeights.SemiBold) });
                if (s.DeviceName == Dock.DeviceName) { string e = Conf.Get("pos", "bottom"); bool hz = e == "bottom"; g.Children.Add(new Border { Width = hz ? w * .4 : 6, Height = hz ? 6 : h * .5, CornerRadius = new CornerRadius(3), Background = UI.B("#D9FFFFFF"), BorderBrush = UI.B("#40000000"), BorderThickness = new Thickness(.6), Margin = new Thickness(5), HorizontalAlignment = hz ? HorizontalAlignment.Center : e == "left" ? HorizontalAlignment.Left : HorizontalAlignment.Right, VerticalAlignment = hz ? VerticalAlignment.Bottom : VerticalAlignment.Center }); }
                double x0 = ox + at[i].X * k + 1.5, y0 = oy + at[i].Y * k + 1.5; Canvas.SetLeft(g, x0); Canvas.SetTop(g, y0); cv.Children.Add(g); if (l.Count < 2) continue; var from = new Point(); bool moved = false;
                g.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; from = e.GetPosition(cv); moved = false; Panel.SetZIndex(g, 5); g.CaptureMouse(); };
                g.MouseMove += delegate(object o, MouseEventArgs e) { if (!g.IsMouseCaptured) return; var d = e.GetPosition(cv) - from; if (d.Length > 4) moved = true; if (moved) { Canvas.SetLeft(g, x0 + d.X); Canvas.SetTop(g, y0 + d.Y); g.Opacity = .85; } };
                g.MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e)
                {
                    if (!g.IsMouseCaptured) return; g.ReleaseMouseCapture(); e.Handled = true; Panel.SetZIndex(g, 0); g.Opacity = 1; if (!moved) return; var d = e.GetPosition(cv) - from; var to = Drop(at, i, new Point(at[i].X + d.X / k, at[i].Y + d.Y / k)); Canvas.SetLeft(g, ox + to[i].X * k + 1.5); Canvas.SetTop(g, oy + to[i].Y * k + 1.5); if ((to[i].TopLeft - at[i].TopLeft).Length < 2) return;
                    g.Dispatcher.BeginInvoke((Action)delegate { Change(to, Primary); });
                };
            }
            return cv;
        }
    }
}
