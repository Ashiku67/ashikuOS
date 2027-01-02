using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Shell;
using System.Windows.Threading;
using P = System.IO.Path;

namespace AshikuOS
{
    class Place { public string Name, Path; public int Glyph; }

    class FinderWin
    {
        static string K(Environment.SpecialFolder f) { return Environment.GetFolderPath(f); }
        static readonly string Home = K(Environment.SpecialFolder.UserProfile);
        public static readonly Place[] Places = {
            new Place { Name = "Applications", Glyph = 0xE71D }, new Place { Name = "Desktop", Path = K(Environment.SpecialFolder.DesktopDirectory), Glyph = 0xE7F4 }, new Place { Name = "Documents", Path = K(Environment.SpecialFolder.MyDocuments), Glyph = 0xE8A5 },
            new Place { Name = "Downloads", Path = P.Combine(Home, "Downloads"), Glyph = 0xE896 }, new Place { Name = "Pictures", Path = K(Environment.SpecialFolder.MyPictures), Glyph = 0xE91B }, new Place { Name = "Music", Path = K(Environment.SpecialFolder.MyMusic), Glyph = 0xE8D6 }, new Place { Name = "Movies", Path = K(Environment.SpecialFolder.MyVideos), Glyph = 0xE714 }, new Place { Name = Environment.UserName, Path = Home, Glyph = 0xE80F } };
        const string AppsAt = "app:"; public static readonly List<FinderWin> Open_ = new List<FinderWin>();
        public static bool Mine(IntPtr h) { return Open_.Any(w => w.h == h); }
        public static FinderWin Front { get { return Open_.FirstOrDefault(w => w.h == N.GetForegroundWindow()) ?? Open_.LastOrDefault(); } }
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int n);

        public readonly Window W; IntPtr h; readonly ListBox lb; readonly TextBlock title, status; readonly StackPanel side, crumbs; readonly TextBox find; readonly Border backB, fwdB, gridB, listB, colB; readonly Grid head; readonly Lights lights;
        readonly List<string> hist = new List<string>(); int at = -1; List<FI> items = new List<FI>(); FileSystemWatcher fw; readonly DispatcherTimer soon; bool list = Conf.Get("finderlist", "0") == "1", cols = Conf.Get("finderlist", "0") == "2"; readonly ScrollViewer colView; readonly StackPanel colRow = new StackPanel { Orientation = Orientation.Horizontal }; ListBox act; string sort = "Name"; bool desc; int gen;
        public string Dir { get { return at < 0 ? null : hist[at]; } }

        public static bool Ready { get { return !App.Test; } }
        public static void Open(string dir = null, string select = null) { try { var w = new FinderWin(dir ?? Home, select); w.W.Show(); w.W.Activate(); N.SetForegroundWindow(w.h); App.Tick(); } catch (Exception e) { Conf.Log(e); } }
        public static void OpenApps() { Open(AppsAt); }

        static Style ItemStyle() { return (Style)XamlReader.Parse("<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='ListBoxItem'><Setter Property='FocusVisualStyle' Value='{x:Null}' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'/><Setter Property='Padding' Value='0'/><Setter Property='HorizontalContentAlignment' Value='Stretch'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ListBoxItem'><Border Background='Transparent'><ContentPresenter/></Border></ControlTemplate></Setter.Value></Setter></Style>"); }
        // Thin overlay-style scroll bars, like the ones on a trackpad Mac.
        public static Style BarStyle() { return (Style)XamlReader.Parse("<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='ScrollBar'><Setter Property='Width' Value='11'/><Setter Property='MinWidth' Value='11'/><Setter Property='Background' Value='Transparent'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ScrollBar'><Grid Background='Transparent'><Track x:Name='PART_Track' IsDirectionReversed='True'><Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType='Thumb'><Border CornerRadius='3.5' Width='7' Background='#80808088'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb></Track></Grid></ControlTemplate></Setter.Value></Setter></Style>"); }
        static Style BarStyleH() { return (Style)XamlReader.Parse("<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='ScrollBar'><Setter Property='Height' Value='11'/><Setter Property='MinHeight' Value='11'/><Setter Property='Background' Value='Transparent'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ScrollBar'><Grid Background='Transparent'><Track x:Name='PART_Track'><Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType='Thumb'><Border CornerRadius='3.5' Height='7' Background='#80808088'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb></Track></Grid></ControlTemplate></Setter.Value></Setter></Style>"); }

