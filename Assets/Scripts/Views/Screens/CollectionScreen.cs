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
