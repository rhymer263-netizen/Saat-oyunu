using System;
using System.Collections.Generic;
using UnityEngine;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Kodla üretilen kısa ses efektleri (ses dosyası gerekmez). İlk kullanımda dalga biçimleri hesaplanır ve
    /// birkaç AudioSource'tan oluşan küçük bir havuzdan çalınır.
    /// </summary>
    public static class Sfx
    {
        public enum Kind { Tick, Pop, Ding, Buzz, Whoosh, Scrub, Sizzle, Star, Fanfare, Click }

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
                case Kind.Sizzle:
                    return Make(0.25f, (t, i) => Noise(rnd) * 0.25f * Env(t, 0.01f, 0.22f) * (0.6f + 0.4f * Sine(37f, t)));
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
