using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>Oyundaki müzik parçaları.</summary>
    public enum MusicTrack
    {
        Shop = 0,    // gündüz dükkân: sakin, salınımlı caz; vuruşlarda saat tik-takı
        Evening = 1, // akşam (gün sonu): yavaş, müzik kutusu arpejleri
        Chase = 2,   // kapkaç kovalamacası: hızlı, minör
    }

    /// <summary>
    /// Müzik, ses dosyası olmadan kodla üretilir (Sfx gibi). Her parça birkaç çalgının (elektrik piyano, kontrbas,
    /// vibrafon / çelesta, pizzicato, davul ve saat tik-takı) notalarından oluşan kısa bir döngüdür. Notalar
    /// döngünün sonunu aşarsa başa sarılır; yankı da iki tur işlenir: böylece döngü dikişsiz tekrar eder.
    /// Unity'den bağımsızdır: testler WAV olarak dışa aktarıp dinlemeyi sağlar (CoreTests: music komutu).
    /// </summary>
    public static class MusicSynth
    {
        public const int DefaultRate = 22050;

        /// <summary>Parçayı tek kanallı (mono) örnekler olarak üretir (-1..1).</summary>
        public static float[] Render(MusicTrack track, int rate = DefaultRate)
        {
            var song = Compose(track);
            return Mix(song, rate);
        }

        /// <summary>Döngünün süresi (saniye).</summary>
        public static double Duration(MusicTrack track)
        {
            var song = Compose(track);
            return song.Bars * 4 * 60.0 / song.Bpm;
        }

        // ------------------------------------------------------------------
        //  Nota kâğıdı
        // ------------------------------------------------------------------

        private enum Inst { Piano, Bass, Bell, Vibes, Pluck, Pad, Kick, Snare, Brush, Tick, Tock, Hat }

        private struct Note
        {
            public Inst Inst;
            public double Beat;
            public double Len;
            public int Midi;
            public float Vel;
        }

        private sealed class Song
        {
            public double Bpm;
            public int Bars;
            public float Reverb;
            public double Lowpass;
            public readonly List<Note> Notes = new List<Note>();

            public void Add(Inst inst, double beat, double len, int midi, float vel)
            {
                Notes.Add(new Note { Inst = inst, Beat = beat, Len = len, Midi = midi, Vel = vel });
            }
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

        // Akorlar: kök (bas için) + üst ses dizilişi (piyano için, kökü çalmayan "rootless" voicing).
        private struct Chord
        {
            public int Root;
            public int[] Voicing;
            public int Third; // köke göre üçlü (3 ya da 4 yarım ses)

            public Chord(int root, int third, params int[] voicing)
            {
                Root = root;
                Third = third;
                Voicing = voicing;
            }
        }

        // Fa majör: Fmaj7 | Dm7 | Gm7 | C7 | Am7 | D7 | Gm7 | C7  (I - vi - ii - V, iii - VI - ii - V)
        private static readonly Chord[] ShopChords =
        {
            new Chord(41, 4, 57, 60, 64, 67), // Fmaj7: La Do Mi Sol
            new Chord(38, 3, 60, 64, 65, 69), // Dm7:   Do Mi Fa La
            new Chord(43, 3, 58, 62, 65, 69), // Gm7:   Sib Re Fa La
            new Chord(36, 4, 58, 62, 64, 69), // C7:    Sib Re Mi La (13'lü)
            new Chord(45, 3, 60, 64, 67, 71), // Am7:   Do Mi Sol Si
            new Chord(38, 4, 60, 64, 66, 71), // D7:    Do Mi Fa# Si
            new Chord(43, 3, 58, 62, 65, 69), // Gm7
            new Chord(36, 4, 58, 62, 64, 69), // C7
        };

        // Melodi: (vuruş, uzunluk, nota) — her satır bir ölçü. 0.62/0.38: salınımlı (swing) sekizlik.
        private static readonly double[][] ShopMelody =
        {
            new double[] { 1.62, 0.38, 69, 2, 1, 72, 3, 0.62, 76, 3.62, 0.38, 74 },
            new double[] { 0, 1.5, 72, 2, 0.62, 69, 2.62, 0.38, 65, 3, 1, 69 },
            new double[] { 0, 0.62, 70, 0.62, 0.38, 69, 1, 1, 67, 2, 1.5, 74, 3.62, 0.38, 72 },
            new double[] { 0, 1, 70, 1, 0.62, 67, 1.62, 0.38, 64, 2, 2, 67 },
            new double[] { 0.62, 0.38, 76, 1, 0.62, 76, 1.62, 0.38, 74, 2, 1, 72, 3, 1, 71 },
            new double[] { 0, 1.5, 69, 2, 0.62, 66, 2.62, 0.38, 69, 3, 1, 72 },
            new double[] { 0, 1.5, 70, 2, 0.62, 69, 2.62, 0.38, 67, 3, 1, 65 },
            new double[] { 0, 2, 64, 3, 0.62, 67, 3.62, 0.38, 69 },
            new double[] { 0, 0.62, 72, 0.62, 0.38, 69, 1, 1.5, 77, 3, 1, 76 },
            new double[] { 0, 0.62, 74, 0.62, 0.38, 72, 1, 2, 69, 3.62, 0.38, 72 },
            new double[] { 0, 1, 74, 1, 0.62, 77, 1.62, 0.38, 74, 2, 2, 70 },
            new double[] { 0.62, 0.38, 67, 1, 0.62, 70, 1.62, 0.38, 74, 2, 1.5, 76 },
            new double[] { 0, 1.5, 76, 2, 0.62, 79, 2.62, 0.38, 76, 3, 1, 72 },
            new double[] { 0, 1, 74, 1, 0.62, 72, 1.62, 0.38, 69, 2, 2, 66 },
            new double[] { 0, 0.62, 67, 0.62, 0.38, 70, 1, 0.62, 74, 1.62, 0.38, 77, 2, 1, 76, 3, 1, 74 },
            new double[] { 0, 2.5, 72 },
        };

        private static Song ComposeShop()
        {
            var s = new Song { Bpm = 84, Bars = 16, Reverb = 0.22f, Lowpass = 6500 };
            for (int bar = 0; bar < s.Bars; bar++)
            {
                var c = ShopChords[bar % ShopChords.Length];
                var next = ShopChords[(bar + 1) % ShopChords.Length];
                double b0 = bar * 4;

                // Piyano: Charleston ritmi, ölçüden ölçüye değişir
                if (bar % 2 == 0)
                {
                    Chord3(s, Inst.Piano, b0, 1.4, c.Voicing, 0.42f);
                    Chord3(s, Inst.Piano, b0 + 1.62, 0.8, c.Voicing, 0.34f);
                }
                else
                {
                    Chord3(s, Inst.Piano, b0 + 0.62, 1.2, c.Voicing, 0.36f);
                    Chord3(s, Inst.Piano, b0 + 2.62, 1.3, c.Voicing, 0.38f);
                }

                // Kontrbas: dörtlük yürüyen bas (kök, üçlü, beşli, bir sonraki köke yarım ses yaklaşma)
                int r = c.Root;
                int approach = next.Root + (bar % 2 == 0 ? -1 : 1);
                while (approach - r > 7) approach -= 12;
                while (r - approach > 7) approach += 12;
                s.Add(Inst.Bass, b0, 0.95, r, 0.9f);
                s.Add(Inst.Bass, b0 + 1, 0.9, r + c.Third, 0.75f);
                s.Add(Inst.Bass, b0 + 2, 0.9, r + 7, 0.8f);
                s.Add(Inst.Bass, b0 + 3, 0.9, approach, 0.75f);

                // Davul: hafif bas davul, fırça, vuruşlarda saat tik-takı, aradaki sekizliklerde hafif tık
                s.Add(Inst.Kick, b0, 0.5, 0, 0.55f);
                s.Add(Inst.Kick, b0 + 2, 0.5, 0, 0.4f);
                s.Add(Inst.Brush, b0 + 1, 0.5, 0, 0.5f);
                s.Add(Inst.Brush, b0 + 3, 0.5, 0, 0.5f);
                for (int k = 0; k < 4; k++)
                {
                    s.Add(k % 2 == 0 ? Inst.Tick : Inst.Tock, b0 + k, 0.1, 0, 0.45f);
                    if (k == 1 || k == 3) s.Add(Inst.Hat, b0 + k + 0.62, 0.1, 0, 0.18f);
                }

                // Melodi: vibrafon
                var m = ShopMelody[bar % ShopMelody.Length];
                for (int i = 0; i + 2 < m.Length; i += 3)
                    s.Add(Inst.Vibes, b0 + m[i], m[i + 1], (int)m[i + 2], 0.55f);
            }
            return s;
        }

        // Mi bemol majör: Ebmaj7 | Abmaj7 | Gm7 | Cm7 | Fm7 | Bb7 | Ebmaj7 | Bb7sus
        private static readonly Chord[] EveningChords =
        {
            new Chord(39, 4, 55, 58, 62, 65), // Ebmaj7: Sol Sib Re Fa
            new Chord(44, 4, 55, 60, 63, 67), // Abmaj7: Sol Do Mib Sol
            new Chord(43, 3, 58, 62, 65, 69), // Gm7
            new Chord(36, 3, 58, 62, 63, 67), // Cm7: Sib Re Mib Sol
            new Chord(41, 3, 56, 60, 63, 67), // Fm7: Lab Do Mib Sol
            new Chord(46, 4, 56, 60, 62, 67), // Bb7: Lab Do Re Sol
            new Chord(39, 4, 55, 58, 62, 65), // Ebmaj7
            new Chord(46, 5, 56, 60, 63, 65), // Bb7sus: Lab Do Mib Fa
        };

        private static Song ComposeEvening()
        {
            var s = new Song { Bpm = 66, Bars = 16, Reverb = 0.32f, Lowpass = 5200 };
            // Müzik kutusu arpej kalıbı (akor seslerinin sırası, sekizlik)
            int[] pattern = { 0, 1, 2, 3, 2, 1, 3, 2 };
            for (int bar = 0; bar < s.Bars; bar++)
            {
                var c = EveningChords[bar % EveningChords.Length];
                double b0 = bar * 4;
                Chord3(s, Inst.Pad, b0, 3.9, c.Voicing, 0.3f);
                Chord3(s, Inst.Piano, b0, 2.0, c.Voicing, 0.26f);
                s.Add(Inst.Bass, b0, 1.9, c.Root, 0.75f);
                s.Add(Inst.Bass, b0 + 2, 1.9, c.Root + 7, 0.6f);
                bool second = bar >= 8;
                for (int i = 0; i < 8; i++)
                {
                    if (!second && (i == 5 || i == 7)) continue; // ilk turda daha seyrek
                    int note = c.Voicing[pattern[(i + bar) % pattern.Length]] + 12;
                    double t = b0 + i * 0.5 + (i % 2 == 1 ? 0.08 : 0.0);
                    s.Add(Inst.Bell, t, 0.45, note, i == 0 ? 0.5f : 0.34f);
                }
                // Yavaş sarkaçlı saat: iki vuruşta bir tik-tak
                s.Add(Inst.Tick, b0, 0.1, 0, 0.32f);
                s.Add(Inst.Tock, b0 + 2, 0.1, 0, 0.32f);
                s.Add(Inst.Brush, b0 + 3, 0.6, 0, 0.18f);
            }
            return s;
        }

        // La minör: Am | F | G | E7 | Am | F | Dm | E7
        private static readonly Chord[] ChaseChords =
        {
            new Chord(45, 3, 57, 60, 64), // Am
            new Chord(41, 4, 57, 60, 65), // F
            new Chord(43, 4, 59, 62, 67), // G
            new Chord(40, 4, 56, 59, 64), // E7 (Sol# Si Mi)
            new Chord(45, 3, 57, 60, 64),
            new Chord(41, 4, 57, 60, 65),
            new Chord(38, 3, 57, 62, 65), // Dm
            new Chord(40, 4, 56, 59, 62), // E7 (Sol# Si Re)
        };

        // Kovalamaca motifi: on altılıklarla (vuruş, uzunluk, nota)
        private static readonly double[][] ChaseLead =
        {
            new double[] { 0, 0.5, 76, 0.5, 0.5, 72, 1, 0.5, 69, 1.5, 0.5, 72, 2, 0.75, 76, 3, 0.5, 77, 3.5, 0.5, 76 },
            new double[] { 0, 0.5, 74, 0.5, 0.5, 72, 1, 1, 69, 2, 0.5, 72, 2.5, 0.5, 74, 3, 1, 72 },
            new double[] { 0, 0.5, 71, 0.5, 0.5, 74, 1, 0.5, 79, 1.5, 0.5, 74, 2, 0.75, 71, 3, 0.5, 72, 3.5, 0.5, 74 },
            new double[] { 0, 1, 76, 1, 0.5, 75, 1.5, 0.5, 76, 2, 0.5, 80, 2.5, 0.5, 83, 3, 1, 80 },
            new double[] { 0, 0.5, 81, 0.5, 0.5, 79, 1, 0.5, 76, 1.5, 0.5, 72, 2, 0.75, 69, 3, 0.5, 72, 3.5, 0.5, 76 },
            new double[] { 0, 0.5, 77, 0.5, 0.5, 76, 1, 1, 72, 2, 0.5, 69, 2.5, 0.5, 72, 3, 1, 77 },
            new double[] { 0, 0.5, 74, 0.5, 0.5, 77, 1, 0.5, 81, 1.5, 0.5, 77, 2, 0.5, 74, 2.5, 0.5, 72, 3, 1, 71 },
            new double[] { 0, 0.5, 68, 0.5, 0.5, 71, 1, 0.5, 74, 1.5, 0.5, 76, 2, 2, 80 },
        };

        private static Song ComposeChase()
        {
            var s = new Song { Bpm = 152, Bars = 16, Reverb = 0.12f, Lowpass = 8000 };
            for (int bar = 0; bar < s.Bars; bar++)
            {
                var c = ChaseChords[bar % ChaseChords.Length];
                double b0 = bar * 4;
                // Bas: sekizlik, oktav sıçramalı
                for (int i = 0; i < 8; i++)
                    s.Add(Inst.Bass, b0 + i * 0.5, 0.42, c.Root + (i % 2 == 1 ? 12 : 0), i % 2 == 0 ? 0.85f : 0.6f);
                // Pizzicato akorlar: ara vuruşlarda
                for (int i = 0; i < 4; i++)
                    Chord3(s, Inst.Pluck, b0 + i + 0.5, 0.3, c.Voicing, 0.3f);
                // Davul
                s.Add(Inst.Kick, b0, 0.4, 0, 0.8f);
                s.Add(Inst.Kick, b0 + 2, 0.4, 0, 0.8f);
                if (bar % 2 == 1) s.Add(Inst.Kick, b0 + 2.5, 0.4, 0, 0.6f);
                s.Add(Inst.Snare, b0 + 1, 0.4, 0, 0.6f);
                s.Add(Inst.Snare, b0 + 3, 0.4, 0, 0.6f);
                for (int i = 0; i < 8; i++) s.Add(Inst.Hat, b0 + i * 0.5, 0.1, 0, i % 2 == 0 ? 0.28f : 0.18f);
                for (int i = 0; i < 4; i++) s.Add(i % 2 == 0 ? Inst.Tick : Inst.Tock, b0 + i, 0.1, 0, 0.3f);
                // İkinci turda motif bir oktav kalınlaşır
                if (bar >= 2)
                {
                    var m = ChaseLead[bar % ChaseLead.Length];
                    for (int i = 0; i + 2 < m.Length; i += 3)
                    {
                        s.Add(Inst.Pluck, b0 + m[i], m[i + 1], (int)m[i + 2], 0.5f);
                        if (bar >= 8) s.Add(Inst.Bell, b0 + m[i], m[i + 1], (int)m[i + 2], 0.18f);
                    }
                }
            }
            return s;
        }

        private static void Chord3(Song s, Inst inst, double beat, double len, int[] voicing, float vel)
        {
            for (int i = 0; i < voicing.Length; i++)
                s.Add(inst, beat + i * 0.006, len, voicing[i], vel * (i == voicing.Length - 1 ? 1.0f : 0.85f));
        }

        // ------------------------------------------------------------------
        //  Ses üretimi
        // ------------------------------------------------------------------

        private static float[] Mix(Song song, int rate)
        {
            double secPerBeat = 60.0 / song.Bpm;
            int length = (int)Math.Round(song.Bars * 4 * secPerBeat * rate);
            var dry = new float[length];
            var send = new float[length];
            var rnd = new Random(1907);
            uint noise = 0x9E3779B9u;

            foreach (var n in song.Notes)
            {
                // İnsan eli: zamanlama ve şiddet biraz oynar (davul hariç daha çok)
                bool drum = n.Inst >= Inst.Kick;
                double jitter = (rnd.NextDouble() - 0.5) * (drum ? 0.006 : 0.014);
                float vel = n.Vel * (float)(1.0 + (rnd.NextDouble() - 0.5) * 0.16);
                int start = (int)Math.Round((n.Beat * secPerBeat + Math.Max(0, jitter)) * rate);
                double dur = n.Len * secPerBeat;
                RenderNote(n.Inst, n.Midi, vel, dur, rate, start, dry, send, ref noise);
            }

            // Yankı (iki gecikme hattı + alçak geçiren): döngü dikişsiz olsun diye iki tur işlenir.
            var output = new float[length];
            int d1 = (int)(0.137 * rate), d2 = (int)(0.211 * rate), d3 = (int)(0.293 * rate);
            var l1 = new float[d1];
            var l2 = new float[d2];
            var l3 = new float[d3];
            int p1 = 0, p2 = 0, p3 = 0;
            float damp = 0f;
            double aLow = 1.0 - Math.Exp(-2.0 * Math.PI * song.Lowpass / rate);
            float master = 0f;
            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 0; i < length; i++)
                {
                    float x = send[i];
                    float y1 = l1[p1], y2 = l2[p2], y3 = l3[p3];
                    float wet = (y1 + y2 + y3) / 3f;
                    damp += 0.35f * (wet - damp); // yankıyı yumuşat
                    l1[p1] = x + damp * 0.42f;
                    l2[p2] = x + y1 * 0.33f;
                    l3[p3] = x + y2 * 0.3f;
                    p1 = (p1 + 1) % d1;
                    p2 = (p2 + 1) % d2;
                    p3 = (p3 + 1) % d3;
                    float sample = dry[i] + damp * song.Reverb * 2.2f;
                    master += (float)(aLow * (sample - master)); // lo-fi: tizleri biraz kıs
                    if (pass == 1) output[i] = master;
                }
            }

            // Ses seviyesi: tepe 0.8; yumuşak kırpma
            float peak = 0f;
            foreach (float v in output) peak = Math.Max(peak, Math.Abs(v));
            float gain = peak > 0 ? 0.8f / peak : 1f;
            for (int i = 0; i < length; i++)
            {
                float v = output[i] * gain;
                output[i] = (float)Math.Tanh(v * 1.1) / (float)Math.Tanh(1.1);
            }
            return output;
        }

        private static double Freq(int midi) => 440.0 * Math.Pow(2.0, (midi - 69) / 12.0);

        private static float Noise(ref uint state)
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return (state & 0xFFFFFF) / (float)0x800000 - 1f;
        }

        /// <summary>Bir notayı döngüye yazar (sona taşan kısım başa sarar).</summary>
        private static void RenderNote(Inst inst, int midi, float vel, double dur, int rate, int start, float[] dry, float[] send,
            ref uint noise)
        {
            int length = dry.Length;
            double f = midi > 0 ? Freq(midi) : 0;
            double tail; // nota bittikten sonra sönümlenme süresi
            float sendAmount;
            switch (inst)
            {
                case Inst.Piano: tail = 0.35; sendAmount = 0.35f; break;
                case Inst.Pad: tail = 0.8; sendAmount = 0.6f; break;
                case Inst.Bell: tail = 1.4; sendAmount = 0.55f; break;
                case Inst.Vibes: tail = 0.9; sendAmount = 0.45f; break;
                case Inst.Pluck: tail = 0.15; sendAmount = 0.25f; break;
                case Inst.Bass: tail = 0.08; sendAmount = 0.05f; break;
                default: tail = 0.0; sendAmount = 0.1f; dur = DrumLength(inst); break;
            }
            int count = (int)((dur + tail) * rate);
            double dt = 1.0 / rate;
            float lp = 0f, lp2 = 0f;
            for (int i = 0; i < count; i++)
            {
                double t = i * dt;
                double v;
                // Nota bitince yumuşak bırakma
                double rel = t <= dur ? 1.0 : tail > 0 ? Math.Max(0.0, 1.0 - (t - dur) / tail) : 0.0;
                switch (inst)
                {
                    case Inst.Piano:
                    {
                        // FM elektrik piyano: vuruşta parlak, sonra yumuşar; hafif tremolo
                        double index = 1.3 * Math.Exp(-t / 0.25) + 0.22;
                        double mod = Math.Sin(2 * Math.PI * f * t);
                        v = Math.Sin(2 * Math.PI * f * t + index * mod);
                        v += 0.12 * Math.Sin(2 * Math.PI * f * 4 * t) * Math.Exp(-t / 0.05);
                        v *= Attack(t, 0.004) * Math.Exp(-t / 1.6) * (1.0 + 0.05 * Math.Sin(2 * Math.PI * 4.6 * t));
                        v *= 0.22;
                        break;
                    }
                    case Inst.Pad:
                    {
                        // Yumuşak yaylı zemin: biraz kaydırılmış iki ses (koro), yavaş giriş
                        double a = Math.Sin(2 * Math.PI * f * t) + 0.5 * Math.Sin(2 * Math.PI * f * 1.003 * t + 1.3)
                                   + 0.25 * Math.Sin(2 * Math.PI * f * 2.002 * t);
                        v = a * Attack(t, 0.6) * 0.09;
                        break;
                    }
                    case Inst.Bell:
                    {
                        // Çelesta / müzik kutusu: temel + uyumsuz üst kısmi
                        v = Math.Sin(2 * Math.PI * f * t) + 0.32 * Math.Sin(2 * Math.PI * f * 4.07 * t) * Math.Exp(-t / 0.18)
                            + 0.12 * Math.Sin(2 * Math.PI * f * 2.0 * t) * Math.Exp(-t / 0.5);
                        v *= Attack(t, 0.002) * Math.Exp(-t / 0.9) * 0.2;
                        break;
                    }
                    case Inst.Vibes:
                    {
                        v = Math.Sin(2 * Math.PI * f * t) + 0.22 * Math.Sin(2 * Math.PI * f * 4.0 * t) * Math.Exp(-t / 0.12)
                            + 0.08 * Math.Sin(2 * Math.PI * f * 3.0 * t);
                        v *= Attack(t, 0.003) * Math.Exp(-t / 1.1) * (1.0 + 0.18 * Math.Sin(2 * Math.PI * 5.2 * t)) * 0.24;
                        break;
                    }
                    case Inst.Pluck:
                    {
                        // Pizzicato: üst harmonikler hızla söner
                        double sum = 0;
                        for (int k = 1; k <= 6; k++) sum += Math.Sin(2 * Math.PI * f * k * t) * Math.Exp(-t * k * 9.0) / k;
                        v = sum * Attack(t, 0.002) * Math.Exp(-t / 0.35) * 0.3;
                        break;
                    }
                    case Inst.Bass:
                    {
                        // Kontrbas: yuvarlak temel, parmak vuruşunda kısa bir parlaklık
                        v = Math.Sin(2 * Math.PI * f * t) + 0.35 * Math.Sin(2 * Math.PI * f * 2 * t) * Math.Exp(-t / 0.3)
                            + 0.12 * Math.Sin(2 * Math.PI * f * 3 * t) * Math.Exp(-t / 0.08);
                        v *= Attack(t, 0.008) * Math.Exp(-t / 0.9) * 0.42;
                        break;
                    }
                    case Inst.Kick:
                    {
                        double ph = 2 * Math.PI * (50 * t + 70 * 0.04 * (1 - Math.Exp(-t / 0.04)));
                        v = Math.Sin(ph) * Math.Exp(-t / 0.16) * 0.7;
                        break;
                    }
                    case Inst.Snare:
                    {
                        float nz = Noise(ref noise);
                        lp += 0.5f * (nz - lp);
                        v = (nz - lp) * Math.Exp(-t / 0.11) * 0.5 + Math.Sin(2 * Math.PI * 190 * t) * Math.Exp(-t / 0.06) * 0.35;
                        break;
                    }
                    case Inst.Brush:
                    {
                        // Fırça: yumuşak girişli, tizleri kısık hışırtı
                        float nz = Noise(ref noise);
                        lp += 0.45f * (nz - lp);
                        lp2 += 0.08f * (lp - lp2);
                        v = (lp - lp2) * Attack(t, 0.02) * Math.Exp(-t / 0.16) * 0.55;
                        break;
                    }
                    case Inst.Hat:
                    {
                        float nz = Noise(ref noise);
                        lp += 0.6f * (nz - lp);
                        v = (nz - lp) * Math.Exp(-t / 0.025) * 0.4;
                        break;
                    }
                    case Inst.Tick:
                    case Inst.Tock:
                    {
                        // Saat tik-takı: tahta blok gibi kısa, perdeli tık
                        double ff = inst == Inst.Tick ? 2350 : 1650;
                        float nz = Noise(ref noise);
                        v = Math.Sin(2 * Math.PI * ff * t) * Math.Exp(-t / 0.012) * 0.45 + nz * Math.Exp(-t / 0.002) * 0.25;
                        break;
                    }
                    default:
                        v = 0;
                        break;
                }
                float sample = (float)(v * rel * vel);
                int idx = (start + i) % length;
                if (idx < 0) idx += length;
                dry[idx] += sample;
                send[idx] += sample * sendAmount;
            }
        }

        private static double DrumLength(Inst inst)
        {
            switch (inst)
            {
                case Inst.Kick: return 0.6;
                case Inst.Snare: return 0.45;
                case Inst.Brush: return 0.6;
                case Inst.Hat: return 0.12;
                default: return 0.08;
            }
        }

        private static double Attack(double t, double time) => t >= time ? 1.0 : t / time;
    }
}
