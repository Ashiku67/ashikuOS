using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace AshikuOS
{
    // System Settings in the macOS manner: a sidebar of sections and grouped cards. What only Windows can change opens the matching Windows page.
    static class SettingsWin
    {
        public static Window W; static StackPanel side; static ScrollViewer view; static TextBlock head; static string at, query = "";

        public static FrameworkElement Slider(double width, double v, Action<double> set)
        {
            var g = new Grid { Width = width, Height = 22, Background = Brushes.Transparent }; var tr = new Border { Height = 4, CornerRadius = new CornerRadius(2), Background = UI.B(UI.Dark ? "#5A5B62" : "#D2D3D8") }; var fl = new Border { Height = 4, CornerRadius = new CornerRadius(2), Background = UI.Blue, HorizontalAlignment = HorizontalAlignment.Left };
            var k = new Ellipse { Width = 18, Height = 18, Fill = Brushes.White, Stroke = UI.B("#33000000"), StrokeThickness = .8, HorizontalAlignment = HorizontalAlignment.Left }; g.Children.Add(tr); g.Children.Add(fl); g.Children.Add(k);
            Action<double> draw = q => { fl.Width = 9 + (width - 18) * q; k.Margin = new Thickness((width - 18) * q, 0, 0, 0); }; draw(Math.Max(0, Math.Min(1, v)));
            Action<MouseEventArgs> move = e => { double q = Math.Max(0, Math.Min(1, (e.GetPosition(g).X - 9) / (width - 18))); draw(q); set(q); };
            g.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; g.CaptureMouse(); move(e); }; g.MouseMove += delegate(object s, MouseEventArgs e) { if (g.IsMouseCaptured) move(e); }; g.MouseLeftButtonUp += delegate { g.ReleaseMouseCapture(); }; return g;
        }
        static FrameworkElement Switch(bool on, Action<bool> set)
        {
            var k = new Ellipse { Width = 18, Height = 18, Fill = Brushes.White, Margin = new Thickness(2) }; var b = new Border { Width = 38, Height = 22, CornerRadius = new CornerRadius(11), Child = k }; Action draw = delegate { b.Background = on ? UI.Blue : UI.B(UI.Dark ? "#5A5B62" : "#CFD0D5"); k.HorizontalAlignment = on ? HorizontalAlignment.Right : HorizontalAlignment.Left; }; draw();
            b.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; on = !on; draw(); set(on); }; return b;
        }
        static FrameworkElement Choice(string[] names, int sel, Action<int> set)
        {
            var p = new StackPanel { Orientation = Orientation.Horizontal }; var bs = new Border[names.Length]; Action draw = delegate { for (int i = 0; i < bs.Length; i++) { bs[i].Background = i == sel ? UI.Blue : Brushes.Transparent; ((TextBlock)bs[i].Child).Foreground = i == sel ? Brushes.White : UI.Text; } };
            for (int i = 0; i < names.Length; i++) { int k = i; bs[i] = new Border { Padding = new Thickness(13, 3, 13, 4), CornerRadius = new CornerRadius(6), Child = UI.T(names[i], 12.5, UI.Text) }; bs[i].MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; sel = k; draw(); set(k); }; p.Children.Add(bs[i]); } draw();
            return new Border { CornerRadius = new CornerRadius(7), Background = UI.B(UI.Dark ? "#3C3D43" : "#E6E7EB"), Padding = new Thickness(1), Child = p };
        }
        static FrameworkElement Button(string t, Action a) { var b = new Border { Padding = new Thickness(12, 3, 12, 4), CornerRadius = new CornerRadius(6), Background = UI.B(UI.Dark ? "#5A5B62" : "#E6E7EB"), Child = UI.T(t, 12.5, UI.Text) }; b.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; }; UI.Click(b, a); return b; }
        static FrameworkElement Dot(bool up) { var s = new StackPanel { Orientation = Orientation.Horizontal }; s.Children.Add(new Ellipse { Width = 8, Height = 8, Fill = UI.B(up ? "#30C04F" : "#FF453A"), Margin = new Thickness(0, 1, 7, 0), VerticalAlignment = VerticalAlignment.Center }); s.Children.Add(Say(up ? "Connected" : "Not connected")); return s; }
        static FrameworkElement Say(string t) { var x = UI.T(t, 13, UI.Sub); x.MaxWidth = 340; return x; }
        // A row that leads to a Windows page: grey chevron on the right, whole row clickable.
        static FrameworkElement Link(string uri) { var g = UI.G(0xE76C, 10, UI.Sub); g.Tag = uri; return g; }
        static FrameworkElement Flag(string key, string def, Action after) { return Switch(Conf.Get(key, def) == "1", v => { Conf.Set(key, v ? "1" : "0"); after(); }); }
        static void Card(StackPanel root, string title, params object[] rows)
        {
            if (title != "") { var h = UI.T(title, 13, UI.Text, FontWeights.SemiBold); h.Margin = new Thickness(12, 14, 0, 6); root.Children.Add(h); } var sp = new StackPanel();
            for (int i = 0; i < rows.Length; i += 2)
            {
                if (i > 0) sp.Children.Add(new Rectangle { Height = 1, Fill = UI.Line, Margin = new Thickness(14, 0, 14, 0), Opacity = .7 }); var c = (FrameworkElement)rows[i + 1]; var g = new Grid { MinHeight = 40, Background = Brushes.Transparent }; var t = UI.T((string)rows[i], 13, UI.Text); t.Margin = new Thickness(14, 0, 0, 0); t.HorizontalAlignment = HorizontalAlignment.Left; g.Children.Add(t);
                c.HorizontalAlignment = HorizontalAlignment.Right; c.VerticalAlignment = VerticalAlignment.Center; c.Margin = new Thickness(0, 0, 14, 0); g.Children.Add(c); sp.Children.Add(g); string uri = c.Tag as string; if (uri != null) { UI.Click(g, delegate { MenuBar.Raw(uri); }); g.MouseEnter += delegate { g.Background = UI.B(UI.Dark ? "#10FFFFFF" : "#08000000"); }; g.MouseLeave += delegate { g.Background = Brushes.Transparent; }; }
            }
            root.Children.Add(new Border { CornerRadius = new CornerRadius(10), Background = UI.B(UI.Dark ? "#333439" : "#FFFFFF"), BorderBrush = UI.Line, BorderThickness = new Thickness(.8), Child = sp, Margin = new Thickness(0, title == "" ? 10 : 0, 0, 0) });
        }
        static void Note(StackPanel r, string s) { var t = UI.T(s, 11.5, UI.Sub); t.TextWrapping = TextWrapping.Wrap; t.TextTrimming = TextTrimming.None; t.Margin = new Thickness(13, 8, 13, 0); r.Children.Add(t); }

        [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW")] static extern bool Get(int a, int b, ref int v, int f);
        [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW")] static extern bool Put(int a, int b, IntPtr v, int f);
        static int Read(int a) { int v = 0; Get(a, 0, ref v, 0); return v; }

        class Sec { public string Name, Color, Words; public int Glyph; public Action<StackPanel> Make; }
        static readonly Sec[] secs = {
            new Sec { Name = "Network", Glyph = 0xE701, Color = "#0A84FF", Words = "wifi wi-fi ethernet internet ip vpn", Make = Net },
            new Sec { Name = "Bluetooth", Glyph = 0xE702, Color = "#0A84FF", Words = "devices pair headphones", Make = r => { Card(r, "", "Add or manage devices", Link("ms-settings:bluetooth"), "Send or receive a file", Link("ms-settings:crossdevice"), "Phone Link", Link("ms-settings:mobile-devices")); } }, null,
            new Sec { Name = "Notifications", Glyph = 0xEA8F, Color = "#FF3B30", Words = "do not disturb alerts badge banner sound bubble preview mute focus", Make = Notes_ },
            new Sec { Name = "Sound", Glyph = 0xE767, Color = "#FF2D55", Words = "volume speaker microphone output input", Make = r => { Card(r, "", "Output volume", Slider(230, Audio.Volume, q => Audio.Volume = q)); Card(r, "Devices", "Output and input devices", Link("ms-settings:sound"), "Volume for each app", Link("ms-settings:apps-volume")); } }, null,
            new Sec { Name = "General", Glyph = 0xE713, Color = "#8E8E93", Words = "about update storage date time language login items software", Make = General },
            new Sec { Name = "Appearance", Glyph = 0xE790, Color = "#1D1D1F", Words = "dark light theme glass menu bar auto night day evening", Make = Look },
            new Sec { Name = "Text", Glyph = 0xE8D2, Color = "#0A84FF", Words = "font size bold weight letter word spacing kerning leading line read typeface", Make = Type_ },
            new Sec { Name = "Desktop & Dock", Glyph = 0xE7F4, Color = "#1D1D1F", Words = "dock size magnification hide widgets windows genie buttons pointer icons", Make = Dock_ },
            new Sec { Name = "Widgets", Glyph = 0xF246, Color = "#FF9500", Words = "clock analog digital date calendar note photo battery cpu memory desktop", Make = Widgets_ },
            new Sec { Name = "Displays", Glyph = 0xE7F8, Color = "#0A84FF", Words = "screen resolution brightness night scale monitor second two arrange main dock", Make = Disp },
            new Sec { Name = "Wallpaper", Glyph = 0xE91B, Color = "#30B0C7", Words = "background picture", Make = Walls },
            new Sec { Name = "Lock Screen", Glyph = 0xE785, Color = "#1D1D1F", Words = "login sign in startup boot logo sound chime", Make = Lock }, null,
            new Sec { Name = "Keyboard", Glyph = 0xE765, Color = "#8E8E93", Words = "repeat delay typing input language shortcuts", Make = r => { Card(r, "", "Key repeat rate", Slider(230, Read(0x0A) / 31.0, q => Put(0x0B, (int)Math.Round(q * 31), IntPtr.Zero, 3)), "Delay until repeat (long to short)", Slider(230, 1 - Read(0x16) / 3.0, q => Put(0x17, (int)Math.Round((1 - q) * 3), IntPtr.Zero, 3))); Card(r, "Text input", "Typing and spelling", Link("ms-settings:typing"), "Input languages", Link("ms-settings:regionlanguage")); } },
            new Sec { Name = "Mouse", Glyph = 0xE962, Color = "#8E8E93", Words = "pointer tracking speed scroll cursor", Make = r => { Card(r, "", "Tracking speed", Slider(230, (Read(0x70) - 1) / 19.0, q => Put(0x71, 0, (IntPtr)(1 + (int)Math.Round(q * 19)), 3)), "Scrolling speed", Slider(230, (Read(0x68) - 1) / 14.0, q => Put(0x69, 1 + (int)Math.Round(q * 14), IntPtr.Zero, 3)), "Black pointer", Flag("cursor", "1", delegate { if (Pointer.On) Pointer.Apply(); else Pointer.Restore(); })); Card(r, "More", "Buttons and pointer size", Link("ms-settings:mousetouchpad")); } },
            new Sec { Name = "Printers", Glyph = 0xE749, Color = "#8E8E93", Words = "scanner print", Make = r => { Card(r, "", "Printers and scanners", Link("ms-settings:printers")); } }, null,
            new Sec { Name = "Apps", Glyph = 0xE71D, Color = "#0A84FF", Words = "uninstall default startup", Make = r => { Card(r, "", "Installed apps", Link("ms-settings:appsfeatures"), "Default apps", Link("ms-settings:defaultapps"), "Apps that open at login", Link("ms-settings:startupapps")); } },
            new Sec { Name = "Users", Glyph = 0xE77B, Color = "#0A84FF", Words = "account password sign in profile picture photo", Make = Users },
            new Sec { Name = "Privacy & Security", Glyph = 0xE72E, Color = "#0A84FF", Words = "camera microphone location antivirus firewall", Make = r => { Card(r, "Privacy", "Location", Link("ms-settings:privacy-location"), "Camera", Link("ms-settings:privacy-webcam"), "Microphone", Link("ms-settings:privacy-microphone"), "All permissions", Link("ms-settings:privacy")); Card(r, "Security", "Windows Security", Link("windowsdefender:")); } },
            new Sec { Name = "Energy", Glyph = 0xE945, Color = "#34C759", Words = "battery power sleep", Make = r => { Card(r, "", "Screen, sleep and power mode", Link("ms-settings:powersleep")); } } };

        static void Net(StackPanel r)
        {
            bool up, wifi; string name; App.NetState(out up, out wifi, out name); string ip = "–", gw = "–", dns = "–", sp = "–";
            try { var n = NetworkInterface.GetAllNetworkInterfaces().FirstOrDefault(z => z.Name == name); if (n != null) { var p = n.GetIPProperties(); Func<IEnumerable<System.Net.IPAddress>, string> v4 = l => { var a = l.FirstOrDefault(z => z.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork); return a == null ? "–" : a.ToString(); }; ip = v4(p.UnicastAddresses.Select(z => z.Address)); gw = v4(p.GatewayAddresses.Select(z => z.Address)); dns = v4(p.DnsAddresses); sp = n.Speed >= 1000000000 ? n.Speed / 1000000000.0 + " Gbps" : n.Speed / 1000000 + " Mbps"; } } catch { }
            Card(r, "", wifi ? "Wi-Fi" : "Ethernet", Dot(up), "Connection", Say(up ? name : "–"), "IP address", Say(ip), "Router", Say(gw), "DNS server", Say(dns), "Link speed", Say(sp));
            Card(r, "More", "Choose a Wi-Fi network", Link("ms-availablenetworks:"), "VPN", Link("ms-settings:network-vpn"), "Proxy", Link("ms-settings:network-proxy"), "Network details", Link("ms-settings:network-status"));
        }
        static void General(StackPanel r)
        {
            string cpu = "", os = ""; try { using (var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0")) cpu = System.Text.RegularExpressions.Regex.Replace((string)k.GetValue("ProcessorNameString"), @"\((R|TM)\)| CPU| @.*$", "").Trim(); } catch { }
            try { using (var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion")) os = (int.Parse((string)k.GetValue("CurrentBuild")) >= 22000 ? "Windows 11 " : "Windows 10 ") + k.GetValue("DisplayVersion"); } catch { }
            Card(r, "About", "Name", Say(Environment.MachineName), "Chip", Say(cpu), "Memory", Say(Math.Round(new Sys.Mem().TotalGB) + " GB"), "System", Say(os), "ashikuOS", Say("Launcher " + App.Version));
            var rows = new List<object>(); foreach (var d in DriveInfo.GetDrives()) try { if (!d.IsReady || d.TotalSize == 0) continue; double f = 1 - d.AvailableFreeSpace / (double)d.TotalSize; var v = new StackPanel { Orientation = Orientation.Horizontal }; var bar = new Grid { Width = 170, Height = 9 }; bar.Children.Add(new Border { CornerRadius = new CornerRadius(4.5), Background = UI.B(UI.Dark ? "#505157" : "#E3E4E8") }); bar.Children.Add(new Border { CornerRadius = new CornerRadius(4.5), Background = UI.B(f > .9 ? "#FF3B30" : "#0A84FF"), Width = Math.Max(9, 170 * f), HorizontalAlignment = HorizontalAlignment.Left }); v.Children.Add(bar); var t = UI.T(Math.Round(d.AvailableFreeSpace / 1073741824.0) + " GB free", 12, UI.Sub); t.Width = 86; t.TextAlignment = TextAlignment.Right; v.Children.Add(t); rows.Add((d.VolumeLabel == "" ? "Local Disk" : d.VolumeLabel) + " (" + d.Name.TrimEnd('\\') + ")"); rows.Add(v); } catch { }
            string ready = Updates.Ready; var act = Button(ready != null ? "Update Now" : "Check Now", delegate { if (Updates.Busy) return; if (Updates.Ready != null) Updates.Install(); else Updates.Check(true); }); if (Updates.Built || Updates.Busy) { act.Opacity = .45; act.IsHitTestVisible = false; }
            Card(r, "ashikuOS updates", "Update by itself", Switch(Updates.On, Updates.Set), Updates.Line, act, "What is new", Link(Updates.News)); Note(r, "Looks on GitHub once a day and installs the next time ashikuOS opens. Nothing about you is sent.");
            Card(r, "Storage", rows.ToArray()); Card(r, "More", "Light mode for slower computers", Flag("light", App.LightDefault, App.LightChanged), "Open ashikuOS at login", Switch(File.Exists(App.LoginLink), v => App.ToggleLogin()), "Get ready behind the lock screen", Flag("early", "0", delegate { }), "Windows Update", Link("ms-settings:windowsupdate"), "Date and time", Link("ms-settings:dateandtime"), "Language and region", Link("ms-settings:regionlanguage"), "Everything else in Windows Settings", Link("ms-settings:")); Note(r, "Get ready behind the lock screen: after Restart or Shut Down from the ashikuOS menu, Windows signs you in at the next start and locks at once. ashikuOS and your other startup apps open meanwhile. Your password is still asked.");
        }
        static void Notes_(StackPanel r)
        {
            Action soon = App.Soon; Card(r, "", "Do Not Disturb", Flag("notequiet", "0", App.Restyle), "Show banners", Flag("notebanner", "1", soon), "Show what the message says", Flag("notepreview", "1", soon), "Red bubble with a number in the Dock", Flag("notebadge", "1", soon), "Play a sound", Flag("notesound", "1", soon), "Sound", Tunes());
            Note(r, Notes.WindowsShows ? "Windows is showing its own banners now, so those of ashikuOS wait. Turn on Do not disturb in Windows to see these instead." : "A click on a banner opens the app. Everything that came in is under the clock in the menu bar.");
            var rows = new List<object>(); foreach (var a in Notes.Senders) { var q = a; rows.Add(a.Name); rows.Add(Switch(!Notes.Muted(a.Id), v => Notes.Mute(q, !v))); } if (rows.Count > 0) { Card(r, "Apps", rows.ToArray()); Note(r, "An app that is off gives no banner, sound or bubble. It stays in the list under the clock."); }
            Card(r, "Windows", "Notifications in Windows", Link("ms-settings:notifications"), "Focus", Link("ms-settings:quiethours")); Note(r, "ashikuOS reads the list Windows keeps on this computer. Nothing is sent anywhere.");
        }
        static FrameworkElement Tunes()
        {
            var p = new StackPanel { Orientation = Orientation.Horizontal }; Action draw = null; draw = delegate { p.Children.Clear(); foreach (string s in Ding.Names) { string q = s; var b = (Border)Button(s, delegate { Conf.Set("noteding", q); Ding.Play(); draw(); }); b.Margin = new Thickness(6, 0, 0, 0); if (s == Ding.Now) { b.Background = UI.Blue; ((TextBlock)b.Child).Foreground = Brushes.White; } p.Children.Add(b); } }; draw(); return p;
        }
        static FrameworkElement Hour(bool dusk)
        {
            var p = new StackPanel { Orientation = Orientation.Horizontal }; var t = Say(Daylight.Clock(dusk ? Daylight.Dusk : Daylight.Dawn)); t.Width = 92; ((TextBlock)t).TextAlignment = TextAlignment.Center;
            Action<int> by = m => { Daylight.Move(dusk, m); if (W != null) Go("Appearance"); }; p.Children.Add(Button("–", delegate { by(-30); })); p.Children.Add(t); p.Children.Add(Button("+", delegate { by(30); })); return p;
        }
        static void Look(StackPanel r)
        {
            var two = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 12, 0, 8) };
            for (int i = 0; i < 3; i++)
            {
                int no = i; bool on = Daylight.On ? i == 2 : i == (UI.Dark ? 1 : 0); var both = new Grid { Width = 128, Height = 80 };
                foreach (bool dk in i == 2 ? new[] { false, true } : new[] { i == 1 })
                {
                    var c = new Canvas { Width = 128, Height = 80, ClipToBounds = true, Background = Icons.Grad(dk ? "#3A2E78" : "#9ED8F5", dk ? "#101527" : "#5FA8E8") }; var w = new Border { Width = 86, Height = 56, CornerRadius = new CornerRadius(6), Background = UI.B(dk ? "#2B2C31" : "#FFFFFF") }; Canvas.SetLeft(w, 30); Canvas.SetTop(w, 20); c.Children.Add(w); string[] lc = { "#FF5F57", "#FEBC2E", "#28C840" }; for (int k = 0; k < 3; k++) { var e = new Ellipse { Width = 6, Height = 6, Fill = UI.B(lc[k]) }; Canvas.SetLeft(e, 36 + k * 9); Canvas.SetTop(e, 26); c.Children.Add(e); } for (int k = 0; k < 3; k++) { var e = new Border { Width = 60 - k * 14, Height = 4, CornerRadius = new CornerRadius(2), Background = UI.B(dk ? "#55FFFFFF" : "#28000000") }; Canvas.SetLeft(e, 38); Canvas.SetTop(e, 42 + k * 9); c.Children.Add(e); }
                    if (i == 2 && dk) c.Clip = new RectangleGeometry(new Rect(64, 0, 64, 80)); both.Children.Add(c);
                }
                both.Clip = new RectangleGeometry(new Rect(0, 0, 128, 80), 7, 7); var b = new Border { CornerRadius = new CornerRadius(10), BorderThickness = new Thickness(3), BorderBrush = on ? UI.Blue : Brushes.Transparent, Padding = new Thickness(2), Child = both }; var v = new StackPanel { Margin = new Thickness(9, 0, 9, 0), Background = Brushes.Transparent }; v.Children.Add(b); var t = UI.T(i == 2 ? "Auto" : i == 1 ? "Dark" : "Light", 12.5, UI.Text, on ? FontWeights.SemiBold : FontWeights.Normal); t.HorizontalAlignment = HorizontalAlignment.Center; t.Margin = new Thickness(0, 5, 0, 0); v.Children.Add(t);
                UI.Click(v, delegate { if (no == (Daylight.On ? 2 : UI.Dark ? 1 : 0)) return; bool was = UI.Dark; if (no == 2) Daylight.Set(true); else { Conf.Set("autodark", "0"); if (UI.Dark != (no == 1)) App.ToggleDark(); } if (W != null && UI.Dark != was && no != 2) { W.Close(); Open("Appearance"); } else if (W != null) Go("Appearance"); }); two.Children.Add(v);
            }
            r.Children.Add(two);
            if (Daylight.On) { Card(r, "", "Dark from", Hour(true), "Light from", Hour(false)); Note(r, "Changes by the clock. If you switch Dark Mode by hand, that stays until the next change."); }
            Card(r, "Glass", "Glass clarity", Slider(230, Conf.Num("glass", .55), q => { Conf.Set("glass", Conf.S(q)); App.Restyle(); }), "Menu bar", Choice(new[] { "Glass", "Clear" }, Conf.Get("bar", "frost") == "frost" ? 0 : 1, i => { Conf.Set("bar", i == 0 ? "frost" : "clear"); App.Restyle(); }));
            Card(r, "Windows", "Red, yellow and green buttons on the left", Flag("lights", "1", delegate { if (Frames.On) Frames.Start(); else Frames.Stop(); }), "Buttons of a window that fills the screen", Choice(new[] { "Menu bar", "Own row" }, Conf.Get("strip", "0") == "1" ? 1 : 0, i => { Frames.Stop(); Conf.Set("strip", i == 1 ? "1" : "0"); Frames.Start(); }), "Colours of Windows apps", Link("ms-settings:colors"));
        }
        static void Dock_(StackPanel r)
        {
            Action d = App.DockChanged; string[] ps = { "left", "bottom", "right" };
            Card(r, "Dock", "Size", Slider(230, (Conf.Num("size", 54) - 32) / 48, q => { Conf.Set("size", Conf.S(32 + q * 48)); d(); }), "Magnification", Flag("magnify", "1", d), "Magnified size", Slider(230, (Conf.Num("magsize", 1.7) - 1.1) / 1.2, q => { Conf.Set("magsize", Conf.S(1.1 + q * 1.2)); d(); }),
                "Position on screen", Choice(new[] { "Left", "Bottom", "Right" }, Array.IndexOf(ps, Conf.Get("pos", "bottom")), i => { Conf.Set("pos", ps[i]); d(); }), "Automatically hide and show the Dock", Flag("autohide", "0", d), "Animate opening applications", Flag("bounce", "1", d), "Show indicators for open applications", Flag("dots", "1", d), "Show recent applications in Dock", Flag("recents", "1", d), "Lock the Dock, so that nothing is moved by accident", Flag("docklock", "0", delegate { }));
            Card(r, "Desktop", "Click wallpaper to hide all windows", Flag("reveal", "0", delegate { }), "Icons from your Mac", Button("Import…", MacIcons.Pick));
            Card(r, "Windows", "Genie effect when minimising", Flag("genie", "1", delegate { }), "Mac-style Alt+Tab and Win+Tab", Flag("switcher", "1", delegate { }), "Windows key opens Launchpad", Flag("winkey", "1", delegate { }), "Open folders in Finder, not File Explorer", Flag("adopt", "1", delegate { }), "Open pictures in Preview", Flag("viewer", "1", delegate { }), "“Refresh” in right-click menus", Flag("refresh", "1", delegate { }));
        }
        static void Disp(StackPanel r)
        {
            var l = Displays.All; bool many = l.Count > 1; r.Children.Add(new Border { CornerRadius = new CornerRadius(10), Background = UI.B(UI.Dark ? "#333439" : "#FFFFFF"), BorderBrush = UI.Line, BorderThickness = new Thickness(.8), Margin = new Thickness(0, 10, 0, 0), Child = Displays.Map(500, many ? 210 : 150) }); if (many) Note(r, "Drag the displays so that they stand as they do on your desk. The one with the white bar is the main display.");
            var rows = new List<object>(); int n = 1; foreach (var s in l) { rows.Add("Display " + n++ + (s.Primary ? " (main)" : "")); rows.Add(Say(s.Bounds.Width + " × " + s.Bounds.Height)); } Card(r, "", rows.ToArray());
            if (many)
            {
                var two = new List<object> { "Main display", Choice(Displays.Names, l.FindIndex(s => s.Primary), i => { if (!l[i].Primary) W.Dispatcher.BeginInvoke((Action)delegate { Displays.Change(l.Select(s => new Rect(s.Bounds.X, s.Bounds.Y, s.Bounds.Width, s.Bounds.Height)).ToArray(), l[i]); }); }), "Dock on", Choice(Displays.Names, l.FindIndex(s => s.DeviceName == Displays.Dock.DeviceName), i => { Displays.PutDock(l[i]); Go("Displays"); }), "A wallpaper for each display", Flag("wallsplit", "0", delegate { App.Repaper(); Go("Displays"); }) };
                if (Displays.Split) { two.Add("Wallpapers"); two.Add(Button("Choose…", delegate { Go("Wallpaper"); })); } if (Displays.CanUndo) { two.Add("Back to the last arrangement"); two.Add(Button("Undo", Displays.Undo)); } Card(r, "Use", two.ToArray()); Note(r, "The main display has the desktop files, the widgets, Spotlight and Launchpad.");
            }
            Card(r, "Change", "Resolution and scale", Link("ms-settings:display"), "Night light", Link("ms-settings:nightlight"), "Refresh rate and HDR", Link("ms-settings:display-advanced"));
        }
        static void Widgets_(StackPanel r)
        {
            Card(r, "", "Widgets on the desktop", Flag("widgets", "1", App.Rewidget), "Clock", Choice(new[] { "Analog", "Digital" }, Conf.Get("clockface", "analog") == "digital" ? 1 : 0, i => { Conf.Set("clockface", i == 1 ? "digital" : "analog"); App.Rewidget(); }));
            string[] says = { "Clock", "Today's date", "Computer: processor, memory and disk", "Calendar of this month", "Note", "Photo", "Battery" }; var rows = new List<object>(); var on = Desk.Chosen; for (int i = 0; i < Desk.Kinds.Length; i++) { string k = Desk.Kinds[i]; rows.Add(says[i]); rows.Add(Switch(on.Contains(k), v => Desk.Choose(k, v))); } Card(r, "Choose widgets", rows.ToArray());
            Card(r, "Content", "Note", Button("Edit…", Desk.EditNote), "Photo", Button("Choose…", Desk.PickPhoto)); Note(r, "Right-click a widget on the desktop to move it, change it or remove it.");
        }
        static DispatcherTimer relet;
        static void Relet(int ms) { if (relet == null) { relet = new DispatcherTimer(); relet.Tick += delegate { relet.Stop(); UI.Reletter(); App.Restyle(); if (W != null) { W.FontFamily = UI.Font; Go(at); } }; } relet.Stop(); relet.Interval = TimeSpan.FromMilliseconds(ms); relet.Start(); }
        static void Type_(StackPanel r)
        {
            var show = new StackPanel { Margin = new Thickness(16, 13, 16, 14) }; show.Children.Add(UI.T("The quick brown fox jumps", 22, UI.Text, FontWeights.SemiBold)); var line = UI.T("Pack my box with five dozen liquor jugs. This is how text looks in windows, folders and widgets on your desktop, 0123456789.", 13, UI.Text); line.TextWrapping = TextWrapping.Wrap; line.TextTrimming = TextTrimming.None; line.Margin = new Thickness(0, 5, 0, 0); show.Children.Add(line);
            r.Children.Add(new Border { CornerRadius = new CornerRadius(10), Background = UI.B(UI.Dark ? "#333439" : "#FFFFFF"), BorderBrush = UI.Line, BorderThickness = new Thickness(.8), Child = show, Margin = new Thickness(0, 10, 0, 0) });
            var wrap = new WrapPanel { Margin = new Thickness(10, 9, 4, 3) }; foreach (string z in Lettering.All()) { string n = z; bool on = n == Lettering.Name; var t = UI.T(n == Lettering.Own ? "ashikuOS (Mac-like)" : n.Replace(" Text", ""), 13, on ? Brushes.White : UI.Text); t.FontFamily = Lettering.Family(n, "Text"); var b = new Border { CornerRadius = new CornerRadius(8), Padding = new Thickness(12, 5, 12, 6), Margin = new Thickness(0, 0, 7, 7), Background = on ? UI.Blue : UI.B(UI.Dark ? "#4A4B52" : "#ECEDF1"), Child = t }; UI.Click(b, delegate { Conf.Set("font", n); Relet(1); }); wrap.Children.Add(b); }
            var h = UI.T("Font", 13, UI.Text, FontWeights.SemiBold); h.Margin = new Thickness(12, 14, 0, 6); r.Children.Add(h); r.Children.Add(new Border { CornerRadius = new CornerRadius(10), Background = UI.B(UI.Dark ? "#333439" : "#FFFFFF"), BorderBrush = UI.Line, BorderThickness = new Thickness(.8), Child = wrap });
            Card(r, "Reading", "Size", Choice(new[] { "Small", "Normal", "Large", "Larger" }, Lettering.Step + 1, i => { Conf.Set("textsize", (i - 1).ToString()); Relet(1); }), "Thickness", Choice(new[] { "Thin", "Normal", "Bold" }, Lettering.Weight, i => { Conf.Set("textweight", i.ToString()); Relet(1); }), "Letter edges", Choice(Lettering.Edges, Lettering.EdgeNo, i => { Conf.Set("edges", Lettering.Edges[i]); Relet(1); }), "Line spacing", Slider(200, (Lettering.Line - 1.2) / .6, q => { Conf.Set("leading", Conf.S(1.2 + q * .6)); Relet(350); }), "Kerning (fit pairs like AV together)", Flag("kern", "1", delegate { Relet(1); }));
            if (Lettering.Spaced) Card(r, "Spacing", "Space between letters", Slider(200, (Lettering.Letter + .02) / .12, q => { q = Math.Abs(q - .1667) < .03 ? .1667 : q; Conf.Set("letter", Conf.S(q * .12 - .02)); Relet(350); }), "Space between words", Slider(200, Lettering.Word / .4, q => { Conf.Set("word", Conf.S(q * .4)); Relet(350); })); else Note(r, "Letter and word spacing work with ashikuOS and the other fonts that come with it, not with Windows fonts.");
            Card(r, "", "Back to how it was", Button("Reset", delegate { Lettering.Reset(); Relet(1); })); Note(r, "Folder windows that are already open change when you open them again.");
        }
        static void Users(StackPanel r)
        {
            var f = Face.Round(96); f.HorizontalAlignment = HorizontalAlignment.Center; f.Margin = new Thickness(0, 14, 0, 8); r.Children.Add(f); var n = UI.T(App.User, 17, UI.Text, FontWeights.SemiBold); n.HorizontalAlignment = HorizontalAlignment.Center; n.Margin = new Thickness(0, 0, 0, 6); r.Children.Add(n);
            var choose = Button("Choose…", delegate { if (Face.Pick(W)) { Go("Users"); } }); if (Face.Chosen) Card(r, "Picture", "Use a picture of your own", choose, "Back to my Windows picture", Button("Reset", delegate { Face.Reset(); Go("Users"); })); else Card(r, "Picture", "Use a picture of your own", choose);
            Card(r, "", "Picture on the Windows sign-in screen", Link("ms-settings:yourinfo")); Note(r, "ashikuOS shows your Windows picture unless you choose another one here. The sign-in screen always shows the Windows one.");
            Card(r, "Account", "Password and sign-in", Link("ms-settings:signinoptions"), "Other users", Link("ms-settings:otherusers"));
        }
        static void Lock(StackPanel r)
        {
            bool calm = LockScreen.Calm; var pic = LockScreen.Picture(840, 472); var two = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 12, 0, 4) }; r.Children.Add(two);
            Func<string, bool, UIElement, FrameworkElement> show = (name, soft, over) =>
            {
                var g = new Grid { Width = 244, Height = 137, Clip = new RectangleGeometry(new Rect(0, 0, 244, 137), 10, 10) }; var im = new Image { Source = pic, Stretch = Stretch.UniformToFill }; RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality); if (soft) { im.Effect = new System.Windows.Media.Effects.BlurEffect { Radius = 16 }; im.Margin = new Thickness(-14); } g.Children.Add(im); if (soft) g.Children.Add(new Border { Background = UI.B("#30000000") }); g.Children.Add(over);
                var v = new StackPanel { Margin = new Thickness(6, 0, 6, 0) }; v.Children.Add(g); var t = UI.T(name, 11.5, UI.Sub); t.HorizontalAlignment = HorizontalAlignment.Center; t.Margin = new Thickness(0, 6, 0, 0); v.Children.Add(t); return v;
            };
            Func<string, double, double, FontWeight, TextBlock> w = (t, z, top, wt) => new TextBlock { Text = t, FontSize = z, FontFamily = UI.Big, FontWeight = wt, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, top, 0, 0) };
            var s1 = new StackPanel { VerticalAlignment = VerticalAlignment.Top }; s1.Children.Add(w(DateTime.Now.ToString("h:mm"), 25, 17, FontWeights.SemiBold)); s1.Children.Add(w(DateTime.Now.ToString("dddd, d MMMM", System.Globalization.CultureInfo.InvariantCulture), 7.5, 0, FontWeights.Medium)); two.Children.Add(show("Lock screen", false, s1));
            var s2 = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 10, 0, 0) }; var face = Face.Round(32); face.HorizontalAlignment = HorizontalAlignment.Center; s2.Children.Add(face); s2.Children.Add(w(App.User, 9, 4, FontWeights.SemiBold)); s2.Children.Add(new Border { Width = 58, Height = 10, CornerRadius = new CornerRadius(2), Background = UI.B("#80202028"), BorderBrush = UI.B("#70FFFFFF"), BorderThickness = new Thickness(.6), Margin = new Thickness(0, 6, 0, 0) }); two.Children.Add(show("Password or PIN", !calm, s2));
            Card(r, "Lock and sign-in screen", "Use my wallpaper with the logo", Switch(LockScreen.On, LockScreen.Set), "Clean page, like a Mac", Switch(calm, v => LockScreen.SetCalm(v, delegate { if (at == "Lock Screen" && W != null) Go(at); })), "Hide the Windows logo while starting", Switch(LockScreen.Plain, v => LockScreen.SetPlain(v, delegate { if (at == "Lock Screen" && W != null) Go(at); })), "Lock the computer now", Button("Lock", delegate { N.LockWorkStation(); }));
            Note(r, "Clean page keeps the picture sharp behind your name instead of blurring it, and hides tips, widgets, the network button and words such as Welcome. Windows asks for permission, because this counts for everyone who uses this computer. The clock and the password box itself belong to Windows and stay as they are.\n\nHide the Windows logo while starting leaves the screen plain between the picture of your computer's maker and the sign-in screen, also while Windows finishes an update. Windows asks for permission. Switch it off here before you remove ashikuOS.");
            Card(r, "Startup", "Black screen with the logo", Flag("boot", "1", delegate { }), "Startup sound", Flag("bootsound", "1", delegate { }), "See how it looks", Button("Play", delegate { Boot.Play(true); }));
            Note(r, "Shown when ashikuOS opens. To see it every time you sign in, turn on “Open ashikuOS at login” in General.");
        }
        static int wallOn;
        static void Walls(StackPanel r)
        {
            var l = Displays.All; if (wallOn >= l.Count) wallOn = 0; bool each = Displays.Split && l.Count > 1; var sc = each ? l[wallOn] : null; string cur = each ? Displays.Wall(sc) : Wallpapers.Current;
            if (l.Count > 1) { if (each) Card(r, "", "A wallpaper for each display", Flag("wallsplit", "0", delegate { App.Repaper(); Go("Wallpaper"); }), "Choose for", Choice(Displays.Names, wallOn, i => { wallOn = i; Go("Wallpaper"); })); else Card(r, "", "A wallpaper for each display", Flag("wallsplit", "0", delegate { App.Repaper(); Go("Wallpaper"); })); }
            var p = new WrapPanel { Margin = new Thickness(0, 12, 0, 0) };
            foreach (string n in Wallpapers.All().Concat(cur.StartsWith("Mine:") ? new[] { cur } : new string[0]))
            {
                string k = n; bool on = k == cur; var im = Wallpapers.Thumb(k); if (im == null) continue; var v = new StackPanel { Margin = new Thickness(0, 0, 10, 12), Background = Brushes.Transparent }; v.Children.Add(new Border { BorderThickness = new Thickness(3), CornerRadius = new CornerRadius(11), BorderBrush = on ? UI.Blue : Brushes.Transparent, Padding = new Thickness(1.5), Child = new Border { Width = 146, Height = 88, CornerRadius = new CornerRadius(8), Background = new ImageBrush(im) { Stretch = Stretch.UniformToFill } } });
                var t = UI.T(k.StartsWith("Mine") ? "My picture" : k, 12, UI.Text, on ? FontWeights.SemiBold : FontWeights.Normal); t.HorizontalAlignment = HorizontalAlignment.Center; v.Children.Add(t); UI.Click(v, delegate { Displays.SetWall(sc, k); Go("Wallpaper"); }); p.Children.Add(v);
            }
            r.Children.Add(p); Card(r, "", "Moving wallpapers move", Flag("motion", "1", App.Repaper), "Use a picture of your own", Button("Choose…", delegate { var f = new Microsoft.Win32.OpenFileDialog { Title = "Choose a wallpaper", Filter = "Pictures|*.jpg;*.jpeg;*.png;*.bmp" }; if (f.ShowDialog(W) != true) return; if (sc != null) Displays.SetWall(sc, "Mine:" + f.FileName); else { Conf.Set("wallfile", f.FileName); Conf.Set("wall", "Mine"); App.Repaper(); } Go("Wallpaper"); }));
            Note(r, "Solar System, Circuit, Orbit, Code, Interface, Bezier, Silk, Hearts, Blossom, Together, Rain, Moon Cat, Ducks, Floating and Mist are alive: they move, and follow the mouse a little. They stop while a window covers them. Only the ashikuOS desktop changes. Your Windows wallpaper stays as it is and comes back when you quit.");
        }

        static void Side()
        {
            side.Children.Clear(); string q = query.Trim().ToLowerInvariant();
            if (q == "") { var me = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(6, 4, 0, 12), Background = Brushes.Transparent }; me.Children.Add(Face.Round(40)); var v = new StackPanel { Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center }; v.Children.Add(UI.T(App.User, 13.5, UI.Text, FontWeights.SemiBold)); v.Children.Add(UI.T("This computer", 11.5, UI.Sub)); me.Children.Add(v); UI.Click(me, delegate { Go("Users"); }); side.Children.Add(me); }
            foreach (var z in secs)
            {
                if (z == null) { if (q == "") side.Children.Add(new Border { Height = 12 }); continue; } if (q != "" && !(z.Name.ToLowerInvariant() + " " + z.Words).Contains(q)) continue; var s = z; bool on = s.Name == at; var h = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(7, 0, 0, 0) };
                h.Children.Add(new Border { Width = 22, Height = 22, CornerRadius = new CornerRadius(5.5), Background = UI.B(s.Color == "#1D1D1F" && UI.Dark ? "#5A5B62" : s.Color), Child = UI.G(s.Glyph, 12.5, Brushes.White) }); var t = UI.T(s.Name, 13, on ? Brushes.White : UI.Text); t.Margin = new Thickness(8, 0, 0, 0); h.Children.Add(t);
                var b = new Border { Height = 30, CornerRadius = new CornerRadius(7), Background = on ? UI.Blue : Brushes.Transparent, Child = h }; UI.Click(b, delegate { Go(s.Name); }); side.Children.Add(b);
            }
        }
        // The window is made anew in the other colours, but only while it is in front, so nothing jumps forward by itself.
        public static void Recolour() { if (W == null || !W.IsActive) return; string p = at; W.Dispatcher.BeginInvoke((Action)delegate { if (W == null) return; W.Close(); Open(p); }); }
        // After the screens changed.
        public static void Again() { if (W != null && (at == "Displays" || at == "Wallpaper")) Go(at); }
        static void Fresh() { if (W == null || at != "General") return; double y = view.VerticalOffset; Go(at); view.UpdateLayout(); view.ScrollToVerticalOffset(y); }
        static void Go(string name) { at = name; head.Text = name; var s = secs.First(z => z != null && z.Name == name); var r = new StackPanel { Margin = new Thickness(22, 0, 22, 24) }; s.Make(r); view.Content = r; view.ScrollToTop(); Side(); }

        // Windows addresses that have a page of their own here.
        static readonly Dictionary<string, string> map = new Dictionary<string, string> { { "ms-settings:", "General" }, { "ms-settings:network-status", "Network" }, { "ms-settings:bluetooth", "Bluetooth" }, { "ms-settings:display", "Displays" }, { "ms-settings:batterysaver", "Energy" } };
        public static bool Take(string uri) { string p; if (App.Test || !map.TryGetValue(uri, out p)) return false; Open(p); return true; }

        public static bool Mine(IntPtr h) { return W != null && new System.Windows.Interop.WindowInteropHelper(W).Handle == h; }
        public static void Open() { Open("Desktop & Dock"); }
        public static void Open(string pane)
        {
            if (W != null) { if (N.IsIconic(new System.Windows.Interop.WindowInteropHelper(W).Handle)) Genie.Restore(new System.Windows.Interop.WindowInteropHelper(W).Handle); W.Activate(); Go(pane); return; }
            query = ""; double ht = Math.Min(680, UI.PH - 170); var g = new Grid { Height = ht, Width = 800 }; g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(232) }); g.ColumnDefinitions.Add(new ColumnDefinition());
            var sb = new Border { CornerRadius = new CornerRadius(12, 0, 0, 12), Background = UI.B(UI.Dark ? "#232429" : "#E8EBF1"), BorderBrush = UI.Line, BorderThickness = new Thickness(0, 0, 1, 0), Margin = new Thickness(1) }; g.Children.Add(sb); var dp = new DockPanel { Margin = new Thickness(10, 46, 10, 10) }; sb.Child = dp;
            var fb = new Border { Height = 28, CornerRadius = new CornerRadius(7), Background = UI.B(UI.Dark ? "#18FFFFFF" : "#12000000"), Margin = new Thickness(0, 0, 0, 10) }; var fg = new Grid(); var gl = UI.G(0xE721, 12, UI.Sub); gl.HorizontalAlignment = HorizontalAlignment.Left; gl.Margin = new Thickness(9, 0, 0, 0); fg.Children.Add(gl); var hint = UI.T("Search", 12.5, UI.Sub); hint.Margin = new Thickness(29, 0, 0, 0); hint.IsHitTestVisible = false; fg.Children.Add(hint);
            var find = new TextBox { Background = Brushes.Transparent, BorderThickness = new Thickness(0), Foreground = UI.Text, CaretBrush = UI.Text, FontSize = UI.Size(12.5), Margin = new Thickness(26, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center }; find.TextChanged += delegate { hint.Visibility = find.Text == "" ? Visibility.Visible : Visibility.Hidden; query = find.Text; Side(); }; fg.Children.Add(find); fb.Child = fg; DockPanel.SetDock(fb, System.Windows.Controls.Dock.Top); dp.Children.Add(fb);
            side = new StackPanel(); dp.Children.Add(new ScrollViewer { Content = side, VerticalScrollBarVisibility = ScrollBarVisibility.Hidden });
            var main = new Grid(); Grid.SetColumn(main, 1); g.Children.Add(main); main.RowDefinitions.Add(new RowDefinition { Height = new GridLength(50) }); main.RowDefinitions.Add(new RowDefinition()); head = UI.T("", 16, UI.Text, FontWeights.Bold); head.Margin = new Thickness(24, 6, 0, 0); main.Children.Add(head);
            view = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(0, 0, 2, 12) }; view.Resources.Add(typeof(System.Windows.Controls.Primitives.ScrollBar), FinderWin.BarStyle()); Grid.SetRow(view, 1); main.Children.Add(view); Go(pane);
            W = Dialogs.Panel(g, 800, true); W.Title = "System Settings"; W.Topmost = false; W.Closed += delegate { W = null; Updates.Changed -= Fresh; }; Updates.Changed += Fresh;
        }
    }
}
