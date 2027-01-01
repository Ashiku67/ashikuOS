using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace AshikuOS
{
    static class Conf
    {
        public static readonly string Dir = Make();
        static string Make() { string d = Path.Combine(Path.GetDirectoryName(typeof(Conf).Assembly.Location), "data"); Directory.CreateDirectory(d); return d; }
        static readonly Dictionary<string, string> map = Load();
        static string F { get { return Path.Combine(Dir, "settings.txt"); } }
        static Dictionary<string, string> Load()
        {
            var m = new Dictionary<string, string>();
            if (File.Exists(F)) foreach (var l in File.ReadAllLines(F)) { int i = l.IndexOf('='); if (i > 0) m[l.Substring(0, i)] = l.Substring(i + 1); }
            return m;
        }
        public static string Get(string k, string d) { string v; return map.TryGetValue(k, out v) ? v : d; }
        public static void Set(string k, string v) { if (App.Test) return; map[k] = v; File.WriteAllLines(F, map.Select(p => p.Key + "=" + p.Value).ToArray()); }
        public static void Test(string k, string v) { map[k] = v; }
        public static List<string> Dock() { string f = Path.Combine(Dir, "dock.txt"); return File.Exists(f) ? File.ReadAllLines(f).Where(x => x.Length > 0).ToList() : null; }
        public static double Num(string k, double d) { double v; return double.TryParse(Get(k, ""), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v) ? v : d; }
        public static string S(double v) { return v.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture); }
        public static void SaveDock(IEnumerable<string> ids) { if (!App.Test) File.WriteAllLines(Path.Combine(Dir, "dock.txt"), ids.ToArray()); }
        public static void Log(Exception e) { try { var old = new FileInfo(Path.Combine(Dir, "error.log")); if (old.Exists && old.Length > 512 * 1024) old.Delete(); } catch { } try { File.AppendAllText(Path.Combine(Dir, "error.log"), DateTime.Now + " " + e + "\r\n\r\n"); } catch { } }
    }

    class AppInfo
    {
        public string Id = "", Name = "", Target = "";
        public ImageSource Icon; public bool Big;
        public Action OnLaunch;
        public bool Special;
        public void Launch()
        {
            try
            {
                if (Id.StartsWith("windows.immersivecontrolpanel", StringComparison.OrdinalIgnoreCase)) SettingsWin.Open("General");
                else if (OnLaunch != null) OnLaunch();
                else if (Id.StartsWith("path:")) Process.Start(new ProcessStartInfo(Id.Substring(5)) { UseShellExecute = true });
                else Process.Start("explorer.exe", "shell:AppsFolder\\" + Id);
            }
            catch (Exception e) { Conf.Log(e); }
        }
        public string Parsing { get { return Id.StartsWith("path:") ? Id.Substring(5) : "shell:AppsFolder\\" + Id; } }
    }

    class Win { public IntPtr H; public string Title; public AppInfo App; }

    static class Apps
    {
        public static List<AppInfo> All = new List<AppInfo>();
        public static readonly AppInfo Finder = new AppInfo { Id = "Microsoft.Windows.Explorer", Name = "Finder", Special = true, OnLaunch = delegate { FinderWin.Open(); } };
        static readonly Dictionary<string, AppInfo> adhoc = new Dictionary<string, AppInfo>();
        static readonly Dictionary<string, AppInfo> cache = new Dictionary<string, AppInfo>();
        static readonly string Me = typeof(Apps).Assembly.Location;

        public static void Load()
        {
            var list = new List<AppInfo>();
            dynamic sh = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
            foreach (dynamic it in sh.NameSpace("shell:AppsFolder").Items())
            {
                string name = it.Name, id = it.Path; string low = name.ToLowerInvariant(), lid = id.ToLowerInvariant();
                if (id == Finder.Id) continue;
                if (low.Contains("uninstall") || low.Contains("readme") || low.Contains("release notes") || lid.StartsWith("http") ||
                    new[] { ".url", ".chm", ".html", ".htm", ".txt", ".pdf", ".rtf" }.Any(x => lid.EndsWith(x))) continue;
                string t = ""; try { t = (it.ExtendedProperty("System.Link.TargetParsingPath") as string) ?? ""; } catch { }
                if (new[] { ".url", ".chm", ".html", ".htm", ".txt", ".pdf" }.Any(x => t.ToLowerInvariant().EndsWith(x))) continue;
                if (string.Equals(t, Me, StringComparison.OrdinalIgnoreCase)) continue;
                list.Add(All.FirstOrDefault(x => x.Id == id && x.Name == name && x.Target == t) ?? new AppInfo { Id = id, Name = name, Target = t });
            }
            list.Add(Viewer.App_); All = list.OrderBy(a => a.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
            if (!App.Test) try { File.WriteAllLines(Memo, list.Where(a => a != Viewer.App_ && (a.Id + a.Name + a.Target).IndexOfAny(new[] { '\t', '\n', '\r' }) < 0).Select(a => a.Id + "\t" + a.Name + "\t" + a.Target).ToArray()); } catch (Exception e) { Conf.Log(e); }
        }
        static string Memo { get { return Path.Combine(Conf.Dir, "apps.txt"); } }
        // The apps of last time, so that the Dock is there at once; the real list is read a little later.
        public static bool Remembered()
        {
            try { if (!File.Exists(Memo)) return false; var l = File.ReadAllLines(Memo).Select(x => x.Split('\t')).Where(p => p.Length == 3).Select(p => new AppInfo { Id = p[0], Name = p[1], Target = p[2] }).ToList(); if (l.Count < 5) return false; l.Add(Viewer.App_); All = l.OrderBy(a => a.Name, StringComparer.CurrentCultureIgnoreCase).ToList(); return true; } catch (Exception e) { Conf.Log(e); return false; }
        }

        public static void Icon(AppInfo a, bool big = false)
        {
            // Only the Dock needs the large picture; everywhere else a quarter of the memory does.
            if (a.Icon != null && (a.Big || !big)) return; a.Big = big; a.Icon = Make(a, big); var bs = a.Icon as BitmapSource; if (!big && bs != null && bs.PixelWidth > Small) { var src = a.Icon; a.Icon = Icons.Draw(delegate(DrawingContext d) { d.DrawImage(src, new Rect(0, 0, 128, 128)); }, Small); }
        }
        static int Small { get { return App.S > 1.05 ? 192 : 128; } }
        static string CacheFile(AppInfo a)
        {
            string f = a.Id.StartsWith("path:") ? a.Id.Substring(5) : a.Target; long t = 0; try { if (f.Length > 3 && File.Exists(f)) t = File.GetLastWriteTimeUtc(f).Ticks; } catch { }
            ulong k = 14695981039346656037; foreach (char c in a.Id + "|" + t + "|3") { k ^= c; k *= 1099511628211; } return Path.Combine(Conf.Dir, "cache", k.ToString("x16") + ".png");
        }
        static ImageSource Shell(AppInfo a, bool big)
        {
            string f = CacheFile(a); try { var fi = new FileInfo(f); if (fi.Exists && DateTime.UtcNow - fi.LastWriteTimeUtc < TimeSpan.FromDays(14)) { var i = new BitmapImage(); i.BeginInit(); i.CacheOption = BitmapCacheOption.OnLoad; i.CreateOptions = BitmapCreateOptions.IgnoreImageCache; if (!big) i.DecodePixelWidth = Small; i.UriSource = new Uri(f); i.EndInit(); i.Freeze(); return i; } } catch { }
            var b = N.ShellIcon(a.Parsing, 256); if (b != null && Icons.Sparse(b)) b = N.ShellIcon(a.Parsing, 48) ?? b; var p = Icons.Plate(b);
            if (b != null && !App.Test) try { Directory.CreateDirectory(Path.GetDirectoryName(f)); var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create((BitmapSource)p)); string tmp = f + "." + Thread.CurrentThread.ManagedThreadId; using (var s = File.Create(tmp)) e.Save(s); if (File.Exists(f)) File.Delete(f); File.Move(tmp, f); } catch { }
            return p;
        }
        public static bool Quick(AppInfo a) { return Drawn(a) || File.Exists(CacheFile(a)); }
        static bool Drawn(AppInfo a) { return !a.Target.EndsWith("TortoiseGitProc.exe", StringComparison.OrdinalIgnoreCase) && IconSet.Has(a.Name); }
        // The first start stores a small picture of every app, so Launchpad opens at once from then on.
        public static void Prepare() { foreach (var a in All.ToList()) try { if (a.Id.Length == 0 || Drawn(a) || File.Exists(CacheFile(a))) continue; Shell(a, false); Thread.Sleep(20); } catch (Exception e) { Conf.Log(e); } }
        static ImageSource Make(AppInfo a, bool big)
        {
            return (a.Id == "trash" && Dock.TrashFull ? IconSet.Load("Trash Full") : null) ?? IconSet.Load(a.Name) ?? (a.Id == "trash" ? IconSet.Trash(Dock.TrashFull) : a.Id == "launchpad" ? Icons.Launchpad() : a.Target.EndsWith("TortoiseGitProc.exe", StringComparison.OrdinalIgnoreCase) ? null : IconSet.For(a.Name)) ?? Shell(a, big);
        }

        static AppInfo Match(IntPtr h, uint pid)
        {
            string key = h + "/" + pid; AppInfo a;
            if (cache.TryGetValue(key, out a)) return a;
            string path, aumid; N.ProcInfo(pid, out path, out aumid);
            string wa = N.WindowAumid(h); if (wa.Length > 0) aumid = wa;
            string cls = N.Class(h);
            if (path.EndsWith("\\explorer.exe", StringComparison.OrdinalIgnoreCase)) a = Finder;
            if (a == null && aumid.Length > 0) a = All.FirstOrDefault(x => string.Equals(x.Id, aumid, StringComparison.OrdinalIgnoreCase));
            if (a == null && path.Length > 0 && cls != "ApplicationFrameWindow") a = All.FirstOrDefault(x => string.Equals(x.Target, path, StringComparison.OrdinalIgnoreCase));
            if (a == null)
            {
                string id = "path:" + path;
                if (path.Length == 0 || cls == "ApplicationFrameWindow") id = "hwnd:" + h;
                if (!adhoc.TryGetValue(id, out a))
                {
                    string n = ""; try { n = FileVersionInfo.GetVersionInfo(path).FileDescription; } catch { }
                    if (id.StartsWith("hwnd:")) n = N.Text(h);
                    if (string.IsNullOrWhiteSpace(n)) n = path.Length > 0 ? Path.GetFileNameWithoutExtension(path) : N.Text(h);
                    a = new AppInfo { Id = id, Name = n.Trim() };
                    adhoc[id] = a;
                }
            }
            if (All.Count > 0) cache[key] = a;
            return a;
        }

        public static AppInfo ById(string id)
        {
            if (id == Finder.Id) return Finder; if (id == Viewer.App_.Id) return Viewer.App_;
            var a = All.FirstOrDefault(x => x.Id == id);
            if (a == null && id.StartsWith("path:") && File.Exists(id.Substring(5)) && !adhoc.TryGetValue(id, out a))
            {
                string n = ""; try { n = FileVersionInfo.GetVersionInfo(id.Substring(5)).FileDescription; } catch { }
                a = new AppInfo { Id = id, Name = string.IsNullOrWhiteSpace(n) ? Path.GetFileNameWithoutExtension(id) : n.Trim() }; adhoc[id] = a;
            }
            return a;
        }

        public static AppInfo Of(IntPtr h)
        {
            uint pid; N.GetWindowThreadProcessId(h, out pid);
            if (pid == App.Pid) return FinderWin.Mine(h) ? Finder : Viewer.Mine(h) ? Viewer.App_ : SettingsWin.Mine(h) ? All.FirstOrDefault(x => x.Id.StartsWith("windows.immersivecontrolpanel", StringComparison.OrdinalIgnoreCase)) : null; if (pid == 0) return null;
            return Match(h, pid);
        }

        // Older programs own their main window through a hidden one; people see it as the program itself.
        static bool Hidden(IntPtr h) { return N.Class(h) == "TApplication" && !N.IsWindowVisible(h); }
        public static List<Win> Windows()
        {
            var r = new List<Win>();
            N.EnumWindows(delegate(IntPtr h, IntPtr l)
            {
                if (!N.IsWindowVisible(h)) return true;
                int ex = N.GetWindowLong(h, -20);
                if ((ex & 0x40000) == 0 && ((ex & 0x80) != 0 || N.GetWindow(h, 4) != IntPtr.Zero) && !Hidden(N.GetWindow(h, 4))) return true;
                if ((ex & 0x08000000) != 0 && (ex & 0x40000) == 0) return true;
                string t = N.Text(h); if (t.Length == 0) return true;
                string c = N.Class(h); if (c == "Progman" || c == "WorkerW" || c == "Shell_TrayWnd") return true;
                if (N.Cloaked(h)) return true;
                var a = Of(h); if (a != null) r.Add(new Win { H = h, Title = t, App = a });
                return true;
            }, IntPtr.Zero);
            return r;
        }
    }

    static class Icons
    {
        // Corners whose curve runs into the sides without a visible join, as on a Mac (a superellipse, not a rounded square).
        public static Geometry Squircle(double x, double y, double s)
        {
            var g = new StreamGeometry(); double c = s / 2; using (var k = g.Open()) for (int i = 0; i < 240; i++) { double t = i * Math.PI / 120, a = Math.Cos(t), b = Math.Sin(t); var p = new Point(x + c + c * Math.Sign(a) * Math.Pow(Math.Abs(a), .4), y + c + c * Math.Sign(b) * Math.Pow(Math.Abs(b), .4)); if (i == 0) k.BeginFigure(p, true, true); else k.LineTo(p, true, true); }
            g.Freeze(); return g;
        }
        public static void Shadow(DrawingContext d) { for (int i = 0; i < 5; i++) d.DrawGeometry(new SolidColorBrush(Color.FromArgb(15, 0, 0, 0)), null, Squircle(8 - i * .7, 9.6 - i * .5, 112 + i * 1.4)); }
        public static Color C(string h) { return (Color)ColorConverter.ConvertFromString(h); }
        public static LinearGradientBrush Grad(string a, string b) { return new LinearGradientBrush(C(a), C(b), 90); }

        // Soft light on the upper half and a bright rim, shared by every tile.
        public static void Gloss(DrawingContext d)
        {
            var sq = Squircle(8, 8, 112); d.DrawGeometry(new LinearGradientBrush(new GradientStopCollection { new GradientStop(C("#38FFFFFF"), 0), new GradientStop(C("#0AFFFFFF"), .4), new GradientStop(C("#00FFFFFF"), .6), new GradientStop(C("#16000000"), 1) }, 90), null, sq);
            d.DrawGeometry(null, new Pen(new LinearGradientBrush(new GradientStopCollection { new GradientStop(C("#A6FFFFFF"), 0), new GradientStop(C("#1EFFFFFF"), .35), new GradientStop(C("#0AFFFFFF"), .7), new GradientStop(C("#4DFFFFFF"), 1) }, 65), 1.3), Squircle(8.5, 8.5, 111));
        }
        public static bool IsFull(BitmapSource b) { int w = b.PixelWidth, h = b.PixelHeight; var p = new byte[w * h * 4]; b.CopyPixels(p, w * 4, 0); long n = 0; for (int i = 3; i < p.Length; i += 4) if (p[i] > 200) n++; return n > w * (double)h * .97; }

        public static ImageSource Draw(Action<DrawingContext> f, int px)
        {
            var v = new DrawingVisual(); RenderOptions.SetBitmapScalingMode(v, BitmapScalingMode.HighQuality);
            using (var d = v.RenderOpen()) { d.PushTransform(new ScaleTransform(px / 128.0, px / 128.0)); f(d); }
            var r = new RenderTargetBitmap(px, px, 96, 96, PixelFormats.Pbgra32); r.Render(v); r.Freeze(); return r;
        }

        // Windows pads small old icons with a big, mostly empty frame. Spot that so the small original can be used instead.
        public static bool Sparse(BitmapSource b)
        {
            int w = b.PixelWidth, h = b.PixelHeight; if (w < 128) return false; var px = new byte[w * h * 4]; b.CopyPixels(px, w * 4, 0); long n = 0, mid = 0;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (px[(y * w + x) * 4 + 3] > 200) { n++; if (x > w * .3 && x < w * .7 && y > h * .3 && y < h * .7) mid++; }
            return n < w * h * .07 && mid < w * h * .06;
        }

        // The colour around the edge of a round icon, when it is one even colour.
        static bool Rim(byte[] px, int w, int x0, int y0, int bw, int bh, out Color c)
        {
            c = Colors.White; double r = 0, g = 0, b = 0, r2 = 0, g2 = 0, b2 = 0; const int n = 48; for (int i = 0; i < n; i++) { double a = i * 2 * Math.PI / n; int x = x0 + (int)(bw / 2.0 + Math.Cos(a) * bw * .455), y = y0 + (int)(bh / 2.0 + Math.Sin(a) * bh * .455), j = (y * w + x) * 4; if (px[j + 3] < 235) return false; b += px[j]; g += px[j + 1]; r += px[j + 2]; b2 += px[j] * px[j]; g2 += px[j + 1] * px[j + 1]; r2 += px[j + 2] * px[j + 2]; }
            r /= n; g /= n; b /= n; if (r2 / n - r * r + g2 / n - g * g + b2 / n - b * b > 2600) return false; c = Color.FromRgb((byte)r, (byte)g, (byte)b); return true;
        }

        static Color Hsv(double h, double s, double v) { h = (h % 360 + 360) % 360 / 60; int i = (int)h; double f = h - i, p = v * (1 - s), q = v * (1 - s * f), t = v * (1 - s * (1 - f)), r = i == 0 || i == 5 ? v : i == 1 ? q : i == 4 ? t : p, g = i == 1 || i == 2 ? v : i == 0 ? t : i == 3 ? q : p, b = i == 3 || i == 4 ? v : i == 2 ? t : i == 5 ? q : p; return Color.FromRgb((byte)(r * 255), (byte)(g * 255), (byte)(b * 255)); }
        // A mark in one colour becomes a white mark on a tile of that colour, the way phone and Mac icons are drawn.
        // Returns null for marks with several colours; those keep their own colours on a white tile.
        static BitmapSource White(byte[] px, int w, int x0, int y0, int bw, int bh, out Color a, out Color z)
        {
            a = z = Colors.White; double cx = 0, cy = 0, sat = 0, lo = 1, hi = 0; long all = 0, col = 0, pale = 0; var hs = new List<double>();
            for (int y = y0; y < y0 + bh; y++) for (int x = x0; x < x0 + bw; x++)
                {
                    int i = (y * w + x) * 4; if (px[i + 3] < 200) continue; all++; double b = px[i] / 255.0, g = px[i + 1] / 255.0, r = px[i + 2] / 255.0, mx = Math.Max(r, Math.Max(g, b)), mn = Math.Min(r, Math.Min(g, b)), s = mx == 0 ? 0 : (mx - mn) / mx; if (s < .16 && mx > .8) { pale++; continue; } if (s < .3 || mx < .3) continue;
                    double h = 60 * (mx == r ? (g - b) / (mx - mn) : mx == g ? 2 + (b - r) / (mx - mn) : 4 + (r - g) / (mx - mn)); col++; sat += s; hs.Add(h); cx += Math.Cos(h * Math.PI / 180); cy += Math.Sin(h * Math.PI / 180); lo = Math.Min(lo, mx); hi = Math.Max(hi, mx);
                }
            if (all == 0 || col < all * .3 || col + pale < all * .9) return null; double m = Math.Atan2(cy, cx) * 180 / Math.PI; long near = hs.LongCount(h => { double d = Math.Abs((h - m) % 360); if (d > 180) d = 360 - d; return d < 26; }); if (near < col * .9) return null; if (all > bw * (double)bh * .8 && pale < all * .08) return null;
            sat = Math.Max(.62, Math.Min(1, sat / col)); a = Hsv(m - 5, sat * .82, 1); z = Hsv(m + 5, Math.Min(1, sat * 1.12), .84); var o = new byte[bw * bh * 4]; var ink = Hsv(m, .16, 1);
            for (int y = 0; y < bh; y++) for (int x = 0; x < bw; x++)
                {
                    int i = ((y + y0) * w + x + x0) * 4, j = (y * bw + x) * 4; double al = px[i + 3] / 255.0; if (al == 0) continue; double b = px[i] / 255.0 / al, g = px[i + 1] / 255.0 / al, r = px[i + 2] / 255.0 / al, mx = Math.Min(1, Math.Max(r, Math.Max(g, b))), mn = Math.Min(r, Math.Min(g, b)), s = mx <= 0 ? 0 : (mx - mn) / mx;
                    double k = al * (pale > all * .02 ? Math.Max(0, Math.Min(1, (s - .12) / .3)) : 1), t = hi - lo < .12 ? 1 : Math.Max(0, Math.Min(1, (mx - lo) / (hi - lo))); o[j] = (byte)(k * (ink.B + (255 - ink.B) * t)); o[j + 1] = (byte)(k * (ink.G + (255 - ink.G) * t)); o[j + 2] = (byte)(k * (ink.R + (255 - ink.R) * t)); o[j + 3] = (byte)(k * 255);
                }
            var bm = BitmapSource.Create(bw, bh, 96, 96, PixelFormats.Pbgra32, null, o, bw * 4); bm.Freeze(); return bm;
        }

        // Every app icon gets the same rounded tile, so mixed Windows icons line up as one set.
        public static ImageSource Plate(BitmapSource b)
        {
            if (b == null) return Draw(delegate(DrawingContext d)
            {
                d.DrawGeometry(Grad("#F4F5F7", "#C9CDD4"), null, Squircle(8, 8, 112));
                d.DrawRoundedRectangle(null, new Pen(new SolidColorBrush(C("#8A909B")), 5), new Rect(40, 40, 48, 48), 9, 9);
            }, 160);
            int w = b.PixelWidth, h = b.PixelHeight; var px = new byte[w * h * 4]; b.CopyPixels(px, w * 4, 0);
            int x0 = w, y0 = h, x1 = -1, y1 = -1; double lum = 0, wt = 0; long solid = 0;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                {
                    int i = (y * w + x) * 4; int a = px[i + 3]; if (a < 24) continue;
                    if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y;
                    lum += .114 * px[i] + .587 * px[i + 1] + .299 * px[i + 2]; wt += a; if (a > 200) solid++;
                }
            if (x1 < 0) return Plate(null);
            int bw = x1 - x0 + 1, bh = y1 - y0 + 1; double L = lum / wt;
            bool full = bw > w * .7 && Math.Abs(bw - bh) <= w * .04 && solid > bw * (double)bh * .86; Color rim = Colors.White; bool disc = !full && bw > w * .5 && Math.Abs(bw - bh) <= w * .05 && solid > bw * (double)bh * .66 && Rim(px, w, x0, y0, bw, bh, out rim); if (!disc) rim = Colors.White;
            Color ca = Colors.White, cb = ca; BitmapSource white = full || disc ? null : White(px, w, x0, y0, bw, bh, out ca, out cb);
            var crop = new CroppedBitmap(b, new Int32Rect(x0, y0, bw, bh));
            return Draw(delegate(DrawingContext d)
            {
                var sq = Squircle(8, 8, 112); Shadow(d);
                if (full) { d.PushClip(sq); d.DrawImage(crop, new Rect(7, 7, 114, 114)); d.Pop(); }
                else if (disc)
                {
                    // Round badges melt into a tile of their own colour instead of floating on white.
                    Func<double, Color> sh = q => Color.FromRgb((byte)Math.Min(255, rim.R * q + (q > 1 ? 14 : 0)), (byte)Math.Min(255, rim.G * q + (q > 1 ? 14 : 0)), (byte)Math.Min(255, rim.B * q + (q > 1 ? 14 : 0))); d.DrawGeometry(new LinearGradientBrush(sh(1.08), sh(.9), 90), null, sq); d.PushClip(sq); d.DrawImage(crop, new Rect(13, 13, 102, 102)); d.Pop();
                }
                else if (white != null)
                {
                    d.DrawGeometry(new LinearGradientBrush(ca, cb, 90), null, sq); double k = 80.0 / Math.Max(bw, bh), iw = bw * k, ih = bh * k; var at = new Rect(64 - iw / 2, 64 - ih / 2, iw, ih);
                    d.DrawImage(white, at);
                }
                else
                {
                    d.DrawGeometry(L > .86 ? Grad("#4B5262", "#262A34") : Grad("#FFFFFF", "#E9EBEF"), null, sq);
                    double k = 88.0 / Math.Max(bw, bh), iw = bw * k, ih = bh * k;
                    d.DrawImage(crop, new Rect(64 - iw / 2, 64 - ih / 2, iw, ih));
                }
                Gloss(d);
            }, 256);
        }

        public static ImageSource Launchpad()
        {
            return Draw(delegate(DrawingContext d)
            {
                Shadow(d); d.DrawGeometry(Grad("#F2F3F6", "#CDD1D9"), null, Squircle(8, 8, 112));
                string[] c = { "#FF6B5E", "#FFB340", "#4CD964", "#34AADC", "#5E5CE6", "#FF5FA2", "#30C7B5", "#8E8E93", "#FFD60A" };
                for (int i = 0; i < 9; i++) d.DrawRoundedRectangle(new SolidColorBrush(C(c[i])), null, new Rect(27 + (i % 3) * 26, 27 + (i / 3) * 26, 22, 22), 6.5, 6.5); Gloss(d);
            }, 256);
        }

        // The maker's own "Ai" mark, from ashikul.info.
        public static readonly Geometry Logo = MakeLogo();
        static Geometry MakeLogo() { var g = Geometry.Parse("F1 M610,86 H800 C925,86 1000,766 1160,766 H962 C805,766 755,86 610,86 Z M80,517 L1187,282 L1150,470 Z M260,766 C405,766 460,86 602,86 H792 C650,86 590,766 446,766 Z M962,766 C1085,766 1110,500 1187,282 L1350,355 C1290,560 1240,766 1158,766 Z M1226,226 A80,80 0 1 1 1386,226 A80,80 0 1 1 1226,226 Z"); var u = new GeometryGroup { FillRule = FillRule.Nonzero }; var p = PathGeometry.CreateFromGeometry(g); foreach (var f in p.Figures) u.Children.Add(new PathGeometry(new[] { f })); var o = u.Children[0]; for (int i = 1; i < u.Children.Count; i++) o = Geometry.Combine(o, u.Children[i], GeometryCombineMode.Union, null, .5, ToleranceType.Absolute); o.Freeze(); return o; }

        public static ImageSource AppIcon(int px)
        {
            return Draw(delegate(DrawingContext d)
            {
                d.DrawGeometry(Grad("#2A2B30", "#050506"), null, Squircle(8, 8, 112)); d.DrawGeometry(null, new Pen(new LinearGradientBrush(C("#50FFFFFF"), C("#08FFFFFF"), 90), 1), Squircle(8.6, 8.6, 110.8));
                d.PushTransform(new TranslateTransform(64, 64)); d.PushTransform(new ScaleTransform(.068, .068)); d.PushTransform(new TranslateTransform(-733, -426)); d.DrawGeometry(Brushes.White, null, Logo);
            }, px);
        }

        public static void WriteIco(string path)
        {
            int[] sizes = { 16, 32, 48, 256 }; var data = new List<byte[]>();
            foreach (int s in sizes) { var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create((BitmapSource)AppIcon(s))); using (var m = new MemoryStream()) { e.Save(m); data.Add(m.ToArray()); } }
            using (var w = new BinaryWriter(File.Create(path)))
            {
                w.Write((short)0); w.Write((short)1); w.Write((short)sizes.Length); int off = 6 + 16 * sizes.Length;
                for (int i = 0; i < sizes.Length; i++) { byte z = (byte)(sizes[i] % 256); w.Write(z); w.Write(z); w.Write((short)0); w.Write((short)1); w.Write((short)32); w.Write(data[i].Length); w.Write(off); off += data[i].Length; }
                foreach (var d in data) w.Write(d);
            }
        }
    }
}
