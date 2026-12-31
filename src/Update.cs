using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Threading;

namespace AshikuOS
{
    // Looks for a new version on GitHub, once a day and only when the person said yes. This is the one place where ashikuOS uses
    // the internet by itself: it reads the public release page and fetches the installer. Nothing about the person is sent.
    // The file has to match the fingerprint GitHub gives for it, and is installed the next time ashikuOS opens, or on request.
    static class Updates
    {
        const string Api = "https://api.github.com/repos/Ashiku67/ashikuOS/releases/latest", From = "https://github.com/Ashiku67/ashikuOS/releases/download/", Name = "ashikuOS-Setup.exe";
        public const string News = "https://github.com/Ashiku67/ashikuOS/releases/latest";
        static readonly string Here = Path.GetDirectoryName(typeof(Updates).Assembly.Location); static string Folder { get { return Path.Combine(Conf.Dir, "update"); } } static string File_ { get { return Path.Combine(Folder, Name); } }
        static bool busy; static string say = ""; static DispatcherTimer timer; public static event Action Changed;

        // A copy with its source beside it is one someone builds themselves; it is never replaced.
        public static bool Built { get { return Directory.Exists(Path.Combine(Here, "src")); } }
        public static bool On { get { return Conf.Get("update", "0") == "1"; } }
        public static bool Asked { get { return Built || Conf.Get("update", "") != ""; } }
        public static bool Busy { get { return busy; } }
        static Version Mine { get { return new Version(App.Version); } }
        // The version that is waiting to be installed, or null.
        public static string Ready { get { Version v; string s = Conf.Get("updateready", ""); return !Built && Version.TryParse(s, out v) && v > Mine && File.Exists(File_) ? s : null; } }
        public static string Line { get { return say != "" ? say : Ready != null ? "Version " + Ready + " is ready" : Built ? "This copy is built from source" : Conf.Get("updatechecked", "") == "" ? "Not checked yet" : "ashikuOS is up to date"; } }

        public static void Start()
        {
            if (App.Test || Built) return; if (Ready == null) Clean(); timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(60) }; timer.Tick += delegate { timer.Interval = TimeSpan.FromHours(3); if (On && Due) Check(false); }; timer.Start();
        }
        static bool Due { get { long t; return !long.TryParse(Conf.Get("updatechecked", ""), out t) || Math.Abs((DateTime.UtcNow - new DateTime(t)).TotalHours) >= 24; } }
        public static void Set(bool on) { Conf.Set("update", on ? "1" : "0"); if (on && Due) Check(false); }
        static void Clean() { try { if (Directory.Exists(Folder)) Directory.Delete(Folder, true); } catch (Exception) { /* still in use; next time */ } if (Conf.Get("updateready", "") != "") Conf.Set("updateready", ""); }

        class Release { public string Version, Url, Hash; public long Size; }
        // loud: the person pressed the button, so say how it went.
        public static void Check(bool loud)
        {
            if (busy || Built) return; busy = true; Tell("Looking for updates…"); var ui = Dispatcher.CurrentDispatcher;
            ThreadPool.QueueUserWorkItem(delegate
            {
                Release r = null; bool got = false; string wrong = "";
                try
                {
                    ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; r = Read(Text(Api)); Version v = r == null ? null : new Version(r.Version);
                    if (v != null && v > Mine) { if (r.Version == Ready && Sound(File_, Conf.Get("updatehash", ""))) got = true; else { ui.BeginInvoke((Action)delegate { Tell("Downloading version " + r.Version + "…"); }); Fetch(r); got = true; } }
                }
                catch (WebException) { wrong = "Could not reach GitHub"; }
                catch (Exception e) { Conf.Log(e); wrong = "The update could not be used"; }
                ui.BeginInvoke((Action)delegate { busy = false; if (wrong == "" || !loud) Conf.Set("updatechecked", DateTime.UtcNow.Ticks.ToString()); if (got) { Conf.Set("updatehash", r.Hash); Conf.Set("updateready", r.Version); } Tell(loud ? wrong : ""); });
            });
        }
        static void Tell(string s) { say = s; if (Changed != null) Changed(); }

