using System;
using System.Collections.Generic;
using System.Globalization;

namespace SaatOyunu.Core
{
    /// <summary>İthal saatlerin fiyatını belirleyen döviz.</summary>
    public enum Currency
    {
        Frank = 0,  // İsviçre saatleri
        Yen = 1,    // Japon saatleri
        Dolar = 2,  // Amerikan moda saatleri
    }

    /// <summary>Kur kulisi: o gün hangi döviz ne kadar oynayacak. Bir gün önceden duyulur; Real değilse boş çıkar.</summary>
    public sealed class FxRumor
    {
        public int Day;            // kurun oynayacağı gün
        public Currency Currency;
        public double Percent;     // +12: %12 yükselir, -10: %10 düşer
        public bool Real;
        public bool Up => Percent > 0;
    }

    /// <summary>
    /// Döviz kuru: İsviçre, Japon ve Amerikan saatlerinin fiyatı her gün kurla oynar. Kur tohumdan belirlenir (kayda
    /// gerek yok): küçük günlük dalgalanma, ortalamaya yavaş dönüş ve arada bir sert şok. Şoktan bir gün önce Zaman
    /// Bank'ta kulis duyulur (çoğu zaman doğru çıkar). İthal saat pahalanınca markasız (yerli) saatler öne çıkar.
    /// </summary>
    public static class Fx
    {
        public const int Count = 3;
        public static readonly string[] Names = { "İsviçre Frangı", "Japon Yeni", "Amerikan Doları" };
        public static readonly string[] Short = { "Frank", "Yen", "Dolar" };
        private static readonly string[] Upper = { "FRANK", "YEN", "DOLAR" };
        private static readonly string[] Lower = { "frank", "yen", "dolar" };
        public static readonly string[] Codes = { "CHF", "JPY", "USD" };
        public static readonly string[] Units = { "1 CHF", "100 JPY", "1 USD" };
        public static readonly string[] Origins = { "İsviçre", "Japon", "Amerikan" };
        private static readonly string[] Genitive = { "frangın", "yenin", "doların" };
        public static readonly double[] BaseTl = { 53.0, 28.5, 43.0 };

        /// <summary>Kurdaki değişimin saat fiyatına yansıyan payı (%10 kur artışı = %8 pahalı saat).</summary>
        public const double PassThrough = 0.8;
        /// <summary>İthal saat pahalanınca markasız saatlere kayan talep: ortalama kur artışının bu kadarı.</summary>
        public const double LocalShare = 0.35;

        public const double Revert = 0.05;         // her gün başlangıç kuruna doğru bu kadar döner
        public const double Volatility = 0.011;    // günlük dalgalanma (standart sapma)
        public const double MinRate = 0.8, MaxRate = 1.4;
        public const int FirstEventDay = 4;
        public const double ShockChance = 0.09;    // bir günde kur şoku (kulisi) olma ihtimali
        public const double RumorTrue = 0.8;       // kulisin doğru çıkma ihtimali
        public const double ShockMin = 8, ShockMax = 15;
        public const double UpShare = 0.65;        // şokların çoğu yukarı (lira değer kaybeder)
        public const int HistoryDays = 30;
        public const double ExpensiveAt = 1.06;    // ortalama kur bunun üstündeyse ithal saat "pahalı" sayılır
        public const double CheapAt = 0.95;
        public const double ChipPercent = 2.5;     // fiyat bu kadar saparsa etiketin yanında KUR çipi görünür
        public const double LocalScore = 1.5;      // pahalı kurda yerli saate alıcı ilgisi

        private const int SaltEvent = 51; // (başka günlük zarlarla çakışmasın)

        private static readonly HashSet<string> YenBrands = new HashSet<string> { "Kasi", "Sekio", "People", "Lorien" };
        private static readonly HashSet<string> DollarBrands = new HashSet<string> { "Timeks", "Dizel", "Versene" };

        /// <summary>Bu saatin fiyatı hangi dövize bağlı? Markasız (yerli) saatte null.</summary>
        public static Currency? Of(WatchModel model)
        {
            if (model == null || !model.IsBranded || Crafting.IsCustom(model)) return null; // kendi markan yerli
            if (YenBrands.Contains(model.Brand)) return Currency.Yen;
            if (DollarBrands.Contains(model.Brand)) return Currency.Dolar;
            return Currency.Frank;
        }

        /// <summary>Fiyatı bu dövize bağlı markalar (katalogdaki sırayla).</summary>
        public static List<string> BrandsOf(Currency c)
        {
            var list = new List<string>();
            foreach (var m in Catalog.Models)
                if (Of(m) == c && !list.Contains(m.Brand)) list.Add(m.Brand);
            return list;
        }

        /// <summary>Saatin kur etiketi: "Frank", "Yen", "Dolar" ya da "Yerli".</summary>
        public static string Label(WatchModel model)
        {
            var c = Of(model);
            return c.HasValue ? Short[(int)c.Value] : "Yerli";
        }

