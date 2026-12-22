using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Müşteri isimleri ve konuşma satırları. Yeni replik eklemek için listelere satır eklemen yeterli.
    /// {0} = fiyat ("1.250 TL"), {1} = saat adı. Türkçe ekler "TL" okunuşuna göre yazıldı: TL'ye, TL'den.
    /// </summary>
    public static class Dialogue
    {
        private static readonly string[] MaleNames =
        {
            "Ahmet", "Mehmet", "Mustafa", "Ali", "Hüseyin", "Hasan", "İbrahim", "Murat", "Emre", "Burak",
            "Kemal", "Cem", "Okan", "Serkan", "Yusuf", "Hakan", "Orhan", "Tolga", "Caner", "Kaan",
            "Selim", "Barış", "Onur", "Volkan", "Erkan",
            "Sinan", "Tarık", "Levent", "Koray", "Cihan", "Uğur", "Fatih", "Ömer", "Osman", "Ramazan",
            "Halil", "Kadir", "Bülent", "Tuncay", "Erdem", "Gökhan", "İlker", "Alper", "Serdar", "Taner",
            "Engin", "Ufuk", "Oğuz", "Umut", "Harun", "Metin", "Suat", "Cengiz", "Turgut", "Zafer",
            "Ertan", "Özgür", "Yavuz", "Çetin", "Rüstem", "Bora", "Tayfun", "Şahin", "Adem", "İsmail",
            "Recep", "Soner", "Melih", "Çağrı", "Vedat",
        };

        private static readonly string[] FemaleNames =
        {
            "Ayşe", "Fatma", "Zeynep", "Elif", "Emine", "Merve", "Esra", "Selin", "Derya", "Gül",
            "Ebru", "Pınar", "Tuğba", "Sibel", "Nur", "Deniz", "Aslı", "Burcu", "Canan", "Melis",
            "Seda", "Nazlı", "Gizem", "Özlem", "Hande",
            "Yasemin", "Filiz", "Aylin", "Banu", "Çiğdem", "Demet", "Eda", "Figen", "Gamze", "Hülya",
            "Işıl", "Jale", "Kübra", "Leyla", "Meltem", "Nilgün", "Oya", "Pelin", "Rana", "Sevgi",
            "Şule", "Tülay", "Ümran", "Vildan", "Yeliz", "Zehra", "Bahar", "Cansu", "Dilek", "Esin",
            "Funda", "Gonca", "Hatice", "İlknur", "Kevser", "Lale", "Meryem", "Nihan", "Özge", "Tülin",
            "Reyhan", "Songül", "Tuba", "Ülkü", "Arzu",
        };

        // ---- Satıcı müşteri (sen alıyorsun) ----
        private static readonly string[] SellerOpening =
        {
            "Bu saati satmak istiyorum. {0} olursa veririm.",
            "Dedemden kaldı ama nakit lazım. {0} istiyorum.",
            "Hediye gelmişti, pek kullanmadım. {0} diyorum.",
            "Acil paraya ihtiyacım var, {0}'ye bırakırım.",
            "Yenisini alacağım, bunu elden çıkarıyorum. {0} uygun mu?",
            "Çekmecede duruyordu. {0}'ye anlaşalım mı?",
            "Taktığım yok, boşuna duruyor. {0} versen yeter.",
            "Komşu 'buraya götür' dedi. {0} diyorum.",
            "Kendi saatim ama artık telefona bakıyorum. {0} olur mu?",
            "Biraz nakit lazım, bu saat de gitsin. {0}.",
            "Bunu bir bakın derim, {0}'ye bırakırım.",
        };

        private static readonly string[] SellerCounter =
        {
            "Olmaz, o fiyata vermem. {0} diyelim.",
            "Biraz daha yukarı çıkın. {0} olursa anlaşırız.",
            "Hadi biraz ineyim: {0}.",
            "Bu saat daha fazlasını eder. {0}'ye ancak bırakırım.",
            "Kayışı bile o kadar etmez! Peki, {0}.",
            "Aynısını internette görün bakın kaça... Neyse, {0} olsun.",
            "Siz de haklısınız, ben de. {0}'de buluşalım.",
            "Bir daha düşündüm, {0} veririm ama daha aşağısı zor.",
            "Peki, sizin için {0}.",
            "Biraz yaklaşalım: {0} nasıl?",
            "Tamam tamam, {0} diyorum, son olsun.",
            "Bu saat çok temiz ama. {0}.",
        };

        private static readonly string[] SellerInsulted =
        {
            "Dalga mı geçiyorsunuz? Hurdacıya mı geldim? {0}!",
            "Ayıp oluyor ama! Bu fiyata çakmak bile alınmaz. {0} diyorum.",
            "Bir daha böyle bir rakam duyarsam çıkıp giderim. {0}.",
        };

        private static readonly string[] SellerHalfway =
        {
            "Hmm, yaklaştık. Ortası olsun: {0}, tamam mı?",
            "Neredeyse... {0} derseniz el sıkışırız.",
            "O fiyatı da ben düşünürüm ama {0} daha iyi olur.",
        };

        private static readonly string[] SellerFloor =
        {
            "Daha aşağı inemem, {0} son fiyat.",
            "{0}'den aşağısı olmaz, kusura bakmayın.",
        };

        private static readonly string[] SellerDeal =
        {
            "Anlaştık, hayırlı olsun!",
            "Tamamdır, güle güle satın.",
            "Elinize sağlık, iyi günler!",
            "Tamam, el sıkıştık!",
            "Hayırlı işler, iyi satışlar!",
        };

        private static readonly string[] SellerLeaves =
        {
            "Bu fiyata asla! Başka dükkana götürürüm.",
            "Vaktimi harcıyorsunuz. İyi günler.",
            "Siz bu işi bilmiyorsunuz galiba. Hoşça kalın.",
            "Bu fiyata elimde kalsın daha iyi.",
        };

        private static readonly string[] SellerRejected =
        {
            "Peki, başka kapıya bakarım.",
            "Anladım, belki başka zaman.",
        };

        private static readonly string[] FakeCaught =
        {
            "Ee... şey... ben de bilmiyordum, bana da öyle sattılar! Ben kaçar.",
            "Tamam tamam, bağırma! Gidiyorum zaten.",
            "Anlaşıldı, bu dükkânda iş yok. Hoşça kal!",
        };

        private static readonly string[] FalseAccused =
        {
            "Ne?! Babamdan kalma orijinal saat bu! Bir daha gelmem buraya.",
            "Sahte mi? Faturası evde duruyor! Ayıp ettin.",
            "Bu saatin kutusu, belgesi var. Hakaret ediyorsun!",
        };

        private static readonly string[] BuyerSpotsFake =
        {
            "Dur bir dakika... Bu {1} sahte! Kadranına, makinesine bak. Beni mi kandıracaktın?",
            "Ben bu işten anlarım: bu {1} çakma. Böyle dükkân mı olur!",
            "Seri numarasını sorgulattım, bu {1} taklit çıktı. Herkese anlatacağım!",
        };

        // ---- Alıcı müşteri (sen satıyorsun) ----
        private static readonly string[] BuyerFullPrice =
        {
            "Şu {1} çok hoşuma gitti. Etiketteki {0}'yi veriyorum!",
            "{1} tam aradığım gibi. {0}, tamamdır, alıyorum.",
        };

        private static readonly string[] BuyerOpening =
        {
            "{1} güzelmiş. {0} verirsem olur mu?",
            "Şu {1} için {0} veririm, ne dersiniz?",
            "Bütçem biraz kısıtlı. {1} için {0} olur mu?",
            "Şu {1} gözüme takıldı. {0}'ye verir misiniz?",
            "Vitrindeki {1} ne kadar şık! {0} olur mu?",
            "{1} için {0} dersem kızar mısınız?",
            "Uzun zamandır böyle bir saat arıyordum. {1}, {0}?",
            "Şu {1} bileğime yakışır gibi. {0} versem?",
        };

        private static readonly string[] BuyerCounter =
        {
            "Biraz pahalı geldi. {0} verebilirim.",
            "{0} diyeyim, biraz daha zorlarım.",
            "Peki, biraz çıkayım: {0}.",
            "Gelin {0}'de anlaşalım.",
            "Karşıdaki dükkanda daha ucuzunu gördüm. {0} olur mu?",
            "Eşime ne diyeceğim sonra... Neyse, {0}.",
            "Kutusu bile yok ama! {0} veririm.",
            "Hadi biraz daha yaklaşayım: {0}.",
            "Cüzdanı zorluyorum ama {0}.",
            "Bir çay ısmarlayın, ben de {0} diyeyim.",
            "{0} olsun, hemen ödeyeyim.",
        };

        private static readonly string[] BuyerInsulted =
        {
            "O fiyata saat değil, araba alırım! {0}.",
            "Şaka yapıyorsunuz herhalde. {0} veririm, o kadar.",
            "Beni turist mi sandınız? {0}.",
        };

        private static readonly string[] BuyerHalfway =
        {
            "Yaklaştık! Ortası olsun: {0}, ne dersiniz?",
            "Bir hatır için {0} yapalım, hemen alayım.",
            "O fiyat da olur ama {0} derseniz kalbimi kazanırsınız.",
        };

        private static readonly string[] BuyerCeiling =
        {
            "Bütçem bu kadar: {0}.",
            "Gerçekten {0}'den fazlasını veremem.",
        };

        private static readonly string[] BuyerDeal =
        {
            "Harika, hemen takıyorum!",
            "Anlaştık, hayırlı olsun!",
            "Çok sevindim, teşekkürler!",
            "Güle güle kullanayım inşallah!",
            "Tam istediğim gibi, sağ olun!",
        };

        private static readonly string[] BuyerLeaves =
        {
            "Çok pahalı, bir de başka yere bakayım.",
            "Bu fiyata almam, kusura bakmayın.",
            "Pazarlıktan yoruldum, iyi günler.",
            "Bütçemi aştı, kusura bakmayın.",
            "Bir düşüneyim, belki sonra uğrarım.",
        };

        private static readonly string[] BuyerRejected =
        {
            "Satmak istemiyorsanız, peki...",
            "Hmm, anladım. Başka zaman.",
        };

        private static readonly string[] BuyerNoMatch =
        {
            "Aradığım tarzda bir saat yok maalesef.",
            "Bütçeme uygun bir şey göremedim.",
            "Vitrine baktım ama içime sinen olmadı.",
        };

        private static readonly string[] BuyerEmptyShop =
        {
            "Vitrin bomboş! Sonra uğrarım.",
            "Hiç saat yok mu? Peki...",
        };

        // ---------------------------------------------------------------

        /// <summary>Konuşma türüne göre genel cümle havuzu (tipe ve hikâyeye özgü cümleler yoksa bunlar söylenir).</summary>
        internal static IReadOnlyList<string> Lines(LineKind kind)
        {
            switch (kind)
            {
                case LineKind.SellerOpening: return SellerOpening;
                case LineKind.SellerCounter: return SellerCounter;
                case LineKind.SellerInsulted: return SellerInsulted;
                case LineKind.SellerHalfway: return SellerHalfway;
                case LineKind.SellerFloor: return SellerFloor;
                case LineKind.SellerDeal: return SellerDeal;
                case LineKind.SellerLeaves: return SellerLeaves;
                case LineKind.SellerRejected: return SellerRejected;
                case LineKind.BuyerFullPrice: return BuyerFullPrice;
                case LineKind.BuyerOpening: return BuyerOpening;
                case LineKind.BuyerCounter: return BuyerCounter;
                case LineKind.BuyerInsulted: return BuyerInsulted;
                case LineKind.BuyerHalfway: return BuyerHalfway;
                case LineKind.BuyerCeiling: return BuyerCeiling;
                case LineKind.BuyerDeal: return BuyerDeal;
                case LineKind.BuyerLeaves: return BuyerLeaves;
                case LineKind.BuyerRejected: return BuyerRejected;
                case LineKind.BuyerNoMatch: return BuyerNoMatch;
                default: return null;
            }
        }

        /// <summary>Sıradan müşterilerin isim listesi.</summary>
        internal static IReadOnlyList<string> Names(bool female) => female ? FemaleNames : MaleNames;

        public static string RandomName(Rng rng, bool female)
        {
            return rng.Pick(female ? FemaleNames : MaleNames);
        }

        /// <summary>Semtin hitap tarzına göre isim: "Ahmet Abi", "Ayşe Hanım"...</summary>
        public static string Address(string name, bool female, AddressStyle style)
        {
            switch (style)
            {
                case AddressStyle.Samimi: return name + (female ? " Abla" : " Abi");
                case AddressStyle.Kibar: return name + (female ? " Hanım" : " Bey");
                default: return name;
            }
        }

        public static string SellerOpeningLine(Rng rng, long price) => Say(rng, SellerOpening, price);
        public static string SellerCounterLine(Rng rng, long price) => Say(rng, SellerCounter, price);
        public static string SellerFloorLine(Rng rng, long price) => Say(rng, SellerFloor, price);
        public static string SellerInsultedLine(Rng rng, long price) => Say(rng, SellerInsulted, price);
        public static string SellerHalfwayLine(Rng rng, long price) => Say(rng, SellerHalfway, price);
        public static string BuyerInsultedLine(Rng rng, long price) => Say(rng, BuyerInsulted, price);
        public static string BuyerHalfwayLine(Rng rng, long price) => Say(rng, BuyerHalfway, price);
        public static string SellerDealLine(Rng rng) => rng.Pick(SellerDeal);
        public static string SellerLeavesLine(Rng rng) => rng.Pick(SellerLeaves);
        public static string SellerRejectedLine(Rng rng) => rng.Pick(SellerRejected);

        public static string BuyerFullPriceLine(Rng rng, long price, string watch) => Say(rng, BuyerFullPrice, price, watch);
        public static string BuyerOpeningLine(Rng rng, long price, string watch) => Say(rng, BuyerOpening, price, watch);
        public static string BuyerCounterLine(Rng rng, long price) => Say(rng, BuyerCounter, price);
        public static string BuyerCeilingLine(Rng rng, long price) => Say(rng, BuyerCeiling, price);
        public static string BuyerDealLine(Rng rng) => rng.Pick(BuyerDeal);
        public static string BuyerLeavesLine(Rng rng) => rng.Pick(BuyerLeaves);
        public static string BuyerRejectedLine(Rng rng) => rng.Pick(BuyerRejected);
        public static string FakeCaughtLine(Rng rng) => rng.Pick(FakeCaught);
        public static string FalseAccusedLine(Rng rng, WatchItem watch) => Voice.PickFitting(rng, FalseAccused, t => FullSet.LineFits(t, watch));
        public static string BuyerSpotsFakeLine(Rng rng, string watch) => Say(rng, BuyerSpotsFake, 0, watch);
        // ---- Hediye, deneme, yankesici ----
        private static readonly string[] GiftOpening =
        {
            "Hediye için bakıyorum. ",
            "Eşime hediye alacağım. ",
            "Özel bir gün için hediye arıyorum. ",
        };

        private static readonly string[] GiftWrapped =
        {
            "Ay ne güzel paketlediniz! Kurdeleye bayıldım.",
            "Harika olmuş, hediye kutusuyla bir başka!",
            "Çok şık! Bunu açınca çok sevinecek.",
        };

        private static readonly string[] TriedOn =
        {
            "Çok yakıştı! Peki, {0} olur mu?",
            "Tam bileğime göre. Hâlâ {0} diyorum ama.",
            "Bayıldım! {0} verebilirim.",
        };

        private static readonly string[] HonestTakenBack =
        {
            "Tabii, buyurun... Ben sadece bakıyordum. {0} olur mu?",
            "Peki peki, alın. Yine de {0} veririm.",
        };

        private static readonly string[] ThiefFoiled =
        {
            "Aa, telefonum çaldı! Ben sonra gelirim...",
            "Tch... Boş ver, vazgeçtim.",
            "Neyse, ben bir dolaşayım dönerim!",
        };

        private static readonly string[] ThiefRuns =
        {
            "Hoşça kal ustam!",
            "Görüşürüz enayi!",
            "...",
        };

        public static string GiftOpeningLine(Rng rng) => rng.Pick(GiftOpening);
        public static string GiftWrappedLine(Rng rng) => rng.Pick(GiftWrapped);
        public static string TriedOnLine(Rng rng, long price) => Say(rng, TriedOn, price);
        public static string HonestTakenBackLine(Rng rng, long price) => Say(rng, HonestTakenBack, price);
        public static string ThiefFoiledLine(Rng rng) => rng.Pick(ThiefFoiled);
        public static string ThiefRunsLine(Rng rng) => rng.Pick(ThiefRuns);

        public static string BuyerNoMatchLine(Rng rng, bool shopEmpty) => rng.Pick(shopEmpty ? BuyerEmptyShop : BuyerNoMatch);

        private static string Say(Rng rng, IReadOnlyList<string> lines, long price, string watch = "")
        {
            return string.Format(rng.Pick(lines), Money.Format(price), watch);
        }
    }
}
