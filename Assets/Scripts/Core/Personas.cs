using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>Müşterinin tipi: konuşması, bütçesi, sabrı, zevki ve görünüşü buna göre değişir.</summary>
    public enum Persona
    {
        Siradan = 0,
        Ogrenci = 1,
        Emekli = 2,
        IsInsani = 3,
        Sanatci = 4,
        Sporcu = 5,
        Turist = 6,
        Esnaf = 7,
        Teyze = 8,
        Rockci = 9,
        Doktor = 10,
        Merakli = 11,
        Yazilimci = 12,
    }

    /// <summary>Konuşma satırının türü: kim (satıcı/alıcı) ve pazarlığın hangi anı.</summary>
    public enum LineKind
    {
        SellerOpening = 0,
        SellerCounter = 1,
        SellerInsulted = 2,
        SellerHalfway = 3,
        SellerFloor = 4,
        SellerDeal = 5,
        SellerLeaves = 6,
        SellerRejected = 7,
        BuyerFullPrice = 8,
        BuyerOpening = 9,
        BuyerCounter = 10,
        BuyerInsulted = 11,
        BuyerHalfway = 12,
        BuyerCeiling = 13,
        BuyerDeal = 14,
        BuyerLeaves = 15,
        BuyerRejected = 16,
        BuyerNoMatch = 17,
        /// <summary>Senaryolu alıcı tam aradığı saati buldu (ör. kırdığı saatin aynısı).</summary>
        StoryExact = 18,
    }

    /// <summary>Bir müşteri tipinin özellikleri ve ağzı.</summary>
    public sealed class PersonaInfo
    {
        public readonly Persona Id;
        /// <summary>Görünen meslek/tanım (tohuma göre biri seçilir). Sıradan müşteride boş.</summary>
        public readonly string[] Titles;
        public readonly int MinTier, MaxTier;
        /// <summary>0: herkes, 1: sadece kadın, 2: sadece erkek.</summary>
        public readonly int Gender;
        public readonly int Weight;

        // Alıcıyken
        public readonly double Budget;      // bütçe çarpanı
        public readonly double Willingness; // fazladan ödeme isteği (+/-)
        public readonly double Haggle;      // pazarlık etme şansı kayması
        public readonly int Patience;
        public readonly double Pitch;       // kararsızken ikna olma kolaylığı (+/-)
        public readonly WatchCategory[] Likes;
        public readonly WatchCategory[] Dislikes;

        // Satıcıyken
        public readonly double Ask, Floor;  // istediği fiyat ve alt sınır çarpanı
        public readonly int SellerPatience;

        /// <summary>Cümle başında arada bir söylediği laf ("Evladım, ", "Kanka, ").</summary>
        public readonly string[] Tics;

        internal readonly Dictionary<LineKind, string[]> Lines = new Dictionary<LineKind, string[]>();

        public PersonaInfo(Persona id, string[] titles, int minTier, int maxTier, int gender, int weight,
            double budget, double willingness, double haggle, int patience, double pitch,
            WatchCategory[] likes, WatchCategory[] dislikes, double ask, double floor, int sellerPatience, string[] tics)
        {
            Id = id;
            Titles = titles;
            MinTier = minTier;
            MaxTier = maxTier;
            Gender = gender;
            Weight = weight;
            Budget = budget;
            Willingness = willingness;
            Haggle = haggle;
            Patience = patience;
            Pitch = pitch;
            Likes = likes ?? new WatchCategory[0];
            Dislikes = dislikes ?? new WatchCategory[0];
            Ask = ask;
            Floor = floor;
            SellerPatience = sellerPatience;
            Tics = tics ?? new string[0];
        }

        internal PersonaInfo Say(LineKind kind, params string[] lines)
        {
            Lines[kind] = lines;
            return this;
        }

        public IReadOnlyList<string> LinesFor(LineKind kind)
        {
            string[] lines;
            return Lines.TryGetValue(kind, out lines) ? lines : null;
        }

        public bool LikesModel(WatchModel model)
        {
            foreach (var c in Likes)
                if (Trends.Matches(model, c)) return true;
            return false;
        }

        public bool DislikesModel(WatchModel model)
        {
            foreach (var c in Dislikes)
                if (Trends.Matches(model, c)) return true;
            return false;
        }
    }

    /// <summary>
    /// Müşteri tipleri: öğrenci, emekli, iş insanı, turist, esnaf, teyze, saat meraklısı... Her birinin kendine özgü
    /// cümleleri, bütçesi, sabrı ve saat zevki var. Tip, müşterinin görünüş tohumundan çıkar: geri gelen tanıdık
    /// müşteri aynı tipte kalır.
    /// </summary>
    public static class Personas
    {
        private static readonly WatchCategory[] None = new WatchCategory[0];

        private static WatchCategory[] C(params WatchCategory[] c) => c;

        public static readonly IReadOnlyList<PersonaInfo> All = Build();

        public static PersonaInfo Get(Persona p)
        {
            int i = (int)p;
            return i >= 0 && i < All.Count ? All[i] : All[0];
        }

        // ---- İsimler ----
        private static readonly string[] OldMale = { "Hüsnü", "Rıza", "Nuri", "Cemal", "Şükrü", "Necati", "Hilmi", "Sabri", "Muammer", "Rasim", "Kadri", "Ferit",
            "Hayri", "Niyazi", "Rüştü", "Şevket", "Hikmet", "Nazmi", "Fikret", "Sıtkı", "Mümtaz", "Zeki", "Faruk", "Lütfi", "Remzi", "Avni", "Münir", "Cevdet", "İhsan" };
        private static readonly string[] OldFemale = { "Nermin", "Saadet", "Hayriye", "Gülsüm", "Nebahat", "Fikriye", "Müzeyyen", "Semiha", "Nazmiye", "Saniye", "Şükran", "Mualla",
            "Melahat", "Handan", "Türkan", "Suzan", "Bedia", "Leman", "Necla", "Mediha", "Güzin", "Muazzez", "Perihan", "Neriman", "Belkıs", "Fahriye", "Sabiha", "Zekiye", "Aliye" };
        private static readonly string[] YoungMale = { "Arda", "Efe", "Berk", "Mert", "Kerem", "Ege", "Alp", "Can", "Doruk", "Batu", "Kuzey", "Emir",
            "Deniz", "Atakan", "Yiğit", "Sarp", "Rüzgar", "Toprak", "Eren", "Berkay", "Tuna", "Ozan", "Utku", "Çınar", "Kayra", "Oğulcan", "Barkın", "Poyraz", "Görkem" };
        private static readonly string[] YoungFemale = { "Ece", "İrem", "Defne", "Duru", "Ela", "Nehir", "Ceren", "Beren", "Asya", "Lara", "Su", "Eylül",
            "Lina", "Derin", "Yağmur", "Melisa", "İdil", "Naz", "Simay", "Buse", "Ada", "Selen", "Mina", "Damla", "Ezgi", "Aleyna", "Tuana", "Irmak", "Ilgın" };
        private static readonly string[] ForeignMale = { "John", "Hans", "Marco", "Pierre", "Kenji", "Lars", "Diego", "Ivan", "Tom", "Luca", "Oliver", "Mateo",
            "Erik", "Pablo", "Sven", "Antonio", "Jan", "Hiroshi", "Liam", "Nikolai", "Andre", "Felix", "Giorgos" };
        private static readonly string[] ForeignFemale = { "Emma", "Sofia", "Yuki", "Anna", "Claire", "Ingrid", "Maria", "Olga", "Chloe", "Greta", "Lucia", "Hanna",
            "Elena", "Freya", "Mei", "Giulia", "Astrid", "Camille", "Nora", "Irina", "Alice", "Sakura", "Eleni" };

        /// <summary>İsim sırasında bir güne ayrılan yer (bir günde gelebilecek müşteriden fazla).</summary>
        public const int NamesPerDay = 24;

        /// <summary>
        /// Tipe göre isim: emekliler eski, öğrenciler yeni isimler taşır, turistlerin ismi yabancıdır. turn: müşterinin
        /// bütün oyundaki sırası; aynı listeden isimler ancak liste bitince tekrar eder (sırası oyunun tohumuna göre karışık).
        /// </summary>
        public static string NameFor(Persona p, bool female, int seed, int turn)
        {
            var pool = NamePool(p, female);
            int n = pool.Count;
            // Karışım listeye bağlı, tipe değil: emekli ile teyze aynı listeyi aynı sırayla gezer, isimleri çakışmaz.
            uint h = Hash(seed, StableHash(pool[0]) % 1000 + 501);
            int step = 1 + (int)(h % (uint)(n - 1));
            while (Gcd(step, n) != 1) step = step % (n - 1) + 1;
            return pool[(int)(((h >> 8) + (long)Math.Max(0, turn) * step) % n)];
        }

        private static int StableHash(string text)
        {
            int h = 17;
            foreach (char c in text) h = (h * 31 + c) & 0xFFFFF;
            return h;
        }

        private static int Gcd(int a, int b) => b == 0 ? a : Gcd(b, a % b);

        internal static IReadOnlyList<string> NamePool(Persona p, bool female)
        {
            switch (p)
            {
                case Persona.Emekli:
                case Persona.Teyze: return female ? OldFemale : OldMale;
                case Persona.Ogrenci:
                case Persona.Yazilimci: return female ? YoungFemale : YoungMale;
                case Persona.Turist: return female ? ForeignFemale : ForeignMale;
                default: return Dialogue.Names(female);
            }
        }

        /// <summary>Hitap: emekliye mahallede "Amca/Teyze", turiste ve öğrenciye sadece ismi.</summary>
        public static string Address(Persona p, string name, bool female, AddressStyle style)
        {
            if (p == Persona.Turist) return name;
            if ((p == Persona.Emekli || p == Persona.Teyze) && style != AddressStyle.Kibar)
                return name + (female ? " Teyze" : " Amca");
            if (p == Persona.Ogrenci && style == AddressStyle.Samimi) return name;
            return Dialogue.Address(name, female, style);
        }

        /// <summary>Görünen tanım: "Emekli öğretmen", "Üniversite öğrencisi"... Sıradan müşteride boş.</summary>
        public static string TitleFor(Persona p, int look, bool female)
        {
            var info = Get(p);
            if (info.Titles == null || info.Titles.Length == 0) return "";
            return info.Titles[(int)(Hash(look, 91) % (uint)info.Titles.Length)];
        }

        /// <summary>
        /// Müşterinin tipi: görünüş tohumundan, cinsiyetinden, saat sınıfından ve semtten çıkar (oyunun rastgele
        /// akışını değiştirmez; aynı tohum her zaman aynı tipi verir).
        /// </summary>
        public static Persona Roll(int look, bool female, int tier, string districtId)
        {
            var weights = new int[All.Count];
            for (int i = 0; i < All.Count; i++)
            {
                var info = All[i];
                int t = Math.Min(tier, (int)WatchTier.Luks); // ultra lüks müşteriler lüks müşterilerin tiplerinden
                if (t < info.MinTier || t > info.MaxTier) continue;
                if (info.Gender == 1 && !female) continue;
                if (info.Gender == 2 && female) continue;
                weights[i] = (int)Math.Round(info.Weight * DistrictFactor(info.Id, districtId));
            }
            var rng = new Rng(((ulong)(uint)look << 20) ^ 0x5EEDCAFEUL ^ (ulong)(tier * 7919));
            rng.NextULong();
            int pick = rng.WeightedIndex(weights);
            return pick < 0 ? Persona.Siradan : (Persona)pick;
        }

        private static double DistrictFactor(Persona p, string district)
        {
            switch (district)
            {
                case "mahalle":
                    switch (p)
                    {
                        case Persona.Esnaf: return 2.2;
                        case Persona.Teyze: return 2.2;
                        case Persona.Emekli: return 1.6;
                        case Persona.Ogrenci: return 1.3;
                        case Persona.Turist: return 0.3;
                        case Persona.IsInsani: return 0.5;
                        case Persona.Doktor: return 0.6;
                    }
                    break;
                case "carsi":
                    switch (p)
                    {
                        case Persona.Turist: return 3.5;
                        case Persona.Esnaf: return 1.5;
                        case Persona.Merakli: return 1.4;
                    }
                    break;
                case "kadikoy":
                    switch (p)
                    {
                        case Persona.Ogrenci: return 1.8;
                        case Persona.Sanatci: return 2.0;
                        case Persona.Rockci: return 2.5;
                        case Persona.Yazilimci: return 1.5;
                    }
                    break;
                case "bagdat":
                    switch (p)
                    {
                        case Persona.Sporcu: return 1.8;
                        case Persona.IsInsani: return 1.5;
                        case Persona.Doktor: return 1.6;
                        case Persona.Teyze: return 0.7;
                    }
                    break;
                case "nisantasi":
                    switch (p)
                    {
                        case Persona.IsInsani: return 2.0;
                        case Persona.Doktor: return 1.5;
                        case Persona.Merakli: return 1.8;
                        case Persona.Sanatci: return 1.2;
                        case Persona.Ogrenci: return 0.3;
                        case Persona.Esnaf: return 0.5;
                    }
                    break;
            }
            return 1.0;
        }

        internal static uint Hash(int a, int b)
        {
            unchecked
            {
                uint h = (uint)a * 0x9E3779B1u ^ (uint)b * 0x85EBCA77u;
                h ^= h >> 15;
                h *= 0x2C1B3C6Du;
                h ^= h >> 12;
                h *= 0x297A2D39u;
                h ^= h >> 15;
                return h;
            }
        }

        // =====================================================================
        //  Tipler ve ağızları
        // =====================================================================

        private static List<PersonaInfo> Build()
        {
            var list = new List<PersonaInfo>();

            list.Add(new PersonaInfo(Persona.Siradan, new string[0], 0, 4, 0, 24,
                1.0, 0, 0, 0, 0, None, None, 1.0, 1.0, 0, new string[0]));

            list.Add(new PersonaInfo(Persona.Ogrenci, new[] { "Üniversite öğrencisi", "Stajyer", "Yüksek lisans öğrencisi", "Lise son sınıf" },
                    0, 2, 0, 9,
                    0.65, -0.04, 0.25, 1, 0.1, C(WatchCategory.Dijital, WatchCategory.CelikBilezik), C(WatchCategory.AltinKasa),
                    0.95, 0.92, 0, new[] { "Hocam, ", "Ya, ", "Şey... ", "Valla " })
                .Say(LineKind.SellerOpening,
                    "Kira ödemem lazım, yurttan da çıktım. Bu saati {0}'ye bırakırım.",
                    "Final haftası, kafede oturacak param bile kalmadı. {0} olur mu?",
                    "Mezuniyette hediye gelmişti ama öğrenciyken saat mi takılır... {0}.")
                .Say(LineKind.SellerCounter,
                    "Öğrenciyim ama saf değilim. {0} diyelim.",
                    "Yemekhane kartımı doldurmam lazım, {0} olsun bari.",
                    "Bu fiyatla bir dönem makarna yerim. {0}?")
                .Say(LineKind.SellerInsulted, "Öğrenciyiz diye bu kadar da değil! {0}.")
                .Say(LineKind.SellerDeal, "Süper! Bu akşam yemek benden, arkadaşlar.", "Oh be, kira çıktı!")
                .Say(LineKind.SellerLeaves, "Bu fiyata ders kitaplarımı satarım daha iyi. Görüşürüz.", "Sahafa giderim ben, iyi günler.")
                .Say(LineKind.BuyerOpening,
                    "Burs yattı! Şu {1} için {0} versem?",
                    "Harçlığımı aylardır biriktiriyorum, {1} gözüme kestirdim. {0} olur mu?",
                    "Staj mülakatına gideceğim, ciddi görünmem lazım. {1}, {0}?")
                .Say(LineKind.BuyerFullPrice, "Annem 'ilk saatin iyi olsun' dedi. {1}, etiketteki {0}, tamam!")
                .Say(LineKind.BuyerCounter,
                    "Öğrenci indirimi yok mu? {0} diyeyim.",
                    "Cebimde tam {0} var, saydım.",
                    "Bu ay yurt parası da var... {0} olsa?")
                .Say(LineKind.BuyerInsulted, "O fiyata ben bir dönem okul okurum! {0}.")
                .Say(LineKind.BuyerDeal, "Yaşasın! Arkadaşlar çok kıskanacak.", "Teşekkürler, ilk ciddi saatim bu!")
                .Say(LineKind.BuyerLeaves, "Bursum yetmedi, dönem sonu gelirim belki.", "Öğrenci bütçesi işte... Hoşça kalın.")
                .Say(LineKind.BuyerNoMatch, "Öğrenci bütçesine uygun bir şey yokmuş, neyse."));

            list.Add(new PersonaInfo(Persona.Emekli, new[] { "Emekli öğretmen", "Emekli memur", "Emekli kaptan", "Emekli makinist", "Emekli postacı" },
                    0, 3, 0, 9,
                    0.9, -0.02, 0.2, 2, 0.05, C(WatchCategory.DeriKayis, WatchCategory.AltinKasa), C(WatchCategory.Dijital),
                    1.0, 1.0, 2, new[] { "Evladım, ", "Bak evladım, ", "Hay maşallah, " })
                .Say(LineKind.SellerOpening,
                    "Otuz yıl bu saatle işe gittim. Artık emekliyim, {0}'ye bırakıyorum.",
                    "Torunuma bisiklet alacağım. Bu saati {0}'ye veririm.",
                    "Emekli maaşı yetmiyor, bilirsin. {0} istiyorum.")
                .Say(LineKind.SellerCounter,
                    "Bizim zamanımızda saat ömürlük alınırdı. {0} olsun.",
                    "Ben bu saati ilk maaşımla almıştım. {0} diyelim.",
                    "Acelem yok, çayımı içerim, {0} derim.")
                .Say(LineKind.SellerInsulted, "Ben bu saati senin yaşındayken aldım! {0}.")
                .Say(LineKind.SellerDeal, "Hayırlı olsun, iyi bak ona.", "Allah bereket versin, güle güle satın.")
                .Say(LineKind.SellerLeaves, "Vefa kalmamış... Ben kalkayım.", "Bu fiyata torunuma hediye ederim daha iyi.")
                .Say(LineKind.BuyerOpening,
                    "Eski saatim durdu, otuz yıl dayandı. Şu {1} için {0} versem?",
                    "Gözlerim iyi görmüyor, rakamları büyük olsun. {1}, {0} olur mu?",
                    "İkramiyeden kenara koymuştum. {1}, {0}?")
                .Say(LineKind.BuyerFullPrice, "Pazarlık yaşımızı geçti. {1}, {0}, al bakalım.")
                .Say(LineKind.BuyerCounter,
                    "Emekliye bir kıyak yap, {0} diyelim.",
                    "Pazarda domates bile pahalandı. {0}.",
                    "Ben saatin de hesabını bilirim, mazotun da. {0}.")
                .Say(LineKind.BuyerInsulted, "Emekli maaşının yarısı eder o! {0} veririm.")
                .Say(LineKind.BuyerDeal, "Tıkır tıkır çalışıyor maşallah. Sağ ol.", "Allah razı olsun, hanıma da gösteririm.")
                .Say(LineKind.BuyerLeaves, "Bu fiyatlar bizi aşar. Hayırlı işler.", "Eskiden bu paraya tarla alınırdı... Hoşça kal.")
                .Say(LineKind.BuyerNoMatch, "Bizim zamanın saatleri gibisi yok buralarda."));

            list.Add(new PersonaInfo(Persona.IsInsani, new[] { "İş insanı", "Avukat", "Banka müdürü", "Plaza çalışanı", "Şirket sahibi" },
                    1, 4, 0, 8,
                    1.35, 0.06, -0.3, -2, -0.05, C(WatchCategory.CelikBilezik, WatchCategory.Kronograf), C(WatchCategory.Dijital),
                    1.05, 1.0, -2, new[] { "Bakın, ", "Açık konuşayım, ", "Kısa keselim: " })
                .Say(LineKind.SellerOpening,
                    "Şirket yeni bir saat hediye etti, bu fazla kaldı. {0}, pazarlık uzamasın.",
                    "Toplantıya yetişmem lazım. {0} diyorum, hızlı bitirelim.",
                    "Portföyümü sadeleştiriyorum. Bu saat için {0} makul.")
                .Say(LineKind.SellerCounter,
                    "Vaktim nakittir. {0} diyelim, kapatalım.",
                    "Karşı teklifinizi not ettim. Benimki {0}.",
                    "Bu rakamı yönetim kuruluna savunamam. {0}.")
                .Say(LineKind.SellerInsulted, "Bu bir pazarlık değil, şaka. {0}.")
                .Say(LineKind.SellerDeal, "Anlaştık. Dekontu asistanıma atarsınız.", "Güzel iş. Kartımı bırakıyorum, yine çalışırız.")
                .Say(LineKind.SellerLeaves, "Bu toplantı verimsiz geçti. İyi günler.", "Zamanım değerli. Hoşça kalın.")
                .Say(LineKind.BuyerOpening,
                    "Yarın yurt dışı toplantım var, bileğim boş olmasın. {1} için {0}.",
                    "Ofiste herkes böyle bir saat takıyor. {1}, {0}?",
                    "Fiyat konuşalım ama hızlı: {1}, {0}.")
                .Say(LineKind.BuyerFullPrice, "Pazarlığa vaktim yok. {1}, {0}, kartı çekin.", "Tamam, {1} olsun. {0}, faturalı lütfen.")
                .Say(LineKind.BuyerCounter,
                    "Son teklifim değil ama yakın: {0}.",
                    "Bunu masraf olarak gösteremem, {0}.",
                    "Kurumsal indirim yapalım: {0}.")
                .Say(LineKind.BuyerInsulted, "Ben borsayı takip ediyorum, bu fiyat şişik. {0}.")
                .Say(LineKind.BuyerDeal, "Mükemmel. Faturayı asistanım alır.", "İyi iş çıkardınız, sizi tavsiye edeceğim.")
                .Say(LineKind.BuyerLeaves, "Toplantıya geç kaldım, iyi günler.", "Bu pazarlık verimsiz. Hoşça kalın.")
                .Say(LineKind.BuyerNoMatch, "Bana uygun bir model yok. Vaktimi aldınız ama neyse."));

            list.Add(new PersonaInfo(Persona.Sanatci, new[] { "Ressam", "Tiyatro oyuncusu", "Fotoğrafçı", "Mimar", "Heykeltıraş" },
                    0, 4, 0, 6,
                    1.0, 0.03, 0, 1, 0.1, C(WatchCategory.DeriKayis, WatchCategory.Pilot), C(WatchCategory.CelikBilezik),
                    1.0, 1.0, 1, new[] { "Ah, ", "Biliyor musunuz, ", "Ne güzel bir ışık var burada... " })
                .Say(LineKind.SellerOpening,
                    "Atölyenin kirası birikti, sanat aç bırakıyor. Bu saati {0}'ye bırakırım.",
                    "Sergiye malzeme lazım. {0} olur mu?",
                    "Bu saat bana ilham vermiyor artık. {0}.")
                .Say(LineKind.SellerCounter,
                    "Sanatın da saatin de fiyatı olmaz... ama {0} olur.",
                    "Bu teklif ruhuma dokunmadı. {0} deyin.",
                    "Biraz daha cömert olun, {0}.")
                .Say(LineKind.SellerInsulted, "Bu teklif bir hakaret tablosu gibi! {0}.")
                .Say(LineKind.SellerDeal, "Saat iyi ellere gitti, ilhamım geri geldi.", "Teşekkürler! Sergiye davetlisiniz.")
                .Say(LineKind.SellerLeaves, "Sanattan anlamayan biriyle pazarlık edemem. Hoşça kalın.", "Enerjiniz bana uymadı, gidiyorum.")
                .Say(LineKind.BuyerOpening,
                    "Şu {1} kadranındaki renk... bir tablo gibi. {0} versem?",
                    "Tuval kadar sade bir şey arıyordum. {1}, {0} olur mu?",
                    "Şu {1} bana bir şeyler anlatıyor. {0}?")
                .Say(LineKind.BuyerFullPrice, "Estetiğe pazarlık yapılmaz. {1}, {0}, alıyorum.")
                .Say(LineKind.BuyerCounter,
                    "Sanatçı bütçesi malum... {0}.",
                    "Bir tablomu satınca daha fazlasını veririm, şimdilik {0}.",
                    "Duyguyla değil, cüzdanla konuşayım: {0}.")
                .Say(LineKind.BuyerInsulted, "Bu fiyata bir sergi açarım! {0}.")
                .Say(LineKind.BuyerDeal, "Muhteşem! Bileğimde bir eser taşıyorum artık.", "İlham geldi bile, teşekkürler!")
                .Say(LineKind.BuyerLeaves, "İçimdeki ses 'alma' diyor. Hoşça kalın.", "Bu fiyat ilhamımı kaçırdı.")
                .Say(LineKind.BuyerNoMatch, "Hiçbiri ruhuma dokunmadı, kusura bakmayın."));

            list.Add(new PersonaInfo(Persona.Sporcu, new[] { "Basketbolcu", "Maratoncu", "Antrenör", "Yüzücü", "Bisikletçi" },
                    0, 3, 0, 6,
                    1.1, 0.02, -0.05, -1, 0, C(WatchCategory.Dijital, WatchCategory.Dalgic, WatchCategory.Kronograf),
                    C(WatchCategory.AltinKasa, WatchCategory.DeriKayis),
                    1.0, 1.0, -1, new[] { "Hadi bakalım, ", "Dostum, ", "Antrenmandan geliyorum, " })
                .Say(LineKind.SellerOpening,
                    "Yeni bir akıllı saat aldım, bu yedek kaldı. {0}?",
                    "Kampa gidiyorum, nakit lazım. {0}'ye bırakırım.",
                    "Maçta kayışı koptu, değiştirmekle uğraşamam. {0}.")
                .Say(LineKind.SellerCounter, "Antrenör gibi pazarlık ediyorsunuz! {0}.", "Son set: {0}.", "Hadi bir tur daha: {0}.")
                .Say(LineKind.SellerDeal, "Gol! Anlaştık.", "Süper, antrenmana yetişirim.")
                .Say(LineKind.SellerLeaves, "Isınma turu bu kadar uzun sürmez. Ben kaçtım.", "Faul bu! İyi günler.")
                .Say(LineKind.BuyerOpening,
                    "Antrenmanda tur saymam lazım. Şu {1} için {0}?",
                    "Maraton hazırlığındayım, sağlam bir şey arıyorum. {1}, {0} olur mu?",
                    "Şu {1} terlemeye dayanır değil mi? {0} versem?")
                .Say(LineKind.BuyerFullPrice, "Pazarlıkla vakit kaybetmem: {1}, {0}, bitti!")
                .Say(LineKind.BuyerCounter, "Hadi bir sprint daha: {0}.", "Kulüp maaşı geç yattı, {0}.", "Takım arkadaşım daha ucuza aldı, {0}.")
                .Say(LineKind.BuyerInsulted, "Bu fiyat düpedüz ofsayt! {0}.")
                .Say(LineKind.BuyerDeal, "Harika, rekor kırarım artık!", "Gol! Soyunma odasında herkes bunu soracak.")
                .Say(LineKind.BuyerLeaves, "Antrenman başlıyor, ben kaçtım.", "Bu fiyatla beni yedek kulübesine oturttunuz. Hoşça kalın.")
                .Say(LineKind.BuyerNoMatch, "Spor yaparken takacağım bir şey yokmuş."));

            list.Add(new PersonaInfo(Persona.Turist, new[] { "Turist" },
                    1, 4, 0, 5,
                    1.2, 0.1, -0.1, 0, 0.15, C(WatchCategory.AltinKasa, WatchCategory.Dalgic), None,
                    0.95, 0.95, -1, new[] { "Merhaba, merhaba! ", "Oh, ", "Wow, " })
                .Say(LineKind.SellerOpening,
                    "Uçak bileti pahalı... Bu saat, {0}, okey?",
                    "Ben yarın gidiyorum. Saat satmak, {0}. Olur?",
                    "Para bitti! İstanbul çok güzel ama pahalı. {0}?")
                .Say(LineKind.SellerCounter, "Hmm... {0}? Okey?", "Hayır hayır, çok az! {0}.", "Arkadaşım dedi, pazarlık yap. {0}!")
                .Say(LineKind.SellerInsulted, "Çok çok az! {0}!")
                .Say(LineKind.SellerDeal, "Teşekkür ederim! İstanbul çok güzel!", "Süper! Şimdi baklava yiyebilirim!")
                .Say(LineKind.SellerLeaves, "No no, olmaz. Görüşürüz!", "Ben başka çarşıya gidiyorum, bye bye!")
                .Say(LineKind.BuyerOpening,
                    "Bu {1}, çok güzel! {0}, okey?",
                    "İstanbul'dan hatıra almak istiyorum. {1}, {0}?",
                    "Rehberimiz dedi burası en iyi dükkân. {1} için {0}?")
                .Say(LineKind.BuyerFullPrice, "{1}! {0}, okey, alıyorum!", "Benim ülkemde daha pahalı! {1}, {0}, tamam!")
                .Say(LineKind.BuyerCounter, "Pazarlık, evet? {0}!", "Rehber dedi ilk fiyat çok. {0}?", "Hmm... {0}, okey?")
                .Say(LineKind.BuyerInsulted, "Turist fiyatı mı bu? {0}!")
                .Say(LineKind.BuyerDeal, "Teşekkür ederim! Çok güzel hatıra!", "Süper! Hemen fotoğrafını paylaşacağım!")
                .Say(LineKind.BuyerLeaves, "Çok pahalı, sorry. Bye bye!", "Rehber bekliyor, gitmem lazım!")
                .Say(LineKind.BuyerNoMatch, "Hmm, istediğim yok. Teşekkürler, bye!"));

            list.Add(new PersonaInfo(Persona.Esnaf, new[] { "Bakkal", "Kasap", "Manav", "Berber", "Kuyumcu çırağı", "Simitçi" },
                    0, 3, 0, 7,
                    0.95, -0.06, 0.35, 2, -0.05, C(WatchCategory.CelikBilezik, WatchCategory.AltinKasa), C(WatchCategory.Pilot),
                    1.05, 1.04, 2, new[] { "Komşu, ", "Bak usta, ", "Hayırlı işler, " })
                .Say(LineKind.SellerOpening,
                    "Dükkâna yeni raf lazım. Bu saati {0}'ye bırakıyorum.",
                    "Siftah benden olsun: {0}, hayırlısıyla.",
                    "Kasada açık var, bu saat {0}'ye gider.")
                .Say(LineKind.SellerCounter, "Esnaf esnafı kazıklamaz, {0} diyelim.", "Ben de ticaret yapıyorum, {0}.", "Ne sen yan ne ben, {0}.")
                .Say(LineKind.SellerInsulted, "Bu fiyatla dükkânı da sat bari! {0}.")
                .Say(LineKind.SellerDeal, "Hayırlı işler, bereketli olsun!", "Al bakalım, siftah senden.")
                .Say(LineKind.SellerLeaves, "Esnaflık bunu gerektirmez. Kolay gelsin.", "Bu işten ekmek çıkmaz. Hayırlı işler.")
                .Say(LineKind.BuyerOpening,
                    "Şu {1} kaça? {0} versem ayıp olmaz.",
                    "Vitrine bakarken gözüme takıldı. {1}, {0}?",
                    "Esnaf indirimi var mı? {1} için {0}.")
                .Say(LineKind.BuyerFullPrice, "Esnaf sözü: {1}, {0}, hayırlı olsun!")
                .Say(LineKind.BuyerCounter, "Hadi, {0}, elini çabuk tut.", "Kasadan çıkan para bu, {0}.", "Ben de esnafım, {0} doğru fiyat.")
                .Say(LineKind.BuyerInsulted, "Bu fiyat benim günlük cirom! {0}.")
                .Say(LineKind.BuyerDeal, "Hayırlı olsun, bereketli olsun!", "Sağ ol, akşam çaya gel.")
                .Say(LineKind.BuyerLeaves, "Bu fiyata benim dükkânda müşteri kaçar. Kolay gelsin.", "Pahalı satıyorsun. Hayırlı işler.")
                .Say(LineKind.BuyerNoMatch, "Bana göre bir şey yokmuş, kolay gelsin."));

            list.Add(new PersonaInfo(Persona.Teyze, new[] { "Mahallenin teyzesi", "Emekli hemşire", "Ev hanımı", "Terzi" },
                    0, 3, 1, 6,
                    0.9, -0.03, 0.3, 2, 0.05, C(WatchCategory.AltinKasa, WatchCategory.DeriKayis), C(WatchCategory.Dijital, WatchCategory.Dalgic),
                    1.0, 0.97, 2, new[] { "Yavrum, ", "Kuzum, ", "Ay, ", "Maşallah, " })
                .Say(LineKind.SellerOpening,
                    "Rahmetli eşimin saatiydi. Çekmecede dursun istemem, {0}.",
                    "Kızımın çeyizine katkı olsun. {0}'ye alır mısın?",
                    "Bu saat beni çok yoruyor, kurmayı unutuyorum. {0}.")
                .Say(LineKind.SellerCounter, "Teyzene bunu yapma. {0}.", "Ben bu saati özenle sakladım. {0} olsun.", "Sen de amma pazarlıkçıymışsın! {0}.")
                .Say(LineKind.SellerInsulted, "Teyzeni mi kandırıyorsun? {0}!")
                .Say(LineKind.SellerDeal, "Hayırlı olsun, Allah bereket versin.", "Al bakalım, iyi bak ona, emanet.")
                .Say(LineKind.SellerLeaves, "Beni yordun. Ben gideyim.", "Annen duysa ne der? Hoşça kal.")
                .Say(LineKind.BuyerOpening,
                    "Oğluma hediye alacağım. Şu {1}, {0} olur mu?",
                    "Ne güzel saatler! {1} için {0} vereyim.",
                    "Şu {1} çok şekermiş. {0}?")
                .Say(LineKind.BuyerFullPrice, "Pazarlık bana göre değil. {1}, {0}, sar paket yap.")
                .Say(LineKind.BuyerCounter, "Teyze indirimi yok mu? {0}.", "Olmaz öyle, {0} diyelim.", "Ben pazarda bile pazarlık ederim! {0}.")
                .Say(LineKind.BuyerInsulted, "Aklını mı kaçırdın? {0}!")
                .Say(LineKind.BuyerDeal, "Maşallah, maşallah! Allah bereket versin.", "Sağ ol, bir gün çaya gel.")
                .Say(LineKind.BuyerLeaves, "Çok pahalı, pazara giderim ben.", "Teyzeni üzdün ama... Hoşça kal.")
                .Say(LineKind.BuyerNoMatch, "Bana göre bir şey yok buralarda."));

            list.Add(new PersonaInfo(Persona.Rockci, new[] { "Gitarist", "Davulcu", "Bas gitarist", "Sokak müzisyeni" },
                    0, 3, 0, 4,
                    0.9, 0, 0.05, 0, 0, C(WatchCategory.CelikBilezik, WatchCategory.Dalgic), C(WatchCategory.AltinKasa),
                    1.0, 1.0, 0, new[] { "Kanka, ", "Hey, ", "Dostum, " })
                .Say(LineKind.SellerOpening,
                    "Yeni amfi alacağım. Bu saati {0}'ye veriyorum.",
                    "Sahnede taktığım saat bu! {0}.",
                    "Grup dağıldı, her şeyi satıyorum. {0}.")
                .Say(LineKind.SellerCounter, "Bu ritim tutmadı. {0}.", "Sesini biraz aç, {0}.", "Bas biraz daha: {0}.")
                .Say(LineKind.SellerDeal, "Rock'n'roll! Anlaştık.", "Süpersin, konsere bekliyorum.")
                .Say(LineKind.SellerLeaves, "Bu fiyat bana göre değil. Rock on!", "Sahneye çıkmam lazım, görüşürüz.")
                .Say(LineKind.BuyerOpening,
                    "Şu {1} sahnede çok iyi durur. {0}?",
                    "Yeni klibimize lazım bu {1}. {0} olur mu?",
                    "Bu {1} çok rock duruyor. {0}?")
                .Say(LineKind.BuyerFullPrice, "{1}, {0}, hiç düşünmüyorum!")
                .Say(LineKind.BuyerCounter, "Konser parası daha yatmadı, {0}.", "{0} yap, sana konser bileti ayarlarım.", "Bir tur daha: {0}.")
                .Say(LineKind.BuyerInsulted, "Bu fiyata gitar alırım! {0}.")
                .Say(LineKind.BuyerDeal, "Efsane! Bu akşam sahnede takarım.", "Rock'n'roll, sağ ol!")
                .Say(LineKind.BuyerLeaves, "Bu fiyat beni detone etti. Görüşürüz.", "Bütçe yetmedi, sonraki konserden sonra gelirim.")
                .Say(LineKind.BuyerNoMatch, "Burada pek rock bir şey yok."));

            list.Add(new PersonaInfo(Persona.Doktor, new[] { "Doktor", "Diş hekimi", "Cerrah", "Eczacı" },
                    2, 4, 0, 5,
                    1.25, 0.04, -0.2, -1, 0, C(WatchCategory.Kronograf, WatchCategory.CelikBilezik), None,
                    1.0, 1.0, -1, new[] { "Nöbetten çıktım, ", "Kısaca: ", "Bakın, " })
                .Say(LineKind.SellerOpening,
                    "Ameliyatta saat takamıyoruz zaten. Bu fazlalık: {0}.",
                    "Muayenehane açıyorum, nakit lazım. {0}.",
                    "Nöbetler arasında kurmayı unutuyorum. {0}'ye bırakırım.")
                .Say(LineKind.SellerCounter, "Teşhisim net: {0}.", "Bu teklif reçeteye uymuyor. {0}.", "Nabzımı yükselttiniz. {0}.")
                .Say(LineKind.SellerDeal, "Geçmiş olsun... yani hayırlı olsun!", "Güzel, nöbete yetişirim.")
                .Say(LineKind.SellerLeaves, "Acil çağrı geldi, gitmem lazım.", "Bu teklif sağlığa zararlı. İyi günler.")
                .Say(LineKind.BuyerOpening,
                    "Nabız sayarken saniye lazım. Şu {1}, {0}?",
                    "Kendime küçük bir ödül. {1} için {0}.",
                    "Hastalar 'saatiniz yok mu doktor bey' diyor. {1}, {0}?")
                .Say(LineKind.BuyerFullPrice, "Pazarlığa hâlim yok. {1}, {0}.")
                .Say(LineKind.BuyerCounter, "Bu fiyatlar tansiyonumu çıkardı. {0}.", "İkinci bir görüş alalım: {0}.", "Dozu biraz azaltalım: {0}.")
                .Say(LineKind.BuyerInsulted, "Bu fiyat kalp krizi geçirtir! {0}.")
                .Say(LineKind.BuyerDeal, "Mükemmel, şifalı olsun... yani hayırlı!", "Teşekkürler, nabızlar artık saniyesi saniyesine.")
                .Say(LineKind.BuyerLeaves, "Acil çağrı geldi, kaçmam lazım.", "Fiyatlar biraz ateşli. Geçmiş olsun.")
                .Say(LineKind.BuyerNoMatch, "Teşhis: aradığım saat burada yok."));

            list.Add(new PersonaInfo(Persona.Merakli, new[] { "Saat meraklısı", "Saat forumu müdavimi", "Antikacı", "Saat bloğu yazarı" },
                    1, 4, 0, 5,
                    1.15, -0.04, 0.1, 1, -0.2, C(WatchCategory.Kronograf, WatchCategory.Pilot, WatchCategory.Dalgic), C(WatchCategory.Dijital),
                    1.05, 1.08, 1, new[] { "Bakın, ", "Şimdi efendim, ", "Kalibresine bakalım... " })
                .Say(LineKind.SellerOpening,
                    "Makinesi orijinal, bakımı yeni. Ben bunu bilirim: {0}.",
                    "Koleksiyonda yer açıyorum. Piyasası belli, {0}.",
                    "Forumda bunun fiyatı konuşuldu: {0}.")
                .Say(LineKind.SellerCounter, "Ben bu işi bilirim, {0}'den aşağısı haksızlık.", "Piyasaya bakın, {0} gayet adil.", "Makinesini açın bakın, {0} eder.")
                .Say(LineKind.SellerInsulted, "Bu, makineye hakaret! {0}.")
                .Say(LineKind.SellerDeal, "İyi bir koleksiyona katkı oldu, tebrikler.", "Gözünüz keskinmiş, hayırlı olsun.")
                .Say(LineKind.SellerLeaves, "Saatten anlamayana saat satmam. İyi günler.", "Forumda yazarım bunu. Hoşça kalın.")
                .Say(LineKind.BuyerOpening,
                    "Şu {1}... makinesi otomatik mi? {0} uygun bence.",
                    "Bunun referans numarasını biliyorum. {1}, {0}.",
                    "Kasasındaki işçiliğe bakın! {1} için {0}?")
                .Say(LineKind.BuyerFullPrice, "Bu fiyata bu {1} kaçmaz. {0}, alıyorum.")
                .Say(LineKind.BuyerCounter, "Piyasa fiyatını biliyorum, {0}.", "İkinci elde bu model {0} civarı döner.", "Kutusu bile ayrı değer ama {0}.")
                .Say(LineKind.BuyerInsulted, "Saat forumu bu fiyatı duysa güler! {0}.")
                .Say(LineKind.BuyerDeal, "Koleksiyonuma harika bir parça!", "Teşekkürler, forumda sizi öveceğim.")
                .Say(LineKind.BuyerLeaves, "Piyasanın çok üstünde. Hoşça kalın.", "Bunu internette daha ucuza bulurum.")
                .Say(LineKind.BuyerNoMatch, "Koleksiyonuma yakışacak bir parça yok, maalesef."));

            list.Add(new PersonaInfo(Persona.Yazilimci, new[] { "Yazılımcı", "Oyun geliştirici", "Girişimci", "Veri bilimci" },
                    1, 4, 0, 6,
                    1.15, 0.03, -0.1, 0, 0.05, C(WatchCategory.Dijital, WatchCategory.Pilot), C(WatchCategory.AltinKasa),
                    1.0, 1.0, 0, new[] { "Şöyle ki, ", "Bir saniye, ", "Teknik olarak, " })
                .Say(LineKind.SellerOpening,
                    "Akıllı saate geçtim, bu artık eski sürüm kaldı. {0}?",
                    "Girişimime yatırım lazım. {0}'ye bırakırım.",
                    "Sunucu faturası geldi... Bu saat {0}.")
                .Say(LineKind.SellerCounter, "Bir iterasyon daha: {0}.", "Biraz optimize edelim: {0}.", "Hatasız fiyat {0}.")
                .Say(LineKind.SellerDeal, "Yayına aldık! Anlaştık.", "Süper, birleştirdik.")
                .Say(LineKind.SellerLeaves, "Bu teklif zaman aşımına uğradı. Görüşürüz.", "404: anlaşma bulunamadı. Hoşça kalın.")
                .Say(LineKind.BuyerOpening,
                    "Ekranlardan sıkıldım, analog bir şey istiyorum. {1}, {0}?",
                    "Toplantılarda telefona bakmayayım diye. {1} için {0}?",
                    "Bunun pil ömrü nasıl? {1}, {0}.")
                .Say(LineKind.BuyerFullPrice, "Fiyat/performans iyi. {1}, {0}, alındı.")
                .Say(LineKind.BuyerCounter, "Bütçeyi yeniden hesapladım: {0}.", "Küçük bir yama daha: {0}.", "Algoritmam {0} diyor.")
                .Say(LineKind.BuyerInsulted, "Bu fiyat taşma hatası verdi! {0}.")
                .Say(LineKind.BuyerDeal, "Mükemmel, canlıya çıktı!", "Süper, ekip kıskanacak.")
                .Say(LineKind.BuyerLeaves, "Bu fiyat bütçeyi patlattı. Hoşça kalın.", "Günlük toplantım var, kaçtım.")
                .Say(LineKind.BuyerNoMatch, "Gereksinimlere uyan bir saat yok, kusura bakmayın."));

            return list;
        }
    }

    /// <summary>
    /// Konuşma seçici: aynı cümle kısa süre içinde tekrar edilmez. Önce senaryonun, sonra müşteri tipinin, sonra genel
    /// havuzun cümlelerine bakar; son kullanılanları atlar. Kaydedilmez (oturum boyunca hatırlar).
    /// </summary>
    public sealed class Voice
    {
        public const int Memory = 60;

        private readonly Queue<string> _queue = new Queue<string>();
        private readonly HashSet<string> _recent = new HashSet<string>();

        /// <summary>Havuzlar öncelik sırasıyla; ilk yeni (yakında söylenmemiş) cümle seçilir.</summary>
        /// <param name="fits">Cümle bu duruma uyuyor mu (uymayanlar atlanır; bkz. FullSet.LineFits).</param>
        public string Pick(Rng rng, IReadOnlyList<string>[] pools, Func<string, bool> fits = null)
        {
            IReadOnlyList<string> first = null;
            foreach (var pool in pools)
            {
                if (pool == null || pool.Count == 0) continue;
                if (first == null) first = pool;
                int start = rng.NextInt(0, pool.Count);
                for (int i = 0; i < pool.Count; i++)
                {
                    string t = pool[(start + i) % pool.Count];
                    if (_recent.Contains(t) || fits != null && !fits(t)) continue;
                    Remember(t);
                    return t;
                }
            }
            if (first == null) return "";
            string any = PickFitting(rng, first, fits);
            Remember(any);
            return any;
        }

        /// <summary>Listeden duruma uyan bir cümle (hiçbiri uymuyorsa herhangi biri).</summary>
        public static string PickFitting(Rng rng, IReadOnlyList<string> pool, Func<string, bool> fits)
        {
            int start = rng.NextInt(0, pool.Count);
            if (fits != null)
                for (int i = 0; i < pool.Count; i++)
                    if (fits(pool[(start + i) % pool.Count])) return pool[(start + i) % pool.Count];
            return pool[start];
        }

        public bool WasRecent(string template) => _recent.Contains(template);

        public void Remember(string template)
        {
            if (_recent.Contains(template)) return;
            _recent.Add(template);
            _queue.Enqueue(template);
            while (_queue.Count > Memory) _recent.Remove(_queue.Dequeue());
        }

        /// <summary>{0} fiyat, {1} saat adı, {2} ek bilgi (ör. kırılan saatin adı).</summary>
        public static string Format(string template, long price, string watch, string extra)
        {
            return string.Format(template, Money.Format(price), watch ?? "", extra ?? "");
        }

        private static readonly HashSet<string> ProperNouns = new HashSet<string>
        {
            "İstanbul", "Kaş", "Kadıköy", "Almanya", "Allah", "Bodrum", "Kapalıçarşı",
        };

        /// <summary>
        /// Tik ("Evladım, ", "Valla ") ile cümleyi birleştirir: tik cümleyi bitirmiyorsa (nokta, ünlem, soru işareti)
        /// ardından gelen cümlenin ilk harfi küçülür.
        /// </summary>
        public static string WithTic(string tic, string line)
        {
            if (string.IsNullOrEmpty(tic) || string.IsNullOrEmpty(line)) return line;
            string end0 = tic.TrimEnd();
            if (end0.EndsWith(".") || end0.EndsWith("!") || end0.EndsWith("?") || end0.EndsWith("…")) return tic + line;
            char c = line[0];
            if (c == '{' || !char.IsUpper(c)) return tic + line;
            int end = 0;
            while (end < line.Length && char.IsLetter(line[end])) end++;
            string word = line.Substring(0, end);
            if (ProperNouns.Contains(word)) return tic + line;
            if (end > 1 && char.IsUpper(line[1])) return tic + line; // kısaltma
            string lower = c == 'I' ? "ı" : c == 'İ' ? "i" : char.ToLowerInvariant(c).ToString();
            return tic + lower + line.Substring(1);
        }
    }
}
