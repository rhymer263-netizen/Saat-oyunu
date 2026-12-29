using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    public enum SocialDealStatus
    {
        Listed = 0,   // akışta satılık gönderi (henüz mesaj atmadın)
        Open = 1,     // mesajlaşma sürüyor
        Shipping = 2, // anlaştınız, kurye yolda
        Done = 3,     // bitti (saat gitti / geldi)
        Dead = 4,     // anlaşma olmadı
    }

    /// <summary>Alırken karşı tarafa sorulabilecekler.</summary>
    public enum SocialAsk
    {
        Calisiyor = 0, // "Çalışıyor mu?"
        Kadran = 1,    // kadranın yakın fotoğrafı
        Seri = 2,      // seri numarası
        Kutu = 3,      // kutusu, belgesi var mı, neden satıyor
    }

    [Serializable]
    public class SocialMessage
    {
        public bool mine;
        public string text;
        public long price;     // mesajda geçen fiyat (0: yok)
        public string photo;   // "kadran": yakın çekim (kadran yazısı), "seri": seri numarası sorgusu
        public string note;    // fotoğrafın altındaki yazı (kadran yazısı / kayıt sonucu)
    }

    /// <summary>
    /// Saatgram'da bir mesajlaşma. Ya senin paylaştığın saate talip çıkar (satış) ya da başkasının satılık gönderisine
    /// sen yazarsın (alış). Alışta saatin gerçek hâli <see cref="watch"/> içinde durur; satıcının söylediği farklı olabilir.
    /// </summary>
    [Serializable]
    public class SocialDeal
    {
        public int id;
        public bool buy;          // true: sen alıyorsun
        public int status;        // SocialDealStatus
        public int day;           // başladığı gün
        public string who;        // karşı tarafın rumuzu
        public int look;          // profil rengi
        public string modelId;
        public int watchId;       // satışta: vitrindeki saatin kimliği
        public WatchItem watch;   // alışta: gelecek saat (gerçek hâli); satışta: sahte çıkarsa geri gelecek saat
        public int scene;         // alışta: gönderinin sahnesi
        public string caption;
        public int claimed;       // alışta: satıcının söylediği durum (WatchCondition)
        public bool hides;        // satıcı bir şeyi saklıyor
        public long price;        // karşı tarafın şu anki fiyatı
        public long limit;        // gizli sınırı (satışta en çok, alışta en az)
        public int patience;
        public int asked;         // sorulan sorular (SocialAsk bitleri)
        public long agreed;       // anlaşılan fiyat
        public int arriveDay;     // kuryenin geleceği gün
        public bool seen;
        public List<SocialMessage> messages = new List<SocialMessage>();

        public bool IsBuy => buy;
        public SocialDealStatus Status => (SocialDealStatus)status;
        public WatchModel Model => Catalog.Get(modelId);
        public bool Active => Status == SocialDealStatus.Listed || Status == SocialDealStatus.Open || Status == SocialDealStatus.Shipping;
        public bool Talking => Status == SocialDealStatus.Open;
        public bool Asked(SocialAsk a) => (asked & (1 << (int)a)) != 0;
        public SocialMessage Last => messages.Count > 0 ? messages[messages.Count - 1] : null;

        internal SocialMessage Say(bool mine, string text, long price = 0)
        {
            var m = new SocialMessage { mine = mine, text = text, price = price };
            messages.Add(m);
            if (messages.Count > 24) messages.RemoveAt(0);
            return m;
        }
    }

    /// <summary>
    /// Saatgram'dan mesajla alım satım. Arada bir (haftada bir kadar) paylaştığın saate bir takipçi talip olur; yine
    /// arada bir akışta birinin satılık gönderisi çıkar. Pazarlık yazışarak yapılır. Alırken fotoğrafa ve cevaplara
    /// bakıp saati tartman gerekir: söylenen her zaman doğru değildir.
    /// </summary>
    public static class SocialTrade
    {
        public const int FirstBuyerDay = 5;
        public const int FirstListingDay = 4;
        public const int PostFreshDays = 5;      // bu kadar günlük gönderiye mesaj gelir
        public const double BuyerChance = 0.6;   // günü gelince o sabah mesaj gelme ihtimali
        public const int BuyerGapMin = 5, BuyerGapMax = 10;     // iki talip arası gün
        public const int ListingGapMin = 6, ListingGapMax = 11; // iki satılık gönderi arası gün
        public const int ListingDays = 2;        // satılık gönderi kaç gün durur
        public const int AnswerDays = 2;         // mesaja kaç gün içinde cevap verilmeli
        public const int FreeQuestions = 2;      // bundan fazla soru satıcıyı sıkar
        public const int FakeReturnReputation = 3;
        public const int MaxStored = 8;

        // Kaç satıcı dürüst, kaçı kusur saklar (gerisi, saat taklit edilebiliyorsa, sahte satar)
        public const double HonestShare = 0.58, HideShare = 0.24;

        public static readonly string[] AskTexts =
        {
            "Çalışıyor mu, saniyesi nasıl?",
            "Kadranı yakından çeker misin?",
            "Seri numarasını yazar mısın?",
            "Neden satıyorsun? Kutusu var mı?",
        };

        public static readonly string[] AskLabels = { "Çalışıyor mu?", "Kadran fotoğrafı", "Seri numarası", "Kutu, belge" };
        public static readonly string[] AskIcons = { "clock", "camera", "search", "box" };

        private static readonly string[] BuyerOpen =
        {
            "Selam! Paylaştığın {0} duruyor mu? {1} versem kargolar mısın?",
            "Merhaba, {0} için yazıyorum. {1} teklifim var, ne dersin?",
            "Hocam {0} çok güzelmiş. {1} göndereyim mi?",
            "İyi günler, {0} satılık mı? {1} hemen havale ederim.",
        };

        private static readonly string[] BuyerRaise =
        {
            "Biraz yükseldim: {0}. Olur mu?", "Orta yolu bulalım, {0} diyelim.", "Cebimi zorluyorum ama {0} veririm.",
            "Tamam, {0} olsun, el sıkışalım.",
        };

        private static readonly string[] BuyerFirm =
        {
            "Benim için fazla. {0} son teklifim.", "O fiyata çıkamam, {0} verebilirim.", "Yok hocam, {0} üstüne çıkamıyorum.",
        };

        private static readonly string[] BuyerYes = { "Anlaştık! Parayı yolladım.", "Süper, havale tamam. Kuryeyi bekliyorum!", "Oldu bu iş, hayırlı olsun!" };
        private static readonly string[] BuyerNo = { "Neyse, başka ilana bakayım.", "Olmadı hocam, kolay gelsin.", "Vazgeçtim, bütçemi aştı." };

        private static readonly string[] SellCaptions =
        {
            "SATILIK! {0}. {1} Fiyat için mesaj atın.  #satılık",
            "Yer açıyorum, {0} satılık. {1}  #satılık",
            "Yeni sahibini arıyor: {0}. {1}  #satılık",
        };

        private static readonly string[] HonestClean = { "Temiz kullandım.", "Gözüm gibi baktım.", "Pazarları takardım." };
        private static readonly string[] HonestFlawed = { "Kusuru var, fotoğrafta belli.", "Bakım ister, fiyatı ona göre.", "Olduğu gibi satıyorum." };
        private static readonly string[] Boast = { "Tertemiz, sıfır ayarında!", "Kusursuz, hiç takılmadı.", "Jilet gibi, bakım istemez." };

        private static readonly string[] SellerOpen =
        {
            "Merhaba, duruyor. {0} istiyorum.", "Selam! Evet, {0}. Ciddi alıcıya veririm.", "Buyur hocam, {0} düşünüyorum.",
        };

        private static readonly string[] SellerDrop =
        {
            "Hadi {0} olsun.", "Senin için {0} yapayım.", "Biraz indim: {0}.", "Tamam tamam, {0}.",
        };

        private static readonly string[] SellerFirm = { "Bu fiyata olmaz. {0} son.", "Zararına satamam, {0}.", "{0} altına inmem hocam." };
        private static readonly string[] SellerYes = { "Anlaştık, yarın kurye kapında!", "Hayırlı olsun, paketliyorum.", "Tamamdır, bugün kargoya veriyorum." };
        private static readonly string[] SellerNo = { "Alacak gibi değilsin, başkasına sattım.", "Neyse, vazgeçtim satmaktan.", "Başka alıcı çıktı hocam, kusura bakma." };
        private static readonly string[] SellerBored = { "Çok soru sordun, alacak mısın?", "Hocam sorgu mu bu? Alıyor musun?" };

        private static readonly string[] Reasons =
        {
            "Paraya ihtiyacım var.", "Yenisini aldım.", "Dolapta duruyor, takmıyorum.", "Hediye geldi, bana göre değil.", "Taşınıyorum, eşya azaltıyorum.",
        };

        internal static string BuyerLine(Rng rng, WatchModel m, long price) => string.Format(rng.Pick(BuyerOpen), m.FullName, Money.Format(price));
        internal static string RaiseLine(Rng rng, long price) => string.Format(rng.Pick(BuyerRaise), Money.Format(price));
        internal static string BuyerFirmLine(Rng rng, long price) => string.Format(rng.Pick(BuyerFirm), Money.Format(price));
        internal static string BuyerYesLine(Rng rng) => rng.Pick(BuyerYes);
        internal static string BuyerNoLine(Rng rng) => rng.Pick(BuyerNo);
        internal static string SellerLine(Rng rng, long price) => string.Format(rng.Pick(SellerOpen), Money.Format(price));
        internal static string DropLine(Rng rng, long price) => string.Format(rng.Pick(SellerDrop), Money.Format(price));
        internal static string SellerFirmLine(Rng rng, long price) => string.Format(rng.Pick(SellerFirm), Money.Format(price));
        internal static string SellerYesLine(Rng rng) => rng.Pick(SellerYes);
        internal static string SellerNoLine(Rng rng) => rng.Pick(SellerNo);
        internal static string BoredLine(Rng rng) => rng.Pick(SellerBored);

        /// <summary>
        /// Birinin satılık saati. Dürüst satıcı durumu olduğu gibi yazar; kimi kusurunu saklar (çizik fotoğrafta görünür ama
        /// yazıda "tertemiz" der); kimi de taklidi orijinal diye satar.
        /// </summary>
        internal static SocialDeal MakeListing(Rng rng, int day, IReadOnlyList<int> tierWeights, int maxTier, Func<WatchModel, double> fx)
        {
            var weights = new int[Catalog.TierCount];
            for (int t = 0; t <= maxTier && t < tierWeights.Count; t++) weights[t] = tierWeights[t];
            var model = rng.Pick(Catalog.ModelsOfTier((WatchTier)rng.WeightedIndex(weights)));
            var condition = (WatchCondition)rng.WeightedIndex(new[] { 10, 24, 32, 24, 10 });
            double roll = rng.NextDouble();
            bool hide = roll >= HonestShare && roll < HonestShare + HideShare;
            bool fake = roll >= HonestShare + HideShare && Fakes.CanBeFaked(model);
            int defects = Repairs.Roll(rng, condition);
            if (hide && defects == 0) defects = (int)(rng.Chance(0.5) ? WatchDefect.Cizik : WatchDefect.Bozuk);
            if (fake) defects &= ~(int)WatchDefect.Bozuk;
            bool box, papers;
            FullSet.Roll(rng, model, condition, fake, false, out box, out papers);

            var watch = new WatchItem
            {
                modelId = model.Id,
                condition = (int)condition,
                defects = defects,
                fake = fake,
                fakeTells = fake ? Fakes.RollTells(rng) : 0,
                serial = Fakes.MakeSerial(model, rng),
                box = box,
                papers = papers,
            };
            // Saklayan satıcı durumu bir kademe iyi, kusuru yok gösterir.
            var claimed = hide || fake ? (WatchCondition)Math.Min((int)WatchCondition.Sifir, (int)condition + 1) : condition;
            long seems = Money.RoundNice(FullSet.Value(model, claimed, hide || fake ? 0 : defects, box, papers) * fx(model));
            var scene = PostScenes.ForFeed(rng, model, false);
            if (scene == PostScene.Tepsi || scene == PostScene.Fosfor) scene = PostScene.KahveGazete; // tek saat, kusuru görünsün
            var d = new SocialDeal
            {
                buy = true,
                status = (int)SocialDealStatus.Listed,
                day = day,
                who = rng.Pick(SocialMedia.Nicknames),
                look = rng.NextInt(0, int.MaxValue),
                modelId = model.Id,
                watch = watch,
                scene = (int)scene,
                claimed = (int)claimed,
                hides = hide || fake,
                patience = rng.NextInt(3, 5),
            };
            d.caption = string.Format(rng.Pick(SellCaptions), model.FullName,
                hide || fake ? rng.Pick(Boast) : rng.Pick(defects != 0 ? HonestFlawed : HonestClean));
            // Taklidin fiyatı fazla ucuzdur (ipucu); ötekiler değerinin biraz altında ister.
            double ask = fake ? rng.NextRange(0.52, 0.7) : rng.NextRange(0.82, 1.0);
            d.price = Math.Max(20, Money.RoundNice(seems * ask));
            d.limit = Math.Max(10, Money.RoundNice(d.price * rng.NextRange(0.76, 0.9)));
            if (!fake)
            {
                d.price = Margins.Ask(d.price, seems, model);
                d.limit = Math.Min(d.price, Margins.Floor(d.limit, seems, model));
            }
            return d;
        }

        /// <summary>Fotoğrafta görünen kusurlar: kir, çizik ve yıpranmış kayış belli olur; bozukluk fotoğraftan anlaşılmaz.</summary>
        public static int PhotoDefects(SocialDeal d) => d == null || d.watch == null ? 0 : d.watch.defects & ~(int)WatchDefect.Bozuk;

        /// <summary>Soruya cevap: söylediklerinden saatin gerçek hâli sezilir.</summary>
        internal static SocialMessage Answer(Rng rng, SocialDeal d, SocialAsk ask)
        {
            var w = d.watch;
            var m = new SocialMessage();
            switch (ask)
            {
                case SocialAsk.Calisiyor:
                    if (w.IsBroken) m.text = d.hides ? "En son takınca çalışıyordu, bir süredir çekmecede." : "Çalışmıyor maalesef, usta görmesi lazım.";
                    else if (d.Model.Style.Digital) m.text = "Çalışıyor, ekranı pırıl pırıl.";
                    else if (Fakes.Sweeps(w)) m.text = "Çalışıyor, saniyesi su gibi akıyor.";
                    else m.text = "Çalışıyor tabii, saniyesi tık tık atıyor.";
                    break;
                case SocialAsk.Kadran:
                    m.text = "Buyur, az önce çektim.";
                    m.photo = "kadran";
                    m.note = Fakes.DialText(w);
                    if (string.IsNullOrEmpty(m.note)) m.note = "markasız";
                    break;
                case SocialAsk.Seri:
                    if (w.fake && rng.Chance(0.35)) { m.text = "Şimdi bakamam, eline geçince görürsün."; break; }
                    m.text = "Arkasında " + Fakes.SerialOf(w) + " yazıyor.";
                    m.photo = "seri";
                    m.note = Fakes.RegistryText(w);
                    break;
                default:
                    string box = w.box && w.papers ? "Kutusu da belgesi de duruyor." : w.box ? "Kutusu var, belgesi kayıp." : w.papers ? "Belgesi var, kutusu yok." : "Kutu, belge yok.";
                    m.text = rng.Pick(Reasons) + " " + box;
                    break;
            }
            return m;
        }
    }
}
