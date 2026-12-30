using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Threading;

namespace AshikuOS
{
    // When another app or Win+E opens a folder in File Explorer, show it in our Finder instead.
    static class Adopt
    {
        static readonly HashSet<IntPtr> seen = new HashSet<IntPtr>(); static DateTime allow = DateTime.MinValue; static dynamic shell;
        public static bool On { get { return Conf.Get("adopt", "1") == "1"; } }
        public static void Explorer(string args) { allow = DateTime.Now.AddSeconds(5); Process.Start("explorer.exe", args); }
        public static void Known() { foreach (var w in Apps.Windows()) if (N.Class(w.H) == "CabinetWClass") seen.Add(w.H); }
        public static void Shown(IntPtr h)
        {
            if (seen.Contains(h) || N.Class(h) != "CabinetWClass") return; seen.Add(h); if (!On || DateTime.Now < allow || !FinderWin.Ready) return; int n = 0; var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(60) };
            t.Tick += delegate
            {
                try { if (++n > 40) { t.Stop(); return; } string sel, p = Where(h, out sel); if (p == null) return; t.Stop(); if (p == "") return; FinderWin.Open(p, sel); N.PostMessage(h, 0x10, IntPtr.Zero, IntPtr.Zero); }
                catch (Exception) { /* Explorer is still starting; try again on the next tick */ }
            }; t.Start();
        }
        // null: not known yet. Empty: a place only Explorer can show, so leave it alone.
        static string Where(IntPtr h, out string sel)
        {
            sel = null; if (shell == null) shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
            foreach (dynamic w in shell.Windows())
            {
                if (w == null || (long)w.HWND != (long)h) continue; dynamic doc = w.Document; if (doc == null) return null; string p = doc.Folder.Self.Path; dynamic s = doc.SelectedItems(); if (s != null && s.Count == 1) sel = s.Item(0).Path;
                if (p.StartsWith("::{F874310E", StringComparison.OrdinalIgnoreCase) || p.StartsWith("::{20D04FE0", StringComparison.OrdinalIgnoreCase)) return Environment.GetFolderPath(Environment.SpecialFolder.UserProfile); return Directory.Exists(p) ? p : "";
            }
            return null;
        }
    }
}
