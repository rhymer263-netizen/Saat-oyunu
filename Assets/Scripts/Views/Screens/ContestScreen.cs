using System;
using System.Collections.Generic;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Tamirciler Kupası: üstte canlı eleme ağacı, altta sırayla katılım, karşılaşma kartı (rakip, lafı, aranızdaki skor),
    /// maç sonucu ve kupa töreni.
    /// </summary>
    public sealed class ContestScreen : ScreenView
    {
        private const float PanelHeight = 556f;

        private MiniBracket _scene;
        private int _sceneDay = -1;
        private List<double> _shown = new List<double>();
        private MatchResult _last;     // sonucu henüz okunan maç
        private bool _ceremony;

        public ContestScreen(GameUI ui) : base(ui)
        {
        }

        public override string StateKey => "kupa|" + Game.State.competitionPlace + "|" + Game.State.cupScores.Count;

        public override void OnShow()
        {
            _scene = null;
            _last = null;
            _ceremony = false;
        }

        public override void Build(ScreenHost host)
        {
            var g = Game;
            bool open = g.CompetitionToday || g.CompetitionRunning || g.CompetitionDoneToday;
            var sky = UIKit.MakeImage(host.Root, null, Theme.Hex(0x1C2550), "Hall");
            UIKit.Stretch(sky.rectTransform);
            float height = _ceremony ? 470f : PanelHeight;
            if (open) Tree(host, height);
            var panel = UIKit.MakeBottomPanel(host.Root, 0f, height, 32, 16f);

            if (!open)
            {
                UIKit.MakeLabel(panel, "Salon boş. Kupa ayda bir, çarşamba sabahı kurulur; günü takvimde yazar.", 32, Theme.TextSoft).horizontalOverflow = HorizontalWrapMode.Wrap;
                Leave(panel);
            }
            else if (_ceremony) Ceremony(panel);
            else if (_last != null) Result(panel);
            else if (g.CompetitionToday) Join(panel);
            else if (g.CompetitionRunning) Match(panel);
            else Finished(panel);

            var row = MiniRowLeft(host);
            BackChip(row, "Dükkân", () => Ui.GoTo(GameUI.Place.Shop));
            MiniChip(host, true, "trophy", g.Cups > 0 ? "Kupaların: " + g.Cups : "Kupa", Theme.Gold);
        }

        private void Tree(ScreenHost host, float panelHeight)
        {
            var g = Game;
            if (_scene == null || _sceneDay != g.State.day)
            {
                _sceneDay = g.State.day;
                // Bugünkü tören bittiyse tacı eski şampiyonda gösterme: kupa yeni sahibini buldu
                _shown = new List<double>(g.State.cupScores);
                var last = g.LastChampion;
                _scene = new MiniBracket(g.Cup, _shown, g.CompetitionDoneToday ? "" : last == null ? "sen" : last.Id, false, Environment.TickCount);
                var scene = _scene;
                _scene.Settling = () => { if (_scene == scene) Ui.RefreshNow(); };
            }
            var area = UIKit.MakeRect("Tree", host.Root);
            UIKit.Stretch(area, 0f, 0f, 0f, panelHeight - 24f);
            _scene.Top = host.MiniRowBottom / 1.059f + 56f;
            MiniHost.Create(area, _scene, MiniPlay.AreaWidth, 1000f, 1900f);
        }

        private void Leave(RectTransform panel) =>
            UIKit.MakeButton(panel, "DÜKKÂNA DÖN", ButtonStyle.Gold, () => Ui.GoTo(GameUI.Place.Shop), "shop", 116f, 42);

        private static void Head(RectTransform panel, string title, string text)
        {
            var row = UIKit.MakeRow(panel, 16f);
            UIKit.MakeIcon(row, "trophy", 64f, Theme.GoldLight);
            var col = UIKit.MakeColumn(row, 0f);
            UIKit.MakeBold(col, title, 38, Theme.GoldLight);
            UIKit.MakeLabel(col, text, 26, Theme.TextSoft).horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        // ------------------------------------------------------------------
        //  Katılım

        private void Join(RectTransform panel)
        {
            var g = Game;
            long fee = g.CompetitionFee;
            var last = g.LastChampion;
            Head(panel, "SEKİZ USTA, TEK KUPA", "Üç tur, üç tamir. Her turda bir rakiple aynı anda başlarsın; puanı yüksek olan üst dala çıkar.");
            Faces.Quote(panel, last == null ? "Şampiyon geldi! Bakalım kupanı koruyabilecek misin?" : last.Id == "kenan" ? last.Before[0] : "Kupa bende, usta. Almak isteyen gelsin!");
            var tiles = UIKit.MakeRow(panel, 14f, true);
            UIKit.MakeTile(tiles, "trophy", Theme.GoldLight, Money.Format(fee * Contests.PrizeMultiplier[0]), "1.: kupa, itibar +" + Contests.PlaceReputation[0], 124f, 34, Theme.GoldLight);
            UIKit.MakeTile(tiles, "trophy", Theme.Hex(0xD5DBE1), Money.Format(fee * Contests.PrizeMultiplier[1]), "2.: itibar +" + Contests.PlaceReputation[1], 124f, 34);
            UIKit.MakeTile(tiles, "trophy", Theme.Hex(0xD08E55), "madalya", "yarı final: itibar +" + Contests.PlaceReputation[2], 124f, 34);
            var b = UIKit.MakeButton(panel, "KATIL", ButtonStyle.Green, () =>
            {
                var r = g.EnterCompetition();
                if (!r.Ok) Ui.Report(r);
                else Sfx.Play(Sfx.Kind.Fanfare, 0.5f);
            }, "trophy", 116f, 44, g.State.money >= fee ? "katılım " + Money.Format(fee) : "katılım " + Money.Format(fee) + ", kasan yetmiyor");
            UIKit.SetInteractable(b, g.State.money >= fee);
        }

        // ------------------------------------------------------------------
        //  Karşılaşma

        private void Match(RectTransform panel)
        {
            var g = Game;
            int round = g.CupRound;
            var rival = g.CupRival;
            if (rival == null) return;
            var record = g.RecordOf(rival.Id);
            var defect = g.Cup.Defects[round];

            var row = UIKit.MakeRow(panel, 18f);
            row.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            Faces.Card(row, Faces.Player, "SEN", 210f, 250f, Faces.PlayerBack, Expression.Happy, true);
            var mid = UIKit.MakeColumn(row, 4f, 1f, TextAnchor.MiddleCenter);
            UIKit.MakeBold(mid, UIKit.UpperTr(Bracket.RoundNames[round]), 34, Theme.GoldLight, TextAnchor.MiddleCenter);
            UIKit.AddShadow(UIKit.MakeBold(mid, "VS", 64, Theme.Hex(0xFF8E84), TextAnchor.MiddleCenter));
            int played = record.wins + record.losses;
            UIKit.MakeBold(mid, played == 0 ? "ilk karşılaşmanız" : "aranızda " + record.wins + " - " + record.losses, 30,
                played == 0 ? Theme.TextMuted : record.wins >= record.losses ? Theme.PositiveText : Theme.NegativeText, TextAnchor.MiddleCenter);
            var trait = UIKit.MakeLabel(mid, rival.Trait, 27, Theme.TextSoft, TextAnchor.MiddleCenter);
            trait.horizontalOverflow = HorizontalWrapMode.Wrap;
            Faces.Card(row, rival.AsCustomer(), rival.Name, 210f, 250f, Faces.RivalBack, rival.Id == "kenan" ? Expression.Neutral : Expression.Happy);

            Faces.Quote(panel, rival.Before[(g.State.day / 7 + round) % rival.Before.Length], 82f);
            bool strong = rival.Best == defect;
            var b = UIKit.MakeButton(panel, "MAÇA BAŞLA", ButtonStyle.Green, Play, Repairs.Get(defect).Icon, 122f, 46,
                "iş: " + Faults.JobName(g.Cup.Watches[round], defect) + (strong ? " (" + rival.Name + " bunda çok iyi)" : ""));
            Tutorial.Tag(b, "cup.play");
        }

        private void Play()
        {
            var g = Game;
            int round = g.CupRound;
            var rival = g.CupRival;
            if (rival == null) return;
            MatchResult result = null;
            RepairMinigame.OpenMatch(Ui.OverlayLayer, g.Cup.Watches[round], g.Cup.Defects[round], rival,
                g.Cup.ScoreOf(Rivals.IndexOf(rival.Id), round), Bracket.RoundNames[round], score =>
                {
                    result = g.PlayMatch(score);
                    if (result == null) return ActionResult.Fail("");
                    var lines = result.Won ? rival.Loses : rival.Wins;
                    return ActionResult.Success(rival.FullName + ": “" + lines[g.State.day % lines.Length] + "”");
                }, () =>
                {
                    if (result == null) return;
                    _last = result;
                    _shown.Clear();
                    _shown.AddRange(g.State.cupScores);
                    if (_scene != null) _scene.Continue();
                    Ui.RefreshNow();
                });
        }

        private void Result(RectTransform panel)
        {
            var g = Game;
            var m = _last;
            var rival = m.Rival;
            var row = UIKit.MakeRow(panel, 18f);
            row.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            Faces.Card(row, Faces.Player, "SEN", 190f, 226f, Faces.PlayerBack, m.Won ? Expression.BigSmile : Expression.Annoyed, m.Won);
            var mid = UIKit.MakeColumn(row, 4f, 1f, TextAnchor.MiddleCenter);
            UIKit.MakeBold(mid, UIKit.UpperTr(Bracket.RoundNames[m.Round]), 30, Theme.TextMuted, TextAnchor.MiddleCenter);
            var score = UIKit.MakeBold(mid, "%" + Mathf.RoundToInt((float)m.Mine * 100f) + "  -  %" + Mathf.RoundToInt((float)m.Theirs * 100f), 56,
                m.Won ? Theme.PositiveText : Theme.NegativeText, TextAnchor.MiddleCenter);
            UIKit.AddShadow(score);
            UIKit.MakeBold(mid, m.Won ? m.Over ? "KUPA SENİN!" : "TURU GEÇTİN" : "ELENDİN", 36, m.Won ? Theme.GoldLight : Theme.TextSoft, TextAnchor.MiddleCenter);
            Faces.Card(row, rival.AsCustomer(), rival.Name, 190f, 226f, Faces.RivalBack, m.Won ? Expression.Annoyed : Expression.BigSmile, !m.Won);

            if (!m.Over)
            {
                var next = g.CupRival;
                UIKit.MakeWarning(panel, next == null ? "Sıradaki rakip belli oluyor." : "Sıradaki rakibin " + next.FullName + ". " + next.Shop + ".", Theme.TextSoft, "people");
                UIKit.MakeButton(panel, "SIRADAKİ TUR", ButtonStyle.Gold, () =>
                {
                    _last = null;
                    if (_scene != null && !_scene.Settled) _scene.Skip(); // Settling ekranı yeniler
                    else Ui.RefreshNow();
                }, "arrowup", 122f, 46);
                return;
            }
            bool settled = _scene == null || _scene.Settled;
            var champion = g.LastChampion;
            UIKit.MakeWarning(panel, !settled ? "Öteki maçlar da bitiyor…" : champion == null ? "Çarşı ayakta, seni bekliyorlar!" : "Bu ayın kupasını " + champion.FullName + " aldı.",
                champion == null ? Theme.PositiveText : Theme.TextSoft, "trophy");
            UIKit.MakeButton(panel, "KUPA TÖRENİ", ButtonStyle.Gold, () =>
            {
                _ceremony = true;
                if (_scene != null)
                {
                    _scene.Settling = null;
                    _scene.Skip();
                    _scene.Ceremony(m.Place);
                }
                Ui.RefreshNow();
            }, "trophy", 122f, 46);
        }

        // ------------------------------------------------------------------
        //  Tören ve sonrası

        private void Ceremony(RectTransform panel)
        {
            var m = _last;
            var champion = Game.LastChampion;
            if (m == null)
            {
                Leave(panel);
                return;
            }
            Head(panel, m.Place == 1 ? "KUPA RAFINA GİDİYOR" : m.Place == 2 ? "FİNALE KADAR GELDİN" : m.Place == 3 ? "KÜRSÜDESİN" : "BU SEFER OLMADI",
                m.Place == 1 ? "Kazandığın her kupa, her anlaşmada itibar şansını artırır." : m.Place == 5 ? "Gelecek ay ağaç yeniden kurulur. " + (champion != null ? champion.Name + " kupayı bırakmaya niyetli değil." : "")
                    : "Madalyan dükkânın rafında. " + (champion != null ? "Kupayı " + champion.FullName + " aldı." : ""));
            if (m.Place <= 3)
            {
                var tiles = UIKit.MakeRow(panel, 14f, true);
                UIKit.MakeTile(tiles, "trophy", Theme.GoldLight, m.Place + ".", "derecen", 116f, 40);
                UIKit.MakeTile(tiles, "star", Theme.GoldLight, "+" + m.Reputation, "itibar", 116f, 40, Theme.PositiveText);
                UIKit.MakeTile(tiles, "coin", null, m.Prize > 0 ? "+" + Money.Digits(m.Prize) : "0", "ödül", 116f, 40, m.Prize > 0 ? Theme.PositiveText : Theme.TextMuted);
            }
            Leave(panel);
        }

        /// <summary>Kupa bittikten sonra (aynı gün) yeniden bakınca.</summary>
        private void Finished(RectTransform panel)
        {
            var g = Game;
            var champion = g.LastChampion;
            int place = g.State.competitionPlace;
            Head(panel, "KUPA BİTTİ", champion == null ? "Şampiyon sensin. Gelecek ay kupanı korumaya gelirsin."
                : "Bu ayın şampiyonu " + champion.FullName + ". " + (place <= 3 ? "Sen " + place + ". oldun." : "Sen çeyrek finalde kaldın."));
            var row = UIKit.MakeRow(panel, 16f);
            row.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            foreach (var r in Rivals.All)
            {
                var record = g.RecordOf(r.Id);
                if (record.wins + record.losses == 0) continue;
                var col = UIKit.MakeColumn(row, 4f, 0f, TextAnchor.MiddleCenter);
                Faces.Round(col, r.AsCustomer(), 104f, Faces.RivalBack);
                UIKit.MakeBold(col, record.wins + " - " + record.losses, 26, record.wins >= record.losses ? Theme.PositiveText : Theme.NegativeText, TextAnchor.MiddleCenter);
            }
            Leave(panel);
        }
    }
}
