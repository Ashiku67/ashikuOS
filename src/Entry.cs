using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

namespace AshikuOS
{
    // The very first code. It names nothing from WPF, because merely entering a method that does loads all of it, and that takes time right after logging in.
    static class Entry
    {
        public static bool AtLogin;
        [STAThread]
        static int Main(string[] a)
        {
            bool plain = a.Length == 0 || a[0] == "--login" || a[0] == "--keep-taskbar"; if (plain)
            {
                Mutex m; bool runs = Mutex.TryOpenExisting("ashikuOS.single", out m); if (runs) m.Dispose(); else { /* ahead of the many other programs that open at the same moment */ try { Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.AboveNormal; } catch (Exception) { } if (a.Length > 0 && a[0] == "--login") { AtLogin = true; Cover.Show(); } } StartLog.Mark("first code");
                // Lets .NET prepare the code of the last start on the other processor cores.
                if (!runs) try { string d = Path.Combine(Path.GetDirectoryName(typeof(Entry).Assembly.Location), "data", "cache"); Directory.CreateDirectory(d); System.Runtime.ProfileOptimization.SetProfileRoot(d); System.Runtime.ProfileOptimization.StartProfile("start.prof"); } catch (Exception) { }
            }
            return App.Run(a);
        }
    }

    // How long each part of the last start took, in data\start.txt. Times only.
    static class StartLog
    {
        static readonly List<string> lines = new List<string>(); static bool done;
        public static void Mark(string what) { try { lock (lines) if (!done) lines.Add((DateTime.Now - Process.GetCurrentProcess().StartTime).TotalMilliseconds.ToString("0").PadLeft(7) + " ms  " + what); } catch (Exception) { } }
        public static void Save(string dir, bool last) { lock (lines) { if (done) return; done = last; try { File.WriteAllLines(Path.Combine(dir, "start.txt"), new[] { DateTime.Now.ToString("s") }); File.AppendAllLines(Path.Combine(dir, "start.txt"), lines); } catch (Exception) { } } }
    }

    // A plain black window over all screens, made with Windows itself. It is there within a moment after logging in and stays until ashikuOS has something to show.
    static class Cover
    {
        delegate IntPtr Proc(IntPtr h, uint m, IntPtr w, IntPtr l);
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct WC { public uint style; public Proc proc; public int a, b; public IntPtr inst, icon, cursor, back; public string menu, name; }
        [StructLayout(LayoutKind.Sequential)] struct MSG { public IntPtr h; public uint m; public IntPtr w, l; public uint t; public int x, y; }
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern ushort RegisterClassW(ref WC c);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr CreateWindowExW(uint ex, string cls, string name, uint style, int x, int y, int w, int h, IntPtr parent, IntPtr menu, IntPtr inst, IntPtr p);
        [DllImport("user32.dll")] static extern IntPtr DefWindowProcW(IntPtr h, uint m, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] static extern int GetMessageW(out MSG m, IntPtr h, uint a, uint b);
        [DllImport("user32.dll")] static extern IntPtr DispatchMessageW(ref MSG m);
        [DllImport("user32.dll")] static extern bool DestroyWindow(IntPtr h);
        [DllImport("user32.dll")] static extern void PostQuitMessage(int c);
        [DllImport("user32.dll")] static extern bool PostMessageW(IntPtr h, uint m, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] static extern bool UpdateWindow(IntPtr h);
        [DllImport("user32.dll")] static extern IntPtr SetTimer(IntPtr h, IntPtr id, uint ms, IntPtr f);
        [DllImport("user32.dll")] static extern int GetSystemMetrics(int i);
        [DllImport("gdi32.dll")] static extern IntPtr GetStockObject(int i);
        static IntPtr win; static volatile bool over; static Proc keep;

        public static void Show()
        {
            var up = new ManualResetEvent(false); var t = new Thread(delegate()
            {
                try
                {
                    keep = delegate(IntPtr h, uint m, IntPtr w, IntPtr l) { if (m == 0x113 || m == 0x10) { DestroyWindow(h); return IntPtr.Zero; } if (m == 2) { PostQuitMessage(0); return IntPtr.Zero; } return DefWindowProcW(h, m, w, l); };
                    var c = new WC { proc = keep, back = GetStockObject(4), name = "ashikuOS.cover" }; RegisterClassW(ref c);
                    win = CreateWindowExW(0x08000088, c.name, "ashikuOS startup", 0x90000000, GetSystemMetrics(76), GetSystemMetrics(77), GetSystemMetrics(78), GetSystemMetrics(79), IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
                    /* whatever happens, it never stays longer than this */ SetTimer(win, (IntPtr)1, 20000, IntPtr.Zero); UpdateWindow(win); up.Set(); if (over) DestroyWindow(win); MSG q; while (GetMessageW(out q, IntPtr.Zero, 0, 0) > 0) DispatchMessageW(ref q);
                }
                catch (Exception) { } finally { win = IntPtr.Zero; up.Set(); }
            }); t.IsBackground = true; t.Start(); up.WaitOne(1000);
        }
        public static void Close() { over = true; var h = win; if (h != IntPtr.Zero) PostMessageW(h, 0x10, IntPtr.Zero, IntPtr.Zero); }
    }
}
