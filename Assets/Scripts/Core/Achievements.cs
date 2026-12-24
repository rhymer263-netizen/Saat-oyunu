using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>Rozetin madalyası: ödülü büyüdükçe madeni değerlenir.</summary>
    public enum MedalMetal
    {
        Bronz = 0,
        Gumus = 1,
        Altin = 2,
        Elmas = 3,
    }

    /// <summary>
    /// Bir başarım (rozet): bir sayaç hedefe ulaşınca açılır (ör. 25 saat sat), küçük bir ödül verir. Sayaç, rozet
    /// duvarında ilerleme olarak gösterilir ("7 / 25").
    /// </summary>
    public sealed class AchievementDef
    {
        public readonly string Id;
        public readonly string Name;
        public readonly string Description;
        public readonly string Icon;
        public readonly long Money;
        public readonly int Reputation;

        /// <summary>Hedef (ör. 25 satış, 10.000 TL'lik satış).</summary>
        public readonly long Target;

        /// <summary>Hedef bir para tutarı mı (ilerleme "4.200 TL / 10.000 TL" yazılır)?</summary>
        public readonly bool MoneyGoal;

        private readonly Func<GameState, long> _value;

        public AchievementDef(string id, string name, string description, string icon, long money, int reputation,
            Func<GameState, long> value, long target, bool moneyGoal = false)
        {
            Id = id;
            Name = name;
            Description = description;
            Icon = icon;
            Money = money;
            Reputation = reputation;
            _value = value;
            Target = Math.Max(1, target);
            MoneyGoal = moneyGoal;
        }

        /// <summary>Koşul sağlandı mı?</summary>
        internal bool Check(GameState s) => _value(s) >= Target;

        /// <summary>Sayacın şu anki değeri (0..Target arasında).</summary>
        public long Progress(GameState s) => Math.Max(0, Math.Min(Target, _value(s)));

        /// <summary>Tek adımlık (evet/hayır) bir başarım mı? Öyleyse ilerleme çubuğu gösterilmez.</summary>
        public bool IsSingleStep => Target <= 1;

        /// <summary>"7 / 25" ya da "4.200 TL / 10.000 TL".</summary>
        public string ProgressText(GameState s)
        {
            long p = Progress(s);
            return MoneyGoal ? SaatOyunu.Core.Money.Format(p) + " / " + SaatOyunu.Core.Money.Format(Target) : p + " / " + Target;
        }

        /// <summary>Madalyanın madeni: para ve itibar ödülünün toplam değerine göre (1 itibar = 1.000 TL sayılır).</summary>
        public MedalMetal Metal
        {
            get
            {
                long worth = Money + Reputation * 1_000L;
                return worth >= 30_000 ? MedalMetal.Elmas : worth >= 10_000 ? MedalMetal.Altin : worth >= 4_000 ? MedalMetal.Gumus : MedalMetal.Bronz;
            }
        }

        public string RewardText
        {
            get
            {
                var parts = new List<string>();
                if (Money > 0) parts.Add(SaatOyunu.Core.Money.Format(Money));
                if (Reputation > 0) parts.Add("+" + Reputation + " itibar");
                return string.Join(", ", parts);
            }
        }
    }

    /// <summary>Başarımlar: telefondaki rozet duvarında görünür. Ödüller kasaya ve itibara eklenir.</summary>
    public static class Achievements
    {
        public static readonly IReadOnlyList<AchievementDef> All = new List<AchievementDef>
        {
            new AchievementDef("ilk_satis", "İlk Satış", "İlk saatini sat.", "tag", 100, 1, s => s.stats.watchesSold, 1),
            new AchievementDef("satici_25", "Tezgâhın Ustası", "25 saat sat.", "tag", 1_000, 3, s => s.stats.watchesSold, 25),
            new AchievementDef("satici_100", "Saat Tüccarı", "100 saat sat.", "coin", 5_000, 5, s => s.stats.watchesSold, 100),
            new AchievementDef("satici_500", "Çarşının Efsanesi", "500 saat sat.", "crown", 50_000, 10, s => s.stats.watchesSold, 500),
            new AchievementDef("buyuk_satis", "Büyük Vurgun", "Tek seferde 10.000 TL'lik satış yap.", "coin", 1_000, 2,
                s => s.stats.bestSale, 10_000, true),
            new AchievementDef("dev_satis", "Çeyrek Milyon", "Tek seferde 250.000 TL'lik satış yap.", "crown", 10_000, 5,
                s => s.stats.bestSale, 250_000, true),
            new AchievementDef("sahteci", "Kartal Göz", "Bir sahteciyi yakala.", "search", 300, 2, s => s.stats.fakesCaught, 1),
            new AchievementDef("sahteci_10", "Sahtecilerin Korkusu", "10 sahteci yakala.", "shield", 3_000, 5,
                s => s.stats.fakesCaught, 10),
            new AchievementDef("hirsiz", "Hırsız Avcısı", "Bir hırsızı suçüstü yakala.", "mask", 500, 2, s => s.stats.thievesCaught, 1),
            new AchievementDef("durust", "Dürüst Esnaf", "Çalıntı bir saati polise teslim et.", "shield", 0, 3,
                s => s.stats.policeTurnIns, 1),
            new AchievementDef("sube", "Şube Sahibi", "İkinci dükkânını aç.", "shop", 2_000, 2, s => s.shops.Count, 2),
            new AchievementDef("imparator", "Saat İmparatoru", "Bütün semtlerde dükkân aç.", "crown", 100_000, 20,
                s => s.shops.Count, Districts.All.Count),
            new AchievementDef("fenomen", "Saatgram Fenomeni", "1.000 takipçiye ulaş.", "heart", 1_000, 2, s => s.followers, 1_000),
            new AchievementDef("unlu", "Ünlülerle Dost", "Ünlü bir müşteriyle fotoğraf çektir.", "camera", 1_000, 3,
                s => s.stats.celebrityPhotos, 1),
            new AchievementDef("kusursuz", "Kusursuz Usta", "10 bakımı 3 yıldızla bitir.", "star", 1_500, 3,
                s => s.stats.perfectRepairs, 10),
            new AchievementDef("usta_sinavi", "Ustanın Gözdesi", "Hikmet Usta'nın sınavını 3 yıldızla geç.", "wrench", 0, 3,
                s => s.examsPassed, 1),
            new AchievementDef("defter", "Defter Doldu", "Çıraklık defterine 5 mühür bastır.", "wrench", 5_000, 5, s => s.examsPassed, Contests.SealPage),
            new AchievementDef("kupa", "Şampiyon Tamirci", "Tamirciler Kupası'nda birinci ol.", "trophy", 0, 5,
                s => s.trophies.Exists(t => t.place == 1) ? 1 : 0, 1),
            new AchievementDef("kenan", "Cımbız Büküldü", "Kupada Cımbız Kenan'ı yen.", "trophy", 0, 3,
                s => s.rivals.Exists(r => r.id == "kenan" && r.wins > 0) ? 1 : 0, 1),
            new AchievementDef("marka_gozu", "Marka Gözü", "\"Hangi Marka?\" yayınında birinci ol.", "search", 1_000, 3, s => s.brandWins, 1),
            new AchievementDef("ekran", "Ekranların Saatçisi", "\"Kaç Para Eder?\" yayınında birinci ol.", "play", 1_000, 3, s => s.showWins, 1),
            new AchievementDef("siparis", "Koleksiyoncuların Gözdesi", "5 koleksiyoner siparişi teslim et.", "star", 2_500, 3,
                s => s.stats.ordersDelivered, 5),
            new AchievementDef("hediye", "Hediye Ustası", "10 hediye paketi yap.", "gift", 500, 1, s => s.stats.giftWraps, 10),
            new AchievementDef("hazine", "Hazine Avcısı", "Bit pazarında değerli bir saat bul.", "sparkle", 1_000, 2,
                s => s.stats.gemsFound, 1),
            new AchievementDef("takas", "Takas Ustası", "10 kez takas yap.", "swap", 1_500, 2, s => s.stats.trades, 10),
            new AchievementDef("tam_takim", "Tam Takım", "Kutusu ve garanti belgesi tam 5 markalı saat sat.", "box", 1_000, 2,
                s => s.stats.fullSetsSold, 5),
            new AchievementDef("bayi", "Bayinin Gözdesi", "Yetkili bayiden 5 sipariş teslim al.", "truck", 2_000, 2,
                s => s.stats.dealerOrders, 5),
            new AchievementDef("sergi", "İlk Sergi", "Koleksiyon duvarına ilk saatini as.", "museum", 300, 1, s => s.stats.collected, 1),
            new AchievementDef("muzeci", "Müzeci", "Koleksiyonda 3 set tamamla.", "museum", 10_000, 5, s => s.collectionSets.Count, 3),
            new AchievementDef("sadik", "Sadık Müşteriler", "Geri gelen müşterilerle 10 kez anlaş.", "people", 1_000, 2,
                s => s.stats.regularsServed, 10),
            new AchievementDef("servis_10", "Servis Ustası", "10 servis işini teslim et.", "wrench", 1_500, 2,
                s => s.stats.servicesDone, 10),
            new AchievementDef("dede_saati", "Dedenin Saati", "Dedenin kayıp saatini bul, onar ve müze duvarına as.", "clock", 5_000, 0,
                s => s.heirloomStep >= (int)HeirloomStep.Done ? 1 : 0, 1),
            new AchievementDef("kendi_saatim", "Kendi Saatim", "Kendi logonla yaptığın ilk saati sat.", "wrench", 2_000, 3,
                s => s.craftSold, 1),
            new AchievementDef("marka", "Marka Oldun", "Markanın bilinirliği 100'e ulaşsın.", "sparkle", 25_000, 10,
                s => s.craftFame, Crafting.MaxFame),
            new AchievementDef("mesajla", "Mesajla Ticaret", "Saatgram'da 5 saati mesajla al ya da sat.", "camera", 1_500, 2,
                s => s.stats.socialSales + s.stats.socialBuys, 5),
            new AchievementDef("dizide", "Dizideki Saat", "Kiraladığın saatle bir yapım tutsun.", "camera", 5_000, 3, s => s.stats.filmHits, 1),
            new AchievementDef("toplu", "Seri Üretim", "3 toplu sipariş teslim et.", "box", 20_000, 5, s => s.stats.bulkDelivered, 3),
            new AchievementDef("muzayede", "Çekiç Sende", "Mezat salonunda kendi müzayedeni düzenle.", "gavel", 10_000, 3, s => s.ownAuctions, 1),
            new AchievementDef("kule", "Zamanın Bekçisi", "Şehrin saat kulesini yap.", "clock", 0, 10, s => s.tower != null && s.tower.Done ? 1 : 0, 1),
            new AchievementDef("itibar_300", "Adı Çıkmış Saatçi", "300 itibara ulaş.", "star", 3_000, 0, s => s.reputation, 300),
            new AchievementDef("esnaf_100", "Yüz Günlük Esnaf", "100. güne ulaş.", "calendar", 5_000, 5, s => s.day, 100),
        };

        public static AchievementDef Get(string id)
        {
            foreach (var a in All)
                if (a.Id == id) return a;
            return null;
        }

        /// <summary>Henüz açılmamış ama koşulu sağlanan başarımlar.</summary>
        public static List<AchievementDef> Newly(GameState s)
        {
            var list = new List<AchievementDef>();
            foreach (var a in All)
                if (!s.achievements.Contains(a.Id) && a.Check(s)) list.Add(a);
            return list;
        }
    }
}
