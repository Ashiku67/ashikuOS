using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using Microsoft.Win32;

[assembly: AssemblyTitle("ashikuOS Setup")]
[assembly: AssemblyProduct("ashikuOS")]
[assembly: AssemblyCompany("Ashikul Islam")]

// The installer. It carries the program and its fonts inside itself, installs for the current user only (no administrator
// rights), and leaves a copy of itself behind as the uninstaller that Windows Settings > Apps opens.
//   --update (keep shortcuts, open again afterwards)  --silent  --to <folder>  --no-shortcuts  --no-start  --uninstall
static class Setup
{
    const string Key = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\ashikuOS", Logo = "F1 M610,86 H800 C925,86 1000,766 1160,766 H962 C805,766 755,86 610,86 Z M80,517 L1187,282 L1150,470 Z M260,766 C405,766 460,86 602,86 H792 C650,86 590,766 446,766 Z M962,766 C1085,766 1110,500 1187,282 L1350,355 C1290,560 1240,766 1158,766 Z M1226,226 A80,80 0 1 1 1386,226 A80,80 0 1 1 1226,226 Z";
    static readonly Assembly me = typeof(Setup).Assembly; static string to; static bool fresh = true, links = true, desk = true, login, start = true;
    static string Version { get { var v = me.GetName().Version; return v.Major + "." + v.Minor; } }
    static string Exe { get { return Path.Combine(to, "ashikuOS.exe"); } }
    static string Dir(Environment.SpecialFolder f) { return Environment.GetFolderPath(f); }

    [STAThread]
    static int Main(string[] a)
    {
        bool gone = a.Contains("--uninstall"), quiet = a.Contains("--silent"); int i = Array.IndexOf(a, "--to"); fresh = !a.Contains("--update"); links = fresh && !a.Contains("--no-shortcuts"); start = !a.Contains("--no-start");
        to = i >= 0 && i + 1 < a.Length ? Path.GetFullPath(a[i + 1]) : gone ? Path.GetDirectoryName(me.Location) : Path.Combine(Dir(Environment.SpecialFolder.LocalApplicationData), @"Programs\ashikuOS");
        if (gone && !a.Contains("--moved"))
        {
            // A program cannot delete itself, so the work is done by a copy in the temporary folder.
            string t = Path.Combine(Path.GetTempPath(), "ashikuOS-uninstall-" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".exe"); File.Copy(me.Location, t, true); Process.Start(new ProcessStartInfo(t, "--uninstall --moved --to \"" + to.TrimEnd('\\') + "\"" + (quiet ? " --silent" : "") + (links ? "" : " --no-shortcuts")) { UseShellExecute = false }); return 0;
        }
        if (quiet) try { if (gone) Remove(); else Install(delegate { }); return 0; } catch (Exception e) { Console.Error.WriteLine(e.Message); return 1; }
        finally { /* an update opens ashikuOS again, also when it failed */ if (!fresh && File.Exists(Exe)) Process.Start(new ProcessStartInfo(Exe) { UseShellExecute = true, WorkingDirectory = to }); }
        var app = new Application(); app.Run(Ui(gone)); return 0;
    }

