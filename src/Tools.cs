using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32.SafeHandles;

namespace AshikuOS
{
    // Everyday work with files that every computer should do: pack and unpack, duplicate, a new text file, delete for good, eject.
    static class Tools
    {
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern SafeFileHandle CreateFileW(string n, uint access, uint share, IntPtr s, uint mode, uint flags, IntPtr t);
        static string Free(string p) { string d = Path.GetDirectoryName(p), n = Path.GetFileNameWithoutExtension(p), e = Path.GetExtension(p); for (int i = 2; Steps.There(p); i++) p = Path.Combine(d, n + " " + i + e); return p; }
        static string FreeDir(string p) { string q = p; for (int i = 2; Steps.There(p); i++) p = q + " " + i; return p; }

        // Something that may take long: a small window appears after a moment, and Cancel stops it.
        static void Long(string title, Func<Func<bool>, Steps.Step> job, Action done)
        {
            bool stop = false, over = false; Window w = null; var t = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(700) };
            t.Tick += delegate { t.Stop(); if (over || App.Test) return; w = Dialogs.Busy(title, delegate { stop = true; }); }; t.Start(); string bad = null;
            Steps.Do(delegate { try { return job(() => stop); } catch (OperationCanceledException) { return null; } catch (Exception e) { Conf.Log(e); bad = e is InvalidDataException ? "This file is damaged, or it is not a ZIP archive." : e.Message; return null; } }, delegate { over = true; t.Stop(); if (w != null) w.Close(); if (bad != null && !App.Test) Dialogs.Tell("This could not be finished", bad); if (done != null) done(); });
        }

