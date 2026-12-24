using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>Gece kapıyı çalanın aslında ne olduğu (oyuncu bilmez; sesinden, gölgesinden, saatinden anlar).</summary>
    public enum KnockKind
    {
        Bargain = 0,   // paraya sıkışmış dürüst satıcı: yarı fiyatına
        Treasure = 1,  // yıllanmış, kutulu belgeli saat: üçte bir fiyatına
        Stolen = 2,    // çalıntı mal
        Fake = 3,      // çok iyi bir taklit
        Robber = 4,    // kapı açılınca dalan hırsız
        Finder = 5,    // kapının önünde saat bulan dürüst komşu
        Riza = 6,      // saati soracak
    }

    public enum KnockStage { Waiting = 0, Offer = 1, Done = 2 }

    public enum KnockEnd
    {
        None = 0,
        Ignored = 1,   // kapıyı açmadın
        Bought = 2,
        Declined = 3,
        WalkedOff = 4, // pazarlığa kızıp gitti
        Robbed = 5,
        Saved = 6,     // hırsız alarmdan kaçtı
        Friendly = 7,
    }

    /// <summary>Camdaki gölgede görülen ayrıntılar.</summary>
    [Flags]
    public enum KnockSign
    {
        None = 0,
        Suitcase = 1,
        Taxi = 2,
        Hat = 4,
        Cane = 8,
        Hood = 16,
        Motorbike = 32,
        Wrist = 64,     // kolunda beş altı saat
        Second = 128,   // duvarda ikinci bir gölge
    }

    /// <summary>Gece kapıyı çalan kişi (kayıtta saklanır).</summary>
    [Serializable]
    public class KnockState
    {
        public int day;          // hangi gece (0: hiç)
        public int kind;
        public int stage;
        public int end;
        public int asked;        // sorulan tek soru: 0 yok, 1 "kimsin", 2 "saati cama tut"
        public int voice;        // sözlerin sırası
        public int signs;        // KnockSign
        public string name;
        public bool female;
        public int look;
        public WatchItem watch;
        public long price;
        public bool haggled;
        public string line;      // son sözü
        public string result;    // ne oldu
        public string lostModel; // hırsızın götürdüğü saat
        public long lost;        // hırsızın götürdüğü (saatin değeri ya da para)
        public long insurance;

        public KnockKind Kind => (KnockKind)kind;
        public KnockStage Stage => (KnockStage)stage;
        public KnockEnd End => (KnockEnd)end;
        public KnockSign Signs => (KnockSign)signs;
    }

    /// <summary>
    /// Gece kapı çalıyor: bir buçuk ayda bir kadar, dükkânı kapattıktan sonra camda bir gölge belirir. Yüzü görünmez; sesi,
    /// gölgesi ve elindeki saat görünür. Tek bir soru sorma hakkın var. Açarsan ya büyük fırsat ya büyük bela.
    /// </summary>
    public static class NightKnocks
    {
        public const int FirstDay = 12;
        /// <summary>İlk gece, ilk günden sonraki bu kadar güne yayılır.</summary>
        public const int FirstSpread = 14;
        public const int GapMin = 38, GapSpread = 20;
        public const double HaggleRatio = 0.75;
        /// <summary>Pazarlığı geri çevirenin çekip gitme olasılığı.</summary>
        public const double WalkChance = 0.5;

        /// <summary>Türlerin sıklığı (KnockKind sırasında).</summary>
        public static readonly int[] Weights = { 28, 12, 18, 16, 16, 6, 4 };

        /// <summary>Hırsızı alarm ve kamera kaçırır (güvenlik seviyesine göre).</summary>
        public static double SaveChance(int security) => Math.Min(0.9, 0.12 + 0.26 * Math.Max(0, security));

        /// <summary>İstenen paranın saatin değerine oranı.</summary>
        public static double PriceRatio(KnockKind kind, Rng rng)
        {
            switch (kind)
            {
                case KnockKind.Bargain: return rng.NextRange(0.48, 0.6);
                case KnockKind.Treasure: return rng.NextRange(0.3, 0.38);
                case KnockKind.Stolen: return rng.NextRange(0.34, 0.46);
                default: return rng.NextRange(0.38, 0.55);
            }
        }

        /// <summary>Dörtte üçüne razı olma olasılığı: malı kendinin olmayan çabuk iner.</summary>
        public static double HaggleChance(KnockKind kind)
        {
            switch (kind)
            {
                case KnockKind.Bargain: return 0.45;
                case KnockKind.Treasure: return 0.3;
                case KnockKind.Stolen: return 0.85;
                default: return 0.95;
            }
        }

        // ------------------------------------------------------------------
        //  Sözler

        private static readonly string[][] Voices =
        {
            new[]
            {
                "Usta açık mısın? Sabaha otobüsüm var, bu saati satıp yol parası yapacağım.",
                "Kusura bakma, bu saatte rahatsız ediyorum. Acil para lazım oldu.",
                "Ustam ne olur aç. Ev sahibi sabaha kadar süre verdi.",
            },
            new[]
            {
                "İyi geceler evladım. Bu saat kırk yıldır sandıkta yatıyordu.",
                "Işığı görünce durdum. Gündüz gelmeye yüzüm tutmadı.",
                "Yarın temelli gidiyorum. Bunu değerini bilen birine bırakayım dedim.",
            },
            new[]
            {
                "Hadi abi çabuk aç, fazla vaktim yok. Fiyatta uyarız.",
                "Soru sormazsan iyi fiyat var. Kapıyı arala yeter.",
                "Abi saat benim, vallahi benim. Faturası evde kaldı.",
            },
            new[]
            {
                "Orijinal abi, sıfır ayarında. Gündüz getirsem kapışırlar, sana özel.",
                "Piyasası belli bunun. Yarı fiyatına bırakacağım, sırf seni sevdiğimden.",
                "Bak orijinal diyorum. Üç kere söylüyorum: orijinal, orijinal, orijinal.",
            },
            new[]
            {
                "Ustam saatim durdu. İki dakika bakıver, içeri gireyim.",
                "Kapıyı aç da içeride konuşalım, dışarısı soğuk.",
                "Yalnız mısın ustam? Bir saat gösterecektim de.",
            },
            new[]
            {
                "Usta, kapının önünde bir saat buldum. Senindir diye çaldım.",
                "Komşu, bak yerde ne duruyordu. Kapıyı açarsan vereyim.",
                "Işığın yanıyor diye çaldım. Şu saat senin mi?",
            },
            new[]
            {
                "Ustam benim, yabancı değil. Çok acil bir şey soracağım.",
                "Uyumadın değil mi? Bir şey soracağım, uyku tutmadı.",
                "Ustam ışığı gördüm. Elimdeki saat durmuş, bir şey sorabilir miyim?",
            },
        };

        private static readonly string[][] Answers =
        {
            new[] { "Adım {ad}. Üst sokakta oturuyorum, bakkal beni tanır.", "{ad} ben. Kimliğim burada, bak cama tutuyorum." },
            new[] { "{ad}. Kutusu da belgesi de çantamda, istersen önce ona bak.", "{ad} ben. Köşedeki eczanenin üstünde otururum, kırk senedir." },
            new[] { "Adımı ne yapacaksın? Sen saate bak.", "Bana arkadaş derler. Hadi, birazdan devriye... yani soğuk çıkar." },
            new[] { "Ben ithalatçıyım. Yani kuzenim gümrükte. Yani arkadaşın kuzeni.", "Adım {ad}. Dükkânım vardı, taşındı. Telefonum da değişti." },
            new[] { "Bir dost. Kapıda zincir var mı?", "Müşteriyim işte. Alarm bu saatte açık mı?" },
            new[] { "Karşı apartmanın kapıcısıyım, {ad}.", "{ad}. Yan sokaktaki fırında çalışıyorum, hamura gidiyorum." },
            new[] { "Rıza canım, hani gündüz gelen.", "Benim, Rıza. Saat meselesi için geldim." },
        };

        private static readonly string[][] Doors =
        {
            new[] { "Allah razı olsun. {fiyat} versen işimi görür.", "Sağ ol ustam. {fiyat} yeter bana, yola çıkacağım." },
            new[] { "Değerini biliyorum ama param değil, yeri önemli. {fiyat} ver, sende kalsın.", "Rahmetlinin yadigârı. {fiyat} deyip bitirelim." },
            new[] { "{fiyat} ver, birbirimizi hiç görmedik.", "Nakit {fiyat}. Fiş falan sorma." },
            new[] { "Sana {fiyat}. Orijinal bu, söylemiş miydim?", "{fiyat} ver, gözün arkada kalmasın. Garantisi benim." },
            new[] { "Kıpırdama! Şunu alıp gidiyorum.", "Sesini çıkarma ustam, işim iki dakika." },
            new[] { "Benim değil ki satayım. Dükkânın önündeydi, sende dursun.", "Helal lokma yemek isterim. Al, sahibi çıkmazsa senindir." },
            new[] { "Ustam... saat kaç?", "Elimdeki durdu da. Saat kaç oldu?" },
        };

        private static string Fill(string[][] table, KnockState k)
        {
            var lines = table[k.kind];
            return lines[k.voice % lines.Length].Replace("{ad}", k.name).Replace("{fiyat}", Money.Format(k.price));
        }

        public static string Voice(KnockState k) => Fill(Voices, k);
        public static string Answer(KnockState k) => Fill(Answers, k);
        public static string DoorLine(KnockState k) => Fill(Doors, k);

        // ------------------------------------------------------------------
        //  Gölge

        private static readonly (KnockSign sign, double[] chance)[] SignTable =
        {
            //                              fırsat hazine çalıntı sahte hırsız bulan rıza
            (KnockSign.Suitcase, new[] { 0.6, 0.35, 0.0, 0.2, 0.0, 0.0, 0.0 }),
            (KnockSign.Taxi, new[] { 0.35, 0.4, 0.0, 0.1, 0.0, 0.0, 0.0 }),
            (KnockSign.Hat, new[] { 0.1, 0.65, 0.0, 0.15, 0.0, 0.1, 0.0 }),
            (KnockSign.Cane, new[] { 0.05, 0.45, 0.0, 0.0, 0.0, 0.15, 0.4 }),
            (KnockSign.Hood, new[] { 0.12, 0.0, 0.6, 0.2, 0.6, 0.1, 0.0 }),
            (KnockSign.Motorbike, new[] { 0.05, 0.0, 0.5, 0.15, 0.35, 0.0, 0.0 }),
            (KnockSign.Wrist, new[] { 0.0, 0.0, 0.15, 0.6, 0.0, 0.0, 0.0 }),
            (KnockSign.Second, new[] { 0.0, 0.0, 0.1, 0.0, 0.5, 0.0, 0.0 }),
        };

        public static KnockSign RollSigns(KnockKind kind, Rng rng)
        {
            var signs = KnockSign.None;
            int count = 0;
            foreach (var (sign, chance) in SignTable)
            {
                bool hit = rng.Chance(chance[(int)kind]);
                if (!hit || count >= 2) continue;
                if (sign == KnockSign.Hood && (signs & KnockSign.Hat) != 0) continue; // ikisi bir başta durmaz
                if (sign == KnockSign.Motorbike && (signs & KnockSign.Taxi) != 0) continue;
                if (sign == KnockSign.Wrist && (signs & KnockSign.Suitcase) != 0) continue; // o eli dolu
                signs |= sign;
                count++;
            }
            return signs;
        }

        public static string SignText(KnockSign sign)
        {
            switch (sign)
            {
                case KnockSign.Suitcase: return "Yanında bir valiz duruyor.";
                case KnockSign.Taxi: return "Arkasında farları yanan bir araba bekliyor.";
                case KnockSign.Hat: return "Başında fötr şapka var.";
                case KnockSign.Cane: return "Bastonuna yaslanmış.";
                case KnockSign.Hood: return "Kapüşonunu indirmiyor.";
                case KnockSign.Motorbike: return "Köşede çalışır hâlde bir motosiklet var.";
                case KnockSign.Wrist: return "Kolunda beş altı saat birden var.";
                case KnockSign.Second: return "Kaldırımda ikinci bir gölge var.";
                default: return "";
            }
        }

        /// <summary>Gölgede görülenler; hiçbiri yoksa tek satır.</summary>
        public static List<string> SignTexts(KnockState k)
        {
            var list = new List<string>();
            foreach (var (sign, _) in SignTable) if ((k.Signs & sign) != 0) list.Add(SignText(sign));
            if (list.Count == 0) list.Add("Gölgesinden bir şey anlaşılmıyor.");
            return list;
        }
    }
}
