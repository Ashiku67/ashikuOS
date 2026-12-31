using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Threading;

namespace AshikuOS
{
    // Folders pinned to Quick access in Windows, shown under Favourites.
    static class Pins
    {
        static string F { get { return Path.Combine(Conf.Dir, "pins.txt"); } }
        public static List<string> List = Load(); static DateTime last = DateTime.MinValue; static bool busy;
        static List<string> Load() { try { return File.Exists(F) ? File.ReadAllLines(F).Where(z => z != "").ToList() : new List<string>(); } catch { return new List<string>(); } }
        // Folders the person put in the sidebar here, next to the ones from Quick access.
        static string G { get { return Path.Combine(Conf.Dir, "sidebar.txt"); } }
        public static List<string> Own = Mine(); static List<string> Mine() { try { return File.Exists(G) ? File.ReadAllLines(G).Where(z => z != "").ToList() : new List<string>(); } catch { return new List<string>(); } }
        public static void Keep(string p, bool on) { Own.RemoveAll(z => string.Equals(z, p, StringComparison.OrdinalIgnoreCase)); if (on) Own.Add(p); if (!App.Test) try { File.WriteAllLines(G, Own.ToArray()); } catch (Exception e) { Conf.Log(e); } FinderWin.Sides(); }
        public static void Refresh(Action changed)
        {
            if (busy || App.Test || (DateTime.Now - last).TotalSeconds < 15) return; busy = true; var ui = Dispatcher.CurrentDispatcher;
            var t = new Thread((ThreadStart)delegate
            {
                List<string> l = null;
                try
                {
                    l = new List<string>(); dynamic sh = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")); dynamic ns = sh.NameSpace("shell:::{679f85cb-0220-4080-b29b-5540cc05aab6}");
                    foreach (dynamic i in ns.Items()) { if (!(bool)i.IsFolder) continue; object p = i.ExtendedProperty("System.Home.IsPinned"); string d = i.Path; if (p is bool && (bool)p && Directory.Exists(d)) l.Add(d.TrimEnd('\\')); }
                }
                catch (Exception e) { l = null; Conf.Log(e); }
                ui.BeginInvoke((Action)delegate { busy = false; last = DateTime.Now; if (l == null || l.SequenceEqual(List)) return; List = l; try { File.WriteAllLines(F, l.ToArray()); } catch { } changed(); });
            }); t.SetApartmentState(ApartmentState.STA); t.IsBackground = true; t.Start();
        }
        public static IEnumerable<Place> Extra() { return List.Concat(Own).Distinct(StringComparer.OrdinalIgnoreCase).Where(p => !FinderWin.Places.Any(z => z.Path != null && string.Equals(z.Path.TrimEnd('\\'), p, StringComparison.OrdinalIgnoreCase))).Select(p => new Place { Name = p.Length <= 3 ? p : Path.GetFileName(p), Path = p, Glyph = 0xE8B7 }); }
    }

    // Lightshot lives in the Windows taskbar, which is hidden. This is the same as clicking its icon there.
    static class Lightshot
    {
        static readonly string exe = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), @"Skillbrains\lightshot\Lightshot.exe");
        public static bool Here { get { return File.Exists(exe); } }
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindow(IntPtr c, string t);
        static bool Ask() { IntPtr h = FindWindow(IntPtr.Zero, "Lightshot_Tray_Wnd"); if (h == IntPtr.Zero) return false; N.PostMessage(h, 0x47B, IntPtr.Zero, (IntPtr)0x201); return true; }
        public static void Shoot()
        {
            try { if (Ask()) return; Process.Start(new ProcessStartInfo(exe) { UseShellExecute = true }); int n = 0; var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) }; t.Tick += delegate { if (Ask() || ++n > 20) t.Stop(); }; t.Start(); } catch (Exception e) { Conf.Log(e); }
        }
    }
}
