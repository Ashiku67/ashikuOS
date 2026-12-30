using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace AshikuOS
{
    static class Feel
    {
        // Wheel scrolling that glides to a stop.
        public static void Glide(Control host)
        {
            ScrollViewer sv = null; double goal = 0, at = 0; bool run = false; var sw = new Stopwatch(); EventHandler f = null;
            f = delegate
            {
                double dt = Math.Min(.05, sw.Elapsed.TotalSeconds); sw.Restart(); at += (goal - at) * (1 - Math.Exp(-dt * 13)); if (Math.Abs(goal - at) < .4) { at = goal; run = false; CompositionTarget.Rendering -= f; }
                sv.ScrollToVerticalOffset(at);
            };
            host.PreviewMouseWheel += delegate(object s, MouseWheelEventArgs e)
            {
                if (sv == null) sv = Find(host); if (sv == null) return; e.Handled = true; if (!run) at = goal = sv.VerticalOffset; goal = Math.Max(0, Math.Min(sv.ScrollableHeight, goal - e.Delta * 1.15)); if (!run) { run = true; sw.Restart(); CompositionTarget.Rendering += f; }
            };
        }
        static ScrollViewer Find(DependencyObject d) { if (d is ScrollViewer) return (ScrollViewer)d; for (int i = 0; i < VisualTreeHelper.GetChildrenCount(d); i++) { var r = Find(VisualTreeHelper.GetChild(d, i)); if (r != null) return r; } return null; }

        // Click the wallpaper to clear every window away; click again to bring them back.
        static List<IntPtr> away;
        public static void Reveal()
        {
            if (away != null) { var l = away; away = null; if (!l.Any(h => U.IsWindow(h) && !N.IsIconic(h))) { for (int i = l.Count - 1; i >= 0; i--) if (U.IsWindow(l[i]) && N.IsIconic(l[i])) N.ShowWindowAsync(l[i], 9); return; } }
            var w = Apps.Windows().Where(z => !N.IsIconic(z.H)).Select(z => z.H).ToList(); if (w.Count == 0) return; away = w; foreach (var h in w) N.ShowWindowAsync(h, 7);
        }

        static class U { [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr h); }
        [StructLayout(LayoutKind.Sequential)] struct RB { public int cb; public long size, n; }
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHQueryRecycleBin(string root, ref RB i);
        public static bool TrashFull() { var i = new RB { cb = Marshal.SizeOf(typeof(RB)) }; return SHQueryRecycleBin(null, ref i) == 0 && i.n > 0; }

        // Moves a pretend pointer along the Dock and reports how evenly the frames arrive.
        public static void Measure()
        {
            var o = new List<string>(); Run(o, "dock", 2, t => App.Dock.Sweep(t), delegate { App.Dock.Sweep(-1); App.Launchpad(); Run(o, "launchpad", 1, t => { }, delegate { App.Launchpad(); Buttons(o); }); });
        }
        // Presses the yellow and red buttons of the About window the way a click does, and notes what happened.
        static void Buttons(List<string> o)
        {
            var w = Dialogs.About(); IntPtr h = new System.Windows.Interop.WindowInteropHelper(w).Handle; bool closed = false; w.Closed += delegate { closed = true; };
            Later(700, delegate { o.Add("yellow stops the drag: " + Press(w, 1)); Later(1200, delegate { o.Add("minimised: " + N.IsIconic(h) + ", in Dock: " + App.Dock.Items.Any(i => i.Min == h)); Genie.Restore(h); Later(1200, delegate { o.Add("back: " + !N.IsIconic(h)); o.Add("red stops the drag: " + Press(w, 0)); Later(400, delegate { o.Add("closed: " + closed); File.WriteAllLines(Path.Combine(Conf.Dir, "perf.txt"), o); }); }); }); });
        }
        static bool Press(Window w, int k)
        {
            var l = ((Grid)w.Content).Children.OfType<StackPanel>().Last().Children[k]; bool stop = false; foreach (var ev in new[] { UIElement.MouseLeftButtonDownEvent, UIElement.MouseLeftButtonUpEvent }) { var e = new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = ev }; l.RaiseEvent(e); if (ev == UIElement.MouseLeftButtonDownEvent) stop = e.Handled; } return stop;
        }
        static void Later(int ms, Action a) { var t = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) }; t.Tick += delegate { t.Stop(); a(); }; t.Start(); }
        static void Run(List<string> o, string name, double secs, Action<double> step, Action done)
        {
            var sw = Stopwatch.StartNew(); double last = 0; var gaps = new List<double>(); TimeSpan seen = TimeSpan.MinValue; EventHandler f = null;
            f = delegate(object s, EventArgs e) { var rt = ((RenderingEventArgs)e).RenderingTime; if (rt == seen) return; seen = rt; double t = sw.Elapsed.TotalMilliseconds; gaps.Add(t - last); last = t; if (t > secs * 1000) { CompositionTarget.Rendering -= f; gaps.Sort(); o.Add(name + ": " + (gaps.Count / (t / 1000)).ToString("0") + " fps, 95% under " + gaps[(int)(gaps.Count * .95)].ToString("0") + " ms, worst " + gaps.Last().ToString("0") + " ms"); done(); } else step(t / 1000 / secs); };
            CompositionTarget.Rendering += f;
        }
    }

    // Icons exported from the user's own Mac, matched to the nearest app here.
    static class MacIcons
    {
        static readonly string[] pairs = { "Notes=Notepad|Sticky Notes", "App Store=Microsoft Store", "System Settings=Settings", "System Preferences=Settings", "Terminal=Terminal|Windows Terminal|Command Prompt", "Apps=Launchpad", "Launchpad=Launchpad", "Music=Media Player|Windows Media Player", "Photo Booth=Camera", "Activity Monitor=Task Manager|Resource Monitor", "Voice Memos=Sound Recorder|Voice Recorder", "Photos=Photos|Microsoft Photos", "Mail=Mail|Outlook|Outlook (new)", "Calendar=Calendar|Outlook Calendar", "Clock=Clock|Alarms & Clock", "Weather=Weather|MSN Weather", "Contacts=People", "Disk Utility=Disk Cleanup|Defragment and Optimize Drives", "Screenshot=Snipping Tool", "Font Book=Character Map", "Reminders=Microsoft To Do|To Do", "iPhone Mirroring=Phone Link", "Google Chrome=Google Chrome|Chrome", "Maps=Maps|Windows Maps", "Calculator=Calculator" };
        public static int Import(string file)
        {
            string dir = Path.Combine(Conf.Dir, "icons"); Directory.CreateDirectory(dir); int n = 0; var all = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
            if (file.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) using (var z = ZipFile.OpenRead(file)) foreach (var e in z.Entries) { if (!e.Name.EndsWith(".png", StringComparison.OrdinalIgnoreCase) || e.Name.StartsWith("._") || e.Length > 8000000) continue; using (var m = new MemoryStream()) using (var s = e.Open()) { s.CopyTo(m); all[Path.GetFileNameWithoutExtension(e.Name)] = m.ToArray(); } }
            else foreach (string p in Directory.GetFiles(Path.GetDirectoryName(file), "*.png")) all[Path.GetFileNameWithoutExtension(p)] = File.ReadAllBytes(p);
            foreach (var kv in all)
            {
                var to = pairs.Where(p => p.StartsWith(kv.Key + "=", StringComparison.OrdinalIgnoreCase)).SelectMany(p => p.Substring(p.IndexOf('=') + 1).Split('|')).ToList(); if (to.Count == 0) to.Add(kv.Key);
                foreach (string t in to) { string name = string.Concat(t.Split(Path.GetInvalidFileNameChars())); File.WriteAllBytes(Path.Combine(dir, name + ".png"), kv.Value); } n++;
            }
            return n;
        }
        public static void Pick()
        {
            var f = new Microsoft.Win32.OpenFileDialog { Title = "Choose ashikuOS-icons.zip from your Mac", Filter = "Icons from a Mac|*.zip;*.png" }; if (f.ShowDialog() != true) return;
            try { int n = Import(f.FileName); Refresh(); Dialogs.Ask("Icons imported", n + " icons were copied from your Mac.", "OK", delegate { }); } catch (Exception e) { Conf.Log(e); Dialogs.Ask("Import failed", "That file could not be read.", "OK", delegate { }); }
        }
        public static void Refresh() { FileIcons.Reset(); foreach (var a in Apps.All.Concat(App.Dock.Items.Where(i => i.App != null && i.Min == IntPtr.Zero).Select(i => i.App)).Distinct()) { a.Icon = null; } foreach (var i in App.Dock.Items) if (i.App != null && i.Min == IntPtr.Zero) { Apps.Icon(i.App, true); App.Dock.Redraw(i.App); } App.Restyle(); }
    }
}
