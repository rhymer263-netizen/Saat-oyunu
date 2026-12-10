using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Saatgram fotoğrafının çekildiği yer. Gerçek saat fotoğrafçılığındaki türlerden: bilek çekimi (#bilekkontrol),
    /// manzara, kafe masası, düz serim (flat lay), makro kadran, gece fosforu (lume), kutu açılışı, koleksiyon tepsisi...
    /// Çizimler: Tools/ArtGen/saatgram-art.js; saatin fotoğraftaki yeri: Views/PostPhoto.cs.
    /// </summary>
    public enum PostScene
    {
        Vitrin = 0,       // dükkân vitrininde, kadife stand
        Bilek = 1,        // kazaklı bilek, ahşap masa
        TakimElbise = 2,  // takım elbise kolu ve gömlek manşeti
        Direksiyon = 3,   // arabada, el direksiyonda
        Zirve = 4,        // dağ zirvesinde, mont kolu
        Dalis = 5,        // su altında, dalış elbisesi
        Bogaz = 6,        // Boğaz'da gün batımı, taş korkuluk
        Kumsal = 7,       // kumsalda havlu üstünde
        CaySimit = 8,     // çay bardağı ve simit
        KahveGazete = 9,  // Türk kahvesi ve gazete
        DuzSerim = 10,    // düz serim: cüzdan, gözlük, dolma kalem
        Makro = 11,       // makro: kadranın yakın çekimi
        Fosfor = 12,      // karanlıkta parlayan akrepler
        KutuAcilisi = 13, // kutusundan çıkış
        Tepsi = 14,       // koleksiyon tepsisi, birkaç saat yan yana
        Yagmur = 15,      // yağmurlu pencere önü
        Tezgah = 16,      // saatçi tezgâhı: lup, cımbız, parçalar
    }

    public static class PostScenes
    {
        public const int Count = 17;
        public const int DailyChoices = 4;   // oyuncuya her gün sunulan sahne sayısı (bilek her zaman var)
        public const int TrayMinWatches = 3; // tepsi için vitrinde en az bu kadar saat

        public static readonly string[] Ids =
        {
            "vitrin", "bilek", "takim", "direksiyon", "zirve", "dalis", "bogaz", "kumsal", "cay", "kahve", "serim",
            "makro", "fosfor", "kutu", "tepsi", "yagmur", "tezgah",
        };

        private static readonly string[] Names =
        {
            "Vitrinde", "Bilek çekimi", "Takım elbiseyle", "Direksiyonda", "Zirvede", "Dalışta", "Boğaz'da gün batımı",
            "Kumsalda", "Çay ve simit", "Kahve ve gazete", "Düz serim", "Makro kadran", "Gece fosforu", "Kutu açılışı",
            "Koleksiyon tepsisi", "Yağmurlu pencere", "Saatçi tezgâhı",
        };

        private static readonly string[] Tags =
        {
            "#vitrin", "#bilekkontrol", "#şıklık", "#yoldayız", "#zirve", "#dalgıçsaat", "#boğaz", "#tatil", "#çaykeyfi",
            "#kahvemolası", "#düzserim", "#makro", "#fosfor", "#kutuaçılışı", "#koleksiyon", "#yağmur", "#restorasyon",
        };

        private static readonly string[] Icons =
        {
            "shop", "watch", "crown", "flag", "sun", "sun", "camera", "sun", "chat", "doc", "sparkle", "search", "moon",
            "gift", "museum", "rain", "wrench",
        };

        public static string Id(PostScene s) => Ids[Clamp(s)];
        public static string Name(PostScene s) => Names[Clamp(s)];
        public static string Tag(PostScene s) => Tags[Clamp(s)];
        public static string Icon(PostScene s) => Icons[Clamp(s)];
        public static bool IsValid(int s) => s >= 0 && s < Count;
        private static int Clamp(PostScene s) => Math.Max(0, Math.Min(Count - 1, (int)s));

        /// <summary>Saat bilekte mi (fotoğrafta kolun üstünde)?</summary>
        public static bool OnWrist(PostScene s) =>
            s == PostScene.Bilek || s == PostScene.TakimElbise || s == PostScene.Direksiyon || s == PostScene.Zirve || s == PostScene.Dalis;

        /// <summary>
        /// Saatle sahnenin uyumu: 2 çok yakışır (daha çok beğeni), 1 olur, 0 pek uymaz (az beğeni).
        /// Dalgıç saat denizde, pilot saat zirvede, kronograf arabada, deri kayışlı ve altın saat takım elbiseyle parlar.
        /// </summary>
        public static int Fit(PostScene s, WatchModel m, int defects = 0, bool hasBox = false)
        {
            bool diver = Trends.Matches(m, WatchCategory.Dalgic), chrono = Trends.Matches(m, WatchCategory.Kronograf);
            bool pilot = Trends.Matches(m, WatchCategory.Pilot), gold = Trends.Matches(m, WatchCategory.AltinKasa);
            bool digital = Trends.Matches(m, WatchCategory.Dijital), leather = Trends.Matches(m, WatchCategory.DeriKayis);
            bool bracelet = Trends.Matches(m, WatchCategory.CelikBilezik);
            int tier = (int)m.Tier;
            switch (s)
            {
                case PostScene.Dalis: return diver ? 2 : digital ? 1 : 0;
                case PostScene.Kumsal: return diver ? 2 : (digital || bracelet || gold) ? 1 : 0;
                case PostScene.Zirve: return pilot || digital ? 2 : leather && !diver ? 0 : 1;
                case PostScene.Direksiyon: return chrono ? 2 : 1;
                case PostScene.TakimElbise: return leather || gold ? 2 : digital ? 0 : 1;
                case PostScene.KutuAcilisi: return hasBox ? 2 : 0;
                case PostScene.Tezgah: return defects != 0 ? 2 : 1;
                case PostScene.Makro: return defects != 0 ? 0 : tier >= 2 ? 2 : 1;
                case PostScene.Fosfor: return diver || pilot ? 2 : digital ? 0 : 1;
                case PostScene.Bogaz: return gold || leather ? 2 : 1;
                case PostScene.CaySimit: return tier <= 1 ? 2 : 1;
                case PostScene.KahveGazete: return leather ? 2 : 1;
                case PostScene.DuzSerim: return bracelet ? 2 : 1;
                case PostScene.Yagmur: return 1;
                case PostScene.Tepsi: return 2;
                default: return 1;
            }
        }

        /// <summary>Uyumun beğeniye etkisi.</summary>
        public static double FitFactor(int fit) => fit >= 2 ? 1.35 : fit <= 0 ? 0.75 : 1.0;

        public static string FitText(int fit) => fit >= 2 ? "Çok yakışır! +%35 beğeni" : fit <= 0 ? "Pek uymaz: -%25 beğeni" : "Olur";

        /// <summary>
        /// Bugün oyuncuya sunulan sahneler: bilek her zaman; gerisi günden (yağmurluysa yağmurlu pencere, karlıysa zirve
        /// mutlaka çıkar; tepsi yalnız vitrinde en az 3 saat varken).
        /// </summary>
        public static List<PostScene> Daily(int seed, int day, Weather weather, int inventoryCount)
        {
            var rng = Rng.For(seed, day, 61);
            var list = new List<PostScene> { PostScene.Bilek };
            if (weather == Weather.Yagmurlu) list.Add(PostScene.Yagmur);
            if (weather == Weather.Karli) list.Add(PostScene.Zirve);
            var pool = new List<PostScene>();
            for (int i = 0; i < Count; i++)
            {
                var s = (PostScene)i;
                if (list.Contains(s) || s == PostScene.Yagmur) continue;
                if (s == PostScene.Tepsi && inventoryCount < TrayMinWatches) continue;
                pool.Add(s);
            }
            while (list.Count < DailyChoices && pool.Count > 0)
            {
                int k = rng.NextInt(0, pool.Count);
                list.Add(pool[k]);
                pool.RemoveAt(k);
            }
            return list;
        }

        /// <summary>Başkalarının gönderisi için saate yakışan bir sahne (yağmur yalnız yağmurlu günde).</summary>
        public static PostScene ForFeed(Rng rng, WatchModel m, bool rainy)
        {
            var good = new List<PostScene>();
            var ok = new List<PostScene>();
            for (int i = 0; i < Count; i++)
            {
                var s = (PostScene)i;
                if (s == PostScene.KutuAcilisi || s == PostScene.Tezgah) { ok.Add(s); continue; }
                if (s == PostScene.Yagmur && !rainy) continue;
                int fit = Fit(s, m);
                if (fit >= 2) good.Add(s);
                else if (fit == 1) ok.Add(s);
            }
            if (good.Count > 0 && (ok.Count == 0 || rng.Chance(0.6))) return rng.Pick(good);
            return ok.Count > 0 ? rng.Pick(ok) : PostScene.Bilek;
        }

        // ------------------------------------------------------------------
        //  Yazılar
        // ------------------------------------------------------------------

        private static readonly string[][] FeedTexts =
        {
            new[] { "Vitrinde gördüm, aklım kaldı: {0}", "Dükkânın vitrini bugün çok güzel. {0} göz kırpıyor." },
            new[] { "Bugün bileğimde {0}. Sizce nasıl?", "Pazartesi sendromuna karşı {0}.", "Bileğe tam oturdu: {0}" },
            new[] { "Düğün var, {0} şart oldu.", "Toplantı günü: takım elbise ve {0}.", "Gömlek manşetinin altından {0}." },
            new[] { "Sahil yolunda {0} ile.", "Trafikte bile saat keyfi: {0}", "Kronograf ve direksiyon, ayrılmaz ikili." },
            new[] { "2.400 metrede {0}. Manzara da saat de efsane!", "Zirveye çıktık, saat kontrol: {0}", "Soğukta bile tıkır tıkır: {0}" },
            new[] { "18 metrede {0}. Dalgıç saati suda güzel!", "Kaş'ta dalış, bilekte {0}.", "Su altında fosfor parlıyor: {0}" },
            new[] { "Boğaz'da gün batımı ve {0}.", "Köprü manzarası, çay, {0}. Başka bir şey istemem.", "İstanbul akşamları ve {0}" },
            new[] { "Tatildeyiz! Kumda {0}.", "Deniz, güneş ve {0}.", "Havlunun üstünde {0}, elimde dondurma." },
            new[] { "Çay, simit ve {0}. Sabah keyfi.", "İki çay bir simit, bilekte {0}.", "Kahvaltı sofrasında {0}." },
            new[] { "Türk kahvesi, gazete ve {0}.", "Kahve falında saat çıktı: {0}", "Pazar sabahı gazete keyfi, yanında {0}." },
            new[] { "Bugünkü kombin: {0} ve dolma kalem.", "Cüzdan, gözlük, anahtar ve {0}. Hazırım.", "Düz serim: {0} merkezde." },
            new[] { "Kadrana yakından bakın: {0}", "Bu detaylar için saat sevilir. {0}", "Makro lensle {0}." },
            new[] { "Işıklar kapandı, {0} parladı!", "Gece fosforu: {0}", "Karanlıkta saat okumak paha biçilmez." },
            new[] { "Kutusundan yeni çıktı: {0}! Tam takım.", "Kutu açılışı: {0}. Heyecandan elim titriyor.", "Yeni oyuncak geldi: {0}" },
            new[] { "Koleksiyonun son hâli. En sevdiğim {0}.", "Tepsiyi dizdim. Hangisini takayım? {0} öne çıktı.", "Bu haftanın rotasyonu, başta {0}." },
            new[] { "Yağmur yağıyor, ben de {0} izliyorum.", "Camda damlalar, bilekte {0}.", "Yağmurlu günlerin saati: {0}" },
            new[] { "Restorasyon başlıyor: {0}.", "Tezgâhta bugün {0} var. Önce temizlik!", "Ustanın masasında {0}." },
        };

        private static readonly string[] Comments =
        {
            "Çok yakışmış!", "Kayış değişmiş mi?", "Bu model hâlâ satılıyor mu?", "Fiyatı nedir hocam?", "Efsane kare.",
            "Kadran bayıldım.", "Nereden aldın?", "Benimki de aynı, ikiz olduk.", "Işık çok güzel düşmüş.", "Bir gün benim de olacak.",
            "Fotoğrafı kim çekti?", "Bunu gören bir daha bakar.", "Klasikler ölmez.", "Hangi lens?", "Bileğin kaç cm?",
        };

        public static string FeedText(Rng rng, PostScene s, WatchModel m) =>
            string.Format(rng.Pick(FeedTexts[Clamp(s)]), m.FullName) + "  " + Tag(s) + " #saatgram";

        public static string Comment(Rng rng) => rng.Pick(Comments);

        private static readonly string[][] OwnCaptions =
        {
            new[] { "Vitrinimizin yeni yıldızı: {0}", "Bugün dükkânda {0} sizi bekliyor!" },
            new[] { "Bileğe yakışır: {0}", "Denedik, bileğe oturdu: {0}" },
            new[] { "Özel günlerin saati: {0}", "Takım elbisenin tamamlayıcısı: {0}" },
            new[] { "Yola çıkmadan önce son kontrol: {0}", "Direksiyonda {0}. Test sürüşü bizden!" },
            new[] { "Zirvede bile şaşmaz: {0}", "Dağa da götürdük: {0}" },
            new[] { "Suya dayanıklı mı? Denedik: {0}", "Dalışa hazır: {0}" },
            new[] { "Boğaz'da gün batımı ve {0}. Dükkânımıza bekleriz!", "İstanbul akşamı: {0}" },
            new[] { "Tatile çıkmadan uğrayın: {0}", "Kumsala da yakışır: {0}" },
            new[] { "Çayımız taze, saatimiz hazır: {0}", "Sabah çayı ve {0}. Buyrun, çay bizden!" },
            new[] { "Kahve molasında {0}.", "Gazete, kahve ve {0}." },
            new[] { "Günün kombini: {0}", "Düz serim: {0} ve dostları." },
            new[] { "Kadrana yakından bakın: {0}", "Detaylarda saklı: {0}" },
            new[] { "Işıklar söndü, {0} parladı!", "Gece de okunur: {0}" },
            new[] { "Kutusundan yeni çıktı: {0}. Tam takım!", "Kutulu, belgeli: {0}" },
            new[] { "Vitrinimizden bir tepsi: başta {0}.", "Hangisini seçerdiniz? Başta {0}." },
            new[] { "Yağmurlu gün, sıcak dükkân: {0}", "Yağmur dinince uğrayın: {0}" },
            new[] { "Tezgâhtan selam: {0} bakımda.", "Restorasyon başlıyor: {0}" },
        };

        public static string Caption(Rng rng, PostScene s, WatchModel m) =>
            string.Format(rng.Pick(OwnCaptions[Clamp(s)]), m.FullName) + "  " + Tag(s);
    }
}
