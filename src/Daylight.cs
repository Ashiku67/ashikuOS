using System;

namespace AshikuOS
{
    // Light by day and dark in the evening, by the clock. A change made by hand in between lasts until the next turn of the day.
    static class Daylight
    {
        static DateTime shown;
        public static bool On { get { return Conf.Get("autodark", "0") == "1"; } }
        // Minutes after midnight.
        public static int Dusk { get { return (int)Conf.Num("darkfrom", 1080); } }
        public static int Dawn { get { return (int)Conf.Num("lightfrom", 360); } }
        public static bool Night(DateTime t, int dusk, int dawn) { double m = t.TimeOfDay.TotalMinutes; return dusk < dawn ? m >= dusk && m < dawn : m >= dusk || m < dawn; }
        // When the present day or night began.
        public static DateTime Began(DateTime t, int dusk, int dawn) { var a = t.Date.AddMinutes(Night(t, dusk, dawn) ? dusk : dawn); return a > t ? a.AddDays(-1) : a; }

        public static void Begin() { if (App.Test || !On) return; var now = DateTime.Now; shown = Began(now, Dusk, Dawn); if (Conf.Get("darkbyhand", "") != shown.Ticks.ToString()) UI.Dark = Night(now, Dusk, Dawn); }
        public static void Look() { if (!On) return; var now = DateTime.Now; var b = Began(now, Dusk, Dawn); if (b == shown) return; shown = b; Turn(Night(now, Dusk, Dawn)); }
        static void Turn(bool dark) { if (UI.Dark == dark) return; UI.Dark = dark; Conf.Set("dark", dark ? "1" : "0"); App.Restyle(); SettingsWin.Recolour(); }
        // Someone pressed the Dark Mode button while this is on.
        public static void ByHand() { if (On) Conf.Set("darkbyhand", Began(DateTime.Now, Dusk, Dawn).Ticks.ToString()); }
        public static void Set(bool on) { Conf.Set("autodark", on ? "1" : "0"); Again(); }
        public static void Move(bool dusk, int by) { int a = Dusk, b = Dawn, v = ((dusk ? a : b) + by + 1440) % 1440; if (v == (dusk ? b : a)) v = (v + by + 1440) % 1440; Conf.Set(dusk ? "darkfrom" : "lightfrom", v.ToString()); Again(); }
        static void Again() { Conf.Set("darkbyhand", ""); shown = DateTime.MinValue; Look(); }
        public static string Clock(int m) { return DateTime.Today.AddMinutes(m).ToString("h:mm tt", System.Globalization.CultureInfo.InvariantCulture); }
    }
}
