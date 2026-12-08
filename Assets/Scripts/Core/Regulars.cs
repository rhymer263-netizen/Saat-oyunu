using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>Ünlü bir müşteri (uydurma isimler; gerçek kişiler değildir).</summary>
    public sealed class Celebrity
    {
        public readonly string Name;
        public readonly string Title;   // "Dizi oyuncusu"
        public readonly bool Female;
        public readonly int Look;

        public Celebrity(string name, string title, bool female, int look)
        {
            Name = name;
            Title = title;
            Female = female;
            Look = look;
        }

        public string FullName => Title + " " + Name;
    }

    /// <summary>
    /// Müşteri hafızası: adil davrandığın müşteri bir gün yine gelir, seni hatırlar; daha sabırlı ve cömerttir.
    /// Kazıkladığın müşteri ise çevresine anlatır (itibar düşer) ve geri gelirse huysuzdur.
    /// Ayrıca nadiren ünlü bir müşteri gelir: adil fiyata satarsan fotoğraf çekilir (takipçi patlaması), kazık
    /// fiyata satarsan basına yansır (kötü haber).
    /// </summary>
    public static class Regulars
    {
        public const int MaxRemembered = 40;
        public const double ReturnChance = 0.12;   // bir müşterinin hatırlanan biri olma olasılığı
        public const int MinDaysBetween = 5;       // aynı kişi en erken kaç gün sonra döner
        public const int GoodPatience = 2;
        public const int BadPatience = 2;
        public const double GoodWillingness = 0.06;
        public const double BadWillingness = -0.08;
        public const int RipOffReputation = 1;     // kazıklanan müşteri çevresine anlatır

        /// <summary>Alırken: piyasa değerinin bu oranının altı kazık sayılır.</summary>
        public const double RipOffBuyRatio = 0.45;
        /// <summary>Satarken: piyasa değerinin bu katının üstü kazık sayılır.</summary>
        public const double RipOffSellRatio = 1.45;
        /// <summary>Satarken: bu katın altı adil sayılır (müşteri memnun ayrılır).</summary>
        public const double FairSellRatio = 1.3;

        // Ünlü müşteri
        public const double CelebrityChance = 0.04;  // uygun bir günde
        public const int CelebrityMinReputation = 60;
        public const int CelebrityGapDays = 14;
        public const double CelebrityFairRatio = 1.3;
        public const double CelebrityRipOffRatio = 1.45;
        public const int CelebrityPhotoReputation = 5;
        public const int CelebrityPressReputation = 8;

        public static readonly IReadOnlyList<Celebrity> Celebrities = new List<Celebrity>
        {
            new Celebrity("Leyla Saran", "Dizi yıldızı", true, 90210),
            new Celebrity("Tolga Erdener", "Rock şarkıcısı", false, 31415),
            new Celebrity("Barış Kalkanlı", "Milli futbolcu", false, 27182),
            new Celebrity("Defne Aksoylu", "Pop şarkıcısı", true, 16180),
            new Celebrity("Kaan Yeldeğirmen", "Sinema oyuncusu", false, 14142),
            new Celebrity("Ece Toprakçı", "Ünlü şef", true, 17320),
            new Celebrity("Mert Ilgaz", "Stand-up komedyeni", false, 22360),
        };

        public static readonly string[] GoodReturnLines =
        {
            "Geçen sefer sizden almıştım, çok memnun kaldım! Yine geldim.",
            "Beni hatırladınız mı? Size güvendiğim için yine buradayım.",
            "Ustam, geçen seferki gibi temiz iş bekliyorum. Arkadaşlara da sizi anlattım!",
        };

        public static readonly string[] BadReturnLines =
        {
            "Geçen sefer beni kazıkladın. Bu sefer gözüm üstünde!",
            "Yine mi sen... Bu sefer fiyatı ben söylerim.",
            "Geçen seferki fiyatı hâlâ unutmadım. Dikkatli olacağım.",
        };

        public static readonly string[] CelebrityLines =
        {
            "Merhaba! Bir çekim arasında kaçtım. Güzel bir saat arıyorum.",
            "Sizi bir arkadaşım önerdi. Vitrininize bakabilir miyim?",
            "Yarın bir galaya katılacağım, bileğime yakışacak bir saat lazım.",
        };

        /// <summary>Bugün uygunsa ünlü müşterinin kaçıncı müşteri olacağı (-1: gelmez).</summary>
        public static int CelebritySlot(Rng rng, int day, int reputation, int lastCelebrityDay, int customers)
        {
            if (customers <= 1 || reputation < CelebrityMinReputation || day < 10) return -1;
            if (lastCelebrityDay > 0 && day - lastCelebrityDay < CelebrityGapDays) return -1;
            if (!rng.Chance(CelebrityChance)) return -1;
            return rng.NextInt(1, customers);
        }

        /// <summary>Kazık mı? (playerBuys: oyuncu müşteriden aldı)</summary>
        public static bool IsRipOff(bool playerBuys, long price, long marketValue)
        {
            if (marketValue <= 0) return false;
            return playerBuys ? price < marketValue * RipOffBuyRatio : price > marketValue * RipOffSellRatio;
        }

        /// <summary>Adil mi? (müşteri memnun ayrılır)</summary>
        public static bool IsFair(bool playerBuys, long price, long marketValue)
        {
            if (marketValue <= 0) return false;
            return playerBuys ? price >= marketValue * ShopGame.FairPurchaseRatio : price <= marketValue * FairSellRatio;
        }

        /// <summary>Hatırlanan müşteriyi bul ya da ekle; ruh halini günceller.</summary>
        public static void Remember(List<RegularCustomer> list, Customer c, string district, int day, int mood)
        {
            RegularCustomer r = null;
            foreach (var x in list)
                if (x.look == c.Look && x.name == c.Name) r = x;
            if (r == null)
            {
                r = new RegularCustomer { name = c.Name, female = c.Female, look = c.Look, tier = (int)c.Tier, district = district };
                list.Add(r);
                if (list.Count > MaxRemembered) list.RemoveAt(0);
            }
            r.mood = Math.Max(-1, Math.Min(1, mood));
            r.lastDay = day;
            r.visits++;
        }

        /// <summary>Bugün bu semtte geri gelebilecek biri (yoksa null).</summary>
        public static RegularCustomer PickReturning(Rng rng, List<RegularCustomer> list, string district, int day)
        {
            if (list.Count == 0 || !rng.Chance(ReturnChance)) return null;
            var candidates = list.FindAll(r => r.district == district && r.mood != 0 && day - r.lastDay >= MinDaysBetween);
            return candidates.Count == 0 ? null : rng.Pick(candidates);
        }
    }
}