    static void Run(string arg) { if (!File.Exists(Exe)) return; using (var p = Process.Start(new ProcessStartInfo(Exe, arg) { UseShellExecute = false })) p.WaitForExit(15000); }
    // Asks the running copy in this folder to quit, and waits until its files are free.
    static void Close()
    {
        if (!File.Exists(Exe)) return; Run("--quit"); for (int i = 0; i < 60; i++) { try { using (File.Open(Exe, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) return; } catch (IOException) { Thread.Sleep(250); } } throw new IOException("ashikuOS is still running. Quit it and try again.");
    }
    static void Unpack(string name, string file) { Directory.CreateDirectory(Path.GetDirectoryName(file)); string part = file + ".new"; using (var s = me.GetManifestResourceStream(name)) using (var o = File.Create(part)) s.CopyTo(o); /* the old file goes only when the new one is complete */ File.Delete(file); File.Move(part, file); }
    static void Link(Environment.SpecialFolder where)
    {
        dynamic sh = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")); dynamic k = sh.CreateShortcut(Path.Combine(Dir(where), "ashikuOS.lnk")); k.TargetPath = Exe; k.WorkingDirectory = to; k.Save();
    }
    static void Install(Action<double> at)
    {
        if (Directory.Exists(Path.Combine(to, "src"))) throw new IOException("That folder holds the source code. Choose another one."); at(.05); Close(); var names = me.GetManifestResourceNames().Where(z => z.StartsWith("app/")).OrderBy(z => z.EndsWith(".exe")).ToList(); double n = 0;
        foreach (string s in names) { Unpack(s, Path.Combine(to, s.Substring(4).Replace('/', '\\'))); at(.1 + .75 * ++n / names.Count); }
        string un = Path.Combine(to, "Uninstall.exe"); if (!string.Equals(un, me.Location, StringComparison.OrdinalIgnoreCase)) File.Copy(me.Location, un, true); at(.9);
        foreach (string old in new[] { "Install.bat", "Uninstall.bat", "install.ps1", "uninstall.ps1" }) try { File.Delete(Path.Combine(to, old)); } catch { }
        if (links)
        {
            Link(Environment.SpecialFolder.Programs); if (desk) Link(Environment.SpecialFolder.DesktopDirectory); if (login) Link(Environment.SpecialFolder.Startup);
            using (var k = Registry.CurrentUser.CreateSubKey(Key)) { k.SetValue("DisplayName", "ashikuOS"); k.SetValue("DisplayVersion", Version); k.SetValue("Publisher", "Ashikul Islam"); k.SetValue("DisplayIcon", Exe); k.SetValue("InstallLocation", to); k.SetValue("URLInfoAbout", "https://github.com/Ashiku67/ashikuOS"); k.SetValue("UninstallString", "\"" + un + "\" --uninstall"); k.SetValue("QuietUninstallString", "\"" + un + "\" --uninstall --silent"); k.SetValue("NoModify", 1); k.SetValue("NoRepair", 1); k.SetValue("EstimatedSize", (int)(new DirectoryInfo(to).GetFiles("*", SearchOption.AllDirectories).Sum(z => z.Length) / 1024)); }
        }
        // An update leaves shortcuts as the person has them; only the version in Windows Settings > Apps changes.
        if (!fresh) using (var k = Registry.CurrentUser.OpenSubKey(Key, true)) if (k != null && string.Equals((k.GetValue("InstallLocation") as string ?? "").TrimEnd('\\'), to.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)) k.SetValue("DisplayVersion", Version);
        at(1);
    }
    static void Remove()
    {
        if (!File.Exists(Exe) || Directory.Exists(Path.Combine(to, "src"))) throw new IOException("ashikuOS is not installed in this folder."); Close(); Run("--restore");
        foreach (var f in new[] { Environment.SpecialFolder.Programs, Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.Startup })
        {
            string l = Path.Combine(Dir(f), "ashikuOS.lnk"); if (!File.Exists(l)) continue; dynamic sh = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")); string t = sh.CreateShortcut(l).TargetPath; if (string.Equals(t, Exe, StringComparison.OrdinalIgnoreCase)) File.Delete(l);
        }
        try { dynamic ts = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service")); ts.Connect(); dynamic tf = ts.GetFolder("\\"); string tn = "ashikuOS at login (" + Environment.UserName + ")"; if (string.Equals((string)tf.GetTask(tn).Definition.Actions.Item(1).Path, Exe, StringComparison.OrdinalIgnoreCase)) tf.DeleteTask(tn, 0); } catch (Exception) { /* there is none */ }
        // Only what ashikuOS put there itself; anything else in the folder stays.
        foreach (string f in new[] { "ashikuOS.exe", "Uninstall.exe", "Restore taskbar.bat", "Export icons from my Mac.command", "LICENSE", "README.md", "Uninstall.bat", "uninstall.ps1" }) for (int i = 0; i < 20; i++) try { File.Delete(Path.Combine(to, f)); break; } catch (Exception) { Thread.Sleep(200); }
        string d = Path.Combine(to, "data"); if (Directory.Exists(d)) Directory.Delete(d, true); if (Directory.Exists(to) && !Directory.EnumerateFileSystemEntries(to).Any()) Directory.Delete(to);
        using (var k = Registry.CurrentUser.OpenSubKey(Key)) if (k == null || !string.Equals(k.GetValue("InstallLocation") as string, to, StringComparison.OrdinalIgnoreCase)) return; Registry.CurrentUser.DeleteSubKeyTree(Key, false);
    }

    static Brush B(string c) { var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(c)); b.Freeze(); return b; }
    static TextBlock T(string s, double z, string c, FontWeight w) { return new TextBlock { Text = s, FontSize = z, Foreground = B(c), FontWeight = w, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center }; }
    static Border Button(string s, string bg, string fg, Action a)
    {
        var b = new Border { Height = 38, CornerRadius = new CornerRadius(19), Background = B(bg), Cursor = Cursors.Hand, Child = new TextBlock { Text = s, FontSize = 14.5, FontWeight = FontWeights.SemiBold, Foreground = B(fg), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } }; bool dn = false;
        b.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { dn = true; b.Opacity = .75; e.Handled = true; }; b.MouseLeave += delegate { dn = false; b.Opacity = 1; }; b.MouseLeftButtonUp += delegate { b.Opacity = 1; if (dn) { dn = false; a(); } }; return b;
    }
    static FrameworkElement Tick(string s, bool on, Action<bool> set)
    {
        var r = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 5, 0, 5), Background = Brushes.Transparent, Cursor = Cursors.Hand }; var mark = new System.Windows.Shapes.Path { Data = Geometry.Parse("M4,9 L7.5,12.5 L14,5"), Stroke = Brushes.White, StrokeThickness = 2, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round }; var box = new Border { Width = 18, Height = 18, CornerRadius = new CornerRadius(5), Child = mark };
        Action paint = delegate { box.Background = B(on ? "#0A7AFF" : "#33FFFFFF"); mark.Visibility = on ? Visibility.Visible : Visibility.Hidden; }; paint(); r.Children.Add(box); r.Children.Add(new TextBlock { Text = s, FontSize = 13.5, Foreground = B("#E8E8EC"), Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center }); r.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; }; r.MouseLeftButtonUp += delegate { on = !on; set(on); paint(); }; return r;
    }
    static Window Ui(bool gone)
    {
        var w = new Window { Title = gone ? "Remove ashikuOS" : "ashikuOS Setup", Width = 500, Height = 500, WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = Brushes.Transparent, ResizeMode = ResizeMode.CanMinimize, WindowStartupLocation = WindowStartupLocation.CenterScreen, FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI"), UseLayoutRounding = true };
        var g = new Grid { Margin = new Thickness(30) }; w.Content = g; g.Children.Add(new Border { CornerRadius = new CornerRadius(14), Background = new LinearGradientBrush((Color)ColorConverter.ConvertFromString("#26272C"), (Color)ColorConverter.ConvertFromString("#0B0B0D"), 90), BorderBrush = B("#33FFFFFF"), BorderThickness = new Thickness(1), Effect = new DropShadowEffect { BlurRadius = 30, ShadowDepth = 8, Direction = 270, Opacity = .5 } });
        w.MouseLeftButtonDown += delegate { try { w.DragMove(); } catch { } }; bool busy = false; w.Closing += delegate(object o, System.ComponentModel.CancelEventArgs e) { e.Cancel = busy; };
        var dots = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(14), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Background = Brushes.Transparent }; string[] col = { "#FF5F57", "#FEBC2E", "#5A5B60" }, sign = { "M4.5,4.5 L10.5,10.5 M10.5,4.5 L4.5,10.5", "M4,7.5 L11,7.5", "" };
        for (int i = 0; i < 3; i++) { int k = i; var c = new Grid { Width = 15, Height = 15, Margin = new Thickness(0, 0, 8, 0), Background = Brushes.Transparent }; c.Children.Add(new System.Windows.Shapes.Ellipse { Fill = B(col[i]) }); var s = new System.Windows.Shapes.Path { Data = Geometry.Parse(sign[i]), Stroke = B("#A0000000"), StrokeThickness = 1.3, Visibility = Visibility.Hidden }; c.Children.Add(s); dots.MouseEnter += delegate { s.Visibility = Visibility.Visible; }; dots.MouseLeave += delegate { s.Visibility = Visibility.Hidden; }; c.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; }; c.MouseLeftButtonUp += delegate { if (k == 0) w.Close(); else if (k == 1) w.WindowState = WindowState.Minimized; }; dots.Children.Add(c); }
        var v = new StackPanel { Margin = new Thickness(56, 66, 56, 30) }; g.Children.Add(v); g.Children.Add(dots); v.Children.Add(new System.Windows.Shapes.Path { Data = Geometry.Parse(Logo), Fill = Brushes.White, Stretch = Stretch.Uniform, Width = 132, Margin = new Thickness(0, 0, 0, 22) });
        var head = T(gone ? "Remove ashikuOS?" : "ashikuOS", 25, "#FFFFFF", FontWeights.SemiBold); var sub = T(gone ? "Your Windows taskbar, wallpaper and pointer come back. The settings of ashikuOS are deleted too." : "Version " + Version + "  ·  for this user only, no administrator needed", 13, "#B4B5BC", FontWeights.Normal); sub.Margin = new Thickness(0, 5, 0, 22); v.Children.Add(head); v.Children.Add(sub);
        var body = new Grid { Height = 74 }; v.Children.Add(body); var foot = new Grid { Margin = new Thickness(0, 18, 0, 0) }; v.Children.Add(foot); var ticks = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center }; if (!gone) { login = true; ticks.Children.Add(Tick("Open ashikuOS when I sign in", true, z => login = z)); ticks.Children.Add(Tick("Put a shortcut on the desktop", true, z => desk = z)); } body.Children.Add(ticks);
        var bar = new Grid { Height = 6, Width = 260, Visibility = Visibility.Hidden }; bar.Children.Add(new Border { CornerRadius = new CornerRadius(3), Background = B("#33FFFFFF") }); var fill = new Border { CornerRadius = new CornerRadius(3), Background = Brushes.White, Width = 6, HorizontalAlignment = HorizontalAlignment.Left }; bar.Children.Add(fill); body.Children.Add(bar);
        Action<double> at = z => w.Dispatcher.Invoke((Action)delegate { fill.BeginAnimation(FrameworkElement.WidthProperty, new DoubleAnimation(6 + 254 * z, TimeSpan.FromMilliseconds(250))); }); Action go = null;
        go = delegate
        {
            busy = true; ticks.Visibility = Visibility.Hidden; bar.Visibility = Visibility.Visible; foot.Children.Clear(); sub.Text = gone ? "Removing…" : "Installing…"; Exception bad = null;
            var t = new Thread(delegate() { try { if (gone) { at(.4); Remove(); at(1); } else Install(at); Thread.Sleep(450); } catch (Exception e) { bad = e; } w.Dispatcher.BeginInvoke((Action)delegate { busy = false; bar.Visibility = Visibility.Hidden; head.Text = bad != null ? "That did not work" : gone ? "ashikuOS is removed" : "ashikuOS is ready"; sub.Text = bad != null ? bad.Message : gone ? "Thank you for trying it." : "Quit it any time from the logo in the top left."; foot.Children.Add(bad != null ? Button("Try again", "#0A7AFF", "#FFFFFF", go) : gone ? Button("Close", "#3A3B41", "#FFFFFF", w.Close) : Button("Open ashikuOS", "#0A7AFF", "#FFFFFF", delegate { Process.Start(new ProcessStartInfo(Exe) { WorkingDirectory = to, UseShellExecute = true }); w.Close(); })); }); }); t.SetApartmentState(ApartmentState.STA); t.Start();
        };
        foot.Children.Add(gone ? Button("Remove", "#E5383B", "#FFFFFF", go) : Button("Install", "#0A7AFF", "#FFFFFF", go)); return w;
    }
}
