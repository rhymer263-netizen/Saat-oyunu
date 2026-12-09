using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using SaatOyunu.Core;
using UnityEngine;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Arka plan müziği. Parçalar ses dosyası olmadan Core'daki MusicSynth ile üretilir: ilk istenen parça arka
    /// planda (ayrı iş parçacığında) hesaplanır, sonra diğerleri de sırayla hazırlanır. Parçalar arasında yumuşak
    /// geçiş (crossfade) yapılır; kapkaç kovalamacası açıkken kendi parçası çalar.
    /// </summary>
    public static class Music
    {
        private static MusicPlayer _player;

        /// <summary>Müzik kapalı mı (ayar; seslerden ayrı).</summary>
        public static bool Muted
        {
            get => PlayerPrefs.GetInt("music_muted", 0) == 1;
            set => PlayerPrefs.SetInt("music_muted", value ? 1 : 0);
        }

        private static float? _level;

        /// <summary>Müziğin ses seviyesi (0..1, ayarlardan).</summary>
        public static float Level
        {
            get => Prefs.Level("music_level", ref _level);
            set => Prefs.SetLevel("music_level", ref _level, value);
        }

        /// <summary>Çalması gereken parça (gündüz dükkân / akşam). Kovalamaca bunu kendisi geçersiz kılar.</summary>
        public static void Request(MusicTrack track)
        {
            if (!Application.isPlaying) return;
            try
            {
                if (_player == null)
                {
                    var go = new GameObject("Music");
                    UnityEngine.Object.DontDestroyOnLoad(go);
                    _player = go.AddComponent<MusicPlayer>();
                }
                _player.Wanted = track;
            }
            catch (Exception)
            {
                // Ses sistemi yoksa sessizce geç.
            }
        }
    }

    /// <summary>İki AudioSource arasında geçiş yaparak döngüleri çalan bileşen (Music tarafından oluşturulur).</summary>
    public sealed class MusicPlayer : MonoBehaviour
    {
        private const float Volume = 0.32f;
        private const float FadeSeconds = 1.5f;

        public MusicTrack Wanted = MusicTrack.Shop;

        private readonly AudioSource[] _sources = new AudioSource[2];
        private readonly MusicTrack?[] _sourceTrack = new MusicTrack?[2];
        private int _active = -1;

        private readonly Dictionary<MusicTrack, AudioClip> _clips = new Dictionary<MusicTrack, AudioClip>();
        private readonly Dictionary<MusicTrack, int> _resumeAt = new Dictionary<MusicTrack, int>();
        private Task<float[]> _job;
        private MusicTrack _jobTrack;
        private bool _failed;

        private void Awake()
        {
            if (FindAnyObjectByType<AudioListener>() == null)
            {
                var cam = Camera.main;
                (cam != null ? cam.gameObject : new GameObject("Listener")).AddComponent<AudioListener>();
            }
            for (int i = 0; i < _sources.Length; i++)
            {
                var s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.loop = true;
                s.spatialBlend = 0f;
                s.volume = 0f;
                s.priority = 0;
                _sources[i] = s;
            }
        }

        private void Update()
        {
            if (_failed) return;
            try
            {
                Step();
            }
            catch (Exception e)
            {
                // Müzik oyunu asla durdurmamalı: hata olursa müziği kapat.
                _failed = true;
                Debug.LogWarning("Müzik kapatıldı: " + e.Message);
            }
        }

        private void Step()
        {
            PollJob();
            bool muted = Music.Muted;
            var want = ChaseMinigame.IsOpen ? MusicTrack.Chase : Wanted;

            if (!muted)
            {
                bool playing = _active >= 0 && _sourceTrack[_active] == want;
                if (!playing)
                {
                    if (_clips.TryGetValue(want, out var clip)) SwitchTo(want, clip);
                    else StartJob(want);
                }
            }
            else if (_active >= 0)
            {
                Remember(_active);
                _active = -1;
            }

            // Hazırda bekleyen iş yoksa diğer parçaları da önceden hazırla (kovalamaca başlarken beklemesin).
            if (_job == null && !muted)
                foreach (MusicTrack t in Enum.GetValues(typeof(MusicTrack)))
                    if (!_clips.ContainsKey(t))
                    {
                        StartJob(t);
                        break;
                    }

            float step = Volume / FadeSeconds * Time.unscaledDeltaTime;
            for (int i = 0; i < _sources.Length; i++)
            {
                var s = _sources[i];
                float target = i == _active ? Volume * Music.Level : 0f;
                s.volume = Mathf.MoveTowards(s.volume, target, step);
                if (i != _active && s.volume <= 0f && s.isPlaying)
                {
                    s.Stop();
                    _sourceTrack[i] = null;
                }
            }
        }

        private void SwitchTo(MusicTrack track, AudioClip clip)
        {
            if (_active >= 0) Remember(_active);
            // Sönmekte olan kaynak aynı parçayı çalıyorsa onu geri getir; yoksa boş (ya da en sessiz) kaynağı kullan.
            int next = -1;
            for (int i = 0; i < _sources.Length; i++)
                if (i != _active && _sourceTrack[i] == track && _sources[i].isPlaying) next = i;
            if (next < 0)
            {
                next = _active == 0 ? 1 : 0;
                if (_active < 0 && _sources[1].volume < _sources[0].volume) next = 1;
                var s = _sources[next];
                if (s.isPlaying) Remember(next);
                s.Stop();
                s.clip = clip;
                s.volume = 0f;
                s.Play();
                if (_resumeAt.TryGetValue(track, out int at) && at > 0 && at < clip.samples) s.timeSamples = at;
                _sourceTrack[next] = track;
            }
            _active = next;
        }

        /// <summary>Kesilen parçanın yerini sakla: geri dönünce baştan değil kaldığı yerden çalsın.</summary>
        private void Remember(int index)
        {
            var track = _sourceTrack[index];
            if (track == null || _sources[index].clip == null) return;
            // Kovalamaca kısa ve heyecanlı: her seferinde baştan başlasın.
            _resumeAt[track.Value] = track.Value == MusicTrack.Chase ? 0 : _sources[index].timeSamples;
        }

        private void StartJob(MusicTrack track)
        {
            if (_job != null) return;
            _jobTrack = track;
            if (Application.platform == RuntimePlatform.WebGLPlayer)
                _job = Task.FromResult(MusicSynth.Render(track)); // WebGL'de iş parçacığı yok
            else
                _job = Task.Run(() => MusicSynth.Render(track));
        }

        private void PollJob()
        {
            if (_job == null || !_job.IsCompleted) return;
            var job = _job;
            _job = null;
            if (job.IsFaulted || job.Result == null) throw job.Exception ?? new Exception("müzik üretilemedi");
            float[] data = job.Result;
            var clip = AudioClip.Create("music_" + _jobTrack, data.Length, 1, MusicSynth.DefaultRate, false);
            clip.SetData(data, 0);
            _clips[_jobTrack] = clip;
        }
    }
}
