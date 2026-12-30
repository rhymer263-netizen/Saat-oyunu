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

    /// <summary>Eşya mağazasındaki bir mobilya / süs eşyası. Her eşya tek bir semtin mobilyacısında satılır.</summary>
    public sealed class FurnitureDef
    {
        public readonly string Id;
        public readonly string Name;
        public readonly string Description;
        public readonly string DistrictId; // hangi semtin mobilyacısında satılır
        public readonly long Price;
        public readonly FurnitureEffect Effect;
        public readonly double Value; // yüzdeler 0..1 arası (0.05 = %5), adetler tam sayı

        public FurnitureDef(string id, string districtId, string name, string description, long price, FurnitureEffect effect,
            double value)
        {
            Id = id;
            DistrictId = districtId;
            Name = name;
            Description = description;
            Price = price;
            Effect = effect;
            Value = value;
        }
    }

    /// <summary>
    /// Eşya mağazası: her dükkân kendi eşyalarını alır. Her semtin mobilyacısı o semte özgü yedi parça satar (her etki
    /// türünden bir tane): mahallede semaver ve tavla, çarşıda çini ve sedef, Kadıköy'de sokak sanatı ve espresso,
    /// Bağdat'ta akvaryum, Nişantaşı'nda kuyruklu piyano... Üst semtlerin eşyaları hem pahalı hem güçlüdür.
    /// Her eşya bir kez alınır ve o dükkânda kalıcı bir etki verir; aynı türden etkiler toplanır.
    /// Eski kayıtlarda başka semtin eşyası olan dükkânlar onu korur (etkisi sürer).
    /// </summary>
    public static class Furniture
    {
        /// <summary>
        /// Bütün eşyalar. Sıra sahnedeki çizim sırasıdır (her semtte önce duvar/tavan, sonra yerdekiler); mağaza listesi
        /// fiyata göre sıralanır (<see cref="ForDistrict"/>).
        /// </summary>
        public static readonly IReadOnlyList<FurnitureDef> All = new List<FurnitureDef>
        {
            // --- Mahalle Arası: sıcak, samimi, mahalle kahvesi havası
            new FurnitureDef("guguklu", "mahalle", "Guguklu Saat",
                "Her saat başı kapısından kuş çıkıp öter. Saatçiye yakışır; alıcılar dükkâna ısınır, daha cömert olur.",
                3_500, FurnitureEffect.SellPrice, 0.05),
            new FurnitureDef("kanarya", "mahalle", "Kanarya Kafesi",
                "Pirinç kafeste cıvıl cıvıl öten bir kanarya. Kibar hanımefendiler sesine gelir.",
                4_500, FurnitureEffect.RichCustomers, 0.08),
            new FurnitureDef("bitki", "mahalle", "Saksı Bitkisi",
                "Yeşil bir köşe dükkânı ferahlatır. Müşteriler seni daha çok anlatır.",
                500, FurnitureEffect.Reputation, 0.15),
            new FurnitureDef("kasa", "mahalle", "Çelik Kasa",
                "Gece kapanışta en değerli 2 saatin kasaya kilitlenir. Hırsız girse de onları alamaz.",
                2_500, FurnitureEffect.Safe, 2),
            new FurnitureDef("kedi", "mahalle", "Tekir'in Sepeti",
                "Mahallenin tekiri artık senin dükkânında uyuyor. Onu sevmeye gelen çocukların anneleri saatlere de bakıyor.",
                2_000, FurnitureEffect.Customers, 2),
            new FurnitureDef("semaver", "mahalle", "Çay Semaveri",
                "Gelene bir çay ikram edersin; satıcılar yumuşar, saatini daha ucuza bırakır.",
                900, FurnitureEffect.BuyDiscount, 0.05),
            new FurnitureDef("tavla", "mahalle", "Tavla Köşesi",
                "Hasır tabureler, açık tavla, demli çay. Bir el atan müşteri acele etmez: pazarlıkta bir tur daha sabreder.",
                1_500, FurnitureEffect.Patience, 1),

            // --- Kapalıçarşı: çini, bakır, sedef; tarihi çarşı işi
            new FurnitureDef("cini", "carsi", "İznik Çini Pano",
                "Lale desenli el yapımı çiniler. Çarşının ustaları bile durup bakar; adın daha çok duyulur.",
                6_000, FurnitureEffect.Reputation, 0.20),
            new FurnitureDef("fener", "carsi", "Mozaik Fenerler",
                "Tavandan sarkan renkli cam fenerler. Işığı kadranlara vurunca saatler daha değerli görünür.",
                7_500, FurnitureEffect.SellPrice, 0.07),
            new FurnitureDef("bakir_tabela", "carsi", "Bakır Asma Tabela",
                "Ferforje kolda sallanan cep saati biçiminde bakır tabela. Çarşının kalabalığında uzaktan seçilirsin.",
                6_500, FurnitureEffect.Customers, 3),
            new FurnitureDef("hali", "carsi", "El Dokuma Kilim",
                "Duvara asılı el dokuması kilim; varlıklı müşterilerin gözü dükkâna takılır.",
                9_000, FurnitureEffect.RichCustomers, 0.12),
            new FurnitureDef("sandik", "carsi", "Demir Kuşaklı Sandık",
                "Perçinli demir bantlı, asma kilitli eski usul sandık. Gece en değerli 3 saatin içinde güvende.",
                5_500, FurnitureEffect.Safe, 3),
            new FurnitureDef("ekspertiz", "carsi", "Ekspertiz Masası",
                "Büyüteç, terazi ve alet çantası. Saati inceleyen ustayı gören satıcı fazla direnmez.",
                5_000, FurnitureEffect.BuyDiscount, 0.07),
            new FurnitureDef("sedef_sehpa", "carsi", "Sedef Kakmalı Sehpa",
                "Üstünde bakır tepside Türk kahvesi ve lokum. Kahvesini yudumlayan müşteri pazarlıkta bir tur daha bekler.",
                3_500, FurnitureEffect.Patience, 1),

            // --- Kadıköy: bohem, sokak sanatı, vapur, kahve
            new FurnitureDef("sifreli_kasa", "kadikoy", "Şifreli Duvar Kasası",
                "Duvara gömülü, tuş takımlı çelik kasa. Gece en değerli 4 saatin içinde güvende.",
                12_000, FurnitureEffect.Safe, 4),
            new FurnitureDef("tuval", "kadikoy", "Sokak Sanatı Tuvali",
                "Moda'nın sokak sanatçısından eriyen saatli, gözlüklü martılı bir tuval. Fotoğrafı Saatgram'da dolaşır, adın yayılır.",
                15_000, FurnitureEffect.Reputation, 0.25),
            new FurnitureDef("vapur", "kadikoy", "Vapur Maketi",
                "Cam kutuda, ince işçilikle yapılmış klasik bir İstanbul vapuru. Alıcılar dükkânın havasına kapılıp cömertleşir.",
                18_000, FurnitureEffect.SellPrice, 0.09),
            new FurnitureDef("tabela", "kadikoy", "Işıklı Tabela",
                "Akşamları da parlayan neon tabela. Kalabalık sokakta uzaktan bile görünürsün.",
                14_000, FurnitureEffect.Customers, 3),
            new FurnitureDef("boga", "kadikoy", "Bronz Boğa",
                "Kadıköy'ün meşhur boğasının küçük bronz kopyası. İş insanları uğur sayar, dükkâna girip saatlere bakar.",
                22_000, FurnitureEffect.RichCustomers, 0.16),
            new FurnitureDef("gramofon", "kadikoy", "Gramofon",
                "Arkada eski bir plak çalar. Müşteri dinlenir, pazarlıkta iki tur daha bekler.",
                10_000, FurnitureEffect.Patience, 2),
            new FurnitureDef("espresso", "kadikoy", "Espresso Makinesi",
                "Krom gövdeli, basınç göstergeli makine. Satıcıya köpüklü bir kahve yaparsın; saatini daha ucuza bırakır.",
                12_000, FurnitureEffect.BuyDiscount, 0.08),

            // --- Bağdat Caddesi: modern şıklık
            new FurnitureDef("manzara", "bagdat", "Manzara Tablosu",
                "Duvarda yağlı boya bir Boğaz manzarası. Alıcılar daha yüksek fiyata razı olur.",
                40_000, FurnitureEffect.SellPrice, 0.11),
            new FurnitureDef("sertifika", "bagdat", "Sertifika Duvarı",
                "Çerçeveli ustalık belgeleri güven verir; her anlaşma adını daha çok duyurur.",
                30_000, FurnitureEffect.Reputation, 0.30),
            new FurnitureDef("dis_vitrin", "bagdat", "Dış Vitrin",
                "Kapının yanına camlı bir vitrin. Caddede yürüyenler durup içeri girer.",
                35_000, FurnitureEffect.Customers, 4),
            new FurnitureDef("akvaryum", "bagdat", "Akvaryum",
                "Mercanlı, renkli balıklı ışıklı bir akvaryum. Zengin müşteriler balıkları seyrederken saatlere de göz atar.",
                50_000, FurnitureEffect.RichCustomers, 0.20),
            new FurnitureDef("parmak_kasa", "bagdat", "Parmak İzli Kasa",
                "Sadece senin parmak izinle açılan modern kasa. Gece en değerli 6 saatin içinde güvende.",
                28_000, FurnitureEffect.Safe, 6),
            new FurnitureDef("makaron", "bagdat", "Makaron İkramlığı",
                "Cam fanusta rengârenk makaronlar, yanında çikolata. Tatlı dil yılanı deliğinden çıkarır; satıcılar indirim yapar.",
                25_000, FurnitureEffect.BuyDiscount, 0.10),
            new FurnitureDef("koltuk", "bagdat", "Deri Koltuk",
                "Rahat eden müşteri acele etmez: pazarlıkta iki tur daha sabreder.",
                22_000, FurnitureEffect.Patience, 2),

            // --- Nişantaşı: lüks butik
            new FurnitureDef("buyuk_kasa", "nisantasi", "Kombinasyonlu Büyük Kasa",
                "Duvara gömülü dev kasa: en değerli 8 saat gece güvende.",
                50_000, FurnitureEffect.Safe, 8),
            new FurnitureDef("avize", "nisantasi", "Kristal Avize",
                "Tavandan sarkan kristal avize. Zengin müşteriler bu ışıltıya dayanamaz.",
                100_000, FurnitureEffect.RichCustomers, 0.25),
            new FurnitureDef("kurma_dolabi", "nisantasi", "Saat Kurma Dolabı",
                "Siyah lake, camlı dolapta dönen yastıklar. Satıcı saatinin burada bekleyeceğini görünce gönül rahatlığıyla ucuza bırakır.",
                55_000, FurnitureEffect.BuyDiscount, 0.12),
            new FurnitureDef("portre", "nisantasi", "Klasik Portre",
                "Yaldızlı çerçevede eski bir usta portresi. Dükkânın havası değişir, fiyatlar yükselir.",
                80_000, FurnitureEffect.SellPrice, 0.13),
            new FurnitureDef("bust", "nisantasi", "Usta Büstü",
                "Göz lupalı, sakallı bir saat ustasının mermer büstü. Gelen herkes ustalığına saygı duyar; adın dilden dile dolaşır.",
                60_000, FurnitureEffect.Reputation, 0.35),
            new FurnitureDef("piyano", "nisantasi", "Kuyruklu Piyano",
                "Kapağı açık, cilalı siyah bir kuyruklu piyano. Yumuşak notalar eşliğinde müşteri pazarlıkta iki tur daha bekler.",
                70_000, FurnitureEffect.Patience, 2),
            new FurnitureDef("kordon", "nisantasi", "Kırmızı Halı ve Kordon",
                "Kapıda kırmızı halı, pirinç direkler, kadife kordon. Geçen herkes kendini ünlü gibi hisseder, içeri girer.",
                45_000, FurnitureEffect.Customers, 4),
        };

        public static FurnitureDef Get(string id)
        {
            foreach (var f in All)
                if (f.Id == id) return f;
            return null;
        }

        /// <summary>Bir semtin mobilyacısının sattığı eşyalar, ucuzdan pahalıya.</summary>
        public static List<FurnitureDef> ForDistrict(string districtId)
        {
            var list = new List<FurnitureDef>();
            foreach (var f in All)
                if (f.DistrictId == districtId) list.Add(f);
            list.Sort((a, b) => a.Price.CompareTo(b.Price));
            return list;
        }

        /// <summary>Bu eşya bu dükkânın semtinde mi satılıyor?</summary>
        public static bool SoldIn(FurnitureDef def, string districtId) => def != null && def.DistrictId == districtId;

        /// <summary>Eşyanın fiyatı (her eşya kendi semtinde satılır; fiyatı sabittir).</summary>
        public static long Cost(FurnitureDef def) => def != null ? def.Price : 0;

        /// <summary>Dükkânda, kendi semtinin eşyalarından kaç tane var.</summary>
        public static int OwnedInDistrict(ShopState shop)
        {
            if (shop == null || shop.furniture == null) return 0;
            int n = 0;
            foreach (string id in shop.furniture)
                if (SoldIn(Get(id), shop.districtId)) n++;
            return n;
        }

        /// <summary>
        /// Bir dükkânda belli bir etkinin toplamı: sahip olduğu eşyalar (depoda dursalar da) ile yerleşimin kazandırdığı köşe ve
        /// şıklık bonusları.
        /// </summary>
        public static double Total(ShopState shop, FurnitureEffect effect)
        {
            if (shop == null || shop.furniture == null) return 0;
            double sum = shop.RoomBonus(effect);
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
