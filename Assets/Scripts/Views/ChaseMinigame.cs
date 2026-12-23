using System;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Kapkaç kovalamacası (Core/Mini/MiniChase): yankesici saati kapıp çatılardan kaçar, peşinden koşulur.
    /// Dokun: zıpla · aşağı kaydır: altından kay · yetişince dokun, yakala. Güvenlik varsa görevli koşar ve daha hızlıdır.
    /// Bütün ekranı kaplar; başlığı ve mesafe çubuğunu oyun kendisi çizer.
    /// </summary>
    public sealed class ChaseMinigame : MonoBehaviour, IPointerDownHandler, IInitializePotentialDragHandler, IDragHandler, IPointerUpHandler
    {
        private static ChaseMinigame _active;
        public static bool IsOpen => _active != null;

        private GameObject _root;
        private RectTransform _area;
        private MiniStage _stage;
        private MiniChase _play;
        private MinigameFx _fx;
        private Button _quit;
        private bool _finished;
        private bool _released;

        private Transform _layer;
        private WatchItem _watch;
        private bool _guard;
        private double _bonus;
        private Func<bool, ActionResult> _finish;
        private Action _closed;
        private bool _practice;

        /// <summary>
        /// Kovalamacayı açar. finish(yakaladı mı) sonucu oyuna işler; closed pencere kapanınca çağrılır.
        /// guard: güvenlik görevlisi koşar. practice: antrenman (bitince tekrar oynanabilir).
        /// </summary>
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

            var mg = bg.gameObject.AddComponent<ChaseMinigame>();
            _active = mg;
            mg._root = root.gameObject;
            mg._area = UIKit.MakeRect("Area", bg.transform);
            UIKit.StretchColumn(mg._area);
            mg._layer = layer;
            mg._watch = watch;
            mg._guard = guard;
            mg._bonus = speedBonus;
            mg._finish = finish;
            mg._closed = closed;
            mg._practice = practice;
            mg.Build();
        }

        private void Build()
        {
            var fitter = _layer.root.GetComponentInChildren<SafeAreaFitter>();
            float top = fitter != null ? fitter.TopInset : 0f, bottom = fitter != null ? fitter.BottomInset : 0f;
            _play = new MiniChase(_watch != null ? new MiniWatch(_watch.Model) : null, _guard, (float)_bonus, Environment.TickCount)
            {
                TopInset = top,
                BottomInset = bottom,
            };
            _stage = MiniStage.Create(_area, _play, 1080f, 1700f, 2700f);
            _fx = MinigameFx.Create(_area);
            _stage.Shaken = amount => _fx.Shake((RectTransform)_stage.transform, amount);
            _quit = UIKit.MakeButton(_area, _practice ? "KAPAT" : "PES ET", ButtonStyle.Dark, Quit, "x", 76f, 28);
            UIKit.PlaceBottom((RectTransform)_quit.transform, 0f, 30f + bottom, 280f, 76f);
            Tutorial.Run("chase", new FilmOnly(), this, 0.2f);
        }

        private void Update()
        {
            if (_finished) return;
            bool hold = Tutorial.HoldsClock;
            if (!hold)
            {
                if (KeyInput.Up) _play.KeyJump();
                if (KeyInput.Down) _play.KeySlide();
            }
            _stage.Step(hold ? 0f : Mathf.Min(Time.unscaledDeltaTime, 0.05f));
            bool canQuit = _play.Running && !_play.CanGrab;
            if (_quit.gameObject.activeSelf != canQuit) _quit.gameObject.SetActive(canQuit);
            if (_play.Done) Finish();
        }

        public void OnPointerDown(PointerEventData e)
        {
            Tutorial.Press(e);
            if (!_finished) _stage.Down(e);
        }

        public void OnInitializePotentialDrag(PointerEventData e)
        {
            e.useDragThreshold = false; // aşağı kaydırma gecikmesin
        }

        public void OnDrag(PointerEventData e)
        {
            Tutorial.Drag(e);
            if (!_finished) _stage.Drag(e);
        }

        public void OnPointerUp(PointerEventData e)
        {
            Tutorial.Release(e);
            if (!_finished) _stage.Up(e);
        }

        // ------------------------------------------------------------------

        private void Finish()
        {
            if (_finished) return;
            _finished = true;
            _stage.Hush();
            _quit.gameObject.SetActive(false);
            bool caught = _play.Caught;
            var result = _finish != null ? _finish(caught) : ActionResult.Success();
            string text = (string.IsNullOrEmpty(_play.Note) ? "" : _play.Note + "\n") + (result.Message ?? "");
            var ok = new MinigameFrame.Choice(_practice ? "KAPAT" : "TAMAM", _practice ? "x" : "check",
                _practice ? ButtonStyle.Dark : ButtonStyle.Gold, Close);
            int stars = caught ? Math.Max(1, MinigameFrame.StarsOf(_play.Score)) : 0;
            var color = caught ? Theme.PositiveText : Theme.NegativeText;
            if (_practice)
                MinigameFrame.Result(_area, stars, caught ? "Yakaladın!" : "Kaçtı!", color, text,
                    new MinigameFrame.Choice("TEKRAR", "flag", ButtonStyle.Green, Restart), ok);
            else MinigameFrame.Result(_area, stars, caught ? "Yakaladın!" : "Kaçtı!", color, text, ok);
        }

        /// <summary>Pes et: hırsız kaçmış sayılır.</summary>
        private void Quit()
        {
            if (!_finished && _finish != null && !_practice) _finish(false);
            _finished = true;
            Close();
        }

        private void Restart()
        {
            Release();
            Destroy(_root);
            Open(_layer, _watch, _guard, _bonus, _finish, _closed, true);
        }

        private void Close()
        {
            if (_released) return;
            Release();
            Destroy(_root);
            _closed?.Invoke();
        }

        private void Release()
        {
            _released = true;
            if (_active == this) _active = null;
        }

        private void OnDestroy() => Release();
    }
}
