using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    public enum TowerStage
    {
        None = 0,      // başkan henüz uğramadı
        Offered = 1,   // başkan teklif etti, cevap bekliyor (tekrar uğrar)
        Design = 2,    // kabul ettin: kuleyi tasarla
        Casting = 3,   // atölye: çan dökülür, kadran birleştirilir
        Building = 4,  // meydan: vinçle kat kat dizilir, sonra makine kurulur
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
        Susleme = 4,
        Melodi = 5,
        Renk = 6,      // gövdenin rengi (her gövdenin kendi renkleri var: ClockTower.Colors)
        Cephe = 7,     // begonvil, flamalar, ışıklar, çiçekler
        Isik = 8,      // gece projektörlerin rengi
        Meydan = 9,    // kulenin çevresi
    }

    /// <summary>Kulede oyuncunun elleriyle yaptığı işler (sırayla).</summary>
    public enum TowerJob
    {
        Can = 0,
        Kadran = 1,
        Insaat = 2,
        Makine = 3,
    }

    public sealed class TowerOption
    {
        public readonly string Name;
        public readonly long Cost;     // senin payın (yarısını belediye öder)

        public TowerOption(string name, long cost)
        {
            Name = name;
            Cost = cost;
        }
    }

    [Serializable]
    public class TowerState
    {
        public int stage;                     // TowerStage
        public int visitDay;                  // başkanın dükkâna geleceği gün (0: planlanmadı)
        public int[] choice = new int[ClockTower.PartCount]; // TowerPart -> seçenek
        public string name;                   // kulenin adı
        public int[] cast = new int[ClockTower.JobCount];     // TowerJob -> yıldız (0: yapılmadı)
        public int readyDay;                  // vincin geleceği gün; makine kurulunca açılış günü
        public int openedDay;                 // açılış günü
        public long spent;                    // harcadığın para
        public string tune;                   // kendi besten: ClockTower.TuneSteps vuruş, her biri 0 (sus) ya da 1-7 (çan)
        public int flow;                      // 0: eski görev düzeninden kalma kayıt (üç çark, dört döküm)

        public TowerStage Stage => (TowerStage)stage;
        public bool Started => stage >= (int)TowerStage.Design;
        public bool Done => stage == (int)TowerStage.Done;

        public int Choice(TowerPart part) => choice[(int)part];
        public int StarsOf(TowerJob job) => cast[(int)job];

        public int Stars { get { int n = 0; foreach (int s in cast) n += s; return n; } }

        public void Normalize()
        {
            if (stage < 0 || stage > (int)TowerStage.Done) stage = 0;
            if (choice != null && choice.Length == 7) // eski kayıt: kaldırılan figür seçimi (5. sıra) atlanır
                choice = new[] { choice[0], choice[1], choice[2], choice[3], choice[5], choice[6] };
            choice = Fix(choice, ClockTower.PartCount);
            for (int i = 0; i < choice.Length; i++)
                choice[i] = Math.Max(0, Math.Min(ClockTower.Options[i].Length - 1, choice[i]));
            cast = Fix(cast, ClockTower.JobCount);
            for (int i = 0; i < cast.Length; i++) cast[i] = Math.Max(0, Math.Min(3, cast[i]));
            if (flow < 1)
            {
                // Eski düzende yarım kalan görev: dökümdeyse atölyeden, inşaattaysa vinçten sürer.
                if (Stage == TowerStage.Casting) cast = new int[ClockTower.JobCount];
                if (Stage == TowerStage.Building)
                {
                    cast[0] = cast[1] = 3;
                    cast[2] = cast[3] = 0;
                    readyDay = 0;
                }
                flow = 1;
            }
            if (spent < 0) spent = 0;
            name = ClockTower.CleanName(name);
            tune = ClockTower.CleanTune(tune);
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
    /// Kuleyi sen tasarlarsın (gövde, boy, çatı, kadran, renk, süsler, gece ışığı, meydan, melodi), çanını dökersin, kadranını birleştirirsin;
    /// ertesi gün vinçle kat kat dizersin, makinesini kurarsın; sonraki gün örtüsünü indirip açılışı yaparsın. Kule haritada
    /// kalır, gerçek saati gösterir, saat başı çalar; şehre gelenler dükkânlarına da uğrar.
    /// </summary>
    public static class ClockTower
    {
        public const string MayorName = "Orhan Bey";
        public const string MayorTitle = "Belediye Başkanı";
        public const int MayorLook = 1073;       // gümüş saç ve bıyık, lacivert takım (Persona.Emekli ile)
        public const int PartCount = 10;
        public const int OwnTune = 3;              // Melodi seçeneği: notaları oyuncunun dizdiği
        public const int JobCount = 4;
        public const int FirstVisitWait = 2;       // koşullar sağlanınca başkanın gelmesi
        public const int VisitGap = 5;             // "sonra" dersen kaç gün sonra yine gelir
        public const int ExtraCustomers = 2;       // açılıştan sonra çalıştığın dükkâna günde fazladan müşteri
        public const int SundayReputation = 3;     // her pazar meydandaki kalabalıktan
        public const int MaxNameLength = 22;
        public const string DefaultName = "Meydan Saat Kulesi";

        public static readonly string[] PartNames = { "Gövde", "Boy", "Çatı", "Kadran", "Süsleme", "Melodi", "Renk", "Cephe", "Gece ışığı", "Meydan" };
        /// <summary>Kule bittikten sonra da değişebilen bölümler (yapısına dokunmayanlar).</summary>
        public static readonly TowerPart[] Decor = { TowerPart.Renk, TowerPart.Susleme, TowerPart.Cephe, TowerPart.Isik, TowerPart.Meydan, TowerPart.Melodi };
        public static readonly string[] JobNames = { "Çan Dökümü", "Kulenin Kadranı", "Kuleyi Diz", "Kulenin Makinesi" };

        /// <summary>Her gövdenin kendi renkleri; ilki malzemenin kendi rengidir. Çizimleri: Art/Kule/b(gövde)(a-d)_*.</summary>
        public static readonly TowerOption[][] Colors =
        {
            new[]
            {
                new TowerOption("Kum taşı", 0), new TowerOption("Ahlat taşı", 1_200_000), new TowerOption("Bazalt", 1_600_000),
                new TowerOption("Yosun taşı", 1_000_000), new TowerOption("Ay taşı", 1_800_000),
            },
            new[]
            {
                new TowerOption("Kiremit", 0), new TowerOption("Gül kurusu", 900_000), new TowerOption("Boğaz mavisi", 900_000),
                new TowerOption("Safran", 900_000), new TowerOption("Lavanta", 1_100_000),
            },
            new[]
            {
                new TowerOption("Kar beyazı", 0), new TowerOption("Elazığ vişnesi", 3_000_000), new TowerOption("Siyah mermer", 6_000_000),
                new TowerOption("Bal oniksi", 5_000_000), new TowerOption("Yeşim", 4_000_000),
            },
            new[]
            {
                new TowerOption("Gök camı", 0), new TowerOption("Bakır cam", 2_000_000), new TowerOption("Füme cam", 4_000_000),
                new TowerOption("Şafak camı", 3_000_000), new TowerOption("Vitray", 6_000_000),
            },
        };

        /// <summary>Bölümlerin seçenekleri (TowerPart sırasıyla). Renk gövdeye göre değişir, onun için OptionsOf kullanılır.</summary>
        public static readonly TowerOption[][] Options =
        {
            new[]
            {
                new TowerOption("Kesme taş", 6_000_000), new TowerOption("Kırmızı tuğla", 3_500_000), new TowerOption("Beyaz mermer", 14_000_000),
                new TowerOption("Çelik ve cam", 10_000_000),
            },
            new[] { new TowerOption("Alçak", 0), new TowerOption("Orta", 2_500_000), new TowerOption("Yüksek", 6_000_000) },
            new[]
            {
                new TowerOption("Kurşun kubbe", 2_000_000), new TowerOption("Sivri külah", 1_500_000), new TowerOption("Altın kubbe", 8_000_000),
                new TowerOption("Çan köşkü", 3_000_000), new TowerOption("Deniz feneri", 4_000_000),
            },
            new[]
            {
                new TowerOption("Beyaz mine", 1_000_000), new TowerOption("Gece siyahı", 1_200_000), new TowerOption("Mavi çini", 3_000_000),
                new TowerOption("Işıklı cam", 5_000_000),
            },
            new[] { new TowerOption("Bronz", 500_000), new TowerOption("Altın yaldız", 4_000_000), new TowerOption("Bakır yeşili", 800_000) },
            new[] { new TowerOption("Klasik çan", 0), new TowerOption("Boğaz havası", 0), new TowerOption("Neşeli zil", 0), new TowerOption("Kendi besten", 0) },
            Colors[0],
            new[]
            {
                new TowerOption("Sade", 0), new TowerOption("Begonvil", 1_500_000), new TowerOption("Flamalar", 800_000),
                new TowerOption("Işık zinciri", 1_800_000), new TowerOption("Çiçekli balkon", 1_200_000),
            },
            new[]
            {
                new TowerOption("Sıcak sarı", 0), new TowerOption("Buz mavisi", 1_000_000), new TowerOption("Gün batımı", 1_600_000),
                new TowerOption("Renk cümbüşü", 3_000_000),
            },
            new[]
            {
                new TowerOption("Sade meydan", 0), new TowerOption("Süs havuzu", 4_000_000), new TowerOption("Lale bahçesi", 1_500_000),
                new TowerOption("Eski tramvay", 6_000_000), new TowerOption("Çınar altı", 2_500_000),
            },
        };

        /// <summary>Bölümün bu gövdedeki seçenekleri.</summary>
        public static TowerOption[] OptionsOf(TowerPart part, int body) =>
            part == TowerPart.Renk ? Colors[Math.Max(0, Math.Min(Colors.Length - 1, body))] : Options[(int)part];

        /// <summary>Seçilen tasarımın sana maliyeti (yarısını belediye öder).</summary>
        public static long Cost(int[] choice)
        {
            long sum = 0;
            for (int i = 0; i < PartCount && i < choice.Length; i++)
            {
                var o = OptionsOf((TowerPart)i, choice[(int)TowerPart.Govde]);
                sum += o[Math.Max(0, Math.Min(o.Length - 1, choice[i]))].Cost;
            }
            return sum;
        }

        /// <summary>Açılışta kazanılan itibar: tasarımın görkemi ve ellerinin işçiliği.</summary>
        public static int OpeningReputation(TowerState t) =>
            25 + (int)Math.Min(40, Cost(t.choice) / 1_000_000) + t.Stars * 2;

        /// <summary>Makinenin doğruluğu (yaptığın işlerin yıldızlarına göre).</summary>
        public static string Accuracy(int stars) =>
            stars >= JobCount * 3 ? "saniyesi şaşmaz" : stars >= 9 ? "haftada bir saniye şaşar" : stars >= 6 ? "günde bir saniye şaşar" : "günde birkaç saniye şaşar";

        // ------------------------------------------------------------------
        //  Kendi besten: melodi silindirine çakılan pimler

        public const int TuneSteps = 12, TuneBells = 7;
        public const float TuneStep = 0.34f;                    // vuruşlar arası (sn)
        public const string DefaultTune = "134654302310";
        /// <summary>Çanların sesi (yarım ses olarak): beş notalı dizi, ne dizilse kulağa hoş gelir.</summary>
        private static readonly int[] BellTones = { 0, 2, 4, 7, 9, 12, 14 };

        /// <summary>Çanın sesi, en kalınına göre kaç kat (0: 1).</summary>
        public static float BellPitch(int bell) => (float)Math.Pow(2, BellTones[Math.Max(0, Math.Min(TuneBells - 1, bell))] / 12.0);

        /// <summary>Bozuk ya da boş besteyi hazır olana çevirir.</summary>
        public static string CleanTune(string s)
        {
            if (string.IsNullOrEmpty(s)) return DefaultTune;
            var c = new char[TuneSteps];
            bool any = false;
            for (int i = 0; i < c.Length; i++)
            {
                c[i] = i < s.Length && s[i] >= '0' && s[i] <= '0' + TuneBells ? s[i] : '0';
                any |= c[i] != '0';
            }
            return any ? new string(c) : DefaultTune;
        }

        /// <summary>Bitmiş kulede değişen süslerin bedeli (yarısını yine belediye öder).</summary>
        public static long RedoCost(int[] was, int[] now)
        {
            long sum = 0;
            foreach (var part in Decor)
            {
                int i = (int)part;
                if (was[i] != now[i]) sum += OptionsOf(part, was[(int)TowerPart.Govde])[now[i]].Cost; // gövde değişmez
            }
            return sum;
        }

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
    //  Çan dökümü: potadan kalıba erimiş bronz
    // ------------------------------------------------------------------

    /// <summary>
    /// Dökümün kuralları (saf): potayı eğdikçe bronz akar, çanın kalıbı dipten dolar. Çan yukarı doğru daraldığı için metal
    /// sona doğru hızla yükselir; tam çan dolunca durmak gerekir. Eksik kalırsa biraz daha dökülür, fazlası huniye çıkar.
    /// </summary>
    public sealed class CastingPour
    {
        public const double Top = 1.23;            // huninin ağzı (1: çanın tepesi)
        public const double TiltUp = 1.7, TiltDown = 3.2; // saniyede eğilme / doğrulma
        public const double PourStart = 0.25;      // bu eğimden sonra metal akar
        public const double Enough = 0.86;         // bundan azı eksik: döküm bitmez
        private const double Flow = 0.14;

        public double Tilt { get; private set; }   // 0..1
        public double Level { get; private set; }  // metalin yüksekliği: 0 çanın ağzı, 1 tepesi
        public double Stream { get; private set; } // şu anki akış (0..1)
        public bool Finished { get; private set; }
        private double _idle;

        /// <summary>Çanın yarı genişliği (yarıçapa oranla), ağzından tepesine 8 eşit aralıkta. Çizimle (tower-art.js, BELL) aynı.</summary>
        public static readonly double[] Half = { 0.98, 0.8, 0.69, 0.63, 0.6, 0.57, 0.52, 0.42, 0.24 };

        public static double HalfAt(double level)
        {
            double q = Math.Max(0, Math.Min(1, level)) * (Half.Length - 1);
            int k = Math.Min(Half.Length - 2, (int)q);
            return Half[k] + (Half[k + 1] - Half[k]) * (q - k);
        }

        public void Step(double dt, bool holding)
        {
            if (Finished || dt <= 0) return;
            Tilt = Math.Max(0, Math.Min(1, Tilt + (holding ? TiltUp : -TiltDown) * dt));
            Stream = Tilt <= PourStart ? 0 : (Tilt - PourStart) / (1 - PourStart);
            Level += Stream * Flow * dt / Math.Max(0.3, HalfAt(Level));
            if (Stream > 0) _idle = 0;
            else _idle += dt;
            if (Level >= Top) { Level = Top; Finish(); }
            else if (!holding && _idle > 0.55 && Level >= Enough) Finish(); // elini çekti, damla da bitti
        }

        private void Finish() { Finished = true; Tilt = 0; Stream = 0; }

        /// <summary>Çan tam doldu mu: 1-3 yıldız.</summary>
        public int Stars
        {
            get
            {
                double off = Level - 1;
                return off >= -0.03 && off <= 0.06 ? 3 : off >= -0.09 && off <= 0.13 ? 2 : 1;
            }
        }

        public string Verdict => Level >= Top ? "Taştı! Fazlası törpülenecek." : Stars == 3 ? "Kusursuz döküm!" : Level > 1 ? "Biraz fazla kaçtı ama ses güzel."
            : Stars == 2 ? "Tepesi azıcık eksik, ses güzel." : "Tepesi eksik kaldı.";
    }
}
