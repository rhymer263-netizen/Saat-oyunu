using System;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    // Toptancı: yetkili bayinin dergisi (Core/Mini/MiniMagazine). Sayfası parmakla çevrilir, dokunulan saat panelde açılır.
    // Sadece daha önce SATTIĞIN modeller sipariş verilebilir; diğerleri dergide kilitli görünür.
    public sealed partial class SupplierScreen
    {
        private const int TileColumns = 3;

        /// <summary>Dergi kaldığı sayfadan açılır (oyun açıkken).</summary>
        private static int _magazinePage;

        private MiniVenue OpenMagazine()
        {
            var g = Game;
            var magazine = new MiniMagazine(Vendor, g.State.day, _magazinePage, Environment.TickCount);
            magazine.Changed = () =>
            {
                _magazinePage = magazine.Page;
                Ui.RefreshNow();
            };
            if (g.ReadyDealerOrders > 0) magazine.TurnTo(magazine.PageOf(MagazinePageKind.Slip));
            return magazine;
        }

        private void DealerPanel(RectTransform panel)
        {
            var magazine = (MiniMagazine)_scene;
            if (magazine.Selected != null) ModelPanel(panel, magazine, magazine.Selected);
            else if (magazine.Current.Kind == MagazinePageKind.Slip) SlipPanel(panel, magazine);
            else CoverPanel(panel, magazine);
        }

        private static void Wide(Button b, float share = 1f) => UIKit.SetLayout(b.gameObject, preferredWidth: 0f, flexibleWidth: share);

        // ------------------------------------------------------------------
        //  Seçilen model

        private void ModelPanel(RectTransform panel, MiniMagazine magazine, WatchModel m)
        {
            var g = Game;
            bool closed = g.Phase == DayPhase.Evening, open = g.HasSold(m.Id);
            long price = g.DealerPrice(m), value = Money.RoundNice(Dealer.NewValue(m) * g.FxMultiplier(m));
            int days = g.DealerDays(m), loyalty = g.DealerLoyalty(m.Brand);
            int margin = price > 0 ? Mathf.RoundToInt((value - price) * 100f / price) : 0;

            var row = UIKit.MakeRow(panel, 14f);
            var col = UIKit.MakeColumn(row, 2f);
            UIKit.MakeBold(col, BrandText(m), 26, Theme.TierColor(m.Tier));
            UIKit.AddShadow(UIKit.MakeBold(col, m.Name, 42, Theme.Text));
            var tags = UIKit.MakeColumn(row, 8f, 0f, TextAnchor.MiddleRight);
            TierTag(tags, m.Tier, 25, 44f);
            CategoryTag(tags, m, 21, 40f, 2);

            var tiles = UIKit.MakeRow(panel, 12f, true);
            UIKit.MakeTile(tiles, "search", Theme.TextSoft, Money.Format(value), "piyasa (tam takım)", 100f, 31);
            if (open) UIKit.MakeTile(tiles, "arrowup", Theme.PositiveText, "~%" + margin, "kâr payın", 100f, 31, Theme.PositiveText);
            else UIKit.MakeTile(tiles, "lock", Theme.TextMuted, "Kapalı", "bir kez sat, açılsın", 100f, 31, Theme.TextMuted);
            UIKit.MakeTile(tiles, "truck", Theme.TextSoft, days == 1 ? "Yarın" : days + " gün", Dealer.OnWaitlist(m) ? "bekleme listesi" : "teslim", 100f, 31,
                Dealer.OnWaitlist(m) ? Theme.Warning : Theme.Text);

            var can = g.CanOrderFromDealer(m);
            string note = !open ? "Bir tanesini müşteriden, raftan ya da mezattan al, sat. Bayi o zaman verir."
                : closed ? "Mesai bitti. Bayi yarın sabah sipariş alır."
                : !can.Ok && !string.IsNullOrEmpty(can.Message) ? can.Message
                : loyalty > 0 ? m.Brand + " sadakatin " + loyalty + " / " + Dealer.MaxLoyalty + ". Aldıkça fiyat düşer."
                : "Sıfır, kutulu, garanti belgeli ve orijinal.";
            bool bad = open && (closed || !can.Ok);
            var line = UIKit.MakeLabel(panel, note, 25, bad ? Theme.Warning : Theme.TextMuted, TextAnchor.MiddleCenter);
            line.horizontalOverflow = HorizontalWrapMode.Wrap;

            var buttons = UIKit.MakeRow(panel, 14f, true);
            int seed = m.Id.GetHashCode() & 0xFFFF;
            Wide(UIKit.MakeButton(buttons, "3D İNCELE", ButtonStyle.Dark, () => Watch3DViewer.Open(Ui.OverlayLayer, m, WatchCondition.Sifir, 0, seed), "search", 112f, 32));
            if (!open)
            {
                var shut = UIKit.MakeButton(buttons, "ÖNCE BİR TANE SAT", ButtonStyle.Dark, null, "lock", 112f, 32);
                Wide(shut, 1.5f);
                UIKit.SetInteractable(shut, false);
                return;
            }
            var buy = UIKit.MakeButton(buttons, "SİPARİŞ VER  ·  " + Money.Format(price), ButtonStyle.Gold, () =>
            {
                var r = g.OrderFromDealer(m.Id);
                Ui.Report(r);
                if (!r.Ok) return;
                magazine.Stamp(m);
                Ui.RefreshNow();
            }, "truck", 112f, 32);
            Wide(buy, 1.5f);
            UIKit.SetInteractable(buy, !closed && can.Ok);
        }

        // ------------------------------------------------------------------
        //  Kapak, içindekiler, yazı sayfaları

        private void CoverPanel(RectTransform panel, MiniMagazine magazine)
        {
            var g = Game;
            int open = g.DealerModels.Count, orders = g.OpenDealerOrders.Count;
            Head(panel, "doc", Magazine.Title + "  ·  " + Magazine.Issue(g.State.day) + ". SAYI",
                "Bayi, sattığın modeli sana açar: sıfır, kutulu, belgeli. Sayfayı kaydırarak çevir, beğendiğine dokun.");
            var tiles = UIKit.MakeRow(panel, 12f, true);
            UIKit.MakeTile(tiles, "key", Theme.PositiveText, open.ToString(), "sana açık model", 100f, 31);
            UIKit.MakeTile(tiles, "truck", Theme.GoldLight, orders + " / " + Dealer.MaxOpenOrders, "açık sipariş", 100f, 31);
            var buttons = UIKit.MakeRow(panel, 14f, true);
            var mine = UIKit.MakeButton(buttons, "AÇIK MODELLERİM", ButtonStyle.Gold, () => OpenModels(magazine), "key", 112f, 32, open == 0 ? "önce bir saat sat" : null);
            Wide(mine);
            UIKit.SetInteractable(mine, open > 0);
            Wide(UIKit.MakeButton(buttons, "SİPARİŞLERİM", ButtonStyle.Dark, () =>
            {
                magazine.TurnTo(magazine.PageOf(MagazinePageKind.Slip));
                magazine.Changed();
            }, "truck", 112f, 32));
        }

        /// <summary>Sipariş verilebilen modeller; dokununca dergi o sayfayı açar.</summary>
        private void OpenModels(MiniMagazine magazine)
        {
            var g = Game;
            var modal = Modal.Open(Ui.OverlayLayer, "Sana Açık Modeller", "key");
            var models = g.DealerModels;
            var holder = UIKit.MakeRect("Models", modal.Body);
            float height = Mathf.Min(1180f, (models.Count + TileColumns - 1) / TileColumns * 344f + 6f);
            UIKit.SetLayout(holder.gameObject, minHeight: height, preferredHeight: height);
            RectTransform list, row = null;
            UIKit.MakeScroll(holder, out list, 4f, 4f, 14f, 0);
            for (int i = 0; i < models.Count; i++)
            {
                if (i % TileColumns == 0) row = UIKit.MakeRow(list, 14f, true);
                var m = models[i];
                var tile = UIKit.MakePanel(row, Theme.Cream, 18f, "Tile");
                UIKit.MakeOutline(tile.transform, Theme.CreamBorder, 18f);
                UIKit.SetLayout(tile.gameObject, preferredWidth: 0f, flexibleWidth: 1f, minHeight: 330f, preferredHeight: 330f);
                var icon = WatchIcon.Create(tile.transform, m, 130f);
                UIKit.Place(icon, 130f, 130f * WatchIcon.Aspect, 0f, 58f);
                var text = UIKit.MakeRect("Text", tile.transform);
                UIKit.Stretch(text, 10f, 10f, 206f, 8f);
                UIKit.VStack(text.gameObject, 0f, 0, TextAnchor.UpperCenter).childForceExpandHeight = false;
                UIKit.MakeBold(text, m.Brand, 22, Theme.TierColor(m.Tier), TextAnchor.MiddleCenter);
                UIKit.FitTextHeight(UIKit.MakeBold(text, m.Name, 24, Theme.Ink, TextAnchor.MiddleCenter), 24);
                UIKit.MakeBold(text, Money.Format(g.DealerPrice(m)), 26, Theme.Hex(0x1F3A8A), TextAnchor.MiddleCenter);
                UIKit.AddButton(tile, () =>
                {
                    modal.Close();
                    magazine.Show(m);
                    magazine.Changed();
                });
            }
            for (int i = models.Count % TileColumns; i != 0 && i < TileColumns; i++)
                UIKit.SetLayout(UIKit.MakeRect("Empty", row).gameObject, preferredWidth: 0f, flexibleWidth: 1f);
        }

        // ------------------------------------------------------------------
        //  Sipariş fişi

        private void SlipPanel(RectTransform panel, MiniMagazine magazine)
        {
            var g = Game;
            var o = g.OpenDealerOrders.Find(x => x.id == magazine.SelectedOrder);
            if (o == null || o.Model == null)
            {
                Head(panel, "truck", "AÇIK SİPARİŞİN YOK", "Dergiden bir model seç, SİPARİŞ VER'e bas. Fişin burada durur, saat gelince buradan teslim alırsın.");
                var mine = UIKit.MakeButton(panel, "AÇIK MODELLERİM", ButtonStyle.Gold, () => OpenModels(magazine), "key", 112f, 34,
                    g.DealerModels.Count == 0 ? "önce bir saat sat" : null);
                UIKit.SetInteractable(mine, g.DealerModels.Count > 0);
                return;
            }
            bool closed = g.Phase == DayPhase.Evening, ready = o.Status == DealerOrderStatus.Ready;
            int id = o.id;
            var row = UIKit.MakeRow(panel, 16f);
            var icon = WatchIcon.Create(row, o.Model, 80f);
            UIKit.FixedSize(icon.gameObject, 80f, 80f * WatchIcon.Aspect);
            var col = UIKit.MakeColumn(row, 2f, 1f);
            UIKit.MakeBold(col, BrandText(o.Model), 25, Theme.TierColor(o.Model.Tier));
            UIKit.AddShadow(UIKit.MakeBold(col, o.Model.Name, 38, Theme.Text));
            UIKit.MakeBold(col, Dealer.StatusText(o, g.State.day), 26, ready ? Theme.PositiveText : Theme.TextSoft);

            if (ready)
            {
                UIKit.MakeLabel(panel, g.InventoryFull ? "Vitrinin dolu. Önce yer aç, sonra teslim al." : "Parası ödendi. Al, vitrine koy.", 26,
                    g.InventoryFull ? Theme.Warning : Theme.TextMuted, TextAnchor.MiddleCenter);
                var take = UIKit.MakeButton(panel, "TESLİM AL", ButtonStyle.Green, () =>
                {
                    Ui.Report(g.ClaimDealerOrder(id));
                    Ui.RefreshNow();
                }, "check", 112f, 38);
                UIKit.SetInteractable(take, !closed && !g.InventoryFull);
                return;
            }
            long refund = Dealer.CancelRefund(o);
            UIKit.MakeLabel(panel, "Ödenen " + Money.Format(o.price) + ". Vazgeçersen " + Money.Format(refund) + " geri alırsın.", 26, Theme.TextMuted,
                TextAnchor.MiddleCenter).horizontalOverflow = HorizontalWrapMode.Wrap;
            var cancel = UIKit.MakeButton(panel, "SİPARİŞİ İPTAL ET", ButtonStyle.Dark, () =>
            {
                Ui.Report(g.CancelDealerOrder(id));
                Ui.RefreshNow();
            }, "x", 112f, 34);
            UIKit.SetInteractable(cancel, !closed);
        }
    }
}
