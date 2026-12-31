using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace AshikuOS
{
    // Quiet moving wallpapers for people who build things: technology, code, interfaces and graphic design.
    static partial class Scenes
    {
        static readonly Point Mid = new Point(W / 2, H / 2);
        static Pen Pg(Brush b, double w) { var p = new Pen(b, w) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round }; p.Freeze(); return p; }
        static Geometry Lines(params Point[] p) { var g = new StreamGeometry(); using (var c = g.Open()) { c.BeginFigure(p[0], false, false); for (int i = 1; i < p.Length; i++) c.LineTo(p[i], true, true); } g.Freeze(); return g; }
        // Times and places along a line, at an even speed, using the given part of the round.
        static double[][] Along(IList<Point> p, double part) { double all = 0, at = 0; for (int i = 1; i < p.Count; i++) all += (p[i] - p[i - 1]).Length; var r = new double[p.Count][]; for (int i = 0; i < p.Count; i++) { if (i > 0) at += (p[i] - p[i - 1]).Length; r[i] = new[] { at / all * part, p[i].X, p[i].Y }; } return r; }
        static void Shade(DrawingContext d, Rect r, double round, double size, double down, byte a) { for (int i = 12; i > 0; i--) { double e = size * i / 12; d.DrawRoundedRectangle(new SolidColorBrush(Color.FromArgb((byte)Math.Max(1, a / 12), 30, 25, 80)), null, new Rect(r.X - e, r.Y - e + down, r.Width + 2 * e, r.Height + 2 * e), round + e, round + e); } }

        static List<Thing> Circuit()
        {
            var r = new Random(12); var way = new List<Point[]>(); var ends = new List<Point>();
            for (int s = 0; s < 4; s++) for (int i = 0; i < 9; i++)
            {
                Vector o = s == 0 ? new Vector(1, 0) : s == 1 ? new Vector(0, 1) : s == 2 ? new Vector(-1, 0) : new Vector(0, -1), q = new Vector(-o.Y, o.X); int n = i - 4; bool flat = s % 2 == 0; double side = Math.Sign(n), far = Math.Abs(n);
                var a = Mid + o * 126 + q * (n * 21); var b = a + o * (34 + (4 - far) * (flat ? 46 : 24)); var c = b + (o + q * side) * (n == 0 ? 0 : far * (flat ? 62 : 48)); var e = c + o * (flat ? 200 + r.NextDouble() * 520 : 40 + r.NextDouble() * 130); var l = new List<Point> { a, b, c, e };
                if (r.NextDouble() < .55) { double t = 40 + r.NextDouble() * 90; var f = e + (o + q * (n == 0 ? 1 : side)) * t; l.Add(f); e = f + o * (60 + r.NextDouble() * 260); l.Add(e); } way.Add(l.ToArray()); ends.Add(e);
            }
            var k = new List<Thing> { new Thing { Draw = d => { d.DrawRectangle(G(35, "#04060E", "#0A1233", "#060817"), null, Wide); d.DrawEllipse(Glow("#4D1E9BFF"), null, Mid, 1000, 620); d.DrawEllipse(Glow("#337A4DFF"), null, new Point(1500, 250), 700, 460); var dot = B("#1CA9C8FF"); for (int x = 0; x <= W; x += 40) for (int y = 20; y <= H; y += 40) Dot(d, dot, x, y, 1.1); } } };
            k.Add(new Thing { Depth = 10, Draw = d => { foreach (var w in way) { d.DrawGeometry(null, P("#5A4F8DFF", 2), Lines(w)); } foreach (var e in ends) { d.DrawEllipse(B("#0A1026"), P("#9A6FB1FF", 2), e, 6, 6); Dot(d, B("#C09CD0FF"), e.X, e.Y, 1.8); } } });
            int m = 0; foreach (int i in new[] { 1, 3, 5, 8, 10, 13, 16, 19, 21, 23, 26, 28, 30, 33, 35, 6 }) { bool warm = m % 4 == 2; k.Add(new Thing { Depth = 10, Move = "path", Secs = 4.5 + r.NextDouble() * 4, Delay = r.NextDouble() * 9, Keys = Along(m % 3 == 1 ? way[i].Reverse().ToArray() : way[i], .72), Draw = d => { Dot(d, Glow(warm ? "#C0FF6FB5" : "#C038D6FF"), 0, 0, 24); Dot(d, B(warm ? "#FFE3F2" : "#E8FBFF"), 0, 0, 3.2); } }); m++; }
            for (int i = 0; i < 2; i++) k.Add(new Thing { X = Mid.X, Y = Mid.Y, Depth = 16, Move = "ping", Secs = 6, Delay = i * 3, Draw = d => d.DrawRoundedRectangle(null, P("#8038C6FF", 2), new Rect(-250, -250, 500, 500), 90, 90) });
            k.Add(new Thing { X = Mid.X, Y = Mid.Y, Depth = 16, Draw = d =>
            {
                Dot(d, Glow("#8022A8FF"), 0, 0, 300); for (int i = -4; i <= 4; i++) { var pin = G(90, "#C9D9FF", "#6F86C4"); foreach (double u in new[] { -127.0, 111 }) { d.DrawRoundedRectangle(pin, null, new Rect(u, i * 21 - 4, 16, 8), 2, 2); d.DrawRoundedRectangle(pin, null, new Rect(i * 21 - 4, u, 8, 16), 2, 2); } }
                d.DrawRoundedRectangle(G(55, "#26346B", "#111938", "#0A0F24"), Pg(G(45, "#B06FE0FF", "#304F7BFF", "#B0B07CFF"), 2), new Rect(-114, -114, 228, 228), 30, 30); d.DrawRoundedRectangle(null, P("#22FFFFFF", 1.2), new Rect(-92, -92, 184, 184), 18, 18); var b = Icons.Logo.Bounds; double z = 116 / b.Width; d.PushTransform(new ScaleTransform(z, z)); d.PushTransform(new TranslateTransform(-b.X - b.Width / 2, -b.Y - b.Height / 2)); d.DrawGeometry(G(30, "#FFFFFF", "#A9E4FF"), null, Icons.Logo); d.Pop(); d.Pop(); Dot(d, B("#5BE7C4"), -80, -80, 3.4);
            } }); return k;
        }

        static List<Thing> Orbit()
        {
            var l = new List<Thing> { new Thing { Draw = d => { d.DrawRectangle(G(60, "#0B0A14", "#08080D", "#0D0914"), null, Wide); d.DrawEllipse(Glow("#38FF5E8A"), null, new Point(1010, 560), 900, 640); d.DrawEllipse(Glow("#2C6A5CFF"), null, new Point(700, 380), 900, 620); Stars(d, 31, 90, 1120, "#C8C6E8"); } } };
            double[] R = { 190, 285, 395, 520, 665, 830 }; l.Add(new Thing { Depth = 10, Draw = d => { foreach (double q in R) d.DrawEllipse(null, P("#1EFFFFFF", 1.2), Mid, q, q); } });
            l.Add(new Thing { X = Mid.X, Y = Mid.Y, Depth = 10, Move = "spin", Amp = -1, Secs = 180, Draw = d => { for (int i = 0; i < 120; i++) { double a = i * Math.PI / 60, n = i % 10 == 0 ? 16 : 7; d.DrawLine(P(i % 10 == 0 ? "#80FFFFFF" : "#38FFFFFF", 1.4), new Point(Math.Cos(a) * 455, Math.Sin(a) * 455), new Point(Math.Cos(a) * (455 + n), Math.Sin(a) * (455 + n))); } } });
            string[] c = { "#FFB36B", "#FF6F91", "#B58CFF", "#6FC8FF", "#6BF0C4", "#FFD98A" }; double[] sec = { 15, 24, 36, 52, 74, 100 }, size = { 7, 10, 8, 14, 9, 12 }, tail = { 110, 95, 80, 70, 60, 46 };
            for (int i = 0; i < 6; i++) { int k = i; l.Add(new Thing { X = Mid.X, Y = Mid.Y, Depth = 10, Move = "spin", Amp = i % 3 == 2 ? -1 : 1, Secs = sec[i], Delay = i * 13.7, Draw = d =>
            {
                double way = k % 3 == 2 ? 1 : -1; var col = Icons.C(c[k]); int n = 60; for (int j = 0; j < n; j++) { double a = way * tail[k] * j / n * Math.PI / 180, b = way * tail[k] * (j + 1.15) / n * Math.PI / 180, f = 1 - j / (double)n; var p = new Pen(new SolidColorBrush(Color.FromArgb((byte)(210 * f * f), col.R, col.G, col.B)), 1.2 + 2.2 * f); d.DrawLine(p, new Point(Math.Cos(a) * R[k], Math.Sin(a) * R[k]), new Point(Math.Cos(b) * R[k], Math.Sin(b) * R[k])); }
                Dot(d, Glow(c[k].Replace("#", "#90")), R[k], 0, size[k] * 4.2); Dot(d, B(c[k]), R[k], 0, size[k]); Dot(d, B("#70FFFFFF"), R[k] - size[k] * .3, -size[k] * .3, size[k] * .36);
            } }); }
            for (int i = 0; i < 2; i++) l.Add(new Thing { X = Mid.X, Y = Mid.Y, Depth = 18, Move = "ping", Secs = 8, Delay = i * 4, Draw = d => Dot2(d, "#60FF9FB8", 230) });
            l.Add(new Thing { X = Mid.X, Y = Mid.Y, Depth = 18, Draw = d => { Dot(d, Glow("#90FF6A8E"), 0, 0, 260); Dot(d, G(58, "#FFD08A", "#FF6B8B", "#8A5BFF", "#3E36B8"), 0, 0, 98); d.PushClip(new EllipseGeometry(new Point(), 98, 98)); d.DrawEllipse(Glow("#A0FFFFFF"), null, new Point(-38, -48), 74, 60); d.DrawEllipse(Glow("#90201060"), null, new Point(60, 74), 120, 96); d.Pop(); } }); return l;
        }
        static void Dot2(DrawingContext d, string c, double r) { d.DrawEllipse(null, P(c, 1.6), new Point(), r, r); }

        static readonly Typeface Mono = new Typeface(new FontFamily("Cascadia Code, Cascadia Mono, Consolas"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
        static FormattedText Say(string t, double size, string c) { return new FormattedText(t, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, Mono, size, B(c)); }
        static List<Thing> Code()
        {
            var l = new List<Thing> { new Thing { Draw = d => { d.DrawRectangle(G(40, "#0A0C14", "#10131F", "#0B0A16"), null, Wide); d.DrawEllipse(Glow("#40704DFF"), null, new Point(260, 980), 900, 560); d.DrawEllipse(Glow("#3018C8B0"), null, new Point(1700, 120), 820, 520); } } };
            l.Add(new Thing { X = 1400, Y = 640, Depth = 34, Move = "bob", Amp = 9, Secs = 11, Draw = d => { var g = Say("{ }", 430, "#FFFFFF").BuildGeometry(new Point()); var b = g.Bounds; d.PushTransform(new TranslateTransform(-b.X - b.Width / 2, -b.Y - b.Height / 2)); d.DrawGeometry(G(60, "#1A9D7BFF", "#0C35E0C0"), Pg(G(60, "#70A78BFF", "#4038E0C8"), 2), g); d.Pop(); } });
            const double size = 56, lead = 92, x0 = 560, y0 = 262, all = 30; double cell = Say("MMMMMMMMMM", size, "#FFFFFF").WidthIncludingTrailingWhitespace / 10; string kw = "#C792FF", fn = "#7CC4FF", tx = "#DfE6F5", cm = "#6B7590", nu = "#FFB86C";
            var code = new[] { new[] { "// make something people love", cm }, new[] { "while", kw, " (", tx, "awake", nu, ") {", tx }, new[] { "    ", tx, "dream", fn, "();", tx }, new[] { "    ", tx, "build", fn, "();", tx }, new[] { "    ", tx, "ship", fn, "();", tx }, new[] { "}", tx } };
            var caret = new List<double[]>(); double t = .02, step = .05 / 30 * 1.7;
            for (int i = 0; i < code.Length; i++)
            {
                int n = i; string full = string.Concat(code[i].Where((z, j) => j % 2 == 0)); int lead0 = full.Length - full.TrimStart().Length; double y = y0 + i * lead; l.Add(new Thing { X = x0 - 96, Y = y, Depth = 12, Draw = d => d.DrawText(Say((n + 1).ToString(), size * .62, "#38425C"), new Point(0, size * .3)) });
                double from = t; for (int j = lead0; j <= full.Length; j++) { caret.Add(new[] { t, x0 + j * cell + 3, y }); t += step; } double[] at = { from, t - step, lead0, full.Length }; t += .028;
                l.Add(new Thing { X = x0, Y = y, Depth = 12, Move = "type", Secs = all, Part = at, Amp = cell, Draw = d => { double x = 0; for (int j = 0; j < code[n].Length; j += 2) { d.DrawText(Say(code[n][j], size, code[n][j + 1]), new Point(x, 0)); x += code[n][j].Length * cell; } } });
            }
            caret.Add(new[] { .985, x0 + 3, y0 }); l.Add(new Thing { Depth = 12, Move = "caret", Secs = all, Keys = caret.ToArray(), Draw = d => { d.DrawRoundedRectangle(Glow("#5038E0C8"), null, new Rect(-26, -8, 60, 90), 20, 20); d.DrawRoundedRectangle(B("#5FF0D0"), null, new Rect(0, 4, 5, 64), 2, 2); } }); return l;
        }

        static void Card(DrawingContext d, double w, double h, double round) { var r = new Rect(-w / 2, -h / 2, w, h); Shade(d, r, round, 46, 26, 40); d.DrawRoundedRectangle(G(60, "#F7FFFFFF", "#D8FFFFFF"), P("#FFFFFFFF", 1.6), r, round, round); }
        static List<Thing> Interface()
        {
            var l = new List<Thing> { new Thing { Draw = d => { d.DrawRectangle(G(35, "#DDE6FF", "#EADFFF", "#FFE3EA", "#FFEBD9"), null, Wide); d.DrawEllipse(Glow("#99739BFF"), null, new Point(330, 230), 760, 560); d.DrawEllipse(Glow("#80FF9DC2"), null, new Point(1560, 880), 820, 560); d.DrawEllipse(Glow("#70FFC78A"), null, new Point(1700, 120), 620, 420); d.DrawEllipse(Glow("#66A98BFF"), null, new Point(820, 1060), 760, 420); } } };
            Func<double, double> wave = x => 70 * Math.Sin(x / 92) + 34 * Math.Sin(x / 41 + 1) - x * .16; Func<double, Point> on = x => new Point(-270 + x, 72 + wave(x) * .62);
            l.Add(new Thing { X = 850, Y = 500, Depth = 14, Draw = d =>
            {
                Card(d, 640, 420, 36); d.DrawRoundedRectangle(B("#2A2850"), null, new Rect(-270, -164, 150, 17), 8.5, 8.5); d.DrawRoundedRectangle(B("#C9C8DE"), null, new Rect(-270, -134, 96, 11), 5.5, 5.5); foreach (var z in new[] { new { X = 138.0, C = "#EDEBFA" }, new { X = 206.0, C = "#6C5CFF" } }) d.DrawRoundedRectangle(B(z.C), null, new Rect(z.X, -168, 60, 30), 15, 15);
                for (int i = 0; i < 4; i++) d.DrawLine(P("#14302A60", 1.4), new Point(-270, -70 + i * 62), new Point(270, -70 + i * 62)); var p = new List<Point>(); for (int x = 0; x <= 540; x += 6) p.Add(on(x)); var fill = new StreamGeometry(); using (var c = fill.Open()) { c.BeginFigure(new Point(-270, 150), true, true); c.PolyLineTo(p, true, true); c.LineTo(new Point(270, 150), true, true); } d.DrawGeometry(G(90, "#606C5CFF", "#006C5CFF"), null, fill); d.DrawGeometry(null, Pg(G(0, "#5AA2FF", "#6C5CFF", "#FF6FA8"), 6), Lines(p.ToArray()));
            } });
            var line = new List<Point>(); for (int x = 0; x <= 540; x += 18) { var q = on(x); line.Add(new Point(850 + q.X, 500 + q.Y)); } l.Add(new Thing { Depth = 14, Move = "path", Secs = 9, Keys = Along(line, .8), Draw = d => { Dot(d, Glow("#806C5CFF"), 0, 0, 34); Dot(d, Brushes.White, 0, 0, 12); Dot(d, B("#6C5CFF"), 0, 0, 7); } });
            l.Add(new Thing { X = 1390, Y = 330, Depth = 26, Draw = d => { Card(d, 300, 132, 34); d.DrawRoundedRectangle(B("#2A2850"), null, new Rect(-114, -17, 82, 13), 6.5, 6.5); d.DrawRoundedRectangle(B("#C9C8DE"), null, new Rect(-114, 7, 56, 10), 5, 5); d.DrawRoundedRectangle(G(0, "#34D98C", "#1FC8A4"), null, new Rect(16, -30, 104, 60), 30, 30); } });
            l.Add(new Thing { Depth = 26, Move = "ease", Secs = 7, Keys = new[] { new[] { 0, 1436.0, 330 }, new[] { .42, 1436.0, 330 }, new[] { .5, 1480.0, 330 }, new[] { .92, 1480.0, 330 }, new[] { 1, 1436.0, 330 } }, Draw = d => { d.DrawEllipse(Glow("#60104030"), null, new Point(0, 6), 36, 36); Dot(d, Brushes.White, 0, 0, 25); } });
            l.Add(new Thing { X = 1360, Y = 760, Depth = 30, Draw = d => { Card(d, 460, 130, 34); d.DrawRoundedRectangle(B("#E6E4F4"), null, new Rect(-180, -6, 360, 12), 6, 6); d.DrawRoundedRectangle(G(0, "#FF9F5A", "#FF5E8A", "#8A5BFF", "#4D8DFF"), null, new Rect(-180, -6, 360, 12), 6, 6); } });
            l.Add(new Thing { Depth = 30, Move = "ease", Secs = 11, Keys = new[] { new[] { 0, 1230.0, 760 }, new[] { .15, 1230.0, 760 }, new[] { .34, 1476.0, 760 }, new[] { .55, 1476.0, 760 }, new[] { .7, 1352.0, 760 }, new[] { .86, 1352.0, 760 }, new[] { 1, 1230.0, 760 } }, Draw = d => { d.DrawEllipse(Glow("#60301060"), null, new Point(0, 6), 34, 34); Dot(d, Brushes.White, 0, 0, 22); Dot(d, B("#6C5CFF"), 0, 0, 8); } });
            l.Add(new Thing { X = 440, Y = 790, Depth = 28, Draw = d => { Card(d, 250, 250, 44); d.DrawEllipse(null, P("#E8E6F6", 20), new Point(), 74, 74); d.DrawRoundedRectangle(B("#2A2850"), null, new Rect(-26, -8, 52, 15), 7.5, 7.5); } });
            l.Add(new Thing { X = 440, Y = 790, Depth = 28, Move = "spin", Amp = 1, Secs = 6, Draw = d => d.DrawGeometry(null, Pg(G(60, "#4DB5FF", "#6C5CFF"), 20), Geometry.Parse("M0,-74 A74,74 0 1 1 -64,37")) });
            l.Add(new Thing { X = 600, Y = 278, Depth = 36, Move = "bob", Amp = 11, Secs = 8, Draw = d => { Card(d, 330, 104, 52); string[] c = { "#FF5E7A", "#FFB03A", "#2FD08A", "#3E9BFF", "#7A5CFF" }; for (int i = 0; i < 5; i++) Dot(d, B(c[i]), -112 + i * 56, 0, 19); d.DrawEllipse(null, P("#FF3E9BFF", 3), new Point(56, 0), 26, 26); } });
            l.Add(new Thing { X = 900, Y = 870, Depth = 40, Move = "bob", Amp = 9, Secs = 6.5, Delay = 2, Draw = d => { var r = new Rect(-130, -40, 260, 80); Shade(d, r, 40, 40, 20, 90); d.DrawRoundedRectangle(G(20, "#7D6BFF", "#5B49F2"), null, r, 40, 40); d.DrawRoundedRectangle(G(90, "#40FFFFFF", "#00FFFFFF"), null, new Rect(-126, -36, 252, 40), 34, 34); d.DrawRoundedRectangle(Brushes.White, null, new Rect(-66, -7, 100, 14), 7, 7); d.DrawGeometry(null, P("#FFFFFF", 4), Geometry.Parse("M52,-9 L62,0 L52,9")); } });
            l.Add(new Thing { Depth = 46, Move = "ease", Secs = 7, Keys = new[] { new[] { 0, 1010.0, 896 }, new[] { .2, 1010.0, 896 }, new[] { .4, 1466.0, 352 }, new[] { .62, 1466.0, 352 }, new[] { .9, 1010.0, 896 }, new[] { 1, 1010.0, 896 } }, Draw = d => { d.PushTransform(new ScaleTransform(1.5, 1.5)); d.DrawGeometry(B("#30201050"), null, Geometry.Parse("M3,6 L3,36 L11,29 L17,42 L23,39 L17,27 L28,26 Z")); d.DrawGeometry(B("#1D1B33"), P("#FFFFFF", 2.4), Geometry.Parse("M0,0 L0,30 L8,23 L14,36 L20,33 L14,21 L25,20 Z")); d.Pop(); } }); return l;
        }

        static Point Cubic(Point a, Point b, Point c, Point d, double t) { double u = 1 - t; return new Point(u * u * u * a.X + 3 * u * u * t * b.X + 3 * u * t * t * c.X + t * t * t * d.X, u * u * u * a.Y + 3 * u * u * t * b.Y + 3 * u * t * t * c.Y + t * t * t * d.Y); }
        static List<Thing> Bezier()
        {
            var l = new List<Thing> { new Thing { Draw = d => { d.DrawRectangle(B("#F3EFE6"), null, Wide); for (int x = 0; x <= W; x += 40) d.DrawLine(P(x % 200 == 0 ? "#1C2A2440" : "#0D2A2440", 1), new Point(x, -90), new Point(x, H + 90)); for (int y = 20; y <= H; y += 40) d.DrawLine(P((y + 20) % 200 == 0 ? "#1C2A2440" : "#0D2A2440", 1), new Point(-90, y), new Point(W + 90, y)); } } };
            l.Add(new Thing { X = 1540, Y = 270, Depth = 9, Move = "bob", Amp = 8, Secs = 10, Draw = d => { Dot(d, G(60, "#FFD24A", "#FFB01F"), 0, 0, 170); } }); l.Add(new Thing { X = 330, Y = 330, Depth = 14, Move = "bob", Amp = 10, Secs = 12, Delay = 3, Draw = d => { d.PushTransform(new RotateTransform(12)); d.DrawRoundedRectangle(B("#1E1B3A"), null, new Rect(-105, -105, 210, 210), 6, 6); d.Pop(); } });
            l.Add(new Thing { X = 1610, Y = 850, Depth = 18, Move = "bob", Amp = 9, Secs = 9, Delay = 1, Draw = d => d.DrawGeometry(G(90, "#16B8A6", "#0E8F8A"), null, Geometry.Parse("M0,-125 L135,110 L-135,110 Z")) });
            Point a = new Point(330, 800), b = new Point(520, 150), c = new Point(840, 130), m = new Point(960, 540), e = new Point(1080, 950), f = new Point(1400, 960), z = new Point(1590, 330); var curve = new StreamGeometry(); using (var q = curve.Open()) { q.BeginFigure(a, false, false); q.BezierTo(b, c, m, true, true); q.BezierTo(e, f, z, true, true); } curve.Freeze();
            l.Add(new Thing { Depth = 22, Draw = d => { d.PushTransform(new TranslateTransform(10, 26)); d.DrawGeometry(null, P("#1A3A1240", 124), curve); d.Pop(); d.DrawGeometry(null, Pg(G(12, "#FF7A3D", "#FF3F6E", "#B63CF2", "#4B4DFF"), 118), curve); } });
            l.Add(new Thing { Depth = 26, Draw = d => { var k = P("#2D6BFF", 2.4); d.DrawGeometry(null, P("#FFFFFF", 5), curve); d.DrawGeometry(null, k, curve); d.DrawLine(k, a, b); d.DrawLine(k, c, e); d.DrawLine(k, f, z); foreach (var p in new[] { b, c, e, f }) d.DrawEllipse(B("#2D6BFF"), P("#FFFFFF", 3), p, 10, 10); foreach (var p in new[] { a, m, z }) d.DrawRectangle(Brushes.White, P("#2D6BFF", 3.4), new Rect(p.X - 11, p.Y - 11, 22, 22)); } });
            var way = new List<Point>(); for (int i = 0; i <= 26; i++) way.Add(Cubic(a, b, c, m, i / 26.0)); for (int i = 1; i <= 26; i++) way.Add(Cubic(m, e, f, z, i / 26.0));
            l.Add(new Thing { Depth = 26, Move = "path", Secs = 14, Keys = Along(way, .86), Draw = d => { Dot(d, B("#FFFFFF"), 0, 0, 9); Dot(d, B("#1E1B3A"), 0, 0, 5); d.PushTransform(new RotateTransform(-38)); d.PushTransform(new ScaleTransform(1.5, 1.5)); d.DrawGeometry(B("#1E1B3A"), P("#FFFFFF", 2.4), Geometry.Parse("M0,0 L13,30 C16,38 12,46 9,54 L-9,54 C-12,46 -16,38 -13,30 Z")); d.DrawRectangle(B("#FF5A4D"), P("#FFFFFF", 2.4), new Rect(-11, 56, 22, 12)); d.DrawLine(P("#FFFFFF", 2), new Point(0, 6), new Point(0, 28)); Dot(d, Brushes.White, 0, 31, 3.6); d.Pop(); d.Pop(); } });
            l.Add(new Thing { X = 960, Y = 1000, Depth = 12, Draw = d => { string[] s = { "#FF7A3D", "#FF3F6E", "#B63CF2", "#4B4DFF", "#16B8A6", "#FFC233", "#1E1B3A" }; for (int i = 0; i < 7; i++) d.DrawRoundedRectangle(B(s[i]), null, new Rect(-203 + i * 58, -21, 48, 42), 9, 9); } }); return l;
        }

        static List<Thing> Silk()
        {
            var l = new List<Thing> { new Thing { Draw = d => { d.DrawRectangle(G(50, "#070512", "#120A2C", "#0A0718"), null, Wide); d.DrawEllipse(Glow("#50FF3D8B"), null, new Point(1480, 720), 900, 480); d.DrawEllipse(Glow("#504B55FF"), null, new Point(420, 420), 900, 520); } } };
            string[][] c = { new[] { "#003C6BFF", "#805A7BFF", "#90B05CFF", "#00FF5CA8" }, new[] { "#00B04CFF", "#A0FF4F9A", "#A0FF8A5C", "#00FFC46B" }, new[] { "#0030D5FF", "#7048A8FF", "#A0E07BFF", "#00FF7FB5" } }; double[] secs = { 26, 19, 32 }, dep = { 12, 26, 40 }, go = { 90, 120, 70 };
            for (int s = 0; s < 3; s++) { int k = s; l.Add(new Thing { Depth = dep[s], Move = "drift", Amp = go[s], Secs = secs[s], Delay = s * 5, Draw = d =>
            {
                var pen = Pg(G(0, c[k][0], c[k][1], c[k][2], c[k][3]), k == 1 ? 1.5 : 1.15); int n = 46; for (int i = 0; i < n; i++)
                {
                    double u = i / (double)(n - 1); var g = new StreamGeometry(); using (var q = g.Open()) { for (int x = -320; x <= W + 320; x += 16) { double v = x / W, y = 560 + k * 34 - 40 + (250 - 330 * u) * Math.Sin(v * (3.1 + k * .5) + k * 1.9 + u * .9) + 165 * u * Math.Sin(v * (6.4 - k) + 1.3 * k + u * 1.7) + (u - .5) * 90 * Math.Cos(v * 2.4 + k); var p = new Point(x, y); if (x == -320) q.BeginFigure(p, false, false); else q.LineTo(p, true, true); } } g.Freeze(); d.PushOpacity(.35 + .65 * Math.Sin(u * Math.PI)); d.DrawGeometry(null, pen, g); d.Pop();
                }
            } }); }
            var r = new Random(77); for (int i = 0; i < 16; i++) { double z = 1.2 + r.NextDouble() * 1.8; l.Add(new Thing { X = 80 + r.NextDouble() * 1760, Y = 300 + r.NextDouble() * 520, Depth = 30, Move = "twinkle", Secs = 3 + r.NextDouble() * 4, Delay = r.NextDouble() * 6, Draw = d => Star(d, z) }); } return l;
        }
    }
}
