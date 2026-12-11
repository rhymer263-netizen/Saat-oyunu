using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>Saat kategorileri: trendler ve koleksiyoner siparişleri bunlarla tanımlanır (her sınıfta örneği var).</summary>
    public enum WatchCategory
    {
        Dalgic = 0,
        Kronograf = 1,
        Pilot = 2,
        AltinKasa = 3,
        Dijital = 4,
        DeriKayis = 5,
        CelikBilezik = 6,
    }

    /// <summary>Bir kategorinin fiyatının birkaç günlüğüne fırladığı gündem olayı (kaydedilir).</summary>
    [Serializable]
    public class TrendState
    {
        public int category;      // WatchCategory
        public int announceDay;   // Saatgram'da görüldüğü gün (söylentiyse başlamadan bir gün önce)
        public int startDay;      // fiyatların yükseldiği ilk gün
        public int endDay;        // son gün (dahil)
        public int percent;       // fiyat artışı, ör. 60 = +%60
        public int headline;      // haber metni (Trends.Headlines indeksi)
        public string author;     // paylaşan hesap
        public bool seen;         // Saatgram'da görüldü mü (rozet için)

        public WatchCategory Category => (WatchCategory)category;
        public bool ActiveOn(int day) => day >= startDay && day <= endDay;
        public bool VisibleOn(int day) => day >= announceDay && day <= endDay;
        public bool Rumor(int day) => day < startDay;
        public double Multiplier => 1.0 + percent / 100.0;
    }

    /// <summary>
    /// Saatgram gündemi: ünlülerin taktığı saatler, diziler, maçlar... Bir kategorinin (dalgıç, altın kasa,
    /// kronograf...) fiyatı 1-2 günlüğüne fırlar. Alıcılar o tarz saatlere daha çok para verir, satıcılar da biraz
    /// daha pahalıya satar. Bazen haber bir gün önceden söylenti olarak düşer: elindeki saati satmayıp bekleyebilirsin.
    /// Etki ucuz ve pahalı her sınıfta geçerlidir.
    /// </summary>
    public static class Trends
    {
        public const int MaxActive = 2;
        public const double DailyChance = 0.3;
        public const double RumorChance = 0.45;
        /// <summary>Satıcılar trendi alıcılar kadar abartmaz: artışın bu kadarını isterler.</summary>
        public const double SellerShare = 0.4;

        private static readonly string[] Names =
            { "Dalgıç saatler", "Kronograflar", "Pilot saatleri", "Altın kasalı saatler", "Dijital saatler", "Deri kayışlı saatler", "Çelik bilezikli saatler" };

        private static readonly string[] Short =
            { "dalgıç", "kronograf", "pilot", "altın kasalı", "dijital", "deri kayışlı", "çelik bilezikli" };

        private static readonly string[] Labels =
            { "Dalgıç", "Kronograf", "Pilot", "Altın kasa", "Dijital", "Deri kayış", "Çelik bilezik" };

        public static string Name(WatchCategory c) => Names[(int)c];

        /// <summary>Saat kartındaki kısa ad: "Dalgıç", "Kronograf", "Altın kasa"...</summary>
        public static string Label(WatchCategory c) => Labels[(int)c];

        /// <summary>Bu saatin girdiği bütün kategoriler (dalgıç, kronograf, pilot...).</summary>
        public static List<WatchCategory> CategoriesOf(WatchModel model)
        {
            var list = new List<WatchCategory>();
            if (model == null) return list;
            for (int i = 0; i < Names.Length; i++)
                if (Matches(model, (WatchCategory)i)) list.Add((WatchCategory)i);
            return list;
        }

        /// <summary>Kategoriler tek satırda: "Kronograf · Çelik bilezik" (hiçbiri yoksa boş).</summary>
        public static string CategoryText(WatchModel model, int max = int.MaxValue)
        {
            var list = CategoriesOf(model);
            if (list.Count > max) list.RemoveRange(max, list.Count - max);
            var parts = new string[list.Count];
            for (int i = 0; i < list.Count; i++) parts[i] = Label(list[i]);
            return string.Join(" · ", parts);
        }

        /// <summary>Cümle içinde: "altın kasalı", "dalgıç"...</summary>
        public static string Adjective(WatchCategory c) => Short[(int)c];

        public static string Icon(WatchCategory c)
        {
            switch (c)
            {
                case WatchCategory.Dalgic: return "sun";
                case WatchCategory.Kronograf: return "clock";
                case WatchCategory.Pilot: return "flag";
                case WatchCategory.AltinKasa: return "coin";
                case WatchCategory.Dijital: return "phone";
                case WatchCategory.DeriKayis: return "watch";
                default: return "shield";
            }
        }

        public static bool Matches(WatchModel model, WatchCategory c)
        {
            if (model == null) return false;
            var s = model.Style;
            switch (c)
            {
                case WatchCategory.Dalgic: return Has(s.Features, "diver");
                case WatchCategory.Kronograf: return Has(s.Features, "chrono");
                case WatchCategory.Pilot: return Has(s.Features, "pilot");
                case WatchCategory.AltinKasa: return s.CaseColor == 0xD4AF37 || s.CaseColor == 0xC9897A;
                case WatchCategory.Dijital: return s.Digital;
                case WatchCategory.DeriKayis: return Has(s.Features, "leather");
                case WatchCategory.CelikBilezik: return Has(s.Features, "bracelet");
                default: return false;
            }
        }

        private static bool Has(string features, string f)
        {
            foreach (var part in features.Split(','))
                if (part.Trim() == f) return true;
            return false;
        }

        public static int CategoryCount => Names.Length;

        /// <summary>Bu kategoride, verilen sınıflar arasında model var mı?</summary>
        public static bool Exists(WatchCategory c, int minTier, int maxTier)
        {
            foreach (var m in Catalog.Models)
                if ((int)m.Tier >= minTier && (int)m.Tier <= maxTier && Matches(m, c)) return true;
            return false;
        }

        // ------------------------------------------------------------------
        //  Haberler: {0} = kategori sıfatı ("dalgıç")
        // ------------------------------------------------------------------

        public static readonly string[][] Headlines =
        {
            // Dalgıç
            new[]
            {
                "Ünlü bir aktör dün gece galaya 1960 model bir dalgıç saatiyle geldi! Herkes aynısını arıyor.",
                "Yeni denizaltı filmi gişeyi salladı: başrolün bileğindeki dalgıç saati olay oldu.",
                "Milli yüzücü rekoru kırdı, bileğindeki dalgıç saati sosyal medyada patladı.",
            },
            // Kronograf
            new[]
            {
                "Formula pilotu kürsüde kronografını öptü! Kronograf aramaları %300 arttı.",
                "Ünlü bir futbolcu imza töreninde kronograf taktı, fotoğraf milyon beğeni aldı.",
                "Yarış dizisi rekor kırdı: herkes direksiyondaki kronografı soruyor.",
            },
            // Pilot
            new[]
            {
                "Havacılık filmi vizyona girdi: pilot saatlerine talep uçtu!",
                "Ünlü bir şarkıcı klibinde eski bir pilot saati taktı, gençler peşine düştü.",
            },
            // Altın
            new[]
            {
                "Düğün sezonu açıldı: altın kasalı saatler takı yerine geçiyor!",
                "Bir rapçi klibinde bileğini altın saatlerle doldurdu, altın kasa yeniden moda.",
                "Dizinin kötü adamının altın saati gündem oldu: 'Nereden bulurum?' mesajları yağıyor.",
            },
            // Dijital
            new[]
            {
                "Retro akımı: 80'ler dijital saatleri yeniden moda! Gençler kapışıyor.",
                "Ünlü bir YouTuber eski dijital saatini gösterdi, video bir günde 5 milyon izlendi.",
            },
            // Deri
            new[]
            {
                "Ünlü bir modacı 'Bu sezon deri kayış' dedi, vitrinler deri kayışlı saat arıyor.",
                "Dönem dizisi başladı: klasik deri kayışlı saatler herkesin bileğinde.",
            },
            // Çelik
            new[]
            {
                "Bir iş insanı röportajda çelik bilezikli saatini çıkarmadı: 'Başarının simgesi' dendi, talep patladı.",
                "Futbol yıldızının çelik bilezikli saati transfer töreninde parladı.",
            },
        };

        public static readonly string[] Authors =
        {
            "gundem_saat", "magazin_kolu", "trend_avcisi", "stil_rehberi", "saat_dedikodu", "unlu_bilekler",
        };

        public static string Headline(TrendState t)
        {
            var list = Headlines[Math.Max(0, Math.Min(Headlines.Length - 1, t.category))];
            return list[Math.Max(0, t.headline) % list.Length];
        }

        /// <summary>Yeni günün trendi (varsa). day: haberin görüldüğü gün.</summary>
        public static TrendState Roll(Rng rng, int day, IReadOnlyList<TrendState> existing)
        {
            int live = 0;
            foreach (var t in existing) if (t.endDay >= day) live++;
            if (live >= MaxActive || !rng.Chance(DailyChance)) return null;

            // Hâlâ süren bir trendle aynı kategori olmasın
            var options = new List<int>();
            for (int c = 0; c < CategoryCount; c++)
            {
                bool taken = false;
                foreach (var t in existing) if (t.endDay >= day && t.category == c) taken = true;
                if (!taken) options.Add(c);
            }
            if (options.Count == 0) return null;

            int cat = rng.Pick(options);
            bool rumor = rng.Chance(RumorChance);
            int start = rumor ? day + 1 : day;
            return new TrendState
            {
                category = cat,
                announceDay = day,
                startDay = start,
                endDay = start + rng.NextInt(0, 2), // 1-2 gün
                percent = 5 * rng.NextInt(7, 17),   // +%35..+%80
                headline = rng.NextInt(0, Headlines[cat].Length),
                author = rng.Pick(Authors),
            };
        }
    }
}
