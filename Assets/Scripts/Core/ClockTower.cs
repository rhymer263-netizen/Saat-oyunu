using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    public enum TowerStage
    {
        None = 0,      // başkan henüz uğramadı
        Offered = 1,   // başkan teklif etti, cevap bekliyor (tekrar uğrar)
        Design = 2,    // kabul ettin: kuleyi tasarla
        Casting = 3,   // fabrikada çarklar ve çan dökülüyor (hepsi soğuyunca makine kurulur)
        Building = 4,  // meydanda inşaat
        Opening = 5,   // kule bitti, açılış günü
        Done = 6,      // kule çalışıyor
    }

    /// <summary>Tasarımda seçilen bölümler.</summary>
    public enum TowerPart
    {
        Govde = 0,
        Boy = 1,
        Cati = 2,
        Kadran = 3,
        Ibre = 4,
        Susleme = 5,
        Melodi = 6,
    }

    public sealed class TowerOption
    {
        public readonly string Name;
        public readonly long Cost;     // senin payın (yarısını belediye öder)
        public readonly uint Color;    // seçicideki renk noktası

        public TowerOption(string name, long cost, uint color)
        {
            Name = name;
            Cost = cost;
            Color = color;
        }
    }

    [Serializable]
    public class TowerState
    {
        public int stage;                     // TowerStage
        public int visitDay;                  // başkanın dükkâna geleceği gün (0: planlanmadı)
        public int[] choice = new int[ClockTower.PartCount]; // TowerPart -> seçenek
        public string name;                   // kulenin adı
        public int[] cast = new int[ClockTower.CastCount];    // dökülen parçanın yıldızı (0: dökülmedi)
        public int[] castDay = new int[ClockTower.CastCount]; // döküldüğü gün (ertesi gün soğur)
        public int readyDay;                  // inşaatın biteceği gün
        public int openedDay;                 // açılış günü
        public long spent;                    // harcadığın para

        public TowerStage Stage => (TowerStage)stage;
        public bool Started => stage >= (int)TowerStage.Design;
        public bool Done => stage == (int)TowerStage.Done;

        public int Choice(TowerPart part) => choice[(int)part];

        public int Stars { get { int n = 0; foreach (int s in cast) n += s; return n; } }

        public void Normalize()
        {
            if (stage < 0 || stage > (int)TowerStage.Done) stage = 0;
            choice = Fix(choice, ClockTower.PartCount);
            for (int i = 0; i < choice.Length; i++)
                choice[i] = Math.Max(0, Math.Min(ClockTower.Options[i].Length - 1, choice[i]));
            cast = Fix(cast, ClockTower.CastCount);
            castDay = Fix(castDay, ClockTower.CastCount);
            for (int i = 0; i < cast.Length; i++) cast[i] = Math.Max(0, Math.Min(3, cast[i]));
            if (spent < 0) spent = 0;
            name = ClockTower.CleanName(name);
        }

        private static int[] Fix(int[] a, int n)
        {
            if (a != null && a.Length == n) return a;
            var b = new int[n];
            if (a != null) Array.Copy(a, b, Math.Min(a.Length, n));
            return b;
        }
    }

    /// <summary>
    /// Saat kulesi: Nişantaşı'nda dükkânı ve fabrikası olan saatçiye belediye başkanı gelir, meydana bir saat kulesi ister.
    /// Kuleyi sen tasarlarsın (gövde, boy, çatı, kadran, ibre, süsleme, melodi), fabrikada üç büyük çarkı ve çanı
    /// dökersin, makineyi kurarsın; birkaç gün inşaattan sonra açılışı yaparsın. Kule haritada kalır, çalışır, saat başı
    /// çalar; şehre gelenler dükkânlarına da uğrar.
    /// </summary>
    public static class ClockTower
    {
        public const string MayorName = "Orhan Bey";
        public const string MayorTitle = "Belediye Başkanı";
        public const int MayorLook = 1073;       // gümüş saç ve bıyık, lacivert takım (Persona.Emekli ile)
        public const int PartCount = 7;
        public const int CastCount = 4;
        public const int MoldsPerDay = 2;          // fabrikada günde iki kalıp dökülür
        public const int FirstVisitWait = 2;       // koşullar sağlanınca başkanın gelmesi
        public const int VisitGap = 5;             // "sonra" dersen kaç gün sonra yine gelir
        public const int ExtraCustomers = 2;       // açılıştan sonra çalıştığın dükkâna günde fazladan müşteri
        public const int SundayReputation = 3;     // her pazar meydandaki kalabalıktan
        public const int MaxNameLength = 22;
        public const string DefaultName = "Meydan Saat Kulesi";

        public static readonly string[] PartNames = { "Gövde", "Boy", "Çatı", "Kadran", "Akrep-yelkovan", "Süsleme", "Melodi" };
        public static readonly string[] PartIcons = { "home", "arrowup", "crown", "clock", "clock", "sparkle", "heart" };

        public static readonly TowerOption[][] Options =
        {
            new[]
            {
                new TowerOption("Kesme taş", 6_000_000, 0xCDB892), new TowerOption("Kırmızı tuğla", 3_500_000, 0xA9543E),
                new TowerOption("Beyaz mermer", 14_000_000, 0xEDEAE2), new TowerOption("Çelik ve cam", 10_000_000, 0x5F7F92),
            },
            new[]
            {
                new TowerOption("Alçak", 0, 0x8A7A5A), new TowerOption("Orta", 2_500_000, 0xA8925E), new TowerOption("Yüksek", 6_000_000, 0xD0A84E),
            },
            new[]
            {
                new TowerOption("Kurşun kubbe", 2_000_000, 0x6E7F86), new TowerOption("Sivri külah", 1_500_000, 0x4E6E5A),
                new TowerOption("Altın kubbe", 8_000_000, 0xE0B040), new TowerOption("Açık çan köşkü", 3_000_000, 0xB08A5A),
            },
            new[]
            {
                new TowerOption("Beyaz, Romen rakamlı", 1_000_000, 0xF4EFE0), new TowerOption("Siyah", 1_200_000, 0x26262C),
                new TowerOption("Mavi çini", 3_000_000, 0x2D6CA8), new TowerOption("Işıklı cam", 5_000_000, 0xFFE3A0),
            },
            new[]
            {
                new TowerOption("Siyah", 300_000, 0x222222), new TowerOption("Altın", 2_000_000, 0xE0B040), new TowerOption("Kırmızı", 400_000, 0xC23B2E),
            },
            new[]
            {
                new TowerOption("Bronz", 500_000, 0x9A6A3A), new TowerOption("Altın yaldız", 4_000_000, 0xE6BE55), new TowerOption("Bakır yeşili", 800_000, 0x5FA08A),
            },
            new[]
            {
                new TowerOption("Klasik çan", 0, 0xC9A45C), new TowerOption("Boğaz havası", 0, 0x3E8FB0), new TowerOption("Neşeli zil", 0, 0xE58A4E),
            },
        };

        public static readonly string[] CastNames = { "Ana çark", "Orta çark", "Küçük çark", "Çan" };
        /// <summary>Bir dökümün metali.</summary>
        public static readonly long[] CastCosts = { 400_000, 250_000, 150_000, 500_000 };

        /// <summary>Seçilen tasarımın sana maliyeti (yarısını belediye öder).</summary>
        public static long Cost(int[] choice)
        {
            long sum = 0;
            for (int i = 0; i < PartCount && i < choice.Length; i++) sum += Options[i][Math.Max(0, Math.Min(Options[i].Length - 1, choice[i]))].Cost;
            return sum;
        }

        /// <summary>İnşaat kaç gün sürer (boyuna göre)?</summary>
        public static int BuildDays(int[] choice) => 3 + Math.Max(0, Math.Min(2, choice[(int)TowerPart.Boy]));

        /// <summary>Açılışta kazanılan itibar: tasarımın görkemi ve makinenin doğruluğu.</summary>
        public static int OpeningReputation(TowerState t) =>
            25 + (int)Math.Min(40, Cost(t.choice) / 1_000_000) + t.Stars * 2;

        /// <summary>Makinenin doğruluğu (dökümlerin yıldızlarına göre).</summary>
        public static string Accuracy(int stars) =>
            stars >= CastCount * 3 ? "saniyesi şaşmaz" : stars >= 9 ? "haftada bir saniye şaşar" : stars >= 6 ? "günde bir saniye şaşar" : "günde birkaç saniye şaşar";

        public static string CleanName(string s)
        {
            if (string.IsNullOrEmpty(s)) return null;
            var sb = new System.Text.StringBuilder();
            foreach (char c in s.Trim())
            {
                if (char.IsControl(c) || c == '<' || c == '>' || char.IsSurrogate(c)) continue;
                sb.Append(c);
                if (sb.Length >= MaxNameLength) break;
            }
            string t = sb.ToString().Trim();
            return t.Length == 0 ? null : t;
        }

        public static readonly string[] FirstWords =
        {
            "Selamlar usta! Şehrin en büyük saatçisi sensin, meydanımızın da bir saate ihtiyacı var. Bize bir saat kulesi yapar mısın? " +
            "Masrafın yarısı belediyeden. Nasıl olacağına sen karar ver.",
            "Yine ben! Meydan hâlâ saatsiz, herkes telefonuna bakıyor. Şu kuleyi yapalım mı? Yarısını belediye öder, tasarım senden.",
        };
    }

    // ------------------------------------------------------------------
    //  Döküm: potadan kalıba erimiş metal
    // ------------------------------------------------------------------

    /// <summary>
    /// Döküm oyununun kuralları (saf): potayı eğdikçe metal akar, kalıp dolar. Çizgide durmak gerekir; pota doğrulunca akış
    /// birden kesilmez, biraz daha damlar. Metal akmadan beklerse soğur: rengi koyulaşır, kalite düşer.
    /// </summary>
    public sealed class CastingPour
    {
        public const double Target = 0.9;         // kalıptaki çizgi
        public const double Overflow = 1.0;
        public const double TiltUp = 1.6, TiltDown = 2.4; // saniyede eğilme / doğrulma
        public const double PourStart = 0.25;     // bu eğimden sonra metal akar
        public const double CoolPerSecond = 0.035;

        private readonly double _flow;            // tam eğimde saniyede dolan oran (küçük kalıp çabuk dolar)

        public double Tilt { get; private set; }  // 0..1
        public double Fill { get; private set; }  // 0..1.1
        public double Heat { get; private set; } = 1.0;
        public double Stream { get; private set; } // şu anki akış (0..1)
        public bool Started { get; private set; }
        public bool Finished { get; private set; }
        private double _idle;

        public CastingPour(int piece)
        {
            double[] flows = { 0.2, 0.27, 0.36, 0.23 };
            _flow = flows[Math.Max(0, Math.Min(flows.Length - 1, piece))];
        }

        public void Step(double dt, bool holding)
        {
            if (Finished || dt <= 0) return;
            Tilt = Math.Max(0, Math.Min(1, Tilt + (holding ? TiltUp : -TiltDown) * dt));
            Stream = Tilt <= PourStart ? 0 : (Tilt - PourStart) / (1 - PourStart);
            if (Stream > 0) { Started = true; _idle = 0; }
            Fill += Stream * _flow * dt;
            if (Started) Heat = Math.Max(0, Heat - CoolPerSecond * dt);
            if (Fill >= Overflow + 0.06) { Fill = Overflow + 0.06; Finish(); return; }
            if (!Started || holding || Stream > 0) return;
            _idle += dt;
            if (_idle > 0.9 && Fill > 0.45) Finish(); // elini çekti, damla da bitti
        }

        private void Finish() { Finished = true; Tilt = 0; Stream = 0; }

        /// <summary>Çizgiye yakınlık ve metalin sıcaklığı: 1-3 yıldız.</summary>
        public int Stars
        {
            get
            {
                double off = Math.Abs(Fill - Target);
                int s = off <= 0.03 ? 3 : off <= 0.075 ? 2 : 1;
                if (Heat < 0.45) s--;
                return Math.Max(1, s);
            }
        }

        public string Verdict => Fill >= Overflow ? "Taştı! Kenarı törpülenecek." : Fill < Target - 0.075 ? "Kalıp eksik kaldı."
            : Stars == 3 ? "Kusursuz döküm!" : Stars == 2 ? "Güzel oldu." : "İdare eder.";
    }

    // ------------------------------------------------------------------
    //  Makine: çarkları millere diz
    // ------------------------------------------------------------------

    /// <summary>
    /// Kulenin makinesi: üç mil var, her çark tek bir mile uyar (dişler birbirini tutsun diye). Hepsi doğru yerdeyken kol
    /// çevrilir ve makine döner.
    /// </summary>
    public static class TowerMovement
    {
        /// <summary>Çark yarıçapları (birim), büyükten küçüğe.</summary>
        public static readonly double[] Radii = { 210, 140, 92 };
        /// <summary>Millerin yeri (panonun ortasına göre, y yukarı): komşu çarklar tam diş dişe gelir.</summary>
        public static readonly double[] AxleX = { -150, 176, 318 };
        public static readonly double[] AxleY = { -120, -6, 176 };
        /// <summary>Karışık verilen miller: panoda i. mile hangi çark uyar.</summary>
        public static readonly int[] Fits = { 0, 1, 2 };

        /// <summary>Dönüş hızı (ana çarka göre): küçük çark hızlı ve ters yönde.</summary>
        public static double Ratio(int gear) => (gear % 2 == 0 ? 1 : -1) * Radii[0] / Radii[gear];
    }
}