        public static void Compress(List<string> l, Action done = null)
        {
            if (l.Count == 0) return; string dir = Path.GetDirectoryName(l[0].TrimEnd('\\')), one = Path.GetFileName(l[0].TrimEnd('\\')), to = Free(Path.Combine(dir, (l.Count > 1 ? "Archive" : Directory.Exists(l[0]) ? one : Path.GetFileNameWithoutExtension(one)) + ".zip")), tmp = to + ".part";
            Long("Compressing " + (l.Count > 1 ? l.Count + " items" : "“" + one + "”") + "…", stop =>
            {
                try { using (var f = new FileStream(tmp, FileMode.CreateNew)) using (var z = new ZipArchive(f, ZipArchiveMode.Create, false, Encoding.UTF8)) foreach (string p in l) Put(z, p.TrimEnd('\\'), Path.GetFileName(p.TrimEnd('\\')), stop); File.Move(tmp, to); return new Steps.Step { Name = "Compress", Made = new List<string> { to } }; } finally { if (File.Exists(tmp)) File.Delete(tmp); }
            }, done);
        }
        static void Put(ZipArchive z, string p, string name, Func<bool> stop)
        {
            if (stop()) throw new OperationCanceledException(); if (!Directory.Exists(p)) { var e = z.CreateEntry(name, CompressionLevel.Optimal); var at = File.GetLastWriteTime(p); if (at.Year >= 1980 && at.Year < 2107) e.LastWriteTime = at; using (var i = new FileStream(p, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) using (var o = e.Open()) Pour(i, o, stop); return; }
            if ((File.GetAttributes(p) & FileAttributes.ReparsePoint) != 0) return; var l = Directory.GetFileSystemEntries(p); if (l.Length == 0) z.CreateEntry(name + "/"); foreach (string q in l) Put(z, q, name + "/" + Path.GetFileName(q), stop);
        }
        static void Pour(Stream i, Stream o, Func<bool> stop) { var b = new byte[1 << 17]; int n; while ((n = i.Read(b, 0, b.Length)) > 0) { if (stop()) throw new OperationCanceledException(); o.Write(b, 0, n); } }

        public static void Extract(string zip, Action done = null)
        {
            string to = FreeDir(Path.Combine(Path.GetDirectoryName(zip), Path.GetFileNameWithoutExtension(zip))), root = Path.GetFullPath(to) + "\\";
            Long("Opening “" + Path.GetFileName(zip) + "”…", stop =>
            {
                bool fine = false; byte[] mark = Mark(zip); try
                {
                    using (var z = ZipFile.OpenRead(zip)) { Directory.CreateDirectory(to); foreach (var e in z.Entries)
                        {
                            if (stop()) throw new OperationCanceledException(); string n = e.FullName.Replace('/', '\\'); string p = Path.GetFullPath(Path.Combine(to, n)); /* a name that leads out of the new folder is a trick */ if (!p.StartsWith(root, StringComparison.OrdinalIgnoreCase) || n.Contains(":")) throw new InvalidDataException("An unsafe name in the archive: " + e.FullName);
                            if (n.EndsWith("\\")) { Directory.CreateDirectory(p); continue; } Directory.CreateDirectory(Path.GetDirectoryName(p)); using (var i = e.Open()) using (var o = new FileStream(p, FileMode.CreateNew)) Pour(i, o, stop); try { File.SetLastWriteTime(p, e.LastWriteTime.DateTime); } catch (Exception) { } if (mark != null) Remark(p, mark);
                        } }
                    fine = true; return new Steps.Step { Name = "Extract", Made = new List<string> { to } };
                }
                finally { if (!fine && Directory.Exists(to)) Directory.Delete(to, true); }
            }, done);
        }
        // Windows writes on a download that it came from the internet and warns before running it. What is inside gets the same note.
        static byte[] Mark(string p) { try { using (var h = CreateFileW(p + ":Zone.Identifier", 0x80000000, 3, IntPtr.Zero, 3, 0, IntPtr.Zero)) { if (h.IsInvalid) return null; using (var f = new FileStream(h, FileAccess.Read)) { var b = new byte[4096]; int n = f.Read(b, 0, b.Length); return b.Take(n).ToArray(); } } } catch (Exception) { return null; } }
        static void Remark(string p, byte[] b) { try { using (var h = CreateFileW(p + ":Zone.Identifier", 0x40000000, 0, IntPtr.Zero, 2, 0, IntPtr.Zero)) if (!h.IsInvalid) using (var f = new FileStream(h, FileAccess.Write)) f.Write(b, 0, b.Length); } catch (Exception) { } }

        public static string NewText(string dir) { string p = Free(Path.Combine(dir, "untitled.txt")); try { File.WriteAllText(p, ""); Steps.Did(new Steps.Step { Name = "New Text File", Made = new List<string> { p } }); return p; } catch (Exception e) { Conf.Log(e); return null; } }
        public static void Duplicate(List<string> l) { foreach (var g in l.GroupBy(x => Path.GetDirectoryName(x))) FileOps.Copy(g, g.Key); }
        public static void Erase(List<string> l)
        {
            if (l.Count == 0) return; Dialogs.Ask(l.Count == 1 ? "Delete “" + Path.GetFileName(l[0]) + "” for good?" : "Delete " + l.Count + " items for good?", "It does not go to the Trash, and Ctrl+Z cannot bring it back.", "Delete", delegate { Steps.Do(delegate { FileOps.Sh(3, l, null, 0x10); return null; }, null); });
        }
        public static void Eject(string drive)
        {
            try { dynamic sh = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")); dynamic d = sh.NameSpace(17).ParseName(drive); if (d != null) d.InvokeVerb("Eject"); } catch (Exception e) { Conf.Log(e); }
        }

        public static List<string> Check(string dir, Action<int> pump)
        {
            var o = new List<string>(); Action<string, bool> ok = (n, v) => o.Add((v ? "ok    " : "WRONG ") + "files: " + n); Func<string, string> p = n => Path.Combine(dir, n); Action wait = delegate { pump(40); for (int i = 0; i < 200 && Steps.Busy > 0; i++) pump(20); pump(30); };
            Directory.CreateDirectory(p("box\\empty")); File.WriteAllText(p("box\\বাংলা.txt"), "hello"); File.WriteAllText(p("one.txt"), "one"); Compress(new List<string> { p("box"), p("one.txt") }); wait(); ok("compress", File.Exists(p("Archive.zip")) && !File.Exists(p("Archive.zip.part"))); Remark(p("Archive.zip"), Encoding.ASCII.GetBytes("[ZoneTransfer]\r\nZoneId=3\r\n"));
            Extract(p("Archive.zip")); wait(); ok("extract", Steps.There(p("Archive\\box\\empty")) && File.ReadAllText(p("Archive\\box\\বাংলা.txt")) == "hello" && File.ReadAllText(p("Archive\\one.txt")) == "one"); ok("the note \"from the internet\" goes along", Mark(p("Archive\\one.txt")) != null && Mark(p("one.txt")) == null); Extract(p("Archive.zip")); wait(); ok("a second time beside it", Directory.Exists(p("Archive 2"))); Steps.Undo(); wait(); ok("undo extract", !Directory.Exists(p("Archive 2")) && Directory.Exists(p("Archive")));
            using (var f = new FileStream(p("bad.zip"), FileMode.Create)) using (var z = new ZipArchive(f, ZipArchiveMode.Create)) using (var w = new StreamWriter(z.CreateEntry("../../out.txt").Open())) w.Write("x"); Extract(p("bad.zip")); wait(); ok("a name that leads outside is refused", !Directory.Exists(p("bad")) && !File.Exists(Path.Combine(dir, "..\\out.txt")) && !File.Exists(Path.Combine(dir, "..\\..\\out.txt"))); File.WriteAllText(p("no.zip"), "no zip"); Extract(p("no.zip")); wait(); ok("a damaged archive leaves nothing behind", !Directory.Exists(p("no")));
            string t = NewText(dir), t2 = NewText(dir); ok("new text file", File.Exists(t) && t2.EndsWith("untitled 2.txt")); Steps.Undo(); wait(); ok("undo new text file", !File.Exists(t2)); int c = Directory.GetFiles(dir).Length; Duplicate(new List<string> { p("one.txt") }); wait(); ok("duplicate", Directory.GetFiles(dir).Length == c + 1);
            var i1 = Info.Facts(FI.Of(p("one.txt"))); ok("info: a file", i1.Any(x => x[0] == "Kind" && x[1] == "TXT file") && i1.Any(x => x[0] == "Where" && x[1] == dir)); long n1, n2; Info.Measure(new[] { p("box"), p("one.txt") }, () => false, null, out n1, out n2); ok("info: size of a folder", n1 == 8 && n2 == 2); ok("info: a whole disk", Info.Facts(Info.Item("C:\\")).Any(x => x[0] == "Available")); Info.Flag(p("one.txt"), FileAttributes.ReadOnly, true); ok("info: lock", (File.GetAttributes(p("one.txt")) & FileAttributes.ReadOnly) != 0); Info.Flag(p("one.txt"), FileAttributes.ReadOnly, false); ok("info: unlock", (File.GetAttributes(p("one.txt")) & FileAttributes.ReadOnly) == 0);
            return o;
        }
    }
}
