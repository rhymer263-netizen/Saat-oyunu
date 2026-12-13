using System;
using System.Collections.Generic;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Sabah oynayan güvenlik kamerası kaydı: gece kararmış dükkâna maskeli hırsız girer, tezgâhtaki saatleri
    /// fenerle bulup tek tek alır (kasadakilere dokunamaz) ve kaçar. Üstte REC, saat damgası, karıncalanma, tarama
    /// çizgileri. Sahne (dükkân, tezgâh, saatler) ShopScreen tarafından kurulur; bu bileşen yalnızca oynatır.
    /// </summary>
    public sealed class CctvFootage : MonoBehaviour
    {
        private static CctvFootage _active;
        public static bool IsOpen => _active != null;

        public const float ViewW = 1080f, ViewH = 1400f;

        // Hırsızın tezgâh arkasındaki yeri (sahnede, alttan)
        public const float ThiefW = 560f, ThiefH = 820f, ThiefY = 450f;
        private const float EnterX = -820f, StandX = -60f, ExitX = 820f;

        private const float WalkTime = 1.6f;
        private const float GrabEach = 0.95f;
        private const float LookTime = 1.5f;
        private const float RunTime = 1.1f;
        private const float EndHold = 1.0f;

        private GameObject _root;
        private RobberyReport _report;
        private Action _done;

        private Image _thief;
        private Image _spot;
        private Text _caption;
        private Text _clock;
        private Image _recDot;
        private RawImage _noise;
        private Image _glitch;
        private readonly List<RectTransform> _taken = new List<RectTransform>();
        private readonly List<CanvasGroup> _takenAlpha = new List<CanvasGroup>();
        private readonly List<Vector2> _takenStart = new List<Vector2>();

        private float _t;
        private float _grabStart, _lookStart, _runStart, _endStart, _finish;
        private int _lastGrab = -1;
        private bool _finished;
        private string _lastPose;

        private static Texture2D _noiseTex, _scanTex;

        /// <summary>Kurulu sahneyi oynatır. taken: kayıtta alınacak saatlerin görüntüleri (sırasıyla).</summary>
        public static CctvFootage Play(GameObject root, RectTransform viewport, RectTransform stage, Image thief,
            List<RectTransform> taken, RobberyReport report, Text caption, Action done)
        {
            var f = root.AddComponent<CctvFootage>();
            _active = f;
            f._root = root;
            f._report = report;
            f._done = done;
            f._thief = thief;
            f._caption = caption;
            foreach (var w in taken)
            {
                f._taken.Add(w);
                f._takenStart.Add(w.anchoredPosition);
                var cg = w.gameObject.GetComponent<CanvasGroup>();
                if (cg == null) cg = w.gameObject.AddComponent<CanvasGroup>();
                f._takenAlpha.Add(cg);
            }
            f.BuildEffects(viewport, stage);

            f._grabStart = 1.0f + WalkTime;
            f._lookStart = f._grabStart + (report.EmptyHanded ? 0.2f : 0.3f + GrabEach * taken.Count);
            bool look = report.EmptyHanded || report.safeSaved > 0;
            f._runStart = f._lookStart + (look ? LookTime : 0f);
            f._endStart = f._runStart + RunTime;
            f._finish = f._endStart + EndHold;
            f.Caption("Gece " + report.TimeText + ". Dükkân karanlık…");
            return f;
        }

        private void BuildEffects(RectTransform viewport, RectTransform stage)
        {
            // Fener ışığı tezgâhın üstünde gezinir (renk filtresinden sonra eklenir ki parlak kalsın).
            _spot = UIKit.MakeArt(stage, "UI/shadow", "Flashlight");
            _spot.color = new Color(1f, 0.95f, 0.65f, 0f);
            UIKit.PlaceBottom(_spot.rectTransform, 0f, 640f, 300f, 120f, new Vector2(0.5f, 0.5f));

            // Gece kamerasının yeşilimsi, soluk havası
            var wash = UIKit.MakeImage(viewport, null, new Color(0.08f, 0.16f, 0.1f, _report.camera > 0 ? 0.22f : 0.38f), "Wash");
            UIKit.Stretch(wash.rectTransform);

            // Karıncalanma ve tarama çizgileri
            EnsureTextures();
            var noiseRt = UIKit.MakeRect("Noise", viewport);
            UIKit.Stretch(noiseRt);
            _noise = noiseRt.gameObject.AddComponent<RawImage>();
            _noise.texture = _noiseTex;
            _noise.raycastTarget = false;
            _noise.color = new Color(1f, 1f, 1f, _report.camera > 0 ? 0.10f : 0.22f);

            var scanRt = UIKit.MakeRect("Scanlines", viewport);
            UIKit.Stretch(scanRt);
            var scan = scanRt.gameObject.AddComponent<RawImage>();
            scan.texture = _scanTex;
            scan.raycastTarget = false;
            scan.uvRect = new Rect(0f, 0f, 1f, ViewH / 6f);

            _glitch = UIKit.MakeImage(viewport, null, new Color(1f, 1f, 1f, 0.07f), "Glitch");
            UIKit.Set(_glitch.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(ViewW, 70f));

            // Ekran yazıları: REC, kamera adı, saat damgası, semt
            var rec = UIKit.MakeRect("Rec", viewport);
            UIKit.PlaceTL(rec, 36f, 30f, 300f, 60f);
            _recDot = UIKit.MakeCircle(rec, new Color(0.95f, 0.15f, 0.12f), "Dot");
            UIKit.Set(_recDot.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(34f, 34f));
            var recText = UIKit.MakeLabel(rec, "REC", 44, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Stretch(recText.rectTransform, 50f);

            // Saat damgası sağ üstte; kamera adı, gün ve semt REC'in altında (tezgâhtaki saatleri örtmesin)
            _clock = UIKit.MakeLabel(viewport, "", 48, Color.white, TextAnchor.UpperRight, FontStyle.Bold);
            UIKit.Set(_clock.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-36f, -30f), new Vector2(560f, 64f));

            var district = Districts.Get(_report.shop);
            var cam = UIKit.MakeLabel(viewport, (_report.camera > 0 ? "KAM-1 İÇ" : "BAKKAL KAM-2") + "  ·  GÜN " + _report.day + "  ·  " +
                                                UIKit.UpperTr(district != null ? district.Name : ""), 32, Color.white, TextAnchor.UpperLeft, FontStyle.Bold);
            UIKit.Set(cam.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -96f), new Vector2(1000f, 50f));
            foreach (var t in new[] { recText, cam, _clock }) UIKit.AddShadow(t, new Color(0f, 0f, 0f, 0.8f), 3f);
        }

        private static void EnsureTextures()
        {
            if (_noiseTex == null)
            {
                const int n = 128;
                _noiseTex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
                var rnd = new System.Random(7);
                var px = new Color32[n * n];
                for (int i = 0; i < px.Length; i++)
                {
                    byte v = (byte)rnd.Next(0, 256);
                    px[i] = new Color32(v, v, v, (byte)(rnd.Next(0, 100) < 45 ? 255 : 0));
                }
                _noiseTex.SetPixels32(px);
                _noiseTex.Apply();
            }
            if (_scanTex == null)
            {
                _scanTex = new Texture2D(1, 6, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
                var px = new Color32[6];
                for (int i = 0; i < 6; i++) px[i] = i < 2 ? new Color32(0, 0, 0, 90) : new Color32(0, 0, 0, 0);
                _scanTex.SetPixels32(px);
                _scanTex.Apply();
            }
        }

        /// <summary>Kaydı sona sar (ATLA).</summary>
        public void Skip()
        {
            if (_finished) return;
            Finish();
        }

        private void Caption(string text)
        {
            if (_caption != null && _caption.text != text) _caption.text = text;
        }

        private void Pose(string path)
        {
            if (_lastPose == path) return;
            _lastPose = path;
            var s = Art.Get(path);
            if (s != null) _thief.sprite = s;
        }

        private void Update()
        {
            if (_finished) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            _t += dt;

            // Saat damgası, REC ışığı, karıncalanma, kayan bozulma şeridi
            int sec = (int)(_t * 6f);
            int total = _report.minute * 60 + 7 + sec;
            _clock.text = (total / 3600 % 24).ToString("00") + ":" + (total / 60 % 60).ToString("00") + ":" + (total % 60).ToString("00");
            _recDot.enabled = Mathf.Repeat(_t, 1f) < 0.6f;
            _noise.uvRect = new Rect(UnityEngine.Random.value, UnityEngine.Random.value, 4f, 5f);
            var g = _glitch.rectTransform;
            g.anchoredPosition = new Vector2(0f, -Mathf.Repeat(_t * 520f, ViewH + 200f) + 100f);

            var rt = _thief.rectTransform;
            float bob = 0f;
            if (_t < 1.0f)
            {
                rt.anchoredPosition = new Vector2(EnterX, ThiefY);
            }
            else if (_t < _grabStart)
            {
                float k = Mathf.SmoothStep(0f, 1f, (_t - 1.0f) / WalkTime);
                bool a = Mathf.Repeat(_t, 0.44f) < 0.22f;
                Pose(a ? "Minigame/burglar_walk1" : "Minigame/burglar_walk2");
                bob = Mathf.Abs(Mathf.Sin(_t * Mathf.PI / 0.22f)) * 10f;
                rt.anchoredPosition = new Vector2(Mathf.Lerp(EnterX, StandX, k), ThiefY + bob);
                Caption(_report.camera > 0 ? "Kilit kırıldı! Biri içeri girdi." : "Kilit kırıldı! Karşıdaki bakkalın kamerası bir gölge yakaladı.");
            }
            else if (_t < _lookStart)
            {
                Pose("Minigame/burglar_grab");
                rt.anchoredPosition = new Vector2(StandX, ThiefY - 10f);
                Grab();
            }
            else if (_t < _runStart)
            {
                Pose("Minigame/burglar_look");
                rt.anchoredPosition = new Vector2(StandX + Mathf.Sin(_t * 3f) * 30f, ThiefY);
                SpotTo(Mathf.Sin(_t * 2.2f) * 380f, 0.55f);
                Caption(_report.EmptyHanded
                    ? "Vitrinde tek saat yok: hepsi kasada! Kasayı zorladı, açamadı."
                    : "Kasayı da zorladı ama açamadı: " + _report.safeSaved + " saat kurtuldu.");
            }
            else if (_t < _endStart)
            {
                float k = (_t - _runStart) / RunTime;
                bool a = Mathf.Repeat(_t, 0.24f) < 0.12f;
                if (_report.EmptyHanded) Pose(a ? "Minigame/burglar_walk1" : "Minigame/burglar_walk2");
                else Pose(a ? "Minigame/runner_thief_run1" : "Minigame/runner_thief_run2");
                rt.anchoredPosition = new Vector2(Mathf.Lerp(StandX, ExitX, k * k), ThiefY + Mathf.Abs(Mathf.Sin(_t * 26f)) * 12f);
                _spot.color = new Color(1f, 0.95f, 0.65f, Mathf.Lerp(_spot.color.a, 0f, dt * 6f));
                Caption(_report.EmptyHanded ? "Eli boş kaçtı!" : "Saatlerle kaçtı!");
            }
            else if (_t < _finish)
            {
                rt.anchoredPosition = new Vector2(ExitX + 400f, ThiefY);
                Caption("— KAYIT SONU —");
            }
            else Finish();
        }

        /// <summary>Fener sırayla her saate döner; saat yukarı kalkıp hırsızın çuvalına uçar.</summary>
        private void Grab()
        {
            float local = _t - _grabStart - 0.3f;
            if (_report.EmptyHanded || local < 0f)
            {
                SpotTo(0f, 0.4f);
                Caption("Feneriyle tezgâha bakıyor…");
                return;
            }
            int i = Mathf.Min(_taken.Count - 1, (int)(local / GrabEach));
            float k = (local - i * GrabEach) / GrabEach;
            for (int j = 0; j < _taken.Count; j++)
            {
                float kk = j < i ? 1f : j == i ? Mathf.Clamp01((k - 0.35f) / 0.5f) : 0f;
                var start = _takenStart[j];
                var target = new Vector2(StandX + 40f, 900f);
                _taken[j].anchoredPosition = Vector2.Lerp(start, target, kk * kk) + new Vector2(0f, Mathf.Sin(kk * Mathf.PI) * 120f);
                _takenAlpha[j].alpha = 1f - Mathf.Clamp01((kk - 0.6f) / 0.4f);
            }
            SpotTo(_takenStart[i].x, 0.6f);
            if (i != _lastGrab)
            {
                _lastGrab = i;
                Sfx.Play(Sfx.Kind.Whoosh, 0.6f);
            }
            var w = _report.taken[i];
            Caption((w.Model != null ? w.Model.FullName : "Saat") + " alındı! (" + Money.Format(w.MarketValue) + ")");
        }

        private void SpotTo(float x, float alpha)
        {
            var srt = _spot.rectTransform;
            var p = srt.anchoredPosition;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            srt.anchoredPosition = new Vector2(Mathf.Lerp(p.x, x, dt * 7f), p.y);
            var c = _spot.color;
            _spot.color = new Color(c.r, c.g, c.b, Mathf.Lerp(c.a, alpha + Mathf.Sin(_t * 23f) * 0.05f, dt * 6f));
        }

        private void Finish()
        {
            if (_finished) return;
            _finished = true;
            if (_active == this) _active = null;
            var done = _done;
            if (_root != null) Destroy(_root);
            done?.Invoke();
        }

        private void OnDestroy()
        {
            if (_active == this) _active = null;
        }
    }
}
