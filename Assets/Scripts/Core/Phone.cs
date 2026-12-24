using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>Sosyal medyadaki bir gönderi (başkalarının akışı; kayda yazılmaz, günden üretilir).</summary>
    public sealed class FeedPost
    {
        public string Author;
        public string Text;
        public string ModelId; // gönderideki saat (yoksa null)
        public int Likes;
        public int Look;       // profil resmi için tohum
        public bool Female;
        public PostScene Scene;          // fotoğrafın çekildiği yer
        public List<string> Extras = new List<string>(); // tepsideki öteki saatler
        public string CommentAuthor;     // altındaki ilk yorum
        public string Comment;
        public int DaysAgo;              // 0 bugün, 1 dün
        public bool Shop;                // başka bir saatçi dükkânının hesabı
    }

    /// <summary>
    /// "Saatgram": dükkânın sosyal medya hesabı. Günde bir saatini paylaşırsın; beğeni gelir, takipçi kazanırsın.
    /// Takipçiler dükkânına müşteri olarak döner (her 200 takipçi günde +1 müşteri, en çok +4).
    /// </summary>
    public static class SocialMedia
    {
        public const string AppName = "Saatgram";
        public const int FollowersPerCustomer = 200;
        public const int MaxCustomers = 4;
        public const int MaxStoredPosts = 12;

        // Sınıfa göre bir gönderinin ortalama getirdiği takipçi
        private static readonly int[] TierGain = { 12, 22, 40, 75, 140, 260 };

        public static readonly string[] Nicknames =
        {
            "saat_avcisi", "kronograf.tr", "bilekteki_zaman", "vintage_ist", "tik.tak.kadikoy", "koleksiyoner34",
            "zamanin_ustasi", "otomatik_kurmalı", "kadran_sever", "bosphorus_watches", "eski_saatler", "dalgic_saat",
            "gezgin_bilek", "dagci_murat", "kas_dalis", "pazar_kahvesi", "selin.saat", "mekanik_kalp",
        };

        /// <summary>Başka saatçi dükkânlarının hesapları (akışta onların vitrin gönderileri de çıkar).</summary>
        public static readonly string[] ShopAccounts = { "karakoy_saatcisi", "nisantasi_zaman", "carsi_saat_evi", "moda_saat_atolyesi" };

        private static readonly string[] Captions =
        {
            "Vitrinimizin yeni yıldızı: {0}",
            "Bugün dükkânda {0} sizi bekliyor!",
            "{0}. Görmeye gelin, çay bizden.",
            "Bileğe yakışır: {0}",
            "Haftanın saati: {0}",
            "Koleksiyonuna eksik olan bu olabilir: {0}",
        };

        /// <summary>Takipçilerin dükkâna kazandırdığı günlük müşteri.</summary>
        public static int CustomersFrom(int followers) => Math.Min(MaxCustomers, Math.Max(0, followers) / FollowersPerCustomer);

        /// <summary>Bir gönderinin getireceği takipçi (rng'ye göre).</summary>
        public static int PostGain(Rng rng, WatchItem watch, int followers) => PostGain(rng, watch, followers, PostScene.Vitrin);

        /// <summary>Bir gönderinin getireceği takipçi: saatin sınıfı ve durumu, sahneye uyumu.</summary>
        public static int PostGain(Rng rng, WatchItem watch, int followers, PostScene scene)
        {
            var model = watch.Model;
            double gain = TierGain[Math.Max(0, Math.Min(TierGain.Length - 1, (int)model.Tier))] * rng.NextRange(0.7, 1.4);
            if (watch.Condition == WatchCondition.Sifir) gain *= 1.3;
            else if (watch.Condition == WatchCondition.Hasarli && scene != PostScene.Tezgah) gain *= 0.6;
            // Kirli, çizik saatin fotoğrafı pek beğenilmez; tezgâhta "restorasyon" gönderisi olarak ise ilgi çeker.
            if (watch.defects != 0 && scene != PostScene.Tezgah) gain *= 0.5;
            gain *= PostScenes.FitFactor(PostScenes.Fit(scene, model, watch.defects, watch.box));
            gain += Math.Max(0, followers) * 0.015; // hesap büyüdükçe gönderiler daha çok kişiye ulaşır
            return Math.Max(1, (int)Math.Round(gain));
        }

        public static int PostLikes(Rng rng, int gained, int followers)
        {
            return Math.Max(1, (int)Math.Round(gained * rng.NextRange(3.0, 6.0) + Math.Max(0, followers) * rng.NextRange(0.08, 0.2)));
        }

        public static string Caption(Rng rng, WatchModel model) => string.Format(rng.Pick(Captions), model.FullName);

        /// <summary>Oyuncunun o günkü gönderisinin altına gelen ilk yorum (beğeniler belli olunca görünür).</summary>
        public static void OwnComment(int seed, int day, out string author, out string text)
        {
            var rng = Rng.For(seed, day, 9);
            author = rng.Pick(Nicknames);
            text = PostScenes.Comment(rng);
        }

        /// <summary>Bugünün akışındaki başkalarının gönderileri (tohum + günden; her açılışta aynı).</summary>
        public static List<FeedPost> Feed(int seed, int day, int count) => Feed(seed, day, count, Weather.Gunesli, 0);

        /// <summary>
        /// Bir günün akışı: başkalarının gönderileri, her biri saate yakışan bir sahnede (dalgıç saat denizde, pilot saat
        /// zirvede...), altında bir yorum. Aynı kişi aynı gün iki kez paylaşmaz.
        /// </summary>
        public static List<FeedPost> Feed(int seed, int day, int count, Weather weather, int daysAgo)
        {
            var rng = Rng.For(seed, day, 8);
            var posts = new List<FeedPost>();
            var used = new HashSet<string>();
            for (int i = 0; i < count; i++)
            {
                var tier = (WatchTier)rng.WeightedIndex(new[] { 30, 30, 22, 12, 6, 2 });
                var model = rng.Pick(Catalog.ModelsOfTier(tier));
                bool shop = rng.Chance(0.15);
                string author = shop ? rng.Pick(ShopAccounts) : rng.Pick(Nicknames);
                for (int k = 0; used.Contains(author) && k < 6; k++) author = rng.Pick(Nicknames);
                used.Add(author);
                var scene = shop ? (rng.Chance(0.6) ? PostScene.Vitrin : PostScene.Tepsi) : PostScenes.ForFeed(rng, model, weather == Weather.Yagmurlu);
                var post = new FeedPost
                {
                    Author = author,
                    Shop = shop,
                    Scene = scene,
                    Text = shop ? "Vitrine yeni geldi: " + model.FullName + ". Fiyat için DM.  #vitrin #saatgram" : PostScenes.FeedText(rng, scene, model),
                    ModelId = model.Id,
                    Likes = rng.NextInt(8, 400) * (1 + (int)tier) * (rng.Chance(0.1) ? 8 : 1), // arada bir gönderi patlar
                    Look = rng.NextInt(0, int.MaxValue),
                    Female = rng.Chance(0.5),
                    DaysAgo = daysAgo,
                };
                if (scene == PostScene.Tepsi)
                    for (int k = 0; k < 3; k++) post.Extras.Add(rng.Pick(Catalog.ModelsOfTier((WatchTier)Math.Max(0, (int)tier - rng.NextInt(0, 2)))).Id);
                if (rng.Chance(0.7))
                {
                    post.CommentAuthor = rng.Pick(Nicknames);
                    if (post.CommentAuthor == author) post.CommentAuthor = rng.Pick(SocialMedia.ShopAccounts);
                    post.Comment = PostScenes.Comment(rng);
                }
                posts.Add(post);
            }
            return posts;
        }
    }

    /// <summary>
    /// "Zaman Bank": kredi ve vadeli hesap. Kredinin borcuna her gün kapanışında %1 faiz işler; vadeli hesaba
    /// %0,2 faiz işler. Kredi limiti itibara ve sahip olunan dükkânlara göre artar.
    /// </summary>
    public static class Bank
    {
        public const string AppName = "Zaman Bank";
        public const double DailyLoanRate = 0.01;
        public const double DailySavingsRate = 0.002;

        // Kredi vadesi ve tahsilat (ShopGame.Loans.cs)
        public const int LoanDays = 10;            // kredi bu kadar günde kapatılmalı, yoksa tahsilat görevlisi gelir
        public const int CollectorGraceDays = 2;    // görevlinin verdiği süre: sonra haciz
        public const int LoanCooldownDays = 2;      // kredi kapandıktan sonra yeni kredi için beklenen gün
        public const double SeizeValueRatio = 0.8;  // hacizde saat piyasa değerinin %80'inden sayılır
        public const double GarnishRatio = 0.5;     // haciz yetmezse her satıştan kesilen pay
        public const string CollectorName = "Necmi Bey";
        public const int CollectorLook = 6259;      // takım elbise, kravat, gözlük, bıyık (CustomerLook tohumu)

        /// <summary>Hacizde bir saatin borçtan düşülen değeri.</summary>
        public static long SeizeValue(WatchItem w) => Math.Max(1, Money.RoundNice(w.MarketValue * SeizeValueRatio));

        public static long LoanLimit(GameState state)
        {
            double limit = 3_000 + Math.Max(0, state.reputation) * 100.0;
            foreach (var shop in state.shops)
            {
                var d = shop.District;
                if (d != null) limit += d.OpenCost * 0.2;
            }
            return Money.RoundNice(limit);
        }

        /// <summary>Kredi borcuna bir günde işleyen faiz (borç varsa en az 1 TL).</summary>
        public static long LoanInterest(long debt) => debt <= 0 ? 0 : Math.Max(1, (long)Math.Ceiling(debt * DailyLoanRate));

        /// <summary>Vadeli hesaba bir günde işleyen faiz.</summary>
        public static long SavingsInterest(long savings) => savings <= 0 ? 0 : (long)Math.Floor(savings * DailySavingsRate);

        /// <summary>Hiç ödenmezse borcun days gece sonraki hâli.</summary>
        public static long DebtAfter(long debt, int days)
        {
            for (int i = 0; i < days; i++) debt += LoanInterest(debt);
            return debt;
        }

        /// <summary>Dokunulmazsa hesaptaki paranın days gece sonraki hâli.</summary>
        public static long SavingsAfter(long savings, int days)
        {
            for (int i = 0; i < days; i++) savings += SavingsInterest(savings);
            return savings;
        }
    }

    /// <summary>Canlı mezatta verilen bir teklif.</summary>
    public sealed class AuctionBid
    {
        public string Name;
        public long Amount;
        public bool Player;
        public int Jump = 1;  // kaç adım birden artırdı (agresif rakip bazen 2-4 adım atlar)
        public bool Snipe;    // son saniyede gelen teklif
    }

    /// <summary>Mezattaki rakibin tarzı.</summary>
    public enum RivalStyle
    {
        Temkinli = 0,   // adım adım artırır, sınırına yaklaşınca tereddüt eder
        Agresif = 1,    // bazen birkaç adım birden atlar
        SonSaniye = 2,  // sessiz bekler, süre bitmek üzereyken girer
    }

    /// <summary>Bir mezata katılan rakip: gizli bir üst sınırı ve tarzı vardır.</summary>
    public sealed class AuctionRival
    {
        public string Name;
        public RivalStyle Style;
        internal long Max;      // çıkabileceği en yüksek fiyat (gizli)
        public bool Out;        // çekildi
        internal int Snipes;    // son saniye hamlesi sayısı
        internal bool Revealed; // son saniyeci bir kez girdiyse artık normal artırır
    }

    /// <summary>Mezatı izleyenlerin yorumu (canlı sohbet).</summary>
    public sealed class AuctionChat
    {
        public string Name;
        public string Text;
    }

    /// <summary>
    /// Süren bir açık artırma (canlı mezatta saat almak). Oyun sadece fiyatları tutar; geri sayımı arayüz yapar:
    /// oyuncu teklif verince sayaç yenilenir, rakipler biraz bekleyip <see cref="ShopGame.AuctionRivalTurn"/>
    /// ile karşılık verir, sayaç bitince <see cref="ShopGame.AuctionClose"/> çağrılır.
    /// </summary>
    public sealed class AuctionSession
    {
        internal readonly Rng Rng;
        internal readonly long RivalMax; // rakiplerin çıkabileceği en yüksek fiyat (gizli)

        public readonly int LotIndex;
        public readonly AuctionLot Lot;
        public readonly long Step;
        public readonly List<AuctionBid> Bids = new List<AuctionBid>();
        /// <summary>Mezata katılan rakipler (en yüksek sınırlı olan ilk sırada).</summary>
        public readonly List<AuctionRival> Rivals = new List<AuctionRival>();
        /// <summary>İzleyicilerin yorumları (en yenisi sonda).</summary>
        public readonly List<AuctionChat> Chat = new List<AuctionChat>();
        /// <summary>Canlı yayını izleyen kişi sayısı.</summary>
        public int Viewers { get; internal set; }

        public long Price { get; internal set; }
        /// <summary>Kazanılan kutunun içinden çıkanlar (kutu değilse null).</summary>
        public BoxContents Opened { get; internal set; }
        /// <summary>Kutudan kaç kart açıldı (kartlar sırayla açılır; hepsi açılınca sonuç yazılır).</summary>
        public int Revealed { get; internal set; }
        public bool AllRevealed => Opened == null || Revealed >= Opened.Items.Count;
        public string Leader { get; internal set; }
        public bool PlayerLeads { get; internal set; }
        public bool Finished { get; internal set; }
        public bool PlayerWon { get; internal set; }
        public string ResultText { get; internal set; }

        /// <summary>Mezat salonunda mı (değilse telefondaki Canlı Mezat)?</summary>
        public readonly bool Hall;

        internal AuctionSession(int lotIndex, AuctionLot lot, Rng rng, long rivalMax, bool hall = false)
        {
            Hall = hall;
            LotIndex = lotIndex;
            Lot = lot;
            Rng = rng;
            RivalMax = rivalMax;
            Step = Auctions.Step(lot.MarketValue);
        }

        /// <summary>Oyuncunun bir sonraki teklifi.</summary>
        public long NextBid => Bids.Count == 0 ? Lot.startPrice : Price + Step;

        internal AuctionBid Add(string name, long amount, bool player)
        {
            var bid = new AuctionBid { Name = name, Amount = amount, Player = player };
            Bids.Add(bid);
            Price = amount;
            Leader = name;
            PlayerLeads = player;
            return bid;
        }

        internal void Say(string name, string text)
        {
            Chat.Add(new AuctionChat { Name = name, Text = text });
            if (Chat.Count > 30) Chat.RemoveAt(0);
        }
    }

    /// <summary>Mezatta saat satışının sonucu (arayüz teklifleri sırayla canlandırır).</summary>
    public sealed class AuctionSale
    {
        public string ModelName;
        public string ModelId;
        public readonly List<AuctionBid> Bids = new List<AuctionBid>();
        public long FinalPrice;
        public long Commission;
        public long Net;
        public long Profit;
        public string Winner;
        public bool Fake; // ekspertizde sahte çıktı: taklit fiyatına satıldı
    }

    /// <summary>
    /// "Canlı Mezat": her gün birkaç saat açık artırmaya çıkar (bazıları kirli, çizik ya da bozuk). Rakiplerle
    /// teklif yarıştırırsın; süre bitince en yüksek teklif kazanır. Günde bir saatini de mezata koyup
    /// satabilirsin (%10 komisyon).
    /// </summary>
    public static class Auctions
    {
        public const string AppName = "Canlı Mezat";
        public const int LotCount = 3;
        public const double CommissionRate = 0.10;
        public const string PlayerName = "Sen";

        public static readonly int[] ConditionWeights = { 14, 26, 32, 20, 8 };

        public static readonly string[] Nicknames =
        {
            "antika_halil", "saatci_nuri", "koleksiyoner_ayse", "zamanci_34", "kronometre_kemal", "vintage_selin",
            "eski_toprak", "otomatik_ali", "kadran_tutkunu", "beyoglu_saat", "mezat_kurdu", "dalgic_deniz",
        };

        /// <summary>Teklif artışı: saatin değerinin ~%5'i.</summary>
        public static long Step(long value) => Math.Max(10, Money.RoundNice(value * 0.05));

        public static long Commission(long price) => Money.RoundNice(price * CommissionRate);

        /// <summary>Günün mezat listesi (aktif dükkânın müşteri profiline uygun saatler).</summary>
        public static List<AuctionLot> Generate(Rng rng, IReadOnlyList<int> tierWeights, int maxTier)
        {
            var weights = new int[Catalog.TierCount];
            for (int t = 0; t <= maxTier && t < tierWeights.Count; t++) weights[t] = tierWeights[t];
            var lots = new List<AuctionLot>();
            for (int i = 0; i < LotCount; i++)
            {
                var model = rng.Pick(Catalog.ModelsOfTier((WatchTier)rng.WeightedIndex(weights)));
                var condition = (WatchCondition)rng.WeightedIndex(ConditionWeights);
                int defects = Repairs.Roll(rng, condition);
                // Mezata düşen saatlerin çoğu bakım ister.
                if (defects == 0 && condition != WatchCondition.Sifir && rng.Chance(0.4)) defects = (int)WatchDefect.Kirli;
                var lot = new AuctionLot
                {
                    modelId = model.Id,
                    condition = (int)condition,
                    defects = defects,
                    seller = rng.NextInt(0, Nicknames.Length),
                };
                lot.startPrice = Money.RoundNice(lot.MarketValue * rng.NextRange(0.3, 0.45));
                lots.Add(lot);
            }

            // İçi görünmeyen kutular: türü ve sınıfı farklı (bazen aynı gün iki kutu, riskleri farklı).
            if (rng.Chance(MysteryBoxes.LotChance))
            {
                var first = BoxLot(rng, weights, MysteryBoxes.None);
                lots.Add(first);
                if (rng.Chance(MysteryBoxes.SecondLotChance)) lots.Add(BoxLot(rng, weights, first.box));
            }
            return lots;
        }

        private static AuctionLot BoxLot(Rng rng, int[] tierWeights, int excludeKind)
        {
            // Gizemli kutular en fazla lüks saat içerir (ultra lüks tek tek satılır).
            int tier = Math.Min((int)WatchTier.Luks, Catalog.ClampTier(rng.WeightedIndex(tierWeights)));
            var lot = new AuctionLot
            {
                box = MysteryBoxes.RollKind(rng, tier, excludeKind),
                boxTier = tier,
                boxSeed = rng.NextInt(1, int.MaxValue),
                seller = rng.NextInt(0, Nicknames.Length),
            };
            lot.startPrice = Money.RoundNice(lot.MarketValue * rng.NextRange(0.25, 0.4));
            return lot;
        }

        // ------------------------------------------------------------------
        //  Canlı mezatın rakipleri ve izleyici sohbeti
        // ------------------------------------------------------------------

        public const int MinRivals = 3, MaxRivals = 5;
        public const double HesitateRoom = 0.08;   // sınırına bu kadar kalınca rakip tereddüt eder
        public const double HesitateQuit = 0.45;   // tereddüt edince çekilme ihtimali
        public const int MaxSnipes = 2;

        public static readonly string[] Watchers =
        {
            "merakli_izleyici", "saat_tutkunu", "kurmali_kafa", "dakik_ali", "zaman_yolcusu", "tiktak_ayse",
            "antika_avcisi", "kadran_kurdu", "pazar_esnafi", "bilek_kontrol",
        };

        private static readonly string[] ChatGeneric =
        {
            "Kadranı çok temiz görünüyor.", "Bu model her zaman aranır.", "Kayışı orijinal mi acaba?",
            "Geçen hafta benzeri daha pahalıya gitti.", "Ben sadece izliyorum.", "Heyecan dorukta!",
            "Seri numarası okunuyor mu?", "Mekanizması orijinal mi?", "Bu fiyata kaçmaz!", "Yavaş yavaş ısınıyor ortam.",
        };

        private static readonly string[] ChatBox =
        {
            "Bu kutulardan bir kere efsane çıkmıştı!", "Ya boş çıkarsa?", "İçinde ne var acaba...",
            "Kutuya bu kadar verilir mi?", "Ben kasaları hiç sevmem, kumar gibi.",
        };

        private static readonly string[] ChatJump = { "{0} bir hamlede {1} adım attı!", "Vay! {0} fiyatı fırlattı.", "{0} şakası yok, direkt atladı." };
        private static readonly string[] ChatSnipe = { "Son saniye! Klasik {0} hareketi.", "{0} nereden çıktı?!", "Pusuda bekliyormuş {0}!" };
        private static readonly string[] ChatQuit = { "{0} çekildi.", "{0} pes etti, bütçe bitti herhalde.", "{0} bu fiyata girmez." };
        private static readonly string[] ChatPlayer = { "Dükkân sahibi de girdi, iş ciddileşti.", "Saatçi bırakmaz bunu.", "Esnaf geldi, fiyat uçar şimdi." };
        private static readonly string[] ChatHigh = { "Bu fiyat piyasanın üstüne çıktı, delilik!", "Bu paraya sıfırı alınır bence.", "Kim bu kadar veriyor ya?" };

        private static readonly string[] HallNames = Array.ConvertAll(AuctionHall.People, p => p.Name);

        /// <summary>Mezata katılan rakipleri kurar: biri en yüksek sınıra (top) sahiptir, ötekiler daha aşağıda kalır.</summary>
        internal static List<AuctionRival> MakeRivals(Rng rng, long top, long floor, bool hall = false)
        {
            int count = rng.NextInt(hall ? MinRivals + 1 : MinRivals, MaxRivals + 1);
            var pool = hall ? HallNames : Nicknames;
            var rivals = new List<AuctionRival>();
            var used = new HashSet<string>();
            for (int i = 0; i < count; i++)
            {
                string name = rng.Pick(pool);
                for (int k = 0; used.Contains(name) && k < pool.Length; k++)
                    name = pool[(Array.IndexOf(pool, name) + 1) % pool.Length];
                used.Add(name);
                var style = i == 0
                    ? (rng.Chance(0.5) ? RivalStyle.Temkinli : RivalStyle.Agresif)
                    : (RivalStyle)rng.WeightedIndex(new[] { 40, 35, 25 });
                long max = i == 0 ? top : Math.Max(floor, Money.RoundNice(top * rng.NextRange(0.5, 0.96)));
                rivals.Add(new AuctionRival { Name = name, Style = style, Max = max });
            }
            return rivals;
        }

        /// <summary>Bir olaydan sonra izleyicilerden biri yorum yapar (her zaman değil).</summary>
        internal static void Comment(AuctionSession a, AuctionBid bid, string quitter = null)
        {
            var rng = a.Rng;
            a.Viewers += rng.NextInt(0, 4);
            string watcher = rng.Pick(Watchers);
            if (quitter != null)
            {
                if (rng.Chance(0.7)) a.Say(watcher, string.Format(rng.Pick(ChatQuit), "@" + quitter));
                return;
            }
            if (bid == null) return;
            if (bid.Snipe) { a.Say(watcher, string.Format(rng.Pick(ChatSnipe), "@" + bid.Name)); return; }
            if (bid.Jump > 1 && rng.Chance(0.8)) { a.Say(watcher, string.Format(rng.Pick(ChatJump), "@" + bid.Name, bid.Jump)); return; }
            if (bid.Player && rng.Chance(0.45)) { a.Say(watcher, rng.Pick(ChatPlayer)); return; }
            if (!a.Lot.IsBox && bid.Amount > a.Lot.MarketValue && rng.Chance(0.4)) { a.Say(watcher, rng.Pick(ChatHigh)); return; }
            if (rng.Chance(0.3)) a.Say(watcher, rng.Pick(a.Lot.IsBox && rng.Chance(0.6) ? ChatBox : ChatGeneric));
        }

        internal static string RivalName(Rng rng, string avoid)
        {
            string name = rng.Pick(Nicknames);
            if (name == avoid) name = Nicknames[(Array.IndexOf(Nicknames, name) + 1) % Nicknames.Length];
            return name;
        }
    }
}
