using System;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Bakım atölyesi penceresi: vitrindeki saatler, servis rafındaki müşteri saatleri ve dedenin saati için ortak.
    /// Her kusur için KENDİN YAP (mini oyun, malzeme harcar) ya da USTAYA VER; aleti yoksa alet kutusu. Malzeme için
    /// toptancıya gidilirse "BAKIMA DÖN" pencerenin açıldığı ekrana döner ve pencere yeniden açılır.
    /// </summary>
    public static class RepairWorkshop
    {
        private static int _pendingId;
        private static GameUI.Place _pendingPlace;

        /// <summary>Bu ekrana dönülünce yeniden açılacak saat (0: yok).</summary>
        public static int PendingId(GameUI.Place place) => _pendingPlace == place ? _pendingId : 0;

        /// <summary>Ekranın AfterLayout'unda çağrılır: toptancıdan dönüldüyse pencereyi yeniden açar.</summary>
        public static void ResumeOn(GameUI ui, GameUI.Place place)
        {
            if (_pendingId == 0 || _pendingPlace != place) return;
            int id = _pendingId;
            _pendingId = 0;
            Open(ui, id, place);
        }

        /// <summary>Toptancıdaki "BAKIMA DÖN": saatin açıldığı ekrana dön, pencere yeniden açılsın.</summary>
        public static void Return(GameUI ui, int watchId, GameUI.Place place)
        {
            _pendingId = watchId;
            _pendingPlace = place;
            ui.GoTo(place);
        }

        /// <summary>Bakım penceresini aç. from: pencerenin açıldığı ekran (toptancıdan dönüş için).</summary>
        public static void Open(GameUI ui, int watchId, GameUI.Place from)
        {
            var g = ui.Game;
            var watch = g.FindWorkbenchWatch(watchId);
            if (watch == null || watch.defects == 0) return;
            var job = g.ServiceJobOf(watchId);
            bool heirloom = g.HeirloomWatch == watch;
            var modal = Modal.Open(ui.OverlayLayer, heirloom ? "Dedenin Saati" : job != null ? "Servis Bakımı" : "Bakım Atölyesi", "wrench");

            var head = UIKit.MakeRow(modal.Body, 20f);
            var icon = WatchIcon.Create(head, watch.Model, 110f, watch.defects);
            UIKit.FixedSize(icon.gameObject, 110f, 110f * WatchIcon.Aspect);
            var col = UIKit.MakeColumn(head, 2f);
            UIKit.MakeBold(col, watch.Model.FullName, 34, Theme.Text);
            string sub;
            if (job != null)
                sub = job.name + " bekliyor: teslim " + Services.DueText(job.dueDay, g.State.day) + ", ücret " + Money.Format(job.fee) +
                      ". İyi işe bahşiş verir.";
            else if (heirloom)
                sub = "Seri no " + Heirloom.Serial + ". Yıllar sonra yeniden tıkırdasın!";
            else
                sub = "Şu anki değeri " + Money.Format(watch.MarketValue) + ", bakımdan sonra " + Money.Format(watch.RepairedValue) + ".";
            var subLabel = UIKit.MakeLabel(col, sub, 26, Theme.TextMuted);
            subLabel.horizontalOverflow = HorizontalWrapMode.Wrap;

            foreach (var r in Repairs.All)
            {
                if (!watch.HasDefect(r.Defect)) continue;
                var defect = r.Defect;
                long cost = ShopGame.RepairCost(watch, defect);
                bool afford = g.State.money >= cost;
                var card = UIKit.MakeCard(modal.Body, Theme.Shade, 20, 10);
                var row = UIKit.MakeRow(card, 16f);
                UIKit.MakeIcon(row, r.Icon, 54f, Theme.GoldLight);
                var c = UIKit.MakeColumn(row, 0f);
                bool broken = defect == WatchDefect.Bozuk;
                var fault = Faults.Of(watch);
                UIKit.MakeBold(c, (broken ? Faults.Name(fault) : r.Name) + "  ·  " + (broken ? Faults.Trouble(fault) : r.DefectName) + "  ·  " + Money.Format(cost), 30, Theme.Text);
                var d = UIKit.MakeLabel(c, broken ? Faults.Text(fault) : r.Description, 26, Theme.TextSoft);
                d.horizontalOverflow = HorizontalWrapMode.Wrap;

                if (!g.CanDoRepair(defect))
                {
                    ToolOffer(ui, card, modal, watchId, from, Repairs.ToolFor(defect));
                    continue;
                }

                int stock = g.SuppliesFor(watch, defect);
                int grade = Repairs.SupplyGrade(watch.Model);
                var buttons = UIKit.MakeRow(card, 16f, true);
                var self = stock > 0
                    ? UIKit.MakeButton(buttons, "KENDİN YAP", ButtonStyle.Gold, () => StartMinigame(ui, modal, watchId, from, defect),
                        "hammer", 80f, 28, "malzeme: " + stock + " adet")
                    : UIKit.MakeButton(buttons, "MALZEME YOK", ButtonStyle.Dark, () =>
                        {
                            modal.Close();
                            SupplierScreen.OpenForRepair(ui, defect, grade, watchId, from);
                        }, "truck", 80f, 28,
                        Repairs.SupplyGradeName(grade).ToLowerInvariant() + " " + Repairs.SupplyShortName(defect) + " · hemen al");
                UIKit.EqualWidth(self);
                if (stock > 0) Tutorial.Tag(self, "repair.self");
                var master = UIKit.MakeButton(buttons, "USTAYA VER", ButtonStyle.Dark, () => DoRepair(ui, modal, watchId, from,
                    () => g.Repair(watchId, defect)), "wrench", 80f, 28, "anında, bonussuz");
                UIKit.EqualWidth(master);
                UIKit.SetInteractable(master, afford);
            }

            if (Repairs.Names(g.RepairableMask(watch)).Contains(","))
            {
                long all = g.RepairableCost(watch);
                var b = UIKit.MakeButton(modal.Body, "HEPSİNİ USTAYA VER  ·  " + Money.Format(all), ButtonStyle.Green,
                    () => DoRepair(ui, modal, watchId, from, () => g.RepairAll(watchId)), "sparkle", 96f, 32);
                UIKit.SetInteractable(b, g.State.money >= all);
            }
            if (job != null)
                UIKit.MakeWarning(modal.Body, "Kendin yaparsan malzeme parası kadar masraf eder; iyi iş (4+ ustalık) müşteriden bahşiş getirir.",
                    Theme.TextMuted, "info");
            UIKit.MakeButton(modal.Body, "Kapat", ButtonStyle.Dark, modal.Close, "x", 96f, 34);
            Tutorial.Offer("repair", TutorialStep.Tap("repair.self",
                "Kendin yap, para cebinde kalsın"));
        }

        /// <summary>Aleti olmayan bakım: aleti satın alma kutusu (tecrübe yetmiyorsa kilitli, ilerlemesiyle).</summary>
        private static void ToolOffer(GameUI ui, RectTransform card, Modal modal, int watchId, GameUI.Place from, ToolDef tool)
        {
            var g = ui.Game;
            bool unlocked = g.ToolUnlocked(tool);
            var box = UIKit.MakePanel(card, Theme.WithAlpha(unlocked ? Theme.Warning : Theme.Shade, unlocked ? 0.16f : 0.9f), 20f, "Tool");
            var h = UIKit.HStack(box.gameObject, 14f, 0, TextAnchor.MiddleLeft);
            h.padding = new RectOffset(18, 12, 12, 12);
            h.childControlHeight = true;
            h.childForceExpandHeight = false;
            h.childForceExpandWidth = false;
            UIKit.MakeIcon(box.transform, unlocked ? tool.Icon : "lock", 48f, unlocked ? Theme.Warning : Theme.TextDim);
            string text = "<b>Alet gerekli: " + tool.Name + "</b>  ·  " + Money.Format(tool.Cost) + "\n" +
                          (unlocked ? tool.Description : "Kilitli. Önce " + g.ToolNeedText(tool) + " yap.");
            var t = UIKit.MakeLabel(box.transform, text, 24, Theme.TextSoft);
            t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.SetLayout(t.gameObject, flexibleWidth: 1f);
            if (!unlocked)
            {
                SupplierScreen.NeedBars(g, card, tool);
                return;
            }
            var buy = UIKit.MakeButton(box.transform, "ALETİ AL", ButtonStyle.Gold, () =>
            {
                modal.Close();
                ui.Report(g.BuyTool(tool.Id));
                Open(ui, watchId, from);
            }, null, 76f, 28);
            UIKit.SetLayout(buy.gameObject, minWidth: 190f, preferredWidth: 190f, minHeight: 76f, preferredHeight: 76f);
            UIKit.SetInteractable(buy, g.CanBuyTool(tool.Id).Ok);
        }

        private static void DoRepair(GameUI ui, Modal modal, int watchId, GameUI.Place from, Func<ActionResult> action)
        {
            modal.Close();
            var result = action();
            ui.Report(result);
            AfterRepair(ui, watchId, from, result.Ok);
        }

        /// <summary>Bakım bitince: kusur kaldıysa pencere yeniden açılır; dedenin saati tamamlandıysa son kartı gelir.</summary>
        private static void AfterRepair(GameUI ui, int watchId, GameUI.Place from, bool reopen)
        {
            var g = ui.Game;
            if (g.HeirloomEndingPending)
            {
                HeirloomEnding.Show(ui);
                return;
            }
            var watch = g.FindWorkbenchWatch(watchId);
            if (reopen && watch != null && watch.defects != 0) Open(ui, watchId, from);
        }

        /// <summary>Bakımı kendin yap: mini oyun açılır, puanına göre saat değer kazanır (bozukta kötü iş tamiri tutturmaz).</summary>
        private static void StartMinigame(GameUI ui, Modal modal, int watchId, GameUI.Place from, WatchDefect defect)
        {
            var g = ui.Game;
            var check = g.CanRepair(watchId, defect, true);
            if (!check.Ok)
            {
                ui.Report(check);
                return;
            }
            modal.Close();
            var watch = g.FindWorkbenchWatch(watchId);
            RepairMinigame.Open(ui.OverlayLayer, watch, defect, score => g.Repair(watchId, defect, score),
                () => AfterRepair(ui, watchId, from, true), Contests.RepairHardness(g.State.rareTools), null, false);
        }
    }

    /// <summary>Dedenin saati onarılınca bir kez gösterilen son kartı.</summary>
    public static class HeirloomEnding
    {
        public static bool IsOpen { get; private set; }

        /// <summary>Görevin son kartı. replay: koleksiyon duvarından hikâyeyi yeniden okumak için.</summary>
        public static void Show(GameUI ui, bool replay = false)
        {
            var g = ui.Game;
            if (IsOpen || !(replay ? g.HeirloomDone : g.HeirloomEndingPending)) return;
            if (!replay) g.MarkHeirloomEndingSeen();
            IsOpen = true;
            var modal = Modal.Open(ui.OverlayLayer, Heirloom.EndingTitle, "clock", false);
            var w = g.HeirloomWatch;
            if (w != null)
            {
                var row = UIKit.MakeRow(modal.Body, 20f);
                var icon = WatchIcon.Create(row, w.Model, 150f, 0);
                UIKit.FixedSize(icon.gameObject, 150f, 150f * WatchIcon.Aspect);
                var col = UIKit.MakeColumn(row, 4f);
                UIKit.MakeBold(col, w.Model.FullName, 36, Theme.GoldLight);
                UIKit.MakeLabel(col, "Seri no " + Heirloom.Serial + "  ·  müze duvarının başköşesinde", 24, Theme.TextMuted);
                UIKit.MakeLabel(col, "İtibar +" + Heirloom.Reputation + "  ·  prestij +" + Heirloom.Prestige, 26, Theme.PositiveText, TextAnchor.MiddleLeft,
                    FontStyle.Bold);
            }
            foreach (string p in Heirloom.EndingParagraphs)
            {
                var t = UIKit.MakeLabel(modal.Body, p, 30, Theme.TextSoft);
                t.horizontalOverflow = HorizontalWrapMode.Wrap;
            }
            UIKit.MakeButton(modal.Body, replay ? "KAPAT" : "DÜKKÂNA DEVAM", ButtonStyle.Gold, () =>
            {
                IsOpen = false;
                modal.Close();
                ui.RefreshNow();
            }, "shop", 110f, 40);
        }
    }

    /// <summary>Dedenin defterindeki ipucu: bit pazarında Kerem'e, fuarda Rüştü Bey'e dedenin saatini sorma kartı.</summary>
    public static class HeirloomClue
    {
        public static void Card(GameUI ui, RectTransform list, string name, string role, string prompt, bool canAsk,
            Func<ActionResult> ask)
        {
            var card = UIKit.MakeCard(list, Theme.Cream, 26, 12f, false);
            UIKit.MakeOutline(card, Theme.CreamBorder, Theme.CardRadius);
            var head = UIKit.MakeRow(card, 14f);
            UIKit.MakeIcon(head, "doc", 52f, Theme.Ink);
            var col = UIKit.MakeColumn(head, 0f, 1f);
            UIKit.MakeBold(col, "DEDENİN DEFTERİ  ·  " + UIKit.UpperTr(name), 26, Theme.Ink);
            UIKit.MakeLabel(col, role, 22, Theme.InkMuted);
            UIKit.MakeLabel(card, prompt, 26, Theme.Ink).horizontalOverflow = HorizontalWrapMode.Wrap;
            var b = UIKit.MakeButton(card, "DEDENİN SAATİNİ SOR", ButtonStyle.Gold, () => Ask(ui, name, ask), "chat", 100f, 32);
            UIKit.SetInteractable(b, canAsk);
        }

        private static void Ask(GameUI ui, string name, Func<ActionResult> ask)
        {
            var r = ask();
            if (!r.Ok)
            {
                ui.Report(r);
                return;
            }
            var modal = Modal.Open(ui.OverlayLayer, name, "chat");
            UIKit.MakeLabel(modal.Body, r.Message, 30, Theme.TextSoft).horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.MakeWarning(modal.Body, "Deftere not edildi. Sıradaki: " + Heirloom.StepTitle(ui.Game.HeirloomStage) + ".",
                Theme.GoldLight, "doc");
            UIKit.MakeButton(modal.Body, "SAĞ OL", ButtonStyle.Gold, modal.Close, "check", 100f, 36);
        }
    }
}
