using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace AshikuOS
{
    // The picture of the person using the computer: their own choice here, otherwise the one from their Windows account.
    static class Face
    {
        static string Own { get { return Path.Combine(Conf.Dir, "face.png"); } }
        public static bool Chosen { get { return File.Exists(Own); } }

        static string Windows()
        {
            if (App.Test) return null;
            try
            {
                string id = System.Security.Principal.WindowsIdentity.GetCurrent().User.Value;
                using (var root = Microsoft.Win32.RegistryKey.OpenBaseKey(Microsoft.Win32.RegistryHive.LocalMachine, Microsoft.Win32.RegistryView.Registry64)) using (var k = root.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\AccountPicture\Users\" + id))
                    if (k != null) foreach (string n in new[] { "Image448", "Image424", "Image240", "Image1080", "Image192", "Image96" }) { var f = k.GetValue(n) as string; if (f != null && File.Exists(f)) return f; }
            }
            catch (Exception e) { Conf.Log(e); }
            return null;
        }

        // The middle square of a picture, at most px wide, turned the way the camera was held.
        static BitmapSource Square(string file, int px)
        {
            var m = new MemoryStream(File.ReadAllBytes(file)); var fr = BitmapDecoder.Create(m, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad).Frames[0]; int turn = 0;
            try { var md = fr.Metadata as BitmapMetadata; object o = md == null ? null : md.GetQuery("System.Photo.Orientation"); int v = o == null ? 1 : Convert.ToInt32(o); turn = v == 6 ? 90 : v == 3 ? 180 : v == 8 ? 270 : 0; } catch { }
            int s = Math.Min(fr.PixelWidth, fr.PixelHeight); BitmapSource b = new CroppedBitmap(fr, new Int32Rect((fr.PixelWidth - s) / 2, (fr.PixelHeight - s) / 2, s, s)); double z = Math.Min(1, px / (double)s);
            var d = new DrawingVisual(); RenderOptions.SetBitmapScalingMode(d, BitmapScalingMode.HighQuality); int w = Math.Max(1, (int)Math.Round(s * z)); using (var c = d.RenderOpen()) { c.PushTransform(new RotateTransform(turn, w / 2.0, w / 2.0)); c.DrawImage(b, new Rect(0, 0, w, w)); }
            var r = new RenderTargetBitmap(w, w, 96, 96, PixelFormats.Pbgra32); r.Render(d); r.Freeze(); return r;
        }

        public static FrameworkElement Round(double size)
        {
            BitmapSource p = null; int px = (int)Math.Ceiling(size * 2 * App.S); try { if (Chosen) p = Square(Own, px); } catch (Exception e) { Conf.Log(e); }
            if (p == null) try { string f = Windows(); if (f != null) p = Square(f, px); } catch (Exception e) { Conf.Log(e); }
            var b = new Border { Width = size, Height = size, CornerRadius = new CornerRadius(size / 2) };
            if (p == null) { b.Background = Icons.Grad("#A8B0BF", "#7C8596"); b.Child = UI.G(0xE77B, size * .475, Brushes.White); } else { b.Background = new ImageBrush(p) { Stretch = Stretch.UniformToFill }; RenderOptions.SetBitmapScalingMode(b, BitmapScalingMode.HighQuality); }
            return b;
        }

        public static bool Pick(Window w)
        {
            var f = new Microsoft.Win32.OpenFileDialog { Title = "Choose your picture", Filter = "Pictures|*.jpg;*.jpeg;*.png;*.bmp" }; if (f.ShowDialog(w) != true) return false; return Use(f.FileName);
        }
        public static bool Use(string file)
        {
            try { var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(Square(file, 512))); var m = new MemoryStream(); e.Save(m); File.WriteAllBytes(Own, m.ToArray()); return true; } catch (Exception x) { Conf.Log(x); return false; }
        }
        public static void Reset() { try { File.Delete(Own); } catch (Exception e) { Conf.Log(e); } }
    }
}
