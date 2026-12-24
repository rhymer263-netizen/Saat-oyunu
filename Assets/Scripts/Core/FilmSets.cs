using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    public enum FilmStatus
    {
        Offered = 0,  // set sorumlusu bu sabah dükkânda
        Away = 1,     // saat sette
        Returned = 2, // geri geldi
        Lost = 3,     // sette kayboldu, bedeli ödendi
        Declined = 4,
    }

    /// <summary>Bir dizinin / filmin kiraladığı saat.</summary>
    [Serializable]
    public class FilmJob
    {
        public int status;       // FilmStatus
        public int day;          // geldiği gün
        public int days;         // kaç gün sette kalacak
        public string title;     // yapımın adı
        public bool movie;       // film mi (değilse dizi)
        public int role;         // FilmSets.Roles
        public string who;       // set sorumlusunun adı
        public bool female;
        public int look;
        public int category;     // aradıkları tarz (WatchCategory)
        public int minTier;
        public WatchItem watch;  // setteki saat
        public long value;       // kiralandığı günkü değeri
        public long fee;
        public int backDay;      // döneceği gün
        public bool hit;         // yapım tuttu
        public bool scratched;
        public long extra;       // çizik tazminatı ya da kayıp bedeli
        public int resultDay;

        public FilmStatus Status => (FilmStatus)status;
        public WatchCategory Category => (WatchCategory)category;
        public WatchTier MinTier => (WatchTier)minTier;
        public string Kind => movie ? "film" : "dizi";
    }

    /// <summary>
    /// Film setine kiralık saat: nadiren bir sabah set sorumlusu gelir, başrolün kolunda görünecek bir saat ister. Kira
    /// peşindir, saat birkaç gün sette kalır. Çizilmiş dönebilir (tazminatı ödenir), çok nadiren kaybolur (bedeli
    /// fazlasıyla ödenir). Yapım tutarsa saat "dizideki saat" olur ve değeri kalıcı artar.
    /// </summary>
    public static class FilmSets
    {
        public const int FirstDay = 14;
        public const int MinReputation = 40;
        public const long MinValue = 500;              // kamerada ucuz saat görünmez
        public const int GapMin = 20, GapMax = 34;     // iki teklif arası gün
        public const double DailyChance = 0.42;        // günü gelince her sabah gelme ihtimali
        public const double DailyRate = 0.02;          // günlük kira: saatin değerinin %2'si
        public const double FitBonus = 1.35;           // aradıkları tarzsa kira artar
        public const double LostChance = 0.04, ScratchChance = 0.3, HitChance = 0.35;
        public const double LostPay = 1.25;            // kaybolursa değerinin bu katı ödenir
        public const double ScratchPay = 0.05;
        public const int FameMin = 15, FameMax = 30;
        public const int HitReputation = 3;

        public static readonly string[] Titles =
        {
            "Akrep ile Yelkovan", "Kayıp Dakikalar", "Kırık Kadran", "Köprüdeki Yabancı", "Gümüş Kordon", "Zamanın Gölgesi",
            "Son Tramvay", "Çarşıda Bir Gece", "Yarım Kalan Hesap", "Martıların Sustuğu Gün", "Eski Mahalle", "Büyük Vurgun Gecesi",
        };

        public static readonly string[] Roles = { "başrol", "kötü adam", "zengin iş insanı", "emekli komiser", "gizemli koleksiyoner" };

        /// <summary>Rolün tamlayan hâli: "başrolün", "kötü adamın"...</summary>
        private static readonly string[] RoleOf = { "başrolün", "kötü adamın", "zengin iş insanının", "emekli komiserin", "gizemli koleksiyonerin" };

        public static string Ask(FilmJob j)
        {
            int r = Math.Max(0, Math.Min(Roles.Length - 1, j.role));
            string kind = j.movie ? "filminin" : "dizisinin";
            switch ((j.look & 0x7fffffff) % 3)
            {
                case 0:
                    return "Merhaba! \"" + j.title + "\" " + kind + " setinden geliyorum. Yakın çekimde " + RoleOf[r] +
                           " kolunda parlayacak bir saat lazım. " + j.days + " günlüğüne kiralar mısın?";
                case 1:
                    return "Selam! \"" + j.title + "\" " + kind + " aksesuarlarına bakıyorum. " + Capital(RoleOf[r]) + " saati eksik kaldı. " +
                           j.days + " gün bizde kalsa olur mu?";
                default:
                    return "\"" + j.title + "\" " + kind + " ekibindenim. Senaryoda saat var, bizde yok! " + Capital(Roles[r]) +
                           " için " + j.days + " günlüğüne bir saat kiralasak?";
            }
        }

        private static string Capital(string s) => s.Length == 0 ? s : (s[0] == 'i' ? "İ" : char.ToUpperInvariant(s[0]).ToString()) + s.Substring(1);

        /// <summary>Bu saat sete gidebilir mi: çalışan, sahte olduğu bilinmeyen, istenen sınıfta.</summary>
        public static bool Suits(FilmJob j, WatchItem w) =>
            j != null && w != null && w.Model != null && !w.IsBroken && !w.KnownFake && (int)w.Model.Tier >= j.minTier && w.MarketValue >= MinValue;

        public static bool Fits(FilmJob j, WatchItem w) => w != null && Trends.Matches(w.Model, j.Category);

        /// <summary>Kira (peşin): günlük değerin %2'si, aradıkları tarzsa fazlası.</summary>
        public static long Fee(FilmJob j, WatchItem w, long value) =>
            Math.Max(50, Money.RoundNice(value * DailyRate * j.days * (Fits(j, w) ? FitBonus : 1.0)));
    }
}
