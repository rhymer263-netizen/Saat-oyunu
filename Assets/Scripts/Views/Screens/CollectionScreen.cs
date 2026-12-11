using System;
using System.Collections.Generic;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Koleksiyon duvarı (müze): vitrinden asılan saatler altın çerçevelerde durur. Üstte prestij, günlük bilet geliri
    /// ve yer sayısı; altta setlerin ilerlemesi. Çerçeveye dokununca saat büyür: 3D bak ya da vitrine geri al.
    /// Vitrindeki saatin sayfasındaki KOLEKSİYON düğmesiyle saat buraya gelir. Duvar ana menüden de açılır.
    /// </summary>
    public sealed class CollectionScreen : ScreenView
    {
        private const int Columns = 3;
        private const float FrameHeight = 360f;
        private static readonly Color WallColor = Theme.Hex(0x2A1B16);
        private static readonly Color FrameColor = Theme.Hex(0xC9A24A);
        private static readonly Color MatColor = Theme.Hex(0x3C2A22);

        public CollectionScreen(GameUI ui) : base(ui)
        {
        }

        /// <summary>Ana menüden açıldıysa geri çipi menüye döner (ayrılınca sıfırlanır).</summary>
        public static bool BackToMenu;

        public override string StateKey => "koleksiyon";

        public override void OnHide()
        {
            BackToMenu = false;
        }

        public override void AfterLayout(ScreenHost host)
        {
            RepairWorkshop.ResumeOn(Ui, GameUI.Place.Collection);
            if (Game.HeirloomEndingPending) HeirloomEnding.Show(Ui);
        }

        public override void Build(ScreenHost host)
        {
            var g = Game;
            ShopBackdrop(host.Root, g.ActiveShop, 0.42f);
            var list = host.MakeScroll(host.MiniRowBottom + 20f, 48f, 24f, 40);

            var miniRow = MiniRowLeft(host);
            if (BackToMenu) BackChip(miniRow, "Menü", () => Ui.GoTo(GameUI.Place.Menu));
            else BackChip(miniRow, "Vitrin", () => Ui.GoTo(GameUI.Place.Cabinet));

            HeaderCard(list, "museum", "Koleksiyon Duvarı",
                "Saatlerini satıştan çekip sergile. Ziyaretçiler her akşam bilet parası bırakır, ünün zengin müşteri getirir.");

            int prestige = g.CollectionPrestige;
            var row = UIKit.MakeRow(list, 14f, true);
            UIKit.EqualWidth(UIKit.MakeTile(row, "star", null, prestige.ToString(), "prestij", 112f, 38));
            UIKit.EqualWidth(UIKit.MakeTile(row, "coin", null, "+" + Money.Format(g.CollectionIncome), "günlük bilet geliri", 112f, 34,
                Theme.PositiveText));
            row = UIKit.MakeRow(list, 14f, true);
            UIKit.EqualWidth(UIKit.MakeTile(row, "search", Theme.TextSoft, Money.Format(Collection.TotalValue(g.State.collection)),
                "duvardaki saatlerin değeri", 112f, 34));
            int rich = Mathf.RoundToInt((float)Collection.RichChance(prestige) * 100f);
            UIKit.EqualWidth(UIKit.MakeTile(row, "crown", Theme.GoldLight, "+%" + rich, "zengin müşteri şansı", 112f, 38));

            if (g.HeirloomDone) HeirloomFrame(list);
            else HeirloomCard(list);

            Wall(list);

            int next = Collection.NextSlotReputation(g.State.reputation);
            UIKit.MakeWarning(list, next > 0
                    ? "Duvarda " + g.CollectionCapacity + " yer var. İtibarın " + next + " olunca bir yer daha açılır (en fazla " +
                      Collection.MaxSlots + ")."
                    : "Duvarın en büyük hâlinde: " + Collection.MaxSlots + " yer.",
                Theme.TextSoft, "info");
            UIKit.MakeWarning(list, "Sahte saati asma! Gelen meraklılardan biri anlarsa itibarın düşer. Önce ekspertize gönder.",
                Theme.Warning);

            Sets(list);
        }

        // ------------------------------------------------------------------
        //  Duvar: altın çerçeveler
        // ------------------------------------------------------------------

        private void Wall(RectTransform list)
        {
            var g = Game;
            var wall = UIKit.MakePanel(list, WallColor, 30f, "Wall");
            UIKit.MakeOutline(wall.transform, Theme.WithAlpha(FrameColor, 0.4f), 30f, "Rim", true);
            var v = UIKit.VStack(wall.gameObject, 22f, 26, TextAnchor.UpperCenter);
            v.childForceExpandHeight = false;

            var plaque = UIKit.MakeRow(wall.transform, 12f, false, TextAnchor.MiddleCenter);
            UIKit.MakeIcon(plaque, "museum", 44f, FrameColor);
            UIKit.MakeBold(plaque, "MÜZE DUVARI  ·  " + g.State.collection.Count + " / " + g.CollectionCapacity, 32, FrameColor);

            int slots = Mathf.Max(g.CollectionCapacity, g.State.collection.Count);
            RectTransform line = null;
            for (int i = 0; i < slots; i++)
            {
                if (i % Columns == 0) line = UIKit.MakeRow(wall.transform, 18f, true);
                if (i < g.State.collection.Count) Frame(line, g.State.collection[i]);
                else EmptyFrame(line);
            }
            // Son satırı tamamla (çerçeveler aynı genişlikte kalsın)
            for (int i = slots; i % Columns != 0; i++)
            {
                var pad = UIKit.MakeRect("Pad", line);
                UIKit.SetLayout(pad.gameObject, minHeight: FrameHeight, preferredHeight: FrameHeight, preferredWidth: 0f, flexibleWidth: 1f);
            }
        }

        private void Frame(RectTransform line, WatchItem w)
        {
            var frame = UIKit.MakePanel(line, FrameColor, 18f, "Frame");
            UIKit.SetLayout(frame.gameObject, minHeight: FrameHeight, preferredHeight: FrameHeight, preferredWidth: 0f, flexibleWidth: 1f);
            UIKit.AddShadow(frame, new Color(0f, 0f, 0f, 0.5f), 6f);
            frame.raycastTarget = true;
            var mat = UIKit.MakePanel(frame.transform, MatColor, 12f, "Mat");
            UIKit.Stretch(mat.rectTransform, 12f, 12f, 12f, 12f);

            var icon = WatchIcon.Create(mat.transform, w.Model, 150f, w.defects);
            UIKit.PlaceTop(icon, 0f, 14f, 150f, 150f * WatchIcon.Aspect);
            var name = UIKit.MakeBold(mat.transform, w.Model.FullName, 22, Theme.Text, TextAnchor.MiddleCenter);
            name.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.PlaceBottom(name.rectTransform, 0f, 40f, 280f, 56f);
            var info = UIKit.MakeBold(mat.transform, "prestij " + Collection.Prestige(w) + (w.FullSetComplete && FullSet.Applies(w.Model)
                ? "  ·  tam takım" : ""), 20, Theme.GoldLight, TextAnchor.MiddleCenter);
            UIKit.PlaceBottom(info.rectTransform, 0f, 10f, 280f, 30f);

            int id = w.id;
            UIKit.AddButton(frame, () => OpenFrame(id));
        }

        private void EmptyFrame(RectTransform line)
        {
            var slot = UIKit.MakeImage(line, Art.Sliced("UI/dashed", new Vector4(40f, 40f, 40f, 40f)), new Color(1f, 1f, 1f, 0.16f), "Empty");
            slot.type = Image.Type.Sliced;
            UIKit.SetLayout(slot.gameObject, minHeight: FrameHeight, preferredHeight: FrameHeight, preferredWidth: 0f, flexibleWidth: 1f);
            var plus = UIKit.MakeIcon(slot.transform, "plus", 56f, new Color(1f, 1f, 1f, 0.25f));
            UIKit.Place(plus.rectTransform, 56f, 56f, 0f, 20f);
            var t = UIKit.MakeLabel(slot.transform, "Vitrinden saat seç", 22, new Color(1f, 1f, 1f, 0.35f), TextAnchor.MiddleCenter);
            UIKit.Place(t.rectTransform, 260f, 40f, 0f, -50f);
            UIKit.AddButton(slot, () => Ui.GoTo(GameUI.Place.Cabinet));
        }

        /// <summary>Çerçevedeki saatin ayrıntısı: 3D bak, vitrine geri al.</summary>
        private void OpenFrame(int watchId)
        {
            var g = Game;
            var w = g.FindCollected(watchId);
            if (w == null) return;
            var modal = Modal.Open(Ui.OverlayLayer, w.Model.FullName, "museum");
            var head = UIKit.MakeRow(modal.Body, 24f);
            var icon = WatchIcon.Create(head, w.Model, 170f, w.defects);
            UIKit.FixedSize(icon.gameObject, 170f, 170f * WatchIcon.Aspect);
            var col = UIKit.MakeColumn(head, 6f);
            UIKit.MakeBold(col, Catalog.TierName(w.Model.Tier) + "  ·  " + Catalog.ConditionName(w.Condition), 30, Theme.TierColor(w.Model.Tier));
            CategoryRow(col, w.Model, 22, 40f);
            if (FullSet.Applies(w.Model)) UIKit.MakeLabel(col, FullSet.Label(w.box, w.papers), 28, Theme.TextSoft);
            UIKit.MakeLabel(col, "Değeri " + Money.Format(w.MarketValue), 28, Theme.TextSoft);
            UIKit.MakeLabel(col, "Alış " + Money.Format(w.purchasePrice), 28, Theme.TextMuted);
            UIKit.MakeBold(col, "Prestij +" + Collection.Prestige(w), 30, Theme.GoldLight);

            var buttons = UIKit.MakeRow(modal.Body, 16f, true);
            var view = UIKit.MakeButton(buttons, "3D BAK", ButtonStyle.Dark, () => Watch3DViewer.Open(Ui.OverlayLayer, g.FindCollected(watchId)),
                "watch", 96f, 30);
            UIKit.EqualWidth(view);
            var back = UIKit.MakeButton(buttons, "VİTRİNE AL", ButtonStyle.Gold, () =>
            {
                var r = g.RemoveFromCollection(watchId);
                Ui.Report(r);
                if (r.Ok) modal.Close();
            }, "cabinet", 96f, 30, "yeniden satılabilir");
            UIKit.EqualWidth(back);
            UIKit.MakeLabel(modal.Body, "Duvardan inen saat setleri bozabilir; ama bir kez alınan set ödülü geri alınmaz.", 24, Theme.TextMuted,
                TextAnchor.MiddleCenter).horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.MakeButton(modal.Body, "Kapat", ButtonStyle.Dark, modal.Close, "x", 90f, 32);
        }

        // ------------------------------------------------------------------
        //  Dedenin defteri (hikâye görevi) ve başköşe
        // ------------------------------------------------------------------

        private static readonly Color NextColor = Theme.Hex(0xA8551B);
        private static readonly Color DoneColor = Theme.Hex(0x2E7D46);

        /// <summary>Görev sürüyor: defterdeki ipuçları, sıradaki adım; onarım adımında BAKIMA AL.</summary>
        private void HeirloomCard(RectTransform list)
        {
            var g = Game;
            if (!g.HeirloomStarted) return;
            var card = UIKit.MakeCard(list, Theme.Cream, 30, 12f, false);
            UIKit.MakeOutline(card, Theme.CreamBorder, Theme.CardRadius);
            var head = UIKit.MakeRow(card, 14f);
            UIKit.MakeIcon(head, "doc", 56f, Theme.Ink);
            var hc = UIKit.MakeColumn(head, 0f, 1f);
            UIKit.MakeBold(hc, "DEDENİN DEFTERİ", 32, Theme.Ink);
            UIKit.MakeLabel(hc, Heirloom.Grandfather + "'nın kayıp saati", 24, Theme.InkMuted);
            UIKit.MakeDivider(card, Theme.WithAlpha(Theme.Ink, 0.18f));

            foreach (string line in Heirloom.Journal(g.HeirloomStage))
            {
                var row = UIKit.MakeRow(card, 10f, false, TextAnchor.UpperLeft);
                UIKit.MakeIcon(row, "check", 30f, DoneColor);
                var t = UIKit.MakeLabel(row, line, 26, Theme.Ink);
                t.horizontalOverflow = HorizontalWrapMode.Wrap;
                UIKit.SetLayout(t.gameObject, flexibleWidth: 1f);
            }

            var next = UIKit.MakeRow(card, 10f, false, TextAnchor.UpperLeft);
            UIKit.MakeIcon(next, "flag", 30f, NextColor);
            var nc = UIKit.MakeColumn(next, 2f, 1f);
            UIKit.MakeBold(nc, UIKit.UpperTr(Heirloom.StepTitle(g.HeirloomStage)), 26, NextColor);
            UIKit.MakeLabel(nc, g.HeirloomLead, 24, Theme.InkMuted).horizontalOverflow = HorizontalWrapMode.Wrap;

            var w = g.HeirloomWatch;
            if (g.HeirloomStage == HeirloomStep.Repair && w != null)
            {
                var row = UIKit.MakeRow(card, 18f);
                var icon = WatchIcon.Create(row, w.Model, 120f, w.defects);
                UIKit.FixedSize(icon.gameObject, 120f, 120f * WatchIcon.Aspect);
                var col = UIKit.MakeColumn(row, 4f, 1f);
                UIKit.MakeBold(col, w.Model.FullName, 28, Theme.Ink);
                UIKit.MakeLabel(col, "Seri no " + Heirloom.Serial, 22, Theme.InkMuted);
                if (w.defects != 0)
                    UIKit.MakeBold(col, Repairs.Names(w.defects), 22, Theme.Hex(0xB23A2E)).horizontalOverflow = HorizontalWrapMode.Wrap;
                int id = w.id;
                UIKit.MakeButton(card, "BAKIMA AL", ButtonStyle.Gold, () => RepairWorkshop.Open(Ui, id, GameUI.Place.Collection),
                    "wrench", 110f, 36, "kendin yap ya da ustaya ver");
            }
            else if (g.HeirloomStage == HeirloomStep.Buyer)
            {
                long price = g.HeirloomOffer;
                var buy = UIKit.MakeButton(card, "GERİ SATIN AL", ButtonStyle.Gold, Act(g.BuyHeirloomFromBuyer), "coin", 110f, 36,
                    Money.Format(price) + "  ·  " + g.HeirloomBuyer);
                UIKit.SetInteractable(buy, g.State.money >= price && g.Phase != DayPhase.Evening);
                if (g.State.money < price)
                    UIKit.MakeLabel(card, "Kasada " + Money.Format(price) + " olunca alabilirsin; teklif bekliyor.", 22, Theme.InkMuted);
            }
        }

        /// <summary>Görev bitti: dedenin saati duvarın başköşesinde, kendi büyük çerçevesinde (satılık değil).</summary>
        private void HeirloomFrame(RectTransform list)
        {
            var w = Game.HeirloomWatch;
            if (w == null) return;
            const float height = 520f;
            var frame = UIKit.MakePanel(list, FrameColor, 22f, "HeirloomFrame");
            UIKit.SetLayout(frame.gameObject, minHeight: height, preferredHeight: height);
            UIKit.AddShadow(frame, new Color(0f, 0f, 0f, 0.5f), 8f);
            frame.raycastTarget = true;
            var mat = UIKit.MakePanel(frame.transform, MatColor, 16f, "Mat");
            UIKit.Stretch(mat.rectTransform, 16f, 16f, 16f, 16f);

            var tag = UIKit.MakeTag(mat.transform, "BAŞKÖŞE", FrameColor, Theme.OnGold, 22, 40f, "crown");
            UIKit.IgnoreLayout(tag.gameObject);
            UIKit.PlaceTop(tag, 0f, 16f, 210f, 40f);
            var icon = WatchIcon.Create(mat.transform, w.Model, 200f, w.defects);
            UIKit.PlaceTop(icon, 0f, 66f, 200f, 200f * WatchIcon.Aspect);
            var title = UIKit.MakeBold(mat.transform, "DEDENİN SAATİ", 34, Theme.GoldLight, TextAnchor.MiddleCenter);
            UIKit.PlaceBottom(title.rectTransform, 0f, 92f, 640f, 46f);
            var engraving = UIKit.MakeLabel(mat.transform, "\"" + Heirloom.Engraving + "\"", 22, Theme.TextSoft, TextAnchor.MiddleCenter,
                FontStyle.Italic);
            UIKit.PlaceBottom(engraving.rectTransform, 0f, 52f, 680f, 36f);
            var info = UIKit.MakeBold(mat.transform, "satılık değil  ·  prestij +" + Heirloom.Prestige, 22, Theme.TextMuted,
                TextAnchor.MiddleCenter);
            UIKit.PlaceBottom(info.rectTransform, 0f, 16f, 600f, 32f);
            UIKit.AddButton(frame, OpenHeirloom);
        }

        /// <summary>Başköşedeki saate dokununca: 3D bak ya da hikâyeyi yeniden oku.</summary>
        private void OpenHeirloom()
        {
            var g = Game;
            var w = g.HeirloomWatch;
            if (w == null) return;
            var modal = Modal.Open(Ui.OverlayLayer, "Dedenin Saati", "museum");
            var head = UIKit.MakeRow(modal.Body, 24f);
            var icon = WatchIcon.Create(head, w.Model, 170f, w.defects);
            UIKit.FixedSize(icon.gameObject, 170f, 170f * WatchIcon.Aspect);
            var col = UIKit.MakeColumn(head, 6f);
            UIKit.MakeBold(col, w.Model.FullName, 32, Theme.GoldLight);
            UIKit.MakeLabel(col, "Seri no " + Heirloom.Serial, 26, Theme.TextSoft);
            UIKit.MakeLabel(col, Heirloom.Grandfather + "'nın saati", 26, Theme.TextSoft);
            UIKit.MakeBold(col, "Prestij +" + Heirloom.Prestige, 30, Theme.GoldLight);
            UIKit.MakeLabel(modal.Body, "Kapağın içinde: \"" + Heirloom.Engraving + "\"", 26, Theme.TextMuted, TextAnchor.MiddleCenter,
                FontStyle.Italic).horizontalOverflow = HorizontalWrapMode.Wrap;

            var buttons = UIKit.MakeRow(modal.Body, 16f, true);
            var view = UIKit.MakeButton(buttons, "3D BAK", ButtonStyle.Dark, () => Watch3DViewer.Open(Ui.OverlayLayer, g.HeirloomWatch),
                "watch", 96f, 30);
            UIKit.EqualWidth(view);
            var story = UIKit.MakeButton(buttons, "HİKÂYE", ButtonStyle.Gold, () =>
            {
                modal.Close();
                HeirloomEnding.Show(Ui, true);
            }, "doc", 96f, 30);
            UIKit.EqualWidth(story);
            UIKit.MakeButton(modal.Body, "Kapat", ButtonStyle.Dark, modal.Close, "x", 90f, 32);
        }

        // ------------------------------------------------------------------
        //  Setler
        // ------------------------------------------------------------------

        private void Sets(RectTransform list)
        {
            var g = Game;
            var title = UIKit.MakeLabel(list, "SETLER", Theme.FontTitle, Theme.TextWarm, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.AddShadow(title);
            UIKit.MakeLabel(list, "Tamamlanan her set günlük bilet gelirini %" + Mathf.RoundToInt((float)Collection.SetIncomeBonus * 100f) +
                                  " ve prestiji +" + Collection.SetPrestige + " artırır. İlk tamamlayışta setteki saatlerin değerinin %" +
                                  Mathf.RoundToInt((float)Collection.SetRewardRate * 100f) + "'i ve itibar ödül olarak gelir.",
                Theme.FontSmall, Theme.TextMuted).horizontalOverflow = HorizontalWrapMode.Wrap;

            // Önce tamam olanlar, sonra en çok ilerleyenler
            var sets = new List<CollectionSet>(Collection.Sets);
            var coll = g.State.collection;
            sets.Sort((a, b) =>
            {
                float pa = Collection.Progress(a, coll) / (float)a.Needed, pb = Collection.Progress(b, coll) / (float)b.Needed;
                return pb.CompareTo(pa);
            });
            foreach (var set in sets) SetCard(list, set);
        }

        private void SetCard(RectTransform list, CollectionSet set)
        {
            var g = Game;
            var coll = g.State.collection;
            int have = Collection.Progress(set, coll), need = set.Needed;
            bool complete = have >= need;
            bool claimed = g.State.collectionSets.Contains(set.Id);

            var card = UIKit.MakeCard(list, complete ? Theme.Hex(0x2E3A1E) : null, 22, 8);
            var row = UIKit.MakeRow(card, 16f);
            UIKit.MakeIcon(row, SetIcon(set), 52f, complete ? Theme.PositiveText : Theme.GoldLight);
            var col = UIKit.MakeColumn(row, 0f, 1f);
            UIKit.MakeBold(col, set.Name, 30, complete ? Theme.PositiveText : Theme.Text);
            var d = UIKit.MakeLabel(col, set.Description, 22, Theme.TextMuted);
            d.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.MakeTag(row, have + " / " + need, complete ? Theme.Positive : Theme.Shade, Theme.Text, 26, 48f);

            // İlerleme çubuğu
            var bar = UIKit.MakePanel(card, new Color(0f, 0f, 0f, 0.35f), 8f, "Bar");
            UIKit.SetLayout(bar.gameObject, minHeight: 16f, preferredHeight: 16f);
            var fill = UIKit.MakePanel(bar.transform, complete ? Theme.Positive : Theme.Gold, 8f, "Fill");
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = new Vector2(need > 0 ? Mathf.Clamp01(have / (float)need) : 0f, 1f);
            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;

            string status = claimed
                ? (complete ? "Tamam! Ödülü alındı, bonusu işliyor." : "Ödülü alındı; tekrar tamamlarsan bonusu yine işler.")
                : complete ? "Tamam!" : "Ödül: değerin %" + Mathf.RoundToInt((float)Collection.SetRewardRate * 100f) + "'i ve itibar +" + set.Reputation;
            UIKit.MakeLabel(card, status, 22, claimed ? Theme.PositiveText : Theme.TextSoft);
        }

        private static string SetIcon(CollectionSet set)
        {
            switch (set.Kind)
            {
                case CollectionSetKind.Brand: return "crown";
                case CollectionSetKind.Category: return Trends.Icon(set.Category);
                default: return "trophy";
            }
        }
    }
}
