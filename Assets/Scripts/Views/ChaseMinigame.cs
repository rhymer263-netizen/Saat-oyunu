using System;
using System.Collections.Generic;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Kapkaççı kovalamacası: üç şeritli çarşı sokağında yankesicinin peşinden koş.
    ///   Kaydır: sola/sağa şerit değiştir, yukarı zıpla (küfe), aşağı kay (pankart). Simit arabasından kaç.
    ///   Çay bardağı hızlandırır. Engele çarparsan hırsız açılır. Yetişirsen saat geri gelir; uzaklaşırsa kaçar.
    /// Dükkânda güvenlik varsa yankesiciyi görevli kovalar (oyuncu yönetir, görevli daha hızlı koşar).
    /// Perspektif, çizimdeki sokakla aynı: s(z) = 6 / (6 + z).
    /// </summary>
    public sealed class ChaseMinigame : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        private static ChaseMinigame _active;
        public static bool IsOpen => _active != null;

        // Sahne (sokak çizimi) 1080 x 1600; ufuk üstten 620, yer çizgisi s=1'de 720 aşağıda
        private const float StageW = 1080f, StageH = 1600f;
        private const float Depth = 6f, HorizonTop = 620f, GroundSpan = 720f;
        private const float LaneX = 300f;
        private const float FarZ = 44f;

        private const float StartDistance = 11f;
        private const float EscapeDistance = 20f;
        private const float CatchDistance = 1.1f;
        private const float TimeLimit = 32f;
        private const float BaseClose = 0.55f;     // temiz koşuda mesafe kapanma hızı (birim/sn)
        private const float HitPenalty = 2.4f;
        private const float TeaBonus = 1.3f;
        private const float JumpTime = 0.62f, SlideTime = 0.7f, JumpHeight = 240f;

        private enum Kind { Crate, Cart, Banner, Tea, Lamp }

        private sealed class Thing
        {
            public Kind Kind;
            public float Z;
            public float X;
            public Image Image;
            public Vector2 Size;   // s = 1'deki boyut
            public float Lift;     // yerden yükseklik (s = 1'de)
            public bool Checked;
        }

        private readonly List<Thing> _things = new List<Thing>();
        private readonly List<Image> _dashes = new List<Image>();
        private readonly List<float> _dashZ = new List<float>();

        private WatchItem _watch;
        private bool _guard;
        private float _bonus;
        private Func<bool, ActionResult> _finish;
        private Action _closed;

        private GameObject _root;
        private RectTransform _stage;
        private RectTransform _ground;   // kesik çizgiler, gölgeler
        private RectTransform _world;    // derinliğe göre sıralanan çizimler
        private MinigameFx _fx;
        private Text _status;
        private Text _distLabel;
        private Image _distFill;
        private Image _timeFill;
        private Text _countText;

        // Koşucu (oyuncu ya da görevli)
        private Image _runner;
        private Image _runnerShadow;
        private string _runnerKind;
        private int _lane;
        private float _x;
        private float _jumpT = -1f, _slideT = -1f;
        private float _stumble;
        private float _boost;

        // Hırsız
        private Image _thief;
        private Image _thiefShadow;
        private int _thiefLane;
        private float _thiefX;
        private float _thiefLaneTimer;
        private float _thiefJumpT = -1f, _thiefSlideT = -1f;

        private float _dist = StartDistance;
        private float _time;
        private float _countdown = 3f;
        private int _shownCount = -1;
        private float _speed = 14f;
        private float _spawnAcc;
        private float _nextGap = 16f;
        private float _anim;
        private bool _done;
        private bool _caught;
        private float _endT;

        // Kaydırma
        private Vector2 _pressPos;
        private bool _pressed;
        private bool _swiped;

        private System.Random _rnd;
        private Transform _layer;
        private bool _practice;
        private Button _quit;

        /// <param name="practice">Antrenman (geliştirici testi): sonunda TEKRAR / KAPAT düğmeleri çıkar, kendiliğinden kapanmaz.</param>
        public static void Open(Transform layer, WatchItem watch, bool guard, double speedBonus, Func<bool, ActionResult> finish,
            Action closed, bool practice = false)
        {
            if (IsOpen) return;
            var root = UIKit.MakeRect("ChaseGame", layer);
            UIKit.Stretch(root);
            root.SetAsLastSibling();
            var bg = UIKit.MakeImage(root, null, Theme.Hex(0x14121A), "Bg");
            bg.raycastTarget = true;
            UIKit.Stretch(bg.rectTransform);

            var stage = UIKit.MakeRect("Stage", root);
            stage.anchorMin = stage.anchorMax = new Vector2(0.5f, 0.5f);
            stage.pivot = new Vector2(0.5f, 0.5f);
            stage.sizeDelta = new Vector2(StageW, StageH);
            stage.anchoredPosition = new Vector2(0f, -40f);
            Canvas.ForceUpdateCanvases();
            var size = root.rect.size;
            if (size.x < 100f || size.y < 100f) size = new Vector2(1080f, 2160f);
            float scale = Mathf.Min(size.x / StageW, (size.y - 440f) / StageH);
            stage.localScale = Vector3.one * Mathf.Max(0.4f, scale);
            stage.gameObject.AddComponent<RectMask2D>();

            var street = UIKit.MakeArt(stage, "Minigame/chase_street", "Street");
            street.raycastTarget = true;
            UIKit.Stretch(street.rectTransform);

            var mg = street.gameObject.AddComponent<ChaseMinigame>();
            _active = mg;
            mg._root = root.gameObject;
            mg._stage = stage;
            mg._watch = watch;
            mg._guard = guard;
            mg._bonus = (float)speedBonus;
            mg._finish = finish;
            mg._closed = closed;
            mg._layer = layer;
            mg._practice = practice;
            mg._rnd = new System.Random(Environment.TickCount);
            mg.Build(root);
            // İlk kovalamaca: koşu başlamadan el kaydırmaları gösterir, oyuncu dener (dünya durur)
            Tutorial.Run("chase", new GuideFunc(mg.Guide), mg, 0.4f);
        }

        private float R(float a, float b) => a + (float)_rnd.NextDouble() * (b - a);

        private static float S(float z) => Depth / (Depth + Mathf.Max(-Depth * 0.8f, z));

        /// <summary>Yer noktasının sahnedeki yeri (sahne ortasına göre, y yukarı).</summary>
        private static Vector2 Ground(float x, float z)
        {
            float s = S(z);
            return new Vector2(x * s, StageH / 2f - HorizonTop - GroundSpan * s);
        }

        private void Build(RectTransform root)
        {
            _ground = UIKit.MakeRect("Ground", _stage);
            UIKit.Stretch(_ground);
            _world = UIKit.MakeRect("World", _stage);
            UIKit.Stretch(_world);

            // Şerit çizgileri (kayan kesikler)
            for (int side = -1; side <= 1; side += 2)
                for (float z = -1f; z < FarZ; z += 4f)
                {
                    var d = UIKit.MakeImage(_ground, null, new Color(1f, 1f, 1f, 0.55f), "Dash");
                    d.raycastTarget = false;
                    d.rectTransform.anchorMin = d.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                    _dashes.Add(d);
                    _dashZ.Add(side * 1000f + z); // işaret: taraf
                }

            // Sokak lambaları
            for (float z = 2f; z < FarZ; z += 9f)
            {
                SpawnThing(Kind.Lamp, -565f, z);
                SpawnThing(Kind.Lamp, 565f, z + 4.5f);
            }

            _runnerKind = _guard ? "guard" : "player";
            _runnerShadow = Shadow();
            _runner = Sprite("Minigame/runner_" + _runnerKind + "_run1", "Runner");
            _thiefShadow = Shadow();
            _thief = Sprite("Minigame/runner_thief_run1", "Thief");
            _thiefLane = _rnd.Next(-1, 2);
            _thiefX = _thiefLane * LaneX;

            _fx = MinigameFx.Create(_stage);

            // Üst bilgi
            var title = UIKit.MakeLabel(root, _guard ? "GÜVENLİK KOVALIYOR!" : "YANKESİCİ KAÇIYOR!", 52, Theme.Gold,
                TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.AddShadow(title);
            UIKit.PlaceTop(title.rectTransform, 0f, 40f, 1000f, 64f);
            var sub = UIKit.MakeLabel(root, (_practice ? "[ANTRENMAN] " : "") + (_watch != null ? _watch.Model.FullName + " elinde! " : "") +
                                            (_guard ? "Görevliyi sen yönet, o daha hızlı koşar." : "Peşinden koş, yetiş!"),
                28, Theme.TextSoft, TextAnchor.MiddleCenter);
            sub.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.PlaceTop(sub.rectTransform, 0f, 104f, 1000f, 44f);

            var bar = UIKit.MakePanel(root, Theme.Well, 18f, "DistBar");
            UIKit.PlaceTop(bar.rectTransform, 0f, 160f, 860f, 36f);
            _distFill = UIKit.MakePanel(bar.transform, Theme.Positive, 18f, "Fill");
            _distFill.rectTransform.anchorMin = Vector2.zero;
            _distFill.rectTransform.anchorMax = new Vector2(0.3f, 1f);
            _distFill.rectTransform.offsetMin = _distFill.rectTransform.offsetMax = Vector2.zero;
            _distLabel = UIKit.MakeBold(bar.transform, "", 24, Theme.Text, TextAnchor.MiddleCenter);
            UIKit.Stretch(_distLabel.rectTransform);
            var tbar = UIKit.MakePanel(root, Theme.Well, 8f, "TimeBar");
            UIKit.PlaceTop(tbar.rectTransform, 0f, 204f, 860f, 14f);
            _timeFill = UIKit.MakePanel(tbar.transform, Theme.Gold, 7f, "Fill");
            _timeFill.rectTransform.anchorMin = Vector2.zero;
            _timeFill.rectTransform.anchorMax = Vector2.one;
            _timeFill.rectTransform.offsetMin = _timeFill.rectTransform.offsetMax = Vector2.zero;

            if (_watch != null)
            {
                var w = WatchIcon.Create(root, _watch.Model, 70f, _watch.defects);
                w.anchorMin = w.anchorMax = new Vector2(1f, 1f);
                w.pivot = new Vector2(1f, 1f);
                w.anchoredPosition = new Vector2(-30f, -150f);
                foreach (var g in w.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
            }

            _status = UIKit.MakeBold(root, "", 30, Theme.TextWarm, TextAnchor.MiddleCenter);
            UIKit.PlaceBottom(_status.rectTransform, 0f, 120f, 1000f, 44f);
            var help = UIKit.MakeLabel(root, "Kaydır: ← → şerit  ·  ↑ zıpla (küfe)  ·  ↓ kay (pankart)  ·  simit arabasından kaç!" +
                                             (Application.isMobilePlatform ? "" : "\nKlavye: ok tuşları ya da WASD, boşluk zıplar"),
                24, Theme.TextMuted, TextAnchor.MiddleCenter);
            help.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.PlaceBottom(help.rectTransform, 0f, 74f, 1000f, Application.isMobilePlatform ? 40f : 72f);
            _quit = UIKit.MakeButton(root, "Pes et", ButtonStyle.Dark, () => End(false, "Peşini bıraktın..."), "x", 60f, 26);
            UIKit.PlaceBottom((RectTransform)_quit.transform, 0f, 10f, 260f, 60f);

            _countText = UIKit.MakeBold(_stage, "", 220, Theme.GoldLight, TextAnchor.MiddleCenter);
            _countText.raycastTarget = false;
            UIKit.AddShadow(_countText, new Color(0f, 0f, 0f, 0.8f), 6f);
            UIKit.Place(_countText.rectTransform, 600f, 300f, 0f, 150f);

            Render(0f);
        }

        private Image Sprite(string path, string name)
        {
            var img = UIKit.MakeArt(_world, path, name);
            img.raycastTarget = false;
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.02f);
            return img;
        }

        private Image Shadow()
        {
            var img = UIKit.MakeArt(_ground, "UI/shadow", "Shadow");
            img.raycastTarget = false;
            img.color = new Color(0f, 0f, 0f, 0.55f);
            img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            return img;
        }

        private Thing SpawnThing(Kind kind, float x, float z)
        {
            string path;
            Vector2 size;
            float lift = 0f;
            switch (kind)
            {
                case Kind.Crate: path = "Minigame/ob_crate"; size = new Vector2(270f, 198f); break;
                case Kind.Cart: path = "Minigame/ob_cart"; size = new Vector2(310f, 362f); break;
                case Kind.Banner: path = "Minigame/ob_banner"; size = new Vector2(1000f, 440f); break;
                case Kind.Tea: path = "Minigame/pickup_tea"; size = new Vector2(96f, 131f); lift = 60f; break;
                default: path = "Minigame/lamp"; size = new Vector2(80f, 500f); break;
            }
            var t = new Thing { Kind = kind, X = x, Z = z, Image = Sprite(path, kind.ToString()), Size = size, Lift = lift };
            _things.Add(t);
            return t;
        }

        // ------------------------------------------------------------------

        private void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            ReadKeys();
            if (_done)
            {
                _endT += dt;
                if (_caught) _dist = Mathf.MoveTowards(_dist, 0.3f, dt * 4f);
                else _dist += dt * 14f;
                Render(dt);
                return;
            }
            if (_countdown > 0f && Tutorial.HoldsClock)
            {
                // Öğretici: sokak durur, koşucu yerinde sağa sola geçer, zıplar, kayar
                _countText.text = "";
                _status.text = "";
                MoveRunner(dt);
                Render(dt * 0.3f);
                return;
            }
            if (_countdown > 0f)
            {
                _countdown -= dt;
                int n = Mathf.CeilToInt(_countdown);
                if (n != _shownCount)
                {
                    _shownCount = n;
                    _countText.text = n > 0 ? n.ToString() : "";
                    if (n > 0) Sfx.Play(Sfx.Kind.Click, 0.8f, 0.8f + 0.1f * (3 - n));
                    else
                    {
                        _fx.Popup(new Vector2(0f, 200f), "KOŞ!", Theme.GoldLight, 120);
                        Sfx.Play(Sfx.Kind.Whoosh, 0.8f, 1f);
                    }
                }
                float frac = _countdown - Mathf.Floor(_countdown);
                _countText.rectTransform.localScale = Vector3.one * (0.7f + 0.6f * frac);
                _status.text = "Hazır ol…";
                Render(dt * 0.3f);
                return;
            }

            _time += dt;
            _speed = 14f + _time * 0.25f;
            float move = _speed * dt * (_stumble > 0f ? 0.55f : 1f);

            // Dünya oyuncuya doğru akar
            for (int i = _things.Count - 1; i >= 0; i--)
            {
                var t = _things[i];
                t.Z -= move;
                if (t.Z < -1.6f)
                {
                    if (t.Kind == Kind.Lamp) { t.Z += FarZ + 1.5f; continue; }
                    Destroy(t.Image.gameObject);
                    _things.RemoveAt(i);
                }
            }
            for (int i = 0; i < _dashZ.Count; i++)
            {
                float side = Mathf.Sign(_dashZ[i]);
                float z = _dashZ[i] - side * 1000f - move;
                if (z < -1.5f) z += FarZ + 1f;
                _dashZ[i] = side * 1000f + z;
            }

            // Engel üret
            _spawnAcc += move;
            if (_time > 0.8f && _spawnAcc >= _nextGap)
            {
                _spawnAcc = 0f;
                _nextGap = Mathf.Max(11f, R(16f, 21f) - _time * 0.2f);
                SpawnPattern();
            }

            // Koşucu
            MoveRunner(dt);
            if (_stumble > 0f) _stumble -= dt;
            if (_boost > 0f) _boost -= dt;

            // Çarpışmalar (oyuncu z = 0'da)
            foreach (var t in _things)
            {
                if (t.Checked || t.Kind == Kind.Lamp || t.Z > 0.45f) continue;
                t.Checked = true;
                bool sameLane = t.Kind == Kind.Banner || Mathf.Abs(t.X - _x) < LaneX * 0.55f;
                if (!sameLane) continue;
                switch (t.Kind)
                {
                    case Kind.Tea:
                        _dist = Mathf.Max(CatchDistance * 0.9f, _dist - TeaBonus);
                        _boost = 1.0f;
                        t.Image.enabled = false;
                        _fx.Popup(new Vector2(_x, -300f), "Çay! Hız!", Theme.GoldLight, 56);
                        _fx.Float(new Vector2(_x, -360f), Theme.GoldLight, 10, 16f);
                        Sfx.Play(Sfx.Kind.Ding, 0.7f, 1.4f);
                        break;
                    case Kind.Crate:
                        if (JumpLift() < 70f) Hit("Küfeye takıldın!");
                        break;
                    case Kind.Banner:
                        if (_slideT < 0f) Hit("Pankarta çarptın!");
                        break;
                    case Kind.Cart:
                        Hit("Simit arabasına çarptın!");
                        break;
                }
            }

            // Mesafe
            float close = (BaseClose + _bonus) * (_boost > 0f ? 1.7f : 1f);
            if (_stumble > 0f) _dist += 1.1f * dt;
            else _dist -= close * dt;

            ThiefAI(dt);

            float left = Mathf.Clamp01(1f - _time / TimeLimit);
            _timeFill.rectTransform.anchorMax = new Vector2(left, 1f);
            _timeFill.color = left > 0.3f ? Theme.Gold : Theme.Negative;
            _status.text = _stumble > 0f ? "Toparlan!" : _boost > 0f ? "Hızlandın!" : "";

            if (_dist <= CatchDistance) End(true, _guard ? "Görevli yankesiciyi yere serdi!" : "YAKALADIN!");
            else if (_dist >= EscapeDistance) End(false, "Kalabalığa karıştı, kaçtı!");
            else if (_time >= TimeLimit) End(false, "Nefesin kesildi, kaçtı!");

            Render(dt);
        }

        private void MoveRunner(float dt)
        {
            if (_jumpT >= 0f) { _jumpT += dt; if (_jumpT >= JumpTime) _jumpT = -1f; }
            if (_slideT >= 0f) { _slideT += dt; if (_slideT >= SlideTime) _slideT = -1f; }
            _x = Mathf.MoveTowards(_x, _lane * LaneX, dt * 3200f);
        }

        private float JumpLift() => _jumpT >= 0f ? JumpHeight * Mathf.Sin(Mathf.PI * _jumpT / JumpTime) : 0f;

        private void Hit(string text)
        {
            if (_stumble > 0f) return;
            _stumble = 0.6f;
            _dist += HitPenalty;
            _fx.Popup(new Vector2(_x, -260f), text, Theme.NegativeText, 46);
            _fx.Shake(_stage, 22f);
            Sfx.Play(Sfx.Kind.Buzz, 0.8f, 0.9f);
        }

        private void SpawnPattern()
        {
            int lane = _rnd.Next(-1, 2);
            double p = _rnd.NextDouble();
            var used = new List<int>();
            if (p < 0.32)
            {
                SpawnThing(Kind.Crate, lane * LaneX, FarZ);
                used.Add(lane);
            }
            else if (p < 0.55)
            {
                SpawnThing(Kind.Cart, lane * LaneX, FarZ);
                used.Add(lane);
                if (_rnd.NextDouble() < 0.5)
                {
                    int other = lane == 0 ? (_rnd.NextDouble() < 0.5 ? -1 : 1) : -lane;
                    SpawnThing(Kind.Crate, other * LaneX, FarZ);
                    used.Add(other);
                }
            }
            else if (p < 0.75)
            {
                SpawnThing(Kind.Banner, 0f, FarZ);
                return;
            }
            else
            {
                // İki şeridi kapatan arabalar: boş şeride geç
                int free = lane;
                for (int l = -1; l <= 1; l++)
                    if (l != free) { SpawnThing(Kind.Cart, l * LaneX, FarZ); used.Add(l); }
            }
            if (_rnd.NextDouble() < 0.32)
            {
                int teaLane = lane;
                for (int k = 0; k < 3 && used.Contains(teaLane); k++) teaLane = _rnd.Next(-1, 2);
                if (!used.Contains(teaLane)) SpawnThing(Kind.Tea, teaLane * LaneX, FarZ + 3f);
            }
        }

        private void ThiefAI(float dt)
        {
            if (_thiefJumpT >= 0f) { _thiefJumpT += dt; if (_thiefJumpT >= JumpTime) _thiefJumpT = -1f; }
            if (_thiefSlideT >= 0f) { _thiefSlideT += dt; if (_thiefSlideT >= SlideTime) _thiefSlideT = -1f; }
            _thiefLaneTimer -= dt;
            // Önündeki engellere tepki: araba varsa şerit değiştir, küfeden atla, pankartın altından kay
            foreach (var t in _things)
            {
                if (t.Kind == Kind.Lamp || t.Kind == Kind.Tea) continue;
                float ahead = t.Z - _dist;
                if (ahead < 0f || ahead > 2.4f) continue;
                bool sameLane = t.Kind == Kind.Banner || Mathf.Abs(t.X - _thiefLane * LaneX) < LaneX * 0.5f;
                if (!sameLane) continue;
                if (t.Kind == Kind.Banner) { if (_thiefSlideT < 0f) _thiefSlideT = 0f; }
                else if (t.Kind == Kind.Crate) { if (_thiefJumpT < 0f) _thiefJumpT = 0f; }
                else
                {
                    for (int l = -1; l <= 1; l++)
                    {
                        if (l == _thiefLane) continue;
                        bool blocked = false;
                        foreach (var o in _things)
                            if (o.Kind == Kind.Cart && Mathf.Abs(o.Z - t.Z) < 3f && Mathf.Abs(o.X - l * LaneX) < 10f) blocked = true;
                        if (!blocked) { _thiefLane = l; _thiefLaneTimer = R(1.5f, 2.5f); break; }
                    }
                }
            }
            if (_thiefLaneTimer <= 0f)
            {
                _thiefLaneTimer = R(1.2f, 2.6f);
                int next = Mathf.Clamp(_thiefLane + (_rnd.NextDouble() < 0.5 ? -1 : 1), -1, 1);
                bool cartAhead = false;
                foreach (var o in _things)
                    if (o.Kind == Kind.Cart && o.Z - _dist > -0.5f && o.Z - _dist < 5f && Mathf.Abs(o.X - next * LaneX) < 10f) cartAhead = true;
                if (!cartAhead) _thiefLane = next;
            }
            _thiefX = Mathf.MoveTowards(_thiefX, _thiefLane * LaneX, dt * 1500f);
        }

        // ------------------------------------------------------------------
        //  Çizim

        private void Render(float dt)
        {
            _anim += dt * (_speed / 14f);
            bool frameA = Mathf.FloorToInt(_anim / 0.12f) % 2 == 0;

            // Kesik çizgiler
            for (int i = 0; i < _dashes.Count; i++)
            {
                float side = Mathf.Sign(_dashZ[i]);
                float z = _dashZ[i] - side * 1000f;
                var a = Ground(side * 150f, z);
                var b = Ground(side * 150f, z + 1.6f);
                var rt = _dashes[i].rectTransform;
                rt.anchoredPosition = (a + b) / 2f;
                rt.sizeDelta = new Vector2(16f * S(z), Mathf.Abs(b.y - a.y));
                _dashes[i].enabled = z > -1f && z < FarZ;
            }

            // Engeller ve lambalar
            foreach (var t in _things)
            {
                float s = S(t.Z);
                var p = Ground(t.X, t.Z);
                float lift = t.Lift + (t.Kind == Kind.Tea ? Mathf.Sin(Time.unscaledTime * 5f + t.X) * 14f : 0f);
                var rt = t.Image.rectTransform;
                rt.anchoredPosition = p + new Vector2(0f, lift * s);
                rt.sizeDelta = t.Size * s;
                float fade = Mathf.Clamp01((FarZ + 2f - t.Z) / 6f);
                t.Image.color = new Color(1f, 1f, 1f, fade);
            }

            // Koşucu (z = 0)
            float lift0 = JumpLift();
            string pose = _slideT >= 0f ? "slide" : (_jumpT >= 0f || frameA) ? "run1" : "run2";
            SetPose(_runner, "Minigame/runner_" + _runnerKind + "_" + pose);
            var rp = Ground(_x, 0f);
            _runner.rectTransform.anchoredPosition = rp + new Vector2(0f, lift0 + (_jumpT < 0f && _slideT < 0f ? Bob() : 0f));
            _runner.rectTransform.sizeDelta = new Vector2(290f, 425f);
            _runner.color = _stumble > 0f && Mathf.FloorToInt(_stumble * 14f) % 2 == 0 ? new Color(1f, 0.55f, 0.55f) : Color.white;
            if (_done && _caught)
            {
                // yere seriliş: hırsıza doğru atılır
                float k = Mathf.Clamp01(_endT / 0.5f);
                var tp = Ground(_thiefX, _dist);
                _runner.rectTransform.anchoredPosition = Vector2.Lerp(rp, tp + new Vector2(0f, 40f), k);
                _runner.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -70f * k * Mathf.Sign(_thiefX - _x + 0.01f));
            }
            Place(_runnerShadow, rp, 1f, 1f - Mathf.Clamp01(lift0 / 400f) * 0.5f);

            // Hırsız
            float ts = S(_dist);
            float tl = _thiefJumpT >= 0f ? JumpHeight * Mathf.Sin(Mathf.PI * _thiefJumpT / JumpTime) : 0f;
            string tpose = _thiefSlideT >= 0f ? "slide" : (_thiefJumpT >= 0f || !frameA) ? "run1" : "run2";
            SetPose(_thief, "Minigame/runner_thief_" + tpose);
            var tp0 = Ground(_thiefX, _dist);
            _thief.rectTransform.anchoredPosition = tp0 + new Vector2(0f, (tl + (_thiefJumpT < 0f ? Bob() : 0f)) * ts);
            _thief.rectTransform.sizeDelta = new Vector2(290f, 425f) * ts;
            _thief.rectTransform.localRotation = _done && _caught ? Quaternion.Euler(0f, 0f, 80f * Mathf.Clamp01(_endT / 0.5f)) : Quaternion.identity;
            _thief.color = new Color(1f, 1f, 1f, Mathf.Clamp01((EscapeDistance + 6f - _dist) / 6f));
            Place(_thiefShadow, tp0, ts, 1f);

            SortWorld();

            // Mesafe göstergesi
            float closeness = Mathf.Clamp01((EscapeDistance - _dist) / (EscapeDistance - CatchDistance));
            _distFill.rectTransform.anchorMax = new Vector2(Mathf.Max(0.04f, closeness), 1f);
            _distFill.color = closeness > 0.66f ? Theme.Positive : closeness > 0.33f ? Theme.Gold : Theme.Negative;
            _distLabel.text = "Arandaki mesafe: " + Mathf.Max(0, Mathf.RoundToInt((_dist - CatchDistance) * 2f)) + " m";
        }

        private float Bob() => Mathf.Abs(Mathf.Sin(_anim * 26f)) * 12f;

        private static void Place(Image shadow, Vector2 p, float s, float alpha)
        {
            shadow.rectTransform.anchoredPosition = p;
            shadow.rectTransform.sizeDelta = new Vector2(220f, 54f) * s;
            shadow.color = new Color(0f, 0f, 0f, 0.5f * alpha);
        }

        private static void SetPose(Image img, string path)
        {
            var sprite = Art.Get(path);
            if (sprite != null && img.sprite != sprite) img.sprite = sprite;
        }

        private readonly List<KeyValuePair<float, Transform>> _order = new List<KeyValuePair<float, Transform>>();

        private void SortWorld()
        {
            _order.Clear();
            foreach (var t in _things) _order.Add(new KeyValuePair<float, Transform>(t.Z, t.Image.transform));
            _order.Add(new KeyValuePair<float, Transform>(_dist, _thief.transform));
            _order.Add(new KeyValuePair<float, Transform>(0.01f, _runner.transform));
            _order.Sort((a, b) => b.Key.CompareTo(a.Key));
            for (int i = 0; i < _order.Count; i++) _order[i].Value.SetSiblingIndex(i);
        }

        // ------------------------------------------------------------------
        //  Kaydırma

        public void OnPointerDown(PointerEventData e)
        {
            Tutorial.Press(e);
            _pressPos = e.position;
            _pressed = true;
            _swiped = false;
        }

        public void OnDrag(PointerEventData e)
        {
            Tutorial.Drag(e);
            if (!_pressed || _swiped) return;
            var d = e.position - _pressPos;
            float min = 50f * CanvasScale();
            if (d.magnitude < min) return;
            _swiped = true;
            if (Mathf.Abs(d.x) > Mathf.Abs(d.y)) Steer(d.x > 0f ? 1 : -1);
            else if (d.y > 0f) Jump();
            else Slide();
        }

        public void OnPointerUp(PointerEventData e)
        {
            Tutorial.Release(e);
            if (_pressed && !_swiped)
            {
                // Dokunma: ekranın solu/sağı şerit, ortası zıpla
                float w = Screen.width;
                if (e.position.x < w * 0.33f) Steer(-1);
                else if (e.position.x > w * 0.67f) Steer(1);
                else Jump();
            }
            _pressed = false;
        }

        private float CanvasScale()
        {
            var canvas = GetComponentInParent<Canvas>();
            return canvas != null && canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;
        }

        private void ReadKeys()
        {
            if (KeyInput.Left) Steer(-1);
            if (KeyInput.Right) Steer(1);
            if (KeyInput.Up) Jump();
            if (KeyInput.Down) Slide();
        }

        private bool CanAct => !_done && (_countdown <= 0f || Tutorial.HoldsClock);

        // Öğreticinin saydığı hareketler
        private int _steers, _jumps, _slides, _base;
        private TutorialMove _tSteer, _tJump, _tSlide;

        /// <summary>Öğretici: önce şerit değiştir, sonra zıpla, sonra kay. Hepsi bitince geri sayım başlar.</summary>
        private TutorialMove Guide(Tutorial t)
        {
            if (_done) return null;
            const float y = -250f;
            if (!t.Learned("steer"))
            {
                if (_tSteer == null)
                {
                    _tSteer = TutorialMove.Swipe("steer", "Şerit değiştirmek için parmağını sağa ya da sola kaydır.");
                    _tSteer.Begin = () => _base = _steers;
                    _tSteer.Done = () => _steers > _base;
                }
                bool right = _lane < 0;
                return _tSteer.At(_stage, new Vector2(right ? -140f : 140f, y), new Vector2(right ? 220f : -220f, y));
            }
            if (!t.Learned("jump"))
            {
                if (_tJump == null)
                {
                    _tJump = TutorialMove.Swipe("jump", "Küfelerin üstünden atlamak için YUKARI kaydır.");
                    _tJump.Begin = () => _base = _jumps;
                    _tJump.Done = () => _jumps > _base;
                }
                return _tJump.At(_stage, new Vector2(_x, y - 180f), new Vector2(_x, y + 140f));
            }
            if (!t.Learned("slide"))
            {
                if (_tSlide == null)
                {
                    _tSlide = TutorialMove.Swipe("slide", "Pankartın altından geçmek için AŞAĞI kaydır. Simit arabasından ise şerit değiştirerek kaç!");
                    _tSlide.Begin = () => _base = _slides;
                    _tSlide.Done = () => _slides > _base;
                }
                return _tSlide.At(_stage, new Vector2(_x, y + 120f), new Vector2(_x, y - 200f));
            }
            return null;
        }

        private void Steer(int dir)
        {
            if (!CanAct) return;
            int lane = Mathf.Clamp(_lane + dir, -1, 1);
            if (lane == _lane) return;
            _lane = lane;
            _steers++;
            Sfx.Play(Sfx.Kind.Whoosh, 0.35f, 1.4f, 0.05f);
        }

        private void Jump()
        {
            if (!CanAct || _jumpT >= 0f) return;
            _slideT = -1f;
            _jumpT = 0f;
            _jumps++;
            Sfx.Play(Sfx.Kind.Whoosh, 0.45f, 1.8f, 0.05f);
        }

        private void Slide()
        {
            if (!CanAct || _slideT >= 0f) return;
            _jumpT = -1f;
            _slideT = 0f;
            _slides++;
            Sfx.Play(Sfx.Kind.Scrub, 0.5f, 0.8f, 0.05f);
        }

        // ------------------------------------------------------------------

        private void End(bool caught, string text)
        {
            if (_done) return;
            _done = true;
            _caught = caught;
            _endT = 0f;
            _countText.text = "";
            var result = _finish != null ? _finish(caught) : ActionResult.Success();
            _fx.Popup(new Vector2(0f, 250f), caught ? "YAKALANDI!" : "KAÇTI!", caught ? Theme.GoldLight : Theme.NegativeText, 110);
            _status.text = text;
            if (caught)
            {
                _fx.Confetti(90);
                Sfx.Play(Sfx.Kind.Fanfare, 0.9f, 1f);
            }
            else Sfx.Play(Sfx.Kind.Buzz, 0.8f, 0.7f);
            if (_practice) StartCoroutine(PracticeButtons());
            else StartCoroutine(CloseSoon(result));
        }

        private System.Collections.IEnumerator PracticeButtons()
        {
            yield return new WaitForSecondsRealtime(1.2f);
            _quit.gameObject.SetActive(false);
            var root = (RectTransform)_root.transform;
            var again = UIKit.MakeButton(root, "TEKRAR", ButtonStyle.Green, Restart, "flag", 72f, 30);
            UIKit.PlaceBottom((RectTransform)again.transform, -170f, 6f, 320f, 72f);
            var close = UIKit.MakeButton(root, "KAPAT", ButtonStyle.Dark, Close, "x", 72f, 30);
            UIKit.PlaceBottom((RectTransform)close.transform, 170f, 6f, 320f, 72f);
        }

        private void Restart()
        {
            var layer = _layer;
            var watch = _watch;
            bool guard = _guard;
            float bonus = _bonus;
            var finish = _finish;
            var closed = _closed;
            Release();
            Destroy(_root);
            Open(layer, watch, guard, bonus, finish, closed, true);
        }

        private void Close()
        {
            Release();
            Destroy(_root);
            _closed?.Invoke();
        }

        private System.Collections.IEnumerator CloseSoon(ActionResult result)
        {
            yield return new WaitForSecondsRealtime(2.2f);
            Release();
            Destroy(_root);
            _closed?.Invoke();
        }

        private void Release()
        {
            if (_active == this) _active = null;
        }

        private void OnDestroy() => Release();
    }
}
