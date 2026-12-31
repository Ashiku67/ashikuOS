using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace AshikuOS
{
    // The solar system of ashikul.info as a wallpaper: tilted orbits, the eight planets in their real order, the belt and a glowing sun.
    static partial class Scenes
    {
        const double Lean = .4; static readonly Point Sun = new Point(960, 505);
        static readonly double[] Way = { 215, 300, 390, 480, 690, 860, 1020, 1175 }, Big = { 13, 20, 22, 17, 50, 38, 29, 28 }, Lap = { 46, 68, 92, 122, 172, 220, 266, 312 }, Start = { .60, .08, .36, .86, .44, .90, .16, .70 };
        static readonly string[] Air = { "#EBCCA8", "#FFDB8F", "#6FB4FF", "#FF9A66", "#FFCC94", "#FFD18A", "#A6F0FA", "#5C93FF" };

        // A see-through colour. PushOpacity would give the same picture, but needs a layer of the full size for every single speck.
        static Brush Faint(string c, double a) { var q = Icons.C(c); var b = new SolidColorBrush(Color.FromArgb((byte)(255 * a), q.R, q.G, q.B)); b.Freeze(); return b; }

        static List<Thing> Solar()
        {
            var l = new List<Thing> { new Thing { Draw = d =>
            {
                d.DrawRectangle(G(70, "#05060F", "#04040B", "#090617"), null, Wide); d.DrawEllipse(Glow("#5A4A22B8"), null, new Point(620, 800), 760, 420); d.DrawEllipse(Glow("#40702A90"), null, new Point(860, 760), 420, 260); d.DrawEllipse(Glow("#38224FC0"), null, new Point(1560, 250), 720, 380); d.DrawEllipse(Glow("#30A03A50"), null, new Point(1380, 860), 560, 280);
                Stars(d, 8, 330, 1150, "#DDE6FF"); var r = new Random(5); for (int i = 0; i < 520; i++) { double u = r.NextDouble(), w = (r.NextDouble() + r.NextDouble() + r.NextDouble() - 1.5) * 150; var c = Faint(i % 3 == 0 ? "#FFE3C0" : "#BFD0FF", .12 + .5 * r.NextDouble()); Dot(d, c, -60 + u * 2040, 330 - 300 * u + 90 * Math.Sin(u * 3) + w, .5 + .7 * r.NextDouble()); }
            } } };
            for (int i = 0; i < 12; i++) { var r = new Random(60 + i); l.Add(new Thing { X = 60 + r.NextDouble() * 1800, Y = 50 + r.NextDouble() * 900, Move = "twinkle", Secs = 3 + r.NextDouble() * 4, Delay = r.NextDouble() * 5, Draw = d => Star(d, 1.5) }); }
            l.Add(new Thing { X = Sun.X, Y = Sun.Y, Depth = 8, Draw = d => { foreach (double q in Way) d.DrawEllipse(null, P("#34A9B8FF", 1.1), new Point(), q, q * Lean); } });
            l.Add(new Thing { X = Sun.X, Y = Sun.Y, Depth = 8, Move = "wake", Secs = 620, Draw = d => { var r = new Random(12); for (int i = 0; i < 900; i++) { double a = r.NextDouble() * Math.PI * 2, q = 583 + (r.NextDouble() + r.NextDouble() + r.NextDouble() - 1.5) * 44, s = r.NextDouble(); d.DrawEllipse(Faint(i % 3 == 0 ? "#FFD9B0" : "#A8B2D8", .2 + .6 * r.NextDouble()), null, new Point(Math.Cos(a) * q, Math.Sin(a) * q), .7 + 1.3 * s * s, (.7 + 1.3 * s * s) / Lean * .8); } } });
            // The bright trail behind each planet.
            for (int i = 0; i < 8; i++) { int k = i; l.Add(new Thing { X = Sun.X, Y = Sun.Y, Depth = 8, Move = "wake", Secs = Lap[i], Delay = Lap[i] * Start[i], Draw = d => { var c = Icons.C(Air[k]); int n = 56; for (int j = 0; j < n; j++) { double a = -j * 62.0 / n * Math.PI / 180, b = -(j + 1.1) * 62.0 / n * Math.PI / 180, f = 1 - j / (double)n; d.DrawLine(new Pen(new SolidColorBrush(Color.FromArgb((byte)(200 * f * f), c.R, c.G, c.B)), 1.4 + 1.6 * f), new Point(Math.Cos(a) * Way[k], Math.Sin(a) * Way[k]), new Point(Math.Cos(b) * Way[k], Math.Sin(b) * Way[k])); } } }); }
            l.Add(new Thing { X = Sun.X, Y = Sun.Y, Depth = 8, Draw = d => { Dot(d, Glow("#B8FF7A1E"), 0, 0, 250); Dot(d, Glow("#FFFFA83C"), 0, 0, 120); Star2(d); } });
            l.Add(new Thing { X = Sun.X, Y = Sun.Y, Depth = 8, Move = "twinkle", Secs = 7, Draw = d => { Dot(d, Glow("#90FFC36A"), 0, 0, 170); } });
            for (int i = 0; i < 8; i++)
            {
                int k = i; double r = Big[i]; Func<string, Action<DrawingContext>, Thing> t = (kind, draw) => new Thing { X = Sun.X, Y = Sun.Y, Depth = 8, Move = "orbit", Secs = Lap[k], Delay = Lap[k] * Start[k], Part = new[] { Way[k], Way[k] * Lean, .2, kind == "shade" ? 1 : 0 }, Draw = draw };
                l.Add(t("body", d => { Dot(d, Glow(Air[k].Replace("#", k == 0 ? "#28" : "#58")), 0, 0, r * 1.75); if (k == 5) Ring(d, r, true); Globe(d, k, r); }));
                l.Add(t("shade", d => { var c = Icons.C("#04040C"); var g = new RadialGradientBrush(new GradientStopCollection { new GradientStop(Color.FromArgb(0, c.R, c.G, c.B), 0), new GradientStop(Color.FromArgb(0, c.R, c.G, c.B), .42), new GradientStop(Color.FromArgb(150, c.R, c.G, c.B), .72), new GradientStop(Color.FromArgb(235, c.R, c.G, c.B), 1) }) { Center = new Point(.16, .5), GradientOrigin = new Point(.16, .5), RadiusX = .84, RadiusY = .84 }; Dot(d, g, 0, 0, r + .6); }));
                if (k == 5) l.Add(t("body", d => Ring(d, r, false)));
            }
            l.Add(new Thing { X = 1560, Y = 120, Move = "shoot", Amp = 620, Secs = 23, Delay = 9, Draw = Meteor }); return l;
        }
        static void Meteor(DrawingContext d) { d.PushTransform(new RotateTransform(-24)); d.DrawRectangle(G(0, "#FFFFFFFF", "#60A9C4FF", "#00A9C4FF"), null, new Rect(0, -1.1, 190, 2.2)); Dot(d, Glow("#C0FFFFFF"), 2, 0, 9); d.Pop(); }
        static void Star2(DrawingContext d)
        {
            const double r = 72; Dot(d, new RadialGradientBrush(new GradientStopCollection { new GradientStop(Icons.C("#FFF6D0"), 0), new GradientStop(Icons.C("#FFD066"), .45), new GradientStop(Icons.C("#FF9226"), .8), new GradientStop(Icons.C("#E85A12"), 1) }), 0, 0, r); d.PushClip(new EllipseGeometry(new Point(), r, r)); var q = new Random(3);
            for (int i = 0; i < 150; i++) { double a = q.NextDouble() * 6.283, s = Math.Sqrt(q.NextDouble()) * r, w = 5 + q.NextDouble() * 15; d.DrawEllipse(Glow(i % 2 == 0 ? "#66FFF1B8" : "#58D9480A"), null, new Point(Math.Cos(a) * s, Math.Sin(a) * s), w, w * (.5 + .5 * q.NextDouble())); } d.Pop();
        }
        static void Ring(DrawingContext d, double r, bool back)
        {
            d.PushTransform(new RotateTransform(-19)); d.PushClip(new RectangleGeometry(back ? new Rect(-r * 3, -r * 2, r * 6, r * 2) : new Rect(-r * 3, 0, r * 6, r * 2))); double[] q = { 1.36, 1.5, 1.64, 1.78, 1.98, 2.1 }; string[] c = { "#70C9A97A", "#C0E6CC9C", "#D8F3DFB4", "#B8D8BC8C", "#A8E2CCA0", "#60BFA67E" }; for (int i = 0; i < q.Length; i++) d.DrawEllipse(null, new Pen(B(c[i]), r * .115), new Point(), r * q[i], r * q[i] * .3); d.Pop(); d.Pop();
        }
        static void Globe(DrawingContext d, int k, double r)
        {
            var q = new Random(20 + k); d.PushClip(new EllipseGeometry(new Point(), r, r)); d.PushTransform(new RotateTransform(new double[] { 2, 4, 23, 25, 4, -19, 78, 28 }[k])); d.PushTransform(new ScaleTransform(r, r)); var all = new Rect(-1.1, -1.1, 2.2, 2.2);
            Action<int, string, double, double, double> spots = (n, c, lo, hi, flat) => { for (int i = 0; i < n; i++) { double a = q.NextDouble() * 6.283, s = Math.Sqrt(q.NextDouble()), w = lo + (hi - lo) * q.NextDouble(); d.DrawEllipse(B(c), null, new Point(Math.Cos(a) * s, Math.Sin(a) * s), w, w * flat); } };
            Action<string[], double> bands = (c, wave) => { int n = c.Length; for (int i = n - 1; i >= 0; i--) { double y = -1 + 2.0 * (i + 1) / n; var g = new StreamGeometry(); using (var z = g.Open()) { z.BeginFigure(new Point(-1.1, -1.2), true, true); for (int j = 0; j <= 40; j++) { double x = -1.1 + 2.2 * j / 40; z.LineTo(new Point(x, y + wave * Math.Sin(x * 9 + i * 2.1) - .10 * x * x), true, true); } z.LineTo(new Point(1.1, -1.2), true, true); } d.DrawGeometry(B(c[i]), null, g); } };
            if (k == 0) { d.DrawRectangle(B("#8D8176"), null, all); spots(26, "#30483C34", .08, .3, .8); spots(20, "#40D8CCBC", .03, .1, 1); }
            else if (k == 1) { bands(new[] { "#E9CB93", "#D8AE6C", "#F0DAA8", "#CE9F5C", "#E8C88C", "#D4A764", "#EFD6A2" }, .07); spots(22, "#28FFF3D0", .1, .34, .35); }
            else if (k == 2) { d.DrawRectangle(G(90, "#2E6FCC", "#1F57B4", "#2A68C4"), null, all); foreach (var p in new[] { new[] { -.45, -.35, .36, .26 }, new[] { -.22, .28, .22, .36 }, new[] { .42, -.3, .42, .22 }, new[] { .5, .3, .2, .17 }, new[] { -.05, -.62, .24, .1 } }) { d.DrawEllipse(B("#4F8F4A"), null, new Point(p[0], p[1]), p[2], p[3]); d.DrawEllipse(B("#90A98A52"), null, new Point(p[0] + .05, p[1] + .04), p[2] * .55, p[3] * .5); } d.DrawEllipse(B("#F2F8FF"), null, new Point(0, -1), .5, .16); d.DrawEllipse(B("#F2F8FF"), null, new Point(0, 1), .5, .14); spots(15, "#A0FFFFFF", .1, .3, .22); }
            else if (k == 3) { d.DrawRectangle(G(90, "#C96F42", "#B75A30", "#C76A3C"), null, all); spots(16, "#48703018", .12, .36, .5); spots(12, "#40F2B48A", .06, .2, .6); d.DrawEllipse(B("#F0E8E2"), null, new Point(0, -1), .36, .13); }
            else if (k == 4) { bands(new[] { "#B98E6C", "#E7D3B4", "#C08A5E", "#F1E3CB", "#D9B48A", "#A96B44", "#EFDCC0", "#C99A70", "#E6CFAE", "#AF8462" }, .022); spots(34, "#20FFFFFF", .05, .2, .22); d.DrawEllipse(B("#C2583A"), null, new Point(.34, .34), .2, .115); d.DrawEllipse(B("#D97E58"), null, new Point(.34, .34), .12, .062); }
            else if (k == 5) { bands(new[] { "#C7A878", "#E8D2A2", "#D6B985", "#F0DFB6", "#DDC190", "#CDAE7C", "#E6CF9E" }, .008); }
            else if (k == 6) { d.DrawRectangle(G(0, "#BDEBF0", "#8FD6DF", "#A9E3E9"), null, all); bands(new[] { "#30FFFFFF", "#00FFFFFF", "#24FFFFFF", "#00FFFFFF" }, .01); }
            else { bands(new[] { "#2C55C8", "#3C6BE0", "#2A50BE", "#4778EA", "#2F5AD0" }, .02); d.DrawEllipse(B("#702048A0"), null, new Point(-.25, .2), .2, .1); spots(7, "#90E6F0FF", .06, .2, .16); }
            d.Pop(); d.Pop(); d.DrawEllipse(null, new Pen(new SolidColorBrush(Color.FromArgb(110, Icons.C(Air[k]).R, Icons.C(Air[k]).G, Icons.C(Air[k]).B)), Math.Max(1, r * .09)), new Point(), r, r); d.Pop();
        }
    }
}
