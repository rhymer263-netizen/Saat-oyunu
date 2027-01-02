using System;
using System.Collections.Generic;
using SaatOyunu.Core;
using UnityEngine;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Kodla üretilen kısa ses efektleri (ses dosyası gerekmez). İlk kullanımda dalga biçimleri hesaplanır ve
    /// birkaç AudioSource'tan oluşan küçük bir havuzdan çalınır.
    /// </summary>
    public static class Sfx
    {
        public enum Kind { Tick, Pop, Ding, Buzz, Whoosh, Scrub, Sizzle, Star, Fanfare, Click, Thud, Boing, Meow, Coo, Spray, Squeak, Gavel, Applause, Paper }

        private const int Rate = 44100;
        private const int Voices = 6;

        private static readonly Dictionary<Kind, AudioClip> Clips = new Dictionary<Kind, AudioClip>();
        private static AudioSource[] _sources;
        private static int _next;
        private static readonly Dictionary<Kind, float> LastPlayed = new Dictionary<Kind, float>();

        /// <summary>Sesler kapalı mı (ayar).</summary>
        public static bool Muted
        {
            get => PlayerPrefs.GetInt("sfx_muted", 0) == 1;
            set => PlayerPrefs.SetInt("sfx_muted", value ? 1 : 0);
        }

        private static float? _level;

        /// <summary>Efektlerin ses seviyesi (0..1, ayarlardan).</summary>
        public static float Level
        {
            get => Prefs.Level("sfx_level", ref _level);
            set => Prefs.SetLevel("sfx_level", ref _level, value);
        }

        /// <summary>Bir efekt çal. pitch: perde çarpanı; minGap: aynı sesin en sık çalınma aralığı (sn).</summary>
        public static void Play(Kind kind, float volume = 1f, float pitch = 1f, float minGap = 0f)
        {
            if (Muted) return;
            float now = Time.unscaledTime;
            if (minGap > 0f && LastPlayed.TryGetValue(kind, out float last) && now - last < minGap) return;
            LastPlayed[kind] = now;
            try
            {
                EnsureSources();
                var src = _sources[_next];
                _next = (_next + 1) % _sources.Length;
                src.pitch = Mathf.Clamp(pitch, 0.3f, 3f);
                src.volume = Mathf.Clamp01(volume) * 0.6f * Level;
                src.clip = Clip(kind);
                src.Play();
            }
            catch (Exception)
            {
                // Ses sistemi yoksa (ör. bazı test ortamları) sessizce geç.
            }
        }

        // ------------------------------------------------------------------
        //  Sürekli sesler (mini oyunlar): seviye her karede verilir, kesmek için StopLoop

        private static readonly Dictionary<MiniLoop, AudioClip> LoopClips = new Dictionary<MiniLoop, AudioClip>();
        private static AudioSource _loop;
        private static MiniLoop _loopKind;

        /// <summary>Sürekli sesi bu seviyede tutar (0: susar). Aynı anda tek sürekli ses vardır.</summary>
        public static void Loop(MiniLoop kind, float level, float pitch)
        {
            if (Muted || kind == MiniLoop.None) level = 0f;
            if (level <= 0f && _loop == null) return;
            try
            {
                EnsureSources();
                float blend = 1f - Mathf.Exp(-20f * Mathf.Min(Time.unscaledDeltaTime, 0.1f));
                if (level > 0f && _loopKind != kind)
                {
                    _loop.Stop();
                    _loopKind = kind;
                    _loop.clip = LoopClip(kind);
                    _loop.volume = 0f;
                }
                _loop.volume = Mathf.Lerp(_loop.volume, Mathf.Clamp01(level) * 0.4f * Level, blend);
                if (level > 0f) _loop.pitch = Mathf.Lerp(_loop.pitch, Mathf.Clamp(pitch, 0.3f, 3f), blend);
                bool on = level > 0f || _loop.volume > 0.004f;
                if (on && !_loop.isPlaying) _loop.Play();
                else if (!on && _loop.isPlaying) _loop.Stop();
            }
            catch (Exception)
            {
                // Ses sistemi yoksa sessizce geç.
            }
        }

        public static void StopLoop()
        {
            if (_loop == null) return;
            _loop.Stop();
            _loop.volume = 0f;
        }

        // ------------------------------------------------------------------
        //  Saat kulesinin çanı: seçilen melodi, sonra tek derin vuruş

        private static readonly AudioClip[] Chimes = new AudioClip[3];

        private static readonly float[][] ChimeNotes =
        {
            new[] { 329.63f, 261.63f, 293.66f, 196f },                                  // Klasik çan
            new[] { 293.66f, 311.13f, 369.99f, 392f, 369.99f, 311.13f, 293.66f },       // Boğaz havası (hicaz)
            new[] { 523.25f, 659.25f, 783.99f, 1046.5f, 783.99f, 1046.5f },             // Neşeli zil
        };

        private static readonly float[] ChimeStep = { 0.62f, 0.36f, 0.2f };

        private static AudioClip _ownClip;
        private static string _ownTune;

        /// <summary>Kulenin seçili melodisi; "kendi besten" seçiliyse oyuncunun dizdiği notalar.</summary>
        public static float Chime(TowerState tower, float volume = 1f)
        {
            int melody = tower.Choice(TowerPart.Melodi);
            if (melody != ClockTower.OwnTune) return Chime(melody, volume);
            string tune = ClockTower.CleanTune(tower.tune);
            float seconds = ClockTower.TuneSteps * ClockTower.TuneStep + 1.6f;
            if (Muted) return seconds;
            try
            {
                EnsureSources();
                if (_ownClip == null || _ownTune != tune)
                {
                    var data = new float[(int)(seconds * Rate)];
                    for (int i = 0; i < tune.Length; i++)
                        if (tune[i] != '0') Strike(data, i * ClockTower.TuneStep, 392f * ClockTower.BellPitch(tune[i] - '1'), 1.3f, 0.34f);
                    for (int i = 0; i < data.Length; i++) data[i] = Mathf.Clamp(data[i], -1f, 1f);
                    if (_ownClip != null) UnityEngine.Object.Destroy(_ownClip);
                    _ownClip = AudioClip.Create("chime_own", data.Length, 1, Rate, false);
                    _ownClip.SetData(data, 0);
                    _ownTune = tune;
                }
                Ring(_ownClip, volume);
            }
            catch (Exception)
            {
                // Ses sistemi yoksa sessizce geç.
            }
            return seconds;
        }

        private static void Ring(AudioClip clip, float volume)
        {
            foreach (var s in _sources) if (s.isPlaying && s.clip == clip) return; // üst üste binmesin
            var src = _sources[_next];
            _next = (_next + 1) % _sources.Length;
            src.pitch = 1f;
            src.volume = Mathf.Clamp01(volume) * 0.6f * Level;
            src.clip = clip;
            src.Play();
        }

        /// <summary>Hazır melodilerden birini çalar; ne kadar sürdüğünü (sn) döndürür.</summary>
        public static float Chime(int melody, float volume = 1f)
        {
            melody = Mathf.Clamp(melody, 0, Chimes.Length - 1);
            float seconds = ChimeNotes[melody].Length * ChimeStep[melody] + 3.4f;
            if (Muted) return seconds;
            try
            {
                EnsureSources();
                if (Chimes[melody] == null)
                {
                    float[] data = SynthChime(melody, seconds);
                    Chimes[melody] = AudioClip.Create("chime_" + melody, data.Length, 1, Rate, false);
                    Chimes[melody].SetData(data, 0);
                }
                Ring(Chimes[melody], volume);
            }
            catch (Exception)
            {
                // Ses sistemi yoksa sessizce geç.
            }
            return seconds;
        }

        private static float[] SynthChime(int melody, float seconds)
        {
            var data = new float[(int)(seconds * Rate)];
            float[] notes = ChimeNotes[melody];
            float step = ChimeStep[melody];
            for (int n = 0; n < notes.Length; n++) Strike(data, n * step, notes[n], melody == 2 ? 0.9f : 1.6f, 0.3f);
            Strike(data, notes.Length * step + 0.25f, melody == 2 ? 261.63f : 130.81f, 3f, 0.5f);
            for (int i = 0; i < data.Length; i++) data[i] = Mathf.Clamp(data[i], -1f, 1f);
            return data;
        }

        /// <summary>Tek çan vuruşu: temel sesin yanında çana özgü (tam kat olmayan) titreşimler, tizler önce söner.</summary>
        private static void Strike(float[] data, float at, float hz, float ring, float gain)
        {
            float[] ratio = { 0.5f, 1f, 1.19f, 1.5f, 2f, 2.74f, 4.1f }, amp = { 0.35f, 0.7f, 0.32f, 0.2f, 0.4f, 0.18f, 0.1f };
            int start = (int)(at * Rate), n = Mathf.Min(data.Length - start, (int)(ring * 1.6f * Rate));
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate, v = 0f;
                for (int k = 0; k < ratio.Length; k++) v += amp[k] * Mathf.Exp(-t * (1.1f + k * 0.9f) * 2f / ring) * Sine(hz * ratio[k], t);
                data[start + i] += v * gain * Mathf.Min(1f, t * 400f) * Mathf.Clamp01((n - i) / (0.08f * Rate));
            }
        }

        private static AudioClip LoopClip(MiniLoop kind)
        {
            if (LoopClips.TryGetValue(kind, out var clip) && clip != null) return clip;
            float[] data = SynthLoop(kind);
            clip = AudioClip.Create("loop_" + kind, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            LoopClips[kind] = clip;
            return clip;
        }

        /// <summary>Başa sararken çıt demeyen bir saniyelik ses: süzülmüş hışırtı + motor uğultusu.</summary>
        private static float[] SynthLoop(MiniLoop kind)
        {
            float hz = kind == MiniLoop.Vacuum ? 620f : kind == MiniLoop.Wheel ? 900f : 1500f;
            float hum = kind == MiniLoop.Vacuum ? 110f : kind == MiniLoop.Wheel ? 140f : 0f;
            const int fade = Rate / 10;
            var rnd = new System.Random(31 + (int)kind);
            var band = new Band(hz, kind == MiniLoop.Squeegee ? 2.5f : 0.7f);
            var raw = new float[Rate + fade];
            for (int i = 0; i < raw.Length; i++) raw[i] = band.Next(Noise(rnd));
            var data = new float[Rate];
            for (int i = 0; i < Rate; i++)
            {
                float t = i / (float)Rate;
                // Sonun devamı başa karıştırılır: birleşme yeri duyulmaz (uğultu tam sayı titreşim yapar)
                float v = raw[i];
                if (i < fade) v = Mathf.Lerp(raw[Rate + i], v, i / (float)fade);
                if (kind == MiniLoop.Squeegee) v *= 0.5f; // dar süzgeç sesi yükseltir
                if (hum > 0f) v += (Mathf.Repeat(hum * t, 1f) * 2f - 1f) * 0.14f + Sine(hum * 2f, t) * 0.08f;
                if (kind == MiniLoop.Squeegee) v += Mathf.Sin(2f * Mathf.PI * 980f * t + 4f * Sine(9f, t)) * 0.05f; // camda ince gıcırtı
                data[i] = Mathf.Clamp(v, -1f, 1f);
            }
            return data;
        }

        /// <summary>Basit bant geçiren süzgeç: gürültüden hışırtı, su, motor sesi çıkarır.</summary>
        private sealed class Band
        {
            private readonly float _f, _q;
            private float _low, _mid;

            public Band(float hz, float q)
            {
                _f = 2f * Mathf.Sin(Mathf.PI * hz / Rate);
                _q = 1f / q;
            }

            public float Next(float v)
            {
                _low += _f * _mid;
                _mid += _f * (v - _low - _q * _mid);
                return _mid;
            }
        }

        private static void EnsureSources()
        {
            if (_sources != null && _sources[0] != null) return;
            if (UnityEngine.Object.FindAnyObjectByType<AudioListener>() == null)
            {
                var cam = Camera.main;
                (cam != null ? cam.gameObject : new GameObject("Listener")).AddComponent<AudioListener>();
            }
            var go = new GameObject("Sfx");
            UnityEngine.Object.DontDestroyOnLoad(go);
            _sources = new AudioSource[Voices];
            for (int i = 0; i < Voices; i++)
            {
                var s = go.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.spatialBlend = 0f;
                _sources[i] = s;
            }
            _loop = go.AddComponent<AudioSource>();
            _loop.playOnAwake = false;
            _loop.spatialBlend = 0f;
            _loop.loop = true;
            _loopKind = MiniLoop.None;
        }

        private static AudioClip Clip(Kind kind)
        {
            if (Clips.TryGetValue(kind, out var clip) && clip != null) return clip;
            float[] data = Synth(kind);
            clip = AudioClip.Create("sfx_" + kind, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            Clips[kind] = clip;
            return clip;
        }

        // ------------------------------------------------------------------
        //  Ses sentezi
        // ------------------------------------------------------------------

        private static float[] Synth(Kind kind)
        {
            var rnd = new System.Random(7 + (int)kind);
            switch (kind)
            {
                case Kind.Tick:
                    return Make(0.05f, (t, i) => Noise(rnd) * Env(t, 0.0005f, 0.03f) * 0.6f + Sine(3200f, t) * Env(t, 0.0005f, 0.015f) * 0.5f);
                case Kind.Click:
                    return Make(0.04f, (t, i) => Sine(1800f, t) * Env(t, 0.0005f, 0.02f) * 0.7f);
                case Kind.Pop:
                    return Make(0.12f, (t, i) => Sine(500f + 1400f * t / 0.12f, t) * Env(t, 0.003f, 0.09f));
                case Kind.Ding:
                    return Make(0.7f, (t, i) => (Sine(1320f, t) + 0.5f * Sine(2640f, t) + 0.25f * Sine(3960f, t)) * Env(t, 0.002f, 0.6f) * 0.55f);
                case Kind.Star:
                    return Make(0.45f, (t, i) => (Sine(988f, t) + 0.4f * Sine(1976f, t)) * Env(t, 0.004f, 0.4f) * 0.6f);
                case Kind.Buzz:
                    return Make(0.28f, (t, i) => Square(110f, t) * Env(t, 0.005f, 0.25f) * 0.35f);
                case Kind.Whoosh:
                {
                    float lp = 0f;
                    return Make(0.35f, (t, i) =>
                    {
                        float k = 0.02f + 0.25f * (float)Math.Sin(Math.PI * t / 0.35f);
                        lp += (Noise(rnd) - lp) * k;
                        return lp * 1.4f * Env(t, 0.08f, 0.3f);
                    });
                }
                case Kind.Scrub:
                {
                    float lp = 0f;
                    return Make(0.12f, (t, i) =>
                    {
                        lp += (Noise(rnd) - lp) * 0.35f;
                        return lp * Env(t, 0.02f, 0.1f) * 0.6f;
                    });
                }
                case Kind.Paper:
                {
                    // Takvim yaprağı: cart diye yırtılır, sonra hafif bir hışırtı
                    float lp = 0f, crackle = 0f;
                    return Make(0.5f, (t, i) =>
                    {
                        if (i % 90 == 0) crackle = 0.35f + 0.65f * (float)rnd.NextDouble();
                        float n = Noise(rnd);
                        lp += (n - lp) * (0.25f + 0.35f * Math.Min(1f, t / 0.2f));
                        float tear = t < 0.22f ? Env(t, 0.01f, 0.2f) * crackle : 0f;
                        float rustle = t >= 0.2f ? 0.16f * (float)Math.Sin(Math.PI * (t - 0.2f) / 0.3f) * crackle : 0f;
                        return (n - lp) * 0.75f * tear + lp * rustle;
                    });
                }
                case Kind.Sizzle:
                    return Make(0.25f, (t, i) => Noise(rnd) * 0.25f * Env(t, 0.01f, 0.22f) * (0.6f + 0.4f * Sine(37f, t)));
                case Kind.Thud:
                    return Make(0.2f, (t, i) => (Sweep(130f, 55f, 0.16f, t) * 0.9f + Noise(rnd) * 0.15f * Env(t, 0.001f, 0.04f)) * Env(t, 0.003f, 0.16f));
                case Kind.Boing:
                    return Make(0.34f, (t, i) => Sweep(180f, 620f, 0.32f, t) * Env(t, 0.006f, 0.32f) * 0.8f);
                case Kind.Meow:
                {
                    float turn = 0f;
                    return Make(0.42f, (t, i) =>
                    {
                        turn += (t < 0.12f ? Mathf.Lerp(480f, 660f, t / 0.12f) : Mathf.Lerp(660f, 390f, (t - 0.12f) / 0.3f)) / Rate;
                        return (Mathf.PingPong(turn * 4f, 2f) - 1f + 0.35f * Sine(2f, turn)) * 0.4f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.42f));
                    });
                }
                case Kind.Coo:
                {
                    float turn = 0f;
                    return Make(0.26f, (t, i) =>
                    {
                        turn += (430f + 45f * Sine(9f, t)) / Rate;
                        return Sine(1f, turn) * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.26f)) * (0.6f + 0.4f * Sine(24f, t)) * 0.45f;
                    });
                }
                case Kind.Spray:
                {
                    var band = new Band(5200f, 0.7f);
                    return Make(0.24f, (t, i) => band.Next(Noise(rnd)) * Env(t, 0.012f, 0.2f) * 0.55f);
                }
                case Kind.Squeak:
                {
                    float turn = 0f;
                    return Make(0.16f, (t, i) =>
                    {
                        float up = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.16f));
                        turn += (1150f + 300f * up) / Rate;
                        return Sine(1f, turn) * up * 0.3f;
                    });
                }
                case Kind.Gavel:
                {
                    // Ahşap tokmak: kuru vuruş, altından kütüğün tınısı, ardından küçük sekme
                    return Make(0.42f, (t, i) =>
                    {
                        float v = (Noise(rnd) * 0.5f * Env(t, 0.0004f, 0.018f) + Sine(310f, t) * 0.7f * Env(t, 0.0006f, 0.09f) + Sweep(150f, 92f, 0.12f, t) * 0.8f * Env(t, 0.001f, 0.16f));
                        float u = t - 0.17f;
                        if (u < 0f) return v;
                        return v + (Noise(rnd) * 0.2f * Env(u, 0.0004f, 0.012f) + Sine(330f, t) * 0.25f * Env(u, 0.0006f, 0.06f));
                    });
                }
                case Kind.Applause:
                {
                    // Yüzlerce kısa alkış üst üste
                    const float length = 2.2f;
                    var data = new float[(int)(length * Rate)];
                    for (int c = 0; c < 260; c++)
                    {
                        float at = (float)rnd.NextDouble() * (length - 0.1f), loud = Mathf.Min(1f, at * 5f) * Mathf.Clamp01((length - 0.1f - at) * 1.1f);
                        var band = new Band(900f + (float)rnd.NextDouble() * 1500f, 1.4f);
                        int start = (int)(at * Rate), n = (int)(0.03f * Rate);
                        float gain = loud * (0.12f + 0.2f * (float)rnd.NextDouble());
                        for (int i = 0; i < n && start + i < data.Length; i++) data[start + i] += band.Next(Noise(rnd)) * Env(i / (float)Rate, 0.0008f, 0.022f) * gain;
                    }
                    for (int i = 0; i < data.Length; i++) data[i] = Mathf.Clamp(data[i], -1f, 1f);
                    return data;
                }
                case Kind.Fanfare:
                {
                    float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
                    return Make(0.95f, (t, i) =>
                    {
                        int n = Mathf.Min(notes.Length - 1, (int)(t / 0.12f));
                        float local = t - n * 0.12f;
                        float len = n == notes.Length - 1 ? 0.6f : 0.12f;
                        return (Sine(notes[n], t) + 0.3f * Square(notes[n], t)) * Env(local, 0.004f, len) * 0.4f;
                    });
                }
            }
            return new float[1];
        }

        private static float[] Make(float seconds, Func<float, int, float> f)
        {
            int n = Mathf.Max(1, (int)(seconds * Rate));
            var data = new float[n];
            for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(f(i / (float)Rate, i), -1f, 1f);
            return data;
        }

        private static float Sine(float hz, float t) => Mathf.Sin(2f * Mathf.PI * hz * t);

        /// <summary>a perdesinden b perdesine kayan ses.</summary>
        private static float Sweep(float a, float b, float seconds, float t)
        {
            float k = Mathf.Log(b / a) / seconds;
            return Mathf.Sin(2f * Mathf.PI * a * (Mathf.Exp(k * Mathf.Min(t, seconds)) - 1f) / k);
        }

        private static float Square(float hz, float t) => Mathf.Repeat(hz * t, 1f) < 0.5f ? 1f : -1f;
        private static float Noise(System.Random r) => (float)(r.NextDouble() * 2.0 - 1.0);

        /// <summary>Hızlı yükselen, üstel sönen zarf.</summary>
        private static float Env(float t, float attack, float decay)
        {
            if (t < attack) return t / attack;
            return Mathf.Exp(-(t - attack) / Mathf.Max(0.001f, decay) * 3f);
        }
    }
}
