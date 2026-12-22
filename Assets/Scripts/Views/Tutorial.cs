using System;
using System.Collections.Generic;
using SaatOyunu.Core;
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
    /// Aynı Key ile dönen hamle aynı adımdır: oyuncu yapana kadar yarı saydam el hareketi tekrarlar.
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

        /// <summary>Hedefin etrafında parlayan çerçeve (düğmeler).</summary>
        public bool Ring;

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
            return new TutorialMove(key, caption) { Gesture = TutGesture.Drag, Duration = duration, Reps = 1 };
        }

        public static TutorialMove Scrub(string key, string caption, float duration = 1.6f)
        {
            return new TutorialMove(key, caption) { Gesture = TutGesture.Scrub, Duration = duration, Reps = 1 };
        }

        public static TutorialMove Swipe(string key, string caption)
        {
            return new TutorialMove(key, caption) { Gesture = TutGesture.Swipe, Duration = 0.26f, Reps = 1 };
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

    /// <summary>Yalnızca filmi gösterir; elin göstereceği bir şey yok (oyunun kendi ipucu var).</summary>
    public sealed class FilmOnly : ITutorialGuide
    {
        public TutorialMove Next(Tutorial tutorial) => null;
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
    /// Göstererek öğreten öğretici. Oyuncu bir şeyi ilk kez yaparken:
    ///   1) Varsa birkaç saniyelik çizgi film çıkar (ClipCard): ne yapılacağı birkaç kelimeyle, tek düğme.
    ///   2) Oyunda yarı saydam bir el hareketi tekrar tekrar gösterir, yanında kısacık bir yazı durur. Hiçbir dokunuş
    ///      engellenmez; oyuncu yapınca el kaybolur. Mini oyunların süresi bu sırada işlemez (HoldsClock).
    /// Her öğretici bir kez gösterilir (cihazda saklanır); Ayarlar'dan kapatılabilir ya da baştan gösterilebilir.
    /// Öğretici yokken el, ilk günler rehberinin yolunu da gösterir (SetLead).
    /// </summary>
    public sealed class Tutorial : MonoBehaviour
    {
        private const string SeenKey = "tut_seen2"; // eski öğreticiyi görmüş olanlar da yeni filmleri bir kez görsün
        private const string EnabledKey = "tut_on";
        private const float HandSize = 190f;
        private static readonly Vector2 HandPivot = new Vector2(0.406f, 0.94f);
        private const float PillHeight = 84f;

        private enum Phase { Off, Delay, Card, Idle, Player }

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
        private Image _ring;
        private RectTransform _hand;
        private Image _handImage;
        private RectTransform _ripple;
        private Image _rippleImage;
        private float _rippleT = 9f;
        private readonly List<Image> _dots = new List<Image>();
        private RectTransform _pill;
        private Text _caption;
        private ClipCard _card;

        private Transform _overlay;   // pencereler ve mini oyunlar (hedefin önünü kapatıyorlar mı?)

        // Sırada bekleyen ekran öğreticileri (biri bitince sıradaki başlar)
        private readonly List<KeyValuePair<string, TutorialStep[]>> _queue = new List<KeyValuePair<string, TutorialStep[]>>();
        private bool _cheer; // bitince küçük bir ses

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

        // İlk günler rehberinin yolu: hedefe en yakın, ekranda olan işaret
        private string[] _lead;
        private Func<string, bool> _leadSkip;
        private float _leadScan;
        private string _leadTag;
        private readonly HashSet<string> _revealed = new HashSet<string>();
        private ScrollRect _scroll;
        private float _scrollTo;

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
        public static bool Wants(string id) => _i != null && Enabled && !IsSeen(id) && _i._guide == null;

        /// <summary>
        /// Mini oyun öğreticisi çalışıyor: oyunun süresi işlemesin (oyuncu acele etmeden izleyip denesin).
        /// </summary>
        public static bool HoldsClock => _i != null && _i._guide != null && _i._owned &&
                                         (_i._phase == Phase.Delay || _i._phase == Phase.Card || _i._phase == Phase.Player);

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
            if (_i._guide != null)
            {
                if (_i._id == id || _i._owned || _i._phase == Phase.Card) return false;
                // Mini oyun, ekran öğreticisinin önüne geçer; o sonra yeniden sunulur
                _i._guide = null;
                _i._id = null;
            }
            _i.Begin(id, guide, owner, delay, !(guide is FilmOnly));
            return true;
        }

        /// <summary>Ekran öğreticisi: işaretli butonlara sırayla dokundurur. Ekran her çizildiğinde çağrılabilir.</summary>
        public static void Offer(string id, params TutorialStep[] steps)
        {
            if (_i == null || !Enabled || IsSeen(id) || steps == null || (steps.Length == 0 && ClipFor(id) == null)) return;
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
            if (_i == null || _i._guide == null) return;
            _i._hits[id] = Time.unscaledTime;
            // Son adımın düğmesi basıldı: hemen görülmüş say (düğme bir mini oyun açıp bu öğreticiyi kesebilir)
            var steps = _i._guide as StepGuide;
            if (steps != null && steps.IsLast(id) && !string.IsNullOrEmpty(_i._id)) MarkSeen(_i._id);
        }

        /// <summary>İşaretli hedef ekranda, kullanılabilir ve önü açıksa (üstünde pencere yoksa) döner.</summary>
        public static RectTransform Find(string id, bool reveal = false)
        {
            Entry e;
            if (!Tags.TryGetValue(id, out e) || e.Rect == null || !e.Rect.gameObject.activeInHierarchy) return null;
            if (e.Control != null && !e.Control.IsInteractable()) return null;
            Vector3 c = e.Rect.TransformPoint(e.Rect.rect.center);
            // Listenin görünmeyen yerindeyse (istenirse) bir kez oraya kaydır
            var scroll = e.Rect.GetComponentInParent<ScrollRect>();
            if (scroll != null && scroll.viewport != null && !scroll.viewport.rect.Contains(scroll.viewport.InverseTransformPoint(c)))
            {
                if (reveal && _i != null && _i._revealed.Add(id)) _i.ScrollTo(scroll, c);
                return null;
            }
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
            if (_i == null || e == null) return;
            _i._fingerDown = true;
            _i._path = 0f;
            if (_i._phase == Phase.Player) _i._pressedThisTurn = true;
        }

        public static void Drag(PointerEventData e)
        {
            if (_i == null || e == null) return;
            float scale = _i._canvas != null ? Mathf.Max(0.01f, _i._canvas.scaleFactor) : 1f;
            _i._path += e.delta.magnitude / scale;
        }

        public static void Release(PointerEventData e)
        {
            if (_i == null || e == null) return;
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
            // Hedef düğmenin etrafında parlayan çerçeve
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

            // Kısa yazı (hap): hedefin yanında; sağdaki çarpı ipucunu kapatır
            var pill = UIKit.MakePanel(_root, new Color(0.075f, 0.055f, 0.04f, 0.94f), PillHeight * 0.5f, "Pill");
            pill.raycastTarget = false;
            _pill = pill.rectTransform;
            _pill.anchorMin = _pill.anchorMax = _pill.pivot = new Vector2(0.5f, 0.5f);
            UIKit.MakeOutline(pill.transform, Theme.Brass, PillHeight * 0.5f).raycastTarget = false;
            _caption = UIKit.MakeBold(pill.transform, "", 38, Theme.TextWarm, TextAnchor.MiddleLeft);
            _caption.raycastTarget = false;
            _caption.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIKit.Stretch(_caption.rectTransform, 36f, 80f, 0f, 0f);
            var skip = UIKit.MakeCircle(pill.transform, new Color(1f, 1f, 1f, 0.12f), "Skip");
            skip.rectTransform.anchorMin = skip.rectTransform.anchorMax = skip.rectTransform.pivot = new Vector2(1f, 0.5f);
            skip.rectTransform.anchoredPosition = new Vector2(-12f, 0f);
            skip.rectTransform.sizeDelta = new Vector2(60f, 60f);
            var x = UIKit.MakeIcon(skip.transform, "x", 30f, Theme.TextMuted);
            UIKit.Place(x.rectTransform, 30f, 30f);
            UIKit.AddButton(skip, SkipPressed);

            HideAll();
        }

        private void HideAll()
        {
            _ring.gameObject.SetActive(false);
            foreach (var d in _dots) d.gameObject.SetActive(false);
            _hand.gameObject.SetActive(false);
            _ripple.gameObject.SetActive(false);
            _pill.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (_i == this) _i = null;
        }

        // ------------------------------------------------------------------
        //  Akış

        private void Begin(string id, ITutorialGuide guide, UnityEngine.Object owner, float delay, bool cheer)
        {
            _queue.RemoveAll(q => q.Key == id);
            _cheer = cheer;
            _id = id;
            _guide = guide;
            _owner = owner;
            _owned = owner != null;
            _phase = Phase.Delay;
            _t = 0f;
            _delay = delay;
            _move = null;
            _learned.Clear();
            _hits.Clear();
            _revealed.Clear();
            _leadTag = null;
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
            if (_card != null) Destroy(_card.gameObject);
            _card = null;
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
                if (_queue[k].Value.Length > 0 && Find(_queue[k].Value[0].Target) != null)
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
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            TickScroll(dt);
            if (_guide == null)
            {
                TickRipple(dt);
                TickLead(dt);
                return;
            }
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
                    if (_t >= _delay) StartCard();
                    break;
                case Phase.Idle:
                case Phase.Player:
                    Pick();
                    if (_phase == Phase.Player) TickPlayer(dt);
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
                if (_cheer) Sfx.Play(Sfx.Kind.Star, 0.6f, 1.1f);
                Stop(true);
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
                if (m.Caption != null && _caption.text != m.Caption) ShowPill(m.Caption);
                return;
            }
            // Yeni adım. Oyuncu bir önceki adımda dokunduysa ve oyun ilerlediyse o adımı öğrendi.
            if (_move != null && _phase == Phase.Player && _pressedThisTurn) Learn(_move.Key);
            _move = m;
            StartPlayer();
        }

        private void Learn(string key)
        {
            _learned.Add(key);
            _learnedAny = true;
        }

        /// <summary>Bu öğreticinin filmi (yoksa null).</summary>
        private static Clip ClipFor(string id) => id == "auction_join" ? Clips.Get("auction") : id == "auction" ? null : Clips.Get(id);

        /// <summary>Önce kısa film; daha önce izlendiyse ya da yoksa doğrudan ipucu.</summary>
        private void StartCard()
        {
            string id = _id;
            var clip = ClipFor(id);
            if (clip == null || IsSeen("film_" + id))
            {
                _phase = Phase.Idle;
                return;
            }
            // Üstte başka pencere varken film açma (mini oyunun kendi filmi hariç)
            if (!_owned && OverlayBusy) return;
            // Sırada beklemiş öğretici: hedefi artık ekranda değilse film boşuna çıkmasın
            var steps = _guide as StepGuide;
            if (steps != null && steps.First != null && Find(steps.First, true) == null)
            {
                if (_t > _delay + 6f) Stop(false);
                return;
            }
            _phase = Phase.Card;
            _card = ClipCard.Open(_root, clip, _owned ? "HADİ BAŞLA" : "ANLADIM", () =>
            {
                _card = null;
                MarkSeen("film_" + id);
                if (_id == id) _phase = Phase.Idle;
            });
        }

        /// <summary>Filmi yeniden izletir (Ayarlar > Nasıl oynanır).</summary>
        public static void Replay(string id)
        {
            var clip = Clips.Get(id);
            if (_i != null && clip != null && _i._guide == null) ClipCard.Open(_i._root, clip, "ANLADIM", null);
        }

        private bool OverlayBusy
        {
            get
            {
                if (_overlay == null) return false;
                for (int k = 0; k < _overlay.childCount; k++)
                {
                    var c = _overlay.GetChild(k);
                    if (c.gameObject.activeSelf && c.GetComponent<Toast>() == null) return true;
                }
                return false;
            }
        }

        private void StartPlayer()
        {
            _phase = Phase.Player;
            _reps = 0;
            _pressedThisTurn = false;
            _stage = 0;
            _st = 0f;
            HideAll();
            ShowPill(_move.Caption);
            _move.Begin?.Invoke();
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
            UpdateRing();
            if (_fingerDown)
            {
                // Oyuncu dokunurken el çekilir, yol işareti kalır
                _hand.gameObject.SetActive(false);
                _stage = 0;
                _st = -0.35f;
                return;
            }
            if (Animate(dt, 0.8f))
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

        /// <summary>El bir tur gösterir; tur bittiğinde true döner.</summary>
        private bool Animate(float dt, float alpha)
        {
            const float approach = 0.45f, press = 0.14f, release = 0.16f, hold = 0.45f;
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
                    var pos = Vector2.Lerp(Root(ToScreen(start)) + new Vector2(110f, FromAbove ? 150f : -150f), Root(ToScreen(start)), e);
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
                        Ripple(Root(ToScreen(start)));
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
                    PlaceHand(Root(sp), 0.86f, a);
                    ShowDots(alpha * 0.6f);
                    if (u >= 1f) Next(4);
                    return false;
                }
                case 4: // bırak
                {
                    var end = MoveTime > 0f ? PathAt(1f) : start;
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

        /// <summary>Hedef ekranın en altındaysa (sekmeler) el aşağıdan taşar: yukarıdan aşağı doğru gösterir.</summary>
        private bool FromAbove => _move != null && _move.Space != null &&
                                  Root(ToScreen(_move.From)).y < _root.rect.yMin + 210f;

        private void PlaceHand(Vector2 pos, float scale, float alpha)
        {
            _hand.gameObject.SetActive(alpha > 0.01f);
            _hand.anchoredPosition = pos;
            _hand.localScale = Vector3.one * scale;
            _hand.localRotation = Quaternion.Euler(0f, 0f, FromAbove ? 168f : 12f);
            _handImage.color = new Color(1f, 1f, 1f, alpha);
            _hand.SetAsLastSibling();
            _pill.SetAsLastSibling();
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
        //  Kısa yazı ve çerçeve

        private void ShowPill(string caption)
        {
            _pill.gameObject.SetActive(!string.IsNullOrEmpty(caption));
            if (string.IsNullOrEmpty(caption)) return;
            _caption.text = caption;
            float width = Mathf.Min(1040f, _caption.preferredWidth + 124f);
            _pill.sizeDelta = new Vector2(width, PillHeight);
            var r = _root.rect;
            if (_move == null || !_move.Ring || _move.Space == null)
            {
                // Mini oyun: üstte, ortada
                float scale = _canvas != null ? Mathf.Max(0.01f, _canvas.scaleFactor) : 1f;
                float top = (UnityEngine.Screen.height - UnityEngine.Screen.safeArea.yMax) / scale;
                _pill.anchoredPosition = new Vector2(0f, r.yMax - top - 150f);
            }
            else
            {
                // Düğme: üstünde; yer yoksa (ekranın tepesi) altında, elin sağından uzakta
                var box = Bounds(_move.Space);
                float y = box.yMax + PillHeight * 0.5f + 34f;
                if (y > r.yMax - 260f) y = box.yMin - PillHeight * 0.5f - 200f;
                float x = Mathf.Clamp(box.center.x, r.xMin + width * 0.5f + 20f, r.xMax - width * 0.5f - 20f);
                _pill.anchoredPosition = new Vector2(x, y);
            }
            _pill.SetAsLastSibling();
        }

        private readonly Vector3[] _corners = new Vector3[4];

        private Rect Bounds(RectTransform rt)
        {
            rt.GetWorldCorners(_corners);
            var a = Root(RectTransformUtility.WorldToScreenPoint(null, _corners[0]));
            var b = Root(RectTransformUtility.WorldToScreenPoint(null, _corners[2]));
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }

        private void UpdateRing()
        {
            bool on = _move != null && _move.Ring && _move.Space != null;
            _ring.gameObject.SetActive(on);
            if (!on) return;
            var hole = Bounds(_move.Space);
            float grow = 14f + 6f * Mathf.Sin(Time.unscaledTime * 5f);
            _ring.rectTransform.offsetMin = hole.min - Vector2.one * grow;
            _ring.rectTransform.offsetMax = hole.max + Vector2.one * grow;
            _ring.color = Theme.WithAlpha(Theme.GoldLight, 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 5f));
        }

        // ------------------------------------------------------------------
        //  İlk günler rehberi: el, göreve giden yolu gösterir

        /// <summary>
        /// El bu işaretlerden ekranda olan ilkini gösterir (path: hedefe en yakından en uzağa). skip: zaten orada
        /// olduğumuz sekme gibi atlanacak işaretler. null: göstermeyi bırak.
        /// </summary>
        public static void SetLead(string[] path, Func<string, bool> skip)
        {
            if (_i == null) return;
            if (path == null || !Enabled) path = null;
            if (ReferenceEquals(_i._lead, path)) return;
            _i._lead = path;
            _i._leadSkip = skip;
            _i._leadScan = 0f;
            _i._revealed.Clear();
            if (path == null && _i._guide == null) _i.EndLead();
        }

        private void EndLead()
        {
            _leadTag = null;
            _move = null;
            HideAll();
        }

        private void TickLead(float dt)
        {
            if (_lead == null) return;
            _leadScan -= dt;
            if (_leadScan <= 0f)
            {
                _leadScan = 0.2f;
                string tag = null;
                RectTransform rt = null;
                foreach (var id in _lead)
                {
                    if (_leadSkip != null && _leadSkip(id)) continue;
                    rt = Find(id, true);
                    if (rt == null) continue;
                    tag = id;
                    break;
                }
                if (tag == null)
                {
                    if (_leadTag != null) EndLead();
                    return;
                }
                if (tag != _leadTag)
                {
                    HideAll();
                    _leadTag = tag;
                    _move = TutorialMove.Tap(tag, null);
                    _move.Ring = true;
                    _stage = 0;
                    _st = -0.4f;
                }
                _move.At(rt, rt.rect.center);
            }
            if (_leadTag == null || _move == null || _move.Space == null) return;
            UpdateRing();
            if (Animate(dt, 0.9f))
            {
                _stage = 0;
                _st = -0.8f;
            }
        }

        private void ScrollTo(ScrollRect scroll, Vector3 world)
        {
            var view = scroll.viewport;
            var p = view.InverseTransformPoint(world);
            float max = Mathf.Max(0f, scroll.content.rect.height - view.rect.height);
            _scroll = scroll;
            _scrollTo = Mathf.Clamp(scroll.content.anchoredPosition.y + (view.rect.center.y - p.y), 0f, max);
        }

        private void TickScroll(float dt)
        {
            if (_scroll == null) return;
            var c = _scroll.content;
            float y = Mathf.Lerp(c.anchoredPosition.y, _scrollTo, 1f - Mathf.Exp(-10f * dt));
            bool there = Mathf.Abs(y - _scrollTo) < 2f;
            c.anchoredPosition = new Vector2(c.anchoredPosition.x, there ? _scrollTo : y);
            if (there) _scroll = null;
        }

        // ------------------------------------------------------------------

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
                    var rt = Find(s.Target, true);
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
                        m.Ring = true;
                        m.Reps = 0;
                        _moves[_index] = m;
                    }
                    var c = rt.rect.center;
                    m.At(rt, c, c + s.DragBy);
                    return m;
                }
                return null;
            }

            /// <summary>İlk adımın hedefi (yalnız filmden oluşan öğreticide null).</summary>
            public string First => _steps.Length > 0 ? _steps[0].Target : null;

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
