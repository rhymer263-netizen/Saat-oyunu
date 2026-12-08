using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>Bir başarım (rozet): koşulu sağlanınca açılır, küçük bir ödül verir.</summary>
    public sealed class AchievementDef
    {
        public readonly string Id;
        public readonly string Name;
        public readonly string Description;
        public readonly string Icon;
        public readonly long Money;
        public readonly int Reputation;
        internal readonly Func<GameState, bool> Check;

        public AchievementDef(string id, string name, string description, string icon, long money, int reputation,
            Func<GameState, bool> check)
        {
            Id = id;
            Name = name;
            Description = description;
            Icon = icon;
            Money = money;
            Reputation = reputation;
            Check = check;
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
            new AchievementDef("ilk_satis", "İlk Satış", "İlk saatini sat.", "tag", 100, 1, s => s.stats.watchesSold >= 1),
            new AchievementDef("satici_25", "Tezgâhın Ustası", "25 saat sat.", "tag", 1_000, 3, s => s.stats.watchesSold >= 25),
            new AchievementDef("satici_100", "Saat Tüccarı", "100 saat sat.", "coin", 5_000, 5, s => s.stats.watchesSold >= 100),
            new AchievementDef("satici_500", "Çarşının Efsanesi", "500 saat sat.", "crown", 50_000, 10, s => s.stats.watchesSold >= 500),
            new AchievementDef("buyuk_satis", "Büyük Vurgun", "Tek seferde 10.000 TL'lik satış yap.", "coin", 1_000, 2,
                s => s.stats.bestSale >= 10_000),
            new AchievementDef("dev_satis", "Çeyrek Milyon", "Tek seferde 250.000 TL'lik satış yap.", "crown", 10_000, 5,
                s => s.stats.bestSale >= 250_000),
            new AchievementDef("sahteci", "Kartal Göz", "Bir sahteciyi yakala.", "search", 300, 2, s => s.stats.fakesCaught >= 1),
            new AchievementDef("sahteci_10", "Sahtecilerin Korkusu", "10 sahteci yakala.", "shield", 3_000, 5,
                s => s.stats.fakesCaught >= 10),
            new AchievementDef("hirsiz", "Hırsız Avcısı", "Bir hırsızı suçüstü yakala.", "mask", 500, 2, s => s.stats.thievesCaught >= 1),
            new AchievementDef("durust", "Dürüst Esnaf", "Çalıntı bir saati polise teslim et.", "shield", 0, 3,
                s => s.stats.policeTurnIns >= 1),
            new AchievementDef("sube", "Şube Sahibi", "İkinci dükkânını aç.", "shop", 2_000, 2, s => s.shops.Count >= 2),
            new AchievementDef("imparator", "Saat İmparatoru", "Bütün semtlerde dükkân aç.", "crown", 100_000, 20,
                s => s.shops.Count >= Districts.All.Count),
            new AchievementDef("fenomen", "Saatgram Fenomeni", "1.000 takipçiye ulaş.", "heart", 1_000, 2, s => s.followers >= 1_000),
            new AchievementDef("unlu", "Ünlülerle Dost", "Ünlü bir müşteriyle fotoğraf çektir.", "camera", 1_000, 3,
                s => s.stats.celebrityPhotos >= 1),
            new AchievementDef("kusursuz", "Kusursuz Usta", "10 bakımı 3 yıldızla bitir.", "star", 1_500, 3,
                s => s.stats.perfectRepairs >= 10),
            new AchievementDef("usta_sinavi", "Ustanın Gözdesi", "Hikmet Usta'nın sınavını 3 yıldızla geç.", "wrench", 0, 3,
                s => s.examsPassed >= 1),
            new AchievementDef("kupa", "Şampiyon Tamirci", "Tamirci yarışmasında birinci ol.", "trophy", 0, 5,
                s => s.trophies.Exists(t => t.place == 1)),
            new AchievementDef("siparis", "Koleksiyoncuların Gözdesi", "5 koleksiyoner siparişi teslim et.", "star", 2_500, 3,
                s => s.stats.ordersDelivered >= 5),
            new AchievementDef("hediye", "Hediye Ustası", "10 hediye paketi yap.", "gift", 500, 1, s => s.stats.giftWraps >= 10),
            new AchievementDef("hazine", "Hazine Avcısı", "Bit pazarında değerli bir saat bul.", "sparkle", 1_000, 2,
                s => s.stats.gemsFound >= 1),
            new AchievementDef("takas", "Takas Ustası", "10 kez takas yap.", "swap", 1_500, 2, s => s.stats.trades >= 10),
            new AchievementDef("tam_takim", "Tam Takım", "Kutusu ve garanti belgesi tam 5 markalı saat sat.", "box", 1_000, 2,
                s => s.stats.fullSetsSold >= 5),
            new AchievementDef("bayi", "Bayinin Gözdesi", "Yetkili bayiden 5 sipariş teslim al.", "truck", 2_000, 2,
                s => s.stats.dealerOrders >= 5),
            new AchievementDef("sergi", "İlk Sergi", "Koleksiyon duvarına ilk saatini as.", "museum", 300, 1, s => s.stats.collected >= 1),
            new AchievementDef("muzeci", "Müzeci", "Koleksiyonda 3 set tamamla.", "museum", 10_000, 5, s => s.collectionSets.Count >= 3),
            new AchievementDef("sadik", "Sadık Müşteriler", "Geri gelen müşterilerle 10 kez anlaş.", "people", 1_000, 2,
                s => s.stats.regularsServed >= 10),
            new AchievementDef("itibar_300", "Adı Çıkmış Saatçi", "300 itibara ulaş.", "star", 3_000, 0, s => s.reputation >= 300),
            new AchievementDef("esnaf_100", "Yüz Günlük Esnaf", "100. güne ulaş.", "calendar", 5_000, 5, s => s.day >= 100),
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
