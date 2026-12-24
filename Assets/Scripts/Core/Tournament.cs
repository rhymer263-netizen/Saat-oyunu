using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>Tamirciler Kupası'nın değişmeyen kadrosu: her ay aynı yüzler, aynı huylar.</summary>
    public sealed class Rival
    {
        public string Id, Name, FullName, Shop, Trait;
        public int Look;
        public bool Female;
        public Persona Persona;
        public int Tier;
        /// <summary>Ortalama puanı (0-1) ve gününe göre ne kadar oynadığı.</summary>
        public double Skill, Wobble;
        /// <summary>En iyi yaptığı iş: o turda biraz daha iyi puan alır.</summary>
        public WatchDefect Best;
        public string[] Before, Wins, Loses;

        public Customer AsCustomer() => new Customer { Index = -9, Name = FullName, Female = Female, Look = Look, Tier = (WatchTier)Tier, Persona = Persona };
    }

    /// <summary>Bir rakiple aradaki skor (kayıtta tutulur).</summary>
    [Serializable]
    public class RivalRecord
    {
        public string id;
        public int wins;    // sen kazandın
        public int losses;  // o kazandı
    }

    /// <summary>Oynanan bir maçın sonucu.</summary>
    public sealed class MatchResult
    {
        public int Round;           // 0 çeyrek final, 1 yarı final, 2 final
        public Rival Rival;
        public double Mine, Theirs;
        public bool Won;
        /// <summary>Kupa bitti mi? O zaman Place: 1, 2, 3 ya da 5 (ilk sekiz).</summary>
        public bool Over;
        public int Place;
        public int Reputation;
        public long Prize;
    }

    public static class Rivals
    {
        public static readonly IReadOnlyList<Rival> All = new List<Rival>
        {
            new Rival
            {
                Id = "kenan", Name = "Kenan", FullName = "Cımbız Kenan", Shop = "Nişantaşı, Kenan Saat", Trait = "Kibirli ama gerçekten iyi",
                Look = 129, Persona = Persona.IsInsani, Tier = 3, Skill = 0.88, Wobble = 0.1, Best = WatchDefect.Bozuk,
                Before = new[] { "Kupanın yerini rafımda hazırladım bile.", "Sen miydin? Finale kadar gelen birini bekliyordum.", "Seyret de biraz öğren." },
                Wins = new[] { "Şaşırdın mı? Ben şaşırmadım.", "Güzel denemeydi. Ama sadece deneme." },
                Loses = new[] { "Bu... bu sayılmaz! Işık gözüme geldi!", "Tamam. Bugünlük kupa sende kalsın." },
            },
            new Rival
            {
                Id = "hayri", Name = "Hayri", FullName = "Zemberek Hayri", Shop = "Üsküdar, elli yıllık tezgâh", Trait = "Yavaş ama kusursuz",
                Look = 322, Persona = Persona.Emekli, Tier = 1, Skill = 0.8, Wobble = 0.04, Best = WatchDefect.Bozuk,
                Before = new[] { "Acele işe şeytan karışır evlat.", "Ben bu işe başladığımda baban doğmamıştı.", "Hele bir gözlüğümü takayım." },
                Wins = new[] { "Yavaş gittim, erken vardım.", "Üzülme, elli sene sonra sen de yaparsın." },
                Loses = new[] { "Helal olsun. Ellerin genç, gözün keskin.", "Bunu dükkânda herkese anlatacağım." },
            },
            new Rival
            {
                Id = "nermin", Name = "Nermin", FullName = "Saatçi Nermin", Shop = "Beşiktaş, Nermin Saat", Trait = "Titiz, hiç iz bırakmaz",
                Look = 404, Female = true, Persona = Persona.Merakli, Tier = 2, Skill = 0.74, Wobble = 0.1, Best = WatchDefect.Cizik,
                Before = new[] { "Eldivenlerimi taktım, başlayabiliriz.", "Tek bir parmak izi bile görmek istemiyorum.", "İyi olan kazansın." },
                Wins = new[] { "Güzel maçtı. Camı biraz daha silseydin...", "Sakin kalmak yarısı işin." },
                Loses = new[] { "Tertemiz iş çıkardın, tebrik ederim.", "Defterime yazdım: rövanş alınacak." },
            },
            new Rival
            {
                Id = "ferhat", Name = "Ferhat", FullName = "Usta Ferhat", Shop = "Kapalıçarşı, Ferhat Tamir", Trait = "Çarşının en güçlü eli",
                Look = 610, Persona = Persona.Esnaf, Tier = 1, Skill = 0.72, Wobble = 0.12, Best = WatchDefect.Bozuk,
                Before = new[] { "Çarşı beni destekliyor, bak!", "Bir çay içimlik işin var usta.", "Bugün elim çok sıcak." },
                Wins = new[] { "Çarşı çocuğuyuz, yenilmeyiz!", "Gel, kaybedene çay benden." },
                Loses = new[] { "Vay be! Çaylar benden usta.", "Bunu çarşıda duyarlarsa yandım." },
            },
            new Rival
            {
                Id = "ayten", Name = "Ayten", FullName = "Terzi Ayten", Shop = "Fatih, Ayten Kayış Dikim", Trait = "Kayışı gözü kapalı takar",
                Look = 507, Female = true, Persona = Persona.Teyze, Tier = 1, Skill = 0.64, Wobble = 0.07, Best = WatchDefect.KayisEski,
                Before = new[] { "Yavrum aç mısın? Maçtan sonra börek var.", "Kırk yıl iğne tuttum, bu tornavida ne ki?", "Hadi bakalım, bismillah." },
                Wins = new[] { "Üzülme kuzum, al bir börek ye.", "Bak, dikiş bilen her işi bilir." },
                Loses = new[] { "Aferin benim aslanıma!", "Vallahi hak ettin, börek yine de duruyor." },
            },
            new Rival
            {
                Id = "sabri", Name = "Sabri", FullName = "Tamirci Sabri", Shop = "Kadıköy, Sabri Her Şeyi Yapar", Trait = "Saatten çok ütü tamir eder",
                Look = 606, Persona = Persona.Esnaf, Tier = 1, Skill = 0.58, Wobble = 0.09, Best = WatchDefect.Kirli,
                Before = new[] { "Ütü de tamir ederim, saat de ederim.", "Bantla olmayacak iş yoktur.", "Bu parça fazla mı? Neyse..." },
                Wins = new[] { "Ben bile beklemiyordum!", "İki parça arttı ama çalışıyor." },
                Loses = new[] { "Zaten ütü bekliyordu dükkânda.", "Bir vida fazla geldi, ondan." },
            },
            new Rival
            {
                Id = "arda", Name = "Arda", FullName = "Genç Arda", Shop = "Şişli, meslek lisesi son sınıf", Trait = "Çok hızlı, çok dikkatsiz",
                Look = 206, Persona = Persona.Ogrenci, Tier = 1, Skill = 0.55, Wobble = 0.16, Best = WatchDefect.Kirli,
                Before = new[] { "Videosunu izledim, çok kolay.", "Hızımı kameraya çeken var mı?", "Hocam izin verdi, bugün okul yok!" },
                Wins = new[] { "Bu anı canlı yayınlıyorum!", "Hocam bunu görsün!" },
                Loses = new[] { "Usta, beni çırak alır mısın?", "Çok hızlı gittim galiba." },
            },
        };

        public static Rival Get(string id)
        {
            foreach (var r in All)
                if (r.Id == id) return r;
            return null;
        }

        public static int IndexOf(string id)
        {
            for (int i = 0; i < All.Count; i++)
                if (All[i].Id == id) return i;
            return -1;
        }
    }

    /// <summary>
    /// Sekiz ustalık eleme ağacı. Yaprakların sırası, turların işi, saatleri ve rakiplerin puanları tohum + günden
    /// gelir; yalnız oyuncunun puanları dışarıdan verilir. Oyuncu kazandıkça rakipler zorlaşır: ilk turda acemi üçlüden
    /// biri, öteki yarıda son şampiyon adayı Kenan vardır.
    /// </summary>
    public sealed class Bracket
    {
        public const int Size = 8;
        public const int Rounds = 3;
        public const int Player = -1;
        public const int Unknown = -2;

        public static readonly string[] RoundNames = { "Çeyrek final", "Yarı final", "Final" };

        /// <summary>Soldan sağa sekiz yaprak: rakibin Rivals.All sırası ya da Player.</summary>
        public readonly int[] Leaves = new int[Size];
        public readonly List<WatchItem> Watches;
        public readonly List<WatchDefect> Defects;
        private readonly double[,] _scores = new double[7, Rounds];

        public int PlayerLeaf { get; }

        public Bracket(int seed, int day, int salt, int maxTier)
        {
            Watches = Contests.CompetitionWatches(Rng.For(seed, day, salt + 100), maxTier, out Defects);
            var rng = Rng.For(seed, day, salt);
            var easy = new List<int> { Rivals.IndexOf("arda"), Rivals.IndexOf("sabri"), Rivals.IndexOf("ayten") };
            var good = new List<int> { Rivals.IndexOf("nermin"), Rivals.IndexOf("ferhat"), Rivals.IndexOf("hayri") };
            Shuffle(rng, easy);
            Shuffle(rng, good);
            // Oyuncunun yarısı: önce acemi biri, sonra (genelde) sıkı bir usta. Öteki yarıda Kenan.
            var mine = new[] { Player, easy[0], good[0], easy[1] };
            var other = new[] { Rivals.IndexOf("kenan"), easy[2], good[1], good[2] };
            for (int half = 0; half < 2; half++)
            {
                var h = half == 0 ? mine : other;
                for (int pair = 0; pair < 2; pair++)
                    if (rng.Chance(0.5)) Swap(h, pair * 2, pair * 2 + 1);
                if (rng.Chance(0.5)) { Swap(h, 0, 2); Swap(h, 1, 3); }
            }
            bool left = rng.Chance(0.5);
            for (int i = 0; i < 4; i++)
            {
                Leaves[i] = left ? mine[i] : other[i];
                Leaves[i + 4] = left ? other[i] : mine[i];
            }
            PlayerLeaf = Array.IndexOf(Leaves, Player);
            for (int r = 0; r < Rivals.All.Count; r++)
                for (int k = 0; k < Rounds; k++)
                {
                    var who = Rivals.All[r];
                    double s = who.Skill + who.Wobble * rng.NextRange(-1, 1) + (Defects[k] == who.Best ? 0.04 : 0);
                    _scores[r, k] = Math.Round(Math.Max(0.3, Math.Min(0.97, s)), 2);
                }
        }

        private static void Swap(int[] a, int i, int j)
        {
            int t = a[i];
            a[i] = a[j];
            a[j] = t;
        }

        private static void Shuffle(Rng rng, List<int> a)
        {
            for (int i = a.Count - 1; i > 0; i--)
            {
                int j = rng.NextInt(0, i + 1);
                int t = a[i];
                a[i] = a[j];
                a[j] = t;
            }
        }

        /// <summary>Rakibin o turdaki puanı (0-1).</summary>
        public double ScoreOf(int rival, int round) => _scores[rival, round];

        /// <summary>
        /// Ağaçta bir yuvadaki kişi. level 0: yapraklar (8), 1: yarı finalistler (4), 2: finalistler (2), 3: şampiyon (1).
        /// mine: oyuncunun şimdiye kadarki puanları; oynanmamış maçın galibi Unknown. Oyuncu elendiyse kalan turlar da bellidir.
        /// </summary>
        public int At(int level, int index, IList<double> mine)
        {
            if (level == 0) return Leaves[index];
            int a = At(level - 1, index * 2, mine), b = At(level - 1, index * 2 + 1, mine);
            if (a == Unknown || b == Unknown) return Unknown;
            int round = level - 1;
            if (a != Player && b != Player)
            {
                // Öteki maçlar oyuncunun maçıyla birlikte biter: sonucu o tur oynanmadan görünmez.
                if (!Over(mine) && round >= mine.Count) return Unknown;
                double sa = ScoreOf(a, round), sb = ScoreOf(b, round);
                return sa > sb || sa == sb && Rivals.All[a].Skill >= Rivals.All[b].Skill ? a : b;
            }
            if (round >= mine.Count) return Unknown;
            int rival = a == Player ? b : a;
            return Beats(mine[round], ScoreOf(rival, round)) ? Player : rival;
        }

        /// <summary>Eşitlikte oyuncu kazanır (yüzdeye yuvarlanarak karşılaştırılır).</summary>
        public static bool Beats(double mine, double theirs) => Math.Round(mine, 2) >= Math.Round(theirs, 2);

        /// <summary>Oyuncunun o turdaki yuvası ve rakibininki.</summary>
        public int SlotOf(int level) => PlayerLeaf >> level;

        /// <summary>O turda karşısına çıkacak rakip (önceki turlar oynanmadıysa Unknown).</summary>
        public int Opponent(int round, IList<double> mine) => At(round, SlotOf(round) ^ 1, mine);

        /// <summary>Oyuncu elendi mi ya da kupayı aldı mı?</summary>
        public bool Over(IList<double> mine)
        {
            for (int k = 0; k < mine.Count && k < Rounds; k++)
            {
                int who = OpponentRaw(k, mine);
                if (who >= 0 && !Beats(mine[k], ScoreOf(who, k))) return true;
            }
            return mine.Count >= Rounds;
        }

        /// <summary>Opponent ile aynı; ama "bitti mi" diye sormadan yalnız oynanan turlara bakar.</summary>
        private int OpponentRaw(int round, IList<double> mine) => Raw(round, SlotOf(round) ^ 1);

        private int Raw(int level, int index)
        {
            if (level == 0) return Leaves[index];
            int a = Raw(level - 1, index * 2), b = Raw(level - 1, index * 2 + 1), round = level - 1;
            double sa = ScoreOf(a, round), sb = ScoreOf(b, round);
            return sa > sb || sa == sb && Rivals.All[a].Skill >= Rivals.All[b].Skill ? a : b;
        }

        /// <summary>Oyuncunun derecesi: 1, 2, 3 (yarı finalde elenen) ya da 5 (ilk sekiz). Bitmediyse 0.</summary>
        public int PlaceOf(IList<double> mine)
        {
            for (int k = 0; k < mine.Count && k < Rounds; k++)
                if (!Beats(mine[k], ScoreOf(OpponentRaw(k, mine), k))) return k == 0 ? 5 : k == 1 ? 3 : 2;
            return mine.Count >= Rounds ? 1 : 0;
        }

        /// <summary>Kupayı alan: Player ya da rakibin sırası (bitmediyse Unknown).</summary>
        public int Champion(IList<double> mine) => At(Rounds, 0, mine);
    }
}
