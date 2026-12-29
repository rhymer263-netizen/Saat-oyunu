using System;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Hikmet Usta'nın atölyesi (ayda bir sabah). Üstte canlı tezgâh, altta sırayla teşhis (üç muayeneden ikisi), tamir ve
    /// çıraklık defterine basılan mühür.
    /// </summary>
    public sealed class MasterScreen : ScreenView
    {
        private const float PanelHeight = 560f;

        private MiniMaster _scene;
        private int _sceneDay = -1;
        private string _found = "";     // son muayenede görülen
        private int _stars = -1;        // bu ziyarette biten sınav (-1: bitmedi)
        private RareTool _gift;

        public MasterScreen(GameUI ui) : base(ui)
        {
        }

        public override string StateKey => "usta|" + Game.State.examGuess + "|" + _stars;

        public override void OnShow()
        {
            _scene = null;
            _found = "";
            _stars = -1;
            _gift = null;
        }

        public override void Build(ScreenHost host)
        {
            var g = Game;
            var wall = UIKit.MakeImage(host.Root, null, Theme.Hex(0x55391F), "Wall");
            UIKit.Stretch(wall.rectTransform);
            bool open = g.MasterVisitToday || _stars >= 0;
            Workshop(host, open);

            var panel = UIKit.MakeBottomPanel(host.Root, 0f, PanelHeight, 32, 14f);
            if (_stars >= 0) Result(panel);
            else if (!open) Closed(panel);
            else if (g.ExamDiagnosed) Repair(panel);
            else Diagnose(panel);

            var row = MiniRowLeft(host);
            BackChip(row, "Dükkân", () => Ui.GoTo(GameUI.Place.Shop));
            MiniChip(host, true, "wrench", Contests.RankName(g.State.examsPassed), Theme.Gold);
        }

        private void Workshop(ScreenHost host, bool open)
        {
            var g = Game;
            if (_scene == null || _sceneDay != g.State.day)
            {
                _sceneDay = g.State.day;
                WatchDefect defect;
                var watch = g.ExamWatch(out defect);
                _scene = new MiniMaster(open ? watch.Model : null, defect, g.State.rareTools, g.State.examsPassed, Environment.TickCount);
                for (int i = 0; i < Contests.LookNames.Length; i++) if (open && g.ExamLooked((Contests.Look)i)) _scene.MarkSeen(i);
                _scene.Say(!open ? "Bugün kapalıyız evlat. Ben seni bulurum." : g.ExamDiagnosed ? "Hadi evlat, eline sağlık." : g.ExamStory);
            }
            var area = UIKit.MakeRect("Workshop", host.Root);
            UIKit.Stretch(area, 0f, 0f, 0f, PanelHeight - 24f);
            _scene.Top = host.MiniRowBottom / 1.059f + 40f;
            var scene = _scene;
            var h = MiniHost.Create(area, scene, MiniPlay.AreaWidth, 1000f, 1900f);
            h.Tick = () => SetClock(scene);
            SetClock(scene);
        }

        private static void SetClock(MiniMaster scene)
        {
            var now = DateTime.Now;
            scene.Second = now.Second + now.Millisecond / 1000f;
            scene.Minute = now.Minute + now.Second / 60f;
            scene.Hour = now.Hour % 12 + now.Minute / 60f;
        }

        private void Closed(RectTransform panel)
        {
            Head(panel, "wrench", "USTANIN TEZGÂHI", "Hikmet Usta ayda bir perşembe sabahı uğrar; günü takvimde yazar.");
            Rank(panel);
            Leave(panel);
        }

        private void Leave(RectTransform panel) =>
            UIKit.MakeButton(panel, "DÜKKÂNA DÖN", ButtonStyle.Gold, () => Ui.GoTo(GameUI.Place.Shop), "shop", 116f, 42);

        private static void Head(RectTransform panel, string icon, string title, string text)
        {
            var row = UIKit.MakeRow(panel, 16f);
            UIKit.MakeIcon(row, icon, 60f, Theme.GoldLight);
            var col = UIKit.MakeColumn(row, 0f);
            UIKit.MakeBold(col, title, 36, Theme.GoldLight);
            UIKit.MakeLabel(col, text, 26, Theme.TextSoft).horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        /// <summary>Defterdeki unvan ve sıradaki hediye.</summary>
        private void Rank(RectTransform panel)
        {
            var g = Game;
            int seals = g.State.examsPassed, next = Contests.SealsToNext(seals);
            var gift = g.NextExamReward;
            var tiles = UIKit.MakeRow(panel, 14f, true);
            var rank = UIKit.MakeTile(tiles, "doc", Theme.GoldLight, Contests.RankName(seals), next > 0 ? Contests.RankNames[Contests.Rank(seals) + 1] + " olmana " + next + " mühür" : "defterin en üst sayfası", 116f, 36, Theme.GoldLight);
            UIKit.SetLayout(rank.gameObject, preferredWidth: 0f, flexibleWidth: 1f);
            var tile = UIKit.MakeTile(tiles, gift.Icon, Theme.PositiveText, gift.Name, gift.Description, 116f, 25);
            UIKit.SetLayout(tile.gameObject, preferredWidth: 0f, flexibleWidth: 1.7f);
        }

        // ------------------------------------------------------------------
        //  Teşhis

        private void Diagnose(RectTransform panel)
        {
            var g = Game;
            int left = g.ExamLooksLeft;
            Head(panel, "search", "NESİ VAR BUNUN EVLAT?", _found.Length > 0 ? _found : "Saate " + Contests.ExamLooks + " kez bakabilirsin. Derdini bilirsen usta tamirde acele ettirmez.");

            var looks = UIKit.MakeRow(panel, 12f, true);
            for (int i = 0; i < Contests.LookNames.Length; i++)
            {
                int index = i;
                bool done = g.ExamLooked((Contests.Look)i);
                var b = UIKit.MakeButton(looks, Contests.LookNames[i], done ? ButtonStyle.Dark : ButtonStyle.Blue, () => Look(index), done ? "check" : Contests.LookIcons[i], 104f, 28);
                UIKit.SetLayout(b.gameObject, preferredWidth: 0f, flexibleWidth: 1f);
                UIKit.SetInteractable(b, done || left > 0);
            }
            UIKit.MakeBold(panel, left > 0 ? "Teşhisin (" + left + " bakış daha hakkın var):" : "Teşhisin:", 27, Theme.TextMuted);
            RectTransform row = null;
            for (int i = 0; i < Repairs.All.Count; i++)
            {
                if (i % 2 == 0) row = UIKit.MakeRow(panel, 12f, true);
                var r = Repairs.All[i];
                var b = UIKit.MakeButton(row, DefectName(r.Defect), ButtonStyle.Gold, () => Answer(r.Defect), r.Icon, 96f, 30);
                UIKit.SetLayout(b.gameObject, preferredWidth: 0f, flexibleWidth: 1f);
            }
        }

        private static string DefectName(WatchDefect d)
        {
            switch (d)
            {
                case WatchDefect.Kirli: return "Kir tutmuş";
                case WatchDefect.Cizik: return "Camı çizilmiş";
                case WatchDefect.KayisEski: return "Kayışı bitmiş";
                default: return "Makinesi bozuk";
            }
        }

        private void Look(int index)
        {
            bool first = !Game.ExamLooked((Contests.Look)index);
            var r = Game.ExamInspect((Contests.Look)index);
            if (!r.Ok)
            {
                Ui.Report(r);
                return;
            }
            _found = Contests.LookNames[index] + ": " + r.Message;
            if (_scene != null)
            {
                _scene.Look(index);
                if (first) _scene.Say(index == 0 ? "Kulağını iyice daya. Saat konuşur evlat." : index == 1 ? "Eğik tut, ışık yalan söylemez." : "Yokla bakalım, elin ne diyor?");
            }
            Ui.RefreshNow();
        }

        private void Answer(WatchDefect guess)
        {
            var g = Game;
            var r = g.ExamDiagnose(guess);
            if (!g.ExamDiagnosed)
            {
                Ui.Report(r);
                return;
            }
            WatchDefect defect;
            g.ExamWatch(out defect);
            Sfx.Play(g.ExamKnown ? Sfx.Kind.Star : Sfx.Kind.Buzz, 0.8f);
            if (_scene != null)
            {
                for (int i = 0; i < Contests.LookNames.Length; i++) _scene.MarkSeen(i);
                _scene.Say(g.ExamKnown ? "Bildin! İyi hekim önce dinler. Acele etme, rahat rahat yap." : "Yok evlat. " + DefectName(defect) + ", görmüyor musun?", g.ExamKnown ? "bigsmile" : "annoyed");
            }
            Ui.RefreshNow();
        }

        // ------------------------------------------------------------------
        //  Tamir

        private void Repair(RectTransform panel)
        {
            var g = Game;
            WatchDefect defect;
            var watch = g.ExamWatch(out defect);
            Head(panel, g.ExamKnown ? "check" : "warning", g.ExamKnown ? "TEŞHİS DOĞRU" : "TEŞHİS YANLIŞ",
                watch.Model.FullName + ": " + DefectName(defect).ToLowerInvariant() + ". " + (g.ExamKnown ? "Usta acele ettirmeyecek, 3 yıldız için süren uzadı." : "Usta kaşını kaldırdı: 3 yıldız için hızlı olman gerek."));
            Rank(panel);
            UIKit.MakeWarning(panel, "3 yıldız: mühür ve hediye.  2 yıldız: itibar +" + Contests.ExamGoodReputation + ".", Theme.TextSoft, "star");
            UIKit.MakeButton(panel, "TAMİRE BAŞLA", ButtonStyle.Green, Start, Repairs.Get(defect).Icon, 122f, 46, Faults.JobName(watch, defect));
        }

        private void Start()
        {
            var g = Game;
            WatchDefect defect;
            var watch = g.ExamWatch(out defect);
            var gift = g.NextExamReward;
            int stars = -1;
            RepairMinigame.Open(Ui.OverlayLayer, watch, defect, score =>
            {
                var r = g.FinishExam(score);
                stars = g.State.examStars;
                return ActionResult.Success(stars == 3 ? "Usta mührünü çıkarıyor…" : stars == 2 ? "Usta başını sallıyor: az daha hızlı olsan…" : "Usta gözlüğünü siliyor…");
            }, () =>
            {
                if (stars < 0) return;
                _stars = stars;
                _gift = stars == 3 ? gift : null;
                if (_scene != null)
                {
                    if (stars == 3) _scene.Pass(gift.Id);
                    _scene.Say(stars == 3 ? "Aferin evlat, eline sağlık! Bu mührü herkese basmam." : stars == 2 ? "Fena değil. Ama elin biraz daha hızlanmalı." : "Daha çok çalışman lazım. Gelecek ay yine uğrarım.",
                        stars == 3 ? "bigsmile" : stars == 2 ? "happy" : "neutral");
                }
                Ui.RefreshNow();
            }, Contests.HardnessOf(g.ExamKnown), "Sınav", false);
        }

        // ------------------------------------------------------------------
        //  Sonuç

        private void Result(RectTransform panel)
        {
            var g = Game;
            var stars = UIKit.MakeRow(panel, 16f);
            UIKit.MakeStars(stars, Mathf.Max(0, _stars), 3, 60f);
            UIKit.MakeBold(stars, _stars == 3 ? "MÜHÜR SENİN" : _stars == 2 ? "AZ KALDI" : "GELECEK AYA", 40, _stars == 3 ? Theme.GoldLight : Theme.TextWarm);
            if (_gift != null)
            {
                var row = UIKit.MakeRow(panel, 18f);
                UIKit.MakeIcon(row, _gift.Icon, 72f, Theme.PositiveText);
                var col = UIKit.MakeColumn(row, 0f);
                UIKit.MakeBold(col, _gift.Name, 32, Theme.PositiveText);
                UIKit.MakeLabel(col, _gift.Description, 26, Theme.TextSoft).horizontalOverflow = HorizontalWrapMode.Wrap;
            }
            else
                UIKit.MakeLabel(panel, _stars == 2 ? "Mühür için 3 yıldız gerekiyordu. İtibar +" + Contests.ExamGoodReputation + "." : "Mühür için 3 yıldız gerekiyordu. İtibar +" + Contests.ExamTryReputation + ".", 28, Theme.TextSoft)
                    .horizontalOverflow = HorizontalWrapMode.Wrap;
            Rank(panel);
            if (_stars == 3) UIKit.MakeWarning(panel, "İtibar +" + ShopGame.ExamPerfectReputation + ". Defterinde " + g.State.examsPassed + " mühür var.", Theme.PositiveText, "star");
            Leave(panel);
        }
    }
}
