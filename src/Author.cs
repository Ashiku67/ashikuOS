using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace AshikuOS
{
    // Who made this, and how to say thanks. Everything About shows about the maker is in this one file.
    static class Author
    {
        public const string Name = "Ashikul Islam", Role = "UI/UX, product and web designer in Dhaka, Bangladesh", Site = "https://ashikul.info/", Source = "https://github.com/Ashiku67/ashikuOS";
        // Leave empty to hide. The Support button only appears when at least one is filled in.
        public const string BKash = "", PayPal = "";
        public static readonly string[][] Links = {
            new[] { "Website", Site }, new[] { "LinkedIn", "https://www.linkedin.com/in/ashikuixx" }, new[] { "Behance", "https://www.behance.net/ashiku67" }, new[] { "Dribbble", "https://dribbble.com/ashiku67" },
            new[] { "Facebook", "https://www.facebook.com/Ashiku67" }, new[] { "Instagram", "https://instagram.com/ashiku67" }, new[] { "Fiverr", "https://www.fiverr.com/obakgd" }, new[] { "GitHub", "https://github.com/Ashiku67" } };
        public static bool CanSupport { get { return BKash.Length + PayPal.Length > 0; } }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct DD { public int cb; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string name; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string text; public int flags; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string id; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string key; }
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool EnumDisplayDevices(string d, uint i, ref DD dd, uint f);
        public static string Graphics { get { for (uint i = 0; i < 16; i++) { var d = new DD { cb = Marshal.SizeOf(typeof(DD)) }; if (!EnumDisplayDevices(null, i, ref d, 0)) break; if ((d.flags & 4) != 0) return d.text; } return "–"; } }

        public static void Support()
        {
            var sp = new StackPanel { Margin = new Thickness(26, 44, 26, 26) }; Action<string, double, Brush, FontWeight, double> say = (s, z, b, w, gap) => { var t = UI.T(s, z, b, w); t.TextAlignment = TextAlignment.Center; t.TextWrapping = TextWrapping.Wrap; t.TextTrimming = TextTrimming.None; t.Margin = new Thickness(0, 0, 0, gap); sp.Children.Add(t); };
            var cup = UI.G(0xEC32, 44, UI.B("#B0713A")); cup.Margin = new Thickness(0, 0, 0, 10); sp.Children.Add(cup); say("Buy me a cup of coffee", 18, UI.Text, FontWeights.Bold, 4); say("ashikuOS is free. If it made your day nicer, a coffee keeps it going.", 12.5, UI.Sub, FontWeights.Normal, 16);
            foreach (var p in new[] { new[] { "bKash", BKash, "#E2136E" }, new[] { "PayPal", PayPal, "#0070E0" } })
            {
                if (p[1] == "") continue; string v = p[1]; var g = new Grid { Height = 52 }; var l = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(14, 0, 0, 0) }; l.Children.Add(UI.T(p[0], 11.5, UI.B(p[2]), FontWeights.Bold)); l.Children.Add(UI.T(v, 13.5, UI.Text, FontWeights.Medium)); g.Children.Add(l);
                var ct = UI.T("Copy", 12, UI.Text); var c = new Border { Padding = new Thickness(11, 4, 11, 5), CornerRadius = new CornerRadius(6), Background = UI.B(UI.Dark ? "#5A5B62" : "#E6E7EB"), Child = ct, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) };
                UI.Click(c, delegate { try { Clipboard.SetDataObject(v, true); ct.Text = "Copied"; } catch (Exception e) { Conf.Log(e); } }); g.Children.Add(c); sp.Children.Add(new Border { CornerRadius = new CornerRadius(10), Background = UI.B(UI.Dark ? "#333439" : "#FFFFFF"), BorderBrush = UI.Line, BorderThickness = new Thickness(.8), Child = g, Margin = new Thickness(0, 0, 0, 8) });
            }
            Dialogs.Panel(sp, 340, true);
        }
    }
}
