using System;
using System.Collections.Generic;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Dükkân temizliği (Core/Mini/MiniShop): önce vitrin camına su tutulup çekçekle köpük alınır, sonra yer süpürgeyle
    /// çekilir. Vitrinde oyuncunun gerçek saatleri durur. Yarıda bırakınca o ana kadarki temizlik sayılır.
    /// </summary>
    public sealed class CleaningMinigame : MonoBehaviour, IPointerDownHandler, IInitializePotentialDragHandler, IDragHandler, IPointerUpHandler
    {
        private const int MaxWatches = 6;

        private MinigameFrame _frame;
        private MiniStage _stage;
        private MiniShop _play;
        private MinigameFx _fx;
        private Func<double, ActionResult> _apply;
        private Action _closed;
        private bool _finished;

        /// <summary>Temizliği açar. watches: vitrindeki saatler. apply(puan 0-1) kiri azaltır; closed pencere kapanınca.</summary>
        public static void Open(Transform layer, int dirt, IList<WatchItem> watches, Func<double, ActionResult> apply, Action closed)
        {
            CleaningMinigame mg = null;
            var frame = new MinigameFrame(layer, "CleaningGame", "Dükkân Temizliği", "YETER, BIRAK", () => mg.Quit());
            mg = frame.Area.gameObject.AddComponent<CleaningMinigame>();
            mg._frame = frame;
            mg._apply = apply;
            mg._closed = closed;
            mg.Build(dirt, watches);
        }

        private void Build(int dirt, IList<WatchItem> watches)
        {
            var shown = new List<MiniWatch>();
            if (watches != null)
                for (int i = 0; i < watches.Count && shown.Count < MaxWatches; i++) shown.Add(new MiniWatch(watches[i].Model));
            _play = new MiniShop(shown, dirt, Environment.TickCount);
            _stage = MiniStage.Create(_frame.Area, _play, MiniPlay.AreaWidth, 1100f, 1900f);
            _fx = MinigameFx.Create(_frame.Area);
            _stage.Shaken = amount => _fx.Shake(_frame.Card, amount);
            Show();
            Tutorial.Run("clean", new FilmOnly(), this);
        }

        private void Show() => _frame.Show(_play.Hint, _play.Status, _play.Time, _play.Limit, _play.Fast, _play.Progress);

        private void Update()
        {
            if (_finished) return;
            _stage.Step(Tutorial.HoldsClock ? 0f : Mathf.Min(Time.unscaledDeltaTime, 0.05f));
            Show();
            if (_play.Done) Finish();
        }

        public void OnPointerDown(PointerEventData e)
        {
            Tutorial.Press(e);
            if (!_finished) _stage.Down(e);
        }

        public void OnInitializePotentialDrag(PointerEventData e)
        {
            e.useDragThreshold = false;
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

        private void Finish()
        {
            if (_finished) return;
            _finished = true;
            _stage.Hush();
            var result = _apply != null ? _apply(_play.Cleaned) : ActionResult.Success();
            int stars = MinigameFrame.StarsOf(_play.Score);
            string title = stars == 3 ? "Pırıl pırıl!" : stars == 2 ? "Tertemiz!" : stars == 1 ? "Temizlendi" : "Biraz kir kaldı";
            var color = stars >= 2 ? Theme.PositiveText : stars == 1 ? Theme.TextWarm : Theme.NegativeText;
            string text = (string.IsNullOrEmpty(_play.Note) ? "" : _play.Note + "\n") + (result.Message ?? "");
            MinigameFrame.Result(_frame.Card, stars, title, color, text,
                new MinigameFrame.Choice("TAMAM", "check", ButtonStyle.Gold, Close));
        }

        /// <summary>Yarıda bırakma: o ana kadarki temizlik sayılır.</summary>
        private void Quit()
        {
            if (!_finished && _play.Progress > 0.02f && _apply != null) _apply(_play.Cleaned);
            _finished = true;
            Close();
        }

        private void Close()
        {
            Destroy(_frame.Root);
            _closed?.Invoke();
        }
    }
}
