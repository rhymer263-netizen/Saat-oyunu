using System;
using System.Collections.Generic;
using System.Globalization;

namespace SaatOyunu.Core
{
    /// <summary>Oyundaki müzik parçaları.</summary>
    public enum MusicTrack
    {
        Shop = 0,    // gündüz: "Kapalıçarşı Curcunası" (Uşşak, 10/8): saz, kanun, ud, darbuka, saat tıkırtıları
        Evening = 1, // akşam: "Vapur" (Saba ney taksimi): dalga, vapur düdüğü, martılar, çay bardağı, saatler
        Chase = 2,   // kapkaç: 9/8 Roman havası (Hicaz): klarnet, cümbüş, darbuka, davul, kronometre
    }

    /// <summary>
    /// Müzik ses dosyası olmadan kodla üretilir. Batı akorları yerine Türk makamları (koma aralıklarıyla: Uşşak'ın
    /// segâhı, Hicaz'ın artık ikilisi, Saba'nın "acı" perdesi), aksak usuller (10/8 curcuna, 9/8 Roman) ve tek sesli
    /// heterofoni kullanılır: aynı ezgiyi saz düz, kanun süsleyerek çalar. Telliler Karplus-Strong tel modeliyle,
    /// ney ve klarnet nefes/kamış modeliyle üretilir. Dükkânın saatleri müziğin parçasıdır: gündüz parçasının
    /// sekizliği 18.000 vuruşlu bir kol saatinin tıkıdır (saniyede 5), duvar saati usulün iki yarısını vurur.
    /// Notalar döngünün sonunu aşarsa başa sarılır, yankı iki tur işlenir: döngü dikişsiz tekrar eder.
    /// Unity'den bağımsızdır: testler WAV olarak dışa aktarıp dinlemeyi sağlar (CoreTests: music komutu).
    /// </summary>
    public static class MusicSynth
    {
        public const int DefaultRate = 22050;
        private const double TargetRms = 0.15;

        /// <summary>Parçayı tek kanallı (mono) örnekler olarak üretir (-1..1).</summary>
        public static float[] Render(MusicTrack track, int rate = DefaultRate) => Mix(Compose(track), rate, null);

        /// <summary>Döngünün süresi (saniye).</summary>
        public static double Duration(MusicTrack track) => Compose(track).Length;

        /// <summary>Ayar için: her çalgının karışımdaki ortalama ve tepe seviyesi (normalleştirmeden önce).</summary>
        internal static List<KeyValuePair<string, double[]>> StemLevels(MusicTrack track, int rate = DefaultRate)
        {
            var song = Compose(track);
            var insts = new List<Inst>();
            foreach (var e in song.Events)
                if (!insts.Contains(e.Inst)) insts.Add(e.Inst);
            var list = new List<KeyValuePair<string, double[]>>();
            foreach (var inst in insts)
            {
                var data = Mix(song, rate, x => x == inst);
                double sum = 0, peak = 0;
                foreach (float f in data)
                {
                    sum += f * f;
                    peak = Math.Max(peak, Math.Abs(f));
                }
                list.Add(new KeyValuePair<string, double[]>(inst.ToString(), new[] { Math.Sqrt(sum / data.Length), peak }));
            }
            return list;
        }

        /// <summary>Test için tek bir nota (perde ölçümü): inst = Saz, Kanun, Oud, Cumbus, Ney, Klarnet.</summary>
        internal static float[] RenderNote(string inst, double midi, double seconds, int rate = DefaultRate)
        {
            var i = (Inst)Enum.Parse(typeof(Inst), inst);
            var e = new Ev { Inst = i, Time = 0, Dur = seconds, Pitch = midi, Vel = 0.9f };
            if (i == Inst.Ney || i == Inst.Klarnet)
                e.Line = new List<LineNote> { new LineNote { T = 0, D = seconds, P = midi, V = 0.9f } };
            return Voice(e, rate, new Rand(7));
        }

        // =====================================================================
        //  Nota kâğıdı
        // =====================================================================

        private enum Inst
        {
            Saz, Kanun, Oud, Cumbus, Ney, Klarnet, Whistle,
            Drone, Waves,
            Dum, Tek, Ka, Boom, Stick,
            Tick, Tock, Watch, Glass, Gong, Horn, Gull,
        }

        /// <summary>Üflemeli çalgının legato cümlesindeki bir nota (zaman cümlenin başına göre).</summary>
        private struct LineNote
        {
            public double T, D, P;
            public float V;
            public bool Tongue;
        }

        private sealed class Ev
        {
            public Inst Inst;
            public double Time, Dur, Pitch;
            public float Vel = 1f;
            public double SlideFrom = double.NaN;
            public double SlideTime = 0.06;
            public List<LineNote> Line;
        }

        private sealed class Song
        {
            public double Length;
            public double Room = 0.78, Damp = 0.4;
            public float Wet = 0.2f;
            public readonly ulong Seed;
            public readonly List<Ev> Events = new List<Ev>();
            private readonly Rand _hum;

            public Song(ulong seed)
            {
                Seed = seed;
                _hum = new Rand(seed ^ 0xABCDEFUL);
            }

            public Ev Add(Inst inst, double time, double dur, double pitch, float vel)
            {
                var e = new Ev { Inst = inst, Time = time, Dur = dur, Pitch = pitch, Vel = vel };
                Events.Add(e);
                return e;
            }

            /// <summary>İnsan eli: zamanlamada küçük kayma (saniye, standart sapma).</summary>
            public double Hum(double t, double sd) => t + _hum.Gauss() * sd;

            /// <summary>İnsan eli: vuruş gücünde küçük oynama.</summary>
            public float Vary(float v, double amount) => (float)Math.Max(0.05, v * (1 + _hum.Gauss() * amount));
        }

        /// <summary>Makam dizisi: karar perdesi (MIDI) ve perdelerin karara uzaklığı (sent; 1 koma ≈ 22,6 sent).</summary>
        private sealed class Makam
        {
            private readonly double _tonic;
            private readonly double[] _cents;

            public Makam(double tonic, params double[] cents)
            {
                _tonic = tonic;
                _cents = cents;
            }

            /// <summary>Derece (0 = karar, negatif = aşağısı) → kesirli MIDI perdesi.</summary>
            public double P(int degree)
            {
                int n = _cents.Length;
                int oct = (int)Math.Floor(degree / (double)n);
                int i = degree - oct * n;
                return _tonic + (_cents[i] + 1200.0 * oct) / 100.0;
            }
        }

        private struct Tok
        {
            public int Deg;
            public double Len;
            public bool Rest, Grace, Slide, Trem;
        }

