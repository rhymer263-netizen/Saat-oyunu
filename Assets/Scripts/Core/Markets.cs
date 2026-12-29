using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>Saat fuarındaki bir stant.</summary>
    public sealed class FairStand
    {
        public readonly string Name;
        public readonly string Vendor;
        public readonly bool Female;
        public readonly int Look;
        public readonly string Greeting;
        public readonly string Icon;

        public FairStand(string name, string vendor, bool female, int look, string greeting, string icon)
        {
            Name = name;
            Vendor = vendor;
            Female = female;
            Look = look;
            Greeting = greeting;
            Icon = icon;
        }
    }

    /// <summary>
    /// Saat fuarı (ayda bir hafta sonu) ve bit pazarı (ayın ilk ve son pazarı).
    ///  - Fuarda stant stant gezilir; her standın kendi tarzı ve fuar fiyatı vardır. Parça standında atölye malzemesi
    ///    indirimlidir.
    ///  - Bit pazarında tezgâhlardaki saatlerin çoğu hurdadır; arada taklit vardır, nadiren de kirli/bozuk ama
    ///    değerli bir saat çıkar. Yakından bakma hakkı sınırlıdır.
    /// </summary>
    public static class Markets
    {
        public const int StandWatches = 4;
        public const int PartsStand = 4;            // malzeme standı (saat satmaz)
        public const double PartsDiscount = 0.7;    // malzeme fuarda %30 indirimli

        public const int FleaStalls = 3;
        public const int FleaItemsPerStall = 5;
        public const int FleaLooks = 5;
        public const double GemChance = 0.16;
        public const double FakeChance = 0.14;

        public static readonly IReadOnlyList<FairStand> Stands = new List<FairStand>
        {
            new FairStand("İsviçre Pavyonu", "Monsieur Favre", false, 88001,
                "Bienvenue! İsviçre'nin en iyi saatleri, fuara özel fiyatla.", "star"),
            new FairStand("Japon Standı", "Kenji", false, 88002,
                "Dayanıklı, şık, uygun fiyatlı! Dalgıç ve dijital modellerimize bakın.", "sun"),
            new FairStand("Vintage Köşesi", "Nadide Hanım", true, 88003,
                "Eski saatler, yeni hikâyeler... Biraz bakım ister ama fiyatlar çok iyi.", "clock"),
            new FairStand("Koleksiyoner Masası", "Rüştü Bey", false, 88004,
                "Koleksiyondan ayırdığım parçalar. Siparişin varsa belki burada bulursun.", "search"),
            new FairStand("Yedek Parça Standı", "Usta Cemal", false, 88005,
                "Toptancıdan ucuz! Fuar boyunca bütün malzemelerde %30 indirim.", "wrench"),
        };

        public static readonly string[] StallNames = { "Hurdacı Rıza", "Antikacı Saadet", "Seyyar Kemal" };
        public static readonly bool[] StallFemale = { false, true, false };
        public static readonly int[] StallLooks = { 66101, 66102, 66103 };

        /// <summary>Fuarın stoklarını üretir (fuar başlangıç günü ve en yüksek sınıfa göre).</summary>
        public static List<FairOffer> GenerateFair(Rng rng, int maxTier, WatchCategory? wanted)
        {
            var list = new List<FairOffer>();
            maxTier = Math.Max(1, Math.Min((int)WatchTier.Luks, maxTier));
            for (int stand = 0; stand < PartsStand; stand++)
            {
                for (int i = 0; i < StandWatches; i++)
                {
                    WatchModel model = null;
                    var condition = WatchCondition.CokIyi;
                    int defects = 0;
                    double ratio;
                    switch (stand)
                    {
                        case 0: // isviçre: en üst sınıflar, sıfıra yakın
                            model = rng.Pick(Catalog.ModelsOfTier((WatchTier)Math.Max(1, maxTier - rng.NextInt(0, 2))));
                            condition = rng.Chance(0.6) ? WatchCondition.Sifir : WatchCondition.CokIyi;
                            ratio = rng.NextRange(0.8, 0.9);
                            break;
                        case 1: // japon: dalgıç, dijital, ucuz ve orta
                            model = PickWhere(rng, Math.Min(2, maxTier), m =>
                                Trends.Matches(m, WatchCategory.Dalgic) || Trends.Matches(m, WatchCategory.Dijital));
                            condition = WatchCondition.Sifir;
                            ratio = rng.NextRange(0.72, 0.82);
                            break;
                        case 2: // vintage: bakım ister, ucuz
                            model = rng.Pick(Catalog.ModelsOfTier((WatchTier)rng.NextInt(1, Math.Min(3, maxTier) + 1)));
                            condition = rng.Chance(0.5) ? WatchCondition.Yipranmis : WatchCondition.Iyi;
                            defects = (int)WatchDefect.Kirli;
                            if (rng.Chance(0.5)) defects |= (int)WatchDefect.Cizik;
                            if (rng.Chance(0.35)) defects |= (int)WatchDefect.KayisEski;
                            if (rng.Chance(0.25)) defects |= (int)WatchDefect.Bozuk;
                            ratio = rng.NextRange(0.5, 0.65);
                            break;
                        default: // koleksiyoner: siparişe uyan ya da rastgele
                            if (wanted.HasValue)
                                model = PickWhere(rng, maxTier, m => Trends.Matches(m, wanted.Value));
                            if (model == null) model = rng.Pick(Catalog.ModelsOfTier((WatchTier)rng.NextInt(1, maxTier + 1)));
                            condition = rng.Chance(0.5) ? WatchCondition.CokIyi : WatchCondition.Iyi;
                            ratio = rng.NextRange(0.88, 1.0);
                            break;
                    }
                    if (model == null) model = rng.Pick(Catalog.ModelsOfTier(WatchTier.Ekonomik));
                    long value = Catalog.MarketValue(model, condition, defects);
                    list.Add(new FairOffer
                    {
                        stand = stand,
                        modelId = model.Id,
                        condition = (int)condition,
                        defects = defects,
                        price = Math.Max(10, Margins.Floor(Money.RoundNice(value * ratio), value, model)),
                    });
                }
            }
            return list;
        }

        private static WatchModel PickWhere(Rng rng, int maxTier, Predicate<WatchModel> match)
        {
            var pool = new List<WatchModel>();
            for (int t = 0; t <= maxTier; t++)
                foreach (var m in Catalog.ModelsOfTier((WatchTier)t))
                    if (match(m)) pool.Add(m);
            return pool.Count == 0 ? null : rng.Pick(pool);
        }

        /// <summary>Bit pazarının tezgâhları: çoğu hurda, arada taklit, nadiren cevher.</summary>
        public static List<FleaItem> GenerateFlea(Rng rng, int maxTier)
        {
            var list = new List<FleaItem>();
            maxTier = Math.Max(2, Math.Min((int)WatchTier.Luks, maxTier + 1));
            for (int stall = 0; stall < FleaStalls; stall++)
            {
                for (int i = 0; i < FleaItemsPerStall; i++)
                {
                    var item = new FleaItem { stall = stall };
                    double roll = rng.NextDouble();
                    if (roll < GemChance)
                    {
                        // Cevher: orta/premium (nadiren lüks) bir saat, pis ve bakımsız. Satıcı değerini bilmiyor.
                        int tier = Math.Min(maxTier, rng.Chance(0.15) ? 4 : rng.NextInt(2, 4));
                        var model = rng.Pick(Catalog.ModelsOfTier((WatchTier)tier));
                        item.modelId = model.Id;
                        item.condition = rng.NextInt((int)WatchCondition.Hasarli, (int)WatchCondition.Iyi + 1);
                        item.defects = (int)WatchDefect.Kirli | (rng.Chance(0.6) ? (int)WatchDefect.Bozuk : 0)
                                       | (rng.Chance(0.5) ? (int)WatchDefect.Cizik : 0) | (rng.Chance(0.5) ? (int)WatchDefect.KayisEski : 0);
                        long value = item.TrueValue;
                        item.price = Math.Max(20, Money.RoundNice(value * rng.NextRange(0.15, 0.3)));
                    }
                    else if (roll < GemChance + FakeChance)
                    {
                        // Taklit: markalı sanılır, "kelepir" fiyat. Yakından bakan anlar.
                        var pool = new List<WatchModel>();
                        for (int t = 2; t <= maxTier; t++)
                            foreach (var m in Catalog.ModelsOfTier((WatchTier)t))
                                if (Fakes.CanBeFaked(m)) pool.Add(m);
                        if (pool.Count == 0) pool.AddRange(Catalog.ModelsOfTier(WatchTier.OrtaSegment));
                        var model = rng.Pick(pool);
                        item.modelId = model.Id;
                        item.fake = true;
                        item.fakeTells = Fakes.RollTells(rng);
                        item.condition = (int)WatchCondition.Iyi;
                        long apparent = Catalog.MarketValue(model, WatchCondition.Iyi);
                        item.price = Math.Max(30, Money.RoundNice(apparent * rng.NextRange(0.2, 0.32)));
                    }
                    else
                    {
                        // Hurda: ucuz saat, yıpranmış, çoğu bozuk; fiyatı da değerinden fazla.
                        var model = rng.Pick(Catalog.ModelsOfTier((WatchTier)rng.NextInt(0, 2)));
                        item.modelId = model.Id;
                        item.condition = rng.NextInt((int)WatchCondition.Hasarli, (int)WatchCondition.Iyi + 1);
                        item.defects = (int)WatchDefect.Kirli | (rng.Chance(0.55) ? (int)WatchDefect.Bozuk : 0)
                                       | (rng.Chance(0.5) ? (int)WatchDefect.Cizik : 0) | (rng.Chance(0.6) ? (int)WatchDefect.KayisEski : 0);
                        long value = item.TrueValue;
                        item.price = Math.Max(10, Money.RoundNice(value * rng.NextRange(0.9, 1.5)));
                    }
                    list.Add(item);
                }
            }
            return list;
        }

        /// <summary>Yakından bakılmadan görünen belirsiz tarif.</summary>
        public static string VagueName(FleaItem item)
        {
            var model = item.Model;
            if (model == null) return "Eski saat";
            var s = model.Style;
            string metal = s.CaseColor == 0xD4AF37 || s.CaseColor == 0xC9897A ? "Sarı kasalı" : s.Digital ? "Dijital" : "Çelik kasalı";
            string strap = s.Features != null && s.Features.Contains("bracelet") ? "bilezikli" : "kayışlı";
            string age = item.condition <= (int)WatchCondition.Yipranmis ? "eski" : "kullanılmış";
            return metal + ", " + strap + " " + age + " bir saat";
        }

        /// <summary>Yakından bakınca söylenen: taklitse izi, değilse markası ve hâli.</summary>
        public static string LookText(FleaItem item)
        {
            var model = item.Model;
            if (item.fake)
                return "Lupla bakınca anladın: " + model.FullName + " taklidi! Kadran baskısı bulanık, ağırlığı hafif.";
            string defects = Repairs.Names(item.defects);
            string text = model.FullName + " · " + Catalog.ConditionName((WatchCondition)item.condition);
            if (!string.IsNullOrEmpty(defects)) text += " · " + defects;
            return text;
        }
    }
}
