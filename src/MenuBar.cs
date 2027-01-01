using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Net.NetworkInformation;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace AshikuOS
{
    class MenuBar
    {
        public const double H = 30; public readonly Window W; public readonly System.Windows.Forms.Screen Scr; readonly Border bg, shade; readonly StackPanel left, right;
        readonly double x0, y0, wd; TextBlock appName, clock, bat; Path net; static readonly Geometry Fan = Geometry.Parse("M9,12.6 L6.6,9.9 A3.5,3.5 0 0 1 11.4,9.9 Z M5.5,8.7 L4,7 A7.2,7.2 0 0 1 14,7 L12.5,8.7 A5,5 0 0 0 5.5,8.7 Z M2.9,5.8 L1.4,4.1 A11,11 0 0 1 16.6,4.1 L15.1,5.8 A8.8,8.8 0 0 0 2.9,5.8 Z"), Wire = Geometry.Parse("M5,1.8 L6.3,3 L2.9,6.5 L6.3,10 L5,11.2 L.4,6.5 Z M13,1.8 L11.7,3 L15.1,6.5 L11.7,10 L13,11.2 L17.6,6.5 Z M6.3,5.7 h1.6 v1.6 h-1.6 Z M8.2,5.7 h1.6 v1.6 h-1.6 Z M10.1,5.7 h1.6 v1.6 h-1.6 Z"); readonly Dictionary<string, Border> titles = new Dictionary<string, Border>(); string open; AppInfo cur = Apps.Finder; IntPtr curWin;
        static bool Frost { get { return Conf.Get("bar", "frost") == "frost"; } }
        bool Bright { get { return UI.On(Scr).Light && !UI.Dark; } }
        Brush Ink { get { return Bright ? UI.B("#1D1D1F") : Brushes.White; } }

        public MenuBar(System.Windows.Forms.Screen s)
        {
            Scr = s; x0 = s.Bounds.Left / App.S; y0 = s.Bounds.Top / App.S; wd = s.Bounds.Width / App.S;
            W = UI.Bare(); W.ShowActivated = false; W.Width = wd; W.Height = H; UI.Place(W, x0, y0); N.NoActivate(W);
            var g = new Grid(); bg = new Border(); shade = new Border(); left = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(10, 0, 0, 0) }; right = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 0, 10, 0) };
            g.Children.Add(bg); g.Children.Add(shade); g.Children.Add(left); g.Children.Add(right); W.Content = g; g.MouseLeftButtonDown += delegate { Pop.CloseAll(); }; Restyle();
        }

        public void Restyle()
        {
            bool lt = Bright; bg.Background = Frost ? UI.WallGlass(x0, y0, wd, H * 6) : UI.B("#01000000"); shade.Background = Frost ? Glass(lt) : UI.Dark ? UI.B("#30000000") : UI.B("#06FFFFFF"); shade.BorderBrush = UI.B(lt ? "#A8FFFFFF" : "#40FFFFFF"); shade.BorderThickness = new Thickness(0, 0, 0, Frost ? 1 : 0);
            left.Children.Clear(); lights = new Lights { Target = delegate { return maxWin; }, Margin = new Thickness(0, 0, 6, 0), Visibility = maxWin == IntPtr.Zero ? Visibility.Collapsed : Visibility.Visible }; left.Children.Add(lights); right.Children.Clear(); titles.Clear();
            Add(left, "logo", new Path { Data = Icons.Logo, Fill = Ink, VerticalAlignment = VerticalAlignment.Center, Width = 25, Height = 13, Stretch = Stretch.Uniform }, LogoMenu);
            appName = UI.T(cur.Name, 10, Ink, FontWeights.SemiBold); Add(left, "app", appName, AppMenu);
            foreach (var p in new[] { Tuple.Create("File", (Func<List<MItem>>)FileMenu), Tuple.Create("Edit", (Func<List<MItem>>)EditMenu), Tuple.Create("View", (Func<List<MItem>>)ViewMenu), Tuple.Create("Go", (Func<List<MItem>>)GoMenu), Tuple.Create("Window", (Func<List<MItem>>)WindowMenu), Tuple.Create("Help", (Func<List<MItem>>)HelpMenu) }) Add(left, p.Item1, UI.T(p.Item1, 10, Ink), p.Item2);
            titles["Go"].Visibility = cur == Apps.Finder ? Visibility.Visible : Visibility.Collapsed;
            bat = UI.T("", 10, Ink); if (System.Windows.Forms.SystemInformation.PowerStatus.BatteryChargeStatus != System.Windows.Forms.BatteryChargeStatus.NoSystemBattery) AddPop(right, "battery", bat, delegate { Go("ms-settings:batterysaver"); return null; });
            if (Lightshot.Here) AddPop(right, "shot", new Path { Width = 15, Height = 15, Stroke = Ink, StrokeThickness = 1.3, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round, VerticalAlignment = VerticalAlignment.Center, Data = Geometry.Parse("M1.2,14 L8.8,6 M3.4,11.6 C2,7.4 5.6,2 13.8,1 C14.2,6.4 11.6,11.4 5.6,11.8 L3.4,11.6 M6.6,8.4 L10.6,8 M8,6.8 L8.3,4.2") }, delegate { Lightshot.Shoot(); return null; });
            lang = UI.T("", 10, Ink, FontWeights.SemiBold); tongue = ""; if (System.Windows.Forms.InputLanguage.InstalledInputLanguages.Count > 1) AddPop(right, "lang", lang, delegate { N.Keys(0x5B, 0x20); return null; }); Tongue();
            net = new Path { Width = 18, Height = 13, Fill = Ink, VerticalAlignment = VerticalAlignment.Center, Data = Fan }; AddPop(right, "net", net, delegate { Go("ms-settings:network-status"); return null; });
            AddPop(right, "search", new Path { Width = 15, Height = 15, Stroke = Ink, StrokeThickness = 1.7, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, VerticalAlignment = VerticalAlignment.Center, Data = Geometry.Parse("M11,6.2 A4.8,4.8 0 1 1 1.4,6.2 A4.8,4.8 0 1 1 11,6.2 M9.8,9.8 L13.8,13.8") }, delegate { App.Spotlight(); return null; });
            var cc = new Canvas { Width = 17, Height = 14, VerticalAlignment = VerticalAlignment.Center };
            for (int i = 0; i < 2; i++) { var r = new Rectangle { Width = 16, Height = 6, RadiusX = 3, RadiusY = 3, Stroke = Ink, StrokeThickness = 1.3 }; Canvas.SetTop(r, i * 7.8); cc.Children.Add(r); var e = new Ellipse { Width = 6, Height = 6, Fill = Ink }; Canvas.SetTop(e, i * 7.8); Canvas.SetLeft(e, i == 0 ? 0 : 10); cc.Children.Add(e); }
            AddPop(right, "cc", cc, delegate { return new ControlCentre().P; });
            clock = UI.T("", 10, Ink, FontWeights.Medium); AddPop(right, "clock", clock, delegate { return NoteCentre.Make(); }); if (Notes.Quiet) { var mo = new Path { Data = Geometry.Parse("M9.5,1 A6.5,6.5 0 1 0 14,11 A5.6,5.6 0 0 1 9.5,1 Z"), Fill = Ink, Width = 15, Height = 15, VerticalAlignment = VerticalAlignment.Center }; AddPop(right, "quiet", mo, delegate { SettingsWin.Open("Notifications"); return null; }); right.Children.Remove(titles["quiet"]); right.Children.Insert(right.Children.IndexOf(titles["clock"]), titles["quiet"]); } Clock();
        }

        // Light on the upper edge, clear in the middle, a glow along the bottom: a strip of glass rather than a painted bar.
        static Brush Glass(bool lt) { string[] c = lt ? new[] { "#8CFFFFFF", "#38FFFFFF", "#2CFFFFFF", "#66FFFFFF" } : new[] { "#4CFFFFFF", "#1C000000", "#30000000", "#26FFFFFF" }; double[] at = { 0, .22, .7, 1 }; var b = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) }; for (int i = 0; i < 4; i++) b.GradientStops.Add(new GradientStop(Icons.C(c[i]), at[i])); b.Freeze(); return b; }
        void Add(Panel p, string key, FrameworkElement e, Func<List<MItem>> items) { AddPop(p, key, e, delegate { return Pop.Menu(items().Where(z => z != null)); }); }
        void AddPop(Panel p, string key, FrameworkElement e, Func<Pop> make)
        {
            var b = new Border { Height = 24, CornerRadius = new CornerRadius(6), Padding = new Thickness(10, 0, 10, 0), Background = Brushes.Transparent, Child = e, VerticalAlignment = VerticalAlignment.Center }; p.Children.Add(b); titles[key] = b; bool isRight = p == right;
            Action show = delegate
            {
                Pop.CloseAll(); var pop = make(); if (pop == null) return;
                open = key; b.Background = UI.B(Bright ? "#1E000000" : "#3CFFFFFF"); pop.Keep = q => q.X >= x0 && q.X < x0 + wd && q.Y >= y0 && q.Y < y0 + H;
                pop.Closed = delegate { open = null; b.Background = Brushes.Transparent; }; double bx = b.TranslatePoint(new Point(0, 0), W).X + x0;
                if (isRight) { ((FrameworkElement)((Grid)pop.W.Content).Children[3]).Measure(new Size(2000, 2000)); double pw = ((FrameworkElement)((Grid)pop.W.Content).Children[3]).DesiredSize.Width; bx = Math.Min(bx, x0 + wd - pw - 8); }
                pop.ShowAt(bx, y0 + H + 1);
            };
            shows[key] = show;
            b.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs m) { m.Handled = true; if (open == key) Pop.CloseAll(); else show(); };
            b.MouseEnter += delegate { if (open != null && open != key && key != "search" && key != "shot" && key != "net" && key != "lang" && key != "battery" && key != "quiet") show(); };
        }
        readonly Dictionary<string, Action> shows = new Dictionary<string, Action>();
        public void Demo(string key) { shows[key](); }

        Lights lights; IntPtr maxWin;
        // A maximised window has no room for its own buttons, so they move up here.
        public void SetMax(IntPtr h) { maxWin = h; var v = h == IntPtr.Zero ? Visibility.Collapsed : Visibility.Visible; if (lights.Visibility != v) lights.Visibility = v; }
        public void Clock()
        {
            var n = DateTime.Now; var c = CultureInfo.InvariantCulture; string t = n.ToString("ddd d MMM  h:mm tt", c); if (clock.Text != t) clock.Text = t;
            var ps = System.Windows.Forms.SystemInformation.PowerStatus; bat.Text = Math.Round(ps.BatteryLifePercent * 100) + "%" + (ps.PowerLineStatus == System.Windows.Forms.PowerLineStatus.Online ? " ⚡" : "");
        }
        public void Net(bool up, bool wifi) { net.Data = wifi || !up ? Fan : Wire; net.Opacity = up ? 1 : .35; }
        // Every screen looks the same; only the coloured buttons show which one you are working on.
        public void Focus(bool on) { }
        // The language the keyboard writes in, for who has more than one. A click goes to the next.
        TextBlock lang; string tongue = ""; [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr GetKeyboardLayout(uint thread);
        void Tongue() { try { uint pid; var k = GetKeyboardLayout(N.GetWindowThreadProcessId(N.GetForegroundWindow(), out pid)); int id = (int)((long)k & 0xFFFF); string s = id == 0 ? tongue : new CultureInfo(id).TwoLetterISOLanguageName.ToUpperInvariant(); if (s != tongue) lang.Text = tongue = s; } catch (Exception) { } }
        public void SetApp(AppInfo a, IntPtr h) { Tongue(); cur = a; curWin = h; if (appName.Text != a.Name) { appName.Text = a.Name; titles["Go"].Visibility = a == Apps.Finder ? Visibility.Visible : Visibility.Collapsed; } }

        public static void Go(string uri) { if (!SettingsWin.Take(uri)) Raw(uri); }
        public static void Raw(string uri) { try { Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true }); } catch (Exception e) { Conf.Log(e); } }
        static MItem K(string t, string k, params int[] vk) { return new MItem(t, k, delegate { N.Keys(vk); }); }

        List<MItem> LogoMenu()
        {
            string login = App.LoginLink; bool li = System.IO.File.Exists(login);
            return new List<MItem> {
                new MItem("About ashikuOS", "", delegate { Dialogs.About(); }), Updates.Ready == null ? null : new MItem("Restart ashikuOS to Update…", "", delegate { Updates.Install(); }), MItem.S,
                new MItem("System Settings…", "", delegate { Go("ms-settings:"); }), new MItem("App Store…", "", delegate { Go("ms-windows-store:"); }), MItem.S,
                new MItem("Dock Settings…", "", delegate { SettingsWin.Open(); }), new MItem("Dark Appearance", "", App.ToggleDark) { Check = UI.Dark }, new MItem("Dock Magnification", "", App.ToggleMagnify) { Check = Conf.Get("magnify", "1") == "1" },
                new MItem("Show Windows Taskbar", "", App.ToggleTaskbar) { Check = !Taskbar.Hidden }, new MItem("Open at Login", "", App.ToggleLogin) { Check = li }, MItem.S,
                new MItem("Force Quit…", "", delegate { Go("taskmgr.exe"); }), MItem.S,
                new MItem("Sleep", "", delegate { N.SetSuspendState(false, false, false); }),
                new MItem("Restart…", "", delegate { Dialogs.Ask("Restart this computer?", "Save your work first. Open apps will be closed.", "Restart", delegate { App.Power("/r"); }); }),
                new MItem("Shut Down…", "", delegate { Dialogs.Ask("Shut down this computer?", "Save your work first. Open apps will be closed.", "Shut Down", delegate { App.Power("/s"); }); }), MItem.S,
                new MItem("Lock Screen", "", delegate { N.LockWorkStation(); }), new MItem("Quit ashikuOS", "", App.Quit) };
        }
        IEnumerable<Win> Mine() { return Apps.Windows().Where(w => w.App == cur); }
        bool Has { get { return curWin != IntPtr.Zero; } }
        MItem NeedWin(MItem m) { if (!Has) { m.Off = true; m.Do = null; } return m; }
        List<MItem> AppMenu()
        {
            return new List<MItem> { NeedWin(new MItem("Hide " + cur.Name, "", delegate { foreach (var w in Mine()) N.ShowWindowAsync(w.H, 6); })),
                new MItem("Hide Others", "", delegate { foreach (var w in Apps.Windows().Where(w => w.App != cur)) N.ShowWindowAsync(w.H, 6); }), MItem.S,
                NeedWin(new MItem("Quit " + cur.Name, "", delegate { foreach (var w in Mine()) N.PostMessage(w.H, 0x10, IntPtr.Zero, IntPtr.Zero); })) };
        }
        List<MItem> GoMenu() { var l = FinderWin.Places.Concat(Pins.Extra()).Select(p => new MItem(p.Name, "", delegate { if (p.Path == null) FinderWin.OpenApps(); else FinderWin.GoFront(p.Path); })).ToList(); l.Add(MItem.S); l.Add(new MItem("Go to Folder…", "Ctrl+Shift+G", FinderWin.AskFront)); l.Add(new MItem("Trash", "", delegate { Process.Start("explorer.exe", "shell:RecycleBinFolder"); })); return l; }
        List<MItem> HelpMenu() { return new List<MItem> { new MItem("Search…", App.SpotKey, App.Spotlight), MItem.S, new MItem("Launchpad", "Ctrl+Alt+L", App.Launchpad), new MItem("Mission Control", "Win+Tab", Mission.Toggle), new MItem("Switch Apps", "Alt+Tab", null), MItem.S, new MItem("About ashikuOS", "", delegate { Dialogs.About(); }) }; }
        List<MItem> FileMenu()
        {
            if (!Has) return new List<MItem> { new MItem("New Finder Window", "", Apps.Finder.Launch), new MItem("Find…", App.SpotKey, App.Spotlight) };
            return new List<MItem> { K("New", "Ctrl+N", 17, 78), K("Open…", "Ctrl+O", 17, 79), MItem.S, new MItem("Close Window", "", delegate { N.PostMessage(curWin, 0x10, IntPtr.Zero, IntPtr.Zero); }), K("Save", "Ctrl+S", 17, 83), MItem.S, K("Print…", "Ctrl+P", 17, 80) };
        }
        List<MItem> EditMenu()
        {
            var k = App.MainDesk; if (!Has && cur == Apps.Finder && k != null) return new List<MItem> { new MItem(Steps.UndoName, "Ctrl+Z", Steps.CanUndo ? (Action)delegate { Steps.Undo(); } : null), new MItem(Steps.RedoName, "Ctrl+Y", Steps.CanRedo ? (Action)delegate { Steps.Redo(); } : null), MItem.S, new MItem("Copy", "Ctrl+C", k.Copy), new MItem("Paste", "Ctrl+V", k.Paste), new MItem("Select All", "Ctrl+A", k.SelectAll) };
            return new[] { K("Undo", "Ctrl+Z", 17, 90), K("Redo", "Ctrl+Y", 17, 89), MItem.S, K("Cut", "Ctrl+X", 17, 88), K("Copy", "Ctrl+C", 17, 67), K("Paste", "Ctrl+V", 17, 86), K("Select All", "Ctrl+A", 17, 65), MItem.S, K("Find…", "Ctrl+F", 17, 70), K("Emoji & Symbols", "Win+.", 0x5B, 0xBE) }.Select(m => m.Sep ? m : NeedWin(m)).ToList();
        }
        List<MItem> ViewMenu()
        {
            if (cur == Apps.Finder && FinderWin.Front != null) return FinderWin.Front.Views();
            return new[] { K("Zoom In", "Ctrl++", 17, 0xBB), K("Zoom Out", "Ctrl+-", 17, 0xBD), K("Actual Size", "Ctrl+0", 17, 48), MItem.S, K("Enter Full Screen", "F11", 0x7A) }.Select(m => m.Sep ? m : NeedWin(m)).ToList();
        }
        List<MItem> WindowMenu()
        {
            var l = new List<MItem> { NeedWin(new MItem("Minimize", "", delegate { Genie.Minimize(curWin); })), NeedWin(new MItem("Zoom", "", delegate { Frames.Zoom(curWin); })),
                NeedWin(K("Tile to Left", "Win+←", 0x5B, 0x25)), NeedWin(K("Tile to Right", "Win+→", 0x5B, 0x27)), MItem.S, new MItem("Mission Control", "Win+Tab", Mission.Toggle), new MItem("Show Desktop", "", Feel.Reveal) };
            var ws = Mine().Take(12).ToList(); if (ws.Count > 0) l.Add(MItem.S);
            foreach (var w in ws) { var h = w.H; l.Add(new MItem(w.Title, "", delegate { N.Activate(h); }) { Check = h == curWin }); }
            return l;
        }
    }

    class ControlCentre
    {
        public readonly Pop P;
        static Border Card(UIElement c, double w, double h) { return new Border { Width = w, Height = h, CornerRadius = new CornerRadius(14), Background = UI.Card, Child = c, Margin = new Thickness(5) }; }
        static FrameworkElement Tile(int glyph, string t, string sub, bool on, Action a)
        {
            var sp = new StackPanel { Orientation = Orientation.Horizontal, Background = Brushes.Transparent, Margin = new Thickness(12, 0, 8, 0), Height = 50 };
            sp.Children.Add(new Border { Width = 32, Height = 32, CornerRadius = new CornerRadius(16), Background = on ? UI.Blue : UI.B(UI.Dark ? "#40FFFFFF" : "#24000000"), Child = UI.G(glyph, 14, on ? Brushes.White : UI.Text) });
            var v = new StackPanel { Margin = new Thickness(9, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center }; v.Children.Add(UI.T(t, 12.5, UI.Text, FontWeights.SemiBold)); if (sub != "") v.Children.Add(UI.T(sub, 11, UI.Sub)); sp.Children.Add(v);
            UI.Click(sp, delegate { Pop.CloseAll(); a(); }); return sp;
        }
        static StackPanel V(params UIElement[] e) { var s = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; foreach (var x in e) s.Children.Add(x); return s; }
        static StackPanel Row(params UIElement[] e) { var s = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center }; foreach (var x in e) s.Children.Add(x); return s; }

        public ControlCentre()
        {
            bool up, wifi; string name; App.NetState(out up, out wifi, out name);
            var conn = Card(V(Tile(wifi || !up ? 0xE701 : 0xE839, wifi || !up ? "Wi-Fi" : "Ethernet", up ? "Connected" : "Off", up, delegate { MenuBar.Go("ms-settings:network-status"); }), Tile(0xE702, "Bluetooth", "Settings", false, delegate { MenuBar.Go("ms-settings:bluetooth"); }), Tile(0xE8AF, "Nearby Share", "Settings", false, delegate { MenuBar.Go("ms-settings:crossdevice"); })), 178, 166);
            var side = V(Card(V(Tile(0xE708, "Dark Mode", UI.Dark ? "On" : "Off", UI.Dark, App.ToggleDark)), 178, 78), Card(V(Tile(0xE7F4, "Displays", "Settings", false, delegate { MenuBar.Go("ms-settings:display"); })), 178, 78));
            double val = Audio.Volume; const double SW = 338; var tr = new Grid { Width = SW, Height = 26, Background = Brushes.Transparent, Margin = new Thickness(0, 6, 0, 0) };
            tr.Children.Add(new Border { CornerRadius = new CornerRadius(13), Background = UI.B(UI.Dark ? "#38FFFFFF" : "#22000000") });
            var fill = new Border { CornerRadius = new CornerRadius(13), Background = Brushes.White, HorizontalAlignment = HorizontalAlignment.Left, BorderBrush = UI.B("#22000000"), BorderThickness = new Thickness(.6) }; tr.Children.Add(fill);
            var ic = UI.G(0xE767, 13, UI.B("#6A6A70")); ic.HorizontalAlignment = HorizontalAlignment.Left; ic.Margin = new Thickness(7, 0, 0, 0); tr.Children.Add(ic);
            Action<double> draw = q => fill.Width = 26 + (SW - 26) * q; draw(val);
            Action<MouseEventArgs> set = m => { double q = Math.Max(0, Math.Min(1, (m.GetPosition(tr).X - 13) / (SW - 26))); draw(q); Audio.Volume = q; };
            tr.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs m) { tr.CaptureMouse(); set(m); }; tr.MouseMove += delegate(object s, MouseEventArgs m) { if (tr.IsMouseCaptured) set(m); }; tr.MouseLeftButtonUp += delegate { tr.ReleaseMouseCapture(); };
            var st = UI.T("Sound", 12.5, UI.Text, FontWeights.SemiBold); var sound = V(st, tr); sound.HorizontalAlignment = HorizontalAlignment.Center;
            Func<int, int, UIElement> media = (gl, vk) => { var b = new Border { Width = 48, Height = 34, CornerRadius = new CornerRadius(8), Background = Brushes.Transparent, Child = UI.G(gl, 17, UI.Text) }; b.MouseEnter += delegate { b.Background = UI.Card; }; b.MouseLeave += delegate { b.Background = Brushes.Transparent; }; UI.Click(b, delegate { N.Keys(vk); }); return b; };
            var np = new Grid { Width = SW }; var keys = Row(media(0xE892, 0xB1), media(0xE768, 0xB3), media(0xE893, 0xB0)); keys.HorizontalAlignment = HorizontalAlignment.Right; keys.Margin = new Thickness(0, 0, -8, 0); np.Children.Add(UI.T("Media", 12.5, UI.Text, FontWeights.SemiBold)); np.Children.Add(keys);
            var tools = Row(Card(V(Tile(0xE722, "Screenshot", "", false, delegate { if (Lightshot.Here) Lightshot.Shoot(); else MenuBar.Go("ms-screenclip:"); })), 178, 58), Card(V(Tile(0xE708, "Do Not Disturb", Notes.Quiet ? "On" : "Off", Notes.Quiet, delegate { Conf.Set("notequiet", Notes.Quiet ? "0" : "1"); App.Restyle(); })), 178, 58));
            var all = V(Row(conn, side), Card(sound, 366, 78), Card(np, 366, 58), tools); all.Margin = new Thickness(7); P = new Pop(all, 22, false);
        }
    }

    static class CalendarPop
    {
        public static Pop Make() { var b = Body(); b.Margin = new Thickness(18, 16, 18, 16); return new Pop(b, 16, false); }
        public static StackPanel Body()
        {
            var root = new StackPanel { Margin = new Thickness(0, 6, 0, 2), Width = 252 }; var month = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1); Action draw = null;
            draw = delegate
            {
                root.Children.Clear(); var c = CultureInfo.InvariantCulture; var hd = new Grid { Margin = new Thickness(7, 0, 0, 10) }; hd.Children.Add(UI.T(month.ToString("MMMM yyyy", c), 15, UI.Text, FontWeights.SemiBold));
                var nav = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
                foreach (int d in new[] { -1, 1 }) { int q = d; var b = new Border { Width = 28, Height = 24, Background = Brushes.Transparent, Child = UI.G(d < 0 ? 0xE76B : 0xE76C, 11, UI.Text) }; UI.Click(b, delegate { month = month.AddMonths(q); draw(); }); nav.Children.Add(b); }
                hd.Children.Add(nav); root.Children.Add(hd); var g = new System.Windows.Controls.Primitives.UniformGrid { Columns = 7 };
                foreach (string s in "S M T W T F S".Split(' ')) { var t = UI.T(s, 11, UI.Sub, FontWeights.SemiBold); t.HorizontalAlignment = HorizontalAlignment.Center; g.Children.Add(new Border { Height = 24, Child = t }); }
                var first = month.AddDays(-(int)month.DayOfWeek);
                for (int i = 0; i < 42; i++)
                {
                    var d = first.AddDays(i); bool today = d == DateTime.Today, on = d.Month == month.Month; var t = UI.T(d.Day.ToString(), 13, today ? Brushes.White : UI.Text, today ? FontWeights.Bold : FontWeights.Normal); t.HorizontalAlignment = HorizontalAlignment.Center; if (!on) t.Opacity = .38;
                    g.Children.Add(new Border { Width = 30, Height = 30, CornerRadius = new CornerRadius(15), Background = today ? UI.B("#FF3B30") : Brushes.Transparent, Child = t, Margin = new Thickness(0, 1, 0, 1) });
                }
                root.Children.Add(g);
            };
            draw(); return root;
        }
    }
}
