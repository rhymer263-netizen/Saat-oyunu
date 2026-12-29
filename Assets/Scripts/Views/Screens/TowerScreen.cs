using System;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Saat kulesi (belediye başkanının görevi). Tasarım bütün ekranı kaplayan bir stüdyodur; sonrasında üstte meydan canlı durur,
    /// altta sıradaki iş: çan ve kadran, vinçle inşaat ve makine, açılış, biten kulenin bilgileri. Biten kule aynı stüdyoda yeniden
    /// süslenebilir (yapısı değişmez).
    /// </summary>
    public sealed class TowerScreen : ScreenView
    {
        private MiniTower _scene;
        private MiniTowerDesigner _studio;
        private string _sceneKey;
        private TowerState _redo;      // biten kulenin üstünde çalışılan taslak

        public TowerScreen(GameUI ui) : base(ui)
        {
        }

        public override string StateKey => "kule|" + Game.State.tower.stage + "|" + (_redo != null) + "|" + Game.Tower.Stars + "|" + Game.TowerWork;

        public override void OnShow()
        {
            _scene = null;
            _studio = null;
            _redo = null;
        }

        public override void Build(ScreenHost host)
        {
            var t = Game.Tower;
            switch (t.Stage)
            {
                case TowerStage.Design: Design(host); break;
                case TowerStage.Casting: Workshop(host); break;
                case TowerStage.Building: Building(host); break;
                case TowerStage.Opening: Opening(host); break;
                case TowerStage.Done:
                    if (_redo != null) Design(host);
                    else Finished(host);
                    break;
                default:
                {
                    Square(host, MiniTower.Scene.Site, 260f);
                    var panel = Panel(host, 260f);
                    UIKit.MakeLabel(panel, "Meydan boş. Belediye başkanı bir gün dükkânına uğrayabilir.", 32, Theme.TextSoft);
                    break;
                }
            }
            var row = MiniRowLeft(host);
            if (_redo != null) BackChip(row, "Vazgeç", () => EndRedo());
            else BackChip(row, "Harita", () => Ui.GoTo(GameUI.Place.Map));
            if (t.Stage != TowerStage.Design && _redo == null) MiniChip(host, true, "clock", t.Started ? Game.TowerName : "Meydan", Theme.Gold);
        }

        // ------------------------------------------------------------------
        //  Meydan

        private MiniHost Square(ScreenHost host, MiniTower.Scene mode, float panelHeight, bool drag = false)
        {
            var t = Game.Tower;
            string key = mode + "|" + t.stage + "|" + t.Stars;
            if (_scene == null || _sceneKey != key)
            {
                _scene = new MiniTower(t, mode, Environment.TickCount);
                _sceneKey = key;
            }
            var scene = _scene;
            SetClock(scene);
            scene.TopInset = host.MiniRowTop * MiniPlay.AreaWidth / SafeAreaFitter.ReferenceWidth; // tepesi üst çubuğun altında kalmasın
            var h = MiniHost.Create(SceneArea(host, panelHeight - 24f), scene, MiniPlay.AreaWidth, 860f, 1900f, true, drag);
            h.Tick = () => SetClock(scene);
            return h;
        }

        private static RectTransform SceneArea(ScreenHost host, float below)
        {
            var sky = UIKit.MakeImage(host.Root, null, Theme.Sea, "Sky");
            UIKit.Stretch(sky.rectTransform);
            var area = UIKit.MakeRect("Square", host.Root);
            UIKit.Stretch(area, 0f, 0f, 0f, below);
            return area;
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
            const float height = 172f;
            var g = Game;
            bool redo = _redo != null;
            var t = _redo ?? g.Tower;
            if (_studio == null) _studio = new MiniTowerDesigner(t, Environment.TickCount, redo);
            var studio = _studio;
            studio.TopInset = (host.MiniRowBottom + 6f) * MiniPlay.AreaWidth / SafeAreaFitter.ReferenceWidth;
            studio.Title = g.TowerName;
            studio.Budget = g.State.money;
            var stage = MiniHost.Create(SceneArea(host, height), studio, MiniPlay.AreaWidth, 1200f, 2300f);
            void SetTime()
            {
                var now = DateTime.Now;
                studio.Hour = now.Hour + now.Minute / 60f;
                studio.Minute = now.Minute;
            }
            SetTime();
            stage.Tick = SetTime;

            var panel = Panel(host, height);
            var slot = UIKit.MakeColumn(panel, 0f);
            void Approve()
            {
                UIKit.Clear(slot);
                if (redo)
                {
                    long price = studio.Price(t.choice);
                    bool changed = !System.Linq.Enumerable.SequenceEqual(t.choice, g.Tower.choice);
                    var done = UIKit.MakeButton(slot, "YENİ SÜSLERİ TAK", ButtonStyle.Gold, () =>
                    {
                        var result = g.RedecorateTower(t.choice);
                        Ui.Report(result);
                        if (result.Ok) EndRedo();
                    }, "check", 116f, 40, !changed ? "yukarıdan bir şey değiştir" : price > g.State.money ? "kasan yetmiyor" : price > 0 ? Money.Format(price) + " kasandan çıkar" : "ücretsiz");
                    UIKit.SetInteractable(done, changed && price <= g.State.money);
                    return;
                }
                bool enough = g.State.money >= g.TowerCost;
                var ok = UIKit.MakeButton(slot, "TASARIMI ONAYLA", ButtonStyle.Gold, () => Modal.Confirm(Ui.OverlayLayer, "Tasarım tamam mı?",
                        g.TowerName + " böyle yapılacak. Kasandan " + Money.Format(g.TowerCost) + " çıkar, sonra tasarım değişmez.", "ONAYLA", ButtonStyle.Green,
                        Act(g.ApproveTower), "clock"), "check", 116f, 40,
                    enough ? "masrafın yarısı belediyeden" : "kasan yetmiyor: biriktir, belediye bekler");
                UIKit.SetInteractable(ok, enough);
            }
            Approve();
            studio.Picked = (part, option) =>
            {
                if (redo) t.choice[(int)part] = option;
                else g.SetTowerPart(part, option);
                if (part == TowerPart.Melodi && option != ClockTower.OwnTune) studio.Ring(Sfx.Chime(option) * 0.7f);
                if (slot != null) Approve();
            };
            studio.Compose = () =>
            {
                var tune = new MiniTune(g.Tower.tune, Environment.TickCount);
                SceneGame.Open(Ui.OverlayLayer, "Kendi Besten", tune, () =>
                {
                    g.SetTowerTune(tune.Tune);
                    t.tune = g.Tower.tune;
                    studio.Ring(Sfx.Chime(t) * 0.7f);
                });
            };
            studio.Rename = AskName;
        }

        /// <summary>Biten kuleyi yeniden süslemeye başla: seçimler taslakta kalır, onaylanınca ödenir.</summary>
        private void StartRedo()
        {
            var t = Game.Tower;
            _redo = new TowerState { stage = t.stage, flow = t.flow, name = t.name, tune = t.tune, choice = (int[])t.choice.Clone(), cast = (int[])t.cast.Clone() };
            _studio = null;
            Ui.RefreshNow();
        }

        private void EndRedo()
        {
            _redo = null;
            _studio = null;
            _scene = null;
            Ui.RefreshNow();
        }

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
        //  Çan ve kadran

        private void Workshop(ScreenHost host)
        {
            const float height = 560f;
            Square(host, MiniTower.Scene.Site, height);
            var panel = Panel(host, height);
            UIKit.MakeBold(panel, "ATÖLYE İŞLERİ", 36, Theme.GoldLight, TextAnchor.MiddleCenter);
            UIKit.MakeLabel(panel, "Temel atıldı. İkisi de bitince vinç gelir.", 28, Theme.TextSoft, TextAnchor.MiddleCenter);
            var row = UIKit.MakeRow(panel, 20f, true);
            JobCard(row, TowerJob.Can, "Kule Çanı", "Kule/bell", "ÇANI DÖK");
            JobCard(row, TowerJob.Kadran, "Kadran", "Kule/dial" + Game.Tower.Choice(TowerPart.Kadran), "BİRLEŞTİR");
        }

        private void JobCard(RectTransform row, TowerJob job, string title, string art, string action)
        {
            int stars = Game.Tower.StarsOf(job);
            var card = UIKit.MakePanel(row, Theme.Shade, 28f, "Job");
            UIKit.MakeOutline(card.transform, stars > 0 ? Theme.WithAlpha(Theme.Gold, 0.6f) : Theme.ShadeBorder, 28f);
            UIKit.SetLayout(card.gameObject, minHeight: 380f, preferredHeight: 380f, preferredWidth: 0f, flexibleWidth: 1f);
            var v = UIKit.VStack(card.gameObject, 10f, 18, TextAnchor.UpperCenter);
            v.childForceExpandHeight = false;
            var holder = UIKit.MakeRect("Picture", card.transform);
            UIKit.SetLayout(holder.gameObject, minHeight: 184f, preferredHeight: 184f);
            var picture = UIKit.MakeArt(holder, art);
            picture.preserveAspect = true;
            UIKit.Stretch(picture.rectTransform);
            UIKit.MakeBold(card.transform, title, 32, Theme.Text, TextAnchor.MiddleCenter);
            if (stars > 0)
            {
                var line = UIKit.MakeRow(card.transform, 0f);
                UIKit.SetLayout(line.gameObject, minHeight: 92f, preferredHeight: 92f);
                line.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
                UIKit.MakeStars(line, stars, 3, 54f);
                return;
            }
            UIKit.MakeButton(card.transform, action, ButtonStyle.Gold, () => Work(job), "gear", 92f, 32);
        }

        private void Work(TowerJob job)
        {
            var g = Game;
            var can = g.CanDoTowerJob(job);
            if (!can.Ok)
            {
                Ui.Report(can);
                return;
            }
            var t = g.Tower;
            int seed = Environment.TickCount;
            MiniPlay play = job == TowerJob.Can ? new MiniCast(seed) : job == TowerJob.Kadran ? (MiniPlay)new MiniDial(t, seed)
                : job == TowerJob.Insaat ? new MiniCrane(t, seed) : new MiniMachine(t, seed);
            SceneGame.OpenScored(Ui.OverlayLayer, ClockTower.JobNames[(int)job], play,
                score => g.FinishTowerJob(job, MinigameFrame.StarsOf(score)), Ui.RefreshNow);
        }

        // ------------------------------------------------------------------
        //  İnşaat, açılış, çalışan kule

        private void Building(ScreenHost host)
        {
            var g = Game;
            var t = g.Tower;
            bool crane = g.TowerJobReady(TowerJob.Insaat), machine = g.TowerJobReady(TowerJob.Makine);
            float height = crane || machine ? 330f : 230f;
            Square(host, MiniTower.Scene.Site, height);
            var panel = Panel(host, height);
            UIKit.MakeBold(panel, crane ? "VİNÇ MEYDANDA" : machine ? "KULE DİKİLDİ" : t.StarsOf(TowerJob.Makine) > 0 ? "YARIN AÇILIŞ" : "VİNÇ YOLDA", 36, Theme.GoldLight, TextAnchor.MiddleCenter);
            UIKit.MakeLabel(panel, crane ? "Parçalar hazır. Kuleyi kat kat sen dizeceksin." : machine ? "Şimdi içine gir: çarkları diz, ağırlığı kur, sarkacı ayarla."
                : t.StarsOf(TowerJob.Makine) > 0 ? "Kulenin üstü örtüldü. Yarın bütün şehir meydanda." : "Çan ve kadran hazır. Vinç yarın sabah meydanda.", 30,
                Theme.TextSoft, TextAnchor.MiddleCenter).horizontalOverflow = HorizontalWrapMode.Wrap;
            if (crane) UIKit.MakeButton(panel, "KULEYİ DİZ", ButtonStyle.Gold, () => Work(TowerJob.Insaat), "check", 116f, 42);
            if (machine) UIKit.MakeButton(panel, "MAKİNEYİ KUR", ButtonStyle.Gold, () => Work(TowerJob.Makine), "gear", 116f, 42);
        }

        private void Opening(ScreenHost host)
        {
            const float height = 190f;
            var g = Game;
            var h = Square(host, MiniTower.Scene.Opening, height, true);
            var scene = _scene;
            bool opened = false, cheered = false;
            var tick = h.Tick;
            h.Tick = () =>
            {
                tick();
                if (scene.Lit && !cheered)
                {
                    cheered = true;
                    Sfx.Play(Sfx.Kind.Applause, 0.9f);
                    scene.Ring(Mathf.Min(7f, Sfx.Chime(g.Tower) * 0.8f));
                }
                if (!scene.Done || opened) return;
                opened = true;
                Ui.Report(g.OpenTower());
            };
            var panel = Panel(host, height);
            UIKit.MakeBold(panel, "AÇILIŞ GÜNÜ", 38, Theme.GoldLight, TextAnchor.MiddleCenter);
            UIKit.MakeLabel(panel, "Bütün şehir burada. İpi aşağı çek, örtüyü indir!", 30, Theme.TextSoft, TextAnchor.MiddleCenter);
        }

        private void Finished(ScreenHost host)
        {
            const float height = 474f;
            var g = Game;
            var t = g.Tower;
            Square(host, MiniTower.Scene.Done, height);
            var scene = _scene;
            scene.Tapped = () => scene.Ring(Sfx.Chime(t) * 0.7f);
            var panel = Panel(host, height);
            UIKit.MakeBold(panel, UIKit.UpperTr(g.TowerName), 38, Theme.GoldLight, TextAnchor.MiddleCenter);
            UIKit.MakeLabel(panel, "Açılış: " + Calendar.DateText(t.openedDay) + ". Kuleye dokun, çalsın.", 28, Theme.TextSoft, TextAnchor.MiddleCenter);
            var tiles = UIKit.MakeRow(panel, 14f, true);
            UIKit.MakeTile(tiles, "people", Theme.TextSoft, "+" + g.TowerCustomers, "müşteri / gün", 118f, 38, Theme.PositiveText);
            UIKit.MakeTile(tiles, "star", null, "+" + ClockTower.SundayReputation, "itibar / pazar", 118f, 38, Theme.PositiveText);
            UIKit.MakeTile(tiles, "gear", Theme.GoldLight, t.Stars + "/" + ClockTower.JobCount * 3, "ustalık yıldızı", 118f, 38);
            UIKit.MakeButton(panel, "KULEYİ SÜSLE", ButtonStyle.Gold, StartRedo, "star", 104f, 36, "renk, cephe, gece ışığı, meydan, melodi");
            UIKit.MakeLabel(panel, "Makine " + ClockTower.Accuracy(t.Stars) + ".", 26, Theme.TextMuted, TextAnchor.MiddleCenter);
        }
    }
}
