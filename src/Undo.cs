using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace AshikuOS
{
    // What was done to files from ashikuOS, so that Ctrl+Z can take it back and Ctrl+Y can do it again. Nothing is ever erased for good here: undoing a copy moves the copy to the Trash.
    static class Steps
    {
        // Moves: from, to. Made: things that are there now and were not before. Gone: things now in the Trash.
        public class Step { public string Name; public List<string[]> Moves; public List<string> Made, Gone; public DateTime At; }
        static readonly List<Step> back = new List<Step>(), forth = new List<Step>(); static Thread last; public static int Busy;
        public static bool CanUndo { get { return back.Count > 0; } } public static bool CanRedo { get { return forth.Count > 0; } }
        public static string UndoName { get { return CanUndo ? "Undo " + back[back.Count - 1].Name : "Undo"; } } public static string RedoName { get { return CanRedo ? "Redo " + forth[forth.Count - 1].Name : "Redo"; } }
        public static bool There(string p) { return File.Exists(p) || Directory.Exists(p); }

        static void Work(bool wait, Action job, Action after)
        {
            var ui = Application.Current.Dispatcher; var before = wait ? last : null; Busy++;
            var t = new Thread(delegate() { try { if (before != null) before.Join(8000); job(); } catch (Exception e) { Conf.Log(e); } ui.BeginInvoke((Action)delegate { Busy--; after(); FinderWin.Changed(); App.FilesChanged(); }); }); t.SetApartmentState(ApartmentState.STA); last = t; t.Start();
        }
        static bool Any(Step s) { return s != null && (s.Moves != null && s.Moves.Count > 0 || s.Made != null && s.Made.Count > 0 || s.Gone != null && s.Gone.Count > 0); }
        static void Push(List<Step> to, Step s) { to.Add(s); if (to.Count > 60) to.RemoveAt(0); }
        public static void Did(Step s) { if (!Any(s)) return; Push(back, s); forth.Clear(); }
        // Runs something that changes files and remembers what came of it.
        public static void Do(Func<Step> job, Action done) { Step s = null; Work(false, delegate { s = job(); }, delegate { Did(s); if (done != null) done(); }); }
        public static void Undo(Action done = null) { Turn(back, forth, done); }
        public static void Redo(Action done = null) { Turn(forth, back, done); }
        static void Turn(List<Step> from, List<Step> to, Action done)
        {
            // A step that is still being carried out is waited for, so Delete and Ctrl+Z in quick succession do what one expects.
            if (Busy > 0 && last != null && last.IsAlive) { var ui = Dispatcher.CurrentDispatcher; var w = last; ThreadPool.QueueUserWorkItem(delegate { w.Join(8000); ui.BeginInvoke(DispatcherPriority.Background, (Action)delegate { Turn2(from, to, done); }); }); return; }
            Turn2(from, to, done);
        }
        static void Turn2(List<Step> from, List<Step> to, Action done)
        {
            if (from.Count == 0) { if (!App.Test) System.Media.SystemSounds.Beep.Play(); return; } var s = from[from.Count - 1]; from.RemoveAt(from.Count - 1); Step r = null;
            Work(true, delegate { r = Turned(s); }, delegate { if (Any(r)) Push(to, r); else if (!App.Test) System.Media.SystemSounds.Beep.Play(); if (done != null) done(); });
        }
        static Step Turned(Step s)
        {
            if (s.Moves != null) { var l = s.Moves.Where(m => There(m[1])).Select(m => new[] { m[1], m[0] }).ToList(); FileOps.Shift(l); return new Step { Name = s.Name, Moves = l.Where(m => There(m[1])).ToList() }; }
            if (s.Made != null) { var g = Bin(s.Made); g.Name = s.Name; return g; }
            return new Step { Name = s.Name, Made = Back(s.Gone, s.At) };
        }
        public static Step Bin(IEnumerable<string> p) { var l = p.Where(There).Select(Path.GetFullPath).ToList(); var at = DateTime.UtcNow.AddSeconds(-3); if (l.Count > 0) FileOps.Sh(3, l, null, 0x40 | 0x10 | 0x4000); return new Step { Name = "Move to Trash", Gone = l.Where(x => !There(x)).ToList(), At = at }; }

        // The Trash keeps two things for each file: "$R…" is the file itself, "$I…" says where it came from and when.
        static string Place(string root) { return Path.Combine(root, "$Recycle.Bin", System.Security.Principal.WindowsIdentity.GetCurrent().User.Value); }
        static string Origin(string info) { var b = File.ReadAllBytes(info); if (b.Length < 28) return ""; int at = BitConverter.ToInt64(b, 0) >= 2 ? 28 : 24; return Encoding.Unicode.GetString(b, at, b.Length - at).Split('\0')[0]; }
        static List<string> Back(List<string> paths, DateTime since)
        {
            var moves = new List<string[]>(); var infos = new List<string>();
            foreach (var g in paths.GroupBy(p => Path.GetPathRoot(p), StringComparer.OrdinalIgnoreCase))
            {
                string bin = Place(g.Key); if (!Directory.Exists(bin)) continue; var want = new HashSet<string>(g, StringComparer.OrdinalIgnoreCase);
                foreach (var i in new DirectoryInfo(bin).GetFiles("$I*").Where(z => z.CreationTimeUtc >= since || z.LastWriteTimeUtc >= since).OrderByDescending(z => z.CreationTimeUtc))
                    try { string o = Origin(i.FullName), r = Path.Combine(bin, "$R" + i.Name.Substring(2)); if (!want.Contains(o) || !There(r)) continue; want.Remove(o); moves.Add(new[] { r, o }); infos.Add(i.FullName); } catch (Exception e) { Conf.Log(e); }
            }
            // Always on the same disk, so this is only a change of place. If something new has taken the name meanwhile, it stays and this one gets a number.
            var ok = new List<string>(); for (int i = 0; i < moves.Count; i++) try
            {
                string r = moves[i][0], to = moves[i][1]; for (int n = 2; There(to); n++) to = Path.Combine(Path.GetDirectoryName(moves[i][1]), Path.GetFileNameWithoutExtension(moves[i][1]) + " " + n + Path.GetExtension(moves[i][1])); Directory.CreateDirectory(Path.GetDirectoryName(to));
                try { if (File.Exists(r)) File.Move(r, to); else Directory.Move(r, to); File.Delete(infos[i]); } catch (UnauthorizedAccessException) { to = moves[i][1]; Ask(r); } if (There(to)) ok.Add(to);
            }
            catch (Exception e) { Conf.Log(e); } return ok;
        }

        // A place that needs an administrator, such as the desktop shared by everyone: Windows puts it back itself and asks for permission.
        static void Ask(string r) { dynamic sh = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")); foreach (dynamic i in sh.NameSpace(10).Items()) if (string.Equals((string)i.Path, r, StringComparison.OrdinalIgnoreCase)) { i.InvokeVerb("undelete"); for (int n = 0; n < 60 && There(r); n++) Thread.Sleep(250); return; } }

        // Only for the self-test: its own files go from the Trash again.
        static void Sweep(string dir)
        {
            if (!App.Test || dir.Length < 12) return; string bin = Place(Path.GetPathRoot(dir)); foreach (var i in Directory.GetFiles(bin, "$I*")) try { if (!Origin(i).StartsWith(dir + "\\", StringComparison.OrdinalIgnoreCase)) continue; string r = Path.Combine(bin, "$R" + Path.GetFileName(i).Substring(2)); if (File.Exists(r)) File.Delete(r); else if (Directory.Exists(r)) Directory.Delete(r, true); File.Delete(i); } catch { }
        }
        public static List<string> Check(string dir, Action<int> pump, Desk desk, string deskDir)
        {
            dir = Path.GetFullPath(dir); if (deskDir != null) deskDir = Path.GetFullPath(deskDir); var o = new List<string>(); Action<string, bool> ok = (n, z) => o.Add((z ? "ok     " : "WRONG  ") + n); Action wait = delegate { pump(60); for (int i = 0; i < 100 && Busy > 0; i++) pump(20); pump(30); };
            if (Directory.Exists(dir)) Directory.Delete(dir, true); Directory.CreateDirectory(dir + "\\sub\\deep"); Func<string, string> p = n => Path.Combine(dir, n); foreach (string n in new[] { "a.txt", "b.txt", "c d.txt", "বাংলা.txt", "sub\\in.txt", "sub\\deep\\x.txt" }) File.WriteAllText(p(n), "text of " + n); Func<string, bool> good = n => File.Exists(p(n)) && File.ReadAllText(p(n)) == "text of " + n;
            FileOps.Trash(new[] { p("a.txt"), p("c d.txt"), p("বাংলা.txt"), p("sub") }); wait(); ok("four things to the Trash", !There(p("a.txt")) && !There(p("c d.txt")) && !There(p("বাংলা.txt")) && !There(p("sub")) && good("b.txt"));
            Undo(); wait(); ok("undo brings all four back, unchanged", good("a.txt") && good("c d.txt") && good("বাংলা.txt") && good("sub\\in.txt") && good("sub\\deep\\x.txt")); Redo(); wait(); ok("redo", !There(p("a.txt")) && !There(p("sub"))); Undo(); wait(); ok("undo again", good("a.txt") && good("sub\\deep\\x.txt"));
            FileOps.Trash(new[] { p("a.txt") }); Undo(); wait(); wait(); ok("delete and undo at once", good("a.txt"));
            FileOps.Trash(new[] { p("a.txt") }); wait(); File.WriteAllText(p("a.txt"), "second"); FileOps.Trash(new[] { p("a.txt") }); wait(); Undo(); wait(); ok("same name twice: the later one first", There(p("a.txt")) && File.ReadAllText(p("a.txt")) == "second"); File.Delete(p("a.txt")); Undo(); wait(); ok("then the earlier one", good("a.txt"));
            FileOps.Copy(new[] { p("a.txt"), p("b.txt") }, p("sub")); wait(); ok("copy two", There(p("sub\\a.txt")) && There(p("sub\\b.txt"))); Undo(); wait(); ok("undo copy, originals stay", !There(p("sub\\a.txt")) && !There(p("sub\\b.txt")) && good("a.txt") && good("sub\\in.txt"));
            FileOps.Copy(new[] { p("a.txt") }, dir); wait(); int n1 = Directory.GetFiles(dir).Length; Undo(); wait(); ok("duplicate in place and undo", n1 == 5 && Directory.GetFiles(dir).Length == 4 && good("a.txt"));
            FileOps.Move(new[] { p("a.txt"), p("b.txt") }, p("sub")); wait(); ok("move two", There(p("sub\\a.txt")) && !There(p("a.txt"))); Undo(); wait(); ok("undo move", good("a.txt") && good("b.txt") && !There(p("sub\\a.txt"))); Redo(); wait(); ok("redo move", There(p("sub\\b.txt"))); Undo(); wait();
            FileOps.Rename(p("a.txt"), "z.txt"); wait(); ok("rename", There(p("z.txt"))); Undo(); wait(); ok("undo rename", good("a.txt") && !There(p("z.txt")));
            string nf = FileOps.NewFolder(dir); wait(); Undo(); wait(); ok("undo new folder", nf != null && !There(nf));
            Carry.Look(p("sub"), dir + "-carry.png", pump); FinderWin.Check(dir, pump, wait, ok); if (desk != null) desk.Check(deskDir, pump, wait, ok);
            Sweep(dir); if (deskDir != null) Sweep(deskDir); Directory.Delete(dir, true); back.Clear(); forth.Clear(); return o;
        }
    }

    // The rectangle one draws with the mouse over the free part of a folder, to select everything it touches.
    class Band : Adorner
    {
        readonly ListBox lb; readonly Panel host; readonly Point a; Point b; readonly HashSet<ListBoxItem> had; readonly ScrollViewer sv; readonly DispatcherTimer roll; bool moved;
        Band(ListBox l, Panel p, Point at, bool add) : base(l)
        {
            lb = l; host = p; a = b = at; had = new HashSet<ListBoxItem>(add ? l.SelectedItems.Cast<ListBoxItem>() : new ListBoxItem[0]); DependencyObject d = p; while (d != null && !(d is ScrollViewer)) d = VisualTreeHelper.GetParent(d); sv = d as ScrollViewer;
            roll = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(30) }; roll.Tick += delegate { double y = Mouse.GetPosition(lb).Y, by = y < 12 ? y - 12 : y > lb.ActualHeight - 12 ? y - lb.ActualHeight + 12 : 0; if (by == 0 || sv == null) return; sv.ScrollToVerticalOffset(sv.VerticalOffset + Math.Max(-26, Math.Min(26, by))); To(Mouse.GetPosition(host)); };
        }
        public static void Begin(ListBox l, Point at, bool add)
        {
            var p = Host(l); var y = AdornerLayer.GetAdornerLayer(l); if (p == null || y == null) return; var z = new Band(l, p, l.TranslatePoint(at, p), add); y.Add(z); if (!z.CaptureMouse()) { y.Remove(z); return; } z.roll.Start();
            z.MouseMove += delegate(object s, MouseEventArgs e) { z.To(e.GetPosition(p)); }; z.MouseLeftButtonUp += delegate { z.ReleaseMouseCapture(); }; z.LostMouseCapture += delegate { z.roll.Stop(); y.Remove(z); };
        }
        static Panel Host(ListBox l) { var i = l.Items.Count == 0 ? null : l.Items[0] as ListBoxItem; return i == null ? null : VisualTreeHelper.GetParent(i) as Panel; }
        void To(Point p) { b = p; if (!moved && (b - a).Length < 4) return; moved = true; Take(lb, host, new Rect(a, b), had); InvalidateVisual(); }
        static void Take(ListBox l, Panel host, Rect r, HashSet<ListBoxItem> had) { foreach (ListBoxItem i in l.Items) { if (((FI)i.Tag).Head) continue; var at = i.TranslatePoint(new Point(), host); bool on = new Rect(at, i.RenderSize).IntersectsWith(r) != had.Contains(i); if (i.IsSelected != on) i.IsSelected = on; } }
        public static void Try(ListBox l, Rect r) { var h = Host(l); Take(l, h, new Rect(l.TranslatePoint(r.TopLeft, h), r.Size), new HashSet<ListBoxItem>()); }
        protected override void OnRender(DrawingContext d) { if (!moved) return; d.PushClip(new RectangleGeometry(new Rect(lb.RenderSize))); d.DrawRectangle(UI.B("#2E0A84FF"), new Pen(UI.B("#B00A84FF"), 1), new Rect(host.TranslatePoint(a, lb), host.TranslatePoint(b, lb))); d.Pop(); }
    }
}
