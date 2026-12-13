using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Hırsızlık kuralları:
    ///  - Gece soygunu: vitrin ne kadar değerliyse, semt ne kadar tehlikeliyse ve güvenlik ne kadar zayıfsa o kadar
    ///    olası. Hırsız genelde en pahalı 1-2 saati götürür. Mobilyacıdaki kasa, en değerli saatleri gece kilitler.
    ///  - Sigorta (Zaman Bank): saatler tek tek sigortalanır; bir kerelik prim piyasa değerinin %10'u, çalınırsa
    ///    o saatin değerinin %70'i ödenir. Saat satılınca sigortası da biter.
    ///  - Gündüz yankesici: "deneyebilir miyim?" diyen müşterinin hareketleri ele verir (gözü kapıda...). "Bir bakayım"
    ///    deyip saati geri alırsan kaçar; aldırmazsan saatle kaçar.
    ///  - Çalınan saat bazen birkaç gün sonra mezatta çıkar: geri alabilirsin.
    ///  - Kayıp mal ilanı: satıcılar arada çalıntı saat getirir (ucuza). Polis seri numarasını ilan edince saati
    ///    teslim edersen itibar kazanırsın; saklarsan baskın riski var.
    /// </summary>
    public static class Security
    {
        public const int FirstRobberyDay = 8;
        public const int RobberyGapDays = 12;
        public const double InsurancePayout = 0.7;
        public const double InsuranceRate = 0.10;    // bir kerelik prim: saatin piyasa değerinin %10'u
        public const long InsuranceMinPremium = 10;
        public const double ReappearChance = 0.45;  // çalınan saatin mezatta çıkma olasılığı

        // Yankesici
        public const int FirstPickpocketDay = 4;
        public const double TryOnChance = 0.1;      // sıradan alıcının saati denemek istemesi
        public const double HonestTellChance = 0.3; // dürüst müşterinin de bir "şüpheli" hareketi olabilir
        public const int ThiefTells = 2;
        public const int CatchReputation = 2;

        // Çalıntı mal (kayıp mal ilanı)
        public const double HotChance = 0.035;
        public const int FirstHotDay = 5;
        public const int TurnInReputation = 6;
        public const int RaidReputation = 8;
        public const double RaidChance = 0.18;      // ilan çıktıktan sonra her sabah
        public const double RaidFineRatio = 0.1;

        /// <summary>Semtin gece suç oranı (temel olasılık).</summary>
        public static double Crime(District d)
        {
            switch (d?.Id)
            {
                case "mahalle": return 0.02;
                case "carsi": return 0.035;
                case "kadikoy": return 0.03;
                case "bagdat": return 0.025;
                default: return 0.02;
            }
        }

        /// <summary>Güvenlik seviyesi (alarm, kamera) hırsızı caydırır.</summary>
        public static double SecurityFactor(int level) => 1.0 / (1.0 + 1.2 * Math.Max(0, level));

        /// <summary>Vitrinin cazibesi: değer arttıkça hırsızın gözü dükkâna takılır.</summary>
        public static double Attraction(long stockValue)
        {
            double v = Math.Max(1000.0, stockValue);
            return Math.Min(1.6, 0.4 + 0.4 * Math.Log10(v / 1000.0));
        }

        /// <summary>Bu gece soygun olasılığı.</summary>
        public static double RobberyChance(District d, int securityLevel, long stockValue) =>
            Crime(d) * Attraction(stockValue) * SecurityFactor(securityLevel);

        /// <summary>Gündüz bir alıcının yankesici olma olasılığı.</summary>
        public static double PickpocketChance(District d, int securityLevel) => Crime(d) * 1.1 * SecurityFactor(securityLevel);

        // Kovalamaca: yankesici saatle kaçınca peşinden koşulur (güvenlik varsa görevli kovalar).
        public const int ChaseCatchReputation = 3;

        /// <summary>Kovalayanın hızı: güvenlik görevlisi seviyeye göre daha hızlı koşar (mini oyun bunu kullanır).</summary>
        public static double ChaseSpeedBonus(int securityLevel) => 0.25 * Math.Max(0, securityLevel);

        /// <summary>Mini oyun oynanmadığında (otomatik oyuncu) yakalama olasılığı.</summary>
        public static double ChaseCatchChance(int securityLevel) => Math.Min(0.85, 0.45 + 0.15 * Math.Max(0, securityLevel));

        /// <summary>Bir saatin sigorta primi (bir kerelik).</summary>
        public static long Premium(long marketValue) =>
            marketValue <= 0 ? 0 : Math.Max(InsuranceMinPremium, Money.RoundNice(marketValue * InsuranceRate));

        /// <summary>Güvenlik kamerası kaydında hırsız hakkında görülen ayrıntı.</summary>
        public static readonly string[] FootageClues =
        {
            "Beyaz spor ayakkabısında kırmızı bir çizgi var.",
            "Sırtında kahverengi bir çuval taşıyor.",
            "Kilidi on saniyede açtı: bu işin acemisi değil.",
            "Sol eldiveni yırtık, parmağı görünüyor.",
            "Kapıda bir an durup kameraya baktı.",
            "Fenerini hep yere tuttu, yüzünü saklıyor.",
        };

        /// <summary>Yankesicinin ve bazen dürüst müşterinin hareketleri.</summary>
        public static readonly string[] Tells =
        {
            "Gözü sürekli kapıda.",
            "Saate değil, sokağa bakıyor.",
            "Kapüşonunu hiç indirmedi.",
            "Kapının önünde motoru çalışır hâlde bekliyor.",
            "Elleri titriyor, terlemiş.",
            "Fiyatı hiç sormadı.",
            "Çok aceleci, sürekli saatine bakıyor.",
            "Kolunu tezgâhın altına sakladı.",
        };

        public static readonly string[] TryOnLines =
        {
            "Şunu bir takıp bakabilir miyim?",
            "Bileğimde nasıl durur, bir deneyeyim mi?",
            "Çok güzelmiş! Bir dakika takayım, aynaya bakayım.",
        };

        /// <summary>Müşterinin 'count' farklı şüpheli hareketini rastgele seçer (Tells listesindeki indeksler).</summary>
        public static List<int> RollTells(Rng rng, int count)
        {
            var list = new List<int>();
            while (list.Count < count)
            {
                int i = rng.NextInt(0, Tells.Length);
                if (!list.Contains(i)) list.Add(i);
            }
            return list;
        }

        /// <summary>Gece kasaya kilitlenecek saatler (en değerli N saat).</summary>
        public static List<WatchItem> Locked(List<WatchItem> inventory, int safeSlots)
        {
            var sorted = new List<WatchItem>(inventory);
            sorted.Sort((a, b) => b.TrueValue.CompareTo(a.TrueValue));
            if (safeSlots < sorted.Count) sorted.RemoveRange(Math.Max(0, safeSlots), sorted.Count - Math.Max(0, safeSlots));
            return sorted;
        }

        /// <summary>Çalıntı malı getiren satıcının sözleri.</summary>
        public static readonly string[] HotSellerLines =
        {
            " Acelem var, nakit lazım. Faturası yok ama sağlam saat.",
            " Babamdan kaldı... Belgesi kayboldu. Ucuza veriyorum, hemen alırsan.",
            " Sorma nereden, ucuza veriyorum işte. Al, kârını yap.",
        };
    }
}