        /// <summary>
        /// Ezgi yazımı: "3:2 2 1 r:2 0:3" = derece:uzunluk (birim; varsayılan 1), r = es.
        /// Sondaki işaretler: ^ üstten çarpma (süs), / alttan kayarak, ~ tremolo.
        /// </summary>
        private static List<Tok> Parse(string melody)
        {
            var list = new List<Tok>();
            foreach (string raw in melody.Split(new[] { ' ', '|' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var t = new Tok { Len = 1 };
                string x = raw;
                while (x.Length > 0)
                {
                    char c = x[x.Length - 1];
                    if (c == '^') t.Grace = true;
                    else if (c == '/') t.Slide = true;
                    else if (c == '~') t.Trem = true;
                    else break;
                    x = x.Substring(0, x.Length - 1);
                }
                int colon = x.IndexOf(':');
                string d = colon >= 0 ? x.Substring(0, colon) : x;
                if (colon >= 0) t.Len = double.Parse(x.Substring(colon + 1), NumberStyles.Float, CultureInfo.InvariantCulture);
                if (d == "r") t.Rest = true;
                else t.Deg = int.Parse(d, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
                list.Add(t);
            }
            return list;
        }

        private static bool Strong(double pos, int cycle, int[] accents)
        {
            if (cycle <= 0 || accents == null) return true;
            double r = Math.Round(pos);
            if (Math.Abs(pos - r) > 1e-6) return false;
            return Array.IndexOf(accents, (int)r % cycle) >= 0;
        }

        /// <summary>
        /// Telli çalgıya ezgi yazar (her nota ayrı tezene). ornate: saz yukarı adımlarda perdeye kayarak basar,
        /// kanun uzun notaları tremoloyla çalar ve güçlü zamanlarda üstten çarpma yapar.
        /// </summary>
        private static void Pluck(Song s, Inst inst, Makam m, string melody, double t0, double unit, int octave,
            float vel, int cycle, int[] accents, bool ornate)
        {
            double t = t0, pos = 0, prev = double.NaN;
            foreach (var k in Parse(melody))
            {
                double len = k.Len * unit;
                if (!k.Rest)
                {
                    double p = m.P(k.Deg) + 12 * octave;
                    bool strong = Strong(pos, cycle, accents);
                    float v = s.Vary(vel * (strong ? 1f : 0.72f), 0.08);
                    double at = s.Hum(t, 0.006);
                    bool trem = k.Trem || (ornate && inst == Inst.Kanun && k.Len >= 2);
                    if (trem)
                    {
                        double step = Math.Min(unit / 3, 0.075);
                        int count = Math.Max(1, (int)Math.Floor(len / step + 1e-6));
                        for (int i = 0; i < count; i++)
                            s.Add(inst, i == 0 ? at : s.Hum(at + i * step, 0.003), step * 1.3, p,
                                i == 0 ? v : v * (0.42f + 0.1f * (i % 2)));
                    }
                    else
                    {
                        var e = s.Add(inst, at, len, p, v);
                        bool slide = k.Slide || (ornate && inst == Inst.Saz && k.Len >= 2 && !double.IsNaN(prev) && prev < p);
                        if (slide && !double.IsNaN(prev))
                        {
                            e.SlideFrom = prev;
                            e.SlideTime = Math.Min(0.08, len * 0.35);
                        }
                    }
                    bool grace = k.Grace || (ornate && inst == Inst.Kanun && strong && k.Len >= 2);
                    if (grace) s.Add(inst, at - 0.05, 0.05, m.P(k.Deg + 1) + 12 * octave, v * 0.55f);
                    prev = p;
                }
                t += len;
                pos += k.Len;
            }
        }

        /// <summary>Üflemeli çalgıya legato bir cümle yazar: tek ses, notalar birbirine kayar.</summary>
        private static void Line(Song s, Inst inst, Makam m, string melody, double t0, double unit, int octave, float vel,
            int cycle, int[] accents)
        {
            var e = s.Add(inst, t0, 0, 0, 1f);
            e.Line = new List<LineNote>();
            double t = 0, pos = 0;
            bool afterRest = true;
            foreach (var k in Parse(melody))
            {
                double len = k.Len * unit;
                if (k.Rest)
                {
                    afterRest = true;
                    t += len;
                    pos += k.Len;
                    continue;
                }
                double p = m.P(k.Deg) + 12 * octave;
                bool strong = Strong(pos, cycle, accents);
                float v = s.Vary(vel * (strong ? 1f : 0.84f), 0.05);
                double start = t, d = len;
                if (k.Grace || k.Slide)
                {
                    double gl = k.Slide ? 0.08 : 0.06;
                    double gp = k.Slide ? p - 5 : m.P(k.Deg + 1) + 12 * octave;
                    if (afterRest || e.Line.Count == 0)
                    {
                        e.Line.Add(new LineNote { T = start, D = gl, P = gp, V = v * 0.9f, Tongue = true });
                        start += gl;
                        d -= gl;
                    }
                    else
                    {
                        // süsün süresi bir önceki notadan çalınır
                        var last = e.Line[e.Line.Count - 1];
                        last.D = Math.Max(0.04, last.D - gl);
                        e.Line[e.Line.Count - 1] = last;
                        e.Line.Add(new LineNote { T = start - gl, D = gl, P = gp, V = v * 0.9f });
                    }
                }
                e.Line.Add(new LineNote { T = start, D = d, P = p, V = v, Tongue = afterRest || strong });
                afterRest = false;
                t += len;
                pos += k.Len;
            }
            var end = e.Line[e.Line.Count - 1];
            e.Dur = end.T + end.D;
        }

        private struct Hit
        {
            public readonly double Pos;
            public readonly Inst Kind;
            public readonly float Vel;

            public Hit(double pos, Inst kind, float vel)
            {
                Pos = pos;
                Kind = kind;
                Vel = vel;
            }
        }

        private static void Drum(Song s, double t0, double unit, Hit[] pattern, float gain)
        {
            foreach (var h in pattern)
                s.Add(h.Kind, s.Hum(t0 + h.Pos * unit, 0.005), 0.3, 0, s.Vary(h.Vel * gain, 0.08));
        }

        /// <summary>Çay karıştırılır, kaşık bardağın kenarına iki kez vurulur.</summary>
        private static void TeaGlass(Song s, double t0, float gain)
        {
            double[] stir = { 0, 0.13, 0.27, 0.38, 0.52 };
            float[] sv = { 0.7f, 0.55f, 0.6f, 0.45f, 0.35f };
            for (int i = 0; i < stir.Length; i++) s.Add(Inst.Glass, s.Hum(t0 + stir[i], 0.01), 0.5, 0, sv[i] * 0.6f * gain);
            s.Add(Inst.Glass, t0 + 1.0, 0.5, 0, 0.85f * gain);
            s.Add(Inst.Glass, t0 + 1.12, 0.5, 0, 0.6f * gain);
        }

        private static Song Compose(MusicTrack track)
        {
            switch (track)
            {
                case MusicTrack.Evening: return ComposeEvening();
                case MusicTrack.Chase: return ComposeChase();
                default: return ComposeShop();
            }
        }

        // =====================================================================
        //  Gündüz: Kapalıçarşı Curcunası (Uşşak, 10/8)
        // =====================================================================

        private static readonly Hit[] Curcuna =
        {
            new Hit(0, Inst.Dum, 1f), new Hit(2, Inst.Ka, 0.45f), new Hit(3, Inst.Tek, 0.85f), new Hit(4, Inst.Ka, 0.35f),
            new Hit(5, Inst.Dum, 0.85f), new Hit(6, Inst.Ka, 0.4f), new Hit(7, Inst.Tek, 0.8f), new Hit(8, Inst.Ka, 0.45f),
            new Hit(9, Inst.Ka, 0.35f),
        };

        private static readonly Hit[] CurcunaLight =
        {
            new Hit(0, Inst.Dum, 0.8f), new Hit(3, Inst.Tek, 0.6f), new Hit(5, Inst.Dum, 0.7f), new Hit(7, Inst.Tek, 0.55f),
        };

        private static readonly Hit[] CurcunaFill =
        {
            new Hit(0, Inst.Dum, 1f), new Hit(2, Inst.Ka, 0.45f), new Hit(3, Inst.Tek, 0.85f), new Hit(4, Inst.Ka, 0.35f),
            new Hit(5, Inst.Dum, 0.85f), new Hit(6, Inst.Ka, 0.4f), new Hit(7, Inst.Tek, 0.8f), new Hit(8, Inst.Ka, 0.4f),
            new Hit(8.5, Inst.Ka, 0.45f), new Hit(9, Inst.Tek, 0.6f), new Hit(9.5, Inst.Tek, 0.75f),
        };

        private static Song ComposeShop()
        {
            const double E = 0.2;      // sekizlik = 18.000 vuruşlu bir kol saatinin bir tıkı (saniyede 5)
            const int Cyc = 10;        // curcuna: 3 + 2 + 2 + 3
            const double C = E * Cyc;  // bir devir: 2 sn; duvar saati her yarımda bir vurur
            const int Cycles = 24;
            var s = new Song(101) { Length = Cycles * C, Room = 0.74, Damp = 0.42, Wet = 0.24f };
            // Uşşak (karar dügâh = La): segâh bir koma pes, gerisi doğal
            var u = new Makam(57, 0, 181, 294, 498, 702, 792, 996);
            int[] groups = { 0, 3, 5, 7 };

            string[] a = { "3:3 2 3 4:2 3 2 1", "0:3 1 2 3:2 2:3", "3 4 5 4:2 3 2 3 2 1", "2 1 0 0:2 -1 0 0:3" };
            string[] b = { "4:3 5 6 7:2 6 5 4", "5 4 3 4 5 4 3 3:3", "6 7 6 5:2 4 5 4 3 2", "1 2 1 0:2 1 -1 0:3" };
            string[] taksim = { "3:2/ 4 3 2:2 1:4", "0:2 1 2 3:4/ r:2", "5:2/ 4 3 4:2 3:4", "2 1 2 1 0:6" };

            for (int c = 0; c < Cycles; c++)
            {
                double t = c * C;
                int part = c / 4; // 0-1: A, 2-3: B, 4: ud taksimi (ara), 5: A
                bool interlude = part == 4;

                // Ezgi: saz düz, kanun bir oktav yukarıdan süsleyerek (heterofoni)
                if (part == 0 || part == 1 || part == 5)
                {
                    string m = a[c % 4];
                    Pluck(s, Inst.Saz, u, m, t, E, 0, 0.85f, Cyc, groups, part > 0);
                    if (part > 0) Pluck(s, Inst.Kanun, u, m, t, E, 1, 0.6f, Cyc, groups, true);
                }
                else if (part == 2)
                {
                    Pluck(s, Inst.Kanun, u, b[c % 4], t, E, 1, 0.7f, Cyc, groups, true);
                }
                else if (part == 3)
                {
                    Pluck(s, Inst.Saz, u, b[c % 4], t, E, 0, 0.85f, Cyc, groups, true);
                    Pluck(s, Inst.Kanun, u, b[c % 4], t, E, 1, 0.55f, Cyc, groups, true);
                }
                else
                {
                    Pluck(s, Inst.Oud, u, taksim[c % 4], t, E, 0, 0.85f, Cyc, groups, false);
                }

                // Dem: udun kalın telleri (B bölümünde neva'ya, Re'ye geçer)
                bool onNeva = (part == 2 || part == 3) && c % 4 != 3;
                double root = onNeva ? u.P(3) - 12 : u.P(0) - 12;
                double fifth = onNeva ? u.P(0) : u.P(4) - 12;
                if (interlude)
                {
                    s.Add(Inst.Oud, s.Hum(t, 0.005), 1.9, root, 0.45f);
                    s.Add(Inst.Oud, s.Hum(t + 5 * E, 0.005), 0.9, fifth, 0.25f);
                }
                else
                {
                    float dv = part == 0 ? 0.42f : 0.55f;
                    s.Add(Inst.Oud, s.Hum(t, 0.006), 3 * E, root, s.Vary(dv, 0.06));
                    s.Add(Inst.Oud, s.Hum(t + 3 * E, 0.006), 2 * E, fifth, s.Vary(dv * 0.6f, 0.06));
                    s.Add(Inst.Oud, s.Hum(t + 5 * E, 0.006), 2 * E, root, s.Vary(dv * 0.85f, 0.06));
                    s.Add(Inst.Oud, s.Hum(t + 7 * E, 0.006), 3 * E, root + 12, s.Vary(dv * 0.5f, 0.06));
                }

                // Darbuka
                if (interlude) s.Add(Inst.Dum, s.Hum(t, 0.004), 0.3, 0, 0.45f);
                else if (part == 0) Drum(s, t, E, CurcunaLight, 0.8f);
                else Drum(s, t, E, c % 4 == 3 ? CurcunaFill : Curcuna, 0.9f);

                // Dükkânın saatleri (makine: kaymaz). Duvar saati usulün iki yarısını vurur.
                s.Add(Inst.Tick, t, 0.05, 0, 0.6f);
                s.Add(Inst.Tock, t + 5 * E, 0.05, 0, 0.5f);
                if (interlude || c < 2)
                    for (int k = 0; k < Cyc; k++)
                        s.Add(Inst.Watch, t + k * E + 0.003, 0.02, 0, (k % 2 == 0 ? 0.5f : 0.4f) * (interlude ? 1f : 0.6f));

                if (c == 17) TeaGlass(s, t + 0.9, 1f); // ara bölümde çay molası
                if (c == 19)
                    for (int k = 0; k < 12; k++) // kanunun yukarı süpürmesi: A bölümüne dönüş
                        s.Add(Inst.Kanun, t + 8 * E + k * 0.033, 0.25, u.P(3 + k), 0.25f + 0.035f * k);
            }
            return s;
        }

        // =====================================================================
        //  Akşam: Vapur (Saba ney taksimi, İstanbul akşamı)
        // =====================================================================

        private static Song ComposeEvening()
        {
            var s = new Song(202) { Length = 60, Room = 0.86, Damp = 0.45, Wet = 0.34f };
            // Saba (karar dügâh = La): segâh bir koma pes, dördüncü perde "saba" (Re bemol) acıtır
            var ney = new Makam(69, 0, 181, 294, 407, 679, 792, 996);
            var oud = new Makam(57, 0, 181, 294, 407, 679, 792, 996);

            s.Add(Inst.Drone, 0, s.Length, 45, 1f); // yaylı dem: La
            s.Add(Inst.Waves, 0, s.Length, 0, 1f);  // rıhtıma vuran dalgalar

            // Kapanmış dükkânın saatleri: duvar saati saniyede bir; vitrindeki iki kol saati 18.000 ve 21.600 vuruşla
            for (int k = 0; k < 60; k++) s.Add(k % 2 == 0 ? Inst.Tick : Inst.Tock, k, 0.05, 0, 0.42f);
            for (int k = 0; k < 300; k++) s.Add(Inst.Watch, 0.07 + k * 0.2, 0.02, 0, k % 2 == 0 ? 0.32f : 0.26f);
            for (int k = 0; k < 360; k++) s.Add(Inst.Watch, 0.031 + k / 6.0, 0.02, 0, k % 2 == 0 ? 0.24f : 0.2f);

            // Ney: dört cümle, aralarında nefes (süreler saniye)
            Line(s, Inst.Ney, ney, "0:1.6 1:0.5 2:1.2 1:0.4 2:0.4 3:1.4^ 2:0.8 1:1.0 0:2.2", 2.0, 1.0, 0, 0.85f, 0, null);
            Line(s, Inst.Ney, ney, "2:0.8 3:0.6 4:1.6 5:0.6 4:0.6 3:1.2 2:0.6 3:0.5 2:0.5 1:1.2 2:2.2", 15.2, 1.0, 0, 0.9f, 0, null);
            Line(s, Inst.Ney, ney, "4:0.7 5:0.7 6:1.8^ 5:0.5 6:0.4 5:0.5 4:1.2 3:0.8 4:0.6 3:0.5 2:2.0", 33.8, 1.0, 0, 0.95f, 0, null);
            Line(s, Inst.Ney, ney, "3:1.0 2:0.6 1:0.6 2:0.5 1:0.5 0:1.2 -1:0.8 0:0.6 1:0.9 0:3.0", 47.4, 1.0, 0, 0.85f, 0, null);

            // Ud cevap verir
            Pluck(s, Inst.Oud, oud, "2:0.3 1:0.3 0:1.2", 12.2, 1.0, 0, 0.6f, 0, null, false);
            s.Add(Inst.Oud, 13.0, 1.6, 45, 0.4f);
            Pluck(s, Inst.Oud, oud, "-7:0.5 0:0.5 2:0.4 1:0.4 0:2.0", 57.3, 1.0, 0, 0.55f, 0, null, false);

            TeaGlass(s, 13.9, 0.9f);                 // akşam çayı
            s.Add(Inst.Gong, 26.2, 4, 57, 0.8f);     // duvar saati buçuğu vurur (19.30)
            s.Add(Inst.Horn, 28.5, 2.8, 45, 0.9f);   // uzaktan vapur düdüğü
            s.Add(Inst.Gull, 44.0, 0.24, 0, 0.8f);   // martılar
            s.Add(Inst.Gull, 44.33, 0.22, 1, 0.9f);
            s.Add(Inst.Gull, 44.62, 0.26, -0.5, 0.7f);
            s.Add(Inst.Gull, 50.6, 0.22, -2, 0.5f);
            s.Add(Inst.Gull, 50.9, 0.24, -1.5, 0.45f);
            return s;
        }

        // =====================================================================
        //  Kovalamaca: Kapkaç (9/8 Roman havası, Hicaz)
        // =====================================================================

        private static readonly Hit[] Roman =
        {
            new Hit(0, Inst.Dum, 1f), new Hit(2, Inst.Tek, 0.8f), new Hit(3, Inst.Ka, 0.4f), new Hit(4, Inst.Dum, 0.85f),
            new Hit(5, Inst.Ka, 0.35f), new Hit(6, Inst.Tek, 0.8f), new Hit(7, Inst.Ka, 0.45f), new Hit(8, Inst.Tek, 0.75f),
        };

        private static readonly Hit[] RomanFill =
        {
            new Hit(0, Inst.Dum, 1f), new Hit(2, Inst.Tek, 0.8f), new Hit(3, Inst.Ka, 0.4f), new Hit(4, Inst.Dum, 0.85f),
            new Hit(5, Inst.Ka, 0.35f), new Hit(6, Inst.Tek, 0.6f), new Hit(6.5, Inst.Ka, 0.45f), new Hit(7, Inst.Tek, 0.65f),
            new Hit(7.5, Inst.Ka, 0.5f), new Hit(8, Inst.Tek, 0.8f), new Hit(8.5, Inst.Tek, 0.9f),
        };

        private static Song ComposeChase()
        {
            const double E = 0.12;
            const int Cyc = 9;         // 9/8 = 2 + 2 + 2 + 3
            const double C = E * Cyc;
            const int Cycles = 32;
            var s = new Song(303) { Length = Cycles * C, Room = 0.7, Damp = 0.5, Wet = 0.12f };
            // Hicaz (karar dügâh = La): Si bemol - Do diyez artık ikilisi
            var h = new Makam(69, 0, 113, 385, 498, 702, 792, 996);
            int[] groups = { 0, 2, 4, 6 };

            string[] a = { "4:2 3 2 3:2 2 1 0", "1 2 3 4 5:2 4 3 4", "4:2 5 4 3 2 3:3", "2 1 2 1 0:2 -1 0:2" };
            string[] a2 = { "4:2 3 2 3:2 2 1 0", "1 2 3 4 5:2^ 4 3 4", "4 6 5 4 3 2 3:3", "2 1 2 1 0:2 -1 0:2" };
            string[] b = { "7:2/ 6 7 8:2 7 6 5", "4:2 5 6 7:2 6 5 4", "5 4 3 4 5 4 3 2 3", "2:2 3 2 1:2 0:3" };

            // Klarnet: dört devirlik cümleler
            string[][] plan = { a, a2, b, b, a, a2, b };
            for (int p = 0; p < plan.Length; p++)
                Line(s, Inst.Klarnet, h, string.Join(" ", plan[p]), (2 + 4 * p) * C, E, 0, p == 6 ? 0.95f : 0.85f, Cyc, groups);
            // Nefes nefese: tiz La'da tril
            Line(s, Inst.Klarnet, h, "7:0.5 8:0.5 7:0.5 8:0.5 7:0.5 8:0.5 7:0.5 8:0.5 7:1", 30 * C, E, 0, 0.8f, 0, null);

            // Bekçi düdüğü
            s.Add(Inst.Whistle, 0.1, 0.14, 0, 0.9f);
            s.Add(Inst.Whistle, 0.36, 0.5, 0, 1f);

            for (int c = 0; c < Cycles; c++)
            {
                double t = c * C;
                int phrase = c < 2 ? -1 : (c - 2) / 4;   // -1: giriş, 0..6: klarnet cümleleri, 7: ara
                bool bPart = phrase == 2 || phrase == 3 || phrase == 6;
                bool brk = c >= 30;

                // Kronometre her sekizlikte tıklar
                for (int k = 0; k < Cyc; k++) s.Add(Inst.Watch, t + k * E, 0.02, 0, k == 0 ? 0.4f : 0.28f);

                if (brk)
                {
                    s.Add(Inst.Boom, t, 0.6, 0, 0.8f);
                    if (c == 30) s.Add(Inst.Dum, t, 0.3, 0, 1f);
                    else
                        for (int k = 0; k < 12; k++) // darbuka rulosu, döngünün başına
                            s.Add(k % 2 == 0 ? Inst.Tek : Inst.Ka, t + (3 + k * 0.5) * E, 0.2, 0, 0.3f + 0.055f * k);
                    continue;
                }

                // Darbuka ve davul
                Drum(s, t, E, c % 4 == 1 ? RomanFill : Roman, 0.9f);
                s.Add(Inst.Boom, s.Hum(t, 0.004), 0.6, 0, s.Vary(0.75f, 0.06));
                if (bPart) s.Add(Inst.Boom, s.Hum(t + 4 * E, 0.004), 0.6, 0, s.Vary(0.55f, 0.06));
                s.Add(Inst.Stick, s.Hum(t + 2 * E, 0.004), 0.1, 0, 0.5f);
                s.Add(Inst.Stick, s.Hum(t + 6 * E, 0.004), 0.1, 0, 0.5f);
                s.Add(Inst.Stick, s.Hum(t + 8 * E, 0.004), 0.1, 0, 0.4f);
                if (bPart) s.Add(Inst.Stick, s.Hum(t + 7 * E, 0.004), 0.1, 0, 0.3f);

                if (c == 0) continue;

                // Cümbüş: vurgulu eşlik (Re'ye geçen devirlerde Re), A tekrarında ezgiyi de bir oktav aşağıdan çalar
                int inPhrase = phrase >= 0 ? (c - 2) % 4 : 0;
                bool onD = phrase >= 0 && inPhrase == 2;
                double root = onD ? h.P(3) - 24 : h.P(0) - 12;
                double fifth = onD ? h.P(0) - 12 : h.P(4) - 12;
                double third = onD ? h.P(5) - 24 : h.P(2) - 12;
                bool doubling = phrase == 4 || phrase == 5;
                float vamp = doubling ? 0.55f : 0.85f;
                double[] vp = { root, fifth, root, fifth, root, fifth, root, third, fifth };
                float[] vv = { 0.8f, 0.45f, 0.6f, 0.45f, 0.7f, 0.45f, 0.6f, 0.5f, 0.5f };
                for (int k = 0; k < Cyc; k++)
                    s.Add(Inst.Cumbus, s.Hum(t + k * E, 0.005), k == 0 ? 2 * E : E * 0.9, vp[k], s.Vary(vv[k] * vamp, 0.08));
                if (doubling)
                    Pluck(s, Inst.Cumbus, h, plan[phrase][inPhrase], t, E, -1, 0.6f, Cyc, groups, false);
            }
            return s;
        }

        // =====================================================================
        //  Karıştırma
        // =====================================================================

        private static float Level(Inst i)
        {
            switch (i)
            {
                case Inst.Saz: return 0.55f;
                case Inst.Kanun: return 0.5f;
                case Inst.Oud: return 0.5f;
                case Inst.Cumbus: return 0.3f;
                case Inst.Ney: return 0.28f;
                case Inst.Klarnet: return 0.28f;
                case Inst.Whistle: return 0.25f;
                case Inst.Drone: return 0.1f;
                case Inst.Waves: return 0.25f;
                case Inst.Dum: return 0.28f;
                case Inst.Tek: return 0.36f;
                case Inst.Ka: return 0.4f;
                case Inst.Boom: return 0.25f;
                case Inst.Stick: return 0.24f;
                case Inst.Tick:
                case Inst.Tock: return 0.36f;
                case Inst.Watch: return 0.2f;
                case Inst.Glass: return 0.25f;
                case Inst.Gong: return 0.18f;
                case Inst.Horn: return 0.36f;
                case Inst.Gull: return 0.15f;
                default: return 0.3f;
            }
        }

        /// <summary>Yankıya giden pay.</summary>
        private static float Send(Inst i)
        {
            switch (i)
            {
                case Inst.Ney: return 0.45f;
                case Inst.Horn: return 0.8f;
                case Inst.Gull: return 0.7f;
                case Inst.Gong: return 0.5f;
                case Inst.Drone: return 0.3f;
                case Inst.Waves: return 0.2f;
                case Inst.Glass: return 0.3f;
                case Inst.Klarnet: return 0.22f;
                case Inst.Whistle: return 0.5f;
                case Inst.Dum:
                case Inst.Tek:
                case Inst.Ka:
                case Inst.Boom:
                case Inst.Stick: return 0.12f;
                case Inst.Tick:
                case Inst.Tock:
                case Inst.Watch: return 0.15f;
                default: return 0.25f;
            }
        }

        private static float[] Mix(Song song, int rate, Func<Inst, bool> only)
        {
            int n = (int)Math.Round(song.Length * rate);
            var dry = new float[n];
            var send = new float[n];
            for (int i = 0; i < song.Events.Count; i++)
            {
                var e = song.Events[i];
                if (only != null && !only(e.Inst)) continue;
                var r = new Rand(song.Seed * 1_000_003UL + (ulong)i * 7919UL + 17UL);
                bool texture = e.Inst == Inst.Waves || e.Inst == Inst.Drone;
                float[] v = texture ? Texture(e, n, rate, r) : Voice(e, rate, r);
                int start = texture ? 0 : (int)Math.Round(e.Time * rate);
                float g = Level(e.Inst), sd = Send(e.Inst);
                int j = ((start % n) + n) % n;
                for (int k = 0; k < v.Length; k++)
                {
                    float x = v[k] * g;
                    dry[j] += x;
                    send[j] += x * sd;
                    if (++j == n) j = 0;
                }
            }
            var wet = Reverb(send, rate, song.Room, song.Damp);
            var o = new float[n];
            for (int k = 0; k < n; k++) o[k] = dry[k] + wet[k] * song.Wet;
            DcBlockLoop(o, rate);
            if (only == null) Normalize(o);
            return o;
        }

        /// <summary>Ortalama ses düzeyini hedefe getirir, tepeleri yumuşakça sınırlar (en fazla 0,95).</summary>
        private static void Normalize(float[] o)
        {
            double sum = 0;
            foreach (float x in o) sum += x * x;
            double rms = Math.Sqrt(sum / Math.Max(1, o.Length));
            double g = TargetRms / Math.Max(rms, 1e-9);
            const double knee = 0.6, room = 0.35;
            for (int i = 0; i < o.Length; i++)
            {
                double x = o[i] * g, ax = Math.Abs(x);
                if (ax > knee) x = Math.Sign(x) * (knee + room * Math.Tanh((ax - knee) / room));
                o[i] = (float)x;
            }
        }

        /// <summary>Doğru akım (DC) süzgeci; döngü dikişsiz olsun diye iki tur.</summary>
        private static void DcBlockLoop(float[] o, int rate)
        {
            double R = 1 - 2 * Math.PI * 20.0 / rate;
            double x1 = 0, y1 = 0;
            var res = new float[o.Length];
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < o.Length; i++)
                {
                    double y = o[i] - x1 + R * y1;
                    x1 = o[i];
                    y1 = y;
                    if (pass == 1) res[i] = (float)y;
                }
            Array.Copy(res, o, o.Length);
        }

        /// <summary>Freeverb benzeri oda yankısı. İki tur: döngünün sonundaki kuyruk başa taşınır.</summary>
        private static float[] Reverb(float[] input, int rate, double room, double damp)
        {
            int n = input.Length;
            double sc = rate / 44100.0;
            int[] cl = { 1116, 1188, 1277, 1356, 1422, 1557 };
            int[] al = { 556, 441, 341, 225 };
            var cb = new float[cl.Length][];
            var ci = new int[cl.Length];
            var cf = new double[cl.Length];
            for (int c = 0; c < cl.Length; c++) cb[c] = new float[Math.Max(1, (int)(cl[c] * sc))];
            var ab = new float[al.Length][];
            var ai = new int[al.Length];
            for (int a = 0; a < al.Length; a++) ab[a] = new float[Math.Max(1, (int)(al[a] * sc))];
            var o = new float[n];
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < n; i++)
                {
                    double x = input[i] * 0.03;
                    double sum = 0;
                    for (int c = 0; c < cb.Length; c++)
                    {
                        var b = cb[c];
                        int k = ci[c];
                        double y = b[k];
                        cf[c] = y * (1 - damp) + cf[c] * damp;
                        b[k] = (float)(x + cf[c] * room);
                        ci[c] = k + 1 == b.Length ? 0 : k + 1;
                        sum += y;
                    }
                    for (int a = 0; a < ab.Length; a++)
                    {
                        var b = ab[a];
                        int k = ai[a];
                        double bo = b[k];
                        double outv = -sum + bo;
                        b[k] = (float)(sum + bo * 0.5);
                        ai[a] = k + 1 == b.Length ? 0 : k + 1;
                        sum = outv;
                    }
                    if (pass == 1) o[i] = (float)sum;
                }
            return o;
        }

        // =====================================================================
        //  Çalgılar
        // =====================================================================

        private static double Hz(double midi) => 440.0 * Math.Pow(2.0, (midi - 69.0) / 12.0);
        private static double Clamp01(double x) => x < 0 ? 0 : x > 1 ? 1 : x;

        private static float[] Voice(Ev e, int rate, Rand r)
        {
            switch (e.Inst)
            {
                case Inst.Saz: return StringVoice(e, rate, r, SazSpec);
                case Inst.Kanun: return StringVoice(e, rate, r, KanunSpec);
                case Inst.Oud: return StringVoice(e, rate, r, OudSpec);
                case Inst.Cumbus: return StringVoice(e, rate, r, CumbusSpec);
                case Inst.Ney: return Wind(e, rate, r, true);
                case Inst.Klarnet: return Wind(e, rate, r, false);
                case Inst.Whistle: return Whistle(e, rate, r);
                case Inst.Dum: return Dum(e.Vel, rate, r);
                case Inst.Tek: return Tek(e.Vel, rate, r, 1.0, 1.0);
                case Inst.Ka: return Tek(e.Vel * 0.6f, rate, r, 0.93, 0.7);
                case Inst.Boom: return Boom(e.Vel, rate, r);
                case Inst.Stick: return Stick(e.Vel, rate, r);
                case Inst.Tick: return Modal(e.Vel, rate, r, TickModes);
                case Inst.Tock: return Modal(e.Vel, rate, r, TockModes);
                case Inst.Watch: return Modal(e.Vel, rate, r, WatchModes);
                case Inst.Glass: return Modal(e.Vel, rate, r, GlassModes);
                case Inst.Gong: return Gong(e, rate, r);
                case Inst.Horn: return Horn(e, rate, r);
                case Inst.Gull: return Gull(e, rate, r);
                default: return new float[0];
            }
        }

        // ---------------- Telliler (Karplus-Strong) ----------------

        private sealed class StringSpec
        {
            public int Courses;       // aynı perdeye akortlu tel sayısı (çift/üçlü tel)
            public double Detune;     // teller arası akort farkı (sent)
            public double T60;        // sönme süresi (sn)
            public double LoopB;      // tel kaybı: 0.5 = koyu (ud), 0.25 = parlak (cümbüş)
            public double Soft;       // tezenenin yumuşaklığı (0 sert, 0.9 yumuşak)
            public double PluckPos;   // telin neresinden vurulduğu (köprüye yakınlık)
            public double Release;    // nota bitince telin susması (sn)
            public double BodyF, BodyQ, BodyMix; // gövde rezonansı
            public double MaxRing;
        }

        private static readonly StringSpec SazSpec = new StringSpec
        {
            Courses = 2, Detune = 4, T60 = 2.4, LoopB = 0.3, Soft = 0.12, PluckPos = 0.13, Release = 0.07,
            BodyF = 420, BodyQ = 1.4, BodyMix = 0.3, MaxRing = 3,
        };

        private static readonly StringSpec KanunSpec = new StringSpec
        {
            Courses = 3, Detune = 3, T60 = 1.7, LoopB = 0.36, Soft = 0.2, PluckPos = 0.19, Release = 0.14,
            BodyF = 950, BodyQ = 1.2, BodyMix = 0.25, MaxRing = 2.5,
        };

        private static readonly StringSpec OudSpec = new StringSpec
        {
            Courses = 2, Detune = 2.5, T60 = 1.5, LoopB = 0.5, Soft = 0.5, PluckPos = 0.17, Release = 0.1,
            BodyF = 260, BodyQ = 1.1, BodyMix = 0.4, MaxRing = 2.5,
        };

        private static readonly StringSpec CumbusSpec = new StringSpec
        {
            Courses = 2, Detune = 6, T60 = 0.9, LoopB = 0.22, Soft = 0.04, PluckPos = 0.09, Release = 0.05,
            BodyF = 1750, BodyQ = 2.0, BodyMix = 0.35, MaxRing = 1.5,
        };

        private static float[] StringVoice(Ev e, int rate, Rand r, StringSpec sp)
        {
            double hold = Math.Min(e.Dur, sp.MaxRing);
            int len = (int)((hold + sp.Release) * rate) + 1;
            var o = new float[len];
            for (int c = 0; c < sp.Courses; c++)
            {
                double det = sp.Courses == 1 ? 0 : (c - (sp.Courses - 1) / 2.0) * sp.Detune / 100.0;
                KarplusStrong(o, e, rate, r, sp, det, 1.0 / Math.Sqrt(sp.Courses));
            }
            if (sp.BodyMix > 0)
            {
                var bp = Biquad.BandPass(sp.BodyF, sp.BodyQ, rate);
                for (int n = 0; n < len; n++) o[n] = (float)(o[n] + sp.BodyMix * 2.0 * bp.Run(o[n]));
            }
            int holdN = (int)(hold * rate);
            int relN = Math.Max(1, len - holdN);
            for (int n = holdN; n < len; n++)
            {
                double x = 1 - (n - holdN) / (double)relN;
                o[n] *= (float)(x * x);
            }
            return o;
        }

        private static void KarplusStrong(float[] o, Ev e, int rate, Rand r, StringSpec sp, double detune, double gain)
        {
            double p1 = e.Pitch + detune;
            double p0 = double.IsNaN(e.SlideFrom) ? p1 : e.SlideFrom + detune;
            double fMin = Hz(Math.Min(p0, p1));
            int size = (int)(rate / fMin) + 8;
            var buf = new float[size];
            int w = 0;

            // Tezene: kısa gürültü patlaması; yumuşak vuruşta daha koyu, vurulan yer bazı harmonikleri söndürür
            int exLen = Math.Max(2, (int)(rate / Hz(p0)));
            var ex = new double[exLen];
            double soft = Math.Min(0.92, sp.Soft + (1 - e.Vel) * 0.3), lp = 0, mean = 0;
            for (int i = 0; i < exLen; i++)
            {
                lp += (1 - soft) * (r.Noise() - lp);
                ex[i] = lp;
                mean += lp;
            }
            mean /= exLen;
            int pp = Math.Max(1, (int)(exLen * sp.PluckPos));

            double b = sp.LoopB;
            int slideN = double.IsNaN(e.SlideFrom) ? 0 : (int)(e.SlideTime * rate);
            double gConst = Math.Pow(0.001, 1.0 / (Hz(p1) * sp.T60));
            double delayConst = rate / Hz(p1) - b;
            double prevRead = 0;
            for (int n = 0; n < o.Length; n++)
            {
                double delay = delayConst, g = gConst;
                if (n < slideN)
                {
                    double x = n / (double)slideN;
                    x = x * x * (3 - 2 * x);
                    double f = Hz(p0 + (p1 - p0) * x);
                    delay = rate / f - b;
                    g = Math.Pow(0.001, 1.0 / (f * sp.T60));
                }
                double rp = w - delay;
                while (rp < 0) rp += size;
                int i0 = (int)rp;
                double fr = rp - i0;
                if (i0 >= size) i0 -= size;
                int i1 = i0 + 1 == size ? 0 : i0 + 1;
                double d = buf[i0] * (1 - fr) + buf[i1] * fr;
                double filtered = (1 - b) * d + b * prevRead;
                prevRead = d;
                double exc = 0;
                if (n < exLen) exc = ((ex[n] - mean) - (n >= pp ? ex[n - pp] - mean : 0)) * e.Vel;
                double y = exc + g * filtered;
                buf[w] = (float)y;
                w = w + 1 == size ? 0 : w + 1;
                o[n] += (float)(y * gain);
            }
        }

        // ---------------- Üflemeliler: ney, klarnet ----------------

        private static float[] Wind(Ev e, int rate, Rand r, bool ney)
        {
            var notes = e.Line;
            double rel = ney ? 0.45 : 0.12;
            int len = (int)((e.Dur + rel) * rate) + 1;
            var o = new float[len];
            if (notes == null || notes.Count == 0) return o;
            double glide = ney ? 0.1 : 0.035;
            double vibRate = ney ? 4.8 : 5.6, vibDepth = ney ? 0.14 : 0.09;
            double atk = 1 - Math.Exp(-1.0 / ((ney ? 0.07 : 0.012) * rate));
            double dec = 1 - Math.Exp(-1.0 / ((ney ? 0.12 : 0.04) * rate));
            double phase = 0, amp = 0, flutter = 0, lastAttack = -10, lp1 = 0, lp2 = 0;
            bool sounding = false;
            var breathBand = new Svf();
            var hiss = new Svf();
            var formant = new Svf();
            int ni = 0;
            for (int n = 0; n < len; n++)
            {
                double t = n / (double)rate;
                while (ni + 1 < notes.Count && t >= notes[ni + 1].T) ni++;
                var cur = notes[ni];
                bool inNote = t >= cur.T && t < cur.T + cur.D;
                double dt = t - cur.T;
                if (inNote && !sounding)
                {
                    sounding = true;
                    lastAttack = t;
                }

                double p = cur.P;
                if (ni > 0 && dt < glide && notes[ni - 1].T + notes[ni - 1].D >= cur.T - 0.02)
                {
                    double x = Math.Max(0, dt) / glide;
                    x = x * x * (3 - 2 * x);
                    p = notes[ni - 1].P + (cur.P - notes[ni - 1].P) * x;
                }
                if (!ney && cur.Tongue && dt >= 0 && dt < 0.05) p -= 0.35 * (1 - dt / 0.05); // alttan tutturma
                double vd = vibDepth * Clamp01((dt - 0.18) / 0.4) * (cur.D > 0.3 ? 1 : 0.25);
                p += vd * Math.Sin(2 * Math.PI * vibRate * t);
                if (ney)
                {
                    flutter += (r.Noise() - flutter) * 0.0005;
                    p += flutter * 3;
                }
                double f = Hz(p);
                phase += f / rate;
                if (phase >= 1) phase -= 1;

                double target = inNote ? cur.V : 0;
                if (inNote && ney && cur.D > 0.6) target *= 0.78 + 0.22 * Math.Sin(Math.PI * Clamp01(dt / cur.D));
                amp += (target - amp) * (target > amp ? atk : dec);
                if (!inNote && amp < 0.002) sounding = false;
                double a = amp;
                if (!ney && cur.Tongue && inNote && dt < 0.045) a *= 0.5 + 0.5 * dt / 0.045;

                double nz = r.Noise();
                double s;
                if (ney)
                {
                    double ph = 2 * Math.PI * phase;
                    double tone = Math.Sin(ph) + 0.2 * Math.Sin(2 * ph) + 0.06 * Math.Sin(3 * ph) + 0.025 * Math.Sin(4 * ph);
                    double breath = breathBand.Band(nz, f, 4.0, rate) * 1.6 + hiss.High(nz, 2800, 0.7, rate) * 0.12;
                    double chiff = Math.Exp(-(t - lastAttack) / 0.06) * 0.8;
                    s = tone * 0.7 + breath * (0.32 + chiff);
                }
                else
                {
                    double dtp = f / rate;
                    double sq = (phase < 0.5 ? 1.0 : -1.0) + PolyBlep(phase, dtp) - PolyBlep((phase + 0.5) % 1.0, dtp);
                    double saw = 2 * phase - 1 - PolyBlep(phase, dtp);
                    double raw = 0.78 * sq + 0.22 * saw;
                    double k = 1 - Math.Exp(-2 * Math.PI * (900 + 2600 * a) / rate);
                    lp1 += k * (raw - lp1);
                    lp2 += k * (lp1 - lp2);
                    double form = formant.Band(raw, 1450, 2.5, rate);
                    s = Math.Tanh((lp2 * 0.9 + form * 0.35 + nz * 0.02) * 1.3);
                }
                o[n] = (float)(s * a);
            }
            return o;
        }

        private static double PolyBlep(double t, double dt)
        {
            if (t < dt)
            {
                t /= dt;
                return t + t - t * t - 1.0;
            }
            if (t > 1.0 - dt)
            {
                t = (t - 1.0) / dt;
                return t * t + t + t + 1.0;
            }
            return 0.0;
        }

        /// <summary>Bekçi düdüğü: içindeki bilye sesi titretir.</summary>
        private static float[] Whistle(Ev e, int rate, Rand r)
        {
            int len = (int)((e.Dur + 0.06) * rate);
            var o = new float[len];
            double ph = 0;
            for (int n = 0; n < len; n++)
            {
                double t = n / (double)rate;
                double env = t < 0.012 ? t / 0.012 : t > e.Dur ? Math.Max(0, 1 - (t - e.Dur) / 0.05) : 1;
                double trill = Math.Sin(2 * Math.PI * 31 * t);
                ph += 2 * Math.PI * (2850 + 140 * trill) / rate;
                o[n] = (float)((Math.Sin(ph) * (0.75 + 0.25 * trill) + r.Noise() * 0.08) * env * e.Vel);
            }
            return o;
        }

        // ---------------- Vurmalılar ----------------

        private static float[] Dum(float vel, int rate, Rand r)
        {
            int len = (int)(0.45 * rate);
            var o = new float[len];
            double ph = 0, lp = 0;
            for (int n = 0; n < len; n++)
            {
                double t = n / (double)rate;
                ph += 2 * Math.PI * (78 + 85 * Math.Exp(-t / 0.018)) / rate;
                double body = Math.Sin(ph) * Math.Exp(-t / 0.2);
                double over = Math.Sin(ph * 2.31) * Math.Exp(-t / 0.05) * 0.25;
                lp += 0.15 * (r.Noise() - lp);
                double thump = lp * Math.Exp(-t / 0.01) * 0.9;
                o[n] = (float)((body + over + thump) * vel);
            }
            return o;
        }

        private static float[] Tek(float vel, int rate, Rand r, double tune, double decay)
        {
            int len = (int)(0.18 * rate);
            var o = new float[len];
            double prev = 0;
            double nyq = rate * 0.45;
            for (int n = 0; n < len; n++)
            {
                double t = n / (double)rate;
                double nz = r.Noise();
                double snap = (nz - prev) * Math.Exp(-t / 0.004) * 0.5;
                prev = nz;
                double s = snap;
                if (1180 * tune < nyq) s += Math.Sin(2 * Math.PI * 1180 * tune * t) * Math.Exp(-t / (0.045 * decay)) * 0.6;
                if (1830 * tune < nyq) s += Math.Sin(2 * Math.PI * 1830 * tune * t) * Math.Exp(-t / (0.03 * decay)) * 0.4;
                if (2650 * tune < nyq) s += Math.Sin(2 * Math.PI * 2650 * tune * t) * Math.Exp(-t / (0.02 * decay)) * 0.3;
                o[n] = (float)(s * vel);
            }
            return o;
        }

        /// <summary>Davulun tokmak yüzü: derin gümbürtü.</summary>
        private static float[] Boom(float vel, int rate, Rand r)
        {
            int len = (int)(0.8 * rate);
            var o = new float[len];
            double ph = 0, lp = 0;
            for (int n = 0; n < len; n++)
            {
                double t = n / (double)rate;
                ph += 2 * Math.PI * (52 + 60 * Math.Exp(-t / 0.035)) / rate;
                double body = Math.Sin(ph) * Math.Exp(-t / 0.42);
                double skin = Math.Sin(ph * 1.6) * Math.Exp(-t / 0.09) * 0.3;
                lp += 0.2 * (r.Noise() - lp);
                double click = lp * Math.Exp(-t / 0.008) * 0.8;
                o[n] = (float)((body + skin + click) * vel);
            }
            return o;
        }

        /// <summary>Davulun çubuk yüzü: ince deride kuru şaklama.</summary>
        private static float[] Stick(float vel, int rate, Rand r)
        {
            int len = (int)(0.12 * rate);
            var o = new float[len];
            double prev = 0;
            for (int n = 0; n < len; n++)
            {
                double t = n / (double)rate;
                double nz = r.Noise();
                double crack = (nz - prev) * Math.Exp(-t / 0.018) * 0.6;
                prev = nz;
                double ring = Math.Sin(2 * Math.PI * 2300 * t) * Math.Exp(-t / 0.03) * 0.3
                              + Math.Sin(2 * Math.PI * 3400 * t) * Math.Exp(-t / 0.02) * 0.2;
                o[n] = (float)((crack + ring) * vel);
            }
            return o;
        }

        // ---------------- Metal ve cam: saat tıkı, kol saati, çay bardağı ----------------

        private sealed class Modes
        {
            public double[] F, D, A;
            public double Click, ClickDecay, Len;
        }

        private static readonly Modes TickModes = new Modes
        {
            F = new[] { 3150.0, 4720, 6810 }, D = new[] { 0.014, 0.01, 0.007 }, A = new[] { 0.5, 0.35, 0.25 },
            Click = 0.6, ClickDecay = 0.0012, Len = 0.06,
        };

        private static readonly Modes TockModes = new Modes
        {
            F = new[] { 2380.0, 3570, 5180 }, D = new[] { 0.018, 0.012, 0.008 }, A = new[] { 0.55, 0.35, 0.2 },
            Click = 0.5, ClickDecay = 0.0015, Len = 0.07,
        };

        private static readonly Modes WatchModes = new Modes
        {
            F = new[] { 5200.0, 7350, 8900 }, D = new[] { 0.005, 0.004, 0.003 }, A = new[] { 0.45, 0.35, 0.2 },
            Click = 0.7, ClickDecay = 0.0006, Len = 0.025,
        };

        private static readonly Modes GlassModes = new Modes
        {
            F = new[] { 3390.0, 3404, 5060, 7240, 9150 }, D = new[] { 0.42, 0.4, 0.25, 0.15, 0.08 },
            A = new[] { 0.35, 0.3, 0.35, 0.22, 0.1 }, Click = 0.25, ClickDecay = 0.0008, Len = 0.6,
        };

        private static float[] Modal(float vel, int rate, Rand r, Modes m)
        {
            int len = (int)(m.Len * rate);
            var o = new float[len];
            double prev = 0, nyq = rate * 0.45;
            for (int n = 0; n < len; n++)
            {
                double t = n / (double)rate;
                double s = 0;
                for (int k = 0; k < m.F.Length; k++)
                    if (m.F[k] < nyq) s += m.A[k] * Math.Sin(2 * Math.PI * m.F[k] * t) * Math.Exp(-t / m.D[k]);
                double nz = r.Noise();
                s += m.Click * (nz - prev) * Math.Exp(-t / m.ClickDecay);
                prev = nz;
                o[n] = (float)(s * vel);
            }
            return o;
        }

        /// <summary>Duvar saatinin tel gongu (vuruş): ahenksiz kısmi sesler, yavaş sönüm.</summary>
        private static float[] Gong(Ev e, int rate, Rand r)
        {
            double f0 = Hz(e.Pitch);
            double[] ratio = { 1, 1.0045, 2.76, 5.4, 8.93 };
            double[] dec = { 3.4, 3.1, 1.7, 0.8, 0.35 };
            double[] amp = { 0.45, 0.3, 0.38, 0.22, 0.12 };
            int len = (int)(4.5 * rate);
            var o = new float[len];
            double lp = 0, nyq = rate * 0.45;
            for (int n = 0; n < len; n++)
            {
                double t = n / (double)rate;
                double s = 0;
                for (int k = 0; k < ratio.Length; k++)
                    if (f0 * ratio[k] < nyq) s += amp[k] * Math.Sin(2 * Math.PI * f0 * ratio[k] * t) * Math.Exp(-t / dec[k]);
                lp += 0.3 * (r.Noise() - lp);
                s += lp * Math.Exp(-t / 0.004) * 0.3;
                o[n] = (float)(s * e.Vel);
            }
            return o;
        }

        /// <summary>Uzaktan vapur düdüğü: iki borulu, kalın, yavaş açılan.</summary>
        private static float[] Horn(Ev e, int rate, Rand r)
        {
            int len = (int)((e.Dur + 1.0) * rate);
            var o = new float[len];
            double[] pitch = { e.Pitch, e.Pitch + 3.0 };
            var ph = new double[2];
            double lp1 = 0, lp2 = 0, nlp = 0;
            double k = 1 - Math.Exp(-2 * Math.PI * 520 / rate);
            for (int n = 0; n < len; n++)
            {
                double t = n / (double)rate;
                double env = t < 0.35 ? Math.Pow(t / 0.35, 2) : t < e.Dur ? 1 : Math.Exp(-(t - e.Dur) / 0.3);
                double bend = -0.5 * Math.Exp(-t / 0.12) + 0.03 * Math.Sin(2 * Math.PI * 0.7 * t);
                double s = 0;
                for (int i = 0; i < 2; i++)
                {
                    double f = Hz(pitch[i] + bend + i * 0.05);
                    double dtp = f / rate;
                    ph[i] += dtp;
                    if (ph[i] >= 1) ph[i] -= 1;
                    s += (2 * ph[i] - 1 - PolyBlep(ph[i], dtp)) * (i == 0 ? 0.6 : 0.45);
                }
                lp1 += k * (s - lp1);
                lp2 += k * (lp1 - lp2);
                nlp += 0.05 * (r.Noise() - nlp);
                o[n] = (float)((lp2 + nlp * 0.15) * env * e.Vel);
            }
            return o;
        }

        /// <summary>Martı: hızla tizleşip yavaşça düşen pürüzlü çığlık.</summary>
        private static float[] Gull(Ev e, int rate, Rand r)
        {
            double T = e.Dur;
            int len = (int)(T * rate) + 1;
            var o = new float[len];
            double ph = 0, shift = Math.Pow(2, e.Pitch / 12.0);
            for (int n = 0; n < len; n++)
            {
                double t = n / (double)rate, x = t / T;
                double f = (x < 0.22 ? 1150 + 1250 * (x / 0.22) : 2400 - 900 * Math.Pow((x - 0.22) / 0.78, 0.7)) * shift;
                ph += 2 * Math.PI * f / rate;
                double tone = Math.Sin(ph) + 0.5 * Math.Sin(2 * ph) + 0.33 * Math.Sin(3 * ph) + 0.2 * Math.Sin(4 * ph);
                double env = Math.Pow(Math.Sin(Math.PI * Math.Min(1, x)), 0.6);
                double rough = 1 + 0.35 * Math.Sin(2 * Math.PI * 70 * t);
                o[n] = (float)((tone * 0.4 + r.Noise() * 0.05) * env * rough * e.Vel);
            }
            return o;
        }

        // ---------------- Sürekli dokular: dalga, yaylı dem ----------------

        private static float[] Texture(Ev e, int n, int rate, Rand r)
        {
            int x = Math.Min(n / 4, rate); // 1 sn çapraz geçişle döngü
            var raw = new float[n + x];
            if (e.Inst == Inst.Waves) WavesInto(raw, rate, r);
            else DroneInto(raw, rate, r, e.Pitch);
            var o = new float[n];
            Array.Copy(raw, o, n);
            for (int i = 0; i < x; i++)
            {
                double a = (double)i / x;
                o[i] = (float)(raw[i] * Math.Sqrt(a) + raw[n + i] * Math.Sqrt(1 - a));
            }
            return o;
        }

        private static void WavesInto(float[] o, int rate, Rand r)
        {
            const double period = 7.5;
            var lp = new Svf();
            var hp = new Svf();
            for (int n = 0; n < o.Length; n++)
            {
                double t = n / (double)rate;
                int k = (int)(t / period);
                double ph = (t - k * period) / period;
                double size = 0.6 + 0.4 * Hash01(k);
                double swell = ph < 0.3 ? Math.Pow(Math.Sin(Math.PI / 2 * ph / 0.3), 2) : Math.Exp(-(ph - 0.3) * 4);
                double env = 0.25 + 0.75 * size * swell;
                double nz = r.Noise();
                double rumble = lp.Low(nz, 220 + 500 * env, 0.7, rate);
                double foam = hp.High(nz, 2500, 0.7, rate) * env * env;
                o[n] = (float)((rumble * 1.4 + foam * 0.25) * env);
            }
        }

        private static void DroneInto(float[] o, int rate, Rand r, double root)
        {
            double[] pitch = { root, root + 12 };
            double[] amp = { 0.6, 0.35 };
            var ph = new double[2];
            double lp1 = 0, lp2 = 0, bow = 0;
            double k = 1 - Math.Exp(-2 * Math.PI * 700 / rate);
            for (int n = 0; n < o.Length; n++)
            {
                double t = n / (double)rate;
                double s = 0;
                for (int i = 0; i < 2; i++)
                {
                    double f = Hz(pitch[i] + 0.04 * Math.Sin(2 * Math.PI * 0.13 * t + i));
                    double dtp = f / rate;
                    ph[i] += dtp;
                    if (ph[i] >= 1) ph[i] -= 1;
                    double a = amp[i] * (0.75 + 0.25 * Math.Sin(2 * Math.PI * t / 11.0 + i * 2.1));
                    s += (2 * ph[i] - 1 - PolyBlep(ph[i], dtp)) * a;
                }
                bow += 0.1 * (r.Noise() - bow);
                s += bow * 0.15;
                lp1 += k * (s - lp1);
                lp2 += k * (lp1 - lp2);
                o[n] = (float)lp2;
            }
        }

        private static double Hash01(int k)
        {
            uint h = (uint)k * 2654435761u;
            h ^= h >> 13;
            h *= 0x5bd1e995u;
            h ^= h >> 15;
            return (h & 0xFFFF) / 65535.0;
        }

        // ---------------- Süzgeçler ve rastgele sayı ----------------

        private struct Biquad
        {
            private double _b0, _b1, _b2, _a1, _a2, _z1, _z2;

            public static Biquad BandPass(double f, double q, int rate)
            {
                double w0 = 2 * Math.PI * Math.Min(f, rate * 0.45) / rate;
                double alpha = Math.Sin(w0) / (2 * q);
                double a0 = 1 + alpha;
                return new Biquad
                {
                    _b0 = alpha / a0, _b1 = 0, _b2 = -alpha / a0,
                    _a1 = -2 * Math.Cos(w0) / a0, _a2 = (1 - alpha) / a0,
                };
            }

            public double Run(double x)
            {
                double y = _b0 * x + _z1;
                _z1 = _b1 * x - _a1 * y + _z2;
                _z2 = _b2 * x - _a2 * y;
                return y;
            }
        }

        /// <summary>Durum-değişkenli süzgeç (Chamberlin); kesim frekansı her örnekte değişebilir.</summary>
        private sealed class Svf
        {
            private double _low, _band;

            private double Step(double x, double fc, double q, int rate, out double band)
            {
                double f = 2 * Math.Sin(Math.PI * Math.Min(fc, rate * 0.16) / rate);
                _low += f * _band;
                double high = x - _low - _band / q;
                _band += f * high;
                band = _band;
                return high;
            }

            public double Band(double x, double fc, double q, int rate)
            {
                Step(x, fc, q, rate, out double band);
                return band;
            }

            public double High(double x, double fc, double q, int rate) => Step(x, fc, q, rate, out _);

            public double Low(double x, double fc, double q, int rate)
            {
                Step(x, fc, q, rate, out _);
                return _low;
            }
        }

        private sealed class Rand
        {
            private ulong _s;
            private double _spare = double.NaN;

            public Rand(ulong seed)
            {
                _s = seed * 0x9E3779B97F4A7C15UL + 0x632BE59BD9B4E019UL;
                if (_s == 0) _s = 1;
            }

            private ulong Next()
            {
                _s ^= _s >> 12;
                _s ^= _s << 25;
                _s ^= _s >> 27;
                return _s * 2685821657736338717UL;
            }

            public double Double() => (Next() >> 11) * (1.0 / 9007199254740992.0);
            public float Noise() => (float)(Double() * 2 - 1);

            public double Gauss()
            {
                if (!double.IsNaN(_spare))
                {
                    double v = _spare;
                    _spare = double.NaN;
                    return v;
                }
                double u1 = Math.Max(1e-12, Double()), u2 = Double();
                double m = Math.Sqrt(-2 * Math.Log(u1));
                _spare = m * Math.Sin(2 * Math.PI * u2);
                return m * Math.Cos(2 * Math.PI * u2);
            }
        }
    }
}
