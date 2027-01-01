using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using System.Xml;

namespace AshikuOS
{
    class Note { public long Order; public string From = "", Title = "", Text = "", Picture = "", Tag = "", Launch = "", Kind = ""; public DateTime At; public bool Silent, Progress; }

    // Reads the list of notifications Windows keeps on this computer. It is only read, never written, and nothing leaves the computer.
    static class Notes
    {
        [DllImport("winsqlite3.dll")] static extern int sqlite3_open_v2(byte[] f, out IntPtr db, int fl, IntPtr v);
        [DllImport("winsqlite3.dll")] static extern int sqlite3_close(IntPtr db);
        [DllImport("winsqlite3.dll")] static extern int sqlite3_busy_timeout(IntPtr db, int ms);
        [DllImport("winsqlite3.dll")] static extern int sqlite3_prepare_v2(IntPtr db, byte[] q, int n, out IntPtr st, IntPtr t);
        [DllImport("winsqlite3.dll")] static extern int sqlite3_step(IntPtr st);
        [DllImport("winsqlite3.dll")] static extern int sqlite3_finalize(IntPtr st);
        [DllImport("winsqlite3.dll")] static extern IntPtr sqlite3_column_blob(IntPtr st, int i);
        [DllImport("winsqlite3.dll")] static extern int sqlite3_column_bytes(IntPtr st, int i);
        [DllImport("winsqlite3.dll")] static extern long sqlite3_column_int64(IntPtr st, int i);
        [DllImport("ntdll.dll")] static extern int NtQueryWnfStateData(ref ulong n, IntPtr t, IntPtr s, out uint stamp, byte[] b, ref int size);

