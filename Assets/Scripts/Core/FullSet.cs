using System;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Kutu ve garanti belgesi ("tam takım"). Markalı ikinci el saatte orijinal kutusu ve garanti belgesi olan saat
    /// daha değerlidir; ikisi birden varsa ayrıca tam takım primi eklenir. Lüks saatte belge çok daha önemlidir.
    /// Markasız saatlerde kutu/belge aranmaz (değere etkisi yok).
    ///
    /// Belge sonradan bulunamaz; kayıp kutu ise Sarı Site'den (ikinci el orijinal kutu) alınabilir. Kutunun fiyatı
    /// saatin sıfır fiyatına göredir, değer artışı ise saatin şu anki değerine göre: yıpranmış saate kutu almak
    /// kâr getirmez, temiz saatte getirir.
    ///
    /// Bu "garanti belgesi", ekspertizin verdiği orijinallik belgesinden (WatchItem.verified) farklıdır.
    /// </summary>
    public static class FullSet
    {
        /// <summary>İkisi birden varsa (tam takım) eklenen prim.</summary>
        public const double SetBonus = 0.03;

        /// <summary>Kayıp kutunun fiyatı: sıfır fiyatın kutu primi kadarının bu oranı.</summary>
        public const double SpareBoxRatio = 0.6;

        /// <summary>Satıcının getirdiği saatte kutu ve belge olma şansı (duruma göre: hasarlı ... sıfır).</summary>
        private static readonly double[] BoxChances = { 0.08, 0.2, 0.4, 0.6, 0.85 };
        private static readonly double[] PapersChances = { 0.03, 0.1, 0.25, 0.45, 0.75 };

        /// <summary>Kutu ya da belge bu saatin değerini etkiler mi (markalı saatler)?</summary>
        public static bool Applies(WatchModel model) => model != null && model.IsBranded;

        /// <summary>Orijinal kutunun değere eklediği oran (ekonomik %5 ... lüks %8).</summary>
        public static double BoxBonus(WatchModel model) => Applies(model) ? 0.04 + 0.01 * (int)model.Tier : 0.0;

        /// <summary>Garanti belgesinin değere eklediği oran (ekonomik %5 ... lüks %11).</summary>
        public static double PapersBonus(WatchModel model) => Applies(model) ? 0.03 + 0.02 * (int)model.Tier : 0.0;

        /// <summary>Kutu ve belgeye göre değer çarpanı (hiçbiri yoksa 1).</summary>
        public static double Multiplier(WatchModel model, bool box, bool papers)
        {
            if (!Applies(model) || (!box && !papers)) return 1.0;
            double m = 1.0;
            if (box) m += BoxBonus(model);
            if (papers) m += PapersBonus(model);
            if (box && papers) m += SetBonus;
            return m;
        }

        /// <summary>Model + durum + kusur + kutu/belge ile piyasa değeri.</summary>
        public static long Value(WatchModel model, WatchCondition condition, int defects, bool box, bool papers)
        {
            long value = Catalog.MarketValue(model, condition, defects);
            return Apply(value, model, box, papers);
        }

        /// <summary>Hesaplanmış bir değere kutu/belge çarpanını uygular.</summary>
        public static long Apply(long value, WatchModel model, bool box, bool papers)
        {
            double m = Multiplier(model, box, papers);
            return m == 1.0 ? value : Money.RoundNice(value * m);
        }

        /// <summary>Satıcının getirdiği saatte kutu/belge var mı? Taklitçiler de kutu ve belge basar; çalıntı mal belgesizdir.</summary>
        public static void Roll(Rng rng, WatchModel model, WatchCondition condition, bool fake, bool hot, out bool box, out bool papers)
        {
            box = papers = false;
            if (!Applies(model)) return;
            int c = Math.Max(0, Math.Min(BoxChances.Length - 1, (int)condition));
            double boxChance = fake ? 0.5 : hot ? 0.15 : BoxChances[c];
            double papersChance = fake ? 0.35 : hot ? 0.0 : PapersChances[c];
            box = rng.Chance(boxChance);
            papers = rng.Chance(papersChance);
        }

        /// <summary>Sarı Site'de ikinci el orijinal kutunun fiyatı.</summary>
        public static long SpareBoxPrice(WatchModel model)
        {
            if (!Applies(model)) return 0;
            return Math.Max(50, Money.RoundNice(model.BasePrice * BoxBonus(model) * SpareBoxRatio));
        }

        /// <summary>
        /// Müşterinin kutudan ya da belgeden söz eden cümlesi bu saate uyuyor mu? Kutulu saate "Kutusu bile yok" ya da
        /// markasız saate "belgesi var" denmesin. Kutu/belge geçmeyen her cümle uyar.
        /// </summary>
        public static bool LineFits(string line, WatchItem watch)
        {
            if (string.IsNullOrEmpty(line)) return true;
            bool box = line.IndexOf("utusu", StringComparison.Ordinal) >= 0;
            bool papers = line.IndexOf("elgesi", StringComparison.Ordinal) >= 0 || line.IndexOf("aturası", StringComparison.Ordinal) >= 0;
            if (!box && !papers) return true;
            if (watch == null || watch.Model == null || !Applies(watch.Model)) return false;
            bool missing = line.IndexOf(" yok", StringComparison.Ordinal) >= 0;
            if (missing) return (!box || !watch.box) && (!papers || !watch.papers);
            return (!box || watch.box) && (!papers || watch.papers);
        }

        /// <summary>Kısa açıklama: "Tam takım", "Kutulu, belgesiz"...</summary>
        public static string Label(bool box, bool papers)
        {
            if (box && papers) return "Tam takım (kutu + belge)";
            if (box) return "Kutulu, belgesiz";
            if (papers) return "Belgeli, kutusuz";
            return "Kutusuz, belgesiz";
        }

        /// <summary>Değere etkisi: "+%15" gibi (etkisi yoksa boş).</summary>
        public static string BonusText(WatchModel model, bool box, bool papers)
        {
            double m = Multiplier(model, box, papers);
            if (m <= 1.0) return "";
            return "+%" + (int)Math.Round((m - 1.0) * 100);
        }

        /// <summary>Satıcının saatini anlatırken söylediği (markasızda boş).</summary>
        public static string SellerRemark(Rng rng, WatchModel model, bool box, bool papers)
        {
            if (!Applies(model)) return "";
            if (box && papers) return " " + rng.Pick(FullSetLines);
            if (box) return " " + rng.Pick(BoxOnlyLines);
            if (papers) return " " + rng.Pick(PapersOnlyLines);
            return rng.Chance(0.5) ? " " + rng.Pick(NothingLines) : "";
        }

        /// <summary>Alıcının tam takım saati görünce söylediği (önüne eklenir).</summary>
        public static string BuyerLikesLine(Rng rng) => rng.Pick(BuyerLines) + " ";

        private static readonly string[] FullSetLines =
        {
            "Kutusu da garanti belgesi de yanımda, tam takım.",
            "Kutusunu, belgesini hiç atmadım; hepsi burada.",
            "Faturası, belgesi, kutusu... Ne ararsan var.",
        };

        private static readonly string[] BoxOnlyLines =
        {
            "Kutusu var ama belgesini kaybettim.",
            "Kutusunu getirdim, belgesi taşınırken kayboldu.",
        };

        private static readonly string[] PapersOnlyLines =
        {
            "Garanti belgesi var, kutusu yok.",
            "Kutusunu çocuklar oyuncak yaptı ama belgesi duruyor.",
        };

        private static readonly string[] NothingLines =
        {
            "Kutusu, belgesi yok; sadece saat.",
            "Kutuyu yıllar önce attık, belge de yok.",
        };

        private static readonly string[] BuyerLines =
        {
            "Vay, kutusu belgesi de varmış, tam takım!",
            "Tam takım mı? İşte bu önemli benim için.",
            "Kutusuyla belgesiyle hediye etmek bambaşka.",
        };
    }
}
