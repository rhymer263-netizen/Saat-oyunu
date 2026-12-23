using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>Kendi müzayedende bir turda olan şey.</summary>
    public enum OwnBeat
    {
        None = 0,
        Bid = 1,       // yeni teklif
        Silence = 2,   // kimse artırmadı
        Withdraw = 3,  // öndeki vazgeçti, fiyat bir önceki teklife düştü
    }

    /// <summary>Kendi müzayedende satışa çıkan bir saat.</summary>
    public sealed class OwnLot
    {
        public int WatchId;
        public WatchItem Watch;
        public long Value;           // bugünkü değeri
        public long OpenPrice;
        public long Step;
        internal long Max;           // salonun çıkacağı en yüksek fiyat (gizli)
        public readonly List<AuctionBid> Bids = new List<AuctionBid>();
        public int Silence;          // art arda sessiz tur
        public bool StoryTold;
        public bool Done;
        public bool Sold;
        public long Price => Bids.Count == 0 ? 0 : Bids[Bids.Count - 1].Amount;
        public string Leader => Bids.Count == 0 ? null : Bids[Bids.Count - 1].Name;
        public long Net;
    }

    /// <summary>
    /// Senin müzayeden: saatlerin sırayla kürsüye çıkar, salondakiler artırır, çekiç sende. Erken vurursan para masada
    /// kalır, çok beklersen öndeki alıcı soğuyup vazgeçebilir.
    /// </summary>
    public sealed class OwnAuction
    {
        internal readonly Rng Rng;
        public readonly List<OwnLot> Lots = new List<OwnLot>();
        /// <summary>Salondaki alıcılar (koltuk sırasıyla).</summary>
        public readonly List<HallPerson> Crowd = new List<HallPerson>();
        public int Index { get; internal set; }
        public bool Finished { get; internal set; }
        public int Reputation { get; internal set; }

        internal OwnAuction(Rng rng) { Rng = rng; }

        public OwnLot Current => Index >= 0 && Index < Lots.Count ? Lots[Index] : null;

        public long Total { get { long t = 0; foreach (var l in Lots) if (l.Sold) t += l.Price; return t; } }
        public long Net { get { long t = 0; foreach (var l in Lots) if (l.Sold) t += l.Net; return t; } }
        public long Profit { get { long t = 0; foreach (var l in Lots) if (l.Sold) t += l.Net - l.Watch.purchasePrice; return t; } }
        public int SoldCount { get { int n = 0; foreach (var l in Lots) if (l.Sold) n++; return n; } }
    }

    /// <summary>Mezat salonunun müdavimi: adı, görünüşü ve pankart numarası.</summary>
    public sealed class HallPerson
    {
        public readonly string Name;
        public readonly bool Female;
        public readonly int Look;
        public readonly Persona Persona;
        public readonly int Paddle;

        public HallPerson(string name, bool female, int look, Persona persona, int paddle)
        {
            Name = name;
            Female = female;
            Look = look;
            Persona = persona;
            Paddle = paddle;
        }
    }

    /// <summary>
    /// Mezat salonu: her pazar açılır. Çıkan saatler ekspertizli, temiz ve çoğu kutulu belgelidir; son parça hikâyeli bir
    /// saattir (ünlü birinin). Rakipler de ne aldığını bilir, o yüzden ucuza kapatmak zordur: salonun çekiciliği iyi saat
    /// bulmaktır, kolay para değil. İtibarı yüksek saatçi aynı salonda kendi müzayedesini düzenleyebilir; salon satışlardan
    /// pay alır.
    /// </summary>
    public static class AuctionHall
    {
        public const string Name = "Çınaraltı Mezat Salonu";
        public const string HostName = "Müzeyyen Hanım";  // mezatı yöneten
        public const int HostLook = 4242;
        public const int LotCount = 5;

        public const int OwnReputation = 1200;      // kendi müzayeden için gereken itibar
        public const double HallShare = 0.20;       // salonun payı
        public const int OwnMin = 3, OwnMax = 6;   // müzayedede saat sayısı
        public const int OwnEveryDays = 14;        // iki müzayede arası en az gün
        public const int SilenceRisk = 3;          // bu kadar sessiz turdan sonra öndeki vazgeçebilir
        public const double WithdrawChance = 0.4;

        public static readonly HallPerson[] People =
        {
            new HallPerson("Feridun Bey", false, 118, Persona.IsInsani, 7),
            new HallPerson("Nermin Hanım", true, 2203, Persona.Siradan, 12),
            new HallPerson("Kaptan Cemal", false, 640, Persona.Emekli, 21),
            new HallPerson("Melike Hanım", true, 913, Persona.IsInsani, 34),
            new HallPerson("Doktor Haldun", false, 77, Persona.Doktor, 41),
            new HallPerson("Ressam Lale", true, 4110, Persona.Sanatci, 5),
            new HallPerson("Mr. Whitby", false, 3051, Persona.Turist, 18),
            new HallPerson("Antikacı Sabri", false, 552, Persona.Esnaf, 9),
            new HallPerson("Şükran Teyze", true, 1290, Persona.Teyze, 27),
            new HallPerson("Rıfkı Bey", false, 2718, Persona.Emekli, 30),
        };

        public static HallPerson Person(string name)
        {
            foreach (var p in People) if (p.Name == name) return p;
            return null;
        }

        private static readonly string[] Stories =
        {
            "Bir Yeşilçam jönü bu saati bütün galalarda takmış.",
            "Boğaz hattında kırk yıl çalışan bir vapur kaptanından.",
            "Ünlü bir plak yapımcısının ilk altın plağında kolundaymış.",
            "Bir opera sanatçısının sahne saatiydi.",
            "Dünya turu yapan bir yelkencinin saati.",
            "Eski bir büyükelçinin özel koleksiyonundan.",
            "Rallide üç kupa kazanan bir pilotun saatiydi.",
        };

        /// <summary>Bu pazarın saatleri: beş parça, sonuncusu hikâyeli.</summary>
        public static List<AuctionLot> Generate(Rng rng, IReadOnlyList<int> tierWeights, int maxTier)
        {
            maxTier = Catalog.ClampTier(maxTier);
            // Semtin dağılımı bir sınıf yukarı kayar (en fazla dükkânın satabildiği sınıfa kadar).
            var weights = new int[Catalog.TierCount];
            for (int t = 0; t < tierWeights.Count && t < weights.Length; t++)
            {
                int up = Math.Min(maxTier, t + 1), same = Math.Min(maxTier, t);
                weights[same] += tierWeights[t] * 2;
                weights[up] += tierWeights[t] * 3;
            }
            var lots = new List<AuctionLot>();
            var used = new HashSet<string>();
            for (int i = 0; i < LotCount; i++)
            {
                bool star = i == LotCount - 1;
                var tier = (WatchTier)(star ? maxTier : rng.WeightedIndex(weights));
                var model = rng.Pick(Catalog.ModelsOfTier(tier));
                for (int k = 0; k < 6 && used.Contains(model.Id); k++) model = rng.Pick(Catalog.ModelsOfTier(tier));
                used.Add(model.Id);
                var condition = star ? (rng.Chance(0.5) ? WatchCondition.Sifir : WatchCondition.CokIyi)
                    : (WatchCondition)rng.WeightedIndex(new[] { 0, 8, 34, 38, 20 });
                bool brand = FullSet.Applies(model);
                var lot = new AuctionLot
                {
                    modelId = model.Id,
                    condition = (int)condition,
                    defects = !star && condition != WatchCondition.Sifir && rng.Chance(0.12) ? (int)WatchDefect.Kirli : 0,
                    seller = rng.NextInt(0, Auctions.Nicknames.Length),
                    fullBox = brand && (star || rng.Chance(0.65)),
                    papers = brand && (star || rng.Chance(0.55)),
                };
                if (star)
                {
                    lot.fame = rng.NextInt(10, 21);
                    lot.story = rng.Pick(Stories);
                }
                lot.startPrice = Money.RoundNice(lot.MarketValue * rng.NextRange(0.45, 0.6));
                lots.Add(lot);
            }
            // Ucuzdan pahalıya; hikâyeli parça hep son.
            var last = lots[lots.Count - 1];
            lots.RemoveAt(lots.Count - 1);
            lots.Sort((a, b) => a.MarketValue.CompareTo(b.MarketValue));
            lots.Add(last);
            return lots;
        }
    }
}
