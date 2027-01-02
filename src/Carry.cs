using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;

namespace AshikuOS
{
    // Files carried with the mouse: a picture of them follows the pointer, and the folder they would fall into lights up.
    static class Carry
    {
        public static bool On; public static string Held; static Window ghost; static Glow glow; static UIElement lit;

        public static void Begin(FrameworkElement from, string[] paths, string held)
        {
            if (paths.Length == 0 || On) return; if (App.Test) { Taken = paths; return; } On = true; Held = held; GiveFeedbackEventHandler follow = delegate(object o, GiveFeedbackEventArgs e) { Follow(); };
            try { ghost = Picture(held ?? paths[0], paths.Length); Follow(); ghost.Show(); from.GiveFeedback += follow; DragDrop.DoDragDrop(from, new DataObject(DataFormats.FileDrop, paths), DragDropEffects.Copy | DragDropEffects.Move); }
            catch (Exception e) { Conf.Log(e); }
            finally { from.GiveFeedback -= follow; On = false; Held = null; Light(null); if (ghost != null) ghost.Close(); ghost = null; }
        }
        // A hand that shakes a little while clicking does not carry anything off.
        public static bool Far(Vector v) { return (hand ?? v.Length) >= 8; } static double? hand;
        static Window Picture(string path, int n)
        {
            var w = UI.Bare(); w.ShowActivated = false; w.Topmost = true; w.Width = 96; w.Height = 84; w.IsHitTestVisible = false; var c = new Canvas(); var f = FI.Of(path, true);
            for (int i = Math.Min(n, 3) - 1; i >= 0; i--) { var im = new Image { Width = 60, Height = 60, Stretch = Stretch.Uniform, Opacity = i == 0 ? .85 : .4, RenderTransformOrigin = new Point(.5, .5), RenderTransform = new RotateTransform(i * 7) }; RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality); if (f != null) FileIcons.Set(f, im, 256); Canvas.SetLeft(im, 8 + i * 4); Canvas.SetTop(im, 8 + i * 2); c.Children.Add(im); }
            if (n > 1) { var t = UI.T(n.ToString(), 11.5, Brushes.White, FontWeights.SemiBold); t.HorizontalAlignment = HorizontalAlignment.Center; t.VerticalAlignment = VerticalAlignment.Center; var b = new Border { MinWidth = 20, Height = 20, Padding = new Thickness(5, 0, 5, 0), CornerRadius = new CornerRadius(10), Background = UI.B("#FF3B30"), Child = t }; Canvas.SetLeft(b, 60); Canvas.SetTop(b, 2); c.Children.Add(b); }
            // The pointer has to reach what lies under the picture.
            w.Content = c; var h = new WindowInteropHelper(w).EnsureHandle(); N.SetWindowLong(h, -20, N.GetWindowLong(h, -20) | 0x08000000 | 0x80 | 0x20 | 0x80000); return w;
        }
        static void Follow() { POINT p; if (ghost == null || !N.GetCursorPos(out p)) return; N.SetWindowPos(new WindowInteropHelper(ghost).Handle, (IntPtr)(-1), p.X - (int)(30 * App.S), p.Y - (int)(26 * App.S), 0, 0, 0x11); }

        class Glow : Adorner
        {
            public Glow(UIElement e) : base(e) { IsHitTestVisible = false; }
            protected override void OnRender(DrawingContext d) { var s = AdornedElement.RenderSize; d.DrawRoundedRectangle(UI.B("#330A84FF"), new Pen(UI.B("#FF0A84FF"), 2), new Rect(1, 1, Math.Max(0, s.Width - 2), Math.Max(0, s.Height - 2)), 8, 8); }
        }
        public static UIElement Lit { get { return lit; } }
        public static void Light(UIElement e)
        {
            if (e == lit) return; if (glow != null) { var l = VisualTreeHelper.GetParent(glow) as AdornerLayer; if (l != null) l.Remove(glow); } glow = null; lit = e; if (e == null) return; var y = AdornerLayer.GetAdornerLayer(e); if (y != null) y.Add(glow = new Glow(e));
        }

        public static string[] Files(DragEventArgs e) { try { return e.Data.GetDataPresent(DataFormats.FileDrop) ? e.Data.GetData(DataFormats.FileDrop) as string[] : null; } catch (Exception) { return null; } }
        static bool Same(string a, string b) { return string.Equals((a ?? "").TrimEnd('\\'), (b ?? "").TrimEnd('\\'), StringComparison.OrdinalIgnoreCase); }
        public static bool Inside(string dir, string[] l) { return l.Any(x => Same(x, dir) || dir.StartsWith(x.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase)); }
        // On the same disk things are moved, to another disk they are copied. Ctrl always copies, Shift always moves.
        public static DragDropEffects What(DragEventArgs e, string[] l, string dir)
        {
            if (l == null || l.Length == 0 || dir == null || Inside(dir, l)) return DragDropEffects.None; bool ctrl = (e.KeyStates & DragDropKeyStates.ControlKey) != 0, shift = (e.KeyStates & DragDropKeyStates.ShiftKey) != 0;
            bool copy = ctrl || !shift && !Same(Path.GetPathRoot(l[0]), Path.GetPathRoot(dir)) || (e.AllowedEffects & DragDropEffects.Move) == 0; if (!copy && l.All(x => Same(Path.GetDirectoryName(x), dir))) return DragDropEffects.None;
            return copy ? e.AllowedEffects & DragDropEffects.Copy : DragDropEffects.Move;
        }
        public static void Drop(DragEventArgs e, string[] l, string dir)
        {
            var w = What(e, l, dir); e.Handled = true; Light(null); if (w == DragDropEffects.Copy) FileOps.Copy(l, dir); else if (w == DragDropEffects.Move) FileOps.Move(l, dir);
            // "Moved" would make the program the files came from delete them a second time; they are moved here already.
            e.Effects = w == DragDropEffects.Copy ? w : DragDropEffects.None;
        }
        // Lets files fall on an element. where: the folder for this spot, and the part that lights up.
        public static void Accept(FrameworkElement el, Func<DragEventArgs, Tuple<string, UIElement>> where)
        {
            el.AllowDrop = true; DragEventHandler over = delegate(object o, DragEventArgs e)
            {
                e.Handled = true; var l = Files(e); var t = where(e); e.Effects = t == null ? DragDropEffects.None : What(e, l, t.Item1); Light(e.Effects != DragDropEffects.None ? t.Item2 : null); var lb = el as ListBox; if (lb != null) Roll(lb, e.GetPosition(lb).Y);
            };
            el.DragEnter += over; el.DragOver += over; el.DragLeave += delegate { Light(null); }; el.Drop += delegate(object o, DragEventArgs e) { var t = where(e); Drop(e, Files(e), t == null ? null : t.Item1); };
        }
        // Near the top or bottom edge a long list moves along.
        static void Roll(ListBox l, double y) { double by = y < 26 ? -14 : y > l.ActualHeight - 26 ? 14 : 0; if (by == 0) return; DependencyObject d = l; while (d != null && !(d is ScrollViewer)) d = VisualTreeHelper.GetChildrenCount(d) > 0 ? VisualTreeHelper.GetChild(d, 0) : null; var s = d as ScrollViewer; if (s != null) s.ScrollToVerticalOffset(s.VerticalOffset + by); }

