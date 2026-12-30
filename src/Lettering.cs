using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace AshikuOS
{
    // The user's choices for text: typeface, size, weight, spacing and kerning (System Settings > Text).
    static class Lettering
    {
        public const string Own = "ashikuOS";
        static readonly string[] list = { "Segoe UI Variable Text", "Segoe UI", "Arial", "Trebuchet MS" };
        const string Rest = "Segoe UI Variable Text, Segoe UI, Nirmala UI"; static string Folder { get { return Path.Combine(Conf.Dir, "fonts"); } }
        public static IEnumerable<string> All() { var have = new HashSet<string>(Fonts.SystemFontFamilies.Select(f => f.Source), StringComparer.OrdinalIgnoreCase); return new[] { Own }.Concat(Bundled).Concat(list.Where(z => have.Contains(z) || z.StartsWith("Segoe UI Variable") && have.Contains("Segoe UI Variable"))); }
        // Open fonts that come along: one folder in data/fonts for each, named after the font.
        static IEnumerable<string> Bundled { get { try { return Directory.GetDirectories(Folder).Where(d => Directory.GetFiles(d, "*.ttf").Length > 0).Select(d => Path.GetFileName(d)).OrderBy(z => z).ToList(); } catch { return new string[0]; } } }
        static bool Comes(string n) { return n != Own && Directory.Exists(Path.Combine(Folder, n)); }
        public static string Name { get { string n = Conf.Get("font", Own); return n == Own || Array.IndexOf(list, n) >= 0 || Comes(n) ? n : Own; } }
        public static int Step { get { return (int)Conf.Num("textsize", 0); } }
        public static int Weight { get { return (int)Conf.Num("textweight", 1); } }
        // Shares of the letter height: how much is added after every letter, and to every gap between words.
        public static double Letter { get { return Conf.Num("letter", 0); } }
        public static double Word { get { return Conf.Num("word", 0); } }
        public static double Line { get { return Conf.Num("leading", 1.2); } }
        public static bool Kern { get { return Conf.Get("kern", "1") == "1"; } }
        // Clear uses the three coloured parts of every pixel, so letters are sharp and even. Smooth softens every edge, as a Mac does.
        // Crisp uses whole pixels only, which can look stepped on a 1080p screen.
        public static readonly string[] Edges = { "Clear", "Smooth", "Crisp" };
        public static int EdgeNo { get { return Math.Max(0, Array.IndexOf(Edges, Conf.Get("edges", "Clear"))); } }
        public static void Edge(DependencyObject o) { int k = EdgeNo; TextOptions.SetTextHintingMode(o, k == 1 ? TextHintingMode.Animated : TextHintingMode.Fixed); TextOptions.SetTextRenderingMode(o, k == 0 ? TextRenderingMode.ClearType : TextRenderingMode.Grayscale); /* text always lies on something solid here, also in windows with round corners */ RenderOptions.SetClearTypeHint(o, k == 0 ? ClearTypeHint.Enabled : ClearTypeHint.Auto); }
        public static bool Spaced { get { return Name == Own || Comes(Name); } }

        public static FontFamily Family(string name, string cut)
        {
            string d = Folder; if (Comes(name)) { d = Path.Combine(d, name); if (name == Name && (Math.Abs(Letter) > .001 || Math.Abs(Word) > .001)) try { d = Spread(d, name + "_"); } catch (Exception e) { Conf.Log(e); } return new FontFamily(new Uri(d + "\\"), "./#" + name + ", " + Rest); }
            if (name != Own) return new FontFamily(name + ", " + Rest); if (!File.Exists(Path.Combine(d, "ashikuOS" + cut + "-Regular.ttf"))) return new FontFamily("Inter, " + Rest);
            if (Math.Abs(Letter) > .001 || Math.Abs(Word) > .001) try { d = Spread(Folder, ""); } catch (Exception e) { Conf.Log(e); d = Folder; } return new FontFamily(new Uri(d + "\\"), "./#ashikuOS " + cut + ", " + Rest);
        }
        public static void Reset() { foreach (var p in new[] { "font=" + Own, "textsize=0", "textweight=1", "letter=0", "word=0", "leading=1.2", "kern=1", "edges=Clear" }) { int i = p.IndexOf('='); Conf.Set(p.Substring(0, i), p.Substring(i + 1)); } }
        public static void Dress(TextBlock t) { Edge(t); if (!Kern) Typography.SetKerning(t, false); if (Line > 1.21) { t.LineStackingStrategy = LineStackingStrategy.MaxHeight; t.LineHeight = t.FontSize * Line; } }

        // This text engine has no setting for letter or word spacing, so the spacing is put into a private copy of our own font.
        static string Key { get { return Math.Round(Letter * 1000) + "_" + Math.Round(Word * 1000); } }
        static string Spread(string from, string pre)
        {
            string root = Path.Combine(Conf.Dir, "spaced"), d = Path.Combine(root, pre + Key); if (Directory.Exists(d) && Directory.GetFiles(d, "*.ttf").Length >= Directory.GetFiles(from, "*.ttf").Length) return d; Directory.CreateDirectory(d);
            foreach (string f in Directory.GetFiles(from, "*.ttf")) File.WriteAllBytes(Path.Combine(d, Path.GetFileName(f)), Respace(File.ReadAllBytes(f), Letter, Word)); return d;
        }
        public static void Tidy() { try { string root = Path.Combine(Conf.Dir, "spaced"), now = Key; if (Directory.Exists(root)) foreach (string d in Directory.GetDirectories(root)) if (!Path.GetFileName(d).EndsWith(now)) try { Directory.Delete(d, true); } catch { } } catch { } }
        static int U2(byte[] b, int i) { return b[i] << 8 | b[i + 1]; }
        static uint U4(byte[] b, int i) { return (uint)U2(b, i) << 16 | (uint)U2(b, i + 2); }
        static void P2(byte[] b, int i, int v) { b[i] = (byte)(v >> 8); b[i + 1] = (byte)v; }
        static void P4(byte[] b, int i, uint v) { P2(b, i, (int)(v >> 16)); P2(b, i + 2, (int)(v & 0xFFFF)); }
        static uint Sum(byte[] b, int at, int len) { uint s = 0; for (int i = 0; i < len; i += 4) { uint v = 0; for (int k = 0; k < 4; k++) v = v << 8 | (i + k < len ? b[at + i + k] : (uint)0); s = unchecked(s + v); } return s; }
        public static byte[] Respace(byte[] b, double letter, double word)
        {
            var at = new Dictionary<string, int>(); int n = U2(b, 4); for (int i = 0; i < n; i++) at[Encoding.ASCII.GetString(b, 12 + i * 16, 4)] = 12 + i * 16; Func<string, int> off = k => (int)U4(b, at[k] + 8); int em = U2(b, off("head") + 18), count = U2(b, off("hhea") + 34), hm = off("hmtx"), max = 0, add = (int)Math.Round(letter * em); var gaps = new HashSet<int>();
            int cm = off("cmap"); for (int i = 0; i < U2(b, cm + 2); i++)
            {
                int s = cm + (int)U4(b, cm + 8 + i * 8); if (U2(b, s) != 4) continue; int sc = U2(b, s + 6) / 2;
                foreach (int ch in new[] { 32, 160 }) for (int k = 0; k < sc; k++) { int end = U2(b, s + 14 + k * 2), st = U2(b, s + 16 + sc * 2 + k * 2), delta = U2(b, s + 16 + sc * 4 + k * 2), ra = s + 16 + sc * 6 + k * 2, ro = U2(b, ra); if (ch > end) continue; if (ch >= st) { int g = ro == 0 ? ch : U2(b, ra + ro + (ch - st) * 2); if (g != 0) gaps.Add((g + delta) & 0xFFFF); } break; }
            }
            for (int i = 0; i < count; i++) { int w = U2(b, hm + i * 4); if (w > 0) { w = Math.Max(1, w + add + (gaps.Contains(i) ? (int)Math.Round(word * em) : 0)); P2(b, hm + i * 4, w); } max = Math.Max(max, w); } P2(b, off("hhea") + 10, max);
            P4(b, off("head") + 8, 0); foreach (string t in new[] { "hmtx", "hhea", "head" }) P4(b, at[t] + 4, Sum(b, off(t), (int)U4(b, at[t] + 12))); P4(b, off("head") + 8, unchecked(0xB1B0AFBA - Sum(b, 0, b.Length))); return b;
        }
    }
}