        FinderWin(string dir, string select = null)
        {
            want = select;
            W = new Window { Title = "Finder", Width = 1040, Height = 640, MinWidth = 560, MinHeight = 320, FontFamily = UI.Font, UseLayoutRounding = true, WindowStartupLocation = WindowStartupLocation.Manual, Background = Brushes.Transparent };
            int n = Open_.Count % 6; W.Left = App.Test ? -9000 : (UI.PW - 1040) / 2 + n * 26; W.Top = (UI.PH - 720) / 2 + n * 26; W.Tag = new Point((UI.PW - 1040) / 2, (UI.PH - 720) / 2); W.Icon = (System.Windows.Media.Imaging.BitmapSource)(Apps.Finder.Icon ?? IconSet.For("Finder"));
            WindowChrome.SetWindowChrome(W, new WindowChrome { CaptionHeight = 0, ResizeBorderThickness = new Thickness(6), GlassFrameThickness = new Thickness(-1), CornerRadius = new CornerRadius(0), UseAeroCaptionButtons = false });
            h = new WindowInteropHelper(W).EnsureHandle(); var src = HwndSource.FromHwnd(h); src.CompositionTarget.BackgroundColor = Colors.Transparent; int v = UI.Dark ? 1 : 0; DwmSetWindowAttribute(h, 20, ref v, 4); v = 2; DwmSetWindowAttribute(h, 33, ref v, 4); v = 3; bool glass = DwmSetWindowAttribute(h, 38, ref v, 4) == 0 && !App.Test;
            var root = new Grid(); root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(SideW) }); root.ColumnDefinitions.Add(new ColumnDefinition()); W.Content = root;
            var sb = new Border { Background = UI.B(UI.Dark ? (glass ? "#A0242529" : "#FF2A2B30") : (glass ? "#A8EDEFF4" : "#FFE9ECF2")), BorderBrush = UI.Line, BorderThickness = new Thickness(0, 0, 1, 0) }; root.Children.Add(sb); var sg = new DockPanel(); sb.Child = sg;
            var top = new Border { Height = 54, Background = Brushes.Transparent }; lights = new Lights { Target = () => h, Margin = new Thickness(15, 0, 0, 0) }; top.Child = lights; DockPanel.SetDock(top, System.Windows.Controls.Dock.Top); sg.Children.Add(top); Drag(top); side = new StackPanel { Margin = new Thickness(10, 0, 10, 10) }; sg.Children.Add(new ScrollViewer { Content = side, VerticalScrollBarVisibility = ScrollBarVisibility.Hidden });
            var edge = new Border { Width = 7, HorizontalAlignment = HorizontalAlignment.Right, Background = Brushes.Transparent }; root.Children.Add(edge); Panel.SetZIndex(edge, 10); Pull(edge, () => root.ColumnDefinitions[0].Width.Value, x => root.ColumnDefinitions[0].Width = new GridLength(Math.Max(150, Math.Min(420, x))), delegate { Conf.Set("sidew", Conf.S(root.ColumnDefinitions[0].Width.Value)); Side(); });
            var main = new Grid { Background = UI.B(UI.Dark ? "#FF1E1F22" : "#FFFFFFFF") }; Grid.SetColumn(main, 1); root.Children.Add(main); foreach (double x in new[] { 54.0, 0, -1, 28 }) main.RowDefinitions.Add(new RowDefinition { Height = x < 0 ? new GridLength(1, GridUnitType.Star) : x == 0 ? GridLength.Auto : new GridLength(x) });
            var bar = new Grid { Background = UI.B(UI.Dark ? "#FF27282C" : "#FFFFFFFF"), }; main.Children.Add(bar); var rule = new Border { BorderBrush = UI.Line, BorderThickness = new Thickness(0, 0, 0, 1), Opacity = .6, IsHitTestVisible = false }; main.Children.Add(rule); Panel.SetZIndex(rule, 5); Drag(bar); var l = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(12, 0, 0, 0) }; bar.Children.Add(l);
            backB = Btn(0xE76B, () => Step(-1)); fwdB = Btn(0xE76C, () => Step(1)); l.Children.Add(backB); l.Children.Add(fwdB); title = UI.T("", 16, UI.Text, FontWeights.Bold); title.Margin = new Thickness(10, 0, 0, 0); title.MaxWidth = 300; l.Children.Add(title);
            var r = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 0, 14, 0) }; bar.Children.Add(r); gridB = Btn(0xF0E2, () => View(0)); listB = Btn(0xE8FD, () => View(1)); colB = Btn(0xE89F, () => View(2)); var seg = new StackPanel { Orientation = Orientation.Horizontal }; foreach (var z in new[] { gridB, listB, colB }) { z.Height = 26; seg.Children.Add(z); } colB.Child = Columns(); r.Children.Add(new Border { CornerRadius = new CornerRadius(8), Background = UI.B(UI.Dark ? "#14FFFFFF" : "#0B000000"), Padding = new Thickness(1), Child = seg, Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center });
            var gb = Btn(0xE838, () => AskGo()); gb.ToolTip = new ToolTip { Content = "Go to a folder, or paste a path (Ctrl+L)", Background = UI.B(UI.Dark ? "#FF2C2D33" : "#FFF7F7F9"), Foreground = UI.Text, BorderBrush = UI.Line, FontFamily = UI.Font, FontSize = UI.Size(12), Padding = new Thickness(8, 4, 8, 5) }; r.Children.Add(gb); r.Children.Add(Btn(0xE8CB, SortMenu)); r.Children.Add(Btn(0xE8F4, NewFolder)); r.Children.Add(Btn(0xE712, delegate { var sl = Sel(); Pop.Menu(sl.Count > 0 ? ItemMenu(sl) : Blank()).ShowAt(Cur().X - 20, Cur().Y + 18); }));
            var fb = new Border { Width = 170, Height = 28, CornerRadius = new CornerRadius(7), Background = UI.B(UI.Dark ? "#18FFFFFF" : "#0F000000"), Margin = new Thickness(8, 0, 0, 0) }; var fg = new Grid(); var gl = UI.G(0xE721, 12, UI.Sub); gl.HorizontalAlignment = HorizontalAlignment.Left; gl.Margin = new Thickness(9, 0, 0, 0); fg.Children.Add(gl); var hint = UI.T("Search", 12.5, UI.Sub); hint.Margin = new Thickness(29, 0, 0, 0); hint.IsHitTestVisible = false; fg.Children.Add(hint);
            find = new TextBox { Background = Brushes.Transparent, BorderThickness = new Thickness(0), Foreground = UI.Text, CaretBrush = UI.Text, FontSize = UI.Size(12.5), Margin = new Thickness(26, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center }; fg.Children.Add(find); fb.Child = fg; r.Children.Add(fb); find.TextChanged += delegate { hint.Visibility = find.Text == "" ? Visibility.Visible : Visibility.Hidden; Draw(); };
            head = new Grid { Height = 26, Visibility = Visibility.Collapsed }; Cols(head); int ci = 0; foreach (string c in new[] { "Name", "Date Modified", "Size", "Kind" }) { string q = c; var t = UI.T(c, 11.5, UI.Sub, FontWeights.Medium); t.Margin = new Thickness(ci == 0 ? 40 : 4, 0, 0, 0); var b = new Border { Background = Brushes.Transparent, Child = t }; UI.Click(b, delegate { Sort(q); }); Grid.SetColumn(b, ci++); head.Children.Add(b); } Grid.SetRow(head, 1); main.Children.Add(head);
            lb = new ListBox { Background = Brushes.Transparent, BorderThickness = new Thickness(0), SelectionMode = SelectionMode.Extended, ItemContainerStyle = ItemStyle(), FocusVisualStyle = null, AllowDrop = true, Padding = new Thickness(0) }; lb.Resources.Add(typeof(System.Windows.Controls.Primitives.ScrollBar), BarStyle()); ScrollViewer.SetHorizontalScrollBarVisibility(lb, ScrollBarVisibility.Disabled); ScrollViewer.SetCanContentScroll(lb, false); Feel.Glide(lb); Grid.SetRow(lb, 2); main.Children.Add(lb);
            var foot = new Grid { Background = UI.B(UI.Dark ? "#FF27282C" : "#FFFAFAFB") }; Grid.SetRow(foot, 3); main.Children.Add(foot); foot.ColumnDefinitions.Add(new ColumnDefinition()); foot.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); crumbs = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(14, 0, 8, 0), ClipToBounds = true }; foot.Children.Add(crumbs); status = UI.T("", 11.5, UI.Sub); status.Margin = new Thickness(0, 0, 14, 0); shy = UI.T("", 11.5, UI.Blue); shy.Margin = new Thickness(0, 0, 10, 0); shy.Cursor = Cursors.Hand; UI.Click(shy, ToggleHidden); var fr = new StackPanel { Orientation = Orientation.Horizontal, Children = { shy, status } }; Grid.SetColumn(fr, 1); foot.Children.Add(fr);
            lb.SelectionChanged += delegate(object s, SelectionChangedEventArgs e) { foreach (ListBoxItem i in e.RemovedItems) Mark(i, false); foreach (ListBoxItem i in e.AddedItems) Mark(i, true); Status(); };
            Wire(lb, () => Dir); act = lb; colView = new ScrollViewer { HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = colRow, Visibility = Visibility.Collapsed }; Grid.SetRow(colView, 2); colView.Resources.Add(typeof(System.Windows.Controls.Primitives.ScrollBar), BarStyleH()); main.Children.Add(colView); colView.SizeChanged += delegate { Fill(); }; colView.PreviewMouseLeftButtonDown += Twice; lb.SizeChanged += delegate { foreach (ListBoxItem i in lb.Items) if (((FI)i.Tag).Head && !list) i.Width = Across; };
            box = new GoBox(() => Dir, Visit, delegate { box.Visibility = Visibility.Collapsed; lb.Focus(); }); Grid.SetRow(box, 2); main.Children.Add(box); lb.PreviewMouseDown += delegate { box.Visibility = Visibility.Collapsed; };
            W.PreviewKeyDown += Keys; W.PreviewMouseDown += delegate(object s, MouseButtonEventArgs e) { if (e.ChangedButton == MouseButton.XButton1) Step(-1); else if (e.ChangedButton == MouseButton.XButton2) Step(1); };
            W.Activated += delegate { lights.State(true, true, true); }; W.Deactivated += delegate { lights.State(false, true, true); }; W.StateChanged += delegate { root.Margin = new Thickness(W.WindowState == WindowState.Maximized ? 7 : 0); };
            soon = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) }; soon.Tick += delegate { soon.Stop(); Read(); }; W.Closed += delegate { gen++; Open_.Remove(this); if (fw != null) fw.Dispose(); soon.Stop(); }; Open_.Add(this); Go(dir);
        }
        static double SideW { get { return Math.Max(150, Math.Min(420, Conf.Num("sidew", 212))); } }
        double Across { get { return Math.Max(200, lb.ActualWidth - 44); } }
        // Dragging an edge to make a part wider or narrower.
        static void Pull(FrameworkElement e, Func<double> get, Action<double> set, Action done, Func<Point, bool> on = null)
        {
            double from = 0, x0 = 0; bool drag = false; if (on == null) e.Cursor = Cursors.SizeWE;
            e.PreviewMouseLeftButtonDown += delegate(object s, MouseButtonEventArgs m) { if (on != null && !on(m.GetPosition(e))) return; m.Handled = true; if (m.ClickCount == 2 && on != null) { set(-1); done(); return; } drag = true; from = get(); x0 = e.PointToScreen(m.GetPosition(e)).X / App.S; e.CaptureMouse(); };
            e.PreviewMouseMove += delegate(object s, MouseEventArgs m) { if (drag) set(from + e.PointToScreen(m.GetPosition(e)).X / App.S - x0); else if (on != null) e.Cursor = on(m.GetPosition(e)) ? Cursors.SizeWE : null; };
            e.PreviewMouseLeftButtonUp += delegate(object s, MouseButtonEventArgs m) { if (!drag) return; m.Handled = true; drag = false; e.ReleaseMouseCapture(); done(); }; e.LostMouseCapture += delegate { drag = false; };
        }
        readonly TextBlock shy; readonly GoBox box; int hid;
        // Opens the panel to type a folder. A path that was copied somewhere else is filled in at once.
        void AskGo() { if (box.Visibility == Visibility.Visible) { box.Visibility = Visibility.Collapsed; return; } string c = Paths.Clip(); box.Show(c != null && !Paths.Net(c) ? Paths.Find(c, null) : null); }
        public static void AskFront() { var w = Front; if (w == null) { Open(); w = Front; } else N.Activate(w.h); if (w != null) { w.W.Activate(); w.box.Visibility = Visibility.Collapsed; w.AskGo(); } }
        // A folder is opened; a file is shown in its folder, never started.
        void Visit(string p) { if (Directory.Exists(p)) { Go(p); return; } want = p; Go(P.GetDirectoryName(p)); }
        public static void Reach(string p) { if (Directory.Exists(p)) Open(p); else Open(P.GetDirectoryName(p), p); }
        void PasteHere() { try { if (!Clipboard.ContainsFileDropList()) { string p = Paths.Find(Paths.Clip(), null); if (p != null) { Visit(p); return; } } } catch (Exception e) { Conf.Log(e); } if (Dir != AppsAt) FileOps.Paste(Dir); }
        void ToggleHidden() { Conf.Set("hidden", FI.ShowAll ? "0" : "1"); foreach (var f in Open_) f.Read(); }
        public static void Sides() { foreach (var f in Open_) f.Side(); }
        public List<MItem> Views() { return new List<MItem> { new MItem("as Icons", "Ctrl+1", delegate { View(0); }) { Check = !list && !cols }, new MItem("as List", "Ctrl+2", delegate { View(1); }) { Check = list }, new MItem("as Columns", "Ctrl+3", delegate { View(2); }) { Check = cols }, MItem.S, new MItem("Show Hidden Folders", "Ctrl+Shift+.", ToggleHidden) { Check = FI.ShowAll } }; }
        void Wire(ListBox lb, Func<string> dirOf)
        {
            lb.MouseDoubleClick += delegate(object s, MouseButtonEventArgs e) { if (!cols && e.ChangedButton == MouseButton.Left && Under(e.OriginalSource) != null) OpenSel(); }; Point down = new Point(); bool armed = false; ListBoxItem held = null, on = null; string[] grab = new string[0];
            /* what is carried is settled at the press: moving over a neighbour would select that one instead */ lb.AddHandler(UIElement.MouseLeftButtonDownEvent, new MouseButtonEventHandler(delegate { if (held != null) return; grab = armed ? Sel().Where(x => x.Path != null).Select(x => x.Path).ToArray() : new string[0]; var f = on == null ? null : ((FI)on.Tag).Path; if (armed && f != null && !grab.Contains(f)) grab = grab.Concat(new[] { f }).ToArray(); }), true);
            lb.PreviewMouseDown += delegate { act = lb; }; lb.PreviewMouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { down = e.GetPosition(lb); var it = Under(e.OriginalSource); grab = new string[0]; armed = it != null && !((FI)it.Tag).Head; on = it; held = null; bool ctrl = Keyboard.Modifiers != ModifierKeys.None;
                if (!armed && !(e.OriginalSource is TextBox) && down.X < lb.ActualWidth - 14) { if (!ctrl) lb.UnselectAll(); lb.Focus(); if (!cols) Band.Begin(lb, down, ctrl); }
                /* one of several selected files: they stay selected, so that all of them can be dragged */ else if (armed && !ctrl && e.ClickCount == 1 && it.IsSelected && lb.SelectedItems.Count > 1 && !(Keyboard.FocusedElement is TextBox)) { held = it; grab = Sel().Where(x => x.Path != null).Select(x => x.Path).ToArray(); e.Handled = true; lb.Focus(); } };
            lb.PreviewMouseLeftButtonUp += delegate { var it = held; held = null; if (it == null || !armed) return; lb.UnselectAll(); it.IsSelected = true; };
            lb.PreviewMouseMove += delegate(object s, MouseEventArgs e) { if (!armed || grab.Length == 0 || e.LeftButton != MouseButtonState.Pressed || !Carry.Far(e.GetPosition(lb) - down)) return; armed = false; held = null; Mouse.Capture(null); foreach (ListBoxItem i in lb.Items) { bool z = grab.Contains(((FI)i.Tag).Path); if (i.IsSelected != z) i.IsSelected = z; } Carry.Begin(lb, grab, ((FI)on.Tag).Path); };
            Carry.Accept(lb, e => { var i = Under(e.OriginalSource); var f = i == null ? null : (FI)i.Tag; var l = Carry.Files(e); bool into = f != null && f.Dir && f.Path != null && l != null && !Carry.Inside(f.Path, l); return Tuple.Create(into ? f.Path : dirOf() == AppsAt ? null : dirOf(), (UIElement)(into ? i : null)); });
            lb.PreviewMouseRightButtonDown += delegate(object s, MouseButtonEventArgs e) { var i = Under(e.OriginalSource); if (i == null) lb.UnselectAll(); else if (!i.IsSelected) { lb.UnselectAll(); i.IsSelected = true; } e.Handled = true; };
            lb.PreviewMouseRightButtonUp += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; var sel = Sel(); Pop.Menu(sel.Count > 0 ? ItemMenu(sel) : Blank()).ShowAt(Cur().X, Cur().Y); };
        }
        static Point Cur() { POINT p; N.GetCursorPos(out p); return new Point(p.X / App.S, p.Y / App.S); }
        static void Cols(Grid g) { foreach (double w in new[] { -1.0, 160, 80, 110 }) g.ColumnDefinitions.Add(new ColumnDefinition { Width = w < 0 ? new GridLength(1, GridUnitType.Star) : new GridLength(w) }); g.Margin = new Thickness(8, 0, 14, 0); }
        void Drag(FrameworkElement e) { e.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs m) { if (m.ClickCount == 2) W.WindowState = W.WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized; else try { W.DragMove(); } catch { } }; }
        public static Border Btn(int g, Action a) { var b = new Border { Width = 32, Height = 28, CornerRadius = new CornerRadius(6), Background = Brushes.Transparent, Child = UI.G(g, 14, UI.Text), Margin = new Thickness(1, 0, 1, 0) }; b.MouseEnter += delegate { if (b.Tag == null) b.Background = UI.B(UI.Dark ? "#18FFFFFF" : "#10000000"); }; b.MouseLeave += delegate { if (b.Tag == null) b.Background = Brushes.Transparent; }; b.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; a(); }; return b; }
        ListBoxItem Under(object o) { var d = o as DependencyObject; while (d != null && !(d is ListBoxItem)) d = d is Visual ? VisualTreeHelper.GetParent(d) : null; return d as ListBoxItem; }
        List<FI> Sel() { return ((cols ? act : lb) ?? lb).SelectedItems.Cast<ListBoxItem>().Select(i => (FI)i.Tag).Where(f => !f.Head).ToList(); }
        void Rename(FI f) { if (cols) View(0); foreach (ListBoxItem i in lb.Items) if (i.Tag == f || ((FI)i.Tag).Path == f.Path) { var t = i.Content as Tile; if (t != null) t.Rename(); else { View(0); W.Dispatcher.BeginInvoke(DispatcherPriority.Background, (Action)delegate { foreach (ListBoxItem j in lb.Items) if (((FI)j.Tag).Path == f.Path) ((Tile)j.Content).Rename(); }); } return; } }
        List<MItem> Blank() { var m = new List<MItem>(); if (Dir != AppsAt) { if (Steps.CanUndo) m.Add(new MItem(Steps.UndoName, "Ctrl+Z", delegate { Steps.Undo(); })); if (Steps.CanRedo) m.Add(new MItem(Steps.RedoName, "Ctrl+Y", delegate { Steps.Redo(); })); if (m.Count > 0) m.Add(MItem.S); m.Add(new MItem("New Folder", "Ctrl+Shift+N", NewFolder)); m.Add(new MItem("New Text File", "", delegate { Fresh(Tools.NewText(Dir)); })); m.Add(new MItem("Paste", "Ctrl+V", PasteHere)); if (Dialogs.Refresh) m.Add(new MItem("Refresh", "F5", Read)); m.Add(MItem.S); m.Add(new MItem("Get Info", "Ctrl+I", delegate { Info.Show(Dir); })); m.Add(new MItem("Copy Path", "", delegate { FileOps.CopyPath(new List<string> { Dir }); })); m.Add(new MItem("Open in Terminal", "", delegate { try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("wt.exe", "-d \"" + Dir.TrimEnd('\\') + "\\.\"") { UseShellExecute = true }); } catch (Exception e) { Conf.Log(e); } })); m.Add(new MItem("Show in File Explorer", "", delegate { Adopt.Explorer("\"" + Dir + "\""); })); m.Add(MItem.S); } m.Add(new MItem("Go to Folder…", "Ctrl+L", delegate { box.Visibility = Visibility.Collapsed; AskGo(); })); m.Add(MItem.S); m.AddRange(Views()); return m; }
        void NewFolder() { if (Dir == AppsAt) return; Fresh(FileOps.NewFolder(Dir)); }
        void Fresh(string p) { if (p == null) return; Read(); foreach (ListBoxItem i in lb.Items) if (((FI)i.Tag).Path == p) { i.IsSelected = true; i.BringIntoView(); Rename((FI)i.Tag); break; } }
        void OpenSel() { OpenAll(Sel()); }
        // A folder opens in this window; several at once get a window each.
        void OpenAll(List<FI> s) { if (s.Count == 1 && s[0].Dir) Go(s[0].Path); else foreach (var f in s) f.Open(); }
        List<MItem> ItemMenu(List<FI> s) { return FileOps.Menu(s, Rename, delegate { OpenAll(s); }); }
        // In columns the first click opens the next column and everything may slide to the left, so the second click can land on something else. What the first one hit is what opens.
        FI hit;
        void Twice(object o, MouseButtonEventArgs e)
        {
            if (e.ClickCount == 1) { var i = Under(e.OriginalSource); var b = i == null ? null : colRow.Children.OfType<Border>().FirstOrDefault(x => x.IsAncestorOf(i)); hit = i == null || ((FI)i.Tag).Head || Keyboard.Modifiers != ModifierKeys.None || b != null && !App.Test && e.GetPosition(b).X > b.ActualWidth - 7 ? null : (FI)i.Tag; return; }
            var f = hit; hit = null; if (e.ClickCount != 2 || f == null) return; e.Handled = true; OpenAll(new List<FI> { f });
        }
        void Keys(object o, KeyEventArgs e) { var m = Keyboard.Modifiers; e.Handled = Press(e.Key == Key.System ? e.SystemKey : e.Key, (m & ModifierKeys.Control) != 0, (m & ModifierKeys.Shift) != 0, (m & ModifierKeys.Alt) != 0, Keyboard.FocusedElement is TextBox); }
        // True when the key meant something here.
        bool Press(Key k, bool c, bool sh, bool alt, bool typing)
        {
            if (c && k == Key.F) { find.Focus(); return true; } if (c && (k == Key.D1 || k == Key.D2 || k == Key.D3)) { View(k - Key.D1); return true; } if (c && k == Key.W) { W.Close(); return true; } if (c && k == Key.N) { if (sh) NewFolder(); else Open(Dir); return true; }
            if ((c && k == Key.L) || (c && sh && k == Key.G) || (alt && k == Key.D)) { AskGo(); return true; } if (c && sh && k == Key.OemPeriod) { ToggleHidden(); return true; }
            if (typing) { if (k == Key.Escape && Keyboard.FocusedElement == find) { find.Text = ""; lb.Focus(); return true; } return false; }
            var ps = Sel().Where(x => x.Path != null).Select(x => x.Path).ToList();
            if (k == Key.Delete && sh) Tools.Erase(ps); else if (c && k == Key.D) Tools.Duplicate(ps); else if (c && k == Key.I || alt && k == Key.Enter) { if (Sel().Count > 0) Info.Show(Sel()); else if (Dir != AppsAt) Info.Show(Dir); } else if (k == Key.Delete || c && k == Key.Back) { if (ps.Count > 0) FileOps.Trash(ps); } else if (c && (k == Key.Y || sh && k == Key.Z)) Steps.Redo(); else if (c && k == Key.Z) Steps.Undo(); else if (c && k == Key.A) { var l = (cols ? act : lb) ?? lb; l.SelectAll(); } else if (k == Key.Escape && Sel().Count > 0) ((cols ? act : lb) ?? lb).UnselectAll(); else if (k == Key.Enter) OpenSel(); else if (k == Key.Space && Sel().Count > 0) QuickLook.Show(Sel()[0]); else if (k == Key.Back || (alt && k == Key.Left)) Step(-1); else if (alt && k == Key.Right) Step(1); else if (alt && k == Key.Up) Up(); else if (k == Key.F2 && Sel().Count == 1) Rename(Sel()[0]); else if (k == Key.F5) Read(); else if (c && sh && k == Key.C) FileOps.CopyPath(ps.Count > 0 ? ps : new List<string> { Dir }); else if (c && k == Key.C && ps.Count > 0) FileOps.Clip(ps, false); else if (c && k == Key.X && ps.Count > 0) FileOps.Clip(ps, true); else if (c && k == Key.V) PasteHere(); else return false; return true;
        }
        void Up() { if (Dir == AppsAt) return; var d = Directory.GetParent(Dir.TrimEnd('\\')); if (d != null) Go(d.FullName); }
        void Step(int d) { if (at + d < 0 || at + d >= hist.Count) return; at += d; Load(); }
        public void Go(string d) { if (at + 1 < hist.Count) hist.RemoveRange(at + 1, hist.Count - at - 1); hist.Add(d); at++; Load(); }
        public static void GoFront(string d) { var w = Front; if (w == null || N.GetForegroundWindow() != w.h) Open(d); else w.Go(d); }
        void View(int v) { list = v == 1; cols = v == 2; Conf.Set("finderlist", v.ToString()); Draw(); }
        static UIElement Columns() { var c = new Canvas { Width = 15, Height = 13 }; for (int i = 0; i < 3; i++) { var x = new Rectangle { Width = i == 0 ? 15 : 1.2, Height = 13, RadiusX = i == 0 ? 2.5 : 0, RadiusY = i == 0 ? 2.5 : 0, Stroke = i == 0 ? UI.Text : null, StrokeThickness = 1.2, Fill = i == 0 ? null : UI.Text }; Canvas.SetLeft(x, i == 0 ? 0 : i * 4.7); c.Children.Add(x); } return c; }
        // Downloads is kept by date unless the person chose otherwise; every other folder shares one order.
        string SortKey { get { return string.Equals(Dir, Places[3].Path, StringComparison.OrdinalIgnoreCase) ? "sortdown" : "sort"; } }
        void Sort(string n) { if (sort == n) desc = !desc; else { sort = n; desc = false; } Conf.Set(SortKey, (desc ? "-" : "") + sort); Draw(); }
        List<FI> Order(IEnumerable<FI> z)
        {
            var nat = new Natural(); var o = sort == "Size" ? z.OrderBy(f => f.Dir ? -1 : f.Size) : sort == "Kind" ? z.OrderBy(f => f.Kind).ThenBy(f => f.Name, nat) : sort == "Date Modified" ? z.OrderByDescending(f => f.Mod) : z.OrderBy(f => f.Dir ? 0 : 1).ThenBy(f => f.Shown, nat); var all = o.ToList(); if (desc) all.Reverse(); return all;
        }
        // Sorted by date, the files stand under Today, Yesterday and so on.
        List<FI> Heads(List<FI> l) { if (sort != "Date Modified" || Dir == AppsAt) return l; var r = new List<FI>(); string last = null; foreach (var f in l) { string d = Day(f.Mod); if (d != last) r.Add(new FI { Name = last = d, Head = true }); r.Add(f); } return r; }
        public static string Day(DateTime t) { int n = (int)(DateTime.Today - t.Date).TotalDays; return n <= 0 ? "Today" : n == 1 ? "Yesterday" : n <= 7 ? "Previous 7 Days" : n <= 30 ? "Previous 30 Days" : t.Year == DateTime.Today.Year ? t.ToString("MMMM", System.Globalization.CultureInfo.InvariantCulture) : t.ToString("yyyy"); }
        static ListBoxItem HeadItem(FI f, double left) { var t = UI.T(f.Name, 12.5, UI.Text, FontWeights.Bold); t.Margin = new Thickness(left, 10, 0, 5); return new ListBoxItem { Tag = f, IsEnabled = false, Content = t }; }
        void SortMenu() { Pop.Menu(new[] { "Name", "Date Modified", "Size", "Kind" }.Select(n => new MItem(n, "", delegate { Sort(n); }) { Check = sort == n })).ShowAt(Cur().X - 20, Cur().Y + 18); }

        // Column view: every folder you click opens the next column; a file shows its preview.
        void DrawCols(List<FI> first) { colRow.Children.Clear(); act = null; Column(Dir, first); act = (ListBox)((Border)colRow.Children[0]).Child; }
        void Column(string dir, List<FI> fs)
        {
            var l = new ListBox { Background = Brushes.Transparent, BorderThickness = new Thickness(0), SelectionMode = SelectionMode.Extended, ItemContainerStyle = ItemStyle(), FocusVisualStyle = null, AllowDrop = true, Padding = new Thickness(6, 6, 0, 6) }; l.Resources.Add(typeof(System.Windows.Controls.Primitives.ScrollBar), BarStyle()); ScrollViewer.SetHorizontalScrollBarVisibility(l, ScrollBarVisibility.Disabled); Feel.Glide(l); ScrollViewer.SetCanContentScroll(l, false); var box = new Border { Width = Math.Max(140, Math.Min(700, Conf.Num("colw", 260))), BorderBrush = UI.Line, BorderThickness = new Thickness(0, 0, 1, 0), Padding = new Thickness(0, 0, 4, 0), Background = Brushes.Transparent, Child = l, Tag = dir };
            Pull(box, () => box.Width, x => { box.Width = Math.Max(140, Math.Min(700, x < 0 ? Widest(l) : x)); Fill(); }, delegate { Conf.Set("colw", Conf.S(box.Width)); }, p => p.X > box.ActualWidth - 7);
            foreach (var f in Heads(fs).Take(1500)) { if (f.Head) { l.Items.Add(HeadItem(f, 6)); continue; } var g = new Grid { Height = 26 }; g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(30) }); g.ColumnDefinitions.Add(new ColumnDefinition()); g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(18) }); var im = new Image { Width = 18, Height = 18 }; RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality); FileIcons.Set(f, im, 64); g.Children.Add(im); var t = UI.T(f.Shown, 13, UI.Text); Grid.SetColumn(t, 1); g.Children.Add(t); if (f.Dir) { var a = UI.G(0xE76C, 9, UI.Sub); Grid.SetColumn(a, 2); g.Children.Add(a); } l.Items.Add(new ListBoxItem { Tag = f, Content = new Border { CornerRadius = new CornerRadius(6), Background = Brushes.Transparent, Child = g } }); }
            Wire(l, () => dir); l.SelectionChanged += delegate(object s, SelectionChangedEventArgs e)
            {
                act = l; foreach (ListBoxItem i in e.RemovedItems) Row(i, false); foreach (ListBoxItem i in e.AddedItems) Row(i, true); int k = colRow.Children.IndexOf(box); while (colRow.Children.Count > k + 1) colRow.Children.RemoveAt(k + 1);
                if (l.SelectedItems.Count == 1) { var f = (FI)((ListBoxItem)l.SelectedItem).Tag; if (f.Dir) { List<FI> n; try { n = Order(FI.In(f.Path).Where(z => FI.ShowAll || !z.Hid)); } catch { n = new List<FI>(); } Column(f.Path, n); } else { var pv = Peek.Beside(f); pv.Tag = "peek"; colRow.Children.Add(pv); Fill(); } colView.UpdateLayout(); colView.ScrollToRightEnd(); } Status();
            }; colRow.Children.Add(box);
        }
        // What is left of the window goes to the preview.
        void Fill() { var p = colRow.Children.Count == 0 ? null : colRow.Children[colRow.Children.Count - 1] as FrameworkElement; if (p == null || p.Tag as string != "peek") return; double used = colRow.Children.OfType<Border>().Sum(b => b.Width); p.Width = Math.Max(300, colView.ActualWidth - used - 42); p.Height = Math.Max(120, colView.ActualHeight - 46); }
        static double Widest(ListBox l) { double w = 100; foreach (ListBoxItem i in l.Items) { var b = i.Content as Border; if (b == null) continue; var t = (TextBlock)((Grid)b.Child).Children[1]; var ft = new FormattedText(t.Text, System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(t.FontFamily, t.FontStyle, t.FontWeight, t.FontStretch), t.FontSize, Brushes.Black); w = Math.Max(w, ft.Width); } return w + 78; }
        // After a change in the folder the same files stay open in the columns.
        void Again(List<string> chain) { for (int i = 0; i < chain.Count && i < colRow.Children.Count; i++) { var b = colRow.Children[i] as Border; var l = b == null ? null : b.Child as ListBox; string p = chain[i]; var it = l == null || p == null ? null : l.Items.Cast<ListBoxItem>().FirstOrDefault(z => ((FI)z.Tag).Path == p); if (it == null) return; it.IsSelected = true; it.BringIntoView(); } }
        static void Row(ListBoxItem i, bool on) { if (((FI)i.Tag).Head) return; var b = (Border)i.Content; b.Background = on ? UI.Blue : Brushes.Transparent; var g = (Grid)b.Child; for (int c = 1; c < g.Children.Count; c++) ((TextBlock)g.Children[c]).Foreground = on ? Brushes.White : c == 1 ? UI.Text : UI.Sub; }
        // For the self-test, with the same code that the mouse and the keys use.
        public static void Check(string dir, Action<int> pump, Action wait, Action<string, bool> ok)
        {
            var f = new FinderWin(dir); f.W.Show(); foreach (int v in new[] { 0, 1 })
            {
                string n = v == 0 ? "Finder, icons: " : "Finder, list: "; f.View(v); pump(300); f.Press(Key.A, true, false, false, false); ok(n + "select all", f.Sel().Count == 5); f.Press(Key.Escape, false, false, false, false); ok(n + "Esc", f.Sel().Count == 0);
                var two = f.lb.Items.Cast<ListBoxItem>().Where(i => !((FI)i.Tag).Dir).Take(2).ToList(); var r = new Rect(two[0].TranslatePoint(new Point(4, 4), f.lb), two[1].TranslatePoint(new Point(20, 20), f.lb)); Band.Try(f.lb, r); ok(n + "draw over two", f.Sel().Count == 2 && two.All(i => i.IsSelected)); var ps = f.Sel().Select(x => x.Path).ToList();
                f.Press(Key.Delete, false, false, false, false); wait(); pump(400); ok(n + "Delete takes both, and they leave the list", ps.All(x => !File.Exists(x)) && f.lb.Items.Count == 3); f.Press(Key.Delete, false, false, false, false); wait(); ok(n + "Delete with nothing selected does nothing", f.lb.Items.Count == 3); f.Press(Key.Z, true, false, false, false); wait(); pump(400); ok(n + "Ctrl+Z brings both back into the list", ps.All(File.Exists) && f.lb.Items.Count == 5);
            }
            foreach (int v in new[] { 0, 1 })
            {
                string n = v == 0 ? "Finder, icons: " : "Finder, list: "; f.View(v); pump(300); Func<string, ListBoxItem> at = z => f.lb.Items.Cast<ListBoxItem>().First(i => ((FI)i.Tag).Path == P.Combine(dir, z)); var mid = new Point(20, 8); string a = P.Combine(dir, "a.txt"), b2 = P.Combine(dir, "b.txt"), sub = P.Combine(dir, "sub"); var two = new[] { a, b2 };
                f.lb.UnselectAll(); var got = Carry.Pull(f.W, at("a.txt"), 24, pump); ok(n + "pressing and pulling takes the file", got.Length == 1 && got[0] == a); f.lb.UnselectAll(); at("a.txt").IsSelected = at("b.txt").IsSelected = true; got = Carry.Pull(f.W, at("b.txt"), 24, pump); ok(n + "pulling one of two takes both", got.Length == 2 && f.Sel().Count == 2); Carry.Pull(f.W, at("b.txt"), 0, pump); ok(n + "a plain click on one of two leaves that one", f.Sel().Count == 1 && f.Sel()[0].Path == b2);
                bool lit = false; int r = Carry.Try(f.W, two, at("sub"), mid, false, null, delegate { lit = Carry.Lit == at("sub"); }); wait(); pump(400); ok(n + "two dragged onto a folder are moved into it", r == 2 && File.Exists(P.Combine(sub, "a.txt")) && File.Exists(P.Combine(sub, "b.txt")) && !File.Exists(a) && f.lb.Items.Count == 3); ok(n + "the folder lights up", lit && Carry.Lit == null); Steps.Undo(); wait(); pump(400); ok(n + "undo", two.All(File.Exists) && f.lb.Items.Count == 5);
                r = Carry.Try(f.W, new[] { a }, at("sub"), mid, true); wait(); ok(n + "with Ctrl it is copied", r == 1 && File.Exists(a) && File.Exists(P.Combine(sub, "a.txt"))); Steps.Undo(); wait(); pump(300);
                r = Carry.Try(f.W, new[] { sub }, at("sub"), mid); wait(); ok(n + "a folder does not go into itself", r == 0 && Directory.Exists(sub)); r = Carry.Try(f.W, new[] { a }, at("b.txt"), mid); wait(); ok(n + "dropped where it already is: nothing", r == 0 && File.Exists(a));
                string inn = P.Combine(sub, "in.txt"); r = Carry.Try(f.W, new[] { inn }, at("b.txt"), mid); wait(); pump(300); ok(n + "from another folder to this one", r == 2 && !File.Exists(inn) && File.Exists(P.Combine(dir, "in.txt"))); Steps.Undo(); wait(); pump(300);
            }
            f.View(2); pump(200); var c = f.act.Items.Cast<ListBoxItem>().First(i => ((FI)i.Tag).Dir); c.IsSelected = true; pump(200); var l2 = (ListBox)((Border)f.colRow.Children[1]).Child; l2.Items.Cast<ListBoxItem>().First(i => !((FI)i.Tag).Dir).IsSelected = true; pump(300); string inner = f.Sel()[0].Path;
            f.Press(Key.Delete, false, false, false, false); wait(); pump(300); l2 = f.colRow.Children.Count > 1 ? ((Border)f.colRow.Children[1]).Child as ListBox : null; ok("Finder, columns: Delete in the second column, and it leaves the list", !File.Exists(inner) && l2 != null && l2.Items.Count == 1); f.Press(Key.Delete, false, false, false, false); wait(); pump(300); ok("Finder, columns: Delete once more leaves the folder alone", Directory.Exists(P.GetDirectoryName(inner))); f.Press(Key.Z, true, false, false, false); wait(); pump(300); ok("Finder, columns: Ctrl+Z", File.Exists(inner));
            string down = P.Combine(dir, "sub"); int wins = Open_.Count; Func<string, ListBoxItem> on = z => f.colRow.Children.OfType<Border>().Select(b => b.Child as ListBox).Concat(new[] { f.lb }).Where(l => l != null && l.IsVisible).SelectMany(l => l.Items.Cast<ListBoxItem>()).First(i => ((FI)i.Tag).Name == z);
            foreach (int v in new[] { 0, 1, 2 })
            {
                string n = new[] { "Finder, icons: ", "Finder, list: ", "Finder, columns: " }[v]; f.View(v); pump(300); f.lb.UnselectAll(); Carry.Click(on("sub"), 1); on("sub").IsSelected = true; pump(200); /* in columns the second click lands on a neighbour */ Carry.Click(on(v == 2 ? "in.txt" : "sub"), 2); pump(300); ok(n + "a double click opens the folder in the same window", string.Equals(f.Dir, down, StringComparison.OrdinalIgnoreCase) && Open_.Count == wins); f.Step(-1); pump(300);
                var m = f.ItemMenu(new List<FI> { FI.Of(down) }); m.First(x => x.Text == "Open").Do(); pump(300); ok(n + "so does Open in the menu", string.Equals(f.Dir, down, StringComparison.OrdinalIgnoreCase) && Open_.Count == wins); f.Step(-1); pump(300); on("sub").IsSelected = true; f.Press(Key.Enter, false, false, false, false); pump(300); ok(n + "and Enter", string.Equals(f.Dir, down, StringComparison.OrdinalIgnoreCase)); f.Step(-1); pump(300);
                if (v == 2) { m.First(x => x.Text == "Open in New Window").Do(); pump(300); ok(n + "Open in New Window", Open_.Count == wins + 1 && f.Dir == dir); Open_.Last().W.Close(); pump(100); }
            }
            f.W.Close();
        }
        public static void DemoCols(string dir, out Window w) { var f = new FinderWin(dir); f.list = false; f.cols = true; f.W.Show(); f.Draw(); foreach (string n in new[] { "Web", "Wallpaper", null, null }) { var it = f.act.Items.Cast<ListBoxItem>().FirstOrDefault(i => n == null || ((FI)i.Tag).Name == n); if (it == null) break; it.IsSelected = true; var last = (f.colRow.Children[f.colRow.Children.Count - 1] as Border); if (last == null) break; f.act = (ListBox)last.Child; } w = f.W; }

        void Load()
        {
            string d = Dir; var pl = Places.FirstOrDefault(p => p.Path != null && string.Equals(p.Path, d, StringComparison.OrdinalIgnoreCase)); title.Text = d == AppsAt ? "Applications" : pl != null ? pl.Name : d.Length <= 3 ? Vol(d) : P.GetFileName(d.TrimEnd('\\')); W.Title = title.Text; backB.Opacity = at > 0 ? 1 : .3; fwdB.Opacity = at < hist.Count - 1 ? 1 : .3;
            find.Text = ""; if (fw != null) { fw.Dispose(); fw = null; } if (d != AppsAt) try { fw = new FileSystemWatcher(d); FileSystemEventHandler ch = delegate { W.Dispatcher.BeginInvoke((Action)delegate { soon.Stop(); soon.Start(); }); }; fw.Created += ch; fw.Deleted += ch; fw.Renamed += (s, e) => ch(s, e); fw.EnableRaisingEvents = true; } catch { }
            string sk = Conf.Get(SortKey, SortKey == "sortdown" ? "Date Modified" : "Name"); desc = sk.StartsWith("-"); sort = sk.TrimStart('-'); mark = null; Side(); Crumbs(); Read(); lb.Focus();
        }
        public static string Vol(string d) { try { string n = new DriveInfo(d).VolumeLabel; return (n == "" ? "Local Disk" : n) + " (" + d.TrimEnd('\\') + ")"; } catch { return d; } }
        // Files were changed from ashikuOS itself. In columns that may be in a folder further along, which nobody watches.
        public static void Changed() { foreach (var f in Open_.ToList()) { f.soon.Stop(); if (f.cols) f.mark = null; f.Read(); } }
        // A name is being typed; drawing everything again would cut that short.
        bool Naming { get { var t = Keyboard.FocusedElement as TextBox; return t != null && Under(t) != null && t.IsDescendantOf(W); } }
        void Read()
        {
            if (Naming || Carry.On) { soon.Stop(); soon.Start(); return; } bool had = W.IsActive && (lb.IsKeyboardFocusWithin || colRow.IsKeyboardFocusWithin); int col = cols && act != null ? colRow.Children.OfType<Border>().Select(b => b.Child as ListBox).ToList().IndexOf(act) : -1;
            string d = Dir; hid = 0; var keep = new HashSet<string>(Sel().Select(x => x.Path ?? x.Name)); try { items = d == AppsAt ? Apps.All.Select(a => new FI { Name = a.Name, App = a, Mod = DateTime.MinValue }).ToList() : FI.In(d); int all = items.Count(f => f.Hid); hid = all; if (!FI.ShowAll) items = items.Where(f => !f.Hid || string.Equals(f.Path, want, StringComparison.OrdinalIgnoreCase)).ToList(); } catch (UnauthorizedAccessException) { items = new List<FI>(); status.Text = "You don't have permission to open this folder"; } catch (Exception) { items = new List<FI>(); }
            string now = d + "|" + string.Join("|", items.Select(f => (f.Path ?? f.Name) + f.Mod.Ticks + "," + f.Size).ToArray()); if (now == mark) { Status(); return; } mark = now; var chain = colRow.Children.OfType<Border>().Select(b => b.Child as ListBox).Where(l => l != null).Select(l => l.SelectedItems.Count == 1 ? ((FI)((ListBoxItem)l.SelectedItem).Tag).Path : null).ToList(); bool same = colRow.Children.Count > 0 && ((Border)colRow.Children[0]).Tag as string == d;
            Draw(); if (cols)
            {
                if (same) Again(chain); /* the same column stays in use; otherwise a second Delete would hit the folder before it */ var b = col >= 0 && col < colRow.Children.Count ? colRow.Children[col] as Border : null; var l = b == null ? null : b.Child as ListBox; if (same && l != null) act = l; else if (same && col > 0) act.UnselectAll(); if (had && act != null) act.Focus(); return;
            }
            if (had) lb.Focus(); foreach (ListBoxItem i in lb.Items) { var f = (FI)i.Tag; if (!f.Head && keep.Contains(f.Path ?? f.Name)) i.IsSelected = true; }
        }
        [DllImport("shlwapi.dll", CharSet = CharSet.Unicode)] static extern int StrCmpLogicalW(string a, string b);
        public class Natural : IComparer<string> { public int Compare(string a, string b) { return StrCmpLogicalW(a, b); } }

        void Draw()
        {
            int my = ++gen; lb.Items.Clear(); head.Visibility = list ? Visibility.Visible : Visibility.Collapsed; colView.Visibility = cols ? Visibility.Visible : Visibility.Collapsed; lb.Visibility = cols ? Visibility.Collapsed : Visibility.Visible; foreach (var p in new[] { Tuple.Create(gridB, !list && !cols), Tuple.Create(listB, list), Tuple.Create(colB, cols) }) { p.Item1.Tag = p.Item2 ? "on" : null; p.Item1.Background = p.Item2 ? UI.B(UI.Dark ? "#38FFFFFF" : "#FFFFFFFF") : Brushes.Transparent; }
            string q = find.Text.Trim(); IEnumerable<FI> z = items.Where(f => q == "" || f.Name.IndexOf(q, StringComparison.CurrentCultureIgnoreCase) >= 0);
            var all = Order(z); shownCount = all.Count; if (cols) { DrawCols(all); Status(); return; } all = Heads(all);
            lb.ItemsPanel = (ItemsPanelTemplate)XamlReader.Parse("<ItemsPanelTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>" + (list ? "<StackPanel Margin='8,2,14,10'/>" : "<WrapPanel Margin='16,14,10,14'/>") + "</ItemsPanelTemplate>");
            int k = 0; Action more = null; more = delegate { if (my != gen) return; for (int e = Math.Min(all.Count, k + 80); k < e; k++) { var li = Item(all[k], k); lb.Items.Add(li); if (want != null && string.Equals(all[k].Path, want, StringComparison.OrdinalIgnoreCase)) { want = null; li.IsSelected = true; W.Dispatcher.BeginInvoke(DispatcherPriority.Background, (Action)li.BringIntoView); } } if (k < all.Count) W.Dispatcher.BeginInvoke(DispatcherPriority.Background, more); }; more(); Status();
        }
        int shownCount; string want, mark;
        ListBoxItem Item(FI f, int n)
        {
            if (f.Head) { var hi = HeadItem(f, list ? 12 : 8); if (!list) hi.Width = Across; return hi; }
            var i = new ListBoxItem { Tag = f }; if (!list) { i.Content = new Tile(f, 78, false); i.Margin = new Thickness(5, 4, 5, 12); i.VerticalAlignment = VerticalAlignment.Top; if (f.Hid) i.Opacity = .62; return i; }
            var g = new Grid { Height = 26 }; Cols(g); g.Margin = new Thickness(0); var im = new Image { Width = 18, Height = 18 }; RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality); FileIcons.Set(f, im, 48); var nm = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(12, 0, 0, 0) }; nm.Children.Add(im); var t = UI.T(f.Shown, 12.5, UI.Text); t.Margin = new Thickness(8, 0, 8, 0); nm.Children.Add(t); g.Children.Add(nm); int c = 1;
            foreach (string s in new[] { f.Mod == DateTime.MinValue ? "--" : f.Mod.Date == DateTime.Today ? "Today at " + f.Mod.ToString("h:mm tt", System.Globalization.CultureInfo.InvariantCulture) : f.Mod.ToString("d MMM yyyy, h:mm tt", System.Globalization.CultureInfo.InvariantCulture), f.SizeText, f.Kind }) { var x = UI.T(s, 12, UI.Sub); x.Margin = new Thickness(4, 0, 0, 0); Grid.SetColumn(x, c++); g.Children.Add(x); }
            i.Content = new Border { CornerRadius = new CornerRadius(6), Background = Stripe(n), Child = g, Tag = n }; if (f.Hid) i.Opacity = .62; return i;
        }
        static Brush Stripe(int n) { return n % 2 == 1 ? UI.B(UI.Dark ? "#0AFFFFFF" : "#08000000") : Brushes.Transparent; }
        void Mark(ListBoxItem i, bool on)
        {
            if (((FI)i.Tag).Head) return; var t = i.Content as Tile; if (t != null) { t.Select(on); return; } var b = (Border)i.Content; b.Background = on ? UI.Blue : Stripe((int)b.Tag); var g = (Grid)b.Child; ((TextBlock)((StackPanel)g.Children[0]).Children[1]).Foreground = on ? Brushes.White : UI.Text; for (int c = 1; c < 4; c++) ((TextBlock)g.Children[c]).Foreground = on ? Brushes.White : UI.Sub;
        }
        void Status() { int sn = Sel().Count; string s = sn > 0 ? sn + " of " + shownCount + " selected" : shownCount + (shownCount == 1 ? " item" : " items"); if (Dir != null && Dir != AppsAt) try { s += ", " + new FI { Size = new DriveInfo(P.GetPathRoot(Dir)).AvailableFreeSpace }.SizeText + " available"; } catch { } status.Text = s; shy.Text = hid == 0 ? "" : FI.ShowAll ? "Hide " + hid + " hidden" : "Show " + hid + " hidden"; shy.Visibility = hid == 0 ? Visibility.Collapsed : Visibility.Visible; }
        void Crumbs()
        {
            crumbs.Children.Clear(); if (Dir == AppsAt) { crumbs.Children.Add(UI.T("Applications", 11.5, UI.Sub)); return; } var parts = new List<string>(); for (var d = new DirectoryInfo(Dir); d != null; d = d.Parent) parts.Insert(0, d.FullName); int skip = Math.Max(0, parts.Count - 4);
            foreach (string p in parts.Skip(skip)) { string q = p; if (crumbs.Children.Count > 0) { var a = UI.G(0xE76C, 8, UI.Sub); a.Margin = new Thickness(6, 1, 6, 0); crumbs.Children.Add(a); } var s = new StackPanel { Orientation = Orientation.Horizontal, Background = Brushes.Transparent }; var im = new Image { Width = 15, Height = 15, Source = FileIcons.Folder(), Margin = new Thickness(0, 0, 4, 0) }; RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality); s.Children.Add(im); var t = UI.T(p.Length <= 3 ? Vol(p) : P.GetFileName(p), 11.5, UI.Sub); t.MaxWidth = 130; s.Children.Add(t); UI.Click(s, delegate { if (q != Dir) Go(q); }); crumbs.Children.Add(s); }
        }
        void Side()
        {
            side.Children.Clear(); Action<string> hd = s => { var t = UI.T(s, 11, UI.Sub, FontWeights.SemiBold); t.Margin = new Thickness(8, side.Children.Count == 0 ? 2 : 14, 0, 4); side.Children.Add(t); };
            Action<string, int, string> row = (name, g, path) =>
            {
                bool on = string.Equals(Dir, path, StringComparison.OrdinalIgnoreCase); var s = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(8, 0, 4, 0) }; s.Children.Add(new Border { Width = 22, Child = UI.G(g, 16, UI.Blue) }); var t = UI.T(name, 13.5, UI.Text); t.Margin = new Thickness(8, 0, 0, 0); t.MaxWidth = SideW - 78; s.Children.Add(t);
                var b = new Border { Height = 30, CornerRadius = new CornerRadius(7), Background = on ? UI.B(UI.Dark ? "#28FFFFFF" : "#18000000") : Brushes.Transparent, Child = s, AllowDrop = path != AppsAt }; if (path != AppsAt) Carry.Accept(b, e => Tuple.Create(path, (UIElement)b)); UI.Click(b, delegate { if (!on) Go(path); }); if (path != AppsAt) b.MouseRightButtonUp += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; var m = new List<MItem> { new MItem("Open in New Window", "", delegate { Open(path); }), new MItem("Get Info", "", delegate { Info.Show(path); }) }; if (path.Length <= 3 && g == 0xE88E) m.Add(new MItem("Eject", "", delegate { if (Dir != null && Dir.StartsWith(path, StringComparison.OrdinalIgnoreCase)) Go(Home); Tools.Eject(path); })); if (Pins.Own.Contains(path, StringComparer.OrdinalIgnoreCase)) m.Add(new MItem("Remove from Sidebar", "", delegate { Pins.Keep(path, false); })); Pop.Menu(m).ShowAt(Cur().X, Cur().Y); }; side.Children.Add(b);
            };
            hd("Favourites"); Pins.Refresh(delegate { foreach (var f in Open_) f.Side(); }); foreach (var p in Places.Take(4).Concat(Pins.Extra()).Concat(Places.Skip(4))) if (p.Path == null || Directory.Exists(p.Path)) row(App.DemoDesk != null && p.Path == Home ? "Home" : p.Name, p.Glyph, p.Path ?? AppsAt); hd("Locations"); foreach (var d in DriveInfo.GetDrives()) try { if (d.IsReady && (App.DemoDesk == null || d.Name == "C:\\")) row(Vol(d.Name), d.DriveType == DriveType.Removable ? 0xE88E : d.DriveType == DriveType.Network ? 0xE968 : 0xEDA2, d.Name); } catch { }
        }
        public static void DemoFile(string dir, string name, string by, out Window w) { Conf.Test("sort", by); var f = new FinderWin(dir); f.list = false; f.cols = name != null; f.W.Width = 1240; f.W.Tag = new Point((UI.PW - 1240) / 2, (UI.PH - 720) / 2); f.W.Show(); f.Draw(); if (name != null) { var it = f.act.Items.Cast<ListBoxItem>().First(i => ((FI)i.Tag).Name == name); it.IsSelected = true; } Conf.Test("sort", "Name"); w = f.W; }
        public static void DemoGo(string dir, string text, out Window w) { Demo(dir, false, out w); Open_.Last().box.Show(text); }
        public static void Demo(string dir, bool asList, out Window w) { var f = new FinderWin(dir); f.list = asList; f.cols = false; f.W.Show(); f.Draw(); if (f.lb.Items.Count > 1) ((ListBoxItem)f.lb.Items[1]).IsSelected = true; w = f.W; }
        public static void CloseAll() { foreach (var f in Open_.ToList()) f.W.Close(); }
    }
}
