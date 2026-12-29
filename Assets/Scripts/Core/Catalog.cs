using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>Saat sınıfları: markasızdan lükse (ve en üstte ultra lükse) doğru ilerleme.</summary>
    public enum WatchTier
    {
        Markasiz = 0,
        Ekonomik = 1,
        OrtaSegment = 2,
        Premium = 3,
        Luks = 4,
        UltraLuks = 5,  // milyonluk tek parça saatler: safir kasa, tourbillon, rulet, motor, opera...
    }

    /// <summary>Saatin durumu, piyasa değerini çarpan olarak etkiler.</summary>
    public enum WatchCondition
    {
        Hasarli = 0,
        Yipranmis = 1,
        Iyi = 2,
        CokIyi = 3,
        Sifir = 4,
    }

    public enum CaseShape
    {
        Round = 0,
        Square = 1,
    }

    /// <summary>
    /// Saatin görünüşü (0xRRGGBB renkler). Çizim üretici (Tools/ArtGen) bunlarla saat resmini çizer.
    /// Features: virgülle ayrılmış özellikler: diver, chrono, gmt, date, moon, pilot, tourbillon, fluted (tırtıklı
    /// çerçeve), stripes (çizgili kadran), bracelet / leather (kayış türü).
    /// Bezel / Bezel2: renkli dönen çerçeve (ikinci renk varsa iki renkli, ör. kırmızı-mavi GMT).
    /// </summary>
    public sealed class WatchStyle
    {
        public readonly uint CaseColor;
        public readonly uint DialColor;
        public readonly uint StrapColor;
        public readonly CaseShape Shape;
        public readonly bool Digital;
        public readonly string Features;
        public readonly uint Bezel;
        public readonly uint Bezel2;

        public WatchStyle(uint caseColor, uint dialColor, uint strapColor,
            CaseShape shape = CaseShape.Round, bool digital = false, string features = "", uint bezel = 0, uint bezel2 = 0)
        {
            CaseColor = caseColor;
            DialColor = dialColor;
            StrapColor = strapColor;
            Shape = shape;
            Digital = digital;
            Features = features ?? "";
            Bezel = bezel;
            Bezel2 = bezel2;
        }
    }

    /// <summary>Katalogdaki bir saat modeli (ör. "Zamanix Krono").</summary>
    public sealed class WatchModel
    {
        public readonly string Id;
        public readonly string Brand;   // markasız saatlerde boş
        public readonly string Name;
        public readonly WatchTier Tier;
        public readonly long BasePrice; // sıfır (yeni) piyasa fiyatı
        public readonly WatchStyle Style;

        public WatchModel(string id, string brand, string name, WatchTier tier, long basePrice, WatchStyle style)
        {
            Id = id;
            Brand = brand ?? "";
            Name = name;
            Tier = tier;
            BasePrice = basePrice;
            Style = style;
        }

        public bool IsBranded => Brand.Length > 0;
        public string FullName => IsBranded ? Brand + " " + Name : Name;
        public string BrandLabel => IsBranded ? Brand : "Markasız";
    }

    /// <summary>
    /// Tüm saat modelleri. En ucuzlar markasızdır; diğerleri oyunun kendi (sevilen saatlerden esinlenen) markalarıdır.
    /// Yeni saat eklemek için listeye bir satır eklemek yeterli (sonra çizimleri yeniden üret, bkz. README).
    /// </summary>
    public static class Catalog
    {
        public const int TierCount = 6;

        // Sık kullanılan renkler
        private const uint Steel = 0xB8BEC6, Gold = 0xD4AF37, RoseGold = 0xC9897A, Titanium = 0x8C9196,
            Platinum = 0xE5E4E2, BlackPlastic = 0x2B2B2B, Gunmetal = 0x3A3F44, Mesh = 0xA0A6AD, Bronze = 0xA97142;
        private const uint White = 0xF5F5F0, Black = 0x1A1A1A, Blue = 0x1F4E8C, Green = 0x1E5631,
            Champagne = 0xE8D7A9, IceBlue = 0xBFDDEB, Lcd = 0x9DB39A, Silver = 0xD8D8D8, Salmon = 0xE9B49A,
            Teal = 0x1F7A7A, Cream = 0xEFE6CF, DeepBlue = 0x15315E;
        private const uint Rubber = 0x222222, Leather = 0x6B3E1F, DarkLeather = 0x3B2A1E, Red = 0xB03A2E,
            Silicone = 0x2E86DE, Tan = 0x8C5A3C, NavyStrap = 0x1F2D4A, Olive = 0x5E6B3A;
        private const uint BlackIP = 0x2C2C30, Teak = 0x2A4F7A;
        // Ultra lüks: safir (şeffaf) kasalar ve özel renkler
        private const uint Sapphire = 0xDCE6EE, RedSapphire = 0xC8102E, PurpleSapphire = 0x9B4FD0, CarbonBlack = 0x232528,
            CreamStrap = 0xE4D6B8, WhiteStrap = 0xF2F2F0, RoyalBlue = 0x1E5BD8, Skeleton = 0x4A4E55, Alligator = 0x1C2A4A;
        private const uint BezelBlack = 0x161616, BezelBlue = 0x1F4E9C, BezelRed = 0xB3262E, BezelGreen = 0x1E6B3A;
        private const uint KidYellow = 0xF4B63F, KidPink = 0xE85D8A, Wood = 0x8B5A2B, FanYellow = 0xF5C400,
            Sunflower = 0xF2C230, PlasticRed = 0xD8433A, Bioceramic = 0x6E7378;

        private static readonly string[] TierNames = { "Markasız", "Ekonomik", "Orta Segment", "Premium", "Lüks", "Ultra Lüks" };
        private static readonly uint[] TierColors = { 0x9AA4B2, 0x4CAF7A, 0x4A90E2, 0x9C6ADE, 0xE8B830, 0xF0466E };

        private static readonly string[] ConditionNames = { "Hasarlı", "Yıpranmış", "İyi", "Çok İyi", "Sıfır" };
        private static readonly double[] ConditionMultipliers = { 0.35, 0.6, 0.8, 0.92, 1.0 };

        /// <summary>Müşterilerin satmaya getirdiği saatlerin durum dağılımı.</summary>
        public static readonly int[] SellerConditionWeights = { 8, 22, 38, 24, 8 };

        private static WatchModel M(string id, string brand, string name, WatchTier tier, long price, WatchStyle style)
        {
            return new WatchModel(id, brand, name, tier, price, style);
        }

        private static WatchStyle S(uint caseColor, uint dial, uint strap, string features = "", uint bezel = 0, uint bezel2 = 0,
            CaseShape shape = CaseShape.Round)
        {
            return new WatchStyle(caseColor, dial, strap, shape, false, features, bezel, bezel2);
        }

        private static WatchStyle Digital(uint caseColor, uint strap, string features = "")
        {
            return new WatchStyle(caseColor, Lcd, strap, CaseShape.Square, true, features);
        }

        public static readonly IReadOnlyList<WatchModel> Models = new List<WatchModel>
        {
            // Özellik kelimeleri çizimde saatin karakterini belirler (bkz. Tools/ArtGen/watch-art.js):
            //  kasa: cushion, porthole, ventura (sivri ucu saat 3e bakan üçgen), ears, oversize, integrated · çerçeve: fluted, coinedge, bezelnums, bezel24, tachy,
            //  scallop, dodeca, claws, grip, sliderule, thin · kadran: sunburst, stripes, teak, waves, checker, waffle, snow,
            //  guilloche, compass, rail, tachyflange, pointerdate · indeks: subdots, dots, arabic, field, alpinist, romans,
            //  bigidx, arrowidx, baton, double12, cream, goldidx · akrep: mercedes, sword, skelsword, dauphine, cathedral,
            //  breguet, arrow, pencil · komplikasyon: date, date6, daydate, cyclops, dayarc, daymonth, smallsec, powerres,
            //  moon, sunmoon, subs2, chrono2, panda, mrdaddy, mega · kurma kolu: guards, crown4, twocrown, leftcrown,
            //  bigcrown, valve, screwpush · kayış: jubilee, president, halfmoon, nato, checkerstrap

            // ---------------- Markasız ----------------
            M("t0_dijital", "", "Dijital Spor Saat", WatchTier.Markasiz, 250, Digital(BlackPlastic, Rubber)),
            M("t0_klasik", "", "Klasik Kol Saati", WatchTier.Markasiz, 350, S(Steel, White, Leather, "arabic,pencil")),
            M("t0_silikon", "", "Renkli Silikon Saat", WatchTier.Markasiz, 200, S(Silicone, White, Silicone, "dots")),
            M("t0_hasir", "", "Hasır Kordon Saat", WatchTier.Markasiz, 450, S(Mesh, Black, Mesh, "thin,baton")),
            M("t0_altin", "", "Altın Görünümlü Saat", WatchTier.Markasiz, 600, S(Gold, Champagne, Gold, "romans")),
            M("t0_cocuk", "", "Çocuk Saati", WatchTier.Markasiz, 150, S(KidYellow, White, KidPink, "rubber,arabic,pencil")),
            M("t0_taraftar", "", "Taraftar Saati", WatchTier.Markasiz, 300, S(Steel, FanYellow, NavyStrap, "rubber,bigidx,sword")),
            M("t0_askeri", "", "Askeri Tarz Saat", WatchTier.Markasiz, 400, S(Gunmetal, Black, Olive, "field,nato,arabic,sword")),
            M("t0_bileklik", "", "Akıllı Bileklik", WatchTier.Markasiz, 450, Digital(BlackPlastic, Rubber, "band")),
            M("t0_kadin", "", "Gül Altın Kadın Saati", WatchTier.Markasiz, 500, S(RoseGold, White, RoseGold, "thin,bracelet,baton")),
            M("t0_krono", "", "Krono Görünümlü Saat", WatchTier.Markasiz, 550, S(Steel, Black, Leather, "chrono,leather,tachy,baton")),
            M("t0_ahsap", "", "Ahşap Kasa Saat", WatchTier.Markasiz, 650, S(Wood, Cream, Tan, "leather,thin,baton")),

            // ---------------- Ekonomik ----------------
            M("t1_kasi_f91", "Kasi", "F-91 Klasik", WatchTier.Ekonomik, 750, Digital(BlackPlastic, Rubber, "f91")),
            M("t1_kasi_minimal", "Kasi", "Minimal Analog", WatchTier.Ekonomik, 800, S(BlackPlastic, Black, Rubber, "rubber,baton,pencil")),
            M("t1_kasi_retro", "Kasi", "Retro Altın", WatchTier.Ekonomik, 900, Digital(Gold, Gold, "vintage,bracelet")),
            M("t1_kasi_gumus", "Kasi", "Gümüş Retro", WatchTier.Ekonomik, 950, Digital(Steel, Steel, "vintage,bracelet")),
            M("t1_svoc_gent", "Svoç", "Gent Kırmızı", WatchTier.Ekonomik, 1_300, S(PlasticRed, White, PlasticRed, "rubber,baton")),
            M("t1_sekio_asker", "Sekio", "Beşli Asker", WatchTier.Ekonomik, 2_300, S(BlackIP, Black, Olive, "field,daydate,nato,arabic,sword")),
            M("t1_kasi_hesap", "Kasi", "Hesap Makineli", WatchTier.Ekonomik, 1_000, Digital(BlackPlastic, Rubber, "calc")),
            M("t1_kasi_gdarbe", "Kasi", "G-Darbe", WatchTier.Ekonomik, 1_100, Digital(BlackPlastic, Red, "gshock")),
            M("t1_kasi_dalgic", "Kasi", "Dalgıç", WatchTier.Ekonomik, 1_500,
                S(Steel, Black, Rubber, "diver,date,bezelnums,bigidx,arrow", BezelBlack)),
            M("t1_kasi_edifis", "Kasi", "Edifis Krono", WatchTier.Ekonomik, 2_400, S(Steel, Black, Steel, "chrono,bracelet,tachy,baton")),
            M("t1_people_ekoisik", "People", "Eko Işık", WatchTier.Ekonomik, 2_200, S(Steel, Black, Tan, "date,leather,field,sword")),
            M("t1_people_pilot", "People", "Radyo Pilot", WatchTier.Ekonomik, 3_300, S(Gunmetal, Black, Leather, "pilot,date,sliderule,sword")),
            M("t1_sekio_besli", "Sekio", "Beşli Spor", WatchTier.Ekonomik, 2_900,
                S(Steel, Blue, Steel, "daydate,bracelet,bezelnums,sword,crown4", BezelBlack)),
            M("t1_lorien_bambi", "Lorien", "Bambi Klasik", WatchTier.Ekonomik, 2_700,
                S(Gold, Cream, DarkLeather, "leather,romans,dauphine,thin,dome")),
            M("t1_lorien_kamakura", "Lorien", "Kamakura Dalgıç", WatchTier.Ekonomik, 3_400,
                S(Steel, Green, Steel, "diver,date,bracelet,bezelnums,sword,sunburst", BezelGreen)),
            M("t1_lorien_gunesay", "Lorien", "Güneş Ay", WatchTier.Ekonomik, 3_800, S(RoseGold, White, Tan, "leather,sunmoon,subs2,dauphine,thin")),
            M("t1_timeks_haftasonu", "Timeks", "Hafta Sonu", WatchTier.Ekonomik, 1_600, S(Steel, Cream, Olive, "field,nato,pencil")),
            M("t1_timeks_marlin", "Timeks", "Marlin Kurmalı", WatchTier.Ekonomik, 3_200,
                S(Steel, Silver, Leather, "leather,arabic,pencil,thin,dome,sunburst")),
            M("t1_timeks_q", "Timeks", "Q Pepsi", WatchTier.Ekonomik, 2_800,
                S(Steel, Blue, Steel, "daydate,bracelet,integrated,bezelnums,baton", BezelBlue, BezelRed)),
            M("t1_dizel_megasef", "Dizel", "Mega Şef Krono", WatchTier.Ekonomik, 3_600,
                S(BlackIP, Black, Rubber, "chrono,mega,oversize,redaccents,baton")),
            M("t1_dizel_babacan", "Dizel", "Babacan 4 Bölge", WatchTier.Ekonomik, 3_700,
                S(Gunmetal, Black, Gunmetal, "mrdaddy,oversize,bracelet,twocrown")),
            M("t1_dizel_kalkan", "Dizel", "Kalkan Krono", WatchTier.Ekonomik, 3_400,
                S(Gold, Black, Rubber, "chrono,grip,oversize,goldidx,baton")),

            // ---------------- Orta Segment ----------------
            M("t2_svoc_aygorevi", "Svoç", "Ay Görevi Krono", WatchTier.OrtaSegment, 6_500,
                S(Bioceramic, Black, BlackPlastic, "chrono,rubber,tachy,baton")),
            M("t2_people_guclu", "People", "Güçlü Renkli", WatchTier.OrtaSegment, 6_800,
                S(Steel, Sunflower, Steel, "date,cyclops,bracelet,integrated,sunburst,baton")),
            M("t2_hamilten_haki", "Hamilten", "Haki Saha Kurmalı", WatchTier.OrtaSegment, 8_800,
                S(Steel, Black, Olive, "field,nato,arabic,sword")),
            M("t2_lorien_yildiz", "Lorien", "Yıldız Güç Rezervi", WatchTier.OrtaSegment, 10_000,
                S(Steel, Champagne, Leather, "leather,date,powerres,dauphine,sunburst")),
            M("t2_hamilten_caz", "Hamilten", "Caz Ustası", WatchTier.OrtaSegment, 10_800,
                S(Steel, Silver, DarkLeather, "date,leather,sunburst,baton,dauphine")),
            M("t2_hamilten_ventura", "Hamilten", "Ventura Elektrik", WatchTier.OrtaSegment, 11_500,
                S(Steel, Black, Rubber, "ventura,rubber,skelsword,redsec")),
            M("t2_hamilten_murf", "Hamilten", "Murf Yıldızlararası", WatchTier.OrtaSegment, 12_000,
                S(Steel, Black, Leather, "leather,arabic,cathedral,cream")),
            M("t2_sekio_samuray", "Sekio", "Samuray Dalgıç", WatchTier.OrtaSegment, 12_500,
                S(Steel, Blue, Steel, "diver,date,bracelet,bezelnums,waffle,arrowidx,sword", BezelBlue)),
            M("t2_sekio_hizolcer", "Sekio", "Hız Ölçer Panda", WatchTier.OrtaSegment, 14_000,
                S(Steel, White, Steel, "chrono,bracelet,tachy,panda,baton", BezelBlack)),
            M("t2_people_promaster", "People", "Pro Dalgıç", WatchTier.OrtaSegment, 6_200,
                S(Steel, Black, Rubber, "diver,date,bezelnums,dots,sword,crown4", BezelBlack)),
            M("t2_sekio_kaplumbaga", "Sekio", "Kaplumbağa Dalgıç", WatchTier.OrtaSegment, 7_500,
                S(Steel, Black, Rubber, "diver,daydate,cushion,crown4,bezelnums,dots,sword", BezelBlue, BezelRed)),
            M("t2_sekio_kokteyl", "Sekio", "Kokteyl Otomatik", WatchTier.OrtaSegment, 9_000,
                S(Steel, IceBlue, Leather, "date,leather,sunburst,dauphine,thin")),
            M("t2_sekio_dagci", "Sekio", "Dağcı", WatchTier.OrtaSegment, 11_000,
                S(Steel, Green, Tan, "date,leather,alpinist,compass,cathedral,twocrown,goldhands,sunburst")),
            M("t2_kissot_lokle", "Kissot", "Lökle Otomatik", WatchTier.OrtaSegment, 7_800,
                S(Steel, White, DarkLeather, "date,leather,romans,guilloche,dauphine")),
            M("t2_kissot_prx", "Kissot", "PRX Çelik", WatchTier.OrtaSegment, 8_500,
                S(Steel, Blue, Steel, "date,bracelet,integrated,waffle,baton")),
            M("t2_kissot_denizyildizi", "Kissot", "Deniz Yıldızı Dalgıç", WatchTier.OrtaSegment, 9_500,
                S(Steel, Blue, Rubber, "diver,date,bezelnums,sunburst,bigidx,sword", BezelBlue)),
            M("t2_kissot_centilmen", "Kissot", "Centilmen", WatchTier.OrtaSegment, 10_500,
                S(Steel, Silver, Steel, "date,bracelet,sunburst,baton,double12")),
            M("t2_mango_buyukkron", "Mango", "Büyük Kron Pilot", WatchTier.OrtaSegment, 15_000,
                S(Bronze, Black, Tan, "pilot,leather,arabic,bigcrown,coinedge,pointerdate,cream")),
            M("t2_mango_dalgic65", "Mango", "Dalgıç 65", WatchTier.OrtaSegment, 17_000,
                S(Steel, Black, Leather, "diver,leather,bezelnums,cream,bigidx,dome,sword", BezelBlack)),
            M("t2_mango_akuis", "Mango", "Akuis Dalgıç", WatchTier.OrtaSegment, 19_000,
                S(Steel, Blue, Steel, "diver,date,bracelet,bezelnums,bigidx,sword,integrated", BezelBlue)),
            M("t2_versene_medusa", "Versene", "Medusa Altın", WatchTier.OrtaSegment, 12_000, S(Gold, Black, DarkLeather, "leather,lion,greek")),
            M("t2_versene_saray", "Versene", "Saray Klasik", WatchTier.OrtaSegment, 13_500, S(Gold, White, Gold, "date,bracelet,lion")),
            M("t2_versene_grek", "Versene", "Grek Desen", WatchTier.OrtaSegment, 14_500, S(Steel, Black, Steel, "bracelet,lion,greek")),
            M("t2_versene_krono", "Versene", "V-Krono", WatchTier.OrtaSegment, 16_500, S(RoseGold, Black, Rubber, "chrono,lion")),

            // ---------------- Premium ----------------
            M("t3_tagg_formul", "Tagg", "Formül Yarış", WatchTier.Premium, 36_000,
                S(Steel, Black, Rubber, "chrono,bezelnums,sword,redsec", BezelBlack)),
            M("t3_shortines_hidro", "Shortines", "Hidro Fetih Dalgıç", WatchTier.Premium, 40_000,
                S(Steel, Blue, Steel, "diver,date,bracelet,bezelnums,guards,bigidx,sword,sunburst", BezelBlue)),
            M("t3_shortines_ruh", "Shortines", "Ruh Pilot", WatchTier.Premium, 46_000,
                S(Steel, Black, Leather, "pilot,date,leather,rail,sword,cream")),
            M("t3_sekio_kar", "Sekio", "Kar Kadranı", WatchTier.Premium, 48_000,
                S(Titanium, White, Titanium, "date,bracelet,snow,dauphine,bluesec,powerres,double12")),
            M("t3_tagg_suyarisci", "Tagg", "Su Yarışçısı Dalgıç", WatchTier.Premium, 50_000,
                S(Steel, Blue, Steel, "diver,date,bracelet,dodeca,stripes,bezelnums,baton", BezelBlue)),
            M("t3_shortines_fetih", "Shortines", "Fetih Klasik", WatchTier.Premium, 52_000,
                S(Steel, Black, Steel, "date,bracelet,sunburst,baton,double12")),
            M("t3_tagg_karera", "Tagg", "Karera Krono", WatchTier.Premium, 68_000,
                S(Steel, Black, Leather, "chrono,leather,tachyflange,panda,baton,redsec")),
            M("t3_shortines_ayfazi", "Shortines", "Usta Ay Fazı", WatchTier.Premium, 72_000,
                S(Steel, Silver, DarkLeather, "moon,leather,arabicblue,bluehands,dauphine,daymonth,guilloche")),
            M("t3_psi_sutoprak", "Psi", "Su Toprak", WatchTier.Premium, 85_000,
                S(Steel, Teak, Steel, "date6,bracelet,teak,arrowidx,sword")),
            M("t3_psi_denizusta", "Psi", "Deniz Ustası Dalgıç", WatchTier.Premium, 92_000,
                S(Steel, DeepBlue, Steel, "diver,date6,bracelet,waves,scallop,skelsword,valve,bezelnums,dots", BezelBlue)),
            M("t3_tagg_monako", "Tagg", "Monako Kare Krono", WatchTier.Premium, 95_000,
                S(Steel, Blue, Leather, "chrono,chrono2,leather,leftcrown,baton,redsec,sunburst", 0, 0, CaseShape.Square)),
            M("t3_psi_hizusta", "Psi", "Hız Ustası Krono", WatchTier.Premium, 105_000,
                S(Steel, Black, Steel, "chrono,bracelet,tachy,baton", BezelBlack)),
            M("t3_psi_takimyildiz", "Psi", "Takımyıldız", WatchTier.Premium, 120_000,
                S(Gold, Champagne, Gold, "date,halfmoon,claws,bezelroman,star,goldidx,dauphine,sunburst")),
            M("t3_kartal_kare", "Cartir", "Kare Klasik", WatchTier.Premium, 110_000,
                S(Gold, Cream, DarkLeather, "leather,tank,roman,cabochon", 0, 0, CaseShape.Square)),
            M("t3_kartal_balon", "Cartir", "Mavi Balon", WatchTier.Premium, 115_000, S(Steel, White, Steel, "bracelet,roman,cabochon,guard")),

            // ---------------- Lüks ----------------
            M("t4_roler_tarihci", "Roler", "Tarihçi", WatchTier.Luks, 380_000,
                S(Steel, Blue, Steel, "date,cyclops,jubilee,fluted,baton,sunburst")),
            M("t4_roler_denizalti", "Roler", "Denizaltı Dalgıç", WatchTier.Luks, 480_000,
                S(Steel, Black, Steel, "diver,cyclops,bracelet,bezelnums,mercedes,subdots,guards", BezelBlack)),
            M("t4_roler_gmt", "Roler", "Seyyah GMT", WatchTier.Luks, 650_000,
                S(Steel, Black, Steel, "gmt,cyclops,jubilee,bezel24,mercedes,subdots,guards", BezelRed, BezelBlue)),
            M("t4_roler_kozmograf", "Roler", "Kozmograf Krono", WatchTier.Luks, 950_000,
                S(Steel, White, Steel, "chrono,bracelet,tachy,panda,screwpush,baton", BezelBlack)),
            M("t4_roler_gunluk", "Roler", "Günlük Tarih", WatchTier.Luks, 1_250_000,
                S(Gold, Champagne, Gold, "date,cyclops,president,fluted,dayarc,baton,sunburst")),
            M("t4_kartal_aziz", "Cartir", "Aziz Kare", WatchTier.Luks, 420_000,
                S(Steel, White, Steel, "bracelet,screws,roman,cabochon", 0, 0, CaseShape.Square)),
            M("t4_kartal_panter", "Cartir", "Panter Altın", WatchTier.Luks, 900_000,
                S(Gold, Cream, Gold, "bracelet,roman,cabochon", 0, 0, CaseShape.Square)),
            M("t4_ad_mese", "Ad", "Kraliyet Meşe", WatchTier.Luks, 1_400_000,
                S(Steel, Blue, Steel, "date,bracelet,octagon,grid", 0, 0, CaseShape.Square)),
            M("t4_ad_acikdeniz", "Ad", "Açık Deniz Krono", WatchTier.Luks, 1_900_000,
                S(Steel, Black, Rubber, "chrono,octagon,grid", 0, 0, CaseShape.Square)),
            M("t4_ad_altinmese", "Ad", "Altın Meşe", WatchTier.Luks, 4_200_000,
                S(Gold, Champagne, Gold, "date,bracelet,octagon,grid", 0, 0, CaseShape.Square)),
            M("t4_ad_iskelet", "Ad", "İskelet Tourbillon", WatchTier.Luks, 7_000_000,
                S(Titanium, Gunmetal, Titanium, "tourbillon,bracelet,octagon,skeleton", 0, 0, CaseShape.Square)),
            M("t4_petek_kalatrava", "Petek", "Kalatrava Klasik", WatchTier.Luks, 1_500_000,
                S(Gold, White, DarkLeather, "leather,thin,smallsec,dauphine,goldidx")),
            M("t4_petek_gezgin", "Petek", "Su Gezgini", WatchTier.Luks, 2_400_000,
                S(Steel, Black, Rubber, "date,porthole,checker,checkerstrap,arabic,baton")),
            M("t4_petek_kabuk", "Petek", "Deniz Kabuğu", WatchTier.Luks, 3_800_000,
                S(Steel, Blue, Steel, "date,bracelet,stripes,porthole,ears,integrated,baton")),
            M("t4_petek_ayfazi", "Petek", "Büyük Ay Fazı", WatchTier.Luks, 5_500_000,
                S(Platinum, Blue, NavyStrap, "moon,leather,daymonth,dauphine,thin,sunburst")),
            M("t4_petek_tourbillon", "Petek", "Büyük Komplikasyon", WatchTier.Luks, 9_500_000,
                S(RoseGold, Salmon, Leather, "tourbillon,moon,leather,guilloche,breguet,romans,thin")),

            // ---------------- Ultra Lüks ----------------
            // Tek parça "sanat eseri" saatler: sadece Nişantaşı'nda, en üst güvenlikle (Sv.3) satılır.
            M("t5_yakup_kumarhane", "Yakup&Ko", "Kumarhane Rulet", WatchTier.UltraLuks, 14_000_000,
                S(RoseGold, Black, Black, "roulette,kite,redhands,leftlever,leather,thin")),
            M("t5_hublo_morsafir", "Hublo", "Büyük Patlama Mor Safir", WatchTier.UltraLuks, 15_000_000,
                S(PurpleSapphire, Skeleton, PurpleSapphire, "sapphire,skeleton,tourbillon,hscrews,integrated,bracelet,colorhands")),
            M("t5_sekio_kodo", "Sekio", "Büyük Kodo Tourbillon", WatchTier.UltraLuks, 16_000_000,
                S(Platinum, Skeleton, CreamStrap, "skeleton,tourbillon,constantforce,leather,spotted,dauphine")),
            M("t5_tagg_plazma", "Tagg", "Karera Plazma", WatchTier.UltraLuks, 18_000_000,
                S(CarbonBlack, 0x5A5C62, CarbonBlack, "chrono,chrono2,tourbillon,baguettebezel,gemcase,sparkle,gemidx,bracelet,gemcrown,baton")),
            M("t5_roler_gokkusagi", "Roler", "Kozmograf Gökkuşağı", WatchTier.UltraLuks, 20_000_000,
                S(Steel, Black, Steel, "chrono,bracelet,rainbow,gemlugs,rainbowidx,meteorite,screwpush,baton")),
            M("t5_yakup_supermotor", "Yakup&Ko", "Süper Motor V16", WatchTier.UltraLuks, 22_000_000,
                S(CarbonBlack, Skeleton, RoyalBlue, "hypercar,engine,skeleton,tourbillon,rubber", 0, 0, CaseShape.Square)),
            M("t5_luiviton_tambur", "Lui Viton", "Tambur Safir Tourbillon", WatchTier.UltraLuks, 25_000_000,
                S(Sapphire, Skeleton, WhiteStrap, "sapphire,skeleton,tourbillon,goldbridges,bezelscrews,leather,dauphine")),
            M("t5_yakup_opera", "Yakup&Ko", "Baba Opera", WatchTier.UltraLuks, 30_000_000,
                S(RoseGold, Skeleton, Alligator, "opera,skeleton,tourbillon,leather,goldbridges")),
            M("t5_purnel_kacis", "Purnel", "Kaçış Kırmızı Safir", WatchTier.UltraLuks, 40_000_000,
                S(RedSapphire, Skeleton, WhiteStrap, "sapphire,skeleton,doubletourbillon,rubber,colorhands,oversize")),
            M("t5_yeger_tersyuz", "Yeger", "Ters Yüz Hibris", WatchTier.UltraLuks, 60_000_000,
                S(Steel, Silver, Alligator, "reverso,skeleton,tourbillon,daymonth,bluehands,leather,guilloche,dauphine", 0, 0, CaseShape.Square)),
        };

        /// <summary>Eski sürümlerdeki modellerin yeni karşılıkları (kayıttaki saatler kaybolmasın).</summary>
        private static readonly Dictionary<string, string> LegacyIds = new Dictionary<string, string>
        {
            { "t1_tiktak_spor", "t1_kasi_gdarbe" }, { "t1_tiktak_klasik", "t1_people_ekoisik" },
            { "t1_zamanix_dijital", "t1_kasi_retro" }, { "t1_zamanix_krono", "t1_kasi_edifis" },
            { "t1_akrep_zarif", "t1_lorien_bambi" }, { "t1_akrep_celik", "t1_sekio_besli" },
            { "t2_kadran_otomatik", "t2_kissot_lokle" }, { "t2_kadran_dalgic", "t2_sekio_kaplumbaga" },
            { "t2_meridyen_klasik", "t2_kissot_centilmen" }, { "t2_meridyen_krono", "t2_sekio_dagci" },
            { "t2_vega_pilot", "t2_mango_buyukkron" }, { "t2_vega_titanyum", "t2_mango_akuis" },
            { "t3_monteva_okyanus", "t3_psi_denizusta" }, { "t3_monteva_hiz", "t3_psi_hizusta" },
            { "t3_valtore_yaris", "t3_tagg_karera" }, { "t3_valtore_miras", "t3_shortines_ayfazi" },
            { "t3_lunaris_gmt", "t3_tagg_monako" }, { "t3_lunaris_tarih", "t3_psi_takimyildiz" },
            { "t4_regalis_kraliyet", "t4_roler_tarihci" }, { "t4_regalis_altin", "t4_roler_gunluk" },
            { "t4_imperia_ayfazi", "t4_petek_kalatrava" }, { "t4_imperia_tourbillon", "t4_petek_gezgin" },
            { "t4_aurelius_platin", "t4_roler_kozmograf" }, { "t4_aurelius_elmas", "t4_petek_kabuk" },
            // Kısa süre katalogda kalıp çıkarılan modeller
            { "t1_kasi_dunya", "t1_kasi_f91" }, { "t1_timeks_demiradam", "t1_kasi_f91" },
            { "t1_velington_klasik", "t1_lorien_bambi" }, { "t1_skagin_hasir", "t1_timeks_marlin" },
            { "t1_fosil_minimal", "t1_people_ekoisik" }, { "t1_fosil_grent", "t1_kasi_edifis" }, { "t1_maykil_pist", "t1_kasi_retro" },
            { "t2_sekio_007", "t2_sekio_kaplumbaga" }, { "t2_bulava_aypilot", "t2_svoc_aygorevi" },
        };

        /// <summary>Eski bir model kimliğini günceline çevirir (değişmediyse aynısı).</summary>
        public static string UpgradeId(string id)
        {
            string current;
            return id != null && LegacyIds.TryGetValue(id, out current) ? current : id;
        }

        private static readonly Dictionary<string, WatchModel> ById = new Dictionary<string, WatchModel>();
        private static readonly List<WatchModel>[] ByTier = new List<WatchModel>[TierCount];
        private static readonly long[] TypicalPrices = new long[TierCount];

        static Catalog()
        {
            for (int t = 0; t < TierCount; t++) ByTier[t] = new List<WatchModel>();
            foreach (var model in Models)
            {
                if (ById.ContainsKey(model.Id))
                    throw new InvalidOperationException("Katalogda aynı kimlik iki kez kullanılmış: " + model.Id);
                ById.Add(model.Id, model);
                ByTier[(int)model.Tier].Add(model);
            }
            for (int t = 0; t < TierCount; t++)
            {
                long sum = 0;
                foreach (var m in ByTier[t]) sum += m.BasePrice;
                TypicalPrices[t] = ByTier[t].Count > 0 ? sum / ByTier[t].Count : 0;
            }
        }

        /// <summary>Kimliğe göre model; bulunamazsa null.</summary>
        public static WatchModel Get(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            WatchModel model;
            if (ById.TryGetValue(id, out model)) return model;
            // Atölyede / fabrikada yapılan saat: parçaları kimliğinde yazılı
            return Crafting.IsCustom(id) ? Crafting.ModelOf(id) : null;
        }

        public static IReadOnlyList<WatchModel> ModelsOfTier(WatchTier tier)
        {
            return ByTier[ClampTier((int)tier)];
        }

        /// <summary>Bir sınıftaki saatlerin ortalama sıfır fiyatı (müşteri bütçesi hesabında kullanılır).</summary>
        public static long TypicalPrice(WatchTier tier)
        {
            return TypicalPrices[ClampTier((int)tier)];
        }

        public static string TierName(WatchTier tier)
        {
            return TierNames[ClampTier((int)tier)];
        }

        public static uint TierColor(WatchTier tier)
        {
            return TierColors[ClampTier((int)tier)];
        }

        public static string ConditionName(WatchCondition condition)
        {
            return ConditionNames[ClampCondition((int)condition)];
        }

        public static double ConditionMultiplier(WatchCondition condition)
        {
            return ConditionMultipliers[ClampCondition((int)condition)];
        }

        /// <summary>Bir saatin (model + durum) güncel piyasa değeri.</summary>
        public static long MarketValue(WatchModel model, WatchCondition condition)
        {
            return Money.RoundNice(model.BasePrice * ConditionMultiplier(condition));
        }

        /// <summary>Kusurları (kir, çizik, eski kayış, arıza) da hesaba katılmış piyasa değeri.</summary>
        public static long MarketValue(WatchModel model, WatchCondition condition, int defects)
        {
            if (defects == 0) return MarketValue(model, condition);
            return Money.RoundNice(model.BasePrice * ConditionMultiplier(condition) * Margins.Defects(Repairs.ValueMultiplier(defects), model));
        }

        public static int ClampTier(int tier)
        {
            return tier < 0 ? 0 : tier >= TierCount ? TierCount - 1 : tier;
        }

        private static int ClampCondition(int condition)
        {
            return condition < 0 ? 0 : condition >= ConditionNames.Length ? ConditionNames.Length - 1 : condition;
        }
    }
}
