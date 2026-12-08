using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>Bir eşyanın dükkâna kazandırdığı etki türü.</summary>
    public enum FurnitureEffect
    {
        SellPrice = 0,     // alıcılar daha yüksek fiyata razı olur (+%)
        BuyDiscount = 1,   // satıcılar saatlerini daha ucuza verir (-%)
        Customers = 2,     // günde +N müşteri
        Patience = 3,      // pazarlıkta müşterinin sabrı +N tur
        RichCustomers = 4, // bir üst sınıftan müşteri gelme şansı (+%)
        Reputation = 5,    // her anlaşmada fazladan +1 itibar şansı (+%)
        Safe = 6,          // gece en değerli N saat kasada kilitli (hırsız alamaz)
    }

    /// <summary>Eşya mağazasındaki bir mobilya / süs eşyası.</summary>
    public sealed class FurnitureDef
    {
        public readonly string Id;
        public readonly string Name;
        public readonly string Description;
        public readonly long BaseCost;
        public readonly FurnitureEffect Effect;
        public readonly double Value; // yüzdeler 0..1 arası (0.05 = %5), adetler tam sayı

        public FurnitureDef(string id, string name, string description, long baseCost, FurnitureEffect effect, double value)
        {
            Id = id;
            Name = name;
            Description = description;
            BaseCost = baseCost;
            Effect = effect;
            Value = value;
        }
    }

    /// <summary>
    /// Eşya mağazası: her dükkân kendi eşyalarını alır. Her eşya bir kez alınır ve o dükkânda kalıcı bir
    /// etki verir. Aynı türden etkiler toplanır. Fiyatlar semte göre pahalanır (geliştirmelerle aynı çarpan).
    /// </summary>
    public static class Furniture
    {
        public static readonly IReadOnlyList<FurnitureDef> All = new List<FurnitureDef>
        {
            new FurnitureDef("bitki", "Saksı Bitkisi",
                "Yeşil bir köşe dükkânı ferahlatır. Müşteriler seni daha çok anlatır.",
                400, FurnitureEffect.Reputation, 0.10),
            new FurnitureDef("semaver", "Çay Semaveri",
                "Gelene bir çay ikram edersin; satıcılar yumuşar, saatini daha ucuza bırakır.",
                800, FurnitureEffect.BuyDiscount, 0.04),
            new FurnitureDef("manzara", "Manzara Tablosu",
                "Duvarda yağlı boya bir Boğaz manzarası. Alıcılar daha yüksek fiyata razı olur.",
                1_200, FurnitureEffect.SellPrice, 0.04),
            new FurnitureDef("koltuk", "Deri Koltuk",
                "Rahat eden müşteri acele etmez: pazarlıkta bir tur daha sabreder.",
                1_500, FurnitureEffect.Patience, 1),
            new FurnitureDef("dis_vitrin", "Dış Vitrin",
                "Kapının yanına camlı bir vitrin. Yoldan geçenler durup içeri girer.",
                2_500, FurnitureEffect.Customers, 2),
            new FurnitureDef("hali", "El Dokuma Halı",
                "Zemine serilen el dokuması halı; varlıklı müşterilerin gözü dükkâna takılır.",
                3_000, FurnitureEffect.RichCustomers, 0.08),
            new FurnitureDef("gramofon", "Gramofon",
                "Arkada hafif bir plak çalar. Müşteri dinlenir, pazarlıkta bir tur daha bekler.",
                3_500, FurnitureEffect.Patience, 1),
            new FurnitureDef("ekspertiz", "Ekspertiz Masası",
                "Büyüteç, terazi ve alet çantası. Saati inceleyen ustayı gören satıcı fazla direnmez.",
                4_000, FurnitureEffect.BuyDiscount, 0.06),
            new FurnitureDef("sertifika", "Sertifika Duvarı",
                "Çerçeveli ustalık belgeleri güven verir; her anlaşma adını daha çok duyurur.",
                5_000, FurnitureEffect.Reputation, 0.20),
            new FurnitureDef("tabela", "Işıklı Tabela",
                "Akşamları da parlayan neon tabela. Uzaktan bile görünürsün.",
                6_000, FurnitureEffect.Customers, 2),
            new FurnitureDef("portre", "Klasik Portre",
                "Yaldızlı çerçevede eski bir usta portresi. Dükkânın havası değişir, fiyatlar yükselir.",
                9_000, FurnitureEffect.SellPrice, 0.08),
            new FurnitureDef("kasa", "Çelik Kasa",
                "Gece kapanışta en değerli 2 saatin kasaya kilitlenir. Hırsız girse de onları alamaz.",
                2_000, FurnitureEffect.Safe, 2),
            new FurnitureDef("buyuk_kasa", "Kombinasyonlu Büyük Kasa",
                "Duvara gömülü dev kasa: en değerli 6 saat gece güvende.",
                12_000, FurnitureEffect.Safe, 6),
            new FurnitureDef("avize", "Kristal Avize",
                "Tavandan sarkan kristal avize. Zengin müşteriler bu ışıltıya dayanamaz.",
                15_000, FurnitureEffect.RichCustomers, 0.15),
        };

        public static FurnitureDef Get(string id)
        {
            foreach (var f in All)
                if (f.Id == id) return f;
            return null;
        }

        /// <summary>Eşyanın bu semtteki fiyatı.</summary>
        public static long Cost(FurnitureDef def, District district)
        {
            double multiplier = district != null ? district.UpgradeCostMultiplier : 1.0;
            return Money.RoundNice(def.BaseCost * multiplier);
        }

        /// <summary>Bir dükkânın sahip olduğu eşyalardaki belli bir etkinin toplamı.</summary>
        public static double Total(ShopState shop, FurnitureEffect effect)
        {
            double sum = 0;
            if (shop == null || shop.furniture == null) return 0;
            foreach (string id in shop.furniture)
            {
                var def = Get(id);
                if (def != null && def.Effect == effect) sum += def.Value;
            }
            return sum;
        }

        public static string EffectName(FurnitureEffect effect)
        {
            switch (effect)
            {
                case FurnitureEffect.SellPrice: return "Satış fiyatı";
                case FurnitureEffect.BuyDiscount: return "Alış indirimi";
                case FurnitureEffect.Customers: return "Müşteri";
                case FurnitureEffect.Patience: return "Sabır";
                case FurnitureEffect.RichCustomers: return "Zengin müşteri";
                case FurnitureEffect.Reputation: return "İtibar";
                case FurnitureEffect.Safe: return "Kasa";
                default: return "";
            }
        }

        /// <summary>Kısa etki metni: "+%4 satış fiyatı", "Günde +2 müşteri" ...</summary>
        public static string EffectText(FurnitureEffect effect, double value)
        {
            int pct = (int)(value * 100 + 0.5);
            switch (effect)
            {
                case FurnitureEffect.SellPrice: return "Alıcılar %" + pct + " daha cömert";
                case FurnitureEffect.BuyDiscount: return "Satıcılar %" + pct + " daha ucuz";
                case FurnitureEffect.Customers: return "Günde +" + (int)value + " müşteri";
                case FurnitureEffect.Patience: return "Pazarlıkta +" + (int)value + " tur sabır";
                case FurnitureEffect.RichCustomers: return "Zengin müşteri şansı +%" + pct;
                case FurnitureEffect.Reputation: return "Anlaşmalarda +1 itibar şansı %" + pct;
                case FurnitureEffect.Safe: return "Gece en değerli " + (int)value + " saat kasada";
                default: return "";
            }
        }

        public static string EffectText(FurnitureDef def) => EffectText(def.Effect, def.Value);
    }
}
