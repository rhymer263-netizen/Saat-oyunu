using System;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// "Hangi Marka?" yayını: üstte canlı stüdyo (karartı, bantlı kadran, model adı), altta dört marka, bir aşama daha açma ve
    /// telefonla usta hakkı.
    /// </summary>
    public sealed class BrandScreen : ScreenView
    {
        private const float PanelHeight = 540f;

        private MiniBrand _scene;
        private int _sceneDay = -1, _sceneRound = -1;
        private BrandTurn _turn;      // açılan ya da sonucu okunan tur
        private bool _final;

        public BrandScreen(GameUI ui) : base(ui)
        {
        }

        public override string StateKey => "marka|" + Game.State.brandAnswers.Count + "|" + Game.State.brandPlace;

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
            bool done = !g.BrandToday && !g.BrandRunning && _turn == null;
            var wall = UIKit.MakeImage(host.Root, null, Theme.Hex(0x15315C), "Studio");
            UIKit.Stretch(wall.rectTransform);
            if (!done) Studio(host);

            var panel = UIKit.MakeBottomPanel(host.Root, 0f, PanelHeight, 32, 16f);
            if (done)
            {
                UIKit.MakeBold(panel, "STÜDYO KAPALI", 38, Theme.GoldLight);
                UIKit.MakeLabel(panel, BrandShow.Title + " ayda bir salı sabahı canlı yayınlanır; günü takvimde yazar.", 30, Theme.TextSoft).horizontalOverflow = HorizontalWrapMode.Wrap;
                ShowScreen.Leave(Ui, panel);
            }
            else if (_final) ShowScreen.Final(Ui, panel, _turn);
            else if (_turn != null) Turn(panel);
            else if (g.BrandToday) Intro(panel);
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
                _scene = new MiniBrand(g.BrandGuests, Environment.TickCount);
                _scene.Say(g.BrandToday ? "Bugün markaları sakladık!" : "Tekrar hoş geldin, kaldığımız yerden!");
            }
            if (_turn == null && _sceneRound != g.BrandRoundIndex)
            {
                bool animate = _sceneRound >= 0;
                _sceneRound = g.BrandRoundIndex;
                _scene.SetRound(g.BrandRounds[_sceneRound], _sceneRound, g.BrandStage, g.BrandPoints(), animate);
                if (animate) _scene.Say(_sceneRound == BrandShow.Rounds - 1 ? "Son saat, puanlar iki katı!" : "Sıradaki saat, kim bu?");
            }
            _scene.Active = _turn == null && g.BrandRunning;
            var scene = _scene;
            _scene.Revealed = () => { if (_scene == scene) Ui.RefreshNow(); };
            var area = UIKit.MakeRect("Studio", host.Root);
            UIKit.Stretch(area, 0f, 0f, 0f, PanelHeight - 6f);
            _scene.Top = host.MiniRowBottom / 1.059f + 58f;
            MiniHost.Create(area, _scene, MiniPlay.AreaWidth, 1080f, 1900f);
        }

        private void Intro(RectTransform panel)
        {
            var g = Game;
            var guests = g.BrandGuests;
            UIKit.MakeBold(panel, "MARKAYI TANI", 38, Theme.GoldLight);
            UIKit.MakeLabel(panel, "Saat önce karartı, sonra kadranı, en son modelin adıyla açılır. Ne kadar erken bilirsen o kadar çok puan. Yanlışa puan yok.", 27, Theme.TextSoft)
                .horizontalOverflow = HorizontalWrapMode.Wrap;
            var tiles = UIKit.MakeRow(panel, 14f, true);
            UIKit.MakeTile(tiles, "coin", null, Money.Format(g.ShowPrize), "birincinin ödülü", 112f, 34, Theme.GoldLight);
            UIKit.MakeTile(tiles, "people", Theme.PositiveText, "+" + PriceShow.FameCustomers + " müşteri", PriceShow.FameDays + " gün boyunca", 112f, 32);
            UIKit.MakeWarning(panel, "Rakiplerin: " + guests[0].Name + " (" + guests[0].Job + ") ve " + guests[1].Name + " (" + guests[1].Job + ").", Theme.TextMuted, "people");
            UIKit.MakeButton(panel, "YAYINA ÇIK", ButtonStyle.Green, () =>
            {
                var r = g.EnterBrand();
                if (!r.Ok)
                {
                    Ui.Report(r);
                    return;
                }
                Sfx.Play(Sfx.Kind.Fanfare, 0.5f);
                _scene?.Say("Yayındayız! Bu karartı kimin?");
            }, "play", 116f, 44, "ücretsiz");
        }

        // ------------------------------------------------------------------
        //  Tur

        private void Round(RectTransform panel)
        {
            var g = Game;
            int i = g.BrandRoundIndex, stage = g.BrandStage;
            var round = g.BrandRounds[i];
            var head = UIKit.MakeRow(panel, 14f);
            var col = UIKit.MakeColumn(head, 0f);
            UIKit.MakeBold(col, "BU SAAT HANGİ MARKA?", 34, Theme.GoldLight);
            UIKit.MakeLabel(col, stage == 0 ? "Şimdi bilirsen " + BrandShow.PointsAt(i, 0) + " puan." : stage == 1 ? "Kadranı göründü, markası bantlı. Doğruysa " + BrandShow.PointsAt(i, 1) + " puan."
                : "Modelin adı “" + round.Model.Name + "”. Doğruysa " + BrandShow.PointsAt(i, 2) + " puan.", 26, Theme.TextSoft).horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.MakeTag(head, "Saat " + (i + 1) + "/" + BrandShow.Rounds, i == BrandShow.Rounds - 1 ? Theme.Hex(0xB5271F) : Theme.ButtonDark, Theme.Text, 26, 52f);

            RectTransform row = null;
            for (int k = 0; k < round.Choices.Length; k++)
            {
                if (k % 2 == 0) row = UIKit.MakeRow(panel, 14f, true);
                int choice = k;
                bool gone = g.BrandRemoved(k);
                var b = UIKit.MakeButton(row, UIKit.UpperTr(round.Choices[k]), gone ? ButtonStyle.Dark : ButtonStyle.Gold, () => Answer(choice), gone ? "x" : null, 104f, 38);
                UIKit.SetLayout(b.gameObject, preferredWidth: 0f, flexibleWidth: 1f);
                UIKit.SetInteractable(b, !gone);
            }

            var buttons = UIKit.MakeRow(panel, 14f, true);
            var call = UIKit.MakeButton(buttons, "USTAYI ARA", ButtonStyle.Blue, () =>
            {
                var r = g.UseBrandHint();
                if (!r.Ok)
                {
                    Ui.Report(r);
                    return;
                }
                Sfx.Play(Sfx.Kind.Ding, 0.8f);
                _scene?.Say("Usta iki markayı eledi!");
            }, "phone", 108f, 32, g.BrandHintLeft ? "iki şıkkı eler, bir kez" : "kullanıldı");
            UIKit.SetLayout(call.gameObject, preferredWidth: 0f, flexibleWidth: 1f);
            UIKit.SetInteractable(call, g.BrandHintLeft);
            bool more = stage < BrandShow.Stages - 1;
            var open = UIKit.MakeButton(buttons, stage == 0 ? "KADRANI GÖR" : "MODELİ GÖR", ButtonStyle.Green, () =>
            {
                var r = g.BrandReveal();
                if (!r.Ok) Ui.Report(r);
                else _scene?.Open(g.BrandStage);
            }, "search", 108f, 32, more ? BrandShow.PointsAt(i, stage + 1) + " puana düşer" : "ipucu kalmadı");
            UIKit.SetLayout(open.gameObject, preferredWidth: 0f, flexibleWidth: 1f);
            UIKit.SetInteractable(open, more);
        }

        private void Answer(int choice)
        {
            if (_scene == null || !Game.BrandRunning) return;
            var turn = Game.AnswerBrand(choice);
            if (turn == null) return;
            _turn = turn;
            _scene.Reveal(turn);
            Ui.RefreshNow();
        }

        private void Turn(RectTransform panel)
        {
            var g = Game;
            if (_scene != null && _scene.Revealing)
            {
                UIKit.MakeBold(panel, "TAHTALAR AÇILIYOR…", 38, Theme.GoldLight, TextAnchor.MiddleCenter);
                UIKit.MakeLabel(panel, "Senin cevabın " + _turn.Picks[0] + ".", 32, Theme.TextSoft, TextAnchor.MiddleCenter);
                return;
            }
            var guests = g.BrandGuests;
            var model = g.BrandRounds[_turn.Round].Model;
            var head = UIKit.MakeRow(panel, 14f);
            UIKit.MakeIcon(head, _turn.Right[0] ? "check" : "x", 56f, _turn.Right[0] ? Theme.PositiveText : Theme.NegativeText);
            var col = UIKit.MakeColumn(head, 0f);
            UIKit.MakeBold(col, model.FullName, 36, Theme.GoldLight);
            UIKit.MakeLabel(col, Catalog.TierName(model.Tier) + "  ·  sıfırı " + Money.Format(model.BasePrice), 26, Theme.TextSoft);
            for (int k = 0; k < 3; k++)
            {
                string name = k == 0 ? "Sen" : guests[k - 1].Name;
                string line = k > 0 ? ": “" + (_turn.Right[k] ? guests[k - 1].Happy : guests[k - 1].Sad) + "”" : "";
                UIKit.MakeInfoRow(panel, name + line, _turn.Picks[k] + (_turn.Points[k] > 0 ? "  +" + _turn.Points[k] + " puan" : ""),
                    _turn.Right[k] ? Theme.PositiveText : Theme.NegativeText, 29, k == 0 ? Theme.GoldLight : Theme.TextMuted);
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
    }
}
