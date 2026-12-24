namespace SaatOyunu.Core
{
    /// <summary>
    /// Elektrik kesintisi: iki ayda bir kadar olan, ancak o sabah öğrenilen olay. Dükkân karanlıktır, saatlere fenerle
    /// bakılır. Az müşteri gelir; çizik görünmediği için alıcı cömerttir ama sahteci de karanlığı fırsat bilir.
    /// Tohum + günden hesaplanır (kayda yazılmaz).
    /// </summary>
    public static class PowerCuts
    {
        public const int FirstDay = 10;
        /// <summary>Her bu kadar günde bir kesinti olur.</summary>
        public const int Period = 60;
        /// <summary>Kesinti dönemin ilk bu kadar gününden birine düşer: iki kesinti hiç art arda gelmez.</summary>
        public const int Window = 30;
        /// <summary>Karanlıkta sahte saat getiren satıcı bu kat daha sık.</summary>
        public const double FakeFactor = 2.0;

        private const int Salt = 17900;

        public static readonly DayEvent Event = new DayEvent("elektrik", "Elektrikler kesik",
            "Trafo patladı, dükkân karanlık. Saatlere fenerle bakıyorsun. Çizik görünmediği için alıcı cömert, ama sahteciler de bunu biliyor!",
            "bulb", 0, 0.85, 0.05, 0.10, 0, false);

        /// <summary>O gün elektrikler kesik mi? Özel günlerde (bayram, yılbaşı...) kesinti olmaz.</summary>
        public static bool On(int seed, int day)
        {
            if (day < FirstDay) return false;
            int period = (day - FirstDay) / Period;
            int start = FirstDay + period * Period;
            return day == start + Rng.For(seed, period, Salt).NextInt(0, Window) && Calendar.SpecialOn(day) == null;
        }
    }
}