        static HttpWebRequest Ask(string url) { var q = (HttpWebRequest)WebRequest.Create(url); q.UserAgent = "ashikuOS"; q.Timeout = 20000; q.ReadWriteTimeout = 30000; return q; }
        static string Text(string url) { var q = Ask(url); q.Accept = "application/vnd.github+json"; using (var a = q.GetResponse()) using (var s = new StreamReader(a.GetResponseStream())) { var b = new char[1 << 20]; int n = s.ReadBlock(b, 0, b.Length); return new string(b, 0, n); } }
        static Release Read(string json)
        {
            var o = new System.Web.Script.Serialization.JavaScriptSerializer().DeserializeObject(json) as Dictionary<string, object>; if (o == null) return null; string tag = o["tag_name"] as string ?? ""; if (!Regex.IsMatch(tag, @"^v\d{1,4}(\.\d{1,4}){1,3}$")) return null;
            foreach (Dictionary<string, object> a in ((object[])o["assets"]).OfType<Dictionary<string, object>>())
            {
                if (a["name"] as string != Name) continue; string url = a["browser_download_url"] as string ?? "", hash = a.ContainsKey("digest") ? a["digest"] as string ?? "" : ""; if (url != From + tag + "/" + Name || !Regex.IsMatch(hash, "^sha256:[0-9a-f]{64}$")) return null;
                return new Release { Version = tag.Substring(1), Url = url, Hash = hash.Substring(7), Size = Convert.ToInt64(a["size"]) };
            }
            return null;
        }
        static bool Sound(string f, string hash) { if (!File.Exists(f)) return false; using (var s = File.OpenRead(f)) using (var h = SHA256.Create()) return BitConverter.ToString(h.ComputeHash(s)).Replace("-", "").ToLowerInvariant() == hash; }
        static void Fetch(Release r)
        {
            if (r.Size < 1 || r.Size > 100 << 20) throw new InvalidDataException("The update has an unexpected size."); Directory.CreateDirectory(Folder); string part = File_ + ".part";
            using (var a = Ask(r.Url).GetResponse()) using (var i = a.GetResponseStream()) using (var o = File.Create(part)) { var b = new byte[1 << 16]; int n; long all = 0; while ((n = i.Read(b, 0, b.Length)) > 0) { if ((all += n) > r.Size) break; o.Write(b, 0, n); } }
            Version v; if (!Sound(part, r.Hash)) { File.Delete(part); throw new InvalidDataException("The update does not match its fingerprint and was thrown away."); }
            if (!Version.TryParse(FileVersionInfo.GetVersionInfo(part).FileVersion, out v) || v.Major != new Version(r.Version).Major || v.Minor != new Version(r.Version).Minor) { File.Delete(part); throw new InvalidDataException("The update is not the version it says it is."); }
            File.Delete(File_); File.Move(part, File_);
        }

        // At the start, before anything is on screen. Each version is tried once by itself, so a failure cannot go round in circles.
        public static bool AtStart() { string v = Ready; if (v == null || !On || Conf.Get("updatetried", "") == v) return false; Conf.Set("updatetried", v); return Install(); }
        // Starts the installer; it closes ashikuOS, puts the new files in place and opens it again.
        public static bool Install()
        {
            try { if (Ready == null) return false; if (!Sound(File_, Conf.Get("updatehash", ""))) { Clean(); Tell("The update was damaged. Check again."); return false; } Process.Start(new ProcessStartInfo(File_, "--silent --update --to \"" + Here + "\"") { UseShellExecute = false, WorkingDirectory = Path.GetTempPath() }); return true; }
            catch (Exception e) { Conf.Log(e); return false; }
        }
    }
}
