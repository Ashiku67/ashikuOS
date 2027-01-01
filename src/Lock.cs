using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace AshikuOS
{
    // The picture on the Windows lock and sign-in screens. The screens themselves, and the password, stay entirely with Windows.
    static class LockScreen
    {
        static string Ours { get { return Path.Combine(Conf.Dir, "lock.jpg"); } }
        static string Before { get { return Path.Combine(Conf.Dir, "lock-before.jpg"); } }
        public static bool On { get { return Conf.Get("lock", "0") == "1"; } }

        public static BitmapSource Picture(int w, int h)
        {
            var v = new DrawingVisual(); RenderOptions.SetBitmapScalingMode(v, BitmapScalingMode.HighQuality);
            using (var d = v.RenderOpen())
            {
                var s = UI.WallFull; double k = Math.Max(w / (double)s.PixelWidth, h / (double)s.PixelHeight), iw = s.PixelWidth * k, ih = s.PixelHeight * k; d.DrawImage(s, new Rect((w - iw) / 2, (h - ih) / 2, iw, ih));
                d.DrawRectangle(new LinearGradientBrush(new GradientStopCollection { new GradientStop(Icons.C(UI.TopIsLight ? "#99000000" : "#66000000"), 0), new GradientStop(Icons.C(UI.TopIsLight ? "#59000000" : "#1A000000"), .42), new GradientStop(Icons.C("#0A000000"), .7), new GradientStop(Icons.C("#40000000"), 1) }, 90), null, new Rect(0, 0, w, h));
                var b = Icons.Logo.Bounds; double z = h * .034 / b.Height; d.PushTransform(new TranslateTransform(w / 2.0, h * .052)); d.PushTransform(new ScaleTransform(z, z)); d.PushTransform(new TranslateTransform(-b.X - b.Width / 2, -b.Y - b.Height / 2)); d.DrawGeometry(UI.B("#E6FFFFFF"), null, Icons.Logo);
            }
            var r = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32); r.Render(v); r.Freeze(); return r;
        }

        public static void Set(bool on)
        {
            if (App.Test) return; Conf.Set("lock", on ? "1" : "0"); if (on) Apply(); else if (File.Exists(Before)) Send(Before, false);
        }
        // A calm sign-in page: Windows leaves the picture sharp behind the password box, and the lock screen shows no tips, weather
        // or other widgets. The first two are switches for the whole computer, so Windows asks for permission. They are set with
        // Windows' own reg.exe; nothing of ours runs with those rights.
        const string Sys = @"SOFTWARE\Policies\Microsoft\Windows\System", Dsh = @"SOFTWARE\Policies\Microsoft\Dsh", Tips = @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", Scr = @"Software\Microsoft\Windows\CurrentVersion\Lock Screen";
        // The Windows logo and turning dots between the picture of the computer's maker and the sign-in screen. Only an administrator can read the real setting, so what was last done is remembered.
        public static bool Plain { get { return Conf.Get("plainboot", "0") == "1"; } }
        public static void SetPlain(bool on, Action done)
        {
            if (App.Test) return; string f = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "bcdedit.exe"), args = on ? "/set {globalsettings} bootuxdisabled on" : "/deletevalue {globalsettings} bootuxdisabled"; var ui = System.Windows.Threading.Dispatcher.CurrentDispatcher;
            ThreadPool.QueueUserWorkItem(delegate
            {
                bool ok = false; try { using (var p = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(f, args) { Verb = "runas", UseShellExecute = true, WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden })) ok = p.WaitForExit(20000) && p.ExitCode == 0; } catch (System.ComponentModel.Win32Exception) { /* said no */ } catch (Exception e) { Conf.Log(e); }
                ui.BeginInvoke((Action)delegate { if (ok) Conf.Set("plainboot", on ? "1" : "0"); done(); });
            });
        }
        public static bool Calm { get { try { using (var root = Microsoft.Win32.RegistryKey.OpenBaseKey(Microsoft.Win32.RegistryHive.LocalMachine, Microsoft.Win32.RegistryView.Registry64)) using (var k = root.OpenSubKey(Sys)) return k != null && Convert.ToInt32(k.GetValue("DisableAcrylicBackgroundOnLogon", 0)) == 1; } catch { return false; } } }
        // The words "Welcome" and "Restarting", and the network button in the corner.
        static readonly string[] More = { @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System|DisableStatusMessages", Sys + "|DontDisplayNetworkSelectionUI" }; public static string TestArgs = "";
        static bool Has(string m) { try { using (var root = Microsoft.Win32.RegistryKey.OpenBaseKey(Microsoft.Win32.RegistryHive.LocalMachine, Microsoft.Win32.RegistryView.Registry64)) using (var k = root.OpenSubKey(m.Split('|')[0])) return k != null && k.GetValue(m.Split('|')[1]) != null; } catch { return true; } }
        // done is called on the same thread with how things really are afterwards; the person may have said no.
        public static void SetCalm(bool on, Action<bool> done)
        {
            string s = Environment.GetFolderPath(Environment.SpecialFolder.System), reg = "\"" + Path.Combine(s, "reg.exe") + "\" ", a = "\"HKLM\\" + Sys + "\" /v DisableAcrylicBackgroundOnLogon", b = "\"HKLM\\" + Dsh + "\" /v DisableWidgetsOnLockScreen";
            // Two more, but only where nobody has set them already; those, and no others, go again when it is switched off.
            var mine = on ? More.Where(m => !Has(m)).ToArray() : More.Where(m => Conf.Get("calmmore", "").Split(',').Contains(m.Split('|')[1])).ToArray(); Func<string, string> at = m => "\"HKLM\\" + m.Split('|')[0] + "\" /v " + m.Split('|')[1]; var each = new[] { a, b }.Concat(mine.Select(at));
            string args = "/d /s /c \"" + string.Join(" & ", each.Select(x => on ? reg + "add " + x + " /t REG_DWORD /d 1 /f" : reg + "delete " + x + " /f")) + "\""; if (App.Test) { TestArgs = args; return; } var ui = System.Windows.Threading.Dispatcher.CurrentDispatcher;
            ThreadPool.QueueUserWorkItem(delegate
            {
                try { using (var p = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Path.Combine(s, "cmd.exe"), args) { Verb = "runas", UseShellExecute = true, WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden })) p.WaitForExit(20000); } catch (System.ComponentModel.Win32Exception) { /* said no */ } catch (Exception e) { Conf.Log(e); }
                bool now = Calm; if (now == on) { Own(Tips, "RotatingLockScreenOverlayEnabled", on); Own(Tips, "SubscribedContent-338387Enabled", on); Own(Scr, "LockScreenWidgetsEnabled", on); } ui.BeginInvoke((Action)delegate { if (now == on) Conf.Set("calmmore", on ? string.Join(",", mine.Select(m => m.Split('|')[1])) : ""); done(now); });
            });
        }
        // Switches one of the person's own settings off, and back to what it was.
        static void Own(string key, string name, bool off)
        {
            try { using (var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(key)) { string mem = "was-" + name; if (off) { if (Conf.Get(mem, "") == "") { object v = k.GetValue(name); Conf.Set(mem, v == null ? "none" : Convert.ToString(v)); } k.SetValue(name, 0, Microsoft.Win32.RegistryValueKind.DWord); return; } string w = Conf.Get(mem, ""); int n; if (w == "none") k.DeleteValue(name, false); else if (int.TryParse(w, out n)) k.SetValue(name, n, Microsoft.Win32.RegistryValueKind.DWord); Conf.Set(mem, ""); } } catch (Exception e) { Conf.Log(e); }
        }
        // Makes the picture if the setting is on but it was never made.
        public static void Keep() { if (On && !File.Exists(Ours)) Apply(); }
        public static void Apply()
        {
            if (App.Test || !On) return; try { var s = System.Windows.Forms.Screen.PrimaryScreen.Bounds; var e = new JpegBitmapEncoder { QualityLevel = 93 }; e.Frames.Add(BitmapFrame.Create(Picture(s.Width, s.Height))); var m = new MemoryStream(); e.Save(m); byte[] b = m.ToArray(); bool first = !File.Exists(Before); if (!first) File.WriteAllBytes(Ours, b); Send(Ours, first, b); } catch (Exception x) { Conf.Log(x); }
        }

        public static Type Rt(string name, string from) { return Type.GetType(name + ", " + from + ", ContentType=WindowsRuntime", true); }
        public static readonly string Rtw = ", System.Runtime.WindowsRuntime, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089";
        public static Task Wait(object op, Type result)
        {
            var all = Type.GetType("System.WindowsRuntimeSystemExtensions" + Rtw, true).GetMethods().Where(z => z.Name == "AsTask" && z.GetParameters().Length == 1);
            var m = result == null ? all.First(z => !z.IsGenericMethod) : all.First(z => z.IsGenericMethod && z.GetParameters()[0].ParameterType.Name == "IAsyncOperation`1").MakeGenericMethod(result);
            var t = (Task)m.Invoke(null, new[] { op }); t.Wait(15000); return t;
        }
        static void Send(string file, bool keep, byte[] write = null)
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    var ls = Rt("Windows.System.UserProfile.LockScreen", "Windows.System");
                    if (keep) try { object st = ls.GetMethod("GetImageStream").Invoke(null, null); var read = Type.GetType("System.IO.WindowsRuntimeStreamExtensions" + Rtw, true).GetMethods().First(z => z.Name == "AsStreamForRead" && z.GetParameters().Length == 1 && z.GetParameters()[0].ParameterType.Name == "IInputStream"); using (var i = (Stream)read.Invoke(null, new[] { st })) using (var o = File.Create(Before)) i.CopyTo(o); } catch (Exception e) { Conf.Log(e); }
                    if (write != null) File.WriteAllBytes(file, write);
                    var sf = Rt("Windows.Storage.StorageFile", "Windows.Storage"); var got = Wait(sf.GetMethod("GetFileFromPathAsync").Invoke(null, new object[] { file }), sf); Wait(ls.GetMethod("SetImageFileAsync").Invoke(null, new[] { got.GetType().GetProperty("Result").GetValue(got, null) }), null);
                }
                catch (Exception e) { Conf.Log(e); }
            });
        }
    }
}