        // For the self-test: presses the button on something and pulls, as a hand would. The pointer itself is left alone.
        static string[] Taken; [DllImport("user32.dll")] static extern bool GetKeyboardState(byte[] b); [DllImport("user32.dll")] static extern bool SetKeyboardState(byte[] b);
        static void Send(UIElement el, RoutedEvent pre, RoutedEvent main) { var a = new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left) { RoutedEvent = pre, Source = el }; el.RaiseEvent(a); var b = new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left) { RoutedEvent = main, Source = el, Handled = a.Handled }; el.RaiseEvent(b); }
        public static void Click(UIElement el, int n) { foreach (var ev in new[] { Mouse.PreviewMouseDownEvent, Mouse.MouseDownEvent }) { var a = new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left) { RoutedEvent = ev, Source = el }; typeof(MouseButtonEventArgs).GetField("_count", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(a, n); el.RaiseEvent(a); } Mouse.Capture(null); }
        public static string[] Pull(Window w, UIElement el, double by, Action<int> pump)
        {
            Taken = null; var k = new byte[256]; GetKeyboardState(k); k[1] = 0x80; SetKeyboardState(k); /* where the pointer really is does not count here, so how far the hand went is told */ hand = 0;
            Send(el, Mouse.PreviewMouseDownEvent, Mouse.MouseDownEvent); pump(60); k[1] = 0x80; SetKeyboardState(k); Mouse.Capture(null); Mouse.Capture(el); hand = by; foreach (var ev in new[] { Mouse.PreviewMouseMoveEvent, Mouse.MouseMoveEvent }) el.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice, Environment.TickCount) { RoutedEvent = ev, Source = el });
            hand = 0; k[1] = 0; SetKeyboardState(k); Send(el, Mouse.PreviewMouseUpEvent, Mouse.MouseUpEvent); Mouse.Capture(null); pump(60); hand = null; var r = Taken ?? new string[0]; Taken = null; return r;
        }

        public static void Look(string path, string png, Action<int> pump)
        {
            var w = Picture(path, 3); w.Left = w.Top = -9000; w.Show(); pump(500); var b = new System.Windows.Media.Imaging.RenderTargetBitmap(192, 168, 192, 192, PixelFormats.Pbgra32); b.Render((Visual)w.Content); var e = new System.Windows.Media.Imaging.PngBitmapEncoder(); e.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(b)); using (var s = File.Create(png)) e.Save(s); w.Close();
        }

        // For the self-test: knocks on a window the way Windows does when something is dragged over it and let go.
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetProp(IntPtr h, string n);
        delegate int Enter(IntPtr me, IntPtr data, int keys, long at, ref int effect); delegate int Over(IntPtr me, int keys, long at, ref int effect);
        public static int Try(Window w, string[] files, UIElement over, Point at, bool ctrl = false, string held = null, Action mid = null)
        {
            var p = over.PointToScreen(at); long xy = (long)(uint)(int)p.X | (long)(int)p.Y << 32; IntPtr me = GetProp(new WindowInteropHelper(w).Handle, "OleDropTargetInterface"); if (me == IntPtr.Zero) return -1; int k = ctrl ? 9 : 1, ef = 3; var v = Marshal.ReadIntPtr(me);
            var data = new DataObject(DataFormats.FileDrop, files); IntPtr d = Marshal.GetComInterfaceForObject(data, typeof(System.Runtime.InteropServices.ComTypes.IDataObject)); Held = held;
            try
            {
                Func<int, IntPtr> f = i => Marshal.ReadIntPtr(v, i * IntPtr.Size); var enter = (Enter)Marshal.GetDelegateForFunctionPointer(f(3), typeof(Enter)); enter(me, d, k, xy, ref ef); ef = 3; ((Over)Marshal.GetDelegateForFunctionPointer(f(4), typeof(Over)))(me, k, xy, ref ef); int said = ef; if (mid != null) mid(); ef = 3; ((Enter)Marshal.GetDelegateForFunctionPointer(f(6), typeof(Enter)))(me, d, ctrl ? 8 : 0, xy, ref ef); return said;
            }
            finally { Held = null; Marshal.Release(d); GC.KeepAlive(data); }
        }
    }
}
