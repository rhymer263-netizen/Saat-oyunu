using System;
using System.Collections.Generic;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Toptancının Atölye sekmesi: üstte Rıza Usta'nın eksik malzeme listesi ve aletler şeridi, ortada raf (dört malzeme,
    /// büyük çizimli kartlar), altta hediye paketi ve nadir aletler. Bir malzemeye dokununca kalite sekmeli satın alma
    /// penceresi açılır. Bakım penceresinden "MALZEME YOK" ile gelince o malzemenin penceresi saatin kalitesiyle açılır
    /// ve "BAKIMA DÖN" ile aynı saatin bakımına geri dönülür.
    /// </summary>
    public sealed partial class SupplierScreen
    {
        private const float MaterialCardHeight = 410f;
        private const int MaxQuantity = 99;

        private static readonly Color RackWood = Theme.Hex(0x2B1B11);
        private static readonly Color Plank = Theme.Hex(0x7A4E2C);
        private static readonly Color PlankTop = Theme.Hex(0x9C6A3F);
        private static readonly Color PlankShadow = new Color(0f, 0f, 0f, 0.45f);
        private static readonly Color Bin = Theme.Hex(0x3D2B1F);

        // Bakım penceresinden gelince açılacak malzeme ve kalitesi; dönülecek saat (0: yok)
        private static WatchDefect? _openSupply;
        private static int _openGrade;
        private static int _returnWatchId;
        private static GameUI.Place _returnPlace = GameUI.Place.Cabinet;

        // Her malzemede en son bakılan kalite (pencere yeniden açılınca oradan başlar)
        private static readonly int[] LastGrade = { -1, -1, -1, -1 };

        /// <summary>Bakım penceresinden: atölye rafına git, bu malzemenin penceresini saatin kalitesiyle aç.</summary>
        public static void OpenForRepair(GameUI ui, WatchDefect defect, int grade, int watchId, GameUI.Place from)
        {
            CurrentTab = Tab.Workshop;
            _openSupply = defect;
            _openGrade = grade;
            _returnWatchId = watchId;
            _returnPlace = from;
            ui.GoTo(GameUI.Place.Supplier);
        }

        public override void OnHide()
        {
            _openSupply = null;
            _returnWatchId = 0;
        }

        public override void AfterLayout(ScreenHost host)
        {
            if (!_openSupply.HasValue) return;
            var defect = _openSupply.Value;
            _openSupply = null;
            OpenMaterial(defect, _openGrade);
        }

        /// <summary>Bakımına dönülecek saat (hâlâ vitrinde, servis rafında ya da atölyede ve kusurluysa).</summary>
        private WatchItem ReturnWatch()
        {
            if (_returnWatchId == 0) return null;
            var w = Game.FindWorkbenchWatch(_returnWatchId);
            return w != null && w.defects != 0 ? w : null;
        }

        private void ReturnToRepair(Modal modal)
        {
            int id = _returnWatchId;
            _returnWatchId = 0;
            if (modal != null) modal.Close();
            RepairWorkshop.Return(Ui, id, _returnPlace);
        }

        private string WorkshopGreeting()
        {
            if (ReturnWatch() != null) return "Malzemeni al, saatin başına dön. Rafta ne lazımsa var!";
            if (Game.MissingSupplies().Count > 0)
                return "Vitrinindeki saatlere bakım lazım. Eksikleri listeye yazdım, istersen hepsini bir seferde al!";
            return "Kendi bakımını kendin yapana malzeme toptan! Ustaya verdiğin paranın yarısına gelir.";
        }

        // ------------------------------------------------------------------
        //  Sekme
        // ------------------------------------------------------------------

        private void BuildWorkshop(RectTransform list)
        {
            var missing = Game.MissingSupplies();
            var back = ReturnWatch();
            if (back != null) ReturnCard(list, back);
            if (missing.Count > 0) ShoppingList(list, missing);

            Section(list, "Aletler");
            var tools = UIKit.MakeRow(list, 14f, true);
            foreach (var tool in Repairs.Tools) ToolChip(tools, tool);

            Section(list, "Malzeme rafı");
            Rack(list, missing);
            UIKit.MakeWarning(list, "Kendin yaparken saatin sınıfına uygun malzeme harcanır: markasız saate basit, lükse lüks. " +
                                    "Ustaya verince malzeme gerekmez ama pahalıdır.", Theme.TextMuted, "info");

            Section(list, "Hediye paketi");
            GiftBoxCard(list);

            Section(list, "Nadir aletler");
            RareToolsCard(list);
        }

        /// <summary>Bakım penceresinden gelindiyse: o saate geri dönüş kartı.</summary>
        private void ReturnCard(RectTransform list, WatchItem watch)
        {
            var card = UIKit.MakeCard(list, Theme.WithAlpha(Theme.Positive, 0.16f), 22, 14);
            UIKit.MakeOutline(card.transform, Theme.WithAlpha(Theme.Positive, 0.7f), Theme.CardRadius);
            var row = UIKit.MakeRow(card, 18f);
            var icon = WatchIcon.Create(row, watch.Model, 76f, watch.defects);
            UIKit.FixedSize(icon.gameObject, 76f, 76f * WatchIcon.Aspect);
            var col = UIKit.MakeColumn(row, 2f, 1f);
            UIKit.MakeLabel(col, watch.Model.FullName, 30, Theme.Text, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.MakeLabel(col, "Bakım bekliyor: " + Repairs.Names(watch.defects), 24, Theme.TextMuted);
            UIKit.MakeButton(card, "BAKIMA DÖN", ButtonStyle.Green, () => ReturnToRepair(null), "wrench", 90f, 32,
                "kaldığın yerden devam et");
        }

        /// <summary>Rıza Usta'nın listesi: vitrindeki kusurlu saatler için eksik malzemeler, tek tuşla hepsi.</summary>
        private void ShoppingList(RectTransform list, List<SupplyNeed> missing)
        {
            var g = Game;
            long cost = 0;
            int count = 0;
            foreach (var n in missing)
            {
                cost += n.Cost;
                count += n.Count;
            }
            int watches = 0;
            foreach (var w in g.State.inventory)
                if (g.RepairableMask(w) != 0) watches++;

            var paper = UIKit.MakePaper(list, 30, 8);
            var head = UIKit.MakeRow(paper, 12f);
            UIKit.MakeIcon(head, "doc", 42f, Theme.InkMuted);
            UIKit.MakeBold(head, VendorName + "'nın listesi", 32, Theme.Ink);
            UIKit.MakeLabel(paper, "Vitrininde bakım bekleyen " + watches + " saat var. Eksik malzeme:", 26, Theme.InkMuted);
            const int MaxLines = 5;
            for (int i = 0; i < missing.Count; i++)
            {
                if (i == MaxLines)
                {
                    UIKit.MakeLabel(paper, "… ve " + (missing.Count - MaxLines) + " kalem daha", 24, Theme.InkMuted);
                    break;
                }
                var n = missing[i];
                var row = UIKit.MakeRow(paper, 12f);
                var dot = UIKit.MakeCircle(row, Theme.TierColor((WatchTier)n.Grade), "Grade");
                UIKit.FixedSize(dot.gameObject, 24f, 24f);
                var name = UIKit.MakeBold(row, n.ShortText, 28, Theme.Ink);
                UIKit.SetLayout(name.gameObject, flexibleWidth: 1f);
                UIKit.MakeBold(row, Money.Format(n.Cost), 26, Theme.InkMuted, TextAnchor.MiddleRight);
            }
            UIKit.MakeSpacer(paper, 4f);
            var buy = UIKit.MakeButton(paper, "HEPSİNİ AL  ·  " + Money.Format(cost), ButtonStyle.Gold, Act(g.BuyMissingSupplies),
                "check", 92f, 32, g.State.money >= cost ? count + " adet malzeme" : "kasada yeterli para yok");
            UIKit.SetInteractable(buy, g.State.money >= cost);
        }

        // ------------------------------------------------------------------
        //  Aletler şeridi
        // ------------------------------------------------------------------

        private void ToolChip(RectTransform row, ToolDef tool)
        {
            var g = Game;
            bool owned = g.HasTool(tool.Id);
            bool unlocked = owned || g.ToolUnlocked(tool);
            var accent = owned ? Theme.Positive : unlocked ? Theme.Gold : Theme.TextDim;

            var chip = UIKit.MakePanel(row, owned ? Theme.WithAlpha(Theme.Positive, 0.14f) : Theme.Shade, 24f, "Tool");
            UIKit.MakeOutline(chip.transform, Theme.WithAlpha(accent, unlocked ? 0.8f : 0.35f), 24f);
            UIKit.SetLayout(chip.gameObject, minHeight: 132f, preferredHeight: 132f, preferredWidth: 0f, flexibleWidth: 1f);
            var h = UIKit.HStack(chip.gameObject, 10f, 0, TextAnchor.MiddleLeft);
            h.padding = new RectOffset(14, 10, 8, unlocked ? 8 : 20);
            UIKit.MakeIcon(chip.transform, unlocked ? tool.Icon : "lock", 46f,
                owned ? Theme.PositiveText : unlocked ? Theme.GoldLight : Theme.TextDim);
            var col = UIKit.MakeColumn(chip.transform, 0f, 1f);
            UIKit.MakeLabel(col, tool.Name, 24, Theme.Text, TextAnchor.MiddleLeft, FontStyle.Bold);
            string status;
            Color statusColor;
            if (owned)
            {
                status = "ATÖLYENDE";
                statusColor = Theme.PositiveText;
            }
            else if (unlocked)
            {
                status = "AL · " + Money.Format(tool.Cost);
                statusColor = Theme.GoldLight;
            }
            else
            {
                status = FirstNeed(g, tool);
                statusColor = Theme.TextMuted;
            }
            UIKit.MakeBold(col, status, 22, statusColor);
            if (!unlocked) ProgressLine(chip.transform, NeedProgress(g, tool));
            UIKit.AddButton(chip, () => OpenTool(tool));
        }

        /// <summary>İlk tamamlanmamış tecrübe şartı: "temizlik 2/4".</summary>
        private static string FirstNeed(ShopGame g, ToolDef tool)
        {
            foreach (var n in tool.Needs)
            {
                int done = g.RepairsDone(n.Defect);
                if (done < n.Count) return Repairs.CountName(n.Defect) + " " + done + "/" + n.Count;
            }
            return "";
        }

        private static float NeedProgress(ShopGame g, ToolDef tool)
        {
            int need = 0, done = 0;
            foreach (var n in tool.Needs)
            {
                need += n.Count;
                done += Math.Min(n.Count, g.RepairsDone(n.Defect));
            }
            return need > 0 ? done / (float)need : 1f;
        }

        /// <summary>Kartın dibinde ince ilerleme çubuğu.</summary>
        private static void ProgressLine(Transform parent, float progress)
        {
            var track = UIKit.MakePanel(parent, new Color(0f, 0f, 0f, 0.4f), 4f, "Track");
            UIKit.IgnoreLayout(track.gameObject);
            var rt = track.rectTransform;
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.offsetMin = new Vector2(16f, 10f);
            rt.offsetMax = new Vector2(-16f, 18f);
            var fill = UIKit.MakePanel(track.transform, Theme.Gold, 4f, "Fill");
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(progress), 1f);
            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
        }

        private void OpenTool(ToolDef tool)
        {
            var g = Game;
            bool owned = g.HasTool(tool.Id);
            bool unlocked = owned || g.ToolUnlocked(tool);
            var modal = Modal.Open(Ui.OverlayLayer, tool.Name, unlocked ? tool.Icon : "lock");
            UIKit.MakeLabel(modal.Body, tool.Description, 30, Theme.TextSoft, TextAnchor.MiddleCenter);
            var repair = Repairs.Get(tool.Defect);
            UIKit.MakeLabel(modal.Body, owned ? "Atölyende: " + repair.Name.ToLowerInvariant() + " yapabilirsin."
                    : "Açtığı bakım: " + repair.Name.ToLowerInvariant() + " (" + repair.DefectName.ToLowerInvariant() + " saatler)",
                26, owned ? Theme.PositiveText : Theme.TextMuted, TextAnchor.MiddleCenter, FontStyle.Bold);
            if (!unlocked)
            {
                UIKit.MakeWarning(modal.Body, "Tecrübe gerekli: önce " + g.ToolNeedText(tool) + " yap.", Theme.Warning, "lock");
                NeedBars(g, modal.Body, tool);
            }
            if (!owned)
            {
                var can = g.CanBuyTool(tool.Id);
                var buy = UIKit.MakeButton(modal.Body, "ALETİ AL  ·  " + Money.Format(tool.Cost), ButtonStyle.Gold, () =>
                {
                    modal.Close();
                    Ui.Report(g.BuyTool(tool.Id));
                }, "coin", 100f, 34);
                UIKit.SetInteractable(buy, can.Ok);
                if (!can.Ok && unlocked && !string.IsNullOrEmpty(can.Message))
                    UIKit.MakeWarning(modal.Body, can.Message, Theme.TextMuted, "info");
            }
            UIKit.MakeButton(modal.Body, "Kapat", ButtonStyle.Dark, modal.Close, "x", 90f, 32);
        }

        /// <summary>Aletin tecrübe şartları için ilerleme çubukları (ör. Temizlik 2/4).</summary>
        internal static void NeedBars(ShopGame g, Transform parent, ToolDef tool)
        {
            foreach (var n in tool.Needs)
            {
                int done = Mathf.Min(n.Count, g.RepairsDone(n.Defect));
                var row = UIKit.MakeRow(parent, 12f);
                UIKit.MakeIcon(row, Repairs.Get(n.Defect).Icon, 34f, done >= n.Count ? Theme.PositiveText : Theme.GoldLight);
                var name = UIKit.MakeBold(row, Repairs.Get(n.Defect).Name, 24, Theme.TextSoft);
                UIKit.SetLayout(name.gameObject, minWidth: 230f, preferredWidth: 230f);
                var track = UIKit.MakePanel(row, new Color(0f, 0f, 0f, 0.35f), 12f, "Track");
                UIKit.SetLayout(track.gameObject, minHeight: 24f, preferredHeight: 24f, preferredWidth: 0f, flexibleWidth: 1f);
                var fill = UIKit.MakePanel(track.transform, done >= n.Count ? Theme.Positive : Theme.Gold, 12f, "Fill");
                fill.rectTransform.anchorMin = Vector2.zero;
                fill.rectTransform.anchorMax = new Vector2(n.Count > 0 ? done / (float)n.Count : 1f, 1f);
                fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
                UIKit.MakeBold(row, done + " / " + n.Count, 24, done >= n.Count ? Theme.PositiveText : Theme.Text, TextAnchor.MiddleRight);
            }
        }

        // ------------------------------------------------------------------
        //  Raf
        // ------------------------------------------------------------------

        /// <summary>Koyu ahşap raf: iki katta ikişer malzeme bölmesi, altlarında raf tahtası.</summary>
        private void Rack(RectTransform list, List<SupplyNeed> missing)
        {
            var rack = UIKit.MakePanel(list, RackWood, 28f, "Rack");
            UIKit.MakeOutline(rack.transform, new Color(1f, 1f, 1f, 0.07f), 28f);
            var v = UIKit.VStack(rack.gameObject, 0f, 0, TextAnchor.UpperLeft);
            v.padding = new RectOffset(18, 18, 22, 18);
            var all = Repairs.All;
            for (int i = 0; i < all.Count; i += 2)
            {
                if (i > 0) UIKit.MakeSpacer(rack.transform, 26f);
                var row = UIKit.MakeRow(rack.transform, 18f, true);
                row.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(8, 8, 0, 0);
                MaterialCard(row, all[i], missing);
                if (i + 1 < all.Count) MaterialCard(row, all[i + 1], missing);
                ShelfPlank(rack.transform);
            }
        }

        private static void ShelfPlank(Transform parent)
        {
            var plank = UIKit.MakePanel(parent, Plank, 6f, "Plank");
            UIKit.SetLayout(plank.gameObject, minHeight: 26f, preferredHeight: 26f);
            var top = UIKit.MakePanel(plank.transform, PlankTop, 6f, "Top");
            top.rectTransform.anchorMin = new Vector2(0f, 1f);
            top.rectTransform.anchorMax = new Vector2(1f, 1f);
            top.rectTransform.offsetMin = new Vector2(0f, -8f);
            top.rectTransform.offsetMax = Vector2.zero;
            var under = UIKit.MakePanel(plank.transform, PlankShadow, 6f, "Shadow");
            under.rectTransform.anchorMin = new Vector2(0f, 0f);
            under.rectTransform.anchorMax = new Vector2(1f, 0f);
            under.rectTransform.offsetMin = new Vector2(10f, -12f);
            under.rectTransform.offsetMax = new Vector2(-10f, 0f);
            under.transform.SetAsFirstSibling();
        }

        /// <summary>Raftaki bölme: büyük çizim, adı, toplam stok rozeti, kalite başına stok noktaları.</summary>
        private void MaterialCard(RectTransform row, RepairDef r, List<SupplyNeed> missing)
        {
            var g = Game;
            var defect = r.Defect;
            bool usable = g.CanDoRepair(defect);
            int total = 0;
            for (int gr = 0; gr < Repairs.SupplyGrades; gr++) total += g.SupplyCount(defect, gr);
            int lacking = 0;
            foreach (var n in missing)
                if (n.Defect == defect) lacking += n.Count;
            int grade = DefaultGrade(defect, missing);

            var card = UIKit.MakePanel(row, Bin, 26f, "Material");
            UIKit.MakeOutline(card.transform, lacking > 0 ? Theme.Warning : new Color(1f, 1f, 1f, 0.1f), 26f, "Border", lacking > 0);
            UIKit.SetLayout(card.gameObject, minHeight: MaterialCardHeight, preferredHeight: MaterialCardHeight,
                preferredWidth: 0f, flexibleWidth: 1f);

            var glow = UIKit.MakeCircle(card.transform, new Color(1f, 0.92f, 0.75f, 0.08f), "Glow");
            UIKit.Place(glow.rectTransform, 270f, 270f, 0f, 78f);
            var art = SupplyArt.Draw(card.transform, defect, 210f, Theme.TierColor((WatchTier)grade));
            UIKit.Place(art, 210f, 210f, 0f, 78f);

            if (!usable)
            {
                var veil = UIKit.MakePanel(card.transform, new Color(0f, 0f, 0f, 0.55f), 26f, "Locked");
                UIKit.Stretch(veil.rectTransform);
                var badge = UIKit.MakeCircle(card.transform, Theme.Ink, "Lock");
                UIKit.Place(badge.rectTransform, 96f, 96f, 0f, 78f);
                var ic = UIKit.MakeIcon(badge.transform, "lock", 54f, Theme.Cream);
                UIKit.Place(ic.rectTransform, 54f, 54f);
            }

            var name = UIKit.MakeLabel(card.transform, Repairs.SupplyName(defect), 30, Theme.Text, TextAnchor.MiddleCenter,
                FontStyle.Bold);
            UIKit.Place(name.rectTransform, 440f, 44f, 0f, -62f);
            UIKit.AddShadow(name, null, 2f);
            var tool = Repairs.ToolFor(defect);
            var sub = UIKit.MakeLabel(card.transform, usable ? r.Name + " için" : tool.Name + " gerekli", 23,
                usable ? Theme.TextMuted : Theme.Warning, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.Place(sub.rectTransform, 440f, 34f, 0f, -100f);

            GradeDots(card.transform, g, defect, -150f);
            StockBadge(card.transform, total);
            if (lacking > 0)
            {
                var tag = UIKit.MakeTag(card.transform, lacking + " EKSİK", Theme.Warning, Theme.OnGold, 22, 44f, "warning");
                UIKit.FitContent(tag.gameObject, true, false);
                UIKit.Set(tag, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -16f), new Vector2(0f, 44f));
            }
            UIKit.AddButton(card, () => OpenMaterial(defect, DefaultGrade(defect, Game.MissingSupplies())));
        }

        /// <summary>Kalite başına stok: renkli noktalar (boşsa soluk), içinde adet.</summary>
        private static void GradeDots(Transform parent, ShopGame g, WatchDefect defect, float y)
        {
            const float Size = 50f, Gap = 12f;
            var row = UIKit.MakeRect("Grades", parent);
            UIKit.Place(row, Repairs.SupplyGrades * Size + (Repairs.SupplyGrades - 1) * Gap, Size, 0f, y);
            var h = UIKit.HStack(row.gameObject, Gap, 0, TextAnchor.MiddleCenter);
            h.childControlWidth = false;
            h.childControlHeight = false;
            for (int gr = 0; gr < Repairs.SupplyGrades; gr++)
            {
                int n = g.SupplyCount(defect, gr);
                var c = Theme.TierColor((WatchTier)gr);
                var dot = UIKit.MakeCircle(row, n > 0 ? c : Theme.WithAlpha(c, 0.22f), "Grade");
                UIKit.FixedSize(dot.gameObject, Size, Size);
                if (n <= 0) continue;
                var t = UIKit.MakeBold(dot.transform, n > 99 ? "99+" : n.ToString(), n > 99 ? 18 : 24, Theme.Text, TextAnchor.MiddleCenter);
                UIKit.Stretch(t.rectTransform);
                UIKit.AddShadow(t, new Color(0f, 0f, 0f, 0.5f), 2f);
            }
        }

        /// <summary>Sağ üstte toplam stok rozeti.</summary>
        private static void StockBadge(Transform parent, int total)
        {
            var badge = UIKit.MakeCircle(parent, total > 0 ? Theme.Gold : Theme.Hex(0x5E4E40), "Stock");
            UIKit.Set(badge.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-14f, -14f), new Vector2(88f, 88f));
            UIKit.AddShadow(badge, new Color(0f, 0f, 0f, 0.4f), 4f);
            var color = total > 0 ? Theme.OnGold : Theme.TextSoft;
            var n = UIKit.MakeBold(badge.transform, total > 999 ? "999+" : total.ToString(), total > 99 ? 26 : 36, color, TextAnchor.MiddleCenter);
            UIKit.Place(n.rectTransform, 88f, 44f, 0f, 8f);
            var c = UIKit.MakeBold(badge.transform, "stok", 18, color, TextAnchor.MiddleCenter);
            UIKit.Place(c.rectTransform, 88f, 24f, 0f, -22f);
        }

        /// <summary>Pencere hangi kaliteyle açılsın: eksik olan, yoksa en son bakılan, yoksa en basit.</summary>
        private static int DefaultGrade(WatchDefect defect, List<SupplyNeed> missing)
        {
            foreach (var n in missing)
                if (n.Defect == defect) return n.Grade;
            int k = Repairs.KindIndex(defect);
            return k >= 0 && k < LastGrade.Length && LastGrade[k] >= 0 ? LastGrade[k] : 0;
        }

        // ------------------------------------------------------------------
        //  Malzeme penceresi
        // ------------------------------------------------------------------

        /// <summary>Kalite sekmeleri, seçili kalitenin stoğu ve fiyatı, adet seçici ve tek SATIN AL.</summary>
        private void OpenMaterial(WatchDefect defect, int grade)
        {
            var g = Game;
            var r = Repairs.Get(defect);
            if (r == null) return;
            grade = Mathf.Clamp(grade, 0, Repairs.SupplyGrades - 1);
            int kind = Repairs.KindIndex(defect);
            var modal = Modal.Open(Ui.OverlayLayer, Repairs.SupplyName(defect), null);
            var content = UIKit.MakeColumn(modal.Body, 18f, 1f, TextAnchor.UpperCenter);
            int quantity = 0; // 0: eksik kadar (en az 1)

            Action render = null;
            render = () =>
            {
                UIKit.Clear(content);
                if (kind >= 0 && kind < LastGrade.Length) LastGrade[kind] = grade;
                var tier = (WatchTier)grade;
                var color = Theme.TierColor(tier);
                long price = Repairs.SupplyPrice(defect, grade);
                int stock = g.SupplyCount(defect, grade);
                int waiting = g.WatchesNeeding(defect, grade);
                int lacking = Math.Max(0, waiting - stock);
                if (quantity <= 0) quantity = Math.Max(1, lacking);

                // Çizim (kaliteye göre kapak / etiket rengi)
                var stage = UIKit.MakeRect("Art", content);
                UIKit.SetLayout(stage.gameObject, minHeight: 230f, preferredHeight: 230f);
                var glow = UIKit.MakeCircle(stage, Theme.WithAlpha(color, 0.2f), "Glow");
                UIKit.Place(glow.rectTransform, 250f, 250f);
                var art = SupplyArt.Draw(stage, defect, 220f, color);
                UIKit.Place(art, 220f, 220f);

                UIKit.MakeLabel(content, r.Name + " için  ·  her bakımda 1 adet harcanır", 26, Theme.TextMuted, TextAnchor.MiddleCenter);
                if (!g.CanDoRepair(defect))
                {
                    var tool = Repairs.ToolFor(defect);
                    UIKit.MakeWarning(content, "Kullanmak için " + tool.Name + " gerekir" +
                                               (g.ToolUnlocked(tool) ? " (Aletler şeridinden al)." : ": önce " + g.ToolNeedText(tool) + " yap."),
                        Theme.Warning, "lock");
                }

                // Kalite sekmeleri
                var tabs = UIKit.MakeRow(content, 10f, true);
                for (int i = 0; i < Repairs.SupplyGrades; i++)
                {
                    int gi = i;
                    GradeTab(tabs, defect, gi, gi == grade, () =>
                    {
                        if (grade == gi) return;
                        grade = gi;
                        quantity = 0;
                        render();
                    });
                }

                // Seçili kalite
                var info = UIKit.MakeCard(content, Theme.Shade, 24, 8);
                var head = UIKit.MakeRow(info, 14f);
                UIKit.MakeTag(head, Repairs.SupplyGradeName(grade), color, Theme.Text, 28, 52f);
                UIKit.MakeBold(head, Catalog.TierName(tier) + " saatler için", 28, Theme.TextSoft);
                UIKit.MakeInfoRow(info, "Stokta", stock + " adet", stock > 0 ? Theme.Text : Theme.TextMuted, 30);
                UIKit.MakeInfoRow(info, "Adet fiyatı", Money.Format(price), Theme.TextWarm, 30);
                if (waiting > 0)
                    UIKit.MakeInfoRow(info, "Vitrinde bekleyen", waiting + " saat  ·  " + (lacking > 0 ? lacking + " eksik" : "stok yeter"),
                        lacking > 0 ? Theme.Warning : Theme.PositiveText, 30);

                // Adet
                var stepper = UIKit.MakeRow(content, 24f, false, TextAnchor.MiddleCenter);
                var minus = UIKit.MakeRoundButton(stepper, "minus", () =>
                {
                    if (quantity <= 1) return;
                    quantity--;
                    render();
                }, 100f);
                UIKit.SetInteractable(minus, quantity > 1);
                var num = UIKit.MakeBold(stepper, quantity.ToString(), 64, Theme.Text, TextAnchor.MiddleCenter);
                UIKit.SetLayout(num.gameObject, minWidth: 170f, preferredWidth: 170f, minHeight: 100f, preferredHeight: 100f);
                UIKit.AddShadow(num);
                var plus = UIKit.MakeRoundButton(stepper, "plus", () =>
                {
                    if (quantity >= MaxQuantity) return;
                    quantity++;
                    render();
                }, 100f);
                UIKit.SetInteractable(plus, quantity < MaxQuantity);
                var five = UIKit.MakeButton(stepper, "+5", ButtonStyle.Dark, () =>
                {
                    quantity = Math.Min(MaxQuantity, quantity + 5);
                    render();
                }, null, 84f, 30);
                UIKit.SetLayout(five.gameObject, minWidth: 130f, preferredWidth: 130f);
                UIKit.SetInteractable(five, quantity < MaxQuantity);

                long total = price * quantity;
                var buy = UIKit.MakeButton(content, "SATIN AL  ·  " + Money.Format(total), ButtonStyle.Gold, () =>
                    {
                        var res = g.BuySupply(defect, grade, quantity);
                        Ui.Report(res);
                        if (res.Ok) quantity = 0;
                        render();
                    }, "coin", 108f, 36,
                    quantity + " adet " + Repairs.SupplyGradeName(grade).ToLowerInvariant() + " " + Repairs.SupplyShortName(defect));
                UIKit.SetInteractable(buy, g.CanBuySupply(defect, grade, quantity).Ok);
                if (g.State.money < total)
                    UIKit.MakeWarning(content, "Kasanda " + Money.Format(g.State.money) + " var.", Theme.TextMuted, "info");

                var bottom = UIKit.MakeRow(content, 16f, true);
                var back = ReturnWatch();
                if (back != null)
                {
                    bool ready = !back.HasDefect(defect) || g.SuppliesFor(back, defect) > 0;
                    var ret = UIKit.MakeButton(bottom, "BAKIMA DÖN", ready ? ButtonStyle.Green : ButtonStyle.Dark,
                        () => ReturnToRepair(modal), "wrench", 96f, 32, back.Model.Name);
                    UIKit.EqualWidth(ret);
                }
                var close = UIKit.MakeButton(bottom, "Kapat", ButtonStyle.Dark, modal.Close, "x", 96f, 32);
                UIKit.EqualWidth(close);
            };
            render();
        }

        /// <summary>Kalite sekmesi: seçiliyse kalitenin renginde dolu, değilse soluk.</summary>
        private void GradeTab(RectTransform row, WatchDefect defect, int grade, bool selected, Action onClick)
        {
            var g = Game;
            var color = Theme.TierColor((WatchTier)grade);
            var tab = UIKit.MakePanel(row, selected ? color : Theme.WithAlpha(color, 0.16f), 20f, "Grade");
            UIKit.MakeOutline(tab.transform, selected ? Theme.Cream : Theme.WithAlpha(color, 0.6f), 20f, "Border", selected);
            UIKit.SetLayout(tab.gameObject, minHeight: 104f, preferredHeight: 104f, preferredWidth: 0f, flexibleWidth: 1f);
            var name = UIKit.MakeBold(tab.transform, Repairs.SupplyGradeName(grade), 25, selected ? Theme.Text : color, TextAnchor.MiddleCenter);
            UIKit.Place(name.rectTransform, 160f, 34f, 0f, 16f);
            if (selected) UIKit.AddShadow(name, new Color(0f, 0f, 0f, 0.5f), 2f);
            int stock = g.SupplyCount(defect, grade);
            var s = UIKit.MakeBold(tab.transform, stock > 0 ? "stok " + stock : "yok", 20, selected ? Theme.Text : Theme.TextMuted,
                TextAnchor.MiddleCenter);
            UIKit.Place(s.rectTransform, 160f, 28f, 0f, -22f);
            if (g.WatchesNeeding(defect, grade) > stock)
            {
                var dot = UIKit.MakeCircle(tab.transform, Theme.Warning, "Lacking");
                UIKit.Set(dot.rectTransform, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-14f, -14f), new Vector2(20f, 20f));
            }
            UIKit.AddButton(tab, onClick);
        }

        // ------------------------------------------------------------------
        //  Hediye paketi ve nadir aletler
        // ------------------------------------------------------------------

        private void GiftBoxCard(RectTransform list)
        {
            var g = Game;
            var card = UIKit.MakeCard(list, null, 24, 10);
            var row = UIKit.MakeRow(card, 18f);
            UIKit.MakeIcon(row, "gift", 64f, Theme.Hex(0xE07AA0));
            var col = UIKit.MakeColumn(row, 2f, 1f);
            UIKit.MakeBold(col, "Kurdeleli hediye kutusu  ·  stok " + g.State.giftBoxes, 32, Theme.Text);
            var d = UIKit.MakeLabel(col, "Hediye arayan müşteriye sattıktan sonra paket yap: saatin fiyatının %6'sı kadar fazladan öder " +
                                         "(en az 30 TL). Özel günlerden önce stok yap!", 24, Theme.TextMuted);
            d.horizontalOverflow = HorizontalWrapMode.Wrap;
            var buy = UIKit.MakeButton(card, ShopGame.GiftBoxPack + " KUTU AL  ·  " + Money.Format(ShopGame.GiftBoxPackCost), ButtonStyle.Gold,
                Act(g.BuyGiftBoxes), "coin", 88f, 32);
            UIKit.SetInteractable(buy, g.State.money >= ShopGame.GiftBoxPackCost);
        }

        /// <summary>Satılmayan, sadece Hikmet Usta'nın sınavından kazanılan aletler.</summary>
        private void RareToolsCard(RectTransform list)
        {
            var g = Game;
            var card = UIKit.MakeCard(list, null, 24, 10);
            UIKit.MakeLabel(card, "Bunlar satılmaz! Hikmet Usta ayda bir uğrar; sınavını 3 yıldızla geçersen hediye eder.", 24, Theme.TextMuted)
                .horizontalOverflow = HorizontalWrapMode.Wrap;
            foreach (var t in Contests.RareTools)
            {
                bool owned = g.State.rareTools.Contains(t.Id);
                var row = UIKit.MakeRow(card, 16f);
                UIKit.MakeIcon(row, owned ? t.Icon : "lock", 52f, owned ? Theme.Positive : Theme.TextDim);
                var col = UIKit.MakeColumn(row, 0f, 1f);
                UIKit.MakeBold(col, t.Name + (owned ? "  ·  ATÖLYENDE" : ""), 28, owned ? Theme.PositiveText : Theme.TextSoft);
                var d = UIKit.MakeLabel(col, t.Description, 22, Theme.TextMuted);
                d.horizontalOverflow = HorizontalWrapMode.Wrap;
            }
        }
    }

    /// <summary>
    /// Atölye malzemelerinin basit çizimleri (yuvarlak köşeli kutulardan): temizlik solüsyonu şişesi, polisaj pastası
    /// tüpü, yedek kayış ve parça kutusu. accent: kalitenin rengi (kapak, etiket, toka).
    /// </summary>
    internal static class SupplyArt
    {
        private static readonly Color Shadow = new Color(0f, 0f, 0f, 0.28f);

        /// <summary>size x size kare içinde çizer (ebeveynin ortasına; yerleştirmeyi çağıran yapar).</summary>
        public static RectTransform Draw(Transform parent, WatchDefect defect, float size, Color accent)
        {
            var root = UIKit.MakeRect("SupplyArt", parent);
            UIKit.Place(root, size, size);
            float s = size / 200f; // çizimler 200 birimlik kareye göre
            switch (defect)
            {
                case WatchDefect.Kirli:
                    Bottle(root, s, accent);
                    break;
                case WatchDefect.Cizik:
                    Tube(root, s, accent);
                    break;
                case WatchDefect.KayisEski:
                    Strap(root, s, accent);
                    break;
                default:
                    PartsBox(root, s, accent);
                    break;
            }
            return root;
        }

        private static Image Box(Transform parent, Color color, float radius, float w, float h, float x, float y, float s,
            float rotation = 0f)
        {
            var img = UIKit.MakePanel(parent, color, radius * s, "Part");
            UIKit.Place(img.rectTransform, w * s, h * s, x * s, y * s);
            if (rotation != 0f) img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, rotation);
            return img;
        }

        private static Image Dot(Transform parent, Color color, float w, float h, float x, float y, float s)
        {
            var img = UIKit.MakeCircle(parent, color, "Dot");
            UIKit.Place(img.rectTransform, w * s, h * s, x * s, y * s);
            return img;
        }

        private static RectTransform Group(Transform parent, float s, float rotation)
        {
            var g = UIKit.MakeRect("Group", parent);
            UIKit.Place(g, 200f * s, 200f * s);
            g.localRotation = Quaternion.Euler(0f, 0f, rotation);
            return g;
        }

        private static void Icon(Transform parent, string icon, float size, Color color, float x, float y, float s)
        {
            var ic = UIKit.MakeIcon(parent, icon, size * s, color);
            UIKit.Place(ic.rectTransform, size * s, size * s, x * s, y * s);
        }

        /// <summary>Püskürtmeli temizlik solüsyonu şişesi.</summary>
        private static void Bottle(RectTransform root, float s, Color accent)
        {
            var glass = new Color(0.78f, 0.9f, 0.95f, 0.55f);
            Dot(root, Shadow, 130f, 24f, 0f, -92f, s);
            Box(root, glass, 26f, 104f, 124f, 0f, -28f, s);
            Box(root, Theme.Hex(0x49A8D8), 20f, 90f, 80f, 0f, -45f, s);
            Box(root, glass, 14f, 72f, 30f, 0f, 38f, s);
            Box(root, glass, 6f, 36f, 26f, 0f, 58f, s);
            Box(root, accent, 8f, 50f, 26f, 0f, 78f, s);
            Box(root, accent, 4f, 34f, 12f, 34f, 84f, s);
            Box(root, Theme.Hex(0x3A3A3A), 4f, 12f, 34f, 14f, 58f, s, -18f);
            Box(root, Theme.Cream, 6f, 84f, 48f, 0f, -26f, s);
            Box(root, accent, 3f, 84f, 8f, 0f, -46f, s);
            Icon(root, "sparkle", 30f, accent, 0f, -22f, s);
            Box(root, new Color(1f, 1f, 1f, 0.45f), 5f, 10f, 84f, -38f, -24f, s);
        }

        /// <summary>Polisaj pastası tüpü.</summary>
        private static void Tube(RectTransform root, float s, Color accent)
        {
            Dot(root, Shadow, 160f, 22f, 0f, -72f, s);
            var g = Group(root, s, -22f);
            Box(g, Theme.Hex(0xE4E7EB), 14f, 128f, 54f, -10f, 0f, s);
            Box(g, Theme.Hex(0xB8BEC6), 7f, 128f, 14f, -10f, -20f, s);
            Box(g, Theme.Hex(0xA4ABB4), 4f, 16f, 62f, -80f, 0f, s);
            Box(g, Theme.Hex(0x8C939C), 1f, 3f, 58f, -84f, 0f, s);
            Box(g, Theme.Hex(0x8C939C), 1f, 3f, 58f, -76f, 0f, s);
            Box(g, Theme.Hex(0xC9CED5), 8f, 20f, 40f, 62f, 0f, s);
            Box(g, accent, 8f, 30f, 42f, 85f, 0f, s);
            Box(g, accent, 4f, 54f, 54f, -16f, 0f, s);
            Icon(g, "star", 26f, Color.white, -16f, 0f, s);
            Box(g, new Color(1f, 1f, 1f, 0.5f), 4f, 104f, 7f, -10f, 15f, s);
            Dot(root, Theme.Hex(0xF2EEE4), 36f, 20f, 56f, -58f, s);
        }

        /// <summary>Tokalı deri yedek kayış.</summary>
        private static void Strap(RectTransform root, float s, Color accent)
        {
            Dot(root, Shadow, 150f, 20f, 0f, -90f, s);
            var g = Group(root, s, 28f);
            var leather = Theme.Hex(0x8B5A2E);
            Box(g, leather, 24f, 54f, 192f, 0f, -6f, s);
            var stitch = UIKit.MakeRect("Stitch", g);
            UIKit.Place(stitch, 40f * s, 176f * s, 0f, -6f * s);
            UIKit.MakeOutline(stitch, new Color(0.88f, 0.75f, 0.55f, 0.75f), 18f * s);
            for (int i = 0; i < 3; i++) Dot(g, Theme.Hex(0x3B2414), 11f, 11f, 0f, -34f - i * 22f, s);
            Box(g, Theme.Hex(0x6E4422), 4f, 62f, 14f, 0f, 42f, s);
            var buckle = UIKit.MakeRect("Buckle", g);
            UIKit.Place(buckle, 76f * s, 38f * s, 0f, 72f * s);
            UIKit.MakeOutline(buckle, accent, 10f * s, "Frame", true);
            Box(g, accent, 2f, 6f, 34f, 0f, 72f, s);
            Box(g, new Color(1f, 1f, 1f, 0.18f), 4f, 8f, 150f, -16f, -10f, s);
        }

        /// <summary>Gözlü yedek parça kutusu (vidalar, dişliler, taşlar).</summary>
        private static void PartsBox(RectTransform root, float s, Color accent)
        {
            Dot(root, Shadow, 190f, 24f, 0f, -86f, s);
            Box(root, Theme.Hex(0x7C5A3A), 10f, 168f, 62f, 0f, 50f, s);
            Box(root, Theme.Hex(0x5F4229), 8f, 150f, 46f, 0f, 50f, s);
            Box(root, Theme.Hex(0x9A6B42), 12f, 178f, 114f, 0f, -26f, s);
            Box(root, Theme.Hex(0x3E2A1A), 8f, 158f, 84f, 0f, -18f, s);
            var steel = Theme.Hex(0xC7CDD4);
            var brass = Theme.Hex(0xD8B45A);
            var ruby = Theme.Hex(0xC0392B);
            for (int row = 0; row < 2; row++)
                for (int col = 0; col < 3; col++)
                {
                    float x = -52f + col * 52f, y = -2f - row * 36f;
                    Box(root, Theme.Hex(0x5A3D27), 6f, 46f, 32f, x, y, s);
                    int kind = (row * 3 + col) % 3;
                    if (kind == 0)
                    {
                        Dot(root, brass, 20f, 20f, x - 7f, y, s);
                        Dot(root, Theme.Hex(0x5A3D27), 7f, 7f, x - 7f, y, s);
                        Dot(root, steel, 12f, 12f, x + 11f, y + 3f, s);
                    }
                    else if (kind == 1)
                    {
                        Box(root, steel, 2f, 26f, 5f, x, y + 6f, s, 20f);
                        Box(root, steel, 2f, 26f, 5f, x + 2f, y - 4f, s, -10f);
                    }
                    else
                    {
                        Dot(root, ruby, 10f, 10f, x - 10f, y + 2f, s);
                        Dot(root, ruby, 10f, 10f, x + 2f, y - 4f, s);
                        Dot(root, ruby, 10f, 10f, x + 12f, y + 4f, s);
                    }
                }
            Box(root, accent, 4f, 72f, 18f, 0f, -70f, s);
            Box(root, new Color(1f, 1f, 1f, 0.15f), 6f, 160f, 8f, 0f, 28f, s);
        }
    }
}
