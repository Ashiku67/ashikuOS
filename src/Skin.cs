using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Media;

namespace AshikuOS
{
    // Some programs have no title bar as far as Windows knows: they draw the whole window themselves, buttons included
    // (FastStone Capture, many players and older tools). The only way to know is to look, so this finds the close cross in the
    // window's own picture, then the other buttons beside it and the end of the title row.
    class Skin
    {
        public int Row, BL, Side; public bool Clear; public Color C; public POINT Close, Min, Max; // points are measured from the window's corner; X = 0 means there is none

        class Rec { public string Key; public Skin S; public bool Busy; public int Looks, At; }
        static readonly Dictionary<IntPtr, Rec> all = new Dictionary<IntPtr, Rec>();
        [DllImport("user32.dll")] static extern bool PrintWindow(IntPtr h, IntPtr dc, uint f);
        [DllImport("user32.dll")] static extern bool IsHungAppWindow(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsWindowEnabled(IntPtr h);
        [DllImport("user32.dll")] static extern bool ScreenToClient(IntPtr h, ref POINT p);
        [DllImport("user32.dll")] static extern IntPtr ChildWindowFromPointEx(IntPtr h, POINT p, uint f);

        // What is known about a window; asks for a look (on another thread) when nothing is. The answer comes with the next round.
        public static Skin Of(IntPtr h)
        {
            RECT w; if (!N.GetWindowRect(h, out w)) return null; int cx = w.R - w.L, cy = w.B - w.T; if (cx < 140 || cy < 40) return null; string key = cx + "x" + cy; Rec r; if (!all.TryGetValue(h, out r)) all[h] = r = new Rec();
            int now = Environment.TickCount; if (r.Key != key) { r.Key = key; r.Looks = 0; r.S = null; } if (r.S != null || r.Busy || r.Looks >= 4 || r.Looks > 0 && unchecked(now - r.At) < 900 * r.Looks) return r.S;
            r.Busy = true; r.Looks++; r.At = now; var ui = System.Windows.Threading.Dispatcher.CurrentDispatcher; double k = App.S;
            ThreadPool.QueueUserWorkItem(delegate { Skin s = null; try { if (!IsHungAppWindow(h)) s = Look(h, cx, cy, k); } catch (Exception e) { Conf.Log(e); } ui.BeginInvoke((Action)delegate { r.Busy = false; if (r.Key == key) r.S = s; if (s != null) Frames.Again(); }); });
            return null;
        }
        public static void Forget(HashSet<IntPtr> live) { foreach (var h in all.Keys.Where(z => !live.Contains(z)).ToList()) all.Remove(h); }

        static Skin Look(IntPtr h, int cx, int cy, double k)
        {
            int H = Math.Min(cy, (int)(56 * k)); var p = new int[cx, H];
            using (var b = new System.Drawing.Bitmap(cx, H, System.Drawing.Imaging.PixelFormat.Format32bppRgb))
            {
                using (var g = System.Drawing.Graphics.FromImage(b)) { IntPtr dc = g.GetHdc(); bool ok = PrintWindow(h, dc, 2); g.ReleaseHdc(dc); if (!ok) return null; }
                var d = b.LockBits(new System.Drawing.Rectangle(0, 0, cx, H), System.Drawing.Imaging.ImageLockMode.ReadOnly, b.PixelFormat); var line = new int[cx]; for (int y = 0; y < H; y++) { Marshal.Copy(d.Scan0 + y * d.Stride, line, 0, cx); for (int x = 0; x < cx; x++) p[x, y] = line[x]; } b.UnlockBits(d);
            }
            return Read(p, cx, H, k, N.Text(h).Length);
        }
        static int Far(int a, int b) { return Math.Abs((a >> 16 & 255) - (b >> 16 & 255)) + Math.Abs((a >> 8 & 255) - (b >> 8 & 255)) + Math.Abs((a & 255) - (b & 255)); }
        // A cross: both diagonals in one colour, the spaces between them in another.
        static bool Cross(int[,] p, int x, int y, int r)
        {
            int ink = p[x, y], m = Math.Max(2, (r + 1) / 2 + 1), bg = p[x, y - m]; if (Far(ink, bg) < 110) return false; foreach (var q in new[] { p[x, y + m], p[x - m, y], p[x + m, y], p[x, y - r], p[x, y + r], p[x - r, y], p[x + r, y] }) if (Far(q, bg) > 60) return false;
            int good = 0, n = 0; for (int i = -r; i <= r; i++) foreach (int s in new[] { -1, 1 }) { n++; int best = 999; for (int e = -1; e <= 1; e++) best = Math.Min(best, Far(p[x + i + e, y + s * i], ink)); if (best < 130 && best < Far(ink, bg) * .55) good++; }
            return good >= n * .9;
        }
        public static Skin Read(int[,] p, int cx, int H, double k, int letters)
        {
            int bx = 0, by = 0, br = 0; for (int r = (int)(8 * k); r >= 3 && br == 0; r--) for (int x = cx - r - 4; x > cx - 46 * k && x > r + 3 && br == 0; x--) for (int y = r + 2; y < 34 * k && y + r + 2 < H; y++) if (Cross(p, x, y, r)) { bx = x; by = y; br = r; break; }
            if (br == 0) return null; var s = new Skin { Close = new POINT { X = bx, Y = by }, Side = p[0, H / 2] == p[1, H / 2] ? 0 : 1 };
            // Each line has its own ground colour, because title rows are often shaded from top to bottom.
            Func<int, int> ground = y => { var c = new Dictionary<int, int>(); for (int x = 3; x < cx - 3; x++) { int v = p[x, y] & 0xF8F8F8, o; c.TryGetValue(v, out o); c[v] = o + 1; } return c.OrderByDescending(z => z.Value).First().Key; }; var gr = new int[H]; for (int y = 0; y < H; y++) gr[y] = ground(y);
            // The row ends at the first line that goes right across; without one, as far below the cross as it starts above it.
            int bottom = 0; for (int y = by + br + 3; y < H - 1 && bottom == 0; y++) { int n = 0; for (int x = 3; x < cx - 3; x++) if (Far(p[x, y], p[x, y - 1]) > 24) n++; if (n > (cx - 6) * .8) bottom = y; } s.Row = bottom > 0 && bottom < 50 * k ? bottom : Math.Min(H, by * 2 + 1); if (s.Row < 16 * k) return null;
            Func<int, int, int, bool> ink = (x, a, b) => { for (int y = a; y <= b; y++) if (Far(p[x, y], gr[y]) > 70) return true; return false; };
            // To the left of the cross: a flat line is minimise, a box is maximise. Each has to be close to the last one.
            int left = bx - br, top = Math.Max(2, by - br - 3), low = Math.Min(s.Row - 2, by + br + 3), edge = bx - br; /* a cross on a coloured square: start beside the square */ while (left > 6 && left > bx - 32 * k && Far(p[left - 2, by], gr[by]) > 70) left--; edge = left; for (int n = 0; n < 2; n++)
            {
                int e = left - 3; while (e > left - 40 * k && e > 4 && !ink(e, top, low)) e--; if (e <= left - 40 * k || e <= 4) break; int a = e; while (a > 4 && ink(a - 1, top, low)) a--; int w = e - a + 1; if (w < 5 || w > 20 * k) break; int t0 = low, t1 = top; for (int x = a; x <= e; x++) for (int y = top; y <= low; y++) if (Far(p[x, y], gr[y]) > 70) { t0 = Math.Min(t0, y); t1 = Math.Max(t1, y); }
                int hi = t1 - t0 + 1; var at = new POINT { X = (a + e) / 2, Y = by }; if (hi <= 4 && s.Min.X == 0) s.Min = at; else if (n == 0 && Math.Abs(hi - w) <= 3) s.Max = at; else break; edge = left = a; if (s.Min.X != 0) break;
            }
            s.BL = Math.Max(4, edge - (int)(6 * k)); int c0 = p[Math.Max(3, s.BL - 2), by]; if (Far(c0, gr[by]) > 30) c0 = gr[by]; s.C = Color.FromRgb((byte)(c0 >> 16), (byte)(c0 >> 8), (byte)c0);
            // Only an icon and a name at the left, and nothing else up to the buttons: then the whole row can become ours.
            int end = 0, start = -1; for (int x = 4; x < s.BL; x++) { if (!ink(x, 4, s.Row - 4)) { if (start >= 0 && x - end > 26 * k) break; continue; } if (start < 0) start = x; end = x; } bool more = false; for (int x = end + 1; x < s.BL && !more; x++) more = ink(x, 4, s.Row - 4); s.Clear = !more && (start < 0 || start < 60 * k && end < (50 + 8 * letters) * k); /* longer than its name: there is a menu in the row */ return s;
        }

        // Presses the button the program drew, by sending it the click; the mouse stays where it is. If nothing happens, asks Windows.
        public void Press(IntPtr h, int k)
        {
            var at = k == 0 ? Close : k == 1 ? Min : Max; RECT w; if (at.X == 0 || !N.GetWindowRect(h, out w)) return; int sx = w.L + at.X, sy = w.T + at.Y; IntPtr t = h; for (int i = 0; i < 8; i++) { var q = new POINT { X = sx, Y = sy }; ScreenToClient(t, ref q); IntPtr c = ChildWindowFromPointEx(t, q, 7); if (c == IntPtr.Zero || c == t) break; t = c; }
            var p = new POINT { X = sx, Y = sy }; ScreenToClient(t, ref p); IntPtr l = (IntPtr)((p.Y << 16) | (p.X & 0xFFFF)); N.Activate(h); N.PostMessage(t, 0x200, IntPtr.Zero, l); N.PostMessage(t, 0x201, (IntPtr)1, l); N.PostMessage(t, 0x202, IntPtr.Zero, l);
            var was = w; var d = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(600) }; d.Tick += delegate { d.Stop(); RECT n; if (!N.IsWindowVisible(h) || N.IsIconic(h) || !IsWindowEnabled(h) || !N.GetWindowRect(h, out n) || n.L != was.L || n.R != was.R || n.B != was.B) return; if (N.GetForegroundWindow() != h) return; N.PostMessage(h, 0x112, (IntPtr)(k == 0 ? 0xF060 : k == 1 ? 0xF020 : 0xF030), IntPtr.Zero); }; d.Start();
        }
    }
}
