using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>Yarışma programının öteki konukları.</summary>
    public sealed class ShowGuest
    {
        public string Id, Name, Job;
        public int Look;
        public bool Female;
        public Persona Persona;
        public int Tier;
        /// <summary>Tahmininin ne kadar şaştığı (0,2: çoğu zaman %15 içinde).</summary>
        public double Error;
        public string Hello, Happy, Sad;

        public Customer AsCustomer() => new Customer { Index = -9, Name = Name, Female = Female, Look = Look, Tier = (WatchTier)Tier, Persona = Persona };
    }

    /// <summary>Programda gösterilen bir saat ve öteki konukların tahminleri.</summary>
    public sealed class ShowRound
    {
        public WatchItem Watch;
        public long Value;
        /// <summary>Tahmin cetvelinin iki ucu (doğru fiyat ortada değildir).</summary>
        public long Low, High;
        /// <summary>Telefondaki ustanın söylediği aralık.</summary>
        public long HintLow, HintHigh;
        public long[] Guesses;   // iki konuğun tahmini
    }

    /// <summary>Yayının sonu: derece ve kazandırdıkları (son turun sonucuna yazılır).</summary>
    public class ShowResult
    {
        public bool Over;
        public int Place;
        public long Prize;
        public int Followers;
        public int Reputation;
    }

    /// <summary>Bir turun sonucu; sıra: 0 oyuncu, 1 ve 2 konuklar.</summary>
    public sealed class ShowTurn : ShowResult
    {
        public int Round;
        public long Value;
        public long[] Guesses;
        public int[] Points;
        public int Winner;
        public bool[] Bullseye;
    }

    /// <summary>
    /// "Kaç Para Eder?": ayda bir salı sabahı Kadran TV'de canlı yayın. Beş saat sırayla gelir; üç yarışmacı fiyatını
    /// tahmin eder, en yakın olan puanı alır (son saat iki puan, %5 içinde bilen fazladan bir puan). Bir kez telefonla usta
    /// aranabilir. Birinciye para, takipçi ve birkaç gün "sizi televizyonda gördük" müşterisi.
    /// </summary>
    public static class PriceShow
    {
        public const string Title = "Kaç Para Eder?";
        public const string Channel = "Kadran TV";
        public const string HostName = "Nazlı";
        public const int HostLook = 706;
        public const int Rounds = 5;
        public const double Bull = 0.05;

        /// <summary>Ödüller (1., 2., 3.): yarışma ücretinin katı, itibar, en az takipçi ve takipçi payı.</summary>
        public static readonly int[] PrizeMultiplier = { 4, 1, 0 };
        public static readonly int[] Reputation = { 8, 3, 1 };
        public static readonly int[] MinFollowers = { 200, 80, 40 };
        public static readonly double[] FollowerShare = { 0.08, 0.03, 0.01 };
        /// <summary>Birinci olursan bugünden başlayarak kaç gün, günde kaç fazla müşteri.</summary>
        public const int FameDays = 3;
        public const int FameCustomers = 2;

        public static readonly IReadOnlyList<ShowGuest> Guests = new List<ShowGuest>
        {
            new ShowGuest
            {
                Id = "rifat", Name = "Rıfat Bey", Job = "emekli muhasebeci", Look = 311, Persona = Persona.Emekli, Tier = 1, Error = 0.2,
                Hello = "Otuz yıl defter tuttum, rakam benden kaçmaz.", Happy = "Kuruşu kuruşuna!", Sad = "Enflasyonu unutmuşum.",
            },
            new ShowGuest
            {
                Id = "defne", Name = "Defne", Job = "ressam", Look = 1029, Female = true, Persona = Persona.Sanatci, Tier = 2, Error = 0.34,
                Hello = "Ben fiyata değil, renge bakarım.", Happy = "Ruhu söyledi bana!", Sad = "Güzelliğin fiyatı olmaz ki.",
            },
            new ShowGuest
            {
                Id = "selim", Name = "Doktor Selim", Job = "koleksiyon meraklısı", Look = 902, Persona = Persona.Doktor, Tier = 2, Error = 0.16,
                Hello = "Teşhisim hızlıdır, yanılmam.", Happy = "Teşhis doğru.", Sad = "İkinci görüş almalıydım.",
            },
            new ShowGuest
            {
                Id = "lila", Name = "Lila", Job = "rock grubu solisti", Look = 827, Female = true, Persona = Persona.Rockci, Tier = 1, Error = 0.4,
                Hello = "Kaybedersem sahnede şarkısını yaparım!", Happy = "Rock'n roll!", Sad = "Neyse, bis yaparız.",
            },
            new ShowGuest
            {
                Id = "berk", Name = "Berk", Job = "yazılımcı", Look = 1131, Persona = Persona.Yazilimci, Tier = 1, Error = 0.26,
                Hello = "Bunun için küçük bir program yazdım.", Happy = "Kod çalıştı!", Sad = "Bende çalışıyordu...",
            },
        };

        public static ShowGuest Get(string id)
        {
            foreach (var g in Guests)
                if (g.Id == id) return g;
            return null;
        }

        /// <summary>O günkü iki konuk.</summary>
        public static ShowGuest[] PickGuests(Rng rng)
        {
            int a = rng.NextInt(0, Guests.Count), b = rng.NextInt(0, Guests.Count - 1);
            if (b >= a) b++;
            return new[] { Guests[a], Guests[b] };
        }

        /// <summary>O günün beş saati: ucuzdan pahalıya, sonuncusu en iyisi.</summary>
        public static List<ShowRound> Make(Rng rng, int maxTier, ShowGuest[] guests)
        {
            var rounds = new List<ShowRound>();
            var used = new HashSet<string>();
            for (int i = 0; i < Rounds; i++)
            {
                int top = Math.Min((int)WatchTier.Luks, maxTier + 1);
                int tier = i == Rounds - 1 ? top : Math.Max(1, Math.Min(top, 1 + i * Math.Max(1, top - 1) / (Rounds - 1) + rng.NextInt(0, 2)));
                WatchModel model;
                int guard = 0;
                do model = rng.Pick(Catalog.ModelsOfTier((WatchTier)tier));
                while (used.Contains(model.Id) && ++guard < 20);
                used.Add(model.Id);
                var w = new WatchItem
                {
                    id = -20 - i, modelId = model.Id, condition = rng.NextInt((int)WatchCondition.Iyi, (int)WatchCondition.Sifir + 1),
                    defects = (int)WatchDefect.None, serial = Fakes.MakeSerial(model, rng),
                };
                if (rng.Chance(0.35)) w.defects = (int)rng.Pick(new List<WatchDefect> { WatchDefect.Kirli, WatchDefect.Cizik, WatchDefect.KayisEski });
                if (FullSet.Applies(model) && rng.Chance(0.4)) { w.box = true; w.papers = rng.Chance(0.5); }
                var r = new ShowRound { Watch = w, Value = Money.RoundNice(w.MarketValue) };
                r.Low = Money.RoundNice(r.Value / rng.NextRange(1.7, 3.4));
                r.High = Money.RoundNice(r.Value * rng.NextRange(1.7, 3.4));
                double u = rng.NextRange(0.06, 0.24);
                r.HintLow = Money.RoundNice(r.Value * (1 - u));
                r.HintHigh = Money.RoundNice(r.Value * (1 + 0.3 - u));
                r.Guesses = new long[2];
                for (int g = 0; g < 2; g++)
                {
                    double err = (rng.NextDouble() + rng.NextDouble() - 1) * guests[g].Error * 1.6;
                    r.Guesses[g] = Math.Max(r.Low, Math.Min(r.High, Money.RoundNice(r.Value * Math.Exp(err))));
                }
                rounds.Add(r);
            }
            return rounds;
        }

        /// <summary>Tahminin gerçek fiyattan sapması (oran olarak; 0: tam isabet).</summary>
        public static double Off(long guess, long value) => Math.Abs(Math.Log(Math.Max(1, guess) / (double)Math.Max(1, value)));

        public static bool IsBull(long guess, long value) => Math.Abs(guess - value) <= value * Bull;

        /// <summary>Cetvelin t (0-1) yerindeki fiyat: iki uç arasında eşit oranlarla artar.</summary>
        public static long PriceAt(ShowRound r, double t) =>
            Math.Max(r.Low, Math.Min(r.High, Money.RoundNice(r.Low * Math.Pow(r.High / (double)r.Low, Math.Max(0, Math.Min(1, t))))));

        /// <summary>Tur puanları: en yakına 1 (son saatte 2), %5 içinde bilen herkese 1 fazla. Eşitlikte oyuncu önde.</summary>
        public static int[] Points(ShowRound r, int round, long mine, out int winner)
        {
            var all = new[] { mine, r.Guesses[0], r.Guesses[1] };
            winner = 0;
            for (int i = 1; i < 3; i++) if (Off(all[i], r.Value) < Off(all[winner], r.Value)) winner = i;
            var p = new int[3];
            p[winner] = round == Rounds - 1 ? 2 : 1;
            for (int i = 0; i < 3; i++) if (IsBull(all[i], r.Value)) p[i]++;
            return p;
        }
    }
}
