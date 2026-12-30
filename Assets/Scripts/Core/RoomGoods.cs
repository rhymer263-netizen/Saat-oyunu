using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>Eşyanın durduğu yer.</summary>
    public enum RoomKind { Floor, Wall, Ceiling, Counter, Rug }

    /// <summary>
    /// Dükkâna konan bir eşya. Ölçüler oda birimiyle (oda 1080 geniş). Semte özel eşyalar Furniture listesindendir; diğerleri
    /// (Price &gt; 0) her semtin mobilyacısında satılır, dört rengi vardır ve aynısından üç tane alınabilir.
    /// </summary>
    public sealed class RoomGood
    {
        public string Id, Name, Description = "", Tags = "", Art;
        public string District;         // semte özelse semti
        public long Price;              // Mahalle fiyatı; diğer semtlerde işçilikle birlikte artar
        public RoomKind Kind;
        public float W, H;
        public string[] ColorNames;     // null: tek renk
        public int[] Swatches;
        public string Families = "";    // her rengin ailesi (takım uyumu)
        public bool Text;               // üstünde yazı var, çevrilmez
        public bool Fixed;              // dükkânın tabelası ve kupa rafı: satılmaz, kaldırılmaz, sadece yeri değişir
        public int Glow = -1;           // ışığının rengi
        public float GlowY, GlowR;      // tutma noktasından

        public string ArtOf(int color) => ColorNames != null ? Art + color : Art;
        public bool Is(string tag) => Tags.Contains(tag);
        /// <summary>Bir dükkâna en çok kaç tane konur.</summary>
        public int Max => District != null || Fixed ? 1 : RoomGoods.MaxCopies;
    }

    /// <summary>Birbirine yakışan eşyalar yan yana durunca ortaya çıkan köşe.</summary>
    public sealed class RoomNook
    {
        public string Name, Bonus, Line;
        public FurnitureEffect Effect;
        public double Value;
        public string[] Needs;   // her biri bir etiket
        public string[] Show;    // kartta gösterilen örnek eşyalar

        /// <summary>Bu semtte satılan eşyalarla kurulabilir mi?</summary>
        public bool Available(string districtId)
        {
            foreach (string tag in Needs)
                if (!RoomGoods.All.Exists(g => g.Is(tag) && (g.District == null || g.District == districtId))) return false;
            return true;
        }
    }

    /// <summary>Mobilyacıdaki her şey: semtlere özel eşyalar ve her semtte satılan, dört renkli mobilyalar.</summary>
    public static class RoomGoods
    {
        public const int MaxCopies = 3;
        public const string Sign = "tabelam", Shelf = "kupalar";
        /// <summary>İlk dükkân bunlarla açılır (dededen kalma).</summary>
        public static readonly string[] Starter = { "sandalye", "afis" };

        private static readonly int[] Fabric = { 0x93303F, 0xD69B35, 0x2C5379, 0xD99A88 }, Wood = { 0x7C4A2B, 0xC08D54, 0x2E2A2C, 0xE9E1D3 }, Metal = { 0xCFA23C, 0xB9713A, 0xAEB6BC, 0x2B2E33 };
        private static readonly string[] FabricN = { "Bordo", "Hardal", "Lacivert", "Pudra" }, WoodN = { "Ceviz", "Meşe", "Siyah", "Beyaz" }, MetalN = { "Pirinç", "Bakır", "Çelik", "Siyah" };

        public static readonly List<RoomGood> All = new List<RoomGood>();

        public static readonly RoomNook[] Nooks =
        {
            new RoomNook { Name = "Çay Köşesi", Effect = FurnitureEffect.Patience, Value = 1, Bonus = "Pazarlıkta +1 tur sabır", Line = "Oturup bir çay içtim, keyfim yerine geldi.", Needs = new[] { "sicak", "otur" }, Show = new[] { "sehpa", "berjer" } },
            new RoomNook { Name = "Saat Duvarı", Effect = FurnitureEffect.SellPrice, Value = 0.03, Bonus = "Alıcılar %3 daha cömert", Line = "Şu saatlere bak, hepsi aynı anda çalışıyor!", Needs = new[] { "saat", "saat", "saat" }, Show = new[] { "istasyon", "raf", "ayakli" } },
            new RoomNook { Name = "Galeri", Effect = FurnitureEffect.Reputation, Value = 0.10, Bonus = "İtibar şansı +%10", Line = "Duvarlar müze gibi olmuş.", Needs = new[] { "resim", "resim", "resim" }, Show = new[] { "afis", "ayna", "afis" } },
            new RoomNook { Name = "Müzik Köşesi", Effect = FurnitureEffect.Patience, Value = 1, Bonus = "Pazarlıkta +1 tur sabır", Line = "Bu müzikle insan hiç kalkmak istemiyor.", Needs = new[] { "muzik", "otur" }, Show = new[] { "gramofon", "kanepe" } },
            new RoomNook { Name = "Kedi Sefası", Effect = FurnitureEffect.Customers, Value = 1, Bonus = "Günde +1 müşteri", Line = "Kedinin keyfi benden iyi maşallah.", Needs = new[] { "kedi", "hali", "yesil" }, Show = new[] { "kedi", "halim", "zeytin" } },
            new RoomNook { Name = "Usta Köşesi", Effect = FurnitureEffect.BuyDiscount, Value = 0.03, Bonus = "Satıcılar %3 daha ucuz", Line = "Belli, burada işi bilen bir usta var.", Needs = new[] { "usta", "isik" }, Show = new[] { "cekmece", "lambader" } },
            new RoomNook { Name = "Vitrin Köşesi", Effect = FurnitureEffect.RichCustomers, Value = 0.04, Bonus = "Zengin müşteri şansı +%4", Line = "Dolaptaki saatler ışıl ışıl parlıyor.", Needs = new[] { "dolap", "isik", "ayna" }, Show = new[] { "dolap", "aplik", "ayna" } },
            new RoomNook { Name = "Yeşil Köşe", Effect = FurnitureEffect.Reputation, Value = 0.06, Bonus = "İtibar şansı +%6", Line = "Buranın havası bir başka, mis gibi.", Needs = new[] { "yesil", "yesil" }, Show = new[] { "zeytin", "sarmasik" } },
        };

        static RoomGoods()
        {
            // Semte özel eşyalar: etkileri Furniture'da, yerleri burada
            Old("guguklu", RoomKind.Wall, 190, 420, "saat");
            Old("kanarya", RoomKind.Ceiling, 180, 340, "muzik");
            Old("bitki", RoomKind.Floor, 160, 250, "yesil");
            Old("kasa", RoomKind.Floor, 150, 160, "");
            Old("kedi", RoomKind.Floor, 210, 160, "kedi");
            Old("semaver", RoomKind.Floor, 150, 300, "sicak");
            Old("tavla", RoomKind.Floor, 300, 260, "otur");
            Old("cini", RoomKind.Wall, 250, 300, "resim");
            Old("fener", RoomKind.Ceiling, 260, 340, "isik", 0xFFC46A, 210, 300);
            Old("bakir_tabela", RoomKind.Wall, 170, 320, "", text: true);
            Old("hali", RoomKind.Wall, 320, 230, "resim");
            Old("sandik", RoomKind.Floor, 230, 180, "");
            Old("ekspertiz", RoomKind.Floor, 240, 280, "usta isik", 0xFFE7A8, -200, 170);
            Old("sedef_sehpa", RoomKind.Floor, 300, 230, "sicak");
            Old("tuval", RoomKind.Wall, 320, 240, "resim", text: true);
            Old("vapur", RoomKind.Wall, 300, 190, "resim", text: true);
            Old("tabela", RoomKind.Wall, 170, 330, "isik", 0xFF5FA8, 0, 300, true);
            Old("sifreli_kasa", RoomKind.Wall, 180, 220, "");
            Old("boga", RoomKind.Floor, 195, 300, "", text: true);
            Old("gramofon", RoomKind.Floor, 190, 340, "muzik");
            Old("espresso", RoomKind.Floor, 200, 290, "sicak");
            Old("manzara", RoomKind.Wall, 300, 210, "resim");
            Old("sertifika", RoomKind.Wall, 220, 150, "resim");
            Old("dis_vitrin", RoomKind.Floor, 230, 520, "dolap", text: true);
            Old("akvaryum", RoomKind.Floor, 240, 660, "isik", 0x6FD0F0, -470, 280);
            Old("parmak_kasa", RoomKind.Floor, 150, 168, "");
            Old("makaron", RoomKind.Floor, 180, 250, "sicak");
            Old("koltuk", RoomKind.Floor, 310, 280, "otur");
            Old("buyuk_kasa", RoomKind.Wall, 180, 230, "");
            Old("avize", RoomKind.Ceiling, 220, 300, "isik", 0xFFE7B0, 190, 380);
            Old("kurma_dolabi", RoomKind.Wall, 320, 250, "saat dolap");
            Old("portre", RoomKind.Wall, 210, 260, "resim");
            Old("bust", RoomKind.Floor, 190, 660, "", text: true);
            Old("piyano", RoomKind.Floor, 430, 340, "muzik");
            Old("kordon", RoomKind.Floor, 200, 190, "", text: true);

            New("berjer", "Kanatlı Berjer", 1_200, "Kapitone sırtlı, kanatlı okuma koltuğu. Oturan kolay kolay kalkmaz.", RoomKind.Floor, 260, 330, "otur", FabricN, Fabric, "bhlp");
            New("kanepe", "İkili Kanepe", 1_800, "Bekleyen müşteriye yer açar; yastıkları cabası.", RoomKind.Floor, 430, 250, "otur", FabricN, Fabric, "bhlp");
            New("sandalye", "Kahve Sandalyesi", 300, "Bükme ağaçtan, eski kahvelerin sandalyesi.", RoomKind.Floor, 150, 270, "otur", WoodN, Wood, "cmsw");
            New("sehpa", "Yuvarlak Sehpa", 700, "Üstünde ince belli iki bardak çay hep hazır.", RoomKind.Floor, 210, 170, "sicak", WoodN, Wood, "cmsw");
            New("halim", "Yer Halısı", 800, "Ortası göbekli, saçaklı halı. Dükkânın ayağını yerden keser.", RoomKind.Rug, 560, 150, "hali", FabricN, Fabric, "bhlp");
            New("dolap", "Camlı Dolap", 2_600, "Işıklı raflarında saatler dizili, kilitli camlı dolap.", RoomKind.Floor, 250, 540, "dolap", WoodN, Wood, "cmsw", 0xFFDDA0, -380, 150);
            New("ayakli", "Ayaklı Saat", 2_400, "Sarkacı ağır ağır sallanan, dede boyu ayaklı saat. Hep doğru saati gösterir.", RoomKind.Floor, 170, 600, "saat", WoodN, Wood, "cmsw");
            New("cekmece", "Usta Çekmecesi", 1_400, "Her gözünde ayrı bir parça: vidalar, zemberekler, camlar.", RoomKind.Floor, 330, 270, "usta", WoodN, Wood, "cmsw");
            New("lambader", "Ayaklı Lamba", 600, "Kumaş abajurlu lamba. Akşam olunca köşeyi ısıtır.", RoomKind.Floor, 170, 480, "isik", new[] { "Bordo", "Hardal", "Lacivert", "Krem" }, new[] { 0x93303F, 0xE0B052, 0x2C5379, 0xEADBC8 }, "bhlw", 0xFFDC94, -390, 330);
            New("portmanto", "Portmanto", 400, "Paltosunu asan müşteri acele etmez.", RoomKind.Floor, 170, 480, "", WoodN, Wood, "cmsw");
            New("zeytin", "Saksıda Zeytin", 400, "Küçük bir zeytin ağacı, saksısı elde yapılmış.", RoomKind.Floor, 230, 430, "yesil", new[] { "Kiremit", "Beyaz", "Lacivert", "Hasır" }, new[] { 0xC0633A, 0xF1ECE2, 0x2C5379, 0xCFA468 }, "kwlm");
            New("istasyon", "İstasyon Saati", 600, "Gar duvarından sökülmüş gibi. Akrebi yelkovanı gerçekten yürür.", RoomKind.Wall, 200, 200, "saat", MetalN, Metal, "akgs");
            New("raf", "Saat Rafı", 750, "Üstünde masa saatleri dizili duvar rafı.", RoomKind.Wall, 300, 180, "saat", WoodN, Wood, "cmsw");
            New("ayna", "Yaldızlı Ayna", 650, "Saati koluna takan önce buna bakar.", RoomKind.Wall, 190, 260, "ayna resim", MetalN, Metal, "akgs");
            New("afis", "Eski Afiş", 250, "Bir zamanlar sokakları süsleyen saat ilanı.", RoomKind.Wall, 180, 250, "resim", new[] { "Kırmızı", "Lacivert", "Turkuaz", "Siyah" }, new[] { 0xB5372B, 0x1F3A5F, 0x2F7F86, 0x22242B }, "blts").Text = true;
            New("aplik", "Duvar Apliği", 300, "Duvarda küçük bir ışık, büyük bir hava.", RoomKind.Wall, 110, 170, "isik", MetalN, Metal, "akgs", 0xFFE2A0, -35, 250);
            New("sarkit", "Sarkıt Lamba", 400, "Tezgâhın üstüne inen maden başlıklı lamba.", RoomKind.Ceiling, 150, 350, "isik", MetalN, Metal, "akgs", 0xFFE2A0, 315, 360);
            New("pervane", "Tavan Pervanesi", 900, "Yazın serinletir, ortasındaki lambası da yanar.", RoomKind.Ceiling, 150, 190, "isik", WoodN, Wood, "cmsw", 0xFFE7B4, 165, 330);
            New("sarmasik", "Sarkan Sarmaşık", 300, "Tavandan sarkan sarmaşık; sulamayı unutma.", RoomKind.Ceiling, 190, 330, "yesil", new[] { "Pirinç", "Bakır", "Beyaz", "Siyah" }, new[] { 0xCFA23C, 0xB9713A, 0xEFE8DB, 0x2B2E33 }, "akws");
            New("yazarkasa", "Eski Yazarkasa", 900, "Tuşlu, çekmeceli, zilli. Her satışta çın diye öter gibi.", RoomKind.Counter, 210, 200, "", MetalN, Metal, "akgs").Text = true;
            New("banker", "Masa Lambası", 450, "Cam başlıklı banker lambası, tezgâhın üstüne.", RoomKind.Counter, 180, 190, "", new[] { "Yeşil cam", "Amber", "Lacivert", "Beyaz" }, new[] { 0x1F7A55, 0xE0962F, 0x24508A, 0xF3EEE2 }, "yhlw", 0xFFE2A0, -110, 230);
            New("vazo", "Çiçekli Vazo", 200, "Rengine göre lale, gelincik, lavanta ya da papatya.", RoomKind.Counter, 130, 220, "yesil", new[] { "Lale", "Gelincik", "Lavanta", "Papatya" }, new[] { 0xD9434A, 0xE2622F, 0x8F74C9, 0xFFFFFF }, "bkpw");
            New("terazi", "Hassas Terazi", 800, "Altını, gümüşü tartan kefeli terazi. Ustalık belirtisi.", RoomKind.Counter, 210, 180, "usta", MetalN, Metal, "akgs");
            New("fanus", "Fanuslu Saat", 700, "Cam fanusun içinde dönen toplu masa saati.", RoomKind.Counter, 140, 210, "saat", MetalN, Metal, "akgs");

            All.Add(new RoomGood { Id = Sign, Name = "Dükkânın Tabelası", Description = "Tabelanı istediğin duvara as.", Kind = RoomKind.Wall, W = 350, H = 80, Text = true, Fixed = true });
            All.Add(new RoomGood { Id = Shelf, Name = "Kupa Rafı", Description = "Kazandığın kupalar.", Kind = RoomKind.Wall, W = 226, H = 96, Text = true, Fixed = true });
        }

        private static void Old(string id, RoomKind kind, float w, float h, string tags, int glow = -1, float gy = 0f, float gr = 0f, bool text = false)
        {
            var f = Furniture.Get(id);
            All.Add(new RoomGood
            {
                Id = id, Name = f.Name, Description = f.Description, District = f.DistrictId, Kind = kind, W = w, H = h, Tags = tags,
                Art = "Furniture/" + id, Glow = glow, GlowY = gy, GlowR = gr, Text = text,
            });
        }

        private static RoomGood New(string id, string name, long price, string text, RoomKind kind, float w, float h, string tags, string[] names, int[] colors, string fam, int glow = -1, float gy = 0f, float gr = 0f)
        {
            var g = new RoomGood
            {
                Id = id, Name = name, Price = price, Description = text, Kind = kind, W = w, H = h, Tags = tags, Art = "Oda/" + id, ColorNames = names, Swatches = colors,
                Families = fam, Glow = glow, GlowY = gy, GlowR = gr,
            };
            All.Add(g);
            return g;
        }

        public static RoomGood Get(string id) => All.Find(g => g.Id == id);

        /// <summary>Fiyatı: semte özel eşyalarınki sabittir, diğerleri semte göre artar.</summary>
        public static long Cost(RoomGood g, District district)
        {
            if (g == null || g.Fixed) return 0;
            if (g.District != null) return Furniture.Cost(Furniture.Get(g.Id));
            return Money.RoundNice(g.Price * (district != null ? district.UpgradeCostMultiplier : 1.0));
        }

        /// <summary>Ne işe yarar: semte özel eşyanın etkisi ya da hangi köşenin parçası olduğu.</summary>
        public static string EffectText(RoomGood g, string districtId)
        {
            if (g.District != null) return Furniture.EffectText(Furniture.Get(g.Id));
            if (g.Fixed) return "";
            var names = new List<string>();
            foreach (var n in Nooks)
                if (n.Available(districtId) && System.Array.Exists(n.Needs, g.Is)) names.Add(n.Name);
            return names.Count == 0 ? "Dükkânı şıklaştırır" : string.Join(", ", names) + " parçası";
        }
    }
}
