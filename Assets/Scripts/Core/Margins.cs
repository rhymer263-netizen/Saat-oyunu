using System;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Pahalı saatte kâr oranı daralır: sahibi de alıcısı da değerini bilir, yüzde küçülür ama tutar yine büyüktür.
    /// Ucuz saatte hiçbir şey değişmez; <see cref="From"/> ile <see cref="Full"/> arasında yavaş yavaş devreye girer.
    /// Eşya, tip, hikâye gibi bütün avantajlar hesaplandıktan sonra uygulanır; böylece üst üste binip katlanmazlar.
    /// </summary>
    public static class Margins
    {
        /// <summary>Sıfır fiyatı bunun altındaki saatlerde etkisi yok.</summary>
        public const long From = 200_000;
        /// <summary>Bu fiyattan sonra tam etkili.</summary>
        public const long Full = 5_000_000;

        /// <summary>Satıcının ineceği son fiyat bu orana yaklaşır.</summary>
        public const double FloorCenter = 0.94;
        /// <summary>Satıcının ilk istediği fiyat bu orana yaklaşır.</summary>
        public const double AskCenter = 1.04;
        /// <summary>Alışta ve satışta farkın geriye kalan payı (tam etkide).</summary>
        public const double BuyKeep = 0.15, SellKeep = 0.22;
        /// <summary>Kusurların değer kaybından geriye kalan pay (tam etkide): bozuk saat yarı fiyatına düşmez.</summary>
        public const double DefectKeep = 0.3;

        /// <summary>Trendin fiyata etkisinden ve bakım masrafından geriye kalan pay (tam etkide).</summary>
        public const double TrendKeep = 0.2, RepairKeep = 0.3;

        /// <summary>0 (ucuz saat, etkisiz) ... 1 (milyonluk saat, tam etkili).</summary>
        public static double Tight(WatchModel model)
        {
            if (model == null || model.BasePrice <= From) return 0;
            return Math.Min(1.0, Math.Log(model.BasePrice / (double)From) / Math.Log(Full / (double)From));
        }

        private static double Squeeze(double ratio, double center, double keep, WatchModel model)
        {
            double t = Tight(model);
            return t <= 0 ? ratio : ratio + (center + (ratio - center) * keep - ratio) * t;
        }

        private static long Price(long price, long value, double center, WatchModel model) =>
            value <= 0 || Tight(model) <= 0 ? price : Money.RoundNice(value * Squeeze(price / (double)value, center, BuyKeep, model));

        /// <summary>Satıcının son fiyatı.</summary>
        public static long Floor(long floor, long value, WatchModel model) => Price(floor, value, FloorCenter, model);
        /// <summary>Satıcının ilk istediği fiyat.</summary>
        public static long Ask(long ask, long value, WatchModel model) => Price(ask, value, AskCenter, model);

        /// <summary>Mezatta rakiplerin ve ucuzcu satıcıların fiyatı: pahalı saat yok pahasına gitmez (yükseğe dokunulmaz).</summary>
        public static long NotTooCheap(long price, long value, WatchModel model) => Math.Max(price, Floor(price, value, model));

        /// <summary>Alıcının değere göre ödeyeceği en çok oran: 1'in üstü daralır, altına dokunulmaz.</summary>
        public static double Willing(double willingness, WatchModel model) =>
            willingness <= 1.0 ? willingness : Squeeze(willingness, 1.0, SellKeep, model);

        /// <summary>Trend çarpanı: +%80'lik gündem milyonluk saatte +%16 olur.</summary>
        public static double Trend(double multiplier, WatchModel model) => Squeeze(multiplier, 1.0, TrendKeep, model);

        /// <summary>Bakım bedelinin oranı: değer kaybı küçüldüğü için masraf da küçülür, bakım yine kazandırır.</summary>
        public static double Repair(double costRate, WatchModel model) => Squeeze(costRate, 0.0, RepairKeep, model);

        /// <summary>Kusurlu saatin değer çarpanı.</summary>
        public static double Defects(double multiplier, WatchModel model) => Squeeze(multiplier, 1.0, DefectKeep, model);
    }
}