        /// <summary>Bir günlük kur adımı: başlangıca doğru dönüş, gürültü ve (varsa) haber şoku.</summary>
        public static double Step(double rate, Rng rng, double shockPercent)
        {
            // Üç düzgün sayının toplamı: yaklaşık normal dağılım, standart sapması Volatility.
            double noise = (rng.NextDouble() + rng.NextDouble() + rng.NextDouble() - 1.5) * 2.0 * Volatility;
            double next = rate + Revert * (1.0 - rate);
            next *= 1.0 + noise;
            if (shockPercent != 0) next *= 1.0 + shockPercent / 100.0;
            return Math.Max(MinRate, Math.Min(MaxRate, next));
        }

        /// <summary>O gün bir kur şoku (ya da boş çıkan kulisi) var mı? Bir gün önceden kulis olarak duyulur.</summary>
        public static FxRumor EventOn(int seed, int day)
        {
            if (day < FirstEventDay) return null;
            var rng = Rng.For(seed, day, SaltEvent);
            if (!rng.Chance(ShockChance)) return null;
            var c = (Currency)rng.NextInt(0, Count);
            bool up = rng.Chance(UpShare);
            double p = Math.Round(rng.NextRange(ShockMin, ShockMax));
            return new FxRumor { Day = day, Currency = c, Percent = up ? p : -p, Real = rng.Chance(RumorTrue) };
        }

        // =====================================================================
        //  Yazılar
        // =====================================================================

        /// <summary>1 CHF = 53,40 TL gibi.</summary>
        public static string TlText(Currency c, double rate) =>
            (BaseTl[(int)c] * rate).ToString("0.00", CultureInfo.InvariantCulture).Replace('.', ',') + " TL";

        /// <summary>Yüzde: 2.43 -> "%2,4"; işaretli: "+%2,4" / "-%1,2".</summary>
        public static string PercentText(double percent, bool signed = true)
        {
            double a = Math.Abs(percent);
            string s = "%" + a.ToString(a >= 10 ? "0" : "0.0", CultureInfo.InvariantCulture).Replace('.', ',');
            if (!signed) return s;
            if (Math.Abs(percent) < 0.05) return "%0";
            return (percent > 0 ? "+" : "-") + s;
        }

        public static string RumorTitle => "KUR KULİSİ";

        /// <summary>Zaman Bank'ta (ve haberlerde) görünen kulis cümlesi.</summary>
        public static string RumorText(FxRumor r)
        {
            int i = (int)r.Currency;
            string move = r.Up ? "%" + Math.Abs(r.Percent).ToString("0", CultureInfo.InvariantCulture) + " kadar fırlayacağı"
                               : "%" + Math.Abs(r.Percent).ToString("0", CultureInfo.InvariantCulture) + " kadar düşeceği";
            string tip = r.Up
                ? Origins[i] + " saatleri pahalanabilir: stok yapmanın tam zamanı olabilir."
                : Origins[i] + " saatleri ucuzlayabilir: bugün almak yerine beklemek iyi olabilir.";
            return "Piyasada yarın " + Genitive[i] + " " + move + " konuşuluyor. " + tip + " (Kulis bu, her zaman doğru çıkmaz.)";
        }

        public static string ResultTitle(FxRumor r) =>
            Upper[(int)r.Currency] + (r.Up ? " FIRLADI" : " DÜŞTÜ");

        public static string ResultBody(FxRumor r, double rate)
        {
            int i = (int)r.Currency;
            string unit = Units[i] + " = " + TlText(r.Currency, rate);
            return r.Up
                ? Names[i] + " bir günde " + PercentText(r.Percent, false) + " yükseldi (" + unit + "). " + Origins[i] +
                  " saatleri pahalandı: vitrininde bu saatlerden olanlar kazançlı, etiketlerini güncellemeyi unutma."
                : Names[i] + " bir günde " + PercentText(r.Percent, false) + " düştü (" + unit + "). " + Origins[i] +
                  " saatleri ucuzladı: toptancıdan almak için iyi gün.";
        }

        public static string FalseTitle => "KULİS BOŞ ÇIKTI";

        public static string FalseBody(FxRumor r) =>
            "Dün konuşulan " + Lower[(int)r.Currency] + " dalgalanması olmadı, kur sakin seyrediyor.";

        /// <summary>Saatin bugünkü kur etkisini anlatan kısa yazı (ör. "Frank pahalı: +%8").</summary>
        public static string EffectText(WatchModel model, double multiplier)
        {
            double p = (multiplier - 1.0) * 100.0;
            var c = Of(model);
            if (!c.HasValue) return p > 0.5 ? "İthal pahalı, yerliye ilgi: " + PercentText(p) : "Yerli saat: kurdan etkilenmez";
            return Short[(int)c.Value] + (p >= 0 ? " pahalı: " : " ucuz: ") + PercentText(p);
        }
    }
}
