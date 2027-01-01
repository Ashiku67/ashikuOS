using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace AshikuOS
{
    // The black startup screen: the logo fades in, a thin bar fills while the desktop gets ready, then everything melts into it.
    // It has a thread of its own, so it stays smooth while the rest is loading.
    static class Boot
    {
        [DllImport("user32.dll")] static extern bool SetLayeredWindowAttributes(IntPtr h, uint key, byte alpha, uint flags);
        [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h, int i, int v);
        static volatile bool ready, busy; static System.Media.SoundPlayer player;
        public static bool On { get { return Conf.Get("boot", "1") == "1"; } }
        public static bool Busy { get { return busy; } }
        public static void Ready() { ready = true; }
        public static void Play(bool preview)
        {
            if (busy) return; busy = true; ready = preview; var shown = new ManualResetEvent(false);
            GC.KeepAlive(Icons.Logo); GC.KeepAlive(UI.Blue); var areas = new List<Rect>(); int main = 0; foreach (var s in System.Windows.Forms.Screen.AllScreens) { if (s.Primary) main = areas.Count; areas.Add(new Rect(s.Bounds.Left / App.S, s.Bounds.Top / App.S, s.Bounds.Width / App.S, s.Bounds.Height / App.S)); }
            if (Conf.Get("bootsound", "1") == "1") ThreadPool.QueueUserWorkItem(delegate { try { player = new System.Media.SoundPlayer(new MemoryStream(Chime.Wav())); player.Play(); } catch (Exception e) { Conf.Log(e); } });
            var t = new Thread(delegate() { try { Run(areas, main, shown); } catch (Exception e) { Conf.Log(e); } finally { busy = false; shown.Set(); Cover.Close(); } }); t.SetApartmentState(ApartmentState.STA); t.IsBackground = true; t.Start(); shown.WaitOne(1500);
        }

        public class Face : Grid
        {
            readonly System.Windows.Shapes.Path logo; readonly Grid bar; readonly Border fill; readonly ScaleTransform grow = new ScaleTransform(1, 1); double at;
            public Face()
            {
                Background = Brushes.Black; Cursor = System.Windows.Input.Cursors.None; var v = new Grid { Width = 260, Height = 260 };
                logo = new System.Windows.Shapes.Path { Data = Icons.Logo, Fill = Brushes.White, Stretch = Stretch.Uniform, Width = 168, Opacity = 0, RenderTransform = grow, RenderTransformOrigin = new Point(.5, .5) }; v.Children.Add(logo);
                bar = new Grid { Width = 190, Height = 5, Opacity = 0, VerticalAlignment = VerticalAlignment.Bottom }; bar.Children.Add(new Border { CornerRadius = new CornerRadius(2.5), Background = UI.B("#38FFFFFF") }); fill = new Border { CornerRadius = new CornerRadius(2.5), Background = Brushes.White, Width = 5, HorizontalAlignment = HorizontalAlignment.Left }; bar.Children.Add(fill); v.Children.Add(bar); Children.Add(v);
            }
            static double Ease(double a) { a = Math.Max(0, Math.Min(1, a)); return a * a * (3 - 2 * a); }
            // Returns true when the bar is full.
            public bool Step(double t, double dt, bool done)
            {
                double k = Ease((t - .15) / 1.1); logo.Opacity = k; grow.ScaleX = grow.ScaleY = .955 + .045 * k; bar.Opacity = Ease((t - 1.1) / .5);
                double goal = done && t > 2.3 ? 1 : Math.Min(.82, Math.Max(0, (t - 1.2) * .42)); at += (goal - at) * (1 - Math.Exp(-dt * (goal == 1 ? 6 : 3.2))); fill.Width = 5 + 185 * Math.Min(1, at / .995); return at > .985;
            }
        }

        static void Run(List<Rect> areas, int main, ManualResetEvent shown)
        {
            var ws = new List<Window>(); var hs = new List<IntPtr>(); var face = new Face(); bool skip = false;
            for (int i = 0; i < areas.Count; i++)
            {
                var a = areas[i]; var w = new Window { WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, ShowActivated = false, Topmost = true, Background = Brushes.Black, WindowStartupLocation = WindowStartupLocation.Manual, Left = a.X, Top = a.Y, Width = a.Width, Height = a.Height, Title = "ashikuOS startup", Content = i == main ? face : new Grid { Background = Brushes.Black, Cursor = System.Windows.Input.Cursors.None } };
                w.MouseDown += delegate { skip = true; }; var h = new WindowInteropHelper(w).EnsureHandle(); SetWindowLong(h, -20, N.GetWindowLong(h, -20) | 0x80000 | 0x80 | 0x08000000); SetLayeredWindowAttributes(h, 0, 255, 2); w.Show(); ws.Add(w); hs.Add(h);
            }
            var sw = Stopwatch.StartNew(); double last = 0, end = -1; EventHandler f = null; var d = Dispatcher.CurrentDispatcher; ws[main].ContentRendered += delegate { shown.Set(); StartLog.Mark("startup screen drawn"); Cover.Close(); };
            // Behind the lock screen Windows draws nothing, so the pictures stop coming. Then there is nobody to play to either: just make room.
            var idle = Stopwatch.StartNew(); var g = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) }; g.Tick += delegate { if (idle.Elapsed.TotalSeconds < 1.5 || !ready && sw.Elapsed.TotalSeconds < 20) return; g.Stop(); CompositionTarget.Rendering -= f; foreach (var w in ws) w.Close(); d.BeginInvokeShutdown(DispatcherPriority.Background); }; g.Start();
            f = delegate
            {
                double t = sw.Elapsed.TotalSeconds, dt = Math.Min(.05, t - last); if (dt < .001) return; last = t; idle.Restart(); bool full = face.Step(t, dt, ready || t > 15);
                if (end < 0 && (full || skip && ready || t > 20)) end = t + (skip ? 0 : .2); if (end < 0 || t < end) return;
                double q = Math.Min(1, (t - end) / .65); q = q * q * (3 - 2 * q); foreach (var h in hs) SetLayeredWindowAttributes(h, 0, (byte)(255 * (1 - q)), 2);
                if (q >= 1) { g.Stop(); CompositionTarget.Rendering -= f; foreach (var w in ws) w.Close(); d.BeginInvokeShutdown(DispatcherPriority.Background); }
            };
            CompositionTarget.Rendering += f; Dispatcher.Run();
        }
    }

    // A short, soft chord made for ashikuOS and calculated here, so there is no sound file to ship.
    static class Chime
    {
        public static byte[] Wav()
        {
            const int rate = 44100; const double len = 4.8; int n = (int)(rate * len); var l = new double[n]; var r = new double[n];
            // pitch, start, loudness, place between left and right
            double[][] notes = { new[] { 98.00, 0, .50, 0 }, new[] { 146.83, .02, .40, -.3 }, new[] { 196.00, .05, .36, .3 }, new[] { 246.94, .10, .30, -.45 }, new[] { 293.66, .16, .26, .45 }, new[] { 440.00, .30, .17, -.2 }, new[] { 587.33, .52, .13, .35 }, new[] { 880.00, .80, .055, -.35 } };
            foreach (var q in notes)
                for (int p = 1; p <= 3; p++)
                    for (int side = 0; side < 2; side++)
                    {
                        double w = 2 * Math.PI * q[0] * p * (side == 0 ? .9988 : 1.0012) / rate, c = 2 * Math.Cos(w), s1 = Math.Sin(-w), s2 = Math.Sin(-2 * w), g = q[2] * (p == 1 ? 1 : p == 2 ? .22 : .07) * (1 + (side == 0 ? -q[3] : q[3])), tau = 1.75 / (1 + .55 * (p - 1)), rise = .22 + 30 / (q[0] + 60); var o = side == 0 ? l : r; int from = (int)(q[1] * rate);
                        for (int i = from; i < n; i++) { double s = c * s1 - s2; s2 = s1; s1 = s; double t = (i - from) / (double)rate, e = t < rise ? .5 - .5 * Math.Cos(Math.PI * t / rise) : 1; o[i] += s * g * e * Math.Exp(-t / tau); }
                    }
            // A little room around the sound.
            foreach (var ch in new[] { l, r }) { int[] ds = ch == l ? new[] { 1931, 3307, 5113 } : new[] { 2111, 3541, 4877 }; foreach (int z in ds) for (int i = z; i < n; i++) ch[i] += ch[i - z] * .23; }
            double top = 0; for (int i = 0; i < n; i++) { double u = (n - i) / (rate * 1.2); if (u < 1) { u = u * u * (3 - 2 * u); l[i] *= u; r[i] *= u; } top = Math.Max(top, Math.Max(Math.Abs(l[i]), Math.Abs(r[i]))); }
            var m = new MemoryStream(); var b = new BinaryWriter(m); b.Write(0x46464952); b.Write(36 + n * 4); b.Write(0x45564157); b.Write(0x20746D66); b.Write(16); b.Write((short)1); b.Write((short)2); b.Write(rate); b.Write(rate * 4); b.Write((short)4); b.Write((short)16); b.Write(0x61746164); b.Write(n * 4);
            for (int i = 0; i < n; i++) { b.Write((short)(l[i] / top * 12500)); b.Write((short)(r[i] / top * 12500)); } b.Flush(); return m.ToArray();
        }
    }
}
