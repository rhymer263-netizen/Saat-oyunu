using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>Bir milin gösteri sırasındaki duruşu (dinlenme yerine göre).</summary>
    public struct ShowMove
    {
        public Vec3 Offset;
        /// <summary>Dinlenme boyunun katı.</summary>
        public Vec3 Scale;
        public float Yaw, Pitch, Roll;
        /// <summary>Işığın parlaklığı (0 görünmez); yalnız ışık millerinde.</summary>
        public float Glow;
        /// <summary>Işığın rengi; 0 ise milin kendi rengi.</summary>
        public uint Color;
    }

    /// <summary>Gösterinin bir anı: millerin duruşu, ortam ışığı, hâle, ibreler, titreme ve alttaki yazı.</summary>
    public sealed class ShowPose
    {
        public readonly Dictionary<string, ShowMove> Moves = new Dictionary<string, ShowMove>();
        public float Light = 1f, HaloPower, HourTurn, MinuteTurn, ShakeX, ShakeZ, Pulse = 1f;
        public uint Halo = 0xFFFFFF;
        public string Caption;

        public void Clear()
        {
            Moves.Clear();
            Light = Pulse = 1f;
            HaloPower = HourTurn = MinuteTurn = ShakeX = ShakeZ = 0f;
            Halo = 0xFFFFFF;
            Caption = null;
        }

        internal void Move(string pivot, Vec3 offset, float yaw = 0f, float pitch = 0f, float roll = 0f)
            => Moves[pivot] = new ShowMove { Offset = offset, Scale = One, Yaw = yaw, Pitch = pitch, Roll = roll };

        internal void Glow(string pivot, float power, float scale = 1f, Vec3 offset = default(Vec3), float yaw = 0f, uint color = 0, float stretch = 1f)
        {
            if (power <= 0.004f) return;
            Moves[pivot] = new ShowMove { Offset = offset, Scale = new Vec3(scale, scale, scale * stretch), Yaw = yaw, Glow = Math.Min(1f, power), Color = color };
        }

        private static readonly Vec3 One = new Vec3(1f, 1f, 1f);
        private List<string> _names;

        /// <summary>Duruşu dinlenme yerine doğru çeker (k: 1 gösteri, 0 dinlenme): yarıda durdurulan gösteri böyle söner.</summary>
        public void Fade(float k)
        {
            if (_names == null) _names = new List<string>();
            _names.Clear();
            _names.AddRange(Moves.Keys);
            foreach (var n in _names)
            {
                var m = Moves[n];
                m.Offset = m.Offset * k;
                m.Scale = One + (m.Scale - One) * k;
                m.Yaw = Near(m.Yaw) * k;
                m.Pitch = Near(m.Pitch) * k;
                m.Roll = Near(m.Roll) * k;
                m.Glow *= k;
                Moves[n] = m;
            }
            Light = 1f + (Light - 1f) * k;
            Pulse = 1f + (Pulse - 1f) * k;
            HaloPower *= k;
            HourTurn = Near(HourTurn) * k;
            MinuteTurn = Near(MinuteTurn) * k;
            ShakeX *= k;
            ShakeZ *= k;
        }

        /// <summary>Açının aynı yöne bakan en küçük karşılığı (-180..180).</summary>
        private static float Near(float deg) => deg - 360f * (float)Math.Floor((deg + 180f) / 360f);
    }

    /// <summary>
    /// Ultra lüks saatin 3D incelemedeki gösterisi: düğmeye basılınca saatin kendi özelliği sesiyle birlikte çalışır
    /// (piyano çalar, rulet döner, motor gürler...). Hareketler, sesleri üreten betiğin yazdığı olay zamanlarına
    /// (WatchShow.Generated.cs) uyar. Yalnız hesap yapar; Unity'ye Views/Watch3D uygular.
    /// </summary>
    public sealed class WatchShow
    {
        public const string Flipper = "t5_yeger_tersyuz", Gimbals = "t5_purnel_kacis", Roulette = "t5_yakup_kumarhane", Opera = "t5_yakup_opera";

        // Miller
        internal const string Wheel = "cark", Ball = "top", Star = "yildiz", Flash = "parlama", Piano = "piyano";
        internal static readonly string[] Rings = Names("halka", 4), Sparks = Names("kivilcim", 20), Trace = Names("iz", 40), Bolts = Names("simsek", 8), Gems = Names("pirlanta", 12),
            Stones = Names("tas", 36), Hours = Names("saat", 12), Pistons = Names("piston", 8), Gears = Names("disli", 2), Pipes = Names("egzoz", 4), Flames = Names("alev", 4),
            Beds = Names("yatak", 2), Drums = Names("silindir", 2), Curtain = Names("perde", 2 * Folds), Spots = Names("isin", 2), Notes = Names("nota", 8), Hits = Names("vurus", 8),
            HoopA = Names("halkaA", 2), HoopB = Names("halkaB", 2), HoopC = Names("halkaC", 2), Swirl = Names("girdap", 2), Cores = Names("oz", 2), Wells = Names("yuva", 2), Keys = Names("tus", HighKey - LowKey + 1);

        private static string[] Names(string root, int n)
        {
            var a = new string[n];
            for (int i = 0; i < n; i++) a[i] = root + i;
            return a;
        }

        private const float K = WatchShape.K;

        private readonly string _id;
        /// <summary>Düğmenin yazısı.</summary>
        public string Title { get; private set; }
        /// <summary>Düğmenin simgesi (Art/Icons).</summary>
        public string Icon { get; private set; }
        /// <summary>Bakılacak uzaklık (kamera).</summary>
        public float Distance { get; private set; }
        /// <summary>Kaç farklı gösterisi var (Opera iki parça çalar).</summary>
        public int Pieces { get; private set; }
        /// <summary>Bitince son duruş kalır (rulette top kazanan sayıda durur).</summary>
        public bool Holds => _id == Roulette;
        /// <summary>Sıradaki parça (0..Pieces-1).</summary>
        public int Piece { get; private set; }

        private int _plays;
        private int _from, _to;
        private bool _held, _resumes;

        private WatchShow(string id, string title, string icon, float distance, int pieces = 1)
        {
            _id = id;
            Title = title;
            Icon = icon;
            Distance = distance;
            Pieces = pieces;
        }

        /// <summary>Bu modelin gösterisi var mı? Yalnız ultra lükslerin vardır.</summary>
        public static bool Has(WatchModel model) => model != null && model.Tier == WatchTier.UltraLuks && Make(model.Id) != null;

        /// <summary>Modelin gösterisi; ultra lüks olmayan modelde null.</summary>
        public static WatchShow For(WatchModel model) => model != null && model.Tier == WatchTier.UltraLuks ? Make(model.Id) : null;

        private static WatchShow Make(string id)
        {
            switch (id)
            {
                case Roulette: return new WatchShow(id, "Ruleti Çevir", "play", 6.0f);
                case "t5_hublo_morsafir": return new WatchShow(id, "Büyük Patlama", "play", 7.4f);
                case "t5_sekio_kodo": return new WatchShow(id, "Kalbini Dinle", "play", 6.2f);
                case "t5_tagg_plazma": return new WatchShow(id, "Plazmayı Yak", "play", 6.2f);
                case "t5_roler_gokkusagi": return new WatchShow(id, "Gökkuşağını Çal", "music", 6.2f);
                case "t5_yakup_supermotor": return new WatchShow(id, "Motoru Çalıştır", "play", 8.0f);
                case "t5_luiviton_tambur": return new WatchShow(id, "Darbukaya Vur", "music", 6.4f);
                case Opera: return new WatchShow(id, "Piyanoyu Çal", "music", 6.0f, 2);
                case Gimbals: return new WatchShow(id, "Fırıldat", "play", 5.7f);
                case Flipper: return new WatchShow(id, "Ters Çevir", "play", 7.0f);
                default: return null;
            }
        }

        /// <summary>Gösterinin sesi (Resources yolu).</summary>
        public string Sound
        {
            get
            {
                switch (_id)
                {
                    case Roulette: return "Show/rulet";
                    case "t5_hublo_morsafir": return "Show/patlama";
                    case "t5_sekio_kodo": return "Show/kodo";
                    case "t5_tagg_plazma": return "Show/plazma";
                    case "t5_roler_gokkusagi": return "Show/gokkusagi";
                    case "t5_yakup_supermotor": return "Show/motor";
                    case "t5_luiviton_tambur": return "Show/tambur";
                    case Opera: return Piece == 1 ? "Show/elise" : "Show/opera";
                    case Gimbals: return "Show/firildak";
                    default: return "Show/tersyuz";
                }
            }
        }

        /// <summary>Süresi (saniye); sesin süresiyle aynı.</summary>
        public float Length
        {
            get
            {
                switch (_id)
                {
                    case Roulette: return ShowTimes.RouletteLength;
                    case "t5_hublo_morsafir": return ShowTimes.BangLength;
                    case "t5_sekio_kodo": return ShowTimes.HeartLength;
                    case "t5_tagg_plazma": return ShowTimes.PlasmaLength;
                    case "t5_roler_gokkusagi": return ShowTimes.RainbowLength;
                    case "t5_yakup_supermotor": return ShowTimes.EngineLength;
                    case "t5_luiviton_tambur": return ShowTimes.DrumLength;
                    case Opera: return Piece == 1 ? ShowTimes.EliseLength : ShowTimes.OperaLength;
                    case Gimbals: return ShowTimes.SpinLength;
                    default: return ShowTimes.FlipLength;
                }
            }
        }

        /// <summary>Alkışın başladığı an (yalnız Opera: son akor); yoksa 0.</summary>
        public float Applause => _id != Opera ? 0f : Piece == 1 ? ShowTimes.EliseAt[ShowTimes.EliseAt.Length - 1] + 1f : ShowTimes.OperaAt[ShowTimes.OperaAt.Length - 1] + 0.5f;

        /// <summary>Yeni gösteri başlar: rulette yeni sayı tutulur, Opera sıradaki parçaya geçer.</summary>
        public void Begin(int seed)
        {
            Piece = _plays % Pieces;
            _plays++;
            if (_id != Roulette) return;
            _resumes = _held;
            _held = true;
            _from = _resumes ? _to : 0;
            _to = new Random(seed).Next(Pockets.Length);
        }

        /// <summary>Gösteri yarıda durduruldu, parçalar dinlenme yerine döndü: sıradaki oradan başlar.</summary>
        public void Rest() => _held = false;

        private readonly ShowPose _pose = new ShowPose();

        /// <summary>Gösterinin t. saniyesi. Dönen nesne her çağrıda yeniden doldurulur.</summary>
        public ShowPose At(float t)
        {
            var p = _pose;
            p.Clear();
            t = Math.Max(0f, Math.Min(Length, t));
            switch (_id)
            {
                case Roulette: PlayRoulette(p, t); break;
                case "t5_hublo_morsafir": PlayBang(p, t); break;
                case "t5_sekio_kodo": PlayHeart(p, t); break;
                case "t5_tagg_plazma": PlayPlasma(p, t); break;
                case "t5_roler_gokkusagi": PlayRainbow(p, t); break;
                case "t5_yakup_supermotor": PlayEngine(p, t); break;
                case "t5_luiviton_tambur": PlayDrum(p, t); break;
                case Opera: PlayOpera(p, t); break;
                case Gimbals: PlayGimbals(p, t); break;
                default: PlayFlip(p, t); break;
            }
            return p;
        }

        // ------------------------------------------------------------------
        //  Zaman araçları
        // ------------------------------------------------------------------

        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;

        /// <summary>a'dan b'ye yumuşak geçiş (0..1).</summary>
        private static float Ease(float a, float b, float t)
        {
            t = Clamp01((t - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        /// <summary>Gösterinin başında ve sonunda 0, ortasında 1.</summary>
        private float Span(float t, float fadeIn = 0.5f, float fadeOut = 0.8f) => Ease(0f, fadeIn, t) * (1f - Ease(Length - fadeOut, Length, t));

        /// <summary>Olaydan sonra sönen parlama (olay anında 1).</summary>
        private static float Decay(float since, float seconds) => since < 0f ? 0f : (float)Math.Exp(-since / seconds);

        /// <summary>Kırık çizginin t'deki değeri.</summary>
        private static float Curve(float[] at, float[] v, float t)
        {
            if (t <= at[0]) return v[0];
            for (int i = 1; i < at.Length; i++)
                if (t <= at[i]) return v[i - 1] + (v[i] - v[i - 1]) * (t - at[i - 1]) / Math.Max(1e-5f, at[i] - at[i - 1]);
            return v[v.Length - 1];
        }

        /// <summary>Kırık çizginin altında kalan alan (hızdan yola).</summary>
        private static float Area(float[] at, float[] v, float t)
        {
            float sum = 0f;
            for (int i = 1; i < at.Length && t > at[i - 1]; i++)
            {
                float end = Math.Min(t, at[i]), k = (end - at[i - 1]) / Math.Max(1e-5f, at[i] - at[i - 1]);
                sum += (end - at[i - 1]) * (v[i - 1] + (v[i] - v[i - 1]) * k * 0.5f);
            }
            return sum;
        }

        /// <summary>t anına kadar olmuş son olay (yoksa -1).</summary>
        private static int Last(float[] at, float t)
        {
            int lo = -1, hi = at.Length - 1;
            while (lo < hi)
            {
                int mid = (lo + hi + 1) / 2;
                if (at[mid] <= t) lo = mid;
                else hi = mid - 1;
            }
            return lo;
        }

        /// <summary>Her zaman aynı, dağınık görünen sayı (0..1).</summary>
        private static float Hash(int a, int b = 0)
        {
            unchecked
            {
                uint h = (uint)(a * 374761393 + b * 668265263);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
            }
        }

        private static Vec3 Around(float deg, float radius, float y = 0f) => new Vec3(0f, y, radius).Yaw(deg);

        /// <summary>Toplamı 360'ın katına yuvarlar: dönen parça sonunda dinlenme yerine gelir.</summary>
        private static float Whole(float deg) => (float)Math.Round(deg / 360f) * 360f;

        // ------------------------------------------------------------------
        //  Kumarhane: çark bir yana, top öbür yana; top sekerek bir sayıya düşer
        // ------------------------------------------------------------------

        /// <summary>Çarkın sırası (watch-art.js ile aynı); dinlenirken 0, saat 6 yönündedir ve top oradadır.</summary>
        private static readonly int[] Pockets =
        {
            0, 32, 15, 19, 4, 21, 2, 25, 17, 34, 6, 27, 13, 36, 11, 30, 8, 23, 10, 5, 24, 16, 33, 1, 20, 14, 31, 9, 22, 18, 29, 7, 28, 12, 35, 3, 26,
        };

        private static readonly HashSet<int> Reds = new HashSet<int> { 1, 3, 5, 7, 9, 12, 14, 16, 18, 19, 21, 23, 25, 27, 30, 32, 34, 36 };

        /// <summary>Topun gözdeki yerinin ortaya uzaklığı (SVG birimi).</summary>
        internal const float PocketRadius = 91f;

        private static float PocketDeg(int i) => i * 360f / Pockets.Length + 180f;

        /// <summary>Topun düştüğü sayı.</summary>
        public int Number => Pockets[_to];

        public static string NumberName(int n) => n == 0 ? "0 YEŞİL" : n + (Reds.Contains(n) ? " KIRMIZI" : " SİYAH");

        private static readonly float[] WheelT = { 0.1f, 0.8f, 6f, ShowTimes.RouletteStop }, WheelV = { 0f, 170f, 95f, 0f };
        private static readonly float[] BallT = { 0.2f, 0.6f, ShowTimes.RouletteDrop, 7.1f, 7.7f }, BallV = { 0f, -1020f, -470f, -150f, 0f };

        private void PlayRoulette(ShowPose p, float t)
        {
            // Kazanan sayı en üstte durur; önceki oyunun durduğu yerden devam edilir
            float start = _resumes ? -PocketDeg(_from) : 0f, end = -PocketDeg(_to);
            float total = Area(WheelT, WheelV, 99f), aim = end - start;
            aim += (float)Math.Round((total - aim) / 360f) * 360f;
            float wheel = start + Area(WheelT, WheelV, t) * aim / total;
            float rel = Area(BallT, BallV, 99f), turn = PocketDeg(_to) - PocketDeg(_from);
            turn += (float)Math.Round((rel - turn) / 360f) * 360f;
            float ball = wheel + PocketDeg(_from) + Area(BallT, BallV, t) * turn / rel;

            const float pocket = PocketRadius, track = 117f;
            float r = pocket + (track - pocket) * (Ease(0.1f, 0.4f, t) - Ease(ShowTimes.RouletteDrop, ShowTimes.RouletteHops[0], t)), lift = 0.03f * Ease(0.1f, 0.3f, t) * (1f - Ease(0.3f, 0.5f, t));
            for (int i = 1; i < ShowTimes.RouletteHops.Length; i++)
            {
                float a = ShowTimes.RouletteHops[i - 1], b = ShowTimes.RouletteHops[i];
                if (t <= a || t >= b) continue;
                float u = (t - a) / (b - a), hop = (float)Math.Sin(Math.PI * u);
                lift += hop * 0.045f * (b - a) / 0.35f;
                r += hop * (i % 2 == 0 ? -5f : 9f) * (b - a) / 0.35f;
            }
            p.Move(Wheel, default(Vec3), wheel);
            p.Move(Ball, Around(ball, r * K, lift) - Around(180f, pocket * K));
            p.Light = 1f - 0.25f * Span(t);
            p.Halo = Number == 0 ? 0x2FC76Au : 0xFFC850;
            float won = Ease(ShowTimes.RouletteStop, ShowTimes.RouletteStop + 0.25f, t);
            p.HaloPower = 0.35f * Ease(0f, 1f, t) * (1f - won) + won;
            if (won > 0f)
            {
                float beat = 0.75f + 0.25f * (float)Math.Cos((t - ShowTimes.RouletteStop) * 9f);
                p.Glow(Star, won, 0.8f + 0.25f * beat, Around(0f, 110f * K));
                p.Glow(Flash, won * 0.35f * beat, 1f, Around(0f, 110f * K));
                p.Caption = NumberName(Number);
            }
            else p.Caption = t < ShowTimes.RouletteDrop ? "Çark dönüyor…" : t < ShowTimes.RouletteHops[4] ? "Top düşüyor…" : null;
        }

        // ------------------------------------------------------------------
        //  Büyük Patlama: güç toplanır, kadrandan renkli patlamalar çıkar
        // ------------------------------------------------------------------

        private static readonly uint[][] BangColors =
        {
            new[] { 0xC070FFu, 0xFF7AE0u, 0x8A9BFFu }, new[] { 0x6FD0FFu, 0xB8F0FFu }, new[] { 0xFFC24Au, 0xFF8A3Au }, new[] { 0xFF6FCFu, 0xFFE07Au, 0x8FF0A0u, 0x7FB8FFu, 0xC78BFFu },
        };

        private static readonly Vec3[] BangAt = { new Vec3(0f, 0f, 0f), new Vec3(-0.42f, 0.1f, 0.4f), new Vec3(0.46f, 0.1f, 0.22f), new Vec3(0f, 0f, 0f) };

        private void PlayBang(ShowPose p, float t)
        {
            float first = ShowTimes.BangAt[0], span = Span(t, 1.2f, 1.2f);
            int k = Last(ShowTimes.BangAt, t);
            p.Halo = 0xA050FF;
            p.HaloPower = 0.7f * span;
            p.Light = 1f - 0.68f * span;
            p.Move(WatchShape.TourbillonPivot, default(Vec3), Whole(2900f) * Ease(0.3f, Length - 0.6f, t));
            p.HourTurn = 360f * Ease(first, Length - 1.2f, t);
            p.MinuteTurn = 4320f * Ease(first, Length - 1.2f, t);
            if (k < 0)
            {
                // Işıklar dışarıdan içeri toplanır, kadran titremeye başlar
                float u = t / first;
                p.Glow(Flash, u * u * 0.9f, 0.3f + 0.5f * u);
                p.ShakeX = (float)Math.Sin(t * 90f) * 0.006f * u * u;
                p.Caption = "Güç toplanıyor…";
                for (int i = 0; i < Sparks.Length; i++)
                {
                    float q = (t * (0.9f + u) + Hash(i, 1)) % 1f, deg = i * 360f / Sparks.Length + 40f * q;
                    p.Glow(Sparks[i], (float)Math.Sin(Math.PI * q) * u * 0.9f, 0.5f + 0.4f * (1f - q), Around(deg, 1.25f * (1f - q) + 0.05f), deg + 180f, BangColors[0][i % 3]);
                }
                return;
            }
            bool big = k == 0 || k == ShowTimes.BangAt.Length - 1;
            float since = t - ShowTimes.BangAt[k], life = big ? 1.9f : 1.3f;
            var colors = BangColors[k];
            var at = BangAt[k];
            float flash = Decay(since, 0.12f);
            p.Light += flash * (big ? 1.1f : 0.6f);
            p.Halo = WatchShape.Mix(0xA050FF, colors[0], Decay(since, 0.9f));
            p.HaloPower = Math.Min(1f, p.HaloPower + flash * 0.6f);
            p.Pulse = 1f + (big ? 0.05f : 0.02f) * Decay(since, 0.16f);
            p.ShakeX = (float)Math.Sin(t * 70f) * 0.02f * Decay(since, 0.18f);
            p.Glow(Flash, Decay(since, big ? 0.35f : 0.2f), big ? 1.5f : 0.8f, at);
            int per = big ? 2 : 1;
            for (int i = 0; i < per; i++)
            {
                float u = Clamp01((since - i * 0.14f) / (big ? 1.1f : 0.7f));
                if (u > 0f && u < 1f) p.Glow(Rings[i], (1f - u) * 0.9f, 0.2f + (big ? 3.6f : 1.7f) * (1f - (1f - u) * (1f - u)), at, 0f, colors[i % colors.Length]);
            }
            for (int i = 0; i < Sparks.Length; i++)
            {
                float u = since / (life * (0.75f + 0.25f * Hash(i, k)));
                if (u >= 1f) continue;
                float deg = i * 360f / Sparks.Length + Hash(i, k + 7) * 14f, go = (big ? 1.45f : 0.75f) * (0.65f + 0.35f * Hash(i, k + 3)) * (1f - (float)Math.Exp(-3.2f * u));
                var pos = at + Around(deg, go, 0.3f * go * Hash(i, k + 5));
                pos.Z -= 0.38f * u * u; // kıvılcımlar düşerek söner
                float turn = (float)(Math.Atan2(pos.X - at.X, pos.Z - at.Z - 0.3f * u) * 180.0 / Math.PI);
                p.Glow(Sparks[i], (1f - u * u) * (u > 0.55f ? 0.6f + 0.4f * Hash(i, (int)(t * 24f)) : 1f), big ? 1f - 0.4f * u : 0.7f - 0.3f * u, pos, turn, colors[i % colors.Length]);
            }
        }

        // ------------------------------------------------------------------
        //  Kodo: kalp atışı
        // ------------------------------------------------------------------

        internal const float TraceWidth = 206f;

        private void PlayHeart(ShowPose p, float t)
        {
            var at = ShowTimes.HeartAt;
            int k = Last(at, t);
            float span = Span(t, 0.7f, 1f);
            p.Light = 1f - 0.42f * span;
            p.Halo = 0xFF3040;
            p.HaloPower = 0.18f * span;
            float next = k + 1 < at.Length ? at[k + 1] : Length, beat = k < 0 ? 1f : next - at[k], since = k < 0 ? -1f : t - at[k];
            float lub = Decay(since, 0.09f), dub = Decay(since - beat * 0.3f, 0.07f), hit = Math.Max(lub, dub * 0.7f);
            p.HaloPower += 0.75f * hit;
            p.Pulse = 1f + 0.03f * hit;
            p.Glow(Flash, hit * 0.95f + 0.08f * span, 0.9f + 0.25f * hit);
            for (int i = 0; i < Rings.Length; i++)
            {
                // Her atış tourbillondan dışarı bir halka yollar
                int b = k - i;
                if (b < 0) continue;
                float u = (t - at[b]) / 1.1f;
                if (u < 1f) p.Glow(Rings[b % Rings.Length], (1f - u) * (1f - u), 0.45f + 2.1f * u);
            }
            // Tourbillon her atışta bir adım sıçrar; toplamı tam tur eder
            float step = 360f * 3f / at.Length, turn = k < 0 ? 0f : step * (k + Ease(0f, 0.16f, since));
            p.Move(WatchShape.TourbillonPivot, default(Vec3), turn);
            // Elektro: çizginin tepesi atışla aynı anda geçer
            float phase = k < 0 ? t / at[0] - 1f : k + Clamp01(since / beat);
            const float period = 118f, spike = 49f, whole = 236f;
            float head = ((spike + period * phase) % whole + whole) % whole;
            for (int i = 0; i < Trace.Length; i++)
            {
                float x = (i + 0.5f) * 240f / Trace.Length, behind = (head - x + whole) % whole;
                p.Glow(Trace[i], span * (float)Math.Pow(1f - behind / whole, 2.2), 1f);
            }
            if (k >= 0) p.Caption = "Nabız " + (int)Math.Round(60f / (k + 1 < at.Length ? beat : at[k] - at[k - 1]));
        }

        // ------------------------------------------------------------------
        //  Plazma: ortadan çerçeveye şimşekler, pırlantalar parlar
        // ------------------------------------------------------------------

        /// <summary>Parlayan pırlantaların çerçevedeki açısı (36 taşın üçte biri).</summary>
        internal static float GemDeg(int i) => i * 30f + 5f + i % 3 * 10f;

        private void PlayPlasma(ShowPose p, float t)
        {
            var at = ShowTimes.PlasmaAt;
            int k = Last(at, t), last = at.Length - 1;
            float since = k < 0 ? 9f : t - at[k], lit = Ease(at[0] - 0.05f, at[0] + 0.1f, t), on = lit * (1f - Ease(at[last] + 0.35f, at[last] + 0.9f, t)), charge = Ease(0f, at[0], t) * (1f - lit);
            float zap = Decay(since, k == last ? 0.3f : 0.07f), dim = Span(t, 1.2f, 1.2f);
            p.Light = 1f - 0.62f * dim + zap * (k == last ? 1.2f : 0.5f);
            p.Halo = k % 2 == 0 ? 0x9A7BFFu : 0x6FA8FFu;
            p.HaloPower = 0.5f * on + 0.3f * charge + 0.5f * zap * (k < 0 ? 0f : 1f);
            p.Glow(Flash, 0.9f * charge + (0.55f + 0.45f * zap) * on, 0.25f + 0.55f * charge + 0.5f * on + 0.5f * zap * on);
            if (k == last) p.Pulse = 1f + 0.03f * Decay(since, 0.15f);
            int tick = (int)(t * 24f);
            for (int i = 0; i < Bolts.Length; i++)
            {
                // Her patlamada şimşekler yer değiştirir, arada kıpırdanır
                bool strong = (i + k) % 3 == 0 || k == last;
                float deg = i * 45f + 70f * Hash(i, k + 40) + 9f * (float)Math.Sin(t * (2.1f + i * 0.37f) + i) + 5f * (Hash(i, tick) - 0.5f);
                float flick = Hash(i + 20, tick), power = strong ? 0.55f + 0.45f * flick : flick > 0.55f ? 0.5f * flick : 0.12f;
                if (k == last) power *= 0.3f + 0.7f * Decay(since, 0.4f);
                p.Glow(Bolts[i], power * on, 0.94f + 0.08f * Hash(i, tick + 5), default(Vec3), deg);
            }
            for (int i = 0; i < Gems.Length; i++)
            {
                float w = (t * 1.3f + Hash(i, 3) * 2f) % 2f, tw = w < 1f ? (float)Math.Sin(Math.PI * w) : 0f;
                p.Glow(Gems[i], Math.Max(tw * 0.9f, zap * Hash(i, k + 60)) * Math.Max(on, charge), 0.5f + 0.6f * tw, default(Vec3), 45f * w);
            }
            p.Move(WatchShape.TourbillonPivot, default(Vec3), 1440f * Ease(0.5f, Length - 0.5f, t));
            p.Caption = k < 0 ? "Yükleniyor…" : null;
        }

        // ------------------------------------------------------------------
        //  Gökkuşağı: çerçevedeki her taş bir nota
        // ------------------------------------------------------------------

        /// <summary>Çerçevedeki taşın rengi (saat 12'den başlayıp saat yönünde).</summary>
        internal static uint StoneColor(int i)
        {
            float[] deg = { 0f, 90f, 140f, 180f, 270f, 360f }, hue = { 0f, 52f, 130f, 205f, 282f, 360f };
            return Hue(Curve(deg, hue, i % 36 * 10f));
        }

        private static uint Hue(float h)
        {
            float C(float n)
            {
                float k = (n + h / 60f) % 6f;
                return 1f - Math.Max(0f, Math.Min(Math.Min(k, 4f - k), 1f)) * 0.86f;
            }
            return (uint)(C(5f) * 255f) << 16 | (uint)(C(3f) * 255f) << 8 | (uint)(C(1f) * 255f);
        }

        private readonly float[] _stone = new float[36];

        private void PlayRainbow(ShowPose p, float t)
        {
            var at = ShowTimes.RainbowAt;
            float dim = Span(t, 0.9f, 1.2f);
            Array.Clear(_stone, 0, 36);
            // Baştaki ve sondaki arp süpürmesi bütün çerçeveyi dolaşır
            float intro = at[0] - 2.2f * 60f / 138f;
            for (int i = 0; i < 36; i++)
            {
                _stone[i] = Decay(t - (intro + i * 0.024f), 0.3f);
                _stone[i] = Math.Max(_stone[i], Decay(t - (ShowTimes.RainbowFinale + i * 0.021f), 0.5f));
                float ch = t - ShowTimes.RainbowChord;
                if (ch > 0f) _stone[i] = Math.Max(_stone[i], Decay(ch, 0.9f) * (0.75f + 0.25f * (float)Math.Sin(t * 14f + i)));
            }
            int k = Last(at, t);
            for (int j = k; j >= 0 && j > k - 4; j--)
            {
                float since = t - at[j];
                // Do'dan sol'e beş ses çerçeveye yayılır; vuruştan iki yana ışık koşar
                int stone = (ShowTimes.RainbowNote[j] - 72) * 5 % 36;
                for (int d = -7; d <= 7; d++)
                {
                    int s = (stone + d + 36) % 36, a = Math.Abs(d);
                    float glow = a <= 2 ? Decay(since, 0.32f) : Decay(since - a * 0.028f, 0.1f) * 0.55f;
                    _stone[s] = Math.Max(_stone[s], glow);
                }
            }
            for (int i = 0; i < 36; i++) p.Glow(Stones[i], _stone[i], 0.75f + 0.45f * _stone[i]);
            p.Light = 1f - 0.62f * dim;
            uint color = k >= 0 && t < ShowTimes.RainbowFinale ? StoneColor((ShowTimes.RainbowNote[k] - 72) * 5 % 36) : Hue(t * 220f % 360f);
            float hit = k < 0 ? 0f : Decay(t - at[k], 0.35f), chord = Decay(t - ShowTimes.RainbowChord, 0.5f);
            p.Halo = color;
            p.HaloPower = dim * (0.35f + 0.5f * Math.Max(hit, chord));
            p.Glow(Flash, 0.16f * hit + 0.5f * chord, 0.9f, default(Vec3), 0f, color);
            for (int i = 0; i < 3; i++)
            {
                float u = (t - ShowTimes.RainbowChord - i * 0.16f) / 1.1f;
                if (u > 0f && u < 1f) p.Glow(Rings[i], 1f - u, 1.9f + 1.8f * u, default(Vec3), 0f, Hue(i * 120f + 20f));
            }
            p.Pulse = 1f + 0.02f * chord;
            p.Caption = t > 0.1f ? "Beethoven  ·  Neşeye Övgü" : null;
        }

        // ------------------------------------------------------------------
        //  Süper Motor: marş, rölanti, gaz
        // ------------------------------------------------------------------

        internal static float PipeX(int i) => i == 0 ? -100f : i == 1 ? -82f : i == 2 ? 82f : 100f;

        /// <summary>Pistonun yatıklığı: üst sıra sola, alt sıra baş aşağı ve sağa.</summary>
        internal static float PistonLean(int i) => i < 4 ? -8f : 188f;

        private static readonly float[] FirePhase = { 0f, 0.5f, 0.25f, 0.75f, 0.625f, 0.125f, 0.875f, 0.375f };

        private void PlayEngine(ShowPose p, float t)
        {
            float rpm = Curve(ShowTimes.EngineT, ShowTimes.EngineRpm, t), on = Ease(0.95f, 1.15f, t) * (1f - Ease(9.9f, 10.5f, t));
            // Krank gerçekte çok daha hızlı döner; göz seçsin diye yavaşlatılır
            float end = Length, crank = 7.5f * Area(ShowTimes.EngineT, ShowTimes.EngineRpm, t) + 0.5f * Math.Min(t, 10.4f), total = 7.5f * Area(ShowTimes.EngineT, ShowTimes.EngineRpm, end) + 0.5f * 10.4f;
            crank *= (float)Math.Round(total) / total;
            float settle = Ease(0f, 0.3f, t) * (1f - Ease(10.5f, 11f, t));
            for (int i = 0; i < Pistons.Length; i++)
            {
                float s = (float)Math.Sin(2.0 * Math.PI * (crank + FirePhase[i])) * settle * 7.2f * K;
                p.Move(Pistons[i], Around(PistonLean(i), s));
            }
            p.Move(Gears[0], default(Vec3), crank * 360f);
            p.Move(Gears[1], default(Vec3), -crank * 360f);
            float outPipe = Ease(0.05f, 0.55f, t) * (1f - Ease(10.6f, 11.2f, t)) * 0.27f;
            float pop = 0f;
            foreach (float a in ShowTimes.EnginePops) pop = Math.Max(pop, Decay(t - a, 0.1f));
            int tick = (int)(t * 30f);
            float fire = on * Clamp01((rpm - 0.3f) * 1.5f);
            for (int i = 0; i < Pipes.Length; i++)
            {
                p.Move(Pipes[i], new Vec3(0f, 0f, -outPipe));
                float f = Math.Max(fire * (0.7f + 0.3f * Hash(i, tick)), pop * (0.7f + 0.5f * Hash(i, tick + 9)));
                p.Glow(Flames[i], f, 0.55f + 0.35f * f, default(Vec3), 0f, rpm > 0.9f && Hash(i, tick / 2) > 0.45f ? 0x6FA0FFu : 0u, 0.6f + 1.3f * f);
            }
            float vib = (t < 1f ? rpm * 5f : on) * (0.0025f + 0.011f * rpm);
            p.ShakeX = (float)Math.Sin(t * 173f) * vib;
            p.ShakeZ = (float)Math.Sin(t * 211f + 1f) * vib * 0.7f;
            p.Glow(Flash, on * (0.18f + 0.5f * rpm) * (0.8f + 0.2f * Hash(3, tick)) + pop * 0.3f, 0.8f + 0.5f * rpm);
            p.MinuteTurn = 0f;
            p.Halo = 0xFF7A30;
            p.HaloPower = on * (0.2f + 0.7f * rpm) + 0.3f * pop;
            p.Light = 1f - 0.35f * Span(t) + 0.2f * pop;
            p.Move(WatchShape.TourbillonPivot, default(Vec3), crank * 360f);
            p.Caption = t < 0.25f ? null : t < 1f ? "Marş…" : on > 0.05f ? Thousands(900 + (int)(Math.Round(rpm * 80f) * 100f)) + " devir" : null;
        }

        private static string Thousands(int n) => n < 1000 ? n.ToString() : n / 1000 + "." + (n % 1000).ToString("000");

        // ------------------------------------------------------------------
        //  Tambur: darbuka
        // ------------------------------------------------------------------

        private void PlayDrum(ShowPose p, float t)
        {
            var at = ShowTimes.DrumAt;
            int k = Last(at, t), ring = 0;
            float span = Span(t, 0.4f, 1f), dum = 0f, turn = 0f;
            p.Light = 1f - 0.7f * span;
            p.Halo = 0xFFB030;
            for (int j = k; j >= 0 && t - at[j] < 0.9f; j--)
            {
                float since = t - at[j];
                bool low = ShowTimes.DrumNote[j] == 0;
                if (low)
                {
                    dum = Math.Max(dum, Decay(since, 0.13f));
                    float u = since / 0.75f;
                    if (u < 1f && ring < 2) p.Glow(Rings[ring++], (1f - u) * 0.9f, 0.2f + 2.2f * (1f - (1f - u) * (1f - u)));
                    for (int i = 0; i < 12; i++) Brighten(p, i, Decay(since, 0.16f) * 0.85f, 0xFFC850);
                }
                else
                {
                    // Tek vuruşları sırayla saat işaretlerinde çakar, karşısındakiyle birlikte
                    int spot = j * 5 % 12;
                    Brighten(p, spot, Decay(since, 0.2f), 0x8FE8FF);
                    Brighten(p, (spot + 6) % 12, Decay(since, 0.2f) * 0.8f, 0x8FE8FF);
                }
            }
            if (k >= 0) turn = 30f * (k + Ease(0f, 0.1f, t - at[k]));
            float all = 30f * at.Length;
            p.Move(WatchShape.TourbillonPivot, default(Vec3), turn * (float)Math.Ceiling(all / 360f) * 360f / all);
            p.Glow(Flash, dum * 0.9f, 0.6f + 0.6f * dum);
            p.HaloPower = 0.2f * span + 0.75f * dum;
            p.Pulse = 1f + 0.035f * dum;
            p.Caption = k < 0 || t - at[k] > 1f ? null : ShowTimes.DrumNote[k] == 0 ? "Düm" : "tek";
        }

        private static void Brighten(ShowPose p, int hour, float power, uint color)
        {
            ShowMove m;
            if (p.Moves.TryGetValue(Hours[hour], out m) && m.Glow >= power) return;
            p.Glow(Hours[hour], power, 0.7f + 0.6f * power, default(Vec3), 0f, color);
        }

        // ------------------------------------------------------------------
        //  Opera: perde kapanıp açılır, piyano gerçekten çalar
        // ------------------------------------------------------------------

        internal const int Folds = 9, LowKey = 53, HighKey = 93, WhiteKeys = 24;
        internal const float KeyWidth = 7.4f;

        internal static bool IsBlack(int note)
        {
            int n = note % 12;
            return n == 1 || n == 3 || n == 6 || n == 8 || n == 10;
        }

        /// <summary>Tuşun saatteki yeri (SVG x): beyazlar eşit aralıklı, siyahlar arada.</summary>
        internal static float KeyX(int note)
        {
            int white = 0;
            for (int n = LowKey; n < note; n++) if (!IsBlack(n)) white++;
            return 200f + (white - (WhiteKeys - 1) / 2f) * KeyWidth - (IsBlack(note) ? KeyWidth / 2f : 0f);
        }

        /// <summary>Klavyeye sığmayan nota sekizli atlayarak sığar.</summary>
        internal static int FitKey(int note)
        {
            while (note < LowKey) note += 12;
            while (note > HighKey) note -= 12;
            return note;
        }

        private readonly float[] _key = new float[HighKey - LowKey + 1];

        private void PlayOpera(ShowPose p, float t)
        {
            var at = Piece == 1 ? ShowTimes.EliseAt : ShowTimes.OperaAt;
            var note = Piece == 1 ? ShowTimes.EliseNote : ShowTimes.OperaNote;
            float lead = ShowTimes.OperaLead, end = Length, last = at[at.Length - 1];
            float play = Ease(lead - 0.5f, lead, t) * (1f - Ease(last + 0.7f, last + 1.4f, t));
            // Perde: kapanır, açılır, müzik biter; son akorla iki yandan selam verir
            float shut = Math.Max(Ease(0f, 0.75f, t) * (1f - Ease(1.05f, lead - 0.05f, t)), Ease(end - 1.5f, end - 0.85f, t) * (1f - Ease(end - 0.6f, end, t)));
            for (int i = 0; i < Curtain.Length; i++) FoldCurtain(p, i, shut);

            Array.Clear(_key, 0, _key.Length);
            int k = Last(at, t), hits = 0;
            float beat = 0f;
            for (int j = k; j >= 0 && t - at[j] < 0.5f; j--)
            {
                float since = t - at[j];
                int key = FitKey(note[j]) - LowKey;
                _key[key] = Math.Max(_key[key], since < 0.12f ? 1f : 1f - Ease(0.12f, 0.3f, since));
                beat = Math.Max(beat, Decay(since, 0.12f));
                if (hits < Hits.Length && since < 0.4f)
                    p.Glow(Hits[hits++], Decay(since, 0.14f), 0.75f, new Vec3((KeyX(key + LowKey) - 200f) * K, 0f, (280f - 322f) * K), 0f, IsBlack(key + LowKey) ? 0xFF9A50u : 0u);
            }
            for (int i = 0; i < _key.Length; i++) if (_key[i] > 0f) p.Move(Keys[i], new Vec3(0f, 0f, 0f), 0f, 9f * _key[i]);

            float spin = 360f * (float)Math.Round((last - lead) / 4.5f) * Clamp01((t - lead) / (last + 0.4f - lead));
            p.Move(Drums[0], default(Vec3), 0f, spin);
            p.Move(Drums[1], default(Vec3), 0f, spin);
            p.Move(Piano, new Vec3(0f, 0.004f * beat * play, 0f), 1.6f * play * (float)Math.Sin(t * 5.2f));
            var bob = p.Moves[Piano];
            bob.Scale = new Vec3(1f + 0.035f * beat * play, 1f, 1f + 0.035f * beat * play);
            p.Moves[Piano] = bob;

            p.Light = 1f - 0.4f * Span(t, 0.8f, 0.8f);
            p.Halo = 0xFFB060;
            p.HaloPower = 0.45f * Span(t) + 0.2f * beat * play;
            for (int i = 0; i < 2; i++) p.Glow(Spots[i], 0.36f * play, 1f, default(Vec3), 180f + (i == 0 ? -1f : 1f) * (14f + 9f * (float)Math.Sin(t * 0.9f + i)));
            // Piyanodan havalanan notalar
            for (int i = 0; i < Notes.Length; i++)
            {
                float u = ((t - lead) / 3.2f + i / (float)Notes.Length) % 1f;
                if (t < lead || u < 0f) continue;
                float drift = Hash(i, 2) * 1.0f - 0.2f;
                p.Glow(Notes[i], play * (float)Math.Sin(Math.PI * u), 0.8f + 0.5f * u, new Vec3(drift * u + 0.05f * (float)Math.Sin(t * 2.4f + i), 0.1f * u, 0.95f * u), 12f * (float)Math.Sin(t * 2f + i));
            }
            p.Caption = t < 0.2f ? null : Piece == 1 ? "Beethoven  ·  Für Elise" : "Mozart  ·  Türk Marşı";
        }

        /// <summary>
        /// Perdenin pilesi (kadranın ortasından x, en, boy): açıkken (shut 0) kenarda sıkışık, kapalıyken sahnenin önünde.
        /// Boyu, olduğu yerdeki kadran kadardır.
        /// </summary>
        internal static Vec3 Fold(int i, float shut, out float x)
        {
            const float edge = 122f, open = 3.3f, closed = edge / Folds;
            float gap = open + (closed - open) * shut, at = edge - gap * (i % Folds + 0.5f);
            x = (i < Folds ? -at : at) * K;
            return new Vec3(gap * 1.25f / 18f, 1f, ((float)Math.Sqrt(edge * edge - at * at) + 1.5f) / 125f);
        }

        private static void FoldCurtain(ShowPose p, int i, float shut)
        {
            float x0, x;
            Vec3 rest = Fold(i, 0f, out x0), now = Fold(i, shut, out x);
            p.Moves[Curtain[i]] = new ShowMove { Offset = new Vec3(x - x0, 0f, 0f), Scale = new Vec3(now.X / rest.X, 1f, now.Z / rest.Z) };
        }

        // ------------------------------------------------------------------
        //  Kaçış: iki küresel tourbillon çıldırır
        // ------------------------------------------------------------------

        private void PlayGimbals(ShowPose p, float t)
        {
            float v = Curve(ShowTimes.SpinT, ShowTimes.SpinSpeed, t), turns = Area(ShowTimes.SpinT, ShowTimes.SpinSpeed, t), all = Area(ShowTimes.SpinT, ShowTimes.SpinSpeed, 99f);
            float Turn(float perSecond) => turns / all * Whole(all * perSecond);
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? 1f : -1f;
                p.Move(HoopA[i], default(Vec3), 0f, 0f, s * Turn(700f));
                p.Move(HoopB[i], default(Vec3), 0f, s * Turn(1060f));
                p.Move(HoopC[i], default(Vec3), s * Turn(1600f));
                float beat = 0.85f + 0.15f * (float)Math.Sin(t * 31f + i * 2f);
                p.Glow(Swirl[i], v * v * beat, 0.95f + 0.1f * beat);
                p.Glow(Cores[i], (v - 0.25f) * 0.9f * beat, 0.5f + 0.5f * v);
            }
            for (int i = 0; i < Sparks.Length; i++)
            {
                // Hızlanınca halkalardan teğet kıvılcımlar savrulur
                float q = (t * 1.9f + Hash(i, 11)) % 1f, s = i % 2 == 0 ? 1f : -1f, deg = Hash(i, (int)(t * 1.9f + Hash(i, 11))) * 360f;
                float power = Clamp01((v - 0.55f) * 2.4f) * (1f - q);
                if (power <= 0.01f) continue;
                var center = new Vec3((i % 2 == 0 ? -47f : 47f) * K, 0f, -50f * K);
                var dir = Around(deg + 90f * s, 1f);
                p.Glow(Sparks[i], power, 0.9f - 0.4f * q, center + Around(deg, 0.19f) + dir * (0.5f * q), deg + 90f * s);
            }
            p.HourTurn = 360f * Ease(2.2f, 9.6f, t);
            p.MinuteTurn = 4320f * Ease(2.2f, 9.6f, t);
            p.ShakeX = (float)Math.Sin(t * 150f) * 0.005f * v * v;
            p.Halo = 0xFF4050;
            p.HaloPower = v;
            p.Light = 1f - 0.6f * v;
            p.Caption = v > 0.04f ? (int)Math.Round(v * 1600f / 6f) + " tur / dakika" : null;
        }

        // ------------------------------------------------------------------
        //  Ters Yüz: gövde kayar, takla atar, arkasındaki gece görünür
        // ------------------------------------------------------------------

        private void PlayFlip(ShowPose p, float t)
        {
            float[] a = ShowTimes.FlipOut, b = ShowTimes.FlipBack;
            float lift = Ease(a[0], a[1], t) * (1f - Ease(a[4], a[5], t)) + Ease(b[0], b[1], t) * (1f - Ease(b[4], b[5], t));
            float roll = 180f * (Ease(a[2], a[3], t) + Ease(b[2], b[3], t));
            // Gövde kalınlığının ortasından döner; kayışa değmemek için öne çıkar
            const float middle = -0.06f;
            double rad = roll * Math.PI / 180.0;
            var offset = new Vec3(middle * (float)Math.Sin(rad), middle - middle * (float)Math.Cos(rad) + 0.95f * lift, 0f);
            p.Move(WatchShape.BodyPivot, offset, 0f, 0f, roll);
            float night = Ease(a[5] - 0.3f, a[5] + 0.3f, t) * (1f - Ease(b[0] - 0.2f, b[0] + 0.2f, t));
            float chime = 0f;
            int k = Last(ShowTimes.FlipChimes, t);
            if (k >= 0) chime = Decay(t - ShowTimes.FlipChimes[k], 0.45f);
            p.Light = 1f - 0.38f * night;
            p.Halo = 0x6F86FF;
            p.HaloPower = night * (0.4f + 0.45f * chime);
            p.Glow(Flash, night * 0.3f * chime, 1f);
            for (int i = 0; i < Gems.Length; i++)
            {
                float tw = 0.5f + 0.5f * (float)Math.Sin(t * (1.7f + Hash(i, 4) * 2f) + i * 2.1f);
                bool rung = k >= 0 && (i + k) % 3 == 0;
                p.Glow(Gems[i], night * Math.Max(0.55f * tw * tw, rung ? chime : 0f), 0.7f + 0.5f * (rung ? chime : tw), default(Vec3), 20f * tw);
            }
            p.Caption = t < a[0] ? null : night > 0.5f ? "Arka yüz: İstanbul gecesi" : t < a[5] ? "Gövde dönüyor…" : t > b[0] ? "Yerine oturuyor…" : null;
        }
    }
}
