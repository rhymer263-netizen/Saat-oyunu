using System.Collections.Generic;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    // Toptancı: Yetkili bayi kataloğu — marka marka basılı katalog sayfaları, resimli ızgara. Sadece daha önce
    // SATTIĞIN modeller sipariş verilebilir; diğerleri katalogda kilitli görünür.
    public sealed partial class SupplierScreen
    {
        private static readonly Color DealerBlue = Theme.Hex(0x1F3A8A);
        private static readonly Color DealerGold = Theme.Hex(0xE8C15A);
        private static readonly Color PhotoFill = Theme.Hex(0xFFFDF8);
        private static readonly Color PhotoBack = Theme.Hex(0xE9E1D3);
        private static readonly Color LockVeil = new Color(0.94f, 0.91f, 0.86f, 0.72f);

        private const int CatalogColumns = 3;
        private const float TileHeight = 400f;
        private const float PhotoHeight = 250f;

        /// <summary>Katalog süzgeci: -1 = sadece açık modeller, yoksa o sınıfın bütün modelleri (WatchTier).</summary>
        private static int _catalogFilter = -1;

        private static readonly WatchTier[] CatalogTiers =
            { WatchTier.Ekonomik, WatchTier.OrtaSegment, WatchTier.Premium, WatchTier.Luks, WatchTier.UltraLuks };

        private static readonly string[] CatalogTierLabels = { "EKONOMİK", "ORTA", "PREMİUM", "LÜKS", "ULTRA LÜKS" };

        private string DealerGreeting()
        {
            var g = Game;
            if (g.ReadyDealerOrders > 0) return "Bayiden siparişin geldi, arkada bekliyor! Vitrinde yer aç, gel teslim al.";
            if (g.DealerModels.Count == 0)
                return "Bu katalog yetkili bayinin. Bayi bir modeli ancak onu satmış dükkâna verir: önce bir tane sat!";
            return "Yetkili bayinin kataloğu! Sattığın modelleri sipariş ederim: sıfır, kutulu, garanti belgeli. Kâr az ama mal sağlam.";
        }

        private void BuildDealer(RectTransform list)
        {
            var g = Game;
            bool closed = g.Phase == DayPhase.Evening;

            // Kapak
            var head = UIKit.MakeCard(list, DealerBlue, 28, 12f, false);
            var row = UIKit.MakeRow(head, 18f);
            UIKit.MakeIcon(row, "watch", 70f, DealerGold);
            var col = UIKit.MakeColumn(row, 2f, 1f);
            UIKit.MakeBold(col, "YETKİLİ BAYİ KATALOĞU", 34, DealerGold);
            var d = UIKit.MakeLabel(col, "Sıfır, kutulu ve garanti belgeli. Sadece daha önce SATTIĞIN modeller açık. Fiyat piyasaya " +
                                         "yakın: kâr payı düşük ama saat tam takım ve istediğin model.", 24, Theme.TextSoft);
            d.horizontalOverflow = HorizontalWrapMode.Wrap;
            var tiles = UIKit.MakeRow(head, 12f, true);
            UIKit.MakeTile(tiles, "coin", null, Money.Format(g.State.money), "kasan", 100f, 30);
            UIKit.MakeTile(tiles, "truck", DealerGold, g.OpenDealerOrders.Count + " / " + Dealer.MaxOpenOrders, "açık sipariş", 100f, 30);
            UIKit.MakeTile(tiles, "key", Theme.PositiveText, g.DealerModels.Count.ToString(), "açık model", 100f, 30);
            if (closed) UIKit.MakeWarning(head, "Mesai bitti. Bayi yarın sabah sipariş alır.", Theme.TextSoft, "moon");

            // Siparişlerim: açıklar ve son iki günde kapananlar
            var orders = new List<DealerOrder>(g.State.dealerOrders);
            orders.Reverse();
            orders = orders.FindAll(o => o.Open || o.doneDay >= g.State.day - 2);
            if (orders.Count > 0)
            {
                Section(list, "Siparişlerim");
                foreach (var o in orders) OrderRow(list, o, closed);
            }

            // Süzgeç: açık modeller ya da bir sınıfın bütün sayfası
            Section(list, "Katalog");
            // Altı düğme iki sıra: açık modeller + 5 sınıf
            var filters = UIKit.MakeRow(list, 10f, true);
            FilterButton(filters, -1, "AÇIK (" + g.DealerModels.Count + ")");
            for (int i = 0; i < CatalogTiers.Length; i++)
            {
                if (i == 2) filters = UIKit.MakeRow(list, 10f, true);
                FilterButton(filters, (int)CatalogTiers[i], CatalogTierLabels[i]);
            }

            // Modelleri markaya göre sayfalara ayır (katalogdaki sırayla)
            var brands = new List<string>();
            var pages = new Dictionary<string, List<WatchModel>>();
            foreach (var m in Catalog.Models)
            {
                if (!Dealer.Sells(m)) continue;
                bool open = g.HasSold(m.Id);
                if (_catalogFilter < 0 ? !open : (int)m.Tier != _catalogFilter) continue;
                List<WatchModel> page;
                if (!pages.TryGetValue(m.Brand, out page))
                {
                    page = new List<WatchModel>();
                    pages[m.Brand] = page;
                    brands.Add(m.Brand);
                }
                page.Add(m);
            }

            if (brands.Count == 0)
            {
                var empty = UIKit.MakePaper(list, 32, 10f);
                var t = UIKit.MakeLabel(empty, _catalogFilter < 0
                    ? "Henüz açık model yok. Bayi bir modeli ancak onu satmış dükkâna verir: müşteriden, toptancıdan ya da " +
                      "mezattan aldığın markalı bir saati sat, o model burada açılsın. Kilitli sayfalara bakmak için yukarıdan bir sınıf seç."
                    : "Bu sınıfta bayisi olan model yok.", 28, Theme.Ink);
                t.horizontalOverflow = HorizontalWrapMode.Wrap;
                return;
            }
            foreach (string b in brands) CatalogPage(list, b, pages[b], closed);
        }

        private void FilterButton(RectTransform row, int filter, string label)
        {
            bool on = _catalogFilter == filter;
            var b = UIKit.MakeButton(row, label, on ? ButtonStyle.Blue : ButtonStyle.Dark, () =>
            {
                if (_catalogFilter == filter) return;
                _catalogFilter = filter;
                Ui.RefreshNow();
            }, null, 70f, 22);
            UIKit.EqualWidth(b);
        }

        /// <summary>Bir markanın katalog sayfası: başlık ve 3 sütunlu resimli ızgara.</summary>
        private void CatalogPage(RectTransform list, string brand, List<WatchModel> models, bool closed)
        {
            var g = Game;
            var page = UIKit.MakePaper(list, 22, 14f);

            int open = 0, total = 0;
            foreach (var m in Catalog.Models)
                if (m.Brand == brand)
                {
                    total++;
                    if (g.HasSold(m.Id)) open++;
                }

            var head = UIKit.MakeRow(page, 12f);
            var name = UIKit.MakeLabel(head, UIKit.UpperTr(brand), 44, Theme.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.SetLayout(name.gameObject, flexibleWidth: 1f);
            int loyalty = g.DealerLoyalty(brand);
            if (loyalty > 0)
                UIKit.MakeTag(head, "sadakat " + loyalty + "/" + Dealer.MaxLoyalty, DealerBlue, Theme.Text, 22, 44f, "star");
            UIKit.MakeBold(head, open + "/" + total + " açık", 24, Theme.InkMuted, TextAnchor.MiddleRight);
            UIKit.MakeDivider(page, Theme.CreamBorder, 3f);

            RectTransform row = null;
            for (int i = 0; i < models.Count; i++)
            {
                if (i % CatalogColumns == 0)
                {
                    row = UIKit.MakeRow(page, 14f, true);
                    UIKit.SetLayout(row.gameObject, minHeight: TileHeight, preferredHeight: TileHeight);
                    row.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = true;
                }
                CatalogTile(row, models[i], closed);
            }
            // Son satırı boş hücrelerle doldur (resimler aynı boyda kalsın)
            if (row != null)
                for (int i = models.Count % CatalogColumns; i != 0 && i < CatalogColumns; i++)
                {
                    var spacer = UIKit.MakeRect("Empty", row);
                    UIKit.SetLayout(spacer.gameObject, preferredWidth: 0f, flexibleWidth: 1f);
                }
        }

        private void CatalogTile(RectTransform row, WatchModel m, bool closed)
        {
            var g = Game;
            bool open = g.HasSold(m.Id);

            var tile = UIKit.MakePanel(row, PhotoFill, 18f, "Tile");
            UIKit.MakeOutline(tile.transform, Theme.CreamBorder, 18f);
            UIKit.SetLayout(tile.gameObject, preferredWidth: 0f, flexibleWidth: 1f, minHeight: TileHeight);

            // Stüdyo fotoğrafı: açık zemin, altta yumuşak gölge, sınıf renginde ince şerit
            var photo = UIKit.MakePanel(tile.transform, PhotoBack, 14f, "Photo");
            UIKit.Stretch(photo.rectTransform, 10f, 10f, 10f, TileHeight - 10f - PhotoHeight);
            var glow = UIKit.MakeCircle(photo.transform, new Color(1f, 1f, 1f, 0.55f), "Glow");
            UIKit.Place(glow.rectTransform, 210f, 210f, 0f, 6f);
            var shadow = UIKit.MakeCircle(photo.transform, new Color(0f, 0f, 0f, 0.14f), "Shadow");
            UIKit.Place(shadow.rectTransform, 120f, 22f, 0f, -PhotoHeight * 0.5f + 20f);
            var pic = WatchIcon.Create(photo.transform, m, 150f);
            UIKit.Place(pic, 150f, 150f * WatchIcon.Aspect, 0f, 4f);
            var strip = UIKit.MakePanel(photo.transform, Theme.TierColor(m.Tier), 0f, "Tier");
            UIKit.Set(strip.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 0f), new Vector2(80f, 8f));

            if (!open)
            {
                var veil = UIKit.MakePanel(photo.transform, LockVeil, 14f, "Locked");
                UIKit.Stretch(veil.rectTransform);
                var badge = UIKit.MakeCircle(photo.transform, Theme.Ink, "Lock");
                UIKit.Place(badge.rectTransform, 76f, 76f);
                var ic = UIKit.MakeIcon(badge.transform, "lock", 44f, Theme.Cream);
                UIKit.Place(ic.rectTransform, 44f, 44f);
            }

            // Bu modelden yoldaki / gelen sipariş
            foreach (var o in g.OpenDealerOrders)
                if (o.modelId == m.Id)
                {
                    bool ready = o.Status == DealerOrderStatus.Ready;
                    var tag = UIKit.MakeTag(photo.transform, ready ? "GELDİ" : "YOLDA", ready ? Theme.Warning : DealerBlue, Theme.Text, 20, 38f, "truck");
                    UIKit.IgnoreLayout(tag.gameObject);
                    UIKit.FitContent(tag.gameObject, true, false);
                    UIKit.Set(tag, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(8f, -14f), new Vector2(0f, 38f));
                    break;
                }

            // Yazılar
            var text = UIKit.MakeRect("Text", tile.transform);
            UIKit.Stretch(text, 14f, 14f, PhotoHeight + 18f, 12f);
            var v = UIKit.VStack(text.gameObject, 2f, 0, TextAnchor.UpperCenter);
            v.childForceExpandHeight = false;
            var nm = UIKit.MakeLabel(text, m.Name, 24, Theme.Ink, TextAnchor.UpperCenter, FontStyle.Bold);
            nm.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.SetLayout(nm.gameObject, minHeight: 62f, preferredHeight: 62f);
            if (open)
            {
                UIKit.MakeBold(text, Money.Format(g.DealerPrice(m)), 28, DealerBlue, TextAnchor.MiddleCenter);
                int days = g.DealerDays(m);
                UIKit.MakeLabel(text, Dealer.OnWaitlist(m) ? "bekleme " + days + " gün" : days == 1 ? "yarın teslim" : days + " günde teslim",
                    20, Dealer.OnWaitlist(m) ? Theme.Hex(0xB0601E) : Theme.InkMuted, TextAnchor.MiddleCenter);
            }
            else
            {
                UIKit.MakeBold(text, "Bir kez sat, açılsın", 21, Theme.InkMuted, TextAnchor.MiddleCenter);
                UIKit.MakeLabel(text, "piyasa " + Money.Format(Dealer.NewValue(m)), 20, Theme.InkMuted, TextAnchor.MiddleCenter);
            }

            var model = m;
            UIKit.AddButton(tile, () => ModelSheet(model, closed));
        }

        /// <summary>Katalogda bir modele dokununca: büyük resim, fiyat ve sipariş.</summary>
        private void ModelSheet(WatchModel m, bool closed)
        {
            var g = Game;
            bool open = g.HasSold(m.Id);
            long price = g.DealerPrice(m);
            long value = Dealer.NewValue(m);
            int days = g.DealerDays(m);
            int loyalty = g.DealerLoyalty(m.Brand);
            int margin = price > 0 ? Mathf.RoundToInt((value - price) * 100f / price) : 0;

            var modal = Modal.Open(Ui.OverlayLayer, m.Name, null);
            var body = modal.Body;

            var brandRow = UIKit.MakeRow(body, 12f);
            brandRow.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            UIKit.MakeBold(brandRow, UIKit.UpperTr(m.Brand), 30, Theme.TierColor(m.Tier));
            TierTag(brandRow, m.Tier, 24, 44f);
            CategoryRow(body, m, 22, 40f, TextAnchor.MiddleCenter);

            // Büyük fotoğraf
            var photo = UIKit.MakePanel(body, PhotoBack, 26f, "Photo");
            UIKit.SetLayout(photo.gameObject, minHeight: 420f, preferredHeight: 420f);
            var glow = UIKit.MakeCircle(photo.transform, new Color(1f, 1f, 1f, 0.6f), "Glow");
            UIKit.Place(glow.rectTransform, 360f, 360f, 0f, 6f);
            var pic = WatchIcon.Create(photo.transform, m, 250f);
            UIKit.Place(pic, 250f, 250f * WatchIcon.Aspect, 0f, 6f);
            if (!open)
            {
                var veil = UIKit.MakePanel(photo.transform, LockVeil, 26f, "Locked");
                UIKit.Stretch(veil.rectTransform);
                var badge = UIKit.MakeCircle(photo.transform, Theme.Ink, "Lock");
                UIKit.Place(badge.rectTransform, 110f, 110f);
                var ic = UIKit.MakeIcon(badge.transform, "lock", 64f, Theme.Cream);
                UIKit.Place(ic.rectTransform, 64f, 64f);
            }

            UIKit.MakeInfoRow(body, "Piyasa (sıfır, tam takım)", Money.Format(value), Theme.TextWarm, 30);
            if (open)
            {
                UIKit.MakeInfoRow(body, "Bayi fiyatı", Money.Format(price), Theme.Text, 30);
                UIKit.MakeInfoRow(body, "Kâr payı", "~%" + margin, margin > 0 ? Theme.PositiveText : Theme.TextMuted, 30);
                UIKit.MakeInfoRow(body, "Teslim", Dealer.OnWaitlist(m) ? "bekleme listesi, " + days + " gün" : days == 1 ? "yarın sabah" : days + " gün",
                    Dealer.OnWaitlist(m) ? Theme.Warning : Theme.Text, 30);
                UIKit.MakeInfoRow(body, "Markada sadakatin", loyalty + " / " + Dealer.MaxLoyalty, Theme.Text, 30);
            }
            else
            {
                var t = UIKit.MakeLabel(body, "Bu modeli henüz hiç satmadın. Bayi sadece satabildiğin malı verir: bir tanesini " +
                                              "müşteriden, toptancıdan ya da mezattan bulup sat, bu sayfa açılsın.", 28, Theme.Warning,
                    TextAnchor.MiddleCenter);
                t.horizontalOverflow = HorizontalWrapMode.Wrap;
            }

            UIKit.MakeSpacer(body, 4f);
            var buttons = UIKit.MakeRow(body, 16f, true);
            int seed = m.Id.GetHashCode() & 0xFFFF;
            var look = UIKit.MakeButton(buttons, "3D İNCELE", ButtonStyle.Dark,
                () => Watch3DViewer.Open(Ui.OverlayLayer, m, WatchCondition.Sifir, 0, seed), "watch", 100f, 30);
            UIKit.EqualWidth(look);
            if (open)
            {
                var can = g.CanOrderFromDealer(m);
                string id = m.Id;
                var buy = UIKit.MakeButton(buttons, "SİPARİŞ VER", ButtonStyle.Blue, () =>
                {
                    modal.Close();
                    Ui.Report(g.OrderFromDealer(id));
                }, "truck", 100f, 30, Money.Format(price));
                UIKit.EqualWidth(buy);
                UIKit.SetInteractable(buy, !closed && can.Ok);
                if (closed) UIKit.MakeWarning(body, "Mesai bitti: bayi yarın sabah sipariş alır.", Theme.TextMuted, "moon");
                else if (!can.Ok && !string.IsNullOrEmpty(can.Message)) UIKit.MakeWarning(body, can.Message, Theme.TextMuted, "info");
            }
            else
            {
                var shut = UIKit.MakeButton(buttons, "KİLİTLİ", ButtonStyle.Dark, null, "lock", 100f, 30);
                UIKit.EqualWidth(shut);
                UIKit.SetInteractable(shut, false);
            }
        }

        private void OrderRow(RectTransform list, DealerOrder o, bool closed)
        {
            var g = Game;
            var card = UIKit.MakeCard(list, null, 22, 8f);
            var row = UIKit.MakeRow(card, 16f);
            var icon = WatchIcon.Create(row, o.Model, 80f);
            UIKit.FixedSize(icon.gameObject, 80f, 80f * WatchIcon.Aspect);
            var col = UIKit.MakeColumn(row, 2f, 1f);
            UIKit.MakeBold(col, o.Model.FullName, 28, Theme.Text);
            var status = o.Status == DealerOrderStatus.Ready ? Theme.Warning
                : o.Status == DealerOrderStatus.Delivered ? Theme.PositiveText
                : o.Status == DealerOrderStatus.Cancelled ? Theme.TextDim : Theme.TextSoft;
            UIKit.MakeBold(col, Dealer.StatusText(o, g.State.day), 24, status);
            UIKit.MakeLabel(col, "Ödenen " + Money.Format(o.price), 22, Theme.TextMuted);

            int id = o.id;
            if (o.Status == DealerOrderStatus.Ready)
            {
                var b = UIKit.MakeButton(card, "TESLİM AL", ButtonStyle.Green, Act(() => g.ClaimDealerOrder(id)), "check", 80f, 28,
                    g.InventoryFull ? "önce vitrinde yer aç" : "vitrine koy");
                UIKit.SetInteractable(b, !closed && !g.InventoryFull);
            }
            else if (o.Status == DealerOrderStatus.OnTheWay)
            {
                long refund = Dealer.CancelRefund(o);
                var b = UIKit.MakeButton(card, "İPTAL ET", ButtonStyle.Dark, Act(() => g.CancelDealerOrder(id)), "x", 72f, 24,
                    Money.Format(refund) + " iade · %" + Mathf.RoundToInt((float)Dealer.CancelFee * 100f) + " kesinti");
                UIKit.SetInteractable(b, !closed);
            }
        }
    }
}