        static readonly object gate = new object(); static List<Note> all = new List<Note>(); static Dictionary<string, int> badges = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        static readonly Dictionary<string, long> seen = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase), gone = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase); static long floor = -1; static bool stop, dirty; static Thread th;
        public static bool Quiet { get { return Conf.Get("notequiet", "0") == "1"; } }
        public static bool Banners { get { return Conf.Get("notebanner", "1") == "1"; } }
        public static bool Badges { get { return Conf.Get("notebadge", "1") == "1"; } }
        public static bool Working { get; private set; }

        // Windows shows its own banners unless its "Do not disturb" is on. Two for one message would be a mess, so then ours stay away.
        public static bool WindowsShows { get { try { ulong n = 0xD83063EA3BF1C75UL; var b = new byte[64]; int z = b.Length; uint st; return NtQueryWnfStateData(ref n, IntPtr.Zero, IntPtr.Zero, out st, b, ref z) != 0 || z < 4 || BitConverter.ToInt32(b, 0) == 0; } catch { return true; } } }

        static string StateFile { get { return System.IO.Path.Combine(Conf.Dir, "notes.txt"); } }
        static void LoadState()
        {
            try { if (File.Exists(StateFile)) foreach (string l in File.ReadAllLines(StateFile)) { var p = l.Split('\t'); long v; if (p.Length != 3 || !long.TryParse(p[1], out v)) continue; if (p[0] == "from") floor = v; else if (p[0] == "seen") seen[p[2]] = v; else if (p[0] == "gone") gone[p[2]] = v; } } catch (Exception e) { Conf.Log(e); }
        }
        static void SaveState() { if (App.Test) return; try { lock (gate) File.WriteAllLines(StateFile, new[] { "from\t" + floor + "\t" }.Concat(seen.Select(k => "seen\t" + k.Value + "\t" + k.Key)).Concat(gone.Select(k => "gone\t" + k.Value + "\t" + k.Key)).ToArray()); } catch (Exception e) { Conf.Log(e); } }

        public static void Start() { if (App.Test || th != null) return; LoadState(); th = new Thread(Watch) { IsBackground = true, Priority = ThreadPriority.BelowNormal }; th.Start(); }
        public static void Stop() { stop = true; }

        static byte[] U(string s) { return Encoding.UTF8.GetBytes(s + "\0"); }
        static string Txt(IntPtr st, int i) { int n = sqlite3_column_bytes(st, i); if (n <= 0) return ""; var p = sqlite3_column_blob(st, i); if (p == IntPtr.Zero) return ""; var b = new byte[n]; Marshal.Copy(p, b, 0, n); return Encoding.UTF8.GetString(b); }
        static bool Each(IntPtr db, string q, Action<IntPtr> row) { IntPtr st; if (sqlite3_prepare_v2(db, U(q), -1, out st, IntPtr.Zero) != 0) return false; int c; try { while ((c = sqlite3_step(st)) == 100) row(st); } finally { sqlite3_finalize(st); } return c == 101; }

        static void Watch()
        {
            string f = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\Windows\Notifications\wpndatabase.db"); IntPtr db = IntPtr.Zero; long ver = -1, last = -1; int bad = 0;
            while (!stop)
            {
                try
                {
                    if (db == IntPtr.Zero) { if (!File.Exists(f) || sqlite3_open_v2(U(f), out db, 1, IntPtr.Zero) != 0) { if (db != IntPtr.Zero) sqlite3_close(db); db = IntPtr.Zero; throw new IOException("The notification list of Windows could not be opened"); } sqlite3_busy_timeout(db, 400); ver = -1; }
                    // One small number that changes when Windows has written something, so the list itself is only read when needed.
                    long v = -2; if (!Each(db, "pragma data_version", s => v = sqlite3_column_int64(s, 0))) throw new IOException("The notification list of Windows could not be read");
                    if (v != ver) { List<Note> l; Dictionary<string, int> b; if (Read(db, out l, out b)) { ver = v; bad = 0; long from = last; last = Math.Max(last, l.Count == 0 ? 0 : l.Max(x => x.Order)); Take(l, b, from); } }
                }
                catch (DllNotFoundException) { return; }
                catch (Exception e) { if (bad++ == 0) Conf.Log(e); if (db != IntPtr.Zero) { sqlite3_close(db); db = IntPtr.Zero; } Thread.Sleep(Math.Min(60, 5 * bad) * 1000); }
                Thread.Sleep(App.Light ? 1500 : 600);
            }
            if (db != IntPtr.Zero) sqlite3_close(db);
        }

        static readonly Dictionary<long, Note> known = new Dictionary<long, Note>();
        static bool Read(IntPtr db, out List<Note> l, out Dictionary<string, int> b)
        {
            var list = new List<Note>(); var marks = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase); l = list; b = marks; var need = new List<long>(); var have = new HashSet<long>();
            if (!Each(db, "select n.[Order] from Notification n where n.Type='toast'", s => { long o = sqlite3_column_int64(s, 0); have.Add(o); if (!known.ContainsKey(o)) need.Add(o); })) return false;
            foreach (long o in known.Keys.Where(x => !have.Contains(x)).ToList()) known.Remove(o);
            for (int i = 0; i < need.Count; i += 200) if (!Each(db, "select n.[Order], h.PrimaryId, n.Payload, n.ArrivalTime, n.Tag from Notification n join NotificationHandler h on h.RecordId=n.HandlerId where n.[Order] in (" + string.Join(",", need.Skip(i).Take(200)) + ")", s =>
            {
                var n = Parse(Txt(s, 2)); n.Order = sqlite3_column_int64(s, 0); n.From = Txt(s, 1); n.Tag = Txt(s, 4); try { n.At = DateTime.FromFileTimeUtc(sqlite3_column_int64(s, 3)).ToLocalTime(); } catch { n.At = DateTime.Now; } known[n.Order] = n;
            })) return false;
            if (!Each(db, "select h.PrimaryId, n.Payload from Notification n join NotificationHandler h on h.RecordId=n.HandlerId where n.Type='badge'", s => { var m = Regex.Match(Txt(s, 1), "value\\s*=\\s*[\"']([^\"']*)"); if (!m.Success) return; int k; marks[Txt(s, 0)] = int.TryParse(m.Groups[1].Value, out k) ? Math.Max(0, k) : m.Groups[1].Value == "none" ? 0 : -1; })) return false;
            list.AddRange(known.Values.Where(n => n.Title != "" || n.Text != "").OrderByDescending(n => n.Order)); return true;
        }

        public static Note Parse(string xml)
        {
            var n = new Note(); try
            {
                var d = new XmlDocument { XmlResolver = null }; using (var r = XmlReader.Create(new StringReader(xml.TrimStart('\uFEFF')), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null })) d.Load(r);
                var t = d.SelectNodes("/toast/visual/binding[1]//text[not(@placement='attribution')]").Cast<XmlNode>().Select(x => Regex.Replace(x.InnerText, "\\s+", " ").Trim()).Where(x => x != "" && !x.StartsWith("ms-resource:")).ToList();
                if (t.Count > 0) n.Title = Cut(t[0], 120); if (t.Count > 1) n.Text = Cut(string.Join("\n", t.Skip(1).Take(4)), 400);
                var w = d.SelectSingleNode("/toast/@launch"); if (w != null) n.Launch = w.Value; w = d.SelectSingleNode("/toast/@activationType"); if (w != null) n.Kind = w.Value.ToLowerInvariant();
                var a = d.SelectSingleNode("/toast/audio/@silent"); n.Silent = a != null && a.Value.ToLowerInvariant() == "true"; n.Progress = d.SelectSingleNode("//progress") != null;
                // Only pictures that are already on this computer; one on the internet would tell somebody that you got the message.
                var p = d.SelectSingleNode("//image[@placement='appLogoOverride']/@src"); if (p != null) { string s = p.Value; if (s.StartsWith("file:///", StringComparison.OrdinalIgnoreCase)) s = Uri.UnescapeDataString(s.Substring(8)); if (Regex.IsMatch(s, "^[A-Za-z]:[\\\\/]")) n.Picture = s.Replace('/', '\\'); }
            }
            catch (XmlException) { } return n;
        }
        static string Cut(string s, int n) { return s.Length <= n ? s : s.Substring(0, n).TrimEnd() + "…"; }

        static void Take(List<Note> l, Dictionary<string, int> b, long from)
        {
            Working = true; bool first = from < 0; lock (gate) { all = l; badges = b; if (floor < 0) { floor = l.Count == 0 ? 0 : l.Max(x => x.Order); dirty = true; } } if (dirty) { dirty = false; SaveState(); }
            var fresh = first ? new List<Note>() : l.Where(n => n.Order > from).OrderBy(n => n.Order).ToList(); var d = Application.Current == null ? null : Application.Current.Dispatcher; if (d == null) return;
            d.BeginInvoke((Action)delegate { try { foreach (var n in fresh) Arrive(n); App.Soon(); } catch (Exception e) { Conf.Log(e); } });
        }

        static readonly Dictionary<string, DateTime> told = new Dictionary<string, DateTime>();
        static void Arrive(Note n)
        {
            if (Quiet || !Banners || Muted(n.From) || WindowsShows || App.Filled) return;
            // A download that counts up, or the same words twice in a row, is announced once.
            string k = n.From + "|" + (n.Progress ? n.Tag : n.Title + "|" + n.Text); DateTime t; if (told.TryGetValue(k, out t) && (DateTime.Now - t).TotalSeconds < (n.Progress ? 600 : 3)) return; if (told.Count > 200) told.Clear(); told[k] = DateTime.Now;
            Banner.Show(n); if (!n.Silent && Conf.Get("notesound", "1") == "1") Ding.Play();
        }

        // ---- which app a notification belongs to
        static readonly Dictionary<string, AppInfo> owner = new Dictionary<string, AppInfo>(StringComparer.OrdinalIgnoreCase);
        public static AppInfo Of(string id)
        {
            AppInfo a; if (owner.TryGetValue(id, out a)) return a; if (Apps.All.Count == 0) return new AppInfo { Id = id, Name = id };
            a = Apps.All.FirstOrDefault(x => string.Equals(x.Id, id, StringComparison.OrdinalIgnoreCase)); int q = id.IndexOf('!');
            if (a == null && q > 0) a = Apps.All.FirstOrDefault(x => x.Id.StartsWith(id.Substring(0, q + 1), StringComparison.OrdinalIgnoreCase));
            if (a == null)
            {
                string name = ""; foreach (string r in new[] { @"Software\Classes\AppUserModelId\" + id }) foreach (var root in new[] { Microsoft.Win32.Registry.CurrentUser, Microsoft.Win32.Registry.LocalMachine }) try { using (var k = root.OpenSubKey(r)) if (k != null && name == "") name = k.GetValue("DisplayName") as string ?? ""; } catch { }
                if (name == "" || name.StartsWith("ms-resource") || name.StartsWith("@")) { string s = q > 0 ? id.Substring(0, q) : id; s = Regex.Replace(s, "_[a-z0-9]{13}$", ""); var p = s.Split('.').Where(x => x.Length > 2 && !Regex.IsMatch(x, "^(com|Toasts?|UI|Notification|Manager|Windows|SystemToast)$", RegexOptions.IgnoreCase)).ToList(); name = s.StartsWith("Windows.") || s.StartsWith("NotifyIcon") || s.StartsWith("{") ? "Windows" : p.Count == 0 ? s : p[p.Count > 1 && q > 0 ? 1 : 0]; }
                a = Apps.All.FirstOrDefault(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase)) ?? new AppInfo { Id = id, Name = name };
            }
            owner[id] = a; return a;
        }
        public static ImageSource Face(AppInfo a) { try { if (a.Icon == null && Apps.All.Contains(a)) Apps.Icon(a); } catch (Exception e) { Conf.Log(e); } return a.Icon ?? Icons.AppIcon(128); }

        // ---- quiet apps
        static IEnumerable<string> Mutes { get { return Conf.Get("notemute", "").Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries); } }
        public static bool Muted(string from) { string id = Of(from).Id; return Mutes.Any(m => string.Equals(m, id, StringComparison.OrdinalIgnoreCase)); }
        public static void Mute(AppInfo a, bool on) { var l = Mutes.Where(m => !string.Equals(m, a.Id, StringComparison.OrdinalIgnoreCase)).ToList(); if (on) l.Add(a.Id); Conf.Set("notemute", string.Join("|", l)); App.Soon(); }

        // ---- what is waiting
        static long At(Dictionary<string, long> d, string k, long def) { long v; return d.TryGetValue(k, out v) ? v : def; }
        public static List<Note> Waiting { get { lock (gate) return all.Where(n => n.Order > At(gone, n.From, 0)).ToList(); } }
        public static List<AppInfo> Senders { get { lock (gate) return all.Select(n => n.From).Concat(badges.Keys).Distinct(StringComparer.OrdinalIgnoreCase).Select(Of).Concat(Mutes.Select(Of)).Distinct().Where(a => !a.Name.StartsWith("Microsoft.") ).OrderBy(a => a.Name, StringComparer.CurrentCultureIgnoreCase).ToList(); } }
        public static void Clear(IEnumerable<Note> l) { lock (gate) foreach (var n in l) { gone[n.From] = Math.Max(At(gone, n.From, 0), n.Order); seen[n.From] = Math.Max(At(seen, n.From, 0), n.Order); } SaveState(); App.Soon(); }
        // Opening an app means you have seen what it said.
        public static void Saw(AppInfo a)
        {
            if (a == null || !Working && !App.Test) return; bool ch = false; lock (gate) foreach (var n in all) if (n.Order > At(seen, n.From, floor) && Of(n.From) == a) { seen[n.From] = n.Order; ch = true; } if (ch) SaveState();
        }

        static readonly Regex told1 = new Regex("^\\((\\d{1,4})\\+?\\) |\\((\\d{1,4})\\+?\\)$"), web = new Regex("chrome|edge|firefox|brave|opera|vivaldi|browser", RegexOptions.IgnoreCase);
        // The number for the red bubble: what the app itself says, then a number in its title such as "Telegram (3)", then what it sent since you last looked. -1 is a dot.
        public static Dictionary<AppInfo, int> Counts(IEnumerable<DockItem> items)
        {
            var r = new Dictionary<AppInfo, int>(); if (!Badges) return r; List<Note> l; Dictionary<string, int> b; lock (gate) { l = all.Where(n => n.Order > At(seen, n.From, floor)).ToList(); b = badges; }
            foreach (var g in l.GroupBy(n => Of(n.From))) r[g.Key] = g.Count();
            foreach (var i in items) if (i.App != null && !i.Fixed && i.Min == IntPtr.Zero && !web.IsMatch(i.App.Name)) foreach (var w in i.Wins) { var m = told1.Match(w.Title.Trim()); if (m.Success && Apps.All.Contains(i.App)) { int k = int.Parse(m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value); if (k > 0 && k < 1900) r[i.App] = k; } }
            foreach (var x in b) { var a = Of(x.Key); if (x.Value != 0) r[a] = x.Value; else r.Remove(a); }
            foreach (var a in r.Keys.ToList()) if (Mutes.Any(m => string.Equals(m, a.Id, StringComparison.OrdinalIgnoreCase))) r.Remove(a); return r;
        }

        public static void Open(Note n)
        {
            var a = Of(n.From); Saw(a); Reach.Go(n, delegate { Show(a); }); App.Soon();
        }
        static void Show(AppInfo a)
        {
            var w = Apps.Windows().FirstOrDefault(z => z.App == a); if (w != null) { if (N.IsIconic(w.H)) Genie.Restore(w.H); else N.Activate(w.H); } else if (Apps.All.Contains(a)) a.Launch(); App.Soon();
        }
        public static string When(DateTime t) { var d = DateTime.Now - t; var c = System.Globalization.CultureInfo.InvariantCulture; return d.TotalSeconds < 60 ? "now" : d.TotalMinutes < 60 ? (int)d.TotalMinutes + "m ago" : t.Date == DateTime.Today ? t.ToString("h:mm tt", c) : t.Date == DateTime.Today.AddDays(-1) ? "Yesterday" : t.ToString("ddd d MMM", c); }

        // Made-up messages for the pictures of the self-test, so nobody's real ones are ever in them.
        public static void Fake()
        {
            Func<string, string> id = q => { var a = Apps.All.FirstOrDefault(x => x.Name.StartsWith(q)); return a == null ? q : a.Id; }; floor = 0; long o = 100; var l = new List<Note>(); Action<string, string, string, double> add = (f, t, x, m) => l.Add(new Note { Order = o--, From = id(f), Title = t, Text = x, At = DateTime.Now.AddMinutes(-m) });
            add("WhatsApp", "Mina", "Are we still on for lunch? I found a new place by the lake.", 0); add("WhatsApp", "Family", "Dad: The photos are ready", 6); add("WhatsApp", "Mina", "Good morning!", 74); add("WhatsApp", "Rafi", "Thanks, got it", 90); add("Claude", "Your task is finished", "All checks passed", 12); add("Calendar", "Design review", "Today at 3:00 PM\nRoom 4", 25); add("Google Chrome", "Download complete", "holiday.zip", 1500);
            lock (gate) { all = l; badges = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase) { { id("WhatsApp"), 12 } }; } Working = true;
        }
        public static List<string> Check()
        {
            var o = new List<string>(); Action<string, bool> ok = (n, v) => o.Add((v ? "ok    " : "WRONG ") + n); Reach.Check(ok);
            var p = Parse("<toast launch='x'><visual><binding template='ToastGeneric'><text>Hello &amp; you</text><text>line\n two</text><text placement='attribution'>via X</text><image placement='appLogoOverride' src='https://example.com/a.png'/></binding></visual><audio silent='true'/></toast>"); ok("title and text", p.Title == "Hello & you" && p.Text == "line two"); ok("silent", p.Silent); ok("no picture from the internet", p.Picture == "");
            ok("local picture", Parse("<toast><visual><binding><text>a</text><image placement='appLogoOverride' src='file:///C:/a%20b.png'/></binding></visual></toast>").Picture == "C:\\a b.png"); ok("broken text is no crash", Parse("<toast><vis").Title == "" && Parse("").Title == ""); ok("outside files are refused", Parse("<!DOCTYPE a [<!ENTITY x SYSTEM 'file:///C:/Windows/win.ini'>]><toast><visual><binding><text>&x;</text></binding></visual></toast>").Title == "");
            Fake(); var wa = Of(Waiting[0].From); var cl = Of(Waiting[4].From); var c = Counts(new DockItem[0]); ok("bubble from the app itself", c[wa] == 12); ok("bubble from what was sent", c[cl] == 1); Saw(cl); ok("opening the app clears it", !Counts(new DockItem[0]).ContainsKey(cl));
            var tg = Apps.All.First(x => x != wa && x != cl && !web.IsMatch(x.Name) && !x.Name.EndsWith("Calendar")); ok("bubble from a title", Counts(new[] { new DockItem { App = tg, Wins = new List<Win> { new Win { Title = tg.Name + " (3)", App = tg } } } })[tg] == 3); ok("a year is no count", !Counts(new[] { new DockItem { App = tg, Wins = new List<Win> { new Win { Title = "Report (2026)", App = tg } } } }).ContainsKey(tg));
            int before = Waiting.Count; Clear(Waiting.Where(n => Of(n.From) == cl)); ok("clearing one app leaves the others", Waiting.Count == before - 1); lock (gate) { gone.Clear(); seen.Clear(); } return o;
        }
    }

    // A message that slides in at the top right, waits five seconds and leaves. It stays while the pointer is on it.
    class Banner
    {
        const double Wd = 348, M = 24; static readonly List<Banner> up = new List<Banner>(); public Window W; readonly Note n; readonly Border card; double h; DispatcherTimer t; bool dead; DateTime until;
        static Rect Area { get { var b = Displays.Primary.Bounds; return new Rect(b.Left / App.S, b.Top / App.S, b.Width / App.S, b.Height / App.S); } }

        public static Banner Show(Note n) { while (up.Count >= 3) up[0].Close(true); return new Banner(n); }
        public static void CloseAll() { foreach (var b in up.ToList()) b.Close(true); }

        // One notification as a row: also used in the list under the clock.
        public static FrameworkElement Row(Note n, bool previews, double width)
        {
            var a = Notes.Of(n.From); var g = new Grid { Width = width }; g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); g.ColumnDefinitions.Add(new ColumnDefinition()); g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var im = new Image { Source = Notes.Face(a), Width = 38, Height = 38, Margin = new Thickness(0, 0, 11, 0), VerticalAlignment = VerticalAlignment.Center }; RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality); g.Children.Add(im);
            var v = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; Grid.SetColumn(v, 1); g.Children.Add(v); var hd = new DockPanel(); var w = UI.T(Notes.When(n.At), 11, UI.Text); w.Opacity = .72; w.Margin = new Thickness(8, 1, 0, 0); DockPanel.SetDock(w, System.Windows.Controls.Dock.Right); hd.Children.Add(w); hd.Children.Add(UI.T(previews ? n.Title : a.Name, 13, UI.Text, FontWeights.SemiBold)); v.Children.Add(hd);
            string x = previews ? n.Text : "Notification"; if (x != "") { var b = UI.T(x, 12.5, UI.Text); b.TextWrapping = TextWrapping.Wrap; b.TextTrimming = TextTrimming.CharacterEllipsis; b.MaxHeight = 52; b.Margin = new Thickness(0, 1, 0, 0); v.Children.Add(b); }
            if (previews && n.Picture != "") try { if (new FileInfo(n.Picture).Length < 8 << 20) { var i = new BitmapImage(); i.BeginInit(); i.CacheOption = BitmapCacheOption.OnLoad; i.DecodePixelWidth = 80; i.UriSource = new Uri(n.Picture); i.EndInit(); i.Freeze(); var q = new Border { Width = 34, Height = 34, CornerRadius = new CornerRadius(17), Background = new ImageBrush(i) { Stretch = Stretch.UniformToFill }, Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center }; Grid.SetColumn(q, 2); g.Children.Add(q); } } catch { }
            return g;
        }

        Banner(Note n)
        {
            this.n = n; var body = Row(n, Conf.Get("notepreview", "1") == "1", Wd - 28); body.Margin = new Thickness(14, 12, 14, 12); body.Measure(new Size(Wd, 400)); h = Math.Max(62, body.DesiredSize.Height); W = UI.Bare(); W.ShowActivated = false; W.Width = Wd + 2 * M; W.Height = h + 2 * M; W.Title = "ashikuOS notification";
            var a = Area; double x = a.Right - Wd - 10, y = a.Y + MenuBar.H + 9 + up.Sum(b => b.h + 9); var cr = new CornerRadius(17); var g = new Grid { Background = Brushes.Transparent };
            card = new Border { CornerRadius = cr, Background = UI.LiveGlass(x, y, Wd, h), Effect = new DropShadowEffect { BlurRadius = 22, ShadowDepth = 5, Direction = 270, Opacity = .32 } }; g.Children.Add(card); g.Children.Add(new Border { CornerRadius = cr, Background = UI.Tint }); g.Children.Add(new Border { CornerRadius = cr, Background = UI.Sheen, BorderBrush = UI.Rim, BorderThickness = new Thickness(1.1) }); g.Children.Add(body);
            var cross = new Border { Width = 20, Height = 20, CornerRadius = new CornerRadius(10), Background = UI.B(UI.Dark ? "#F0505158" : "#F8FFFFFF"), BorderBrush = UI.Line, BorderThickness = new Thickness(.8), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(-6, -6, 0, 0), Visibility = Visibility.Hidden, Child = new System.Windows.Shapes.Path { Data = Geometry.Parse("M0,0 L7,7 M7,0 L0,7"), Stroke = UI.Text, StrokeThickness = 1.3, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } }; g.Children.Add(cross);
            var outer = new Grid { Margin = new Thickness(M) }; outer.Children.Add(g); W.Content = outer; UI.Click(g, delegate { Close(false); Notes.Open(n); }); UI.Click(cross, delegate { Close(false); }); g.MouseEnter += delegate { cross.Visibility = Visibility.Visible; }; g.MouseLeave += delegate { cross.Visibility = Visibility.Hidden; until = DateTime.Now.AddSeconds(2); };
            UI.Place(W, x - M, y - M); N.NoActivate(W); W.Show(); up.Add(this); if (App.Test) return;
            var s = new TranslateTransform(Wd + M, 0); g.RenderTransform = s; s.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(Wd + M, 0, TimeSpan.FromMilliseconds(420)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
            until = DateTime.Now.AddSeconds(5); t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) }; t.Tick += delegate { if (!g.IsMouseOver && DateTime.Now > until) Close(false); }; t.Start();
        }
        void Close(bool now)
        {
            if (dead) return; dead = true; if (t != null) t.Stop(); up.Remove(this); W.IsHitTestVisible = false; if (now || App.Test) W.Close(); else UI.Fade((UIElement)W.Content, 1, 0, 220, W.Close);
            var a = Area; double y = a.Y + MenuBar.H + 9; foreach (var b in up) { UI.Place(b.W, a.Right - Wd - 10 - M, y - M); y += b.h + 9; }
        }
    }

    // Short bell sounds, calculated here; none is taken from another system.
    static class Ding
    {
        public static readonly string[] Names = { "Tung", "Drop", "Glass" }; static System.Media.SoundPlayer player;
        public static string Now { get { string s = Conf.Get("noteding", "Tung"); return Names.Contains(s) ? s : "Tung"; } }
        public static void Play() { string n = Now; ThreadPool.QueueUserWorkItem(delegate { try { var p = new System.Media.SoundPlayer(new MemoryStream(Wav(n))); player = p; p.Play(); } catch (Exception e) { Conf.Log(e); } }); }
        public static byte[] Wav(string name)
        {
            const int rate = 44100; double[][] hit = name == "Drop" ? new[] { new[] { 1174.7, 0, .8 }, new[] { 783.99, .09, 1 } } : name == "Glass" ? new[] { new[] { 2093.0, 0, .7 }, new[] { 2637.0, .05, .45 } } : new[] { new[] { 880.0, 0, 1 }, new[] { 1318.5, .11, .8 } };
            double[][] part = name == "Glass" ? new[] { new[] { 1, 1.0, .5 }, new[] { 2.32, .35, .25 }, new[] { 4.25, .12, .12 } } : new[] { new[] { 1, 1.0, .42 }, new[] { 2, .22, .22 }, new[] { 2.76, .16, .12 }, new[] { 5.4, .05, .05 } }; int n = (int)(rate * 1.3); var v = new double[n]; double top = 0;
            foreach (var q in hit) for (int i = (int)(q[1] * rate); i < n; i++) { double t = (i - (int)(q[1] * rate)) / (double)rate, s = 0; foreach (var p in part) s += p[1] * Math.Sin(2 * Math.PI * q[0] * p[0] * t) * Math.Exp(-t / p[2]); v[i] += q[2] * s * Math.Min(1, t / .004); }
            for (int i = 0; i < n; i++) { v[i] *= Math.Min(1, (n - i) / (rate * .15)); top = Math.Max(top, Math.Abs(v[i])); }
            var m = new MemoryStream(); var b = new BinaryWriter(m); b.Write(0x46464952); b.Write(36 + n * 2); b.Write(0x45564157); b.Write(0x20746D66); b.Write(16); b.Write((short)1); b.Write((short)1); b.Write(rate); b.Write(rate * 2); b.Write((short)2); b.Write((short)16); b.Write(0x61746164); b.Write(n * 2); foreach (double x in v) b.Write((short)(x / top * 11000)); b.Flush(); return m.ToArray();
        }
    }

    // The list that opens under the clock: what is waiting, app by app, with the calendar below it.
    static class NoteCentre
    {
        const double Wd = 336;
        public static Pop Make()
        {
            var root = new StackPanel { Width = Wd, Margin = new Thickness(12) }; var list = new StackPanel(); var open = new HashSet<AppInfo>(); Action draw = null; bool previews = Conf.Get("notepreview", "1") == "1"; ScrollViewer sv = null;
            var hd = new Grid { Margin = new Thickness(6, 2, 4, 8) }; hd.Children.Add(UI.T("Notifications", 15, UI.Text, FontWeights.SemiBold)); var clear = Small("Clear All", delegate { Notes.Clear(Notes.Waiting); draw(); }); clear.HorizontalAlignment = HorizontalAlignment.Right; hd.Children.Add(clear); root.Children.Add(hd);
            draw = delegate
            {
                list.Children.Clear(); var w = Notes.Waiting; clear.Visibility = w.Count > 0 ? Visibility.Visible : Visibility.Hidden; if (w.Count == 0) { var t = UI.T("No Notifications", 13, UI.Sub); t.HorizontalAlignment = HorizontalAlignment.Center; t.Margin = new Thickness(0, 14, 0, 18); list.Children.Add(t); }
                foreach (var g in w.GroupBy(n => Notes.Of(n.From)).OrderByDescending(g => g.Max(n => n.Order)))
                {
                    var a = g.Key; var ns = g.OrderByDescending(n => n.Order).ToList(); var top = new Grid { Margin = new Thickness(6, 4, 4, 4) }; var nm = UI.T(a.Name, 11.5, UI.Text, FontWeights.SemiBold); nm.Opacity = .8; top.Children.Add(nm); var x = Small("Clear", delegate { Notes.Clear(ns); draw(); }); x.HorizontalAlignment = HorizontalAlignment.Right; top.Children.Add(x); list.Children.Add(top); int show = open.Contains(a) ? 20 : 2;
                    foreach (var n in ns.Take(show)) { var q = n; var r = Banner.Row(n, previews, Wd - 24); var c = new Border { CornerRadius = new CornerRadius(13), Background = UI.Card, Padding = new Thickness(12, 9, 12, 10), Margin = new Thickness(0, 0, 0, 6), Child = r }; UI.Click(c, delegate { Pop.CloseAll(); Notes.Open(q); }); list.Children.Add(c); }
                    if (ns.Count > show) { var more = Small((ns.Count - show) + " more", delegate { open.Add(a); draw(); }); more.HorizontalAlignment = HorizontalAlignment.Center; more.Margin = new Thickness(0, 0, 0, 6); list.Children.Add(more); }
                }
            };
            draw(); list.Measure(new Size(Wd, 9999)); double room = Displays.Primary.Bounds.Height / App.S - 520; sv = new ScrollViewer { Content = list, VerticalScrollBarVisibility = ScrollBarVisibility.Hidden, Height = Math.Min(Math.Max(170, room), list.DesiredSize.Height), Focusable = false }; root.Children.Add(sv);
            root.Children.Add(new Rectangle { Height = 1, Fill = UI.Line, Margin = new Thickness(6, 6, 6, 4) }); var cal = CalendarPop.Body(); cal.HorizontalAlignment = HorizontalAlignment.Center; root.Children.Add(cal); return new Pop(root, 20, false);
        }
        static FrameworkElement Small(string s, Action a) { var b = new Border { CornerRadius = new CornerRadius(8), Padding = new Thickness(8, 1, 8, 2), Background = UI.Card, Child = UI.T(s, 11, UI.Text) }; UI.Click(b, a); return b; }
    }
}
