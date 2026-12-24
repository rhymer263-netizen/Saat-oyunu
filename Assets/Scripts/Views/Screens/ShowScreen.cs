using System;
using System.Collections.Generic;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// "Kaç Para Eder?" yayını: üstte canlı stüdyo (cetvel de orada), altta saatin künyesi, söylenecek fiyat, telefonla
    /// usta hakkı ve tur sonuçları.
    /// </summary>
    public sealed class ShowScreen : ScreenView
    {
        private const float PanelHeight = 500f;

        private MiniShow _scene;
        private int _sceneDay = -1, _sceneRound = -1;
        private ShowTurn _turn;       // açılan ya da sonucu okunan tur
        private bool _final;
        private Text _price;

        public ShowScreen(GameUI ui) : base(ui)
        {
        }

        public override string StateKey => "yayin|" + Game.State.showGuesses.Count + "|" + Game.State.showPlace;

        public override void OnShow()
        {
            _scene = null;
            _sceneRound = -1;
            _turn = null;
            _final = false;
        }

        public override void Build(ScreenHost host)
        {
            var g = Game;
            _price = null;
            bool done = !g.ShowToday && !g.ShowRunning && _turn == null;
            var wall = UIKit.MakeImage(host.Root, null, Theme.Hex(0x15315C), "Studio");
            UIKit.Stretch(wall.rectTransform);
            if (!done) Studio(host);

            var panel = UIKit.MakeBottomPanel(host.Root, 0f, PanelHeight, 32, 16f);
            if (done) Closed(panel);
            else if (_final) Final(Ui, panel, _turn);
            else if (_turn != null) Turn(panel);
            else if (g.ShowToday) Intro(panel);
            else Round(panel);

            var row = MiniRowLeft(host);
            BackChip(row, "Dükkân", () => Ui.GoTo(GameUI.Place.Shop));
            MiniChip(host, true, "play", "CANLI", Theme.NegativeText);
        }

        private void Studio(ScreenHost host)
        {
            var g = Game;
            if (_scene == null || _sceneDay != g.State.day)
            {
                _sceneDay = g.State.day;
                _sceneRound = -1;
                _scene = new MiniShow(g.ShowGuests, Environment.TickCount);
                _scene.Say(g.ShowToday ? "Yayına az kaldı, yerini al!" : "Tekrar hoş geldin, kaldığımız yerden!");
            }
            if (_turn == null && _sceneRound != g.ShowRoundIndex)
            {
                bool animate = _sceneRound >= 0;
                _sceneRound = g.ShowRoundIndex;
                _scene.SetRound(g.ShowRounds[_sceneRound], _sceneRound, g.ShowPoints(), animate);
                if (animate) _scene.Say(_sceneRound == PriceShow.Rounds - 1 ? "Son saat, bu tur iki puan!" : "Sıradaki saat geliyor!");
            }
            _scene.Active = _turn == null && g.ShowRunning;
            if (g.ShowHintNow) _scene.ShowHint();
            var scene = _scene;
            _scene.Changed = ShowPrice;
            _scene.Revealed = () => { if (_scene == scene) Ui.RefreshNow(); };
            var area = UIKit.MakeRect("Studio", host.Root);
            UIKit.Stretch(area, 0f, 0f, 0f, PanelHeight - 6f);
            _scene.Top = host.MiniRowBottom / 1.059f + 58f;
            MiniHost.Create(area, _scene, MiniPlay.AreaWidth, 1080f, 1900f, true, true);
        }

        private void ShowPrice()
        {
            if (_price != null && _scene != null) _price.text = Money.Format(_scene.Price);
        }

        internal static void Leave(GameUI ui, RectTransform panel) =>
            UIKit.MakeButton(panel, "DÜKKÂNA DÖN", ButtonStyle.Gold, () => ui.GoTo(GameUI.Place.Shop), "shop", 116f, 42);

        private void Closed(RectTransform panel)
        {
            UIKit.MakeBold(panel, "STÜDYO KAPALI", 38, Theme.GoldLight);
            UIKit.MakeLabel(panel, PriceShow.Title + " ayda bir salı sabahı canlı yayınlanır; günü takvimde yazar.", 30, Theme.TextSoft).horizontalOverflow = HorizontalWrapMode.Wrap;
            Leave(Ui, panel);
        }

        private void Intro(RectTransform panel)
        {
            var g = Game;
            var guests = g.ShowGuests;
            UIKit.MakeBold(panel, "BEŞ SAAT, ÜÇ TAHMİN", 38, Theme.GoldLight);
            UIKit.MakeLabel(panel, "Saatin fiyatını tahmin et. En yakın olan puanı alır, %5 içinde bilen bir puan daha. Bir kez Hikmet Usta'yı arayabilirsin.", 27, Theme.TextSoft)
                .horizontalOverflow = HorizontalWrapMode.Wrap;
            var tiles = UIKit.MakeRow(panel, 14f, true);
            UIKit.MakeTile(tiles, "coin", null, Money.Format(g.ShowPrize), "birincinin ödülü", 112f, 34, Theme.GoldLight);
            UIKit.MakeTile(tiles, "people", Theme.PositiveText, "+" + PriceShow.FameCustomers + " müşteri", PriceShow.FameDays + " gün boyunca", 112f, 32);
            UIKit.MakeWarning(panel, "Rakiplerin: " + guests[0].Name + " (" + guests[0].Job + ") ve " + guests[1].Name + " (" + guests[1].Job + ").", Theme.TextMuted, "people");
            UIKit.MakeButton(panel, "YAYINA ÇIK", ButtonStyle.Green, () =>
            {
                var r = g.EnterShow();
                if (!r.Ok)
                {
                    Ui.Report(r);
                    return;
                }
                Sfx.Play(Sfx.Kind.Fanfare, 0.5f);
                _scene?.Say("Yayındayız! İlk saat sahnede.");
            }, "play", 116f, 44, "ücretsiz");
        }

        // ------------------------------------------------------------------
        //  Tur

        private void Round(RectTransform panel)
        {
            var g = Game;
            int i = g.ShowRoundIndex;
            var round = g.ShowRounds[i];
            var w = round.Watch;
            var head = UIKit.MakeRow(panel, 14f);
            var col = UIKit.MakeColumn(head, 0f);
            UIKit.MakeBold(col, UIKit.UpperTr(w.Model.BrandLabel), 26, Theme.TierColor(w.Model.Tier));
            UIKit.MakeBold(col, w.Model.Name, 36, Theme.TextWarm);
            UIKit.MakeLabel(col, Facts(w), 26, Theme.TextSoft);
            UIKit.MakeTag(head, "Saat " + (i + 1) + "/" + PriceShow.Rounds, i == PriceShow.Rounds - 1 ? Theme.Hex(0xB5271F) : Theme.ButtonDark, Theme.Text, 26, 52f);

            var row = UIKit.MakeRow(panel, 14f);
            row.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            UIKit.MakeRoundButton(row, "minus", () => _scene?.Nudge(-1), 100f);
            var box = UIKit.MakePanel(row, Theme.Well, 24f, "Price");
            UIKit.SetLayout(box.gameObject, minHeight: 100f, preferredHeight: 100f, flexibleWidth: 1f);
            _price = UIKit.MakeBold(box.transform, Money.Format(_scene != null ? _scene.Price : 0), 56, Theme.GoldLight, TextAnchor.MiddleCenter);
            UIKit.Stretch(_price.rectTransform);
            UIKit.MakeRoundButton(row, "plus", () => _scene?.Nudge(1), 100f);

            if (g.ShowHintNow)
                UIKit.MakeWarning(panel, Contests.MasterName + ": \"" + Money.Format(round.HintLow) + " ile " + Money.Format(round.HintHigh) + " arası derim evlat.\"", Theme.PositiveText, "phone");
            else
                UIKit.MakeLabel(panel, "Cetveli sürükle, ibreyi fiyatın üstüne getir.", 26, Theme.TextMuted, TextAnchor.MiddleCenter);

            var buttons = UIKit.MakeRow(panel, 14f, true);
            var call = UIKit.MakeButton(buttons, "USTAYI ARA", ButtonStyle.Blue, () =>
            {
                var r = g.UseShowHint();
                if (!r.Ok) Ui.Report(r);
                else Sfx.Play(Sfx.Kind.Ding, 0.8f);
            }, "phone", 112f, 32, g.ShowHintLeft ? "bir kez" : "kullanıldı");
            UIKit.SetLayout(call.gameObject, preferredWidth: 0f, flexibleWidth: 1f);
            UIKit.SetInteractable(call, g.ShowHintLeft);
            var say = UIKit.MakeButton(buttons, "FİYATI SÖYLE", ButtonStyle.Green, Lock, "check", 112f, 38);
            UIKit.SetLayout(say.gameObject, preferredWidth: 0f, flexibleWidth: 1.6f);
        }

        private static string Facts(WatchItem w)
        {
            var parts = new List<string> { Catalog.TierName(w.Model.Tier), Catalog.ConditionName(w.Condition) };
            foreach (var r in Repairs.All) if (w.HasDefect(r.Defect)) parts.Add(r.DefectName.ToLowerInvariant());
            if (w.FullSetComplete) parts.Add("kutu + belge");
            else if (w.box) parts.Add("kutulu");
            return string.Join("  ·  ", parts);
        }

        private void Lock()
        {
            if (_scene == null || !Game.ShowRunning) return;
            _turn = Game.GuessPrice(_scene.Price);
            if (_turn == null) return;
            _scene.Reveal(_turn);
            Ui.RefreshNow();
        }

        private void Turn(RectTransform panel)
        {
            var g = Game;
            if (_scene != null && _scene.Revealing)
            {
                UIKit.MakeBold(panel, "TAHMİNLER AÇILIYOR…", 38, Theme.GoldLight, TextAnchor.MiddleCenter);
                UIKit.MakeLabel(panel, "Senin tahminin " + Money.Format(_turn.Guesses[0]) + ".", 32, Theme.TextSoft, TextAnchor.MiddleCenter);
                return;
            }
            var guests = g.ShowGuests;
            var head = UIKit.MakeRow(panel, 14f);
            UIKit.MakeBold(head, "Gerçek fiyatı", 30, Theme.TextMuted);
            UIKit.MakeBold(head, Money.Format(_turn.Value), 44, Theme.PositiveText);
            for (int k = 0; k < 3; k++)
            {
                long diff = _turn.Guesses[k] - _turn.Value;
                int percent = Mathf.RoundToInt(Mathf.Abs(diff) * 100f / Mathf.Max(1f, _turn.Value));
                string name = k == 0 ? "Sen" : guests[k - 1].Name;
                string off = percent == 0 ? "tam isabet" : "%" + percent + (diff > 0 ? " fazla" : " eksik");
                UIKit.MakeInfoRow(panel, name + (k > 0 && _turn.Winner == k ? ": “" + guests[k - 1].Happy + "”" : ""),
                    Money.Format(_turn.Guesses[k]) + "  (" + off + ")" + (_turn.Points[k] > 0 ? "  +" + _turn.Points[k] + " puan" : ""),
                    _turn.Winner == k ? Theme.PositiveText : Theme.TextSoft, 29, k == 0 ? Theme.GoldLight : Theme.TextMuted);
            }
            UIKit.MakeButton(panel, _turn.Over ? "SONUÇLAR" : "SIRADAKİ SAAT", ButtonStyle.Gold, () =>
            {
                if (_turn != null && _turn.Over)
                {
                    _final = true;
                    _scene?.Finale(_turn.Place);
                }
                else _turn = null;
                Ui.RefreshNow();
            }, _turn.Over ? "trophy" : "watch", 122f, 44);
        }

        /// <summary>Yayının son sayfası (iki yarışma da kullanır).</summary>
        internal static void Final(GameUI ui, RectTransform panel, ShowResult t)
        {
            UIKit.MakeBold(panel, t.Place == 1 ? "EKRANLARIN SAATÇİSİ SENSİN" : t.Place == 2 ? "İKİNCİ OLDUN" : "ÜÇÜNCÜ OLDUN", 38, t.Place == 1 ? Theme.GoldLight : Theme.TextWarm);
            UIKit.MakeLabel(panel, t.Place == 1 ? "Üç gün boyunca seni ekranda görenler dükkâna uğrayacak (günde +" + PriceShow.FameCustomers + " müşteri)."
                : "Stüdyo seni sevdi, gelecek ay yine çağıracaklar.", 28, Theme.TextSoft).horizontalOverflow = HorizontalWrapMode.Wrap;
            var tiles = UIKit.MakeRow(panel, 14f, true);
            UIKit.MakeTile(tiles, "coin", null, t.Prize > 0 ? "+" + Money.Digits(t.Prize) : "0", "ödül", 116f, 38, t.Prize > 0 ? Theme.PositiveText : Theme.TextMuted);
            UIKit.MakeTile(tiles, "people", Theme.PositiveText, "+" + t.Followers, "takipçi", 116f, 38);
            UIKit.MakeTile(tiles, "star", Theme.GoldLight, "+" + t.Reputation, "itibar", 116f, 38);
            Leave(ui, panel);
        }
    }
}
