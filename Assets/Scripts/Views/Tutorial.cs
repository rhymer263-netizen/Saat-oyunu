using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>Öğretici elin yaptığı hareket.</summary>
    public enum TutGesture
    {
        Tap,    // dokun
        Drag,   // basılı tutup bir yerden bir yere sürükle
        Scrub,  // basılı tutup ileri geri sürt
        Swipe,  // hızlıca kaydır
    }

    /// <summary>
    /// Öğreticinin tek hamlesi: elin nerede ne yapacağı. Konumlar Space'in yerel koordinatlarıdır
    /// (mini oyunun tahtası, oyun alanı ya da hedef butonun kendisi).
    /// Aynı Key ile dönen hamle aynı adımdır: el bir kez gösterir (gerçek dokunma gönderir), sonra sıra oyuncuya geçer.
    /// </summary>
    public sealed class TutorialMove
    {
        /// <summary>Şimdilik gösterilecek bir şey yok (aşama geçişi, hedef henüz ekranda değil).</summary>
        public static readonly TutorialMove Wait = new TutorialMove("~wait", null);

        /// <summary>Öğreticiyi görülmüş saymadan bırak (hedef kayboldu).</summary>
        public static readonly TutorialMove Abort = new TutorialMove("~abort", null);

        public readonly string Key;
        public string Caption;
        public TutGesture Gesture = TutGesture.Tap;
        public RectTransform Space;
        public Vector2 From;
        public Vector2 To;
        public float Duration = 1f;

        /// <summary>Gösterirken gerçek dokunma gönderilsin mi (sürüklemelerde evet: oyuncu etkisini görür).</summary>
        public bool Real;

        /// <summary>El göstermeden doğrudan "sıra sende".</summary>
        public bool NoDemo;

        /// <summary>Ekranı karart, sadece hedefi açık bırak (menü/buton öğreticileri).</summary>
        public bool Spotlight;

        /// <summary>Oyuncu bu kadar kez yapınca öğrenilmiş sayılır (0: oyunun durumu değişince).</summary>
        public int Reps;

        /// <summary>Zamanlı dokunuş: el, bu doğru olduğunda basar (ayar ibresi bölgedeyken gibi).</summary>
        public Func<bool> When;

        /// <summary>Oyuncu sırası başladıktan sonra doğru olunca öğrenilmiş sayılır.</summary>
        public Func<bool> Done;

        /// <summary>Oyuncunun sırası başlarken çağrılır (Done'un karşılaştıracağı başlangıç değerini almak için).</summary>
        public Action Begin;

        public TutorialMove(string key, string caption)
        {
            Key = key;
            Caption = caption;
        }

        public static TutorialMove Tap(string key, string caption)
        {
            return new TutorialMove(key, caption) { Gesture = TutGesture.Tap, Duration = 0f };
        }

        public static TutorialMove Drag(string key, string caption, float duration = 1f)
        {
            return new TutorialMove(key, caption) { Gesture = TutGesture.Drag, Duration = duration, Real = true, Reps = 1 };
        }

        public static TutorialMove Scrub(string key, string caption, float duration = 1.6f)
        {
            return new TutorialMove(key, caption) { Gesture = TutGesture.Scrub, Duration = duration, Real = true, Reps = 1 };
        }

        public static TutorialMove Swipe(string key, string caption)
        {
            return new TutorialMove(key, caption) { Gesture = TutGesture.Swipe, Duration = 0.26f, Real = true, Reps = 1 };
        }

        /// <summary>Konumu günceller (rehberler her karede hedefin son yerini verir).</summary>
        public TutorialMove At(RectTransform space, Vector2 from, Vector2? to = null)
        {
            Space = space;
            From = from;
            To = to ?? from;
            return this;
        }
    }

    /// <summary>
    /// Mini oyunların rehberi: her karede oyunun durumuna bakıp bir sonraki hamleyi söyler.
    /// null dönerse öğretici biter ("Harika!"), TutorialMove.Wait dönerse el bir süre görünmez.
    /// </summary>
    public interface ITutorialGuide
    {
        TutorialMove Next(Tutorial tutorial);
    }

    /// <summary>Tek fonksiyonluk rehber (oyunun durumuna bakıp hamle döndüren metot).</summary>
    public sealed class GuideFunc : ITutorialGuide
    {
        private readonly Func<Tutorial, TutorialMove> _next;

        public GuideFunc(Func<Tutorial, TutorialMove> next)
        {
            _next = next;
        }

        public TutorialMove Next(Tutorial tutorial) => _next(tutorial);
    }

    /// <summary>Ekran öğreticisinin bir adımı: işaretli (Tutorial.Tag) bir butona dokun ya da kaydırıcıyı sürükle.</summary>
    public sealed class TutorialStep
    {
        public string Target;
        public string Caption;
        public TutGesture Gesture = TutGesture.Tap;
        public Vector2 DragBy;
        public bool Optional;
        public Func<bool> Done;

        /// <summary>Bu da kullanılırsa adım geçilmiş sayılır (ör. Kabul yerine yeniden teklif verdi).</summary>
        public string Or;

        public static TutorialStep Tap(string target, string caption, bool optional = false)
        {
            return new TutorialStep { Target = target, Caption = caption, Optional = optional };
        }

        public static TutorialStep Slide(string target, string caption, Vector2 by, bool optional = false)
        {
            return new TutorialStep { Target = target, Caption = caption, Gesture = TutGesture.Drag, DragBy = by, Optional = optional };
        }
    }

    /// <summary>
    /// Göstererek öğreten öğretici. Oyuncu bir mekaniği ilk kez denediğinde:
    ///   1) "İZLE": çizilmiş bir el ekrana gelir ve hareketi kendisi yapar. Sürüklemelerde oyuna gerçek dokunma
    ///      olayları gönderir: bez camı gerçekten siler, süpürge çöpü gerçekten iter (oyuncu etkisini görür).
    ///      Bu sırada oyuncunun dokunuşları engellenir.
    ///   2) "SIRA SENDE": el yarı saydam olarak hareketi tekrar tekrar gösterir, oyuncu yapınca geçer.
    ///      Mini oyunların süresi bu sırada işlemez (HoldsClock).
    /// Menü ve buton adımlarında ekran kararır, sadece dokunulacak yer açık kalır (spot ışığı).
    /// Her öğretici bir kez gösterilir (cihazda saklanır); Ayarlar'dan kapatılabilir ya da baştan gösterilebilir.
    /// </summary>
    public sealed class Tutorial : MonoBehaviour
    {
        private const int GhostId = -77;
        private const string SeenKey = "tut_seen";
        private const string EnabledKey = "tut_on";
        private const float HandSize = 190f;
        private static readonly Vector2 HandPivot = new Vector2(0.406f, 0.94f);
        private static readonly Color Dim = new Color(0.02f, 0.015f, 0.01f, 0.66f);
        private static readonly Color WatchColor = Theme.Info;

        private enum Phase { Off, Delay, Idle, Demo, Player, Bravo }

        private static Tutorial _i;
        private static HashSet<string> _seen;

        private sealed class Entry
        {
            public RectTransform Rect;
            public Selectable Control;
        }

        private static readonly Dictionary<string, Entry> Tags = new Dictionary<string, Entry>();

        // Görseller
        private RectTransform _root;
        private Canvas _canvas;
        private GameObject _blocker;
        private readonly Image[] _dims = new Image[4];
        private Image _ring;
        private RectTransform _hand;
        private Image _handImage;
        private RectTransform _ripple;
        private Image _rippleImage;
        private float _rippleT = 9f;
        private readonly List<Image> _dots = new List<Image>();
        private RectTransform _bubble;
        private Image _badge;
        private Text _badgeText;
        private Text _caption;
        private GameObject _skip;

        private Transform _overlay;   // pencereler ve mini oyunlar (hedefin önünü kapatıyorlar mı?)

        // Sırada bekleyen ekran öğreticileri (biri bitince sıradaki başlar)
        private readonly List<KeyValuePair<string, TutorialStep[]>> _queue = new List<KeyValuePair<string, TutorialStep[]>>();
        private bool _bravo;

        // Çalışan öğretici
        private string _id;
        private ITutorialGuide _guide;
        private UnityEngine.Object _owner;
        private bool _owned;
        private Phase _phase = Phase.Off;
        private float _t;
        private float _delay;
        private TutorialMove _move;
        private readonly HashSet<string> _learned = new HashSet<string>();
        private readonly HashSet<string> _demoed = new HashSet<string>();
        private bool _learnedAny;
        private readonly Dictionary<string, float> _hits = new Dictionary<string, float>();

        // Oyuncunun parmağı
        private bool _fingerDown;
        private float _path;
        private int _reps;
        private bool _pressedThisTurn;

        // El animasyonu: 0 gel, 1 bekle (zamanlı), 2 bas, 3 hareket, 4 bırak, 5 dur
        private int _stage;
        private float _st;
        private PointerEventData _ghost;
        private bool _ghostDown;

        // ------------------------------------------------------------------
        //  Ayarlar ve kayıt

        /// <summary>Öğreticiler açık mı (Ayarlar).</summary>
        public static bool Enabled
        {
            get => PlayerPrefs.GetInt(EnabledKey, 1) == 1;
            set
            {
                PlayerPrefs.SetInt(EnabledKey, value ? 1 : 0);
                PlayerPrefs.Save();
                if (!value && _i != null) _i.Stop(false);
            }
        }

        private static HashSet<string> Seen
        {
            get
            {
                if (_seen == null)
                    _seen = new HashSet<string>(PlayerPrefs.GetString(SeenKey, "")
                        .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
                return _seen;
            }
        }

        public static bool IsSeen(string id) => Seen.Contains(id);

        public static void MarkSeen(string id)
        {
            if (!Seen.Add(id)) return;
            PlayerPrefs.SetString(SeenKey, string.Join(",", _seen));
            PlayerPrefs.Save();
        }

        /// <summary>Bütün öğreticiler yeniden gösterilsin.</summary>
        public static void ResetAll()
        {
            _seen = new HashSet<string>();
            PlayerPrefs.DeleteKey(SeenKey);
            PlayerPrefs.Save();
        }

        /// <summary>Bu öğretici şimdi başlatılabilir mi (açık, görülmemiş, başka öğretici çalışmıyor).</summary>
        public static bool Wants(string id) => _i != null && Enabled && !IsSeen(id) && (_i._guide == null || _i._phase == Phase.Bravo);

        /// <summary>
        /// Mini oyun öğreticisi çalışıyor: oyunun süresi işlemesin (oyuncu acele etmeden izleyip denesin).
        /// </summary>
        public static bool HoldsClock => _i != null && _i._guide != null && _i._owned &&
                                         (_i._phase == Phase.Delay || _i._phase == Phase.Demo || _i._phase == Phase.Player);

        /// <summary>Herhangi bir öğretici ekranda mı.</summary>
        public static bool Busy => _i != null && _i._guide != null;

        /// <summary>Oyuncu bu adımı yaptı mı (rehberler bakar).</summary>
        public bool Learned(string key) => _learned.Contains(key);

        // ------------------------------------------------------------------
        //  Başlatma

        /// <summary>Mini oyun öğreticisini başlatır (görülmemişse). owner yok olunca öğretici de biter.</summary>
        public static bool Run(string id, ITutorialGuide guide, Component owner, float delay = 0.5f)
        {
            if (_i == null || guide == null || !Enabled || IsSeen(id)) return false;
            if (_i._guide != null && _i._phase != Phase.Bravo)
            {
                if (_i._id == id || _i._owned) return false;
                // Mini oyun, ekran öğreticisinin önüne geçer; o sonra yeniden sunulur
                _i._guide = null;
                _i._id = null;
            }
            _i.Begin(id, guide, owner, delay, true);
            return true;
        }

        /// <summary>Ekran öğreticisi: işaretli butonlara sırayla dokundurur. Ekran her çizildiğinde çağrılabilir.</summary>
        public static void Offer(string id, params TutorialStep[] steps)
        {
            if (_i == null || !Enabled || IsSeen(id) || steps == null || steps.Length == 0) return;
            if (_i._id == id) return;
            if (!Wants(id))
            {
                // Başka öğretici sürüyor: sıraya al (aynı öğretici bir kez)
                _i._queue.RemoveAll(q => q.Key == id);
                _i._queue.Add(new KeyValuePair<string, TutorialStep[]>(id, steps));
                return;
            }
            _i.Begin(id, new StepGuide(steps), null, 0.55f, steps.Length > 1);
        }

        /// <summary>Ekran öğreticisi için bir butonu/kaydırıcıyı işaretler (ekran baştan çizildikçe yenisi kaydedilir).</summary>
        public static T Tag<T>(T component, string id) where T : Component
        {
            if (component == null) return null;
            var rt = component.transform as RectTransform;
            if (rt == null) return component;
            var control = component as Selectable;
            if (control == null) control = component.GetComponent<Selectable>();
            Tags[id] = new Entry { Rect = rt, Control = control };
            var button = control as Button;
            if (button != null) button.onClick.AddListener(() => Hit(id));
            var slider = control as Slider;
            if (slider != null) slider.onValueChanged.AddListener(_ => Hit(id));
            return component;
        }

        /// <summary>İşaretli bir şey kullanıldı (Tag'li butonlar kendiliğinden bildirir).</summary>
        public static void Hit(string id)
        {
            if (_i == null || _i._guide == null || _i._phase == Phase.Demo) return;
            _i._hits[id] = Time.unscaledTime;
            // Son adımın düğmesi basıldı: hemen görülmüş say (düğme bir mini oyun açıp bu öğreticiyi kesebilir)
            var steps = _i._guide as StepGuide;
            if (steps != null && steps.IsLast(id) && !string.IsNullOrEmpty(_i._id)) MarkSeen(_i._id);
        }

        /// <summary>İşaretli hedef ekranda, kullanılabilir ve önü açıksa (üstünde pencere yoksa) döner.</summary>
        public static RectTransform Find(string id)
        {
            Entry e;
            if (!Tags.TryGetValue(id, out e) || e.Rect == null || !e.Rect.gameObject.activeInHierarchy) return null;
            if (e.Control != null && !e.Control.IsInteractable()) return null;
            Vector3 c = e.Rect.TransformPoint(e.Rect.rect.center);
            if (c.x < 0f || c.y < 0f || c.x > UnityEngine.Screen.width || c.y > UnityEngine.Screen.height) return null;
            if (_i != null && !_i.Reachable(e.Rect, c)) return null;
            return e.Rect;
        }

        /// <summary>Hedefin ortasına dokunulsa ona mı gider, yoksa üstündeki bir pencereye mi?</summary>
        private bool Reachable(RectTransform target, Vector2 screen)
        {
            var es = EventSystem.current;
            if (es == null || _overlay == null) return true;
            if (_probe == null) _probe = new PointerEventData(es);
            _probe.position = screen;
            var hit = RaycastBelow(es, _probe).gameObject;
            if (hit == null) return true;
            var t = hit.transform;
            if (t.IsChildOf(target)) return true;
            // Hedef ekrandaysa ama önünde bir pencere / mini oyun varsa bekle
            return !t.IsChildOf(_overlay);
        }

        private PointerEventData _probe;

        private bool HitAfter(string id, float time)
        {
            float t;
            return _hits.TryGetValue(id, out t) && t >= time;
        }

        // ------------------------------------------------------------------
        //  Mini oyunların bildirdiği dokunuşlar (oyuncunun parmağı nerede, ne kadar sürükledi)

        public static void Press(PointerEventData e)
        {
            if (_i == null || e == null || e.pointerId == GhostId) return;
            _i._fingerDown = true;
            _i._path = 0f;
            if (_i._phase == Phase.Player) _i._pressedThisTurn = true;
        }

        public static void Drag(PointerEventData e)
        {
            if (_i == null || e == null || e.pointerId == GhostId) return;
            float scale = _i._canvas != null ? Mathf.Max(0.01f, _i._canvas.scaleFactor) : 1f;
            _i._path += e.delta.magnitude / scale;
        }

        public static void Release(PointerEventData e)
        {
            if (_i == null || e == null || e.pointerId == GhostId) return;
            _i._fingerDown = false;
            if (_i._phase != Phase.Player || _i._move == null) return;
            if (_i._move.Gesture == TutGesture.Tap || _i._path >= 50f) _i._reps++;
        }

        // ------------------------------------------------------------------
        //  Kurulum

        public static Tutorial Create(Transform parent, Transform overlay)
        {
            var root = UIKit.MakeRect("Tutorial", parent);
            UIKit.Stretch(root);
            root.SetAsLastSibling();
            var canvas = root.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = 60;
            root.gameObject.AddComponent<GraphicRaycaster>();

            var t = root.gameObject.AddComponent<Tutorial>();
            t._root = root;
            t._canvas = canvas;
            t._overlay = overlay;
            t.Build();
            _i = t;
            return t;
        }

        private void Build()
        {
            // Gösterirken oyuncunun dokunuşlarını tutan saydam perde
            var blocker = UIKit.MakeImage(_root, null, new Color(0f, 0f, 0f, 0.001f), "Blocker");
            blocker.raycastTarget = true;
            UIKit.Stretch(blocker.rectTransform);
            _blocker = blocker.gameObject;

            // Spot ışığı: deliğin etrafında dört koyu dikdörtgen + parlayan çerçeve
            for (int k = 0; k < 4; k++)
            {
                var d = UIKit.MakeImage(_root, null, Dim, "Dim");
                d.raycastTarget = true;
                d.rectTransform.anchorMin = d.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                _dims[k] = d;
            }
            _ring = UIKit.MakeImage(_root, Sprites.OutlineThick, Theme.GoldLight, "Ring");
            _ring.type = Image.Type.Sliced;
            _ring.pixelsPerUnitMultiplier = Sprites.RoundedRadius / 30f;
            _ring.raycastTarget = false;
            _ring.rectTransform.anchorMin = _ring.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);

            // Sürükleme yolu (noktalar)
            for (int k = 0; k < 9; k++)
            {
                var dot = UIKit.MakeCircle(_root, Theme.GoldLight, "Dot");
                dot.raycastTarget = false;
                dot.rectTransform.anchorMin = dot.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                dot.rectTransform.sizeDelta = new Vector2(24f, 24f);
                _dots.Add(dot);
            }

            // Dokunma halkası ve el
            _rippleImage = UIKit.MakeImage(_root, Sprites.Ring, Theme.GoldLight, "Ripple");
            _rippleImage.raycastTarget = false;
            _ripple = _rippleImage.rectTransform;
            _ripple.anchorMin = _ripple.anchorMax = new Vector2(0.5f, 0.5f);
            _ripple.sizeDelta = new Vector2(130f, 130f);

            _handImage = UIKit.MakeArt(_root, "UI/hand", "Hand");
            _handImage.raycastTarget = false;
            _hand = _handImage.rectTransform;
            _hand.anchorMin = _hand.anchorMax = new Vector2(0.5f, 0.5f);
            _hand.pivot = HandPivot;
            _hand.sizeDelta = new Vector2(HandSize, HandSize);

            // Konuşma balonu: rozet (İZLE / SIRA SENDE) + kısa yazı + Geç
            var bubble = UIKit.MakePanel(_root, new Color(0.075f, 0.055f, 0.04f, 0.96f), 34f, "Bubble");
            bubble.raycastTarget = false;
            _bubble = bubble.rectTransform;
            _bubble.anchorMin = _bubble.anchorMax = new Vector2(0.5f, 1f);
            _bubble.pivot = new Vector2(0.5f, 1f);
            _bubble.sizeDelta = new Vector2(1000f, 178f);
            var border = UIKit.MakeOutline(bubble.transform, Theme.Brass, 34f);
            border.raycastTarget = false;

            _badge = UIKit.MakePanel(bubble.transform, WatchColor, 24f, "Badge");
            _badge.raycastTarget = false;
            UIKit.PlaceTL(_badge.rectTransform, 26f, 20f, 250f, 50f);
            _badgeText = UIKit.MakeBold(_badge.transform, "İZLE", 28, Theme.Text, TextAnchor.MiddleCenter);
            _badgeText.raycastTarget = false;
            UIKit.Stretch(_badgeText.rectTransform);

            _caption = UIKit.MakeLabel(bubble.transform, "", 34, Theme.TextWarm, TextAnchor.UpperLeft, FontStyle.Bold);
            _caption.raycastTarget = false;
            _caption.horizontalOverflow = HorizontalWrapMode.Wrap;
            _caption.verticalOverflow = VerticalWrapMode.Truncate;
            _caption.lineSpacing = 0.95f;
            UIKit.PlaceTL(_caption.rectTransform, 30f, 80f, 940f, 92f);

            var skip = UIKit.MakePanel(bubble.transform, new Color(1f, 1f, 1f, 0.1f), 24f, "Skip");
            UIKit.PlaceTL(skip.rectTransform, 1000f - 26f - 190f, 20f, 190f, 50f);
            var skipText = UIKit.MakeBold(skip.transform, "Geç  ›", 26, Theme.TextSoft, TextAnchor.MiddleCenter);
            skipText.raycastTarget = false;
            UIKit.Stretch(skipText.rectTransform);
            UIKit.AddButton(skip, SkipPressed);
            _skip = skip.gameObject;

            HideAll();
        }

        private void HideAll()
        {
            _blocker.SetActive(false);
            foreach (var d in _dims) d.gameObject.SetActive(false);
            _ring.gameObject.SetActive(false);
            foreach (var d in _dots) d.gameObject.SetActive(false);
            _hand.gameObject.SetActive(false);
            _ripple.gameObject.SetActive(false);
            _bubble.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (_i == this) _i = null;
        }

        // ------------------------------------------------------------------
        //  Akış

        private void Begin(string id, ITutorialGuide guide, UnityEngine.Object owner, float delay, bool bravo)
        {
            if (_ghostDown) GhostUp(false);
            _queue.RemoveAll(q => q.Key == id);
            _bravo = bravo;
            _id = id;
            _guide = guide;
            _owner = owner;
            _owned = owner != null;
            _phase = Phase.Delay;
            _t = 0f;
            _delay = delay;
            _move = null;
            _learned.Clear();
            _demoed.Clear();
            _hits.Clear();
            _learnedAny = false;
            _fingerDown = false;
            _root.SetAsLastSibling();
            HideAll();
        }

        private void SkipPressed()
        {
            Sfx.Play(Sfx.Kind.Click, 0.6f);
            Stop(true);
        }

        private void Stop(bool markSeen)
        {
            if (_ghostDown) GhostUp(false);
            if (markSeen && !string.IsNullOrEmpty(_id)) MarkSeen(_id);
            _guide = null;
            _owner = null;
            _owned = false;
            _move = null;
            _id = null;
            _phase = Phase.Off;
            HideAll();
            // Sırada bekleyen ekran öğreticisi varsa başlat: önce ilk hedefi şu an ekranda olanı
            _queue.RemoveAll(q => IsSeen(q.Key));
            if (_queue.Count == 0 || !Enabled) return;
            int pick = 0;
            for (int k = 0; k < _queue.Count; k++)
                if (Find(_queue[k].Value[0].Target) != null)
                {
                    pick = k;
                    break;
                }
            var next = _queue[pick];
            _queue.RemoveAt(pick);
            Begin(next.Key, new StepGuide(next.Value), null, 0.35f, next.Value.Length > 1);
        }

        private void Update()
        {
            if (_guide == null) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            if (_owned && _owner == null)
            {
                // Mini oyun kapandı: oyuncu en az bir adımı yaptıysa öğretici görülmüş sayılır
                Stop(_learnedAny);
                return;
            }
            TickRipple(dt);
            switch (_phase)
            {
                case Phase.Delay:
                    _t += dt;
                    if (_t >= _delay) _phase = Phase.Idle;
                    break;
                case Phase.Demo:
                    TickDemo(dt);
                    break;
                case Phase.Idle:
                case Phase.Player:
                    Pick();
                    if (_phase == Phase.Player) TickPlayer(dt);
                    break;
                case Phase.Bravo:
                    _t += dt;
                    if (_t > 1.5f) Stop(false);
                    break;
            }
        }

        /// <summary>Rehbere sıradaki hamleyi sorar.</summary>
        private void Pick()
        {
            TutorialMove m;
            try
            {
                m = _guide.Next(this);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[Öğretici] " + _id + ": " + ex.Message);
                Stop(true);
                return;
            }
            if (_guide == null) return;
            if (m == null)
            {
                StartBravo();
                return;
            }
            if (ReferenceEquals(m, TutorialMove.Abort))
            {
                Stop(false);
                return;
            }
            if (ReferenceEquals(m, TutorialMove.Wait) || m.Space == null)
            {
                if (_move != null && _phase == Phase.Player && _pressedThisTurn) Learn(_move.Key);
                _move = null;
                _phase = Phase.Idle;
                HideAll();
                return;
            }
            if (_move != null && m.Key == _move.Key)
            {
                _move = m; // aynı adım: hedefin yeni yeri
                if (m.Caption != null && _caption.text != m.Caption) _caption.text = m.Caption;
                return;
            }
            // Yeni adım. Oyuncu bir önceki adımda dokunduysa ve oyun ilerlediyse o adımı öğrendi.
            if (_move != null && _phase == Phase.Player && _pressedThisTurn) Learn(_move.Key);
            _move = m;
            if (m.NoDemo || _demoed.Contains(m.Key)) StartPlayer();
            else StartDemo();
        }

        private void Learn(string key)
        {
            _learned.Add(key);
            _learnedAny = true;
        }

        private void StartDemo()
        {
            _phase = Phase.Demo;
            _demoed.Add(_move.Key);
            _stage = 0;
            _st = 0f;
            HideAll();
            _blocker.SetActive(true);
            ShowBubble(_move.Caption, false);
            Sfx.Play(Sfx.Kind.Whoosh, 0.35f, 1.3f);
        }

        private void StartPlayer()
        {
            _phase = Phase.Player;
            _reps = 0;
            _pressedThisTurn = false;
            _stage = 0;
            _st = 0f;
            HideAll();
            ShowBubble(_move.Caption, true);
            _move.Begin?.Invoke();
        }

        private void StartBravo()
        {
            if (_ghostDown) GhostUp(false);
            if (!_bravo)
            {
                Stop(true); // tek adımlık ekran öğreticisi: "Harika!" demeden bitir
                return;
            }
            if (!string.IsNullOrEmpty(_id)) MarkSeen(_id);
            _phase = Phase.Bravo;
            _t = 0f;
            _move = null;
            HideAll();
            _bubble.gameObject.SetActive(true);
            _skip.SetActive(false);
            _badge.color = Theme.Positive;
            _badgeText.text = "HARİKA!";
            _caption.text = "Tamamdır, artık sen devam et.";
            PlaceBubble(false);
            Sfx.Play(Sfx.Kind.Star, 0.6f, 1.1f);
        }

        private void TickDemo(float dt)
        {
            if (_move == null || _move.Space == null)
            {
                if (_ghostDown) GhostUp(false);
                _phase = Phase.Idle;
                HideAll();
                return;
            }
            UpdateSpotlight();
            if (Animate(dt, true, 1f))
            {
                // Gösterdi; şimdi sıra oyuncuda. Gösterim oyunu ilerlettiyse (alet seçildi, pasta sürüldü)
                // rehber zaten bir sonraki adımı söyler.
                _move = null;
                _phase = Phase.Idle;
                Pick();
            }
        }

        private void TickPlayer(float dt)
        {
            if (_move == null) return;
            bool done = _move.Done != null ? SafeDone(_move.Done) : (_move.Reps > 0 && _reps >= _move.Reps);
            if (done)
            {
                Learn(_move.Key);
                _move = null;
                _phase = Phase.Idle;
                HideAll();
                return;
            }
            UpdateSpotlight();
            if (_fingerDown)
            {
                // Oyuncu dokunurken el çekilir, yol işareti kalır
                _hand.gameObject.SetActive(false);
                _stage = 0;
                _st = -0.35f;
                return;
            }
            if (Animate(dt, false, 0.62f))
            {
                _stage = 0;
                _st = -0.6f; // iki gösterim arasında kısa ara
            }
        }

        private static bool SafeDone(Func<bool> f)
        {
            try
            {
                return f();
            }
            catch
            {
                return true;
            }
        }

        // ------------------------------------------------------------------
        //  El animasyonu

        private Vector2 ToScreen(Vector2 local)
        {
            return RectTransformUtility.WorldToScreenPoint(null, _move.Space.TransformPoint(local));
        }

        private Vector2 Root(Vector2 screen)
        {
            Vector2 p;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, screen, null, out p);
            return p;
        }

        private float MoveTime
        {
            get
            {
                switch (_move.Gesture)
                {
                    case TutGesture.Tap: return 0f;
                    case TutGesture.Swipe: return Mathf.Max(0.18f, _move.Duration);
                    default: return Mathf.Max(0.3f, _move.Duration);
                }
            }
        }

        /// <summary>Hareketin u (0..1) anındaki yeri (Space'in yerel koordinatı).</summary>
        private Vector2 PathAt(float u)
        {
            var m = _move;
            switch (m.Gesture)
            {
                case TutGesture.Scrub:
                {
                    // ileri geri: her gidiş-dönüş ~0.5 sn
                    float cycles = Mathf.Max(1f, Mathf.Round(MoveTime / 0.5f));
                    float k = 0.5f - 0.5f * Mathf.Cos(u * cycles * 2f * Mathf.PI);
                    return Vector2.Lerp(m.From, m.To, k);
                }
                case TutGesture.Swipe:
                    return Vector2.Lerp(m.From, m.To, 1f - (1f - u) * (1f - u));
                case TutGesture.Drag:
                    return Vector2.Lerp(m.From, m.To, u * u * (3f - 2f * u));
                default:
                    return m.From;
            }
        }

        /// <summary>El bir tur gösterir; tur bittiğinde true döner. real: oyuna gerçek dokunma gönder.</summary>
        private bool Animate(float dt, bool real, float alpha)
        {
            const float approach = 0.45f, press = 0.14f, release = 0.16f, hold = 0.45f;
            real &= _move.Real;
            _st += dt;
            var start = _move.From;
            Vector2 local = start;
            float scale = 1f, a = alpha;

            switch (_stage)
            {
                case 0: // gel
                {
                    if (_st < 0f)
                    {
                        _hand.gameObject.SetActive(false);
                        ShowDots(alpha * 0.6f);
                        return false;
                    }
                    float u = Mathf.Clamp01(_st / approach);
                    float e = 1f - (1f - u) * (1f - u);
                    var pos = Vector2.Lerp(Root(ToScreen(start)) + new Vector2(110f, -150f), Root(ToScreen(start)), e);
                    PlaceHand(pos, 1.08f - 0.08f * e, alpha * e);
                    ShowDots(alpha * 0.6f);
                    if (u >= 1f) Next(1);
                    return false;
                }
                case 1: // zamanlı dokunuş: doğru anı bekle
                    PlaceHand(Root(ToScreen(start)), 1f, alpha);
                    ShowDots(alpha * 0.6f);
                    if (_move.When == null || SafeWhen() || _st > 6f)
                    {
                        Next(2);
                        if (real) GhostDown(ToScreen(start));
                        Ripple(Root(ToScreen(start)));
                        if (real || _phase == Phase.Demo) Sfx.Play(Sfx.Kind.Tick, 0.5f, 1.4f);
                    }
                    return false;
                case 2: // bas
                    scale = Mathf.Lerp(1f, 0.86f, Mathf.Clamp01(_st / press));
                    PlaceHand(Root(ToScreen(start)), scale, a);
                    ShowDots(alpha * 0.6f);
                    if (_st >= press) Next(MoveTime > 0f ? 3 : 4);
                    return false;
                case 3: // sürükle / sürt / kaydır
                {
                    float u = Mathf.Clamp01(_st / MoveTime);
                    local = PathAt(u);
                    var sp = ToScreen(local);
                    if (real) GhostMove(sp);
                    PlaceHand(Root(sp), 0.86f, a);
                    ShowDots(alpha * 0.6f);
                    if (u >= 1f)
                    {
                        Next(4);
                        if (real) GhostUp(false);
                    }
                    return false;
                }
                case 4: // bırak
                {
                    var end = MoveTime > 0f ? PathAt(1f) : start;
                    if (_st <= dt && real && _ghostDown) GhostUp(_move.Gesture == TutGesture.Tap);
                    scale = Mathf.Lerp(0.86f, 1f, Mathf.Clamp01(_st / release));
                    PlaceHand(Root(ToScreen(end)), scale, a);
                    ShowDots(alpha * 0.6f);
                    if (_st >= release) Next(5);
                    return false;
                }
                default: // dur ve kaybol
                {
                    var end = MoveTime > 0f ? PathAt(1f) : start;
                    float u = Mathf.Clamp01(_st / hold);
                    PlaceHand(Root(ToScreen(end)) + new Vector2(0f, -30f * u), 1f, a * (1f - u * u));
                    ShowDots(alpha * 0.6f * (1f - u));
                    return u >= 1f;
                }
            }
        }

        private bool SafeWhen()
        {
            try
            {
                return _move.When();
            }
            catch
            {
                return true;
            }
        }

        private void Next(int stage)
        {
            _stage = stage;
            _st = 0f;
        }

        private void PlaceHand(Vector2 pos, float scale, float alpha)
        {
            _hand.gameObject.SetActive(alpha > 0.01f);
            _hand.anchoredPosition = pos;
            _hand.localScale = Vector3.one * scale;
            _hand.localRotation = Quaternion.Euler(0f, 0f, 12f);
            _handImage.color = new Color(1f, 1f, 1f, alpha);
            _hand.SetAsLastSibling();
            _bubble.SetAsLastSibling();
        }

        /// <summary>Sürükleme hamlelerinde başlangıçtan bitişe noktalı yol.</summary>
        private void ShowDots(float alpha)
        {
            bool show = _move != null && (_move.Gesture == TutGesture.Drag || _move.Gesture == TutGesture.Swipe) &&
                        (_move.To - _move.From).sqrMagnitude > 900f;
            if (!show)
            {
                foreach (var d in _dots) d.gameObject.SetActive(false);
                return;
            }
            var a = Root(ToScreen(_move.From));
            var b = Root(ToScreen(_move.To));
            float flow = Mathf.Repeat(Time.unscaledTime * 1.2f, 1f);
            for (int k = 0; k < _dots.Count; k++)
            {
                float u = (k + flow) / _dots.Count;
                var d = _dots[k];
                d.gameObject.SetActive(true);
                d.rectTransform.anchoredPosition = Vector2.Lerp(a, b, u);
                float size = Mathf.Lerp(16f, 30f, u);
                d.rectTransform.sizeDelta = new Vector2(size, size);
                d.color = Theme.WithAlpha(Theme.GoldLight, alpha * Mathf.Sin(u * Mathf.PI));
            }
        }

        private void Ripple(Vector2 pos)
        {
            _rippleT = 0f;
            _ripple.anchoredPosition = pos;
            _ripple.gameObject.SetActive(true);
        }

        private void TickRipple(float dt)
        {
            if (_rippleT > 1f) return;
            _rippleT += dt / 0.5f;
            float u = Mathf.Clamp01(_rippleT);
            _ripple.localScale = Vector3.one * Mathf.Lerp(0.4f, 1.5f, u);
            _rippleImage.color = Theme.WithAlpha(Theme.GoldLight, 0.9f * (1f - u));
            if (u >= 1f) _ripple.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------
        //  Balon ve spot ışığı

        private void ShowBubble(string caption, bool player)
        {
            _bubble.gameObject.SetActive(!string.IsNullOrEmpty(caption));
            _skip.SetActive(true);
            _badge.color = player ? Theme.Gold : WatchColor;
            _badgeText.color = player ? Theme.OnGold : Theme.Text;
            _badgeText.text = player ? "SIRA SENDE" : "İZLE";
            _caption.text = caption ?? "";
            bool bottom = false;
            if (_move != null && _move.Spotlight && _move.Space != null)
            {
                // Hedef ekranın üst yarısındaysa balon alta
                var p = Root(ToScreen(_move.From));
                bottom = p.y > _root.rect.height * 0.05f;
            }
            PlaceBubble(bottom);
        }

        private void PlaceBubble(bool bottom)
        {
            float scale = _canvas != null ? Mathf.Max(0.01f, _canvas.scaleFactor) : 1f;
            var safe = UnityEngine.Screen.safeArea;
            float top = (UnityEngine.Screen.height - safe.yMax) / scale;
            float low = safe.yMin / scale;
            if (bottom)
            {
                _bubble.anchorMin = _bubble.anchorMax = new Vector2(0.5f, 0f);
                _bubble.pivot = new Vector2(0.5f, 0f);
                _bubble.anchoredPosition = new Vector2(0f, low + GameUI.TabBarHeight + 40f);
            }
            else
            {
                _bubble.anchorMin = _bubble.anchorMax = new Vector2(0.5f, 1f);
                _bubble.pivot = new Vector2(0.5f, 1f);
                _bubble.anchoredPosition = new Vector2(0f, -(top + 96f));
            }
            _bubble.SetAsLastSibling();
        }

        private void UpdateSpotlight()
        {
            bool on = _move != null && _move.Spotlight && _move.Space != null;
            foreach (var d in _dims) d.gameObject.SetActive(on);
            _ring.gameObject.SetActive(on);
            if (!on) return;

            var corners = new Vector3[4];
            _move.Space.GetWorldCorners(corners);
            var a = Root(RectTransformUtility.WorldToScreenPoint(null, corners[0]));
            var b = Root(RectTransformUtility.WorldToScreenPoint(null, corners[2]));
            const float pad = 18f;
            var hole = Rect.MinMaxRect(Mathf.Min(a.x, b.x) - pad, Mathf.Min(a.y, b.y) - pad,
                Mathf.Max(a.x, b.x) + pad, Mathf.Max(a.y, b.y) + pad);
            var r = _root.rect;
            hole.xMin = Mathf.Max(hole.xMin, r.xMin);
            hole.xMax = Mathf.Min(hole.xMax, r.xMax);
            hole.yMin = Mathf.Max(hole.yMin, r.yMin);
            hole.yMax = Mathf.Min(hole.yMax, r.yMax);

            SetDim(_dims[0], new Vector2(r.xMin, r.yMin), new Vector2(hole.xMin, r.yMax));       // sol
            SetDim(_dims[1], new Vector2(hole.xMax, r.yMin), new Vector2(r.xMax, r.yMax));       // sağ
            SetDim(_dims[2], new Vector2(hole.xMin, r.yMin), new Vector2(hole.xMax, hole.yMin)); // alt
            SetDim(_dims[3], new Vector2(hole.xMin, hole.yMax), new Vector2(hole.xMax, r.yMax)); // üst

            float grow = 6f + 6f * Mathf.Sin(Time.unscaledTime * 5f);
            _ring.rectTransform.offsetMin = hole.min - Vector2.one * grow;
            _ring.rectTransform.offsetMax = hole.max + Vector2.one * grow;
            _ring.color = Theme.WithAlpha(Theme.GoldLight, 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 5f));
        }

        private static void SetDim(Image dim, Vector2 min, Vector2 max)
        {
            dim.rectTransform.offsetMin = min;
            dim.rectTransform.offsetMax = new Vector2(Mathf.Max(min.x, max.x), Mathf.Max(min.y, max.y));
        }

        // ------------------------------------------------------------------
        //  Hayalet parmak: oyuna gerçek dokunma olayları gönderir

        private void GhostDown(Vector2 screen)
        {
            var es = EventSystem.current;
            if (es == null) return;
            _ghost = new PointerEventData(es)
            {
                pointerId = GhostId,
                position = screen,
                pressPosition = screen,
                button = PointerEventData.InputButton.Left,
                clickCount = 1,
                clickTime = Time.unscaledTime,
                eligibleForClick = true,
                useDragThreshold = false,
            };
            var hit = RaycastBelow(es, _ghost);
            _ghost.pointerCurrentRaycast = hit;
            _ghost.pointerPressRaycast = hit;
            var go = hit.gameObject;
            if (go == null) return;
            var press = ExecuteEvents.ExecuteHierarchy(go, _ghost, ExecuteEvents.pointerDownHandler);
            if (press == null) press = ExecuteEvents.GetEventHandler<IPointerClickHandler>(go);
            _ghost.pointerPress = press;
            _ghost.rawPointerPress = go;
            _ghost.pointerDrag = ExecuteEvents.GetEventHandler<IDragHandler>(go);
            if (_ghost.pointerDrag != null)
                ExecuteEvents.Execute(_ghost.pointerDrag, _ghost, ExecuteEvents.initializePotentialDrag);
            _ghostDown = true;
        }

        private void GhostMove(Vector2 screen)
        {
            if (!_ghostDown || _ghost == null) return;
            _ghost.delta = screen - _ghost.position;
            _ghost.position = screen;
            if (_ghost.pointerDrag == null || _ghost.delta.sqrMagnitude < 0.0001f) return;
            if (!_ghost.dragging)
            {
                ExecuteEvents.Execute(_ghost.pointerDrag, _ghost, ExecuteEvents.beginDragHandler);
                _ghost.dragging = true;
            }
            ExecuteEvents.Execute(_ghost.pointerDrag, _ghost, ExecuteEvents.dragHandler);
        }

        private void GhostUp(bool click)
        {
            if (!_ghostDown || _ghost == null) return;
            _ghostDown = false;
            if (_ghost.pointerPress != null)
                ExecuteEvents.Execute(_ghost.pointerPress, _ghost, ExecuteEvents.pointerUpHandler);
            if (click && !_ghost.dragging && _ghost.rawPointerPress != null)
            {
                var handler = ExecuteEvents.GetEventHandler<IPointerClickHandler>(_ghost.rawPointerPress);
                if (handler != null) ExecuteEvents.Execute(handler, _ghost, ExecuteEvents.pointerClickHandler);
            }
            if (_ghost.dragging && _ghost.pointerDrag != null)
                ExecuteEvents.Execute(_ghost.pointerDrag, _ghost, ExecuteEvents.endDragHandler);
            _ghost.dragging = false;
            _ghost.pointerPress = null;
            _ghost.pointerDrag = null;
        }

        private readonly List<RaycastResult> _hitsBuffer = new List<RaycastResult>();

        /// <summary>Öğreticinin kendi perdesini atlayarak parmağın altındaki ilk nesne.</summary>
        private RaycastResult RaycastBelow(EventSystem es, PointerEventData e)
        {
            _hitsBuffer.Clear();
            es.RaycastAll(e, _hitsBuffer);
            foreach (var r in _hitsBuffer)
            {
                if (r.gameObject == null) continue;
                if (r.gameObject.transform.IsChildOf(_root)) continue;
                return r;
            }
            return new RaycastResult();
        }

        // ------------------------------------------------------------------
        //  Ekran öğreticisi: işaretli hedeflere sırayla

        private sealed class StepGuide : ITutorialGuide
        {
            private readonly TutorialStep[] _steps;
            private readonly TutorialMove[] _moves;
            private int _index;
            private float _since = -1f;
            private float _missing;

            public StepGuide(TutorialStep[] steps)
            {
                _steps = steps;
                _moves = new TutorialMove[steps.Length];
            }

            public TutorialMove Next(Tutorial t)
            {
                while (_index < _steps.Length)
                {
                    var s = _steps[_index];
                    if (_since < 0f) _since = Time.unscaledTime;
                    bool done = t.HitAfter(s.Target, _since) || (s.Or != null && t.HitAfter(s.Or, _since));
                    if (!done && s.Done != null)
                    {
                        try
                        {
                            done = s.Done();
                        }
                        catch
                        {
                            done = true;
                        }
                    }
                    if (done)
                    {
                        Advance();
                        continue;
                    }
                    var rt = Find(s.Target);
                    if (rt == null)
                    {
                        _missing += Time.unscaledDeltaTime;
                        if (_missing > (s.Optional ? 1.2f : 8f))
                        {
                            if (!s.Optional) return TutorialMove.Abort;
                            Advance();
                            continue;
                        }
                        return TutorialMove.Wait;
                    }
                    _missing = 0f;
                    var m = _moves[_index];
                    if (m == null)
                    {
                        m = s.Gesture == TutGesture.Tap
                            ? TutorialMove.Tap("step" + _index, s.Caption)
                            : TutorialMove.Drag("step" + _index, s.Caption, 0.9f);
                        m.Spotlight = true;
                        m.Reps = 0;
                        _moves[_index] = m;
                    }
                    var c = rt.rect.center;
                    m.At(rt, c, c + s.DragBy);
                    return m;
                }
                return null;
            }

            /// <summary>Bu dokunuş son adımı bitirir mi?</summary>
            public bool IsLast(string id)
            {
                if (_index != _steps.Length - 1) return false;
                var s = _steps[_index];
                return s.Target == id || s.Or == id;
            }

            private void Advance()
            {
                _index++;
                _since = -1f;
                _missing = 0f;
            }
        }
    }
}
