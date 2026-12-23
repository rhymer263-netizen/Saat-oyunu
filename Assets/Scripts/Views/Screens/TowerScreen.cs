using System;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Saat kulesi meydanı (belediye başkanının görevi). Üstte meydan ve kule canlı durur; altta sırayla tasarım, döküm,
    /// inşaat, açılış ve biten kulenin bilgileri.
    /// </summary>
    public sealed class TowerScreen : ScreenView
    {
        private int _part;
        private MiniTower _scene;
        private string _sceneKey;

        public TowerScreen(GameUI ui) : base(ui)
        {
        }

        public override string StateKey => "kule|" + Game.State.tower.stage;

        public override void OnShow()
        {
            _part = 0;
            _scene = null;
        }

        public override void Build(ScreenHost host)
        {
            var t = Game.Tower;
            switch (t.Stage)
            {
                case TowerStage.Design: Design(host); break;
                case TowerStage.Casting: Casting(host); break;
                case TowerStage.Building: Building(host); break;
                case TowerStage.Opening: Opening(host); break;
                case TowerStage.Done: Finished(host); break;
                default:
                {
                    Square(host, MiniTower.Scene.Build, 260f);
                    var panel = Panel(host, 260f);
                    UIKit.MakeLabel(panel, "Meydan boş. Belediye başkanı bir gün dükkânına uğrayabilir.", 32, Theme.TextSoft);
                    break;
                }
            }
            var row = MiniRowLeft(host);
            BackChip(row, "Harita", () => Ui.GoTo(GameUI.Place.Map));
            MiniChip(host, true, "clock", t.Started ? Game.TowerName : "Meydan", Theme.Gold);
        }

        // ------------------------------------------------------------------
        //  Meydan

        private MiniHost Square(ScreenHost host, MiniTower.Scene mode, float panelHeight, bool drag = false)
        {
            var t = Game.Tower;
            string key = mode + "|" + t.stage;
            if (_scene == null || _sceneKey != key)
            {
                _scene = new MiniTower(t, mode, Environment.TickCount);
                _sceneKey = key;
            }
            var sky = UIKit.MakeImage(host.Root, null, Theme.Sea, "Sky");
            UIKit.Stretch(sky.rectTransform);
            var area = UIKit.MakeRect("Square", host.Root);
            UIKit.Stretch(area, 0f, 0f, 0f, panelHeight - 24f);
            var scene = _scene;
            SetClock(scene);
            var h = MiniHost.Create(area, scene, MiniPlay.AreaWidth, 860f, 1900f, true, drag);
            h.Tick = () => SetClock(scene);
            return h;
        }

        /// <summary>Kadran cihazın saatini gösterir.</summary>
        private static void SetClock(MiniTower scene)
        {
            var now = DateTime.Now;
            scene.Hour = now.Hour + now.Minute / 60f;
            scene.Minute = now.Minute + now.Second / 60f;
        }

        private static RectTransform Panel(ScreenHost host, float height) => UIKit.MakeBottomPanel(host.Root, 0f, height, 32, 16f);

        // ------------------------------------------------------------------
        //  Tasarım

        private void Design(ScreenHost host)
        {
            const float height = 690f;
            var g = Game;
            var t = g.Tower;
            Square(host, MiniTower.Scene.Design, height);
            var panel = Panel(host, height);

            // Bölüm sekmeleri
            var tabs = UIKit.MakeRow(panel, 10f, true);
            for (int i = 0; i < ClockTower.PartCount; i++)
            {
                int index = i;
                bool on = i == _part;
                var tab = UIKit.MakePanel(tabs, on ? Theme.Gold : Theme.Shade, 22f, "Part");
                UIKit.SetLayout(tab.gameObject, minHeight: 112f, preferredHeight: 112f, preferredWidth: 0f, flexibleWidth: 1f);
                var v = UIKit.VStack(tab.gameObject, 2f, 0, TextAnchor.MiddleCenter);
                v.childForceExpandWidth = false;
                v.childControlHeight = false;
                UIKit.MakeIcon(tab.transform, ClockTower.PartIcons[i], 46f, on ? Theme.OnGold : Theme.GoldLight);
                var label = UIKit.MakeBold(tab.transform, i == (int)TowerPart.Ibre ? "İbre" : ClockTower.PartNames[i], 21, on ? Theme.OnGold : Theme.TextSoft, TextAnchor.MiddleCenter);
                UIKit.FitTextHeight(label, 21);
                tab.raycastTarget = true;
                UIKit.AddButton(tab, () =>
                {
                    _part = index;
                    Ui.RefreshNow();
                });
            }

            // Seçenekler
            var part = (TowerPart)_part;
            var options = ClockTower.Options[_part];
            var row = UIKit.MakeRow(panel, 12f, true);
            for (int i = 0; i < options.Length; i++)
            {
                int index = i;
                var o = options[i];
                bool on = t.Choice(part) == i;
                var card = UIKit.MakePanel(row, on ? Theme.WithAlpha(Theme.Gold, 0.22f) : Theme.Shade, 26f, "Option");
                UIKit.MakeOutline(card.transform, on ? Theme.Gold : Theme.ShadeBorder, 26f, "Border", on);
                UIKit.SetLayout(card.gameObject, minHeight: 212f, preferredHeight: 212f, preferredWidth: 0f, flexibleWidth: 1f);
                var v = UIKit.VStack(card.gameObject, 6f, 0, TextAnchor.MiddleCenter);
                v.padding = new RectOffset(10, 10, 12, 10);
                v.childForceExpandWidth = false;
                var dot = UIKit.MakeCircle(card.transform, Theme.Hex(o.Color), "Color");
                UIKit.FixedSize(dot.gameObject, 62f, 62f);
                UIKit.AddShadow(dot, new Color(0f, 0f, 0f, 0.4f), 3f);
                var name = UIKit.MakeBold(card.transform, o.Name, 25, on ? Theme.GoldLight : Theme.Text, TextAnchor.MiddleCenter);
                name.horizontalOverflow = HorizontalWrapMode.Wrap;
                UIKit.SetLayout(name.gameObject, minHeight: 62f, preferredHeight: 62f, preferredWidth: 220f);
                UIKit.MakeBold(card.transform, o.Cost > 0 ? ShortMoney(o.Cost) : "ücretsiz", 24, Theme.TextMuted, TextAnchor.MiddleCenter);
                card.raycastTarget = true;
                UIKit.AddButton(card, () =>
                {
                    if (part == TowerPart.Melodi)
                    {
                        float seconds = Sfx.Chime(index);
                        _scene?.Ring(seconds * 0.7f);
                    }
                    if (t.Choice(part) == index) return;
                    g.SetTowerPart(part, index);
                    if (part != TowerPart.Melodi) _scene?.Bump();
                });
            }

            // Ad ve maliyet
            var info = UIKit.MakeRow(panel, 14f, true);
            var nameButton = UIKit.MakeButton(info, g.TowerName, ButtonStyle.Dark, AskName, "tag", 108f, 30, "kulenin adını değiştir");
            UIKit.SetLayout(nameButton.gameObject, preferredWidth: 0f, flexibleWidth: 1.3f);
            var cost = UIKit.MakeTile(info, "coin", null, ShortMoney(g.TowerCost), "senin payın (yarısı belediyeden)", 108f, 36,
                g.State.money >= g.TowerCost ? Theme.Text : Theme.NegativeText);
            UIKit.SetLayout(cost.gameObject, preferredWidth: 0f, flexibleWidth: 1f);

            bool enough = g.State.money >= g.TowerCost;
            var ok = UIKit.MakeButton(panel, "TASARIMI ONAYLA", ButtonStyle.Gold, () => Modal.Confirm(Ui.OverlayLayer, "Tasarım tamam mı?",
                    g.TowerName + " böyle yapılacak. Kasandan " + Money.Format(g.TowerCost) + " çıkar, sonra tasarım değişmez.", "ONAYLA", ButtonStyle.Green,
                    Act(g.ApproveTower), "clock"), "check", 116f, 40,
                enough ? "sonra fabrikada çarklar dökülecek" : "kasan yetmiyor: biriktir, belediye bekler");
            UIKit.SetInteractable(ok, enough);
        }

        private static string ShortMoney(long v) =>
            v >= 1_000_000 ? (v % 1_000_000 == 0 ? (v / 1_000_000).ToString() : (v / 100_000 / 10.0).ToString("0.0").Replace('.', ',')) + " milyon" :
            v >= 1_000 ? (v / 1_000) + " bin" : Money.Format(v);

        private void AskName()
        {
            var g = Game;
            var ui = Ui;
            var modal = Modal.Open(ui.OverlayLayer, "Kulenin adı", "clock");
            UIKit.MakeLabel(modal.Body, "Haritada ve haberlerde bu isim görünecek.", 32, Theme.TextSoft, TextAnchor.MiddleCenter);
            var input = UIKit.MakeInput(modal.Body, g.Tower.name ?? "", ClockTower.DefaultName, ClockTower.MaxNameLength);
            var row = UIKit.MakeRow(modal.Body, 20f, true);
            var cancel = UIKit.MakeButton(row, "Vazgeç", ButtonStyle.Dark, modal.Close, null, 110f, 34);
            UIKit.EqualWidth(cancel);
            var ok = UIKit.MakeButton(row, "Tamam", ButtonStyle.Gold, () =>
            {
                string text = input.text;
                modal.Close();
                g.SetTowerName(text);
                ui.RefreshNow();
            }, "check", 110f, 34);
            UIKit.EqualWidth(ok);
        }

        // ------------------------------------------------------------------
        //  Döküm ve makine

        private void Casting(ScreenHost host)
        {
            const float height = 820f;
            var g = Game;
            var t = g.Tower;
            Square(host, MiniTower.Scene.Build, height);
            _scene.Build = 0.07f; // temel atıldı
            var panel = Panel(host, height);

            bool ready = g.CastingReady;
            var head = UIKit.MakeRow(panel, 16f);
            UIKit.MakeIcon(head, "gear", 64f, Theme.GoldLight);
            var col = UIKit.MakeColumn(head, 0f);
            UIKit.MakeBold(col, ready ? "MAKİNE KURULACAK" : "FABRİKADA DÖKÜM", 34, Theme.GoldLight);
            UIKit.MakeLabel(col, ready ? "Bütün parçalar soğudu. Çarkları millere tak, kolu çevir."
                : "Üç çark ve bir çan dökülecek. Günde " + ClockTower.MoldsPerDay + " kalıp, parça ertesi gün soğur.", 26, Theme.TextSoft)
                .horizontalOverflow = HorizontalWrapMode.Wrap;

            RectTransform row = null;
            for (int i = 0; i < ClockTower.CastCount; i++)
            {
                if (i % 2 == 0) row = UIKit.MakeRow(panel, 14f, true);
                CastCard(row, i);
            }

            if (ready)
                UIKit.MakeButton(panel, "MAKİNEYİ KUR", ButtonStyle.Gold, () => SceneGame.Open(Ui.OverlayLayer, "Kulenin Makinesi",
                    new MiniGears(t, Environment.TickCount), () => Ui.Report(g.FinishTowerMovement())), "gear", 116f, 42, "makine " + ClockTower.Accuracy(t.Stars));
            else
                UIKit.MakeWarning(panel, g.MoldsLeft > 0 ? "Bugün " + g.MoldsLeft + " kalıp boş." : "Bugünkü kalıplar dolu, metal soğuyor. Yarın devam.",
                    g.MoldsLeft > 0 ? Theme.PositiveText : Theme.TextSoft, g.MoldsLeft > 0 ? "check" : "calendar");
        }

        private void CastCard(RectTransform row, int piece)
        {
            var g = Game;
            var t = g.Tower;
            var card = UIKit.MakePanel(row, Theme.Shade, 28f, "Cast");
            UIKit.MakeOutline(card.transform, t.cast[piece] > 0 ? Theme.WithAlpha(Theme.Gold, 0.6f) : Theme.ShadeBorder, 28f);
            UIKit.SetLayout(card.gameObject, minHeight: 236f, preferredHeight: 236f, preferredWidth: 0f, flexibleWidth: 1f);
            var v = UIKit.VStack(card.gameObject, 8f, 18, TextAnchor.UpperLeft);
            v.childForceExpandHeight = false;
            var head = UIKit.MakeRow(card.transform, 12f);
            UIKit.MakeIcon(head, piece == MiniCast.BellPiece ? "music" : "gear", piece == 0 ? 62f : piece == 1 ? 52f : piece == 2 ? 42f : 52f,
                t.cast[piece] > 0 ? Theme.GoldLight : Theme.TextDim);
            var col = UIKit.MakeColumn(head, 2f);
            UIKit.MakeBold(col, ClockTower.CastNames[piece], 32, Theme.Text);
            if (t.cast[piece] > 0) UIKit.MakeStars(col, t.cast[piece], 3, 32f);
            else UIKit.MakeLabel(col, "metal " + Money.Format(ClockTower.CastCosts[piece]), 23, Theme.TextMuted);

            var can = g.CanCast(piece);
            bool redo = t.cast[piece] > 0;
            if (redo && t.castDay[piece] == g.State.day)
            {
                UIKit.MakeWarning(card.transform, "soğuyor, yarın hazır", Theme.TextSoft, "snow");
                return;
            }
            if (redo && t.cast[piece] >= 3)
            {
                UIKit.MakeWarning(card.transform, "kusursuz", Theme.PositiveText, "check");
                return;
            }
            var b = UIKit.MakeButton(card.transform, redo ? "YENİDEN DÖK" : "DÖK", redo ? ButtonStyle.Dark : ButtonStyle.Gold, () => Pour(piece), "gear", 92f, 30,
                can.Ok ? null : g.MoldsLeft <= 0 ? "bugün kalıp dolu" : "metal parası yok");
            UIKit.SetInteractable(b, can.Ok);
        }

        private void Pour(int piece)
        {
            var g = Game;
            var can = g.CanCast(piece);
            if (!can.Ok)
            {
                Ui.Report(can);
                return;
            }
            var cast = new MiniCast(piece, Environment.TickCount);
            SceneGame.Open(Ui.OverlayLayer, UIKit.TitleTr(ClockTower.CastNames[piece]) + " Dökümü", cast, () => Ui.Report(g.FinishCast(piece, cast.Stars)));
        }

        // ------------------------------------------------------------------
        //  İnşaat, açılış, çalışan kule

        private void Building(ScreenHost host)
        {
            const float height = 280f;
            var g = Game;
            var t = g.Tower;
            Square(host, MiniTower.Scene.Build, height);
            int total = ClockTower.BuildDays(t.choice), left = Mathf.Max(1, t.readyDay - g.State.day);
            _scene.Build = Mathf.Lerp(0.18f, 0.94f, Mathf.Clamp01((total - left) / (float)total + 0.12f));
            var panel = Panel(host, height);
            UIKit.MakeBold(panel, "KULE YÜKSELİYOR", 34, Theme.GoldLight);
            UIKit.MakeLabel(panel, left == 1 ? "Yarın bitiyor! Başkan açılış için dükkâna gelecek." : left + " gün sonra bitecek. İşçiler taşları diziyor, makine yukarı çekiliyor.", 30,
                Theme.TextSoft).horizontalOverflow = HorizontalWrapMode.Wrap;
            var bar = UIKit.MakeRow(panel, 8f, true);
            UIKit.SetLayout(bar.gameObject, minHeight: 26f, preferredHeight: 26f);
            for (int i = 0; i < total; i++)
            {
                var seg = UIKit.MakePanel(bar, i < total - left ? Theme.Gold : Theme.Well, 12f, "Day");
                UIKit.SetLayout(seg.gameObject, minHeight: 26f, preferredHeight: 26f, preferredWidth: 0f, flexibleWidth: 1f);
            }
        }

        private void Opening(ScreenHost host)
        {
            const float height = 220f;
            var g = Game;
            var h = Square(host, MiniTower.Scene.Opening, height, true);
            var scene = _scene;
            bool opened = false, cheered = false;
            var tick = h.Tick;
            h.Tick = () =>
            {
                tick();
                if (scene.Cut && !cheered)
                {
                    cheered = true;
                    Sfx.Play(Sfx.Kind.Applause, 0.9f);
                    Sfx.Chime(g.Tower.Choice(TowerPart.Melodi));
                }
                if (!scene.Done || opened) return;
                opened = true;
                Ui.Report(g.OpenTower());
            };
            var panel = Panel(host, height);
            UIKit.MakeBold(panel, "AÇILIŞ GÜNÜ", 36, Theme.GoldLight);
            UIKit.MakeLabel(panel, "Bütün şehir burada. Makası kurdele boyunca sürükle, kuleyi çalıştır!", 30, Theme.TextSoft).horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        private void Finished(ScreenHost host)
        {
            const float height = 420f;
            var g = Game;
            var t = g.Tower;
            var h = Square(host, MiniTower.Scene.Done, height);
            var scene = _scene;
            scene.Tapped = () => scene.Ring(Sfx.Chime(t.Choice(TowerPart.Melodi)) * 0.7f);
            var panel = Panel(host, height);
            UIKit.MakeBold(panel, UIKit.UpperTr(g.TowerName), 38, Theme.GoldLight);
            UIKit.MakeLabel(panel, "Açılış: " + Calendar.DateText(t.openedDay) + ". Kuleye dokun, " + ClockTower.Options[(int)TowerPart.Melodi][t.Choice(TowerPart.Melodi)].Name.ToLowerInvariant() + " çalsın.", 28,
                Theme.TextSoft).horizontalOverflow = HorizontalWrapMode.Wrap;
            var tiles = UIKit.MakeRow(panel, 14f, true);
            UIKit.MakeTile(tiles, "people", Theme.TextSoft, "+" + g.TowerCustomers, "müşteri / gün", 118f, 38, Theme.PositiveText);
            UIKit.MakeTile(tiles, "star", null, "+" + ClockTower.SundayReputation, "itibar / pazar", 118f, 38, Theme.PositiveText);
            UIKit.MakeTile(tiles, "gear", Theme.GoldLight, t.Stars + "/" + ClockTower.CastCount * 3, "makine yıldızı", 118f, 38);
            UIKit.MakeWarning(panel, "Makine " + ClockTower.Accuracy(t.Stars) + ".", Theme.TextSoft, "clock");
        }
    }
}
