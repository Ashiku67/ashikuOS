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
        // Makes the picture if the setting is on but it was never made.
        public static void Keep() { if (On && !File.Exists(Ours)) Apply(); }
        public static void Apply()
        {
            if (App.Test || !On) return; try { var s = System.Windows.Forms.Screen.PrimaryScreen.Bounds; var e = new JpegBitmapEncoder { QualityLevel = 93 }; e.Frames.Add(BitmapFrame.Create(Picture(s.Width, s.Height))); var m = new MemoryStream(); e.Save(m); byte[] b = m.ToArray(); bool first = !File.Exists(Before); if (!first) File.WriteAllBytes(Ours, b); Send(Ours, first, b); } catch (Exception x) { Conf.Log(x); }
        }

        static Type Rt(string name, string from) { return Type.GetType(name + ", " + from + ", ContentType=WindowsRuntime", true); }
        static readonly string Rtw = ", System.Runtime.WindowsRuntime, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089";
        static Task Wait(object op, Type result)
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
