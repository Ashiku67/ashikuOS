using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using Microsoft.Win32;

namespace AshikuOS
{
    // A click on a notification goes to what it is about. Every notification carries a few words that only its own app understands; they are handed to that app, just as Windows does.
    static class Reach
    {
        [StructLayout(LayoutKind.Sequential)] struct Key { public Guid F; public uint I; }
        [StructLayout(LayoutKind.Sequential)] struct Val { public ushort T, A, B, C; public IntPtr P, Q; }
        [ComImport, Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IStore { [PreserveSig] int Count(out uint n); [PreserveSig] int At(uint i, out Key k); [PreserveSig] int Get(ref Key k, out Val v); }
        [ComImport, Guid("53E31837-6600-4A81-9395-75CFFE746F94"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface ICallback { [PreserveSig] int Activate([MarshalAs(UnmanagedType.LPWStr)] string app, [MarshalAs(UnmanagedType.LPWStr)] string args, IntPtr data, uint count); }
        [ComImport, Guid("2e941141-7f97-4756-ba1d-9decde894a3d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IManager { [PreserveSig] int ActivateApplication([MarshalAs(UnmanagedType.LPWStr)] string app, [MarshalAs(UnmanagedType.LPWStr)] string args, int options, out uint pid); }
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHGetPropertyStoreFromParsingName(string n, IntPtr b, uint fl, ref Guid r, [MarshalAs(UnmanagedType.Interface)] out IStore o);
        [DllImport("ole32.dll")] static extern int PropVariantClear(ref Val v);
        [DllImport("ole32.dll")] static extern int CoCreateInstance(ref Guid c, IntPtr outer, uint ctx, ref Guid i, [MarshalAs(UnmanagedType.Interface)] out object o);
        [DllImport("ole32.dll")] static extern int CoAllowSetForegroundWindow([MarshalAs(UnmanagedType.IUnknown)] object o, IntPtr r);

        // The page of Windows' own Settings a notice is about.
        static readonly string[][] pages = { new[] { "Activat", "activation" }, new[] { "Update|Restart", "windowsupdate" }, new[] { "Bluetooth", "bluetooth" }, new[] { "Storage", "storagesense" }, new[] { "Wi-?Fi", "network-wifi" }, new[] { "Network|Internet", "network-status" }, new[] { "StartupApps", "startupapps" }, new[] { "Default", "defaultapps" }, new[] { "Notif", "notifications" }, new[] { "Display|Monitor", "display" }, new[] { "Sound|Audio", "sound" }, new[] { "Battery|Power", "powersleep" }, new[] { "Printer", "printers" }, new[] { "SignIn", "signinoptions" }, new[] { "Account", "yourinfo" }, new[] { "Camera", "privacy-webcam" }, new[] { "Microphone", "privacy-microphone" }, new[] { "Location", "privacy-location" } };
        public static string Page(string launch)
        {
            if (launch.StartsWith("ms-settings:", StringComparison.OrdinalIgnoreCase)) return launch; var m = Regex.Match(launch, "(?:^|&)page=([^&]*)", RegexOptions.IgnoreCase); string s = m.Success ? m.Groups[1].Value : launch;
            foreach (var p in pages) if (Regex.IsMatch(s, p[0], RegexOptions.IgnoreCase)) return "ms-settings:" + p[1]; return "ms-settings:";
        }
        public static bool Settings(string from) { return from.StartsWith("windows.immersivecontrolpanel", StringComparison.OrdinalIgnoreCase); }

        // A link is only followed when an app on this computer has signed up for it; never to a file or a command.
        public static string Link(string s)
        {
            var m = Regex.Match(s, "^([A-Za-z][A-Za-z0-9+.-]{1,60}):"); Uri u; if (!m.Success || s.Length > 4000 || s.Any(char.IsControl) || s.Contains("\"") || !Uri.TryCreate(s, UriKind.Absolute, out u)) return null; string k = m.Groups[1].Value.ToLowerInvariant();
            if (new[] { "file", "shell", "search", "search-ms", "ms-msdt", "ms-officecmd", "ms-appinstaller", "javascript", "vbscript", "data", "ldap", "res", "about" }.Contains(k)) return null;
            try { using (var r = Registry.ClassesRoot.OpenSubKey(k)) return r != null && r.GetValue("URL Protocol") != null ? s : null; } catch (Exception) { return null; }
        }

        static readonly Dictionary<string, Guid> doors = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
        // The part of an app that takes clicks: named in the registry, in its package, or in its Start menu shortcut.
        public static Guid Door(string id)
        {
            Guid g; lock (doors) if (doors.TryGetValue(id, out g)) return g; g = Registered(id); if (g == Guid.Empty) g = id.IndexOf('!') > 0 ? Packaged(id) : Shortcut(id); if (g != Guid.Empty) lock (doors) doors[id] = g; return g;
        }
        static Guid Registered(string id)
        {
            foreach (var root in new[] { Registry.CurrentUser, Registry.LocalMachine }) try { using (var k = root.OpenSubKey(@"Software\Classes\AppUserModelId\" + id)) { Guid g; if (k != null && Guid.TryParse(k.GetValue("CustomActivator") as string ?? "", out g)) return g; } } catch (Exception) { } return Guid.Empty;
        }
        static Guid Packaged(string id)
        {
            try
            {
                string fam = id.Substring(0, id.IndexOf('!')); int c = fam.LastIndexOf('_'); if (c < 1) return Guid.Empty;
                using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\Repository\Packages")) if (k != null) foreach (string n in k.GetSubKeyNames().Where(z => z.StartsWith(fam.Substring(0, c) + "_", StringComparison.OrdinalIgnoreCase) && z.EndsWith(fam.Substring(c), StringComparison.OrdinalIgnoreCase)))
                    using (var p = k.OpenSubKey(n)) { string f = Path.Combine(p.GetValue("PackageRootFolder") as string ?? "", "AppxManifest.xml"); if (!File.Exists(f)) continue; var m = Regex.Match(File.ReadAllText(f), "ToastActivatorCLSID\\s*=\\s*\"([^\"]+)\""); Guid g; if (m.Success && Guid.TryParse(m.Groups[1].Value, out g)) return g; }
            }
            catch (Exception) { } return Guid.Empty;
        }
        static Guid Shortcut(string id)
        {
            foreach (var d in new[] { Environment.SpecialFolder.Programs, Environment.SpecialFolder.CommonPrograms }) try
                {
                    foreach (string f in Directory.GetFiles(Environment.GetFolderPath(d), "*.lnk", SearchOption.AllDirectories))
                    {
                        IStore s; var r = typeof(IStore).GUID; if (SHGetPropertyStoreFromParsingName(f, IntPtr.Zero, 0, ref r, out s) != 0 || s == null) continue;
                        try
                        {
                            var k = new Key { F = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"), I = 5 }; Val v; if (s.Get(ref k, out v) != 0) continue; string a = v.T == 31 ? Marshal.PtrToStringUni(v.P) : ""; PropVariantClear(ref v); if (!string.Equals(a, id, StringComparison.OrdinalIgnoreCase)) continue;
                            k.I = 26; if (s.Get(ref k, out v) != 0) continue; var g = v.T == 72 ? (Guid)Marshal.PtrToStructure(v.P, typeof(Guid)) : Guid.Empty; PropVariantClear(ref v); if (g != Guid.Empty) return g;
                        }
                        finally { Marshal.ReleaseComObject(s); }
                    }
                }
                catch (Exception) { } return Guid.Empty;
        }

        // Says whether the app took it. May wait for a program to start, so never call it where the screen is drawn.
        static bool Hand(Note n)
        {
            object o = null; try
            {
                var g = Door(n.From); if (g != Guid.Empty) { var i = typeof(ICallback).GUID; if (CoCreateInstance(ref g, IntPtr.Zero, 4, ref i, out o) == 0 && o != null) { CoAllowSetForegroundWindow(o, IntPtr.Zero); return ((ICallback)o).Activate(n.From, n.Launch, IntPtr.Zero, 0) >= 0; } }
                if (n.From.IndexOf('!') < 1) return false; o = Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("45BA127D-10A8-46EA-8AB7-56EA9078943C"))); CoAllowSetForegroundWindow(o, IntPtr.Zero); uint pid; return ((IManager)o).ActivateApplication(n.From, n.Launch, 0, out pid) >= 0;
            }
            catch (Exception e) { Conf.Log(e); return false; }
            finally { if (o != null) Marshal.ReleaseComObject(o); }
        }

        public static void Go(Note n, Action otherwise)
        {
            string to = Settings(n.From) ? Page(n.Launch) : n.Kind == "protocol" ? Link(n.Launch) : null; N.AllowSetForegroundWindow(-1);
            if (to != null) { try { Process.Start(new ProcessStartInfo(to) { UseShellExecute = true }); return; } catch (Exception e) { Conf.Log(e); } otherwise(); return; }
            if (n.Launch == "" || n.Kind == "protocol" || n.Kind == "background") { otherwise(); return; }
            // An app that does not answer within six seconds is simply opened, once.
            var ui = System.Windows.Threading.Dispatcher.CurrentDispatcher; int done = 0; Action<bool> end = ok => { if (Interlocked.Exchange(ref done, 1) == 0 && !ok) ui.BeginInvoke(otherwise); };
            var t = new Thread(delegate() { end(Hand(n)); }) { IsBackground = true }; t.SetApartmentState(ApartmentState.MTA); t.Start(); ThreadPool.QueueUserWorkItem(delegate { if (!t.Join(6000)) end(false); });
        }

        public static void Check(Action<string, bool> ok)
        {
            var p = Notes.Parse("<toast launch='a=1&amp;b=2' activationType='Protocol'><visual><binding><text>x</text></binding></visual></toast>"); ok("what a click is for is read", p.Launch == "a=1&b=2" && p.Kind == "protocol"); ok("without it, nothing is made up", Notes.Parse("<toast><visual/></toast>").Launch == "");
            ok("licence notice opens Activation", Page("page=SettingsPageActivate&target=SystemSettings_Activation_KMSRemainingDays") == "ms-settings:activation"); ok("unknown page opens Settings", Page("page=Something") == "ms-settings:" && Page("") == "ms-settings:"); ok("ready-made page is kept", Page("ms-settings:sound") == "ms-settings:sound");
            ok("links to files and commands are refused", new[] { "file:///C:/Windows/notepad.exe", "C:\\Windows\\notepad.exe", "notepad.exe", "shell:startup", "search-ms:query=x", "javascript:alert(1)", "ms-msdt:/id", "nobody-has-this-one:x", "http:\"x\" y", "" }.All(s => Link(s) == null)); ok("web link is allowed", Link("https://example.com/a?b=1") != null);
            ok("unknown app has no door", Door("Nobody.Here") == Guid.Empty && Door("Nobody_0000000000000!App") == Guid.Empty);
        }
    }
}
