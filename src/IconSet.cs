using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace AshikuOS
{
    // Hand-drawn tiles for the common Windows apps, in the macOS manner. Original drawings, not Apple's artwork.
    static class IconSet
    {
        static readonly Dictionary<string, Action<DrawingContext>> map = new Dictionary<string, Action<DrawingContext>>(StringComparer.OrdinalIgnoreCase);
        static Brush B(string h) { return UI.B(h); }
        static void Tile(DrawingContext d, string a, string b) { d.DrawGeometry(Icons.Grad(a, b), null, Icons.Squircle(8, 8, 112)); }
        static void Text(DrawingContext d, string s, FontFamily f, double size, Brush b, double cx, double cy, FontWeight w)
        {
            var t = new FormattedText(s, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(f, FontStyles.Normal, w, FontStretches.Normal), size, b);
            d.DrawText(t, new Point(cx - t.Width / 2, cy - t.Height / 2));
        }
        static void Glyph(string names, string a, string b, int code, string ink = "#FFFFFF", double size = 62)
        {
            foreach (string n in names.Split('|')) map[n] = delegate(DrawingContext d) { Tile(d, a, b); Text(d, ((char)code).ToString(), UI.Sym, size + 4, B("#30000000"), 64, 67, FontWeights.Normal); Text(d, ((char)code).ToString(), UI.Sym, size + 4, B(ink), 64, 64, FontWeights.Normal); };
        }
        static void Own(string names, Action<DrawingContext> f) { foreach (string n in names.Split('|')) map[n] = f; }
        static Pen P(string c, double w) { return new Pen(B(c), w) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round }; }

        static IconSet()
        {
            Glyph("Windows Security", "#5AC8FA", "#0A6CFF", 0xEA18); Glyph("Camera", "#E9EAEE", "#B4B8C2", 0xE722, "#3A3C43"); Glyph("Sound Recorder|Voice Recorder", "#FF6961", "#D91E36", 0xE720);
            Glyph("Media Player|Windows Media Player|Groove Music|Windows Media Player Legacy", "#FF5E7A", "#F5203F", 0xE8D6); Glyph("Movies & TV|Films & TV|Clipchamp|Microsoft Clipchamp", "#4B4F5C", "#17181D", 0xE714);
            Glyph("Microsoft Store", "#38B6FF", "#0A64F0", 0xE719); Glyph("Maps|Windows Maps", "#7EE08A", "#1FA65A", 0xE707); Glyph("People", "#C9A27C", "#8A6243", 0xE716);
            Glyph("Task Manager|Resource Monitor|Performance Monitor", "#3A3D46", "#121318", 0xE9D9, "#4CD964"); Glyph("Paint", "#FFFFFF", "#E4E6EC", 0xE790, "#FF5E3A"); Glyph("Snipping Tool", "#8E7BFF", "#5636E0", 0xE8C6);
            Glyph("Control Panel", "#B9BEC9", "#747A87", 0xE9E9); Glyph("Get Help|Quick Assist|Tips|Get Started", "#FFC24A", "#F58A07", 0xE897); Glyph("Feedback Hub", "#6FD3C7", "#148F86", 0xED15); Glyph("Xbox|Game Bar|Xbox Game Bar", "#58C858", "#127A12", 0xE7FC);
            Glyph("Phone Link", "#6EC6FF", "#1C6FE8", 0xE8EA); Glyph("Remote Desktop Connection|Remote Desktop", "#54C7EC", "#1B62C9", 0xE8AF); Glyph("On-Screen Keyboard", "#E9EAEE", "#B4B8C2", 0xE765, "#3A3C43"); Glyph("Magnifier", "#E9EAEE", "#B4B8C2", 0xE71E, "#1C6FE8");
            Glyph("Narrator|Live captions|Voice access", "#5B8CFF", "#2B44D8", 0xE776); Glyph("Disk Cleanup|Defragment and Optimize Drives|Computer Management|Disk Management", "#D3D7DF", "#8D94A1", 0xEDA2, "#33363D"); Glyph("Registry Editor|Services|Component Services|System Configuration|System Information|Event Viewer|Task Scheduler|Windows Tools|Administrative Tools|Local Security Policy", "#9AA3B2", "#535B6A", 0xE90F);
            Glyph("Character Map", "#FFFFFF", "#E4E6EC", 0xE8D2, "#1D1D1F"); Glyph("Print Management|Windows Fax and Scan", "#D3D7DF", "#8D94A1", 0xE749, "#33363D"); Glyph("Run", "#6C7280", "#363A44", 0xE768); Glyph("Microsoft To Do|To Do", "#FFFFFF", "#E4E6EC", 0xE9D5, "#0A7AFF");

            Glyph("ODBC Data Sources*|iSCSI Initiator|Recovery Drive|Defragment*", "#D3D7DF", "#8D94A1", 0xEDA2, "#33363D"); Glyph("Steps Recorder", "#FF6961", "#D91E36", 0xE7C8); Glyph("Windows Defender Firewall*", "#FFB25A", "#E8590C", 0xE83D); Glyph("Windows Memory Diagnostic", "#5AD1A0", "#148F63", 0xE950); Glyph("Windows Backup", "#6EC6FF", "#1C6FE8", 0xE753); Glyph("PC Health Check", "#FFFFFF", "#ECEEF2", 0xEB52, "#FF2D55");
            Glyph("Office Language*", "#6EC6FF", "#1C6FE8", 0xE774); Glyph("Start Service", "#5BD675", "#1E9E3E", 0xE768); Glyph("Stop Service", "#FF6961", "#D91E36", 0xE71A); Glyph("Spreadsheet Compare|Database Compare", "#4CC38A", "#107C41", 0xE9D2); Glyph("Telemetry*", "#9AA3B2", "#535B6A", 0xE9D9); Glyph("XAMPP htdocs*", "#7FD0FB", "#2F92DA", 0xE8B7); Glyph("WinRAR|7-Zip*", "#FFD36B", "#E09A12", 0xF012, "#5A3A00"); Glyph("Reload Configuration", "#7DA7E8", "#33609E", 0xE72C);
            foreach (var o in new[] { "Word|#4B9BFF|#1650B8|W", "Excel|#3CCB82|#0E6B39|X", "PowerPoint|#FF8A5C|#C43518|P", "OneNote|#C77BFF|#7A1FB5|N", "Access|#F2637A|#A5152F|A", "Publisher|#38C6BC|#0A6F69|P" })
            {
                var q = o.Split('|'); Own(q[0], delegate(DrawingContext d) { Tile(d, q[1], q[2]); d.PushClip(Icons.Squircle(8, 8, 112)); d.DrawGeometry(B("#1CFFFFFF"), null, Geometry.Parse("M8,8 L92,8 L40,120 L8,120 Z")); d.DrawGeometry(B("#14FFFFFF"), null, Geometry.Parse("M8,8 L58,8 L8,112 Z")); d.Pop(); Text(d, q[3], UI.Mark, 72, B("#2A000000"), 64, 66.5, FontWeights.Bold); Text(d, q[3], UI.Mark, 72, B("#FFFFFF"), 64, 64, FontWeights.Bold); });
            }
            Own("Outlook*", delegate(DrawingContext d)
            {
                Tile(d, "#4FC1FF", "#0A4FD6"); d.DrawGeometry(Icons.Grad("#1D7FE8", "#0B4CB8"), null, Geometry.Parse("M27,58 L64,34 L101,58 L101,92 Q101,98 95,98 L33,98 Q27,98 27,92 Z")); d.DrawRoundedRectangle(Icons.Grad("#FFFFFF", "#E8F3FF"), null, new Rect(37, 28, 54, 50), 5, 5); foreach (int y in new[] { 40, 50 }) d.DrawLine(P("#9CC8F7", 3.6), new Point(47, y), new Point(y == 40 ? 81 : 70, y));
                d.DrawGeometry(Icons.Grad("#D9ECFF", "#A9D0FF"), null, Geometry.Parse("M27,58 L64,82 L101,58 L101,92 Q101,98 95,98 L33,98 Q27,98 27,92 Z")); d.DrawGeometry(Icons.Grad("#FFFFFF", "#CFE5FF"), null, Geometry.Parse("M29,96.5 L58,75.5 Q64,71.5 70,75.5 L99,96.5 Q97.5,98 95,98 L33,98 Q30.5,98 29,96.5 Z"));
            });
            Own("Preview", delegate(DrawingContext d)
            {
                Tile(d, "#EAF6FF", "#A9D4F5"); d.PushTransform(new RotateTransform(-7, 60, 60)); d.DrawRectangle(B("#22000000"), null, new Rect(26, 30, 66, 58)); d.DrawRectangle(Brushes.White, null, new Rect(25, 28, 66, 58)); d.PushClip(new RectangleGeometry(new Rect(30, 33, 56, 42))); d.DrawRectangle(Icons.Grad("#5DB8F5", "#CDEBFF"), null, new Rect(30, 33, 56, 42)); d.DrawEllipse(B("#FFE27A"), null, new Point(74, 44), 6, 6); d.DrawGeometry(B("#4C9A6A"), null, Geometry.Parse("M30,75 L47,51 L59,66 L68,57 L86,75 Z")); d.Pop(); d.Pop();
                d.DrawLine(P("#5A6474", 9), new Point(88, 90), new Point(103, 105)); d.DrawEllipse(B("#55FFFFFF"), new Pen(Icons.Grad("#8D97A8", "#4E5868"), 5.5), new Point(76, 78), 18, 18);
            });
            Own("Finder", delegate(DrawingContext d)
            {
                Tile(d, "#4FC3FF", "#0B6BEF"); d.DrawGeometry(B("#BFE6FF"), null, Geometry.Parse("M30,46 Q30,38 38,38 L53,38 Q57,38 59,41 L62,45 L90,45 Q98,45 98,53 L98,80 L30,80 Z"));
                d.DrawRoundedRectangle(Icons.Grad("#FFFFFF", "#DDF1FF"), null, new Rect(28, 53, 72, 40), 8, 8); d.DrawLine(P("#0B6BEF", 4.5), new Point(51, 65), new Point(51, 71)); d.DrawLine(P("#0B6BEF", 4.5), new Point(77, 65), new Point(77, 71)); d.DrawGeometry(null, P("#0B6BEF", 4), Geometry.Parse("M48,79 Q64,90 80,79"));
            });
            Own("Settings", delegate(DrawingContext d)
            {
                Tile(d, "#F0F1F4", "#A3A7B1"); d.PushTransform(new TranslateTransform(64, 64)); Func<int, double, double, double, Geometry> gear = (n, r0, r1, wd) => { var g = new GeometryGroup { FillRule = FillRule.Nonzero }; for (int i = 0; i < n; i++) g.Children.Add(new RectangleGeometry(new Rect(-wd / 2, -r1, wd, r1 - r0 + 3), 1.2, 1.2, new RotateTransform(i * 360.0 / n))); g.Children.Add(new EllipseGeometry(new Point(), r0, r0)); return g; };
                d.DrawGeometry(Icons.Grad("#7D828D", "#3C3F47"), null, gear(36, 43, 47.5, 4.4)); d.DrawEllipse(Icons.Grad("#D9DCE2", "#B2B6BF"), null, new Point(), 38.5, 38.5); d.DrawGeometry(Icons.Grad("#6D727D", "#34373F"), null, gear(24, 32, 36, 4.6)); d.DrawEllipse(Icons.Grad("#C5C9D1", "#E8EAEE"), null, new Point(), 27, 27);
                for (int i = 0; i < 3; i++) d.DrawGeometry(B("#4A4E57"), null, new RectangleGeometry(new Rect(-3, -30, 6, 26), 0, 0, new RotateTransform(i * 120))); d.DrawEllipse(Icons.Grad("#5B606A", "#3A3D45"), null, new Point(), 9.5, 9.5); d.DrawEllipse(B("#D5D8DF"), null, new Point(), 4.2, 4.2); d.Pop();
            });
            Own("Calendar|Outlook Calendar", delegate(DrawingContext d)
            {
                Tile(d, "#FFFFFF", "#F6F6F8"); Text(d, DateTime.Today.ToString("MMM", CultureInfo.InvariantCulture).ToUpperInvariant(), UI.Mark, 21, B("#FF3B30"), 64, 31, FontWeights.SemiBold); Text(d, DateTime.Today.Day.ToString(), UI.Mark, 70, B("#1D1D1F"), 64, 76, FontWeights.Light);
            });
            Own("Mail|Windows Mail", delegate(DrawingContext d)
            {
                Tile(d, "#3FC5FF", "#0A5CF0"); d.DrawRoundedRectangle(Icons.Grad("#FFFFFF", "#E3EEFF"), null, new Rect(25, 38, 78, 53), 9, 9); d.DrawGeometry(null, P("#5C9DF5", 3.6), Geometry.Parse("M29,43 L58,67 Q64,72 70,67 L99,43 M29,87 L52,64 M99,87 L76,64"));
            });
            Own("Notepad|Sticky Notes|Notes", delegate(DrawingContext d)
            {
                Tile(d, "#FFFFFF", "#F4F4F1"); d.PushClip(Icons.Squircle(8, 8, 112)); d.DrawRectangle(Icons.Grad("#FFE06A", "#F8BC10"), null, new Rect(8, 8, 112, 33)); d.DrawRectangle(Icons.Grad("#2A000000", "#00000000"), null, new Rect(8, 41, 112, 5)); for (int i = 0; i < 17; i++) d.DrawEllipse(B("#B9B9B3"), null, new Point(10 + i * 6.8, 50), 1.1, 1.1); d.Pop(); foreach (int y in new[] { 67, 84, 101 }) d.DrawLine(new Pen(B("#CFD0D3"), 1.8), new Point(9, y), new Point(119, y));
            });
            Own("Calculator", delegate(DrawingContext d)
            {
                Tile(d, "#45474E", "#17181B"); string[] op = { "\u00F7", "\u00D7", "\u2212", "=" }; for (int r = 0; r < 4; r++) for (int c = 0; c < 4; c++) { double x = 28.6 + c * 23.6, y = 28.6 + r * 23.6; d.DrawEllipse(c == 3 ? Icons.Grad("#FFB13D", "#FF8D00") : r == 0 ? Icons.Grad("#C9CBD1", "#A3A6AE") : Icons.Grad("#7C7F87", "#5D6067"), null, new Point(x, y), 10, 10); if (c == 3) Text(d, op[r], UI.Mark, 16, Brushes.White, x, y - .6, FontWeights.Medium); }
            });
            Own("Terminal|Windows Terminal|Command Prompt|Developer Command Prompt*|Git Bash|Git CMD|SQL Shell*|Node.js command prompt|Install Additional Tools*", delegate(DrawingContext d)
            {
                Tile(d, "#F2F3F5", "#A9ADB6"); d.DrawGeometry(Icons.Grad("#2B2D33", "#0B0B0D"), null, Icons.Squircle(12, 12, 104)); d.DrawGeometry(null, P("#FFFFFF", 4.4), Geometry.Parse("M28,36 L39,45 L28,54")); d.DrawLine(P("#FFFFFF", 4.4), new Point(45, 55), new Point(60, 55));
            });
            Own("Microsoft Store", delegate(DrawingContext d)
            {
                Tile(d, "#27C1FF", "#0A5FF2"); d.DrawGeometry(null, P("#FFFFFF", 6), Geometry.Parse("M48,52 L48,42 A16,16 0 0 1 80,42 L80,52")); d.DrawGeometry(Icons.Grad("#FFFFFF", "#DCEBFF"), null, Geometry.Parse("M34,50 L94,50 L98,93 Q99,101 91,101 L37,101 Q29,101 30,93 Z")); foreach (var p in new[] { "56,64,#FF5F57", "72,64,#34C759", "56,80,#0A84FF", "72,80,#FFB800" }) { var q = p.Split(','); d.DrawRoundedRectangle(B(q[2]), null, new Rect(double.Parse(q[0]) - 6, double.Parse(q[1]) - 6, 13, 13), 3, 3); }
            });
            Own("Windows PowerShell*|PowerShell*", delegate(DrawingContext d)
            {
                Tile(d, "#4A8BFF", "#10327E"); d.DrawGeometry(null, P("#FFFFFF", 7), Geometry.Parse("M36,38 L64,62 L34,88")); d.DrawLine(P("#FFFFFF", 7), new Point(67, 88), new Point(93, 88));
            });
            Own("Clock|Alarms & Clock", delegate(DrawingContext d)
            {
                Tile(d, "#3A3C43", "#0C0D10"); d.DrawEllipse(Icons.Grad("#FFFFFF", "#EDEEF1"), null, new Point(64, 64), 45, 45); for (int i = 0; i < 12; i++) { double a = i * Math.PI / 6; d.DrawLine(P("#1D1D1F", i % 3 == 0 ? 3.2 : 1.8), new Point(64 + 37 * Math.Sin(a), 64 - 37 * Math.Cos(a)), new Point(64 + 40.5 * Math.Sin(a), 64 - 40.5 * Math.Cos(a))); }
                d.DrawLine(P("#1D1D1F", 5), new Point(64, 64), new Point(46, 53)); d.DrawLine(P("#1D1D1F", 4), new Point(64, 64), new Point(86, 45)); d.DrawLine(P("#FF9500", 2), new Point(64, 72), new Point(64, 28)); d.DrawEllipse(B("#FF9500"), null, new Point(64, 64), 3.6, 3.6);
            });
            Own("Weather|MSN Weather", delegate(DrawingContext d)
            {
                Tile(d, "#2F8CF0", "#7CC6FF"); d.DrawEllipse(Icons.Grad("#FFE259", "#FFB800"), null, new Point(50, 50), 20, 20); var g = new GeometryGroup { FillRule = FillRule.Nonzero }; g.Children.Add(new EllipseGeometry(new Point(56, 80), 15, 15)); g.Children.Add(new EllipseGeometry(new Point(75, 70), 20, 20)); g.Children.Add(new EllipseGeometry(new Point(92, 82), 13, 13)); g.Children.Add(new RectangleGeometry(new Rect(56, 78, 36, 17))); d.DrawGeometry(Icons.Grad("#FFFFFF", "#DCEBFA"), null, g);
            });
            Own("Photos|Microsoft Photos", delegate(DrawingContext d)
            {
                Tile(d, "#FFFFFF", "#ECEEF2"); d.PushClip(new RectangleGeometry(new Rect(25, 27, 78, 74), 13, 13)); d.DrawRectangle(Icons.Grad("#FF9A5A", "#FFD48A"), null, new Rect(25, 27, 78, 74)); d.DrawEllipse(B("#FFF6D8"), null, new Point(79, 48), 10, 10); d.DrawGeometry(Icons.Grad("#8D63F2", "#4B3BC4"), null, Geometry.Parse("M10,104 L50,53 L90,104 Z")); d.DrawGeometry(Icons.Grad("#4BA3FF", "#1F5FDB"), null, Geometry.Parse("M48,104 L80,68 L118,104 Z")); d.Pop();
            });
        }

        public static bool Has(string name) { return HasCustom(name) || map.ContainsKey(name) || map.Keys.Any(z => z.EndsWith("*") && name.StartsWith(z.TrimEnd('*'), StringComparison.OrdinalIgnoreCase)); }
        public static ImageSource For(string name) { Action<DrawingContext> f; if (!map.TryGetValue(name, out f)) { string k = map.Keys.Where(z => z.EndsWith("*") && name.StartsWith(z.TrimEnd('*'), StringComparison.OrdinalIgnoreCase)).OrderByDescending(z => z.Length).FirstOrDefault(); if (k == null) return null; f = map[k]; } return Icons.Draw(delegate(DrawingContext d) { Icons.Shadow(d); f(d); Icons.Gloss(d); }, 256); }

        public static ImageSource Trash(bool full)
        {
            return Icons.Draw(delegate(DrawingContext d)
            {
                var body = Geometry.Parse("M27,30 L101,30 L93,108 Q92,116 84,116 L44,116 Q36,116 35,108 Z"); d.DrawGeometry(new LinearGradientBrush(new GradientStopCollection { new GradientStop(Icons.C("#D9C6CBD6"), 0), new GradientStop(Icons.C("#E6FFFFFF"), .28), new GradientStop(Icons.C("#C8D3D8E2"), .7), new GradientStop(Icons.C("#D9AEB5C2"), 1) }, 0), null, body);
                d.PushClip(body); for (int i = -7; i < 14; i++) { d.DrawLine(P("#3C6D7584", 1.5), new Point(20 + i * 11, 34), new Point(58 + i * 11, 118)); d.DrawLine(P("#3C6D7584", 1.5), new Point(20 + i * 11, 118), new Point(58 + i * 11, 34)); } d.Pop();
                d.DrawEllipse(B("#7A5F6775"), new Pen(B("#F4F6FA"), 5), new Point(64, 28), 38, 10);
                if (full) { d.DrawGeometry(Icons.Grad("#FFFFFF", "#DDE0E6"), new Pen(B("#30000000"), .8), Geometry.Parse("M36,28 L44,12 L56,17 L66,7 L76,16 L88,13 L93,28 Q64,40 36,28 Z")); d.DrawGeometry(null, new Pen(B("#40606874"), 1), Geometry.Parse("M44,12 L52,27 M56,17 L62,30 M66,7 L70,29 M76,16 L80,28")); d.DrawGeometry(null, new Pen(B("#F4F6FA"), 5), Geometry.Parse("M26,28 A38,10 0 0 0 102,28")); }
            }, 256);
        }

        static string Custom(string name) { return Path.Combine(Conf.Dir, "icons", string.Concat(name.Split(Path.GetInvalidFileNameChars())) + ".png"); }
        public static bool HasCustom(string name) { return File.Exists(Custom(name)); }
        public static ImageSource Load(string name)
        {
            string p = Custom(name); if (!File.Exists(p)) return null;
            try { var b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.CreateOptions = BitmapCreateOptions.IgnoreImageCache; b.UriSource = new Uri(p); b.DecodePixelWidth = 256; b.EndInit(); b.Freeze(); var c = new FormatConvertedBitmap(b, PixelFormats.Pbgra32, null, 0); c.Freeze(); return Icons.IsFull(c) ? Icons.Plate(c) : Trim(c); } catch (Exception e) { Conf.Log(e); return null; }
        }
        // Mac icons carry a wider empty margin than ours. Scale them so everything in the Dock lines up.
        static ImageSource Trim(BitmapSource b)
        {
            int w = b.PixelWidth, h = b.PixelHeight, x0 = w, y0 = h, x1 = -1, y1 = -1; var p = new byte[w * h * 4]; b.CopyPixels(p, w * 4, 0); for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (p[(y * w + x) * 4 + 3] > 200) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
            if (x1 < 0) return b; double k = 112.0 / Math.Max(x1 - x0 + 1, y1 - y0 + 1); return Icons.Draw(delegate(DrawingContext d) { d.DrawImage(b, new Rect(64 - (x0 + x1 + 1) / 2.0 * k, 64 - (y0 + y1 + 1) / 2.0 * k, w * k, h * k)); }, 256);
        }
        public static bool Choose(string name)
        {
            var f = new Microsoft.Win32.OpenFileDialog { Title = "Choose an icon for " + name, Filter = "Pictures|*.png;*.ico;*.jpg;*.jpeg;*.bmp" }; if (f.ShowDialog() != true) return false;
            try { var dec = BitmapDecoder.Create(new Uri(f.FileName), BitmapCreateOptions.None, BitmapCacheOption.OnLoad); var fr = dec.Frames.OrderByDescending(z => z.PixelWidth).First(); Directory.CreateDirectory(Path.GetDirectoryName(Custom(name))); var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(fr)); using (var s = File.Create(Custom(name))) e.Save(s); return true; } catch (Exception e) { Conf.Log(e); return false; }
        }
        public static void Reset(string name) { if (HasCustom(name)) File.Delete(Custom(name)); }
    }
}
