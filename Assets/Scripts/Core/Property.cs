using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    // Sarı Site: kiralık / satılık dükkân ilanları, ev sahibi ve eleman ilanları.

    public enum EmployeeRole
    {
        Tezgahtar = 0, // şubeyi işletir, pazarlık yapar
        Temizlikci = 1, // dükkânı her akşam temizler
    }

    /// <summary>İşe alınan (ya da ilanda duran) eleman.</summary>
    [Serializable]
    public class Employee
    {
        public int id;
        public string name;
        public bool female;
        public int role;      // EmployeeRole
        public int stars;     // 1..5 (temizlikçide anlamı yok)
        public string shop;   // çalıştığı dükkânın semti (boş: boşta)
        public int hiredDay;
        public int look;      // avatar tohumu

        public EmployeeRole Role => (EmployeeRole)role;
        public bool IsTeller => role == (int)EmployeeRole.Tezgahtar;
    }

    public enum CallKind
    {
        Buy = 0,  // şubeye saat satmak isteyen var: biz alıyoruz
        Sell = 1, // şubedeki saate alıcı çıktı: biz satıyoruz
    }

    public enum CallStatus
    {
        Pending = 0,
        Accepted = 1,
        Rejected = 2,
        AutoAccepted = 3, // telefonu açmadın, eleman kendi karar verdi
        AutoRejected = 4,
    }

    /// <summary>Şubedeki tezgâhtarın büyük bir alış/satış için seni araması.</summary>
    [Serializable]
    public class BranchCall
    {
        public int id;
        public int day;
        public string shop;       // arayan şubenin semti
        public int employeeId;
        public int kind;          // CallKind
        public string modelId;
        public long price;        // karşı tarafın istediği / önerdiği fiyat
        public long trueValue;    // saatin gerçek değeri (oyuncu bilmez)
        public long estimate;     // tezgâhtarın tahmini (yıldızına göre isabetli)
        public bool fake;         // alışta: saat taklit
        public bool suspicious;   // tezgâhtar sahte olduğundan şüpheleniyor
        public int atCustomer;    // aktif dükkânda kaçıncı müşteriden sonra çalar
        public int watchId;       // satışta: şube vitrinindeki saat
        public int condition;     // alışta: getirilen saatin durumu (WatchCondition)
        public int defects;       // alışta: kusurları
        public bool box, papers;  // alışta: kutusu / belgesi
        public long cost;         // satışta: saatin alış fiyatı
        public bool gone;         // satışta: saat o arada şubeden ayrılmış (iş olmadı)
        public bool broke;        // alışta: kasada para yoktu (iş olmadı)
        public int status;        // CallStatus
        public long result;       // kasaya etkisi (+/-)
        public int repDelta;      // itibara etkisi

        public CallKind Kind => (CallKind)kind;
        public CallStatus Status => (CallStatus)status;
        public WatchModel Model => Catalog.Get(modelId);
    }

    /// <summary>Sarı Site'deki bir dükkân ilanı (her hafta fiyatlar biraz oynar).</summary>
    public sealed class ShopListing
    {
        public District District;
        public long WeeklyRent;
        public long Deposit;
        public long BuyPrice;
        public string Landlord;
        public string Title;
    }

    public static class Property
    {
        public const int SaltListing = 40;
        public const int SaltLandlord = 41;
        public const int SaltWeekly = 42;
        public const int SaltCandidates = 43;
        public const int SaltBranch = 44;
        public const int SaltCalls = 45;

        // Kira
        public const double DepositRatio = 0.6;        // depozito = açılış bedelinin %60'ı (ayrılırken geri verilir)
        public const int MinDepositDays = 14;          // açılış bedeli olmayan yerde depozito = 14 günlük kira
        public const double BuyOpenCostRatio = 1.2;    // satın alma = açılış x1.2 + 150 günlük kira
        public const int BuyRentDays = 150;
        public const double WeeklyRaiseMin = 0.015;    // her pazartesi kira %1,5-3,5 artar
        public const double WeeklyRaiseMax = 0.035;
        public const double HikeChance = 0.07;         // ev sahibinin büyük zam istemesi (haftalık)
        public const double HikeMin = 0.20, HikeMax = 0.35;
        public const double HikeSoftened = 0.05;       // reddedince ev sahibi yumuşarsa
        public const double EvictionChance = 0.02;     // haftalık tahliye ihtarı ihtimali
        public const int EvictionMinWeeks = 4;
        public const int NoticeDays = 7;
        public const double FurnitureRefund = 0.4;     // tahliyede eşyalar yarı fiyatına bile gitmez
        public const double SellBackShare = 0.85;      // tapulu dükkânı satınca ilan fiyatının bu kadarı gelir

        // Elemanlar
        public const int MaxStars = 5;
        private static readonly double[] TellerWageRatio = { 0.35, 0.45, 0.55, 0.65, 0.75 };
        private static readonly int[] StarWeights = { 25, 30, 25, 14, 6 };
        public const double CleanerWageRatio = 0.06;
        public const long MinCleanerWage = 60;
        public const int TellerCandidates = 5;
        public const int CleanerCandidates = 2;

        // Şube
        public const double BranchProfitFactor = 1.2;   // yeni şubenin ilk günlerdeki kâr tahmini: şube geliri x1.2 (maaş hariç)
        private static readonly double[] StarSkill = { 0.6, 0.8, 1.0, 1.2, 1.4 };
        private static readonly double[] MistakeChance = { 0.16, 0.11, 0.07, 0.04, 0.02 };
        private static readonly double[] EstimateNoise = { 0.35, 0.25, 0.15, 0.08, 0.04 };
        private static readonly double[] FakeSense = { 0.1, 0.3, 0.5, 0.7, 0.9 };
        public const double CallChance = 0.2;
        public const double CallFakeChance = 0.10;
        public const int MaxBranchRepLoss = 3;

        // Kir
        public const int MaxDirt = 100;
        public const int DirtPerCustomer = 3;
        public const int DirtPerBranchCustomer = 3;
        public const int DirtyLevel = 60;
        public const int FilthyLevel = 85;

        private static readonly string[] Landlords =
        {
            "Hacı Rıza", "Necmi Bey", "Fevziye Hanım", "Kemal Usta", "Sabri Bey", "Nuriye Hanım",
            "Tahsin Bey", "Mürvet Hanım", "Cemal Bey", "Halit Ağa",
        };

        private static readonly string[] Titles =
        {
            "Sahibinden ana cadde üstü dükkân", "Köşe başı, vitrinli dükkân", "Yeni boyalı, bakımlı dükkân",
            "Acil! Sahibinden uygun dükkân", "İşlek sokakta dükkân", "Çarşı içi, yüksek tavanlı dükkân",
        };

        public static int WeekOf(int day) => (day - 1) / 7;
        public static bool IsMonday(int day) => DayEvents.WeekdayIndex(day) == 0;
        public static bool IsSunday(int day) => DayEvents.WeekdayIndex(day) == 6;

        public static long BaseWeeklyRent(District d) => d.DailyRent * 7;

        public static long DepositFor(District d) =>
            Money.RoundNice(Math.Max(d.OpenCost * DepositRatio, d.DailyRent * MinDepositDays));

        public static long BaseBuyPrice(District d) =>
            Money.RoundNice(d.OpenCost * BuyOpenCostRatio + d.DailyRent * BuyRentDays);

        public static string LandlordOf(int seed, string districtId, int salt)
        {
            var rng = Rng.For(seed, Districts.IndexOf(districtId) + 1, SaltLandlord + salt * 7);
            return rng.Pick(Landlords);
        }

        /// <summary>Bu haftanın ilanı (fiyatlar her hafta %10 aşağı / %15 yukarı oynar).</summary>
        public static ShopListing Listing(int seed, int day, District d)
        {
            int week = WeekOf(day);
            var rng = Rng.For(seed, week * 16 + Districts.IndexOf(d.Id), SaltListing);
            double rentF = rng.NextRange(0.9, 1.15);
            double buyF = rng.NextRange(0.9, 1.15);
            return new ShopListing
            {
                District = d,
                WeeklyRent = Money.RoundNice(BaseWeeklyRent(d) * rentF),
                Deposit = DepositFor(d),
                BuyPrice = Money.RoundNice(BaseBuyPrice(d) * buyF),
                Landlord = rng.Pick(Landlords),
                Title = rng.Pick(Titles),
            };
        }

        /// <summary>Ev sahibinden dükkânı satın alma bedeli (kiracıysan depozito düşülür).</summary>
        public static long BuyOutPrice(int seed, int day, ShopState shop)
        {
            long price = Listing(seed, day, shop.District).BuyPrice;
            return Math.Max(0, price - shop.deposit);
        }

        // ---------------------------------------------------------------
        //  Elemanlar

        public static int ClampStars(int s) => Math.Max(1, Math.Min(MaxStars, s));

        public static long Wage(Employee e, District d)
        {
            if (e.role == (int)EmployeeRole.Temizlikci)
                return Money.RoundNice(Math.Max(MinCleanerWage, d.BranchIncome * CleanerWageRatio));
            return Money.RoundNice(d.BranchIncome * TellerWageRatio[ClampStars(e.stars) - 1]);
        }

        public static double Skill(int stars) => StarSkill[ClampStars(stars) - 1];
        public static double Mistake(int stars) => MistakeChance[ClampStars(stars) - 1];
        public static double Noise(int stars) => EstimateNoise[ClampStars(stars) - 1];
        public static double SenseFake(int stars) => FakeSense[ClampStars(stars) - 1];

        public static string StarText(int stars)
        {
            int s = ClampStars(stars);
            return new string('★', s) + new string('☆', MaxStars - s);
        }

        public static string RoleName(EmployeeRole r) => r == EmployeeRole.Tezgahtar ? "Tezgâhtar" : "Temizlikçi";

        /// <summary>Haftanın eleman ilanları: 5 tezgâhtar, 2 temizlikçi.</summary>
        public static List<Employee> Candidates(int seed, int day, ref int nextId)
        {
            var rng = Rng.For(seed, WeekOf(day), SaltCandidates);
            var list = new List<Employee>();
            for (int i = 0; i < TellerCandidates + CleanerCandidates; i++)
            {
                bool teller = i < TellerCandidates;
                bool female = rng.Chance(teller ? 0.45 : 0.6);
                list.Add(new Employee
                {
                    id = nextId++,
                    name = Dialogue.RandomName(rng, female),
                    female = female,
                    role = (int)(teller ? EmployeeRole.Tezgahtar : EmployeeRole.Temizlikci),
                    stars = teller ? rng.WeightedIndex(StarWeights) + 1 : 1 + rng.NextInt(0, 3),
                    look = rng.NextInt(0, 1_000_000),
                });
            }
            return list;
        }

        public static string StarBlurb(int stars)
        {
            switch (ClampStars(stars))
            {
                case 1: return "Yeni başlamış. Saatten pek anlamaz, arada çam devirir.";
                case 2: return "Biraz tecrübesi var ama pazarlıkta yumuşak.";
                case 3: return "İşini bilir, müşteriyle iyi konuşur.";
                case 4: return "Usta satıcı: sahteyi çoğu zaman tanır.";
                default: return "Kapalıçarşı'nın kurdu! Gözü kartal gibi, pazarlıkta yenilmez.";
            }
        }

        // ---------------------------------------------------------------
        //  Kir

        public static int ClampDirt(int d) => Math.Max(0, Math.Min(MaxDirt, d));

        public static int DirtPatience(int dirt) => dirt >= FilthyLevel ? -2 : dirt >= DirtyLevel ? -1 : 0;
        public static double DirtWillingness(int dirt) => dirt >= FilthyLevel ? -0.08 : dirt >= DirtyLevel ? -0.04 : 0;
        public static double DirtCustomers(int dirt) => dirt >= FilthyLevel ? 0.8 : dirt >= DirtyLevel ? 0.9 : 1.0;

        public static string DirtName(int dirt) =>
            dirt >= FilthyLevel ? "Pis" : dirt >= DirtyLevel ? "Kirli" : dirt >= 30 ? "Tozlu" : "Temiz";
    }
}
