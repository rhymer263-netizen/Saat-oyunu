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
        private static readonly int[] TierGain = { 12, 22, 40, 75, 140 };

        public static readonly string[] Nicknames =
        {
            "saat_avcisi", "kronograf.tr", "bilekteki_zaman", "vintage_ist", "tik.tak.kadikoy", "koleksiyoner34",
            "zamanin_ustasi", "otomatik_kurmalı", "kadran_sever", "bosphorus_watches", "eski_saatler", "dalgic_saat",
        };

        private static readonly string[] Captions =
        {
            "Vitrinimizin yeni yıldızı: {0}",
            "Bugün dükkânda {0} sizi bekliyor!",
            "{0}. Görmeye gelin, çay bizden.",
            "Bileğe yakışır: {0}",
            "Haftanın saati: {0}",
            "Koleksiyonuna eksik olan bu olabilir: {0}",
        };

        private static readonly string[] FeedTexts =
        {
            "Bugün bileğimde {0}. Sizce nasıl?",
            "Kapalıçarşı'da {0} buldum, pazarlıkla aldım!",
            "Dedemden kalan {0}. Tamirciye götürdüm, tıkır tıkır çalışıyor.",
            "{0} mi alayım, biraz daha mı bekleyeyim? Fikir?",
            "Mezattan {0} kaptım! Rakip son saniyede pes etti.",
            "Koleksiyona yeni katılım: {0}",
            "Saati temizletince bambaşka oldu. Pasta-polisaj şart!",
            "Saatçi dükkânlarını gezmek gibisi yok. Bugün üç dükkân dolaştım.",
            "Pil değil, otomatik! {0} bileğimde kuruluyor.",
            "Biri {0} satıyorsa yazsın, alıcıyım.",
        };

        /// <summary>Takipçilerin dükkâna kazandırdığı günlük müşteri.</summary>
        public static int CustomersFrom(int followers) => Math.Min(MaxCustomers, Math.Max(0, followers) / FollowersPerCustomer);

        /// <summary>Bir gönderinin getireceği takipçi (rng'ye göre).</summary>
        public static int PostGain(Rng rng, WatchItem watch, int followers)
        {
            var model = watch.Model;
            double gain = TierGain[Math.Max(0, Math.Min(TierGain.Length - 1, (int)model.Tier))] * rng.NextRange(0.7, 1.4);
            if (watch.Condition == WatchCondition.Sifir) gain *= 1.3;
            else if (watch.Condition == WatchCondition.Hasarli) gain *= 0.6;
            if (watch.defects != 0) gain *= 0.5; // kirli, çizik saatin fotoğrafı pek beğenilmez
            gain += Math.Max(0, followers) * 0.015; // hesap büyüdükçe gönderiler daha çok kişiye ulaşır
            return Math.Max(1, (int)Math.Round(gain));
        }

        public static int PostLikes(Rng rng, int gained, int followers)
        {
            return Math.Max(1, (int)Math.Round(gained * rng.NextRange(3.0, 6.0) + Math.Max(0, followers) * rng.NextRange(0.08, 0.2)));
        }

        public static string Caption(Rng rng, WatchModel model) => string.Format(rng.Pick(Captions), model.FullName);

        /// <summary>Bugünün akışındaki başkalarının gönderileri (tohum + günden; her açılışta aynı).</summary>
        public static List<FeedPost> Feed(int seed, int day, int count)
        {
            var rng = Rng.For(seed, day, 8);
            var posts = new List<FeedPost>();
            for (int i = 0; i < count; i++)
            {
                var tier = (WatchTier)rng.WeightedIndex(new[] { 30, 30, 22, 12, 6 });
                var model = rng.Pick(Catalog.ModelsOfTier(tier));
                posts.Add(new FeedPost
                {
                    Author = rng.Pick(Nicknames),
                    Text = string.Format(rng.Pick(FeedTexts), model.FullName),
                    ModelId = model.Id,
                    Likes = rng.NextInt(8, 400) * (1 + (int)tier),
                    Look = rng.NextInt(0, int.MaxValue),
                    Female = rng.Chance(0.5),
                });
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
    }

    /// <summary>Canlı mezatta verilen bir teklif.</summary>
    public sealed class AuctionBid
    {
        public string Name;
        public long Amount;
        public bool Player;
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

        internal AuctionSession(int lotIndex, AuctionLot lot, Rng rng, long rivalMax)
        {
            LotIndex = lotIndex;
            Lot = lot;
            Rng = rng;
            RivalMax = rivalMax;
            Step = Auctions.Step(lot.MarketValue);
        }

        /// <summary>Oyuncunun bir sonraki teklifi.</summary>
        public long NextBid => Bids.Count == 0 ? Lot.startPrice : Price + Step;

        internal void Add(string name, long amount, bool player)
        {
            Bids.Add(new AuctionBid { Name = name, Amount = amount, Player = player });
            Price = amount;
            Leader = name;
            PlayerLeads = player;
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
            int tier = Catalog.ClampTier(rng.WeightedIndex(tierWeights));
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

        internal static string RivalName(Rng rng, string avoid)
        {
            string name = rng.Pick(Nicknames);
            if (name == avoid) name = Nicknames[(Array.IndexOf(Nicknames, name) + 1) % Nicknames.Length];
            return name;
        }
    }
}
