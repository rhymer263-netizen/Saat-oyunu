using System;
using System.Collections.Generic;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;
using Security = SaatOyunu.Core.Security;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Vitrin: saatler camlı dolapta, kadife üstünde, etiketleriyle durur. Bir saate dokununca alttan
    /// açılan sayfada etiket fiyatı artırılıp azaltılır. Boş yerler toptancıya, kilitli yerler mobilyacıya götürür. Dükkândaki tezgâhın camından açılır.
    /// </summary>
    public sealed class InventoryScreen : ScreenView
    {
        private static readonly double[] QuickMarkups = { 1.0, 1.15, 1.3, 1.5 };
        private static readonly string[] QuickLabels = { "Piyasa", "+%15", "+%30", "+%50" };
        private static readonly string[] QuickHints = { "hızlı satış", "az kâr", "önerilen", "yüksek kâr" };

        // Dolabın ölçüleri (1000 birim genişlik; taslaktaki gibi)
        private const float CabinetWidth = 1000f;
        private const int Columns = 4;
        private const float Side = 30f;     // yan direkler
        private const float Crown = 96f;    // üst taç (plaket)
        private const float Base = 50f;     // alt kaide
        private const float ColumnWidth = (CabinetWidth - 2f * Side) / Columns; // 235
        private const float RowHeight = 300f;
        private const float WatchWidth = 172f;

        // Seçili saatin sayfası (kusurlu saatte bakım satırı için daha uzun)
        private const float SheetBaseHeight = 612f;
        private const float ExtrasRowHeight = 104f; // kutu/belge ve koleksiyon satırı
        private const float RepairRowHeight = 104f;
        private float _sheetHeight = SheetBaseHeight;

        private static readonly Color VelvetSlot = new Color(1f, 1f, 1f, 0.14f);
        private static readonly Color TagHole = Theme.Hex(0x4A3426);

        private int _selectedId = -1;
        private int _selectedRow = -1;
        private int _shownId = -1; // sayfası en son açılan saat (sayfa her yenilemede yeniden kaymasın)

        public InventoryScreen(GameUI ui) : base(ui)
        {
        }

        public override string StateKey => "vitrin";

        public override void OnShow()
        {
            _selectedId = -1;
            _shownId = -1;
        }

        public override void Build(ScreenHost host)
        {
            var g = Game;
            int pending = RepairWorkshop.PendingId(GameUI.Place.Cabinet);
            if (pending != 0 && g.FindWatch(pending) != null) _selectedId = pending;
            ShopRoom.Behind(host.Root, Game, 0.45f);

            var watches = new List<WatchItem>(g.State.inventory);
            watches.Sort((a, b) =>
            {
                int byTier = ((int)b.Model.Tier).CompareTo((int)a.Model.Tier);
                return byTier != 0 ? byTier : b.MarketValue.CompareTo(a.MarketValue);
            });

            var selected = _selectedId >= 0 ? g.FindWatch(_selectedId) : null;
            if (selected == null) _selectedId = -1;
            _sheetHeight = SheetBaseHeight + (selected != null && selected.defects != 0 ? RepairRowHeight : 0f);
            _selectedRow = -1;
            bool animate = _selectedId >= 0 && _selectedId != _shownId;
            _shownId = _selectedId;

            var list = host.MakeScroll(host.MiniRowBottom + 20f, selected != null ? _sheetHeight + 24f : 48f, 24f, 40);
            PoliceCard(list);
            OrderCard(list);
            ServiceCard(list);
            HeirloomRepairCard(list);
            Cabinet(list, watches);

            if (g.StockCount > g.DisplayCapacity)
            {
                var card = UIKit.MakeCard(list, Theme.Hex(0x4A2A14), 30, 8);
                UIKit.MakeWarning(card, "Bu dükkânın vitrini küçük: fazla saatleri satmadan yeni saat alamazsın.");
            }
            else if (g.StockCount == 0)
            {
                var card = UIKit.MakeCard(list, null, 30, 8);
                UIKit.MakeWarning(card, "Vitrinin boş. Müşterilerden saat alabilir, haritadaki toptancıdan sıfır saat getirebilir" +
                                        (g.State.shops.Count > 1 ? " ya da diğer dükkânlarından kuryeyle saat getirtebilirsin." : "sin."),
                    Theme.TextSoft, "info");
            }
            BranchesCard(list);

            var miniRow = MiniRowLeft(host);
            BackChip(miniRow, "Dükkân", () => Ui.GoTo(GameUI.Place.Shop));
            UIKit.MakeChip(miniRow, "search", Money.Format(g.StockMarketValue), GameUI.MiniChipHeight, 30, Theme.TextSoft,
                null, true);
            var museum = UIKit.MakeChip(miniRow, "museum", "Koleksiyon " + g.State.collection.Count + "/" + g.CollectionCapacity,
                GameUI.MiniChipHeight, 30, Theme.GoldLight, null, true);
            UIKit.AddButton(museum.GetComponent<Image>(), () => Ui.GoTo(GameUI.Place.Collection));
            if (g.StockCount > 0)
            {
                var labels = MiniChip(host, true, "tag", "Etiketler", Theme.Gold);
                UIKit.AddButton(labels.GetComponent<Image>(), OpenQuickPrices);
            }

            if (selected != null) Sheet(host.Root, selected, animate);
            else if (watches.Count > 0)
                Tutorial.Offer("cabinet",
                    TutorialStep.Tap("cab.slot", "Bir saate dokun"),
                    new TutorialStep
                    {
                        Target = "cab.plus", Or = "cab.minus",
                        Caption = "Fiyatı ayarla",
                    },
                    TutorialStep.Tap("cab.done", "Tamam'a bas"));
        }

        private bool _tagSlot;

        /// <summary>Kayıp mal ilanı: polisin aradığı seri numaralı saatler vitrindeyse teslim et ya da riski göze al.</summary>
        /// <summary>Diğer dükkânların vitrinleri: her dükkânın kendi saatleri var, kuryeyle gidip gelir.</summary>
        private void BranchesCard(RectTransform list)
        {
            var g = Game;
            if (g.State.shops.Count < 2) return;
            var card = UIKit.MakeCard(list, null, 26, 10f);
            UIKit.MakeBold(card, "Diğer dükkânlarının vitrinleri", 30, Theme.GoldLight);
            for (int i = 0; i < g.State.shops.Count; i++)
            {
                if (i == g.State.activeShop) continue;
                int index = i;
                var shop = g.State.shops[i];
                var teller = g.TellerOf(shop);
                var row = UIKit.MakeRow(card, 14f);
                UIKit.MakeIcon(row, "shop", 52f, Theme.TextSoft);
                var col = UIKit.MakeColumn(row, 0f, 1f);
                UIKit.MakeBold(col, shop.District.Name + "  ·  " + g.StockOf(shop).Count + "/" + g.CapacityOf(shop) + " saat", 28, Theme.Text);
                UIKit.MakeLabel(col, teller != null ? "Tezgâhtar " + teller.name + " alıp satıyor" : "Tezgâhtar yok: saatler satılmaz", 22,
                    teller != null ? Theme.TextMuted : Theme.NegativeText);
                var b = UIKit.MakeButton(row, "KURYE", ButtonStyle.Blue, () => CourierModal.Open(Ui, index), "truck", 72f, 26);
                UIKit.SetLayout(b.gameObject, minWidth: 220f, preferredWidth: 220f, minHeight: 72f, preferredHeight: 72f);
            }
        }

        private static readonly Color ServiceInk = Theme.Hex(0xB8D98A);

        /// <summary>Servis rafı: müşterilerin bakıma bıraktığı saatler (teslim gününe göre), her birine BAKIM.</summary>
        private void ServiceCard(RectTransform list)
        {
            var g = Game;
            var shelf = g.ServiceShelf;
            int elsewhere = g.ServiceJobsElsewhere;
            if (shelf.Count == 0 && elsewhere == 0) return;
            var card = UIKit.MakeCard(list, Theme.Hex(0x23301A), 26, 10);
            var head = UIKit.MakeRow(card, 14f);
            UIKit.MakeIcon(head, "wrench", 52f, ServiceInk);
            var col = UIKit.MakeColumn(head, 0f, 1f);
            UIKit.MakeBold(col, "SERVİS RAFI  ·  " + shelf.Count + "/" + g.ServiceCapacity, 30, ServiceInk);
            var hint = UIKit.MakeLabel(col, "Bakıma bırakılan saatler. Söz verdiğin gün almaya gelirler; hazır değilse söylenirler.",
                26, Theme.TextSoft);
            hint.horizontalOverflow = HorizontalWrapMode.Wrap;
            foreach (var j in shelf)
            {
                var row = UIKit.MakeRow(card, 14f);
                var icon = WatchIcon.Create(row, j.Model, 70f, j.watch.defects);
                UIKit.FixedSize(icon.gameObject, 70f, 70f * WatchIcon.Aspect);
                var c = UIKit.MakeColumn(row, 0f, 1f);
                var who = UIKit.MakeLabel(c, j.name + "  ·  " + j.Model.FullName, 28, Theme.Text, TextAnchor.MiddleLeft, FontStyle.Bold);
                who.horizontalOverflow = HorizontalWrapMode.Wrap;
                bool due = j.dueDay <= g.State.day;
                string status = j.Ready ? "Hazır" : "Kalan: " + Repairs.Names(j.Remaining).ToLowerInvariant();
                var line = UIKit.MakeLabel(c, status + "  ·  teslim " + Services.DueText(j.dueDay, g.State.day) + "  ·  " + Money.Format(j.fee), 26,
                    j.Ready ? Theme.PositiveText : due ? Theme.NegativeText : Theme.Warning);
                line.horizontalOverflow = HorizontalWrapMode.Wrap;
                if (j.Ready)
                {
                    UIKit.MakeTag(row, "HAZIR", Theme.Positive, Theme.Text, 24, 48f, "check");
                    continue;
                }
                int id = j.watch.id;
                var b = UIKit.MakeButton(row, "BAKIM", ButtonStyle.Gold, () => RepairWorkshop.Open(Ui, id, GameUI.Place.Cabinet), "wrench", 72f, 28);
                UIKit.SetLayout(b.gameObject, minWidth: 220f, preferredWidth: 220f, minHeight: 72f, preferredHeight: 72f);
            }
            if (elsewhere > 0)
            {
                var t = UIKit.MakeLabel(card, "Diğer dükkânlarında " + elsewhere + " servis işi var: teslim günü oradaki tezgâhtar verir " +
                                              "(bitmemiş işi ustaya yaptırır). Tezgâhtar yoksa müşteri kapıyı kapalı bulur!", 25, Theme.TextMuted);
                t.horizontalOverflow = HorizontalWrapMode.Wrap;
            }
        }

        /// <summary>Dedenin saati eline geçti ama hâlâ bozuk: bakım kısayolu (saat vitrinde satılmaz, koleksiyona asılır).</summary>
        private void HeirloomRepairCard(RectTransform list)
        {
            var g = Game;
            var w = g.HeirloomWatch;
            if (g.HeirloomStage != HeirloomStep.Repair || w == null || w.defects == 0) return;
            var card = UIKit.MakeCard(list, Theme.Hex(0x3A2E1C), 26, 10);
            var row = UIKit.MakeRow(card, 14f);
            var icon = WatchIcon.Create(row, w.Model, 70f, w.defects);
            UIKit.FixedSize(icon.gameObject, 70f, 70f * WatchIcon.Aspect);
            var c = UIKit.MakeColumn(row, 0f, 1f);
            UIKit.MakeBold(c, "DEDENİN SAATİ", 28, Theme.GoldLight);
            var line = UIKit.MakeLabel(c, "Kalan: " + Repairs.Names(w.defects).ToLowerInvariant() + ". Onarınca müze duvarının başköşesine asılır.",
                22, Theme.TextMuted);
            line.horizontalOverflow = HorizontalWrapMode.Wrap;
            int id = w.id;
            var b = UIKit.MakeButton(row, "BAKIM", ButtonStyle.Gold, () => RepairWorkshop.Open(Ui, id, GameUI.Place.Cabinet), "wrench", 72f, 28);
            UIKit.SetLayout(b.gameObject, minWidth: 220f, preferredWidth: 220f, minHeight: 72f, preferredHeight: 72f);
        }

        private void PoliceCard(RectTransform list)
        {
            var g = Game;
            var wanted = g.WantedWatches;
            if (wanted.Count == 0) return;
            var card = UIKit.MakeCard(list, Theme.Hex(0x1E2A4A), 26, 10);
            var head = UIKit.MakeRow(card, 14f);
            UIKit.MakeIcon(head, "shield", 56f, Theme.Hex(0x8FB4FF));
            var col = UIKit.MakeColumn(head, 0f, 1f);
            UIKit.MakeBold(col, "KAYIP MAL İLANI", 30, Theme.Hex(0x8FB4FF));
            var t = UIKit.MakeLabel(col, "Polis bu seri numaralı saatleri arıyor: çalıntıymış! Teslim edersen itibar +" +
                                         Security.TurnInReputation + ". Saklarsan baskın olabilir: saate el konur, ceza ve itibar kaybı.",
                24, Theme.TextSoft);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            foreach (var w in wanted)
            {
                var row = UIKit.MakeRow(card, 14f);
                var icon = WatchIcon.Create(row, w.Model, 70f, w.defects);
                UIKit.FixedSize(icon.gameObject, 70f, 70f * WatchIcon.Aspect);
                var c = UIKit.MakeColumn(row, 0f, 1f);
                UIKit.MakeBold(c, w.Model.FullName, 28, Theme.Text);
                UIKit.MakeLabel(c, "Seri no " + Fakes.SerialOf(w) + "  ·  alış " + Money.Format(w.purchasePrice), 22, Theme.TextMuted);
                int id = w.id;
                var b = UIKit.MakeButton(row, "POLİSE VER", ButtonStyle.Blue, Act(() => g.TurnInToPolice(id)), "shield", 80f, 28);
                UIKit.SetLayout(b.gameObject, minWidth: 260f, preferredWidth: 260f);
            }
        }

        /// <summary>Koleksiyoner siparişi: şartlar, kalan gün, ödül ve uyan saatleri teslim etme.</summary>
        private void OrderCard(RectTransform list)
        {
            var g = Game;
            var o = g.ActiveOrder;
            if (o == null) return;
            int left = o.DaysLeft(g.State.day);
            var card = UIKit.MakeCard(list, Theme.Hex(0x3B2A12), 26, 10);
            var head = UIKit.MakeRow(card, 14f);
            UIKit.MakeIcon(head, "star", 52f, Theme.GoldLight);
            var col = UIKit.MakeColumn(head, 0f, 1f);
            UIKit.MakeBold(col, "SİPARİŞ  ·  " + o.name, 30, Theme.GoldLight);
            UIKit.MakeLabel(col, Orders.Summary(o), 24, Theme.TextSoft);
            UIKit.MakeTag(head, left <= 1 ? "SON GÜN" : left + " gün", left <= 1 ? Theme.Negative : Theme.Warning, Theme.Text, 24, 44f, "calendar");
            UIKit.MakeLabel(card, "Ödül " + Money.Format(o.reward) + " ve itibar +" + o.reputation + ".", 26, Theme.PositiveText,
                TextAnchor.MiddleLeft, FontStyle.Bold);

            var matches = g.OrderMatches();
            if (matches.Count == 0)
            {
                UIKit.MakeLabel(card, "Vitrinde uyan saat yok. " + g.OrderHint(o) +
                                      (o.flawless ? " Kusuru varsa bakımla gider." : ""), 27, Theme.TextSoft)
                    .horizontalOverflow = HorizontalWrapMode.Wrap;
                return;
            }
            foreach (var w in matches)
            {
                var row = UIKit.MakeRow(card, 14f);
                var icon = WatchIcon.Create(row, w.Model, 70f, w.defects);
                UIKit.FixedSize(icon.gameObject, 70f, 70f * WatchIcon.Aspect);
                var c = UIKit.MakeColumn(row, 0f, 1f);
                UIKit.MakeBold(c, w.Model.FullName, 28, Theme.Text);
                long profit = o.reward - w.purchasePrice;
                UIKit.MakeLabel(c, "Alış " + Money.Format(w.purchasePrice) + "  ·  kâr " + Money.FormatSigned(profit), 22,
                    Theme.SignColor(profit));
                int id = w.id;
                var b = UIKit.MakeButton(row, "TESLİM ET", ButtonStyle.Green, Act(() => g.DeliverOrder(id)), "check", 80f, 28);
                UIKit.SetLayout(b.gameObject, minWidth: 250f, preferredWidth: 250f);
            }
        }

        public override void AfterLayout(ScreenHost host)
        {
            RepairWorkshop.ResumeOn(Ui, GameUI.Place.Cabinet);
            // Seçili saat sayfanın arkasında kalmasın: gerekirse listeyi kaydır.
            var scroll = host.Scroll;
            if (scroll == null || _selectedRow < 0) return;
            var list = scroll.content;
            float viewport = scroll.viewport.rect.height;
            float y = list.anchoredPosition.y;
            // Rafın listedeki yeri (listenin üst boşluğu + dolabın tacı + üstteki raflar)
            float top = host.MiniRowBottom + 20f + Crown + _selectedRow * RowHeight;
            float bottom = top + RowHeight + 30f;
            float visibleBottom = y + viewport - _sheetHeight - 16f;
            if (bottom > visibleBottom) y += bottom - visibleBottom;
            float visibleTop = y + host.MiniRowBottom + 10f;
            if (top < visibleTop) y -= visibleTop - top;
            float maxY = Mathf.Max(0f, list.rect.height - viewport);
            list.anchoredPosition = new Vector2(0f, Mathf.Clamp(y, 0f, maxY));
        }

        // ------------------------------------------------------------------
        //  Dolap
        // ------------------------------------------------------------------

        private void Cabinet(RectTransform list, List<WatchItem> watches)
        {
            var g = Game;
            int capacity = g.DisplayCapacity;
            int rows = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(capacity, watches.Count) / (float)Columns));
            float inner = rows * RowHeight;
            float height = Crown + inner + Base;

            var cab = UIKit.MakeRect("Cabinet", list);
            UIKit.SetLayout(cab.gameObject, minHeight: height, preferredHeight: height);

            // Arka katmanlar: gölge, gövde, taç, kadife, ışıklar, raflar
            var shadow = UIKit.MakePanel(cab, new Color(0f, 0f, 0f, 0.45f), 24f, "Shadow");
            UIKit.PlaceTL(shadow.rectTransform, 14f, 30f, CabinetWidth, height - 16f);
            var frame = UIKit.MakeArt(cab, "Cabinet/frame", "Frame");
            UIKit.PlaceTL(frame.rectTransform, 0f, Crown - 30f, CabinetWidth, height - Crown + 30f - Base + 4f);
            var crown = UIKit.MakeArt(cab, "Cabinet/crown", "Crown");
            UIKit.PlaceTL(crown.rectTransform, 0f, 0f, CabinetWidth, 100f);
            var velvet = UIKit.MakeArt(cab, "Cabinet/velvet", "Velvet");
            UIKit.PlaceTL(velvet.rectTransform, Side, Crown, CabinetWidth - 2f * Side, inner);

            for (int r = 0; r < rows; r++)
            {
                float y0 = Crown + r * RowHeight;
                for (int c = 0; c < Columns; c++)
                {
                    var spot = UIKit.MakeArt(cab, "Cabinet/spot", "Spot");
                    UIKit.PlaceTL(spot.rectTransform, Side + c * ColumnWidth, y0, ColumnWidth, RowHeight * 0.9f);
                }
                var shelf = UIKit.MakeArt(cab, "Cabinet/shelf", "Shelf");
                UIKit.PlaceTL(shelf.rectTransform, Side, y0 + RowHeight - 18f, CabinetWidth - 2f * Side, 28f);
            }
            var topShade = UIKit.MakeImage(cab, null, new Color(0f, 0f, 0f, 0.4f), "TopShade");
            UIKit.PlaceTL(topShade.rectTransform, Side, Crown, CabinetWidth - 2f * Side, 16f);
            var baseArt = UIKit.MakeArt(cab, "Cabinet/base", "Base");
            UIKit.PlaceTL(baseArt.rectTransform, 0f, height - Base, CabinetWidth, Base);

            // Raflardaki saatler ve boş yerler
            _tagSlot = true;
            for (int i = 0; i < rows * Columns; i++)
            {
                int c = i % Columns, r = i / Columns;
                float x0 = Side + c * ColumnWidth, y0 = Crown + r * RowHeight;
                if (i < watches.Count) Slot(cab, watches[i], x0, y0, r);
                else if (i < capacity) EmptySlot(cab, x0, y0);
                else LockedSlot(cab, x0, y0);
            }

            // Önde: cam ve plaket
            var glass = UIKit.MakeArt(cab, "Cabinet/glass", "Glass");
            UIKit.PlaceTL(glass.rectTransform, Side, Crown, CabinetWidth - 2f * Side, inner);

            var plaque = UIKit.MakeRect("Plaque", cab);
            UIKit.PlaceTL(plaque, 340f, 20f, 320f, 58f);
            var h = UIKit.HStack(plaque.gameObject, 12f, 0, TextAnchor.MiddleCenter);
            h.childControlHeight = false;
            UIKit.MakeIcon(plaque, "cabinet", 40f, Theme.OnGold);
            var count = UIKit.MakeBold(plaque, watches.Count + " / " + capacity, 38,
                watches.Count > capacity ? Theme.Hex(0x8E1E14) : Theme.OnGold, TextAnchor.MiddleCenter);
            UIKit.FitTextHeight(count, 38);
        }

        private void Slot(RectTransform cab, WatchItem watch, float x0, float y0, int row)
        {
            bool selected = watch.id == _selectedId;
            if (selected)
            {
                _selectedRow = row;
                var glow = UIKit.MakeArt(cab, "UI/glow", "Glow");
                glow.color = Theme.WithAlpha(Theme.GoldLight, 0.55f);
                UIKit.PlaceTL(glow.rectTransform, x0 - 30f, y0 - 10f, ColumnWidth + 60f, RowHeight + 10f);
                var ring = UIKit.MakeOutline(cab, Theme.GoldLight, 24f, "Selected", true);
                UIKit.PlaceTL(ring.rectTransform, x0 + 12f, y0 + 14f, ColumnWidth - 24f, RowHeight - 40f);
            }

            float watchHeight = WatchWidth * WatchIcon.Aspect;
            var icon = WatchIcon.Create(cab, watch.Model, WatchWidth, watch.defects);
            UIKit.PlaceTL(icon, x0 + (ColumnWidth - WatchWidth) * 0.5f, y0 + RowHeight - 30f - watchHeight, WatchWidth, watchHeight);
            var pillow = UIKit.MakeArt(cab, "Shop/pillow", "Pillow");
            UIKit.PlaceTL(pillow.rectTransform, x0 + (ColumnWidth - 160f) * 0.5f, y0 + RowHeight - 76f, 160f, 50f);
            if (watch.defects != 0) DefectBadge(cab, watch, x0 + ColumnWidth - 74f, y0 + 22f);
            if (FullSet.Applies(watch.Model) && (watch.box || watch.papers) && !watch.KnownFake)
                FullSetBadge(cab, watch, x0 + ColumnWidth - 70f, y0 + RowHeight - 132f);
            if (watch.KnownFake)
            {
                var fake = UIKit.MakeTag(cab, "SAHTE", Theme.Negative);
                UIKit.PlaceTL(fake, x0 + 14f, y0 + 24f, 110f, 44f);
                fake.localRotation = Quaternion.Euler(0f, 0f, 8f);
            }
            else if (Game.IsTrending(watch))
            {
                var trend = UIKit.MakeTag(cab, "TREND", Theme.Positive, Theme.Text, 24, 44f, "arrowup");
                UIKit.PlaceTL(trend, x0 + 14f, y0 + 24f, 130f, 44f);
                trend.localRotation = Quaternion.Euler(0f, 0f, 8f);
                Pulse.Attach(trend, 0.05f, 1.2f);
            }

            PriceTag(cab, watch.listPrice, x0 + 30f, y0 + RowHeight - 30f, ColumnWidth - 60f);

            // Dokunma alanı (saat + etiket)
            var hit = UIKit.MakeImage(cab, null, new Color(0f, 0f, 0f, 0f), "Hit");
            UIKit.PlaceTL(hit.rectTransform, x0, y0, ColumnWidth, RowHeight + 20f);
            int id = watch.id;
            var pick = UIKit.AddButton(hit, () =>
            {
                _selectedId = _selectedId == id ? -1 : id;
                Ui.RefreshNow();
            });
            if (_tagSlot)
            {
                _tagSlot = false;
                Tutorial.Tag(pick, "cab.slot");
            }
            if (Repairs.Has(watch.defects, WatchDefect.Kirli)) Tutorial.Tag(pick, "cab.dirty");
        }

        /// <summary>Kusurlu saatin rafındaki küçük anahtar rozeti (bozuksa kırmızı).</summary>
        private static void DefectBadge(RectTransform cab, WatchItem watch, float x, float y)
        {
            var badge = UIKit.MakeCircle(cab, watch.IsBroken ? Theme.Negative : Theme.Warning, "DefectBadge");
            UIKit.PlaceTL(badge.rectTransform, x, y, 56f, 56f);
            UIKit.AddShadow(badge, new Color(0f, 0f, 0f, 0.45f), 4f);
            var ic = UIKit.MakeIcon(badge.transform, "wrench", 34f, Theme.Text);
            UIKit.Place(ic.rectTransform, 34f, 34f);
            badge.raycastTarget = false;
        }

        /// <summary>Kutusu ya da belgesi olan saatin rafındaki küçük rozet (tam takımsa altın).</summary>
        private static void FullSetBadge(RectTransform cab, WatchItem watch, float x, float y)
        {
            bool full = watch.FullSetComplete;
            var badge = UIKit.MakeCircle(cab, full ? Theme.Gold : Theme.Hex(0x5C6B7A), "FullSetBadge");
            UIKit.PlaceTL(badge.rectTransform, x, y, 50f, 50f);
            UIKit.AddShadow(badge, new Color(0f, 0f, 0f, 0.45f), 4f);
            var ic = UIKit.MakeIcon(badge.transform, watch.box ? "box" : "doc", 30f, full ? Theme.OnGold : Theme.Text);
            UIKit.Place(ic.rectTransform, 30f, 30f);
            badge.raycastTarget = false;
        }

        /// <summary>İpe asılı krem etiket.</summary>
        private static void PriceTag(RectTransform cab, long price, float x, float y, float width)
        {
            var tag = UIKit.MakePanel(cab, Theme.Cream, 8f, "PriceTag");
            UIKit.MakeOutline(tag.transform, Theme.CreamBorder, 8f);
            UIKit.AddShadow(tag, new Color(0f, 0f, 0f, 0.45f), 6f);
            UIKit.PlaceTL(tag.rectTransform, x, y, width, 48f);
            var hole = UIKit.MakeCircle(tag.transform, TagHole, "Hole");
            hole.rectTransform.anchorMin = hole.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            hole.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            hole.rectTransform.sizeDelta = new Vector2(10f, 10f);
            hole.rectTransform.anchoredPosition = new Vector2(14f, 0f);
            var label = UIKit.MakeBold(tag.transform, Money.Digits(price), 31, Theme.Ink, TextAnchor.MiddleCenter);
            UIKit.Stretch(label.rectTransform, 18f, 6f, 2f, 0f);
        }

        private void EmptySlot(RectTransform cab, float x0, float y0)
        {
            var dashed = UIKit.MakeImage(cab, Art.Sliced("UI/dashed", new Vector4(40f, 40f, 40f, 40f)), VelvetSlot, "Empty");
            dashed.type = Image.Type.Sliced;
            UIKit.PlaceTL(dashed.rectTransform, x0 + 22f, y0 + 30f, ColumnWidth - 44f, RowHeight - 64f);
            var plus = UIKit.MakeIcon(dashed.transform, "plus", 60f, new Color(1f, 1f, 1f, 0.22f));
            UIKit.Place(plus.rectTransform, 60f, 60f);
            UIKit.AddButton(dashed, () => SupplierScreen.OpenWatches(Ui));
        }

        /// <summary>Vitrin kapasitesinin dışındaki raf yeri: vitrini büyütünce açılır.</summary>
        private void LockedSlot(RectTransform cab, float x0, float y0)
        {
            var hit = UIKit.MakeImage(cab, null, new Color(0f, 0f, 0f, 0.18f), "Locked");
            UIKit.PlaceTL(hit.rectTransform, x0 + 22f, y0 + 30f, ColumnWidth - 44f, RowHeight - 64f);
            var icon = UIKit.MakeIcon(hit.transform, "lock", 52f, new Color(1f, 1f, 1f, 0.16f));
            UIKit.Place(icon.rectTransform, 52f, 52f);
            UIKit.AddButton(hit, () =>
            {
                FurnitureStoreScreen.OpenSection = FurnitureStoreScreen.Cabinet; // mobilyacının vitrin reyonu
                Ui.GoTo(GameUI.Place.Furniture);
            });
        }

        // ------------------------------------------------------------------
        //  Seçili saatin sayfası
        // ------------------------------------------------------------------

        private void Sheet(RectTransform root, WatchItem watch, bool animate)
        {
            var g = Game;
            var model = watch.Model;
            var sheet = UIKit.MakeSheet(root, _sheetHeight);
            if (animate) SlideIn.Play((RectTransform)sheet.parent, new Vector2(0f, -80f), 0.22f);

            var icon = WatchIcon.Create(sheet, model, 230f, watch.defects);
            UIKit.PlaceTL(icon, 36f, -70f, 230f, 230f * WatchIcon.Aspect);
            // Sahtelik incelemesi yalnızca taklidi yapılan saatte; düğmeler yan yana, birbirine değmeden.
            bool fakeable = Fakes.CanBeFaked(model);
            var view3d = UIKit.MakeButton(sheet, "3D", ButtonStyle.Gold, () => Watch3DViewer.Open(Ui.OverlayLayer, Game.FindWatch(watch.id)),
                fakeable ? null : "watch", 62f, 28);
            UIKit.PlaceTL((RectTransform)view3d.transform, fakeable ? 188f : 80f, 184f, fakeable ? 88f : 150f, 62f);
            if (fakeable)
            {
                var inspect = UIKit.MakeButton(sheet, "İNCELE", ButtonStyle.Dark, () => FakeInspector.OpenOwned(Ui, watch.id), null, 62f, 28);
                UIKit.PlaceTL((RectTransform)inspect.transform, 24f, 184f, 152f, 62f);
            }

            if (watch.fame > 0)
            {
                // Dizide göründü ya da ünlü birinindi: değeri kalıcı artar (nedenine dokununca bakılır)
                var fame = UIKit.MakeTag(sheet, "ÜNLÜ  +%" + watch.fame, Theme.Gold, Theme.OnGold, 24, 44f, "star");
                UIKit.IgnoreLayout(fame.gameObject);
                UIKit.PlaceTL(fame, 24f, 132f, 252f, 44f);
                string why = string.IsNullOrEmpty(watch.fameNote) ? "Bu saatin bir hikâyesi var." : "Ünü: " + watch.fameNote + ".";
                UIKit.AddButton(fame.GetComponent<Image>(), () => Ui.ShowMessage(why + " Değeri %" + watch.fame + " fazla.", true));
            }

            var brandRow = UIKit.MakeRow(sheet, 16f);
            UIKit.PlaceTL(brandRow, 290f, 40f, 754f, 48f);
            UIKit.MakeBold(brandRow, BrandText(model), 28, Theme.TierColor(model.Tier));
            TierTag(brandRow, model.Tier);
            CategoryTag(brandRow, model, 20, 40f, 2); // dar satır: en fazla iki kategori
            var name = UIKit.MakeBold(sheet, model.Name, 56, Theme.Text);
            UIKit.PlaceTL(name.rectTransform, 290f, 96f, 754f, 70f);
            UIKit.AddShadow(name);
            var stars = UIKit.MakeStars(sheet, Stars(watch.Condition), 5, 40f);
            UIKit.PlaceTL(stars, 292f, 170f, 220f, 40f);
            string condText = Catalog.ConditionName(watch.Condition);
            if (watch.KnownFake) condText += "  ·  <color=#FF8E84>SAHTE</color>";
            else if (watch.verified) condText += "  ·  <color=#7CE09D>orijinal</color>";
            var cond = UIKit.MakeBold(sheet, condText, 28, Theme.TextMuted);
            cond.supportRichText = true;
            UIKit.PlaceTL(cond.rectTransform, 530f, 170f, 330f, 40f);
            var scrap = UIKit.MakeButton(sheet, "HURDA", ButtonStyle.Red, () => AskScrap(watch.id), "x", 60f, 24);
            UIKit.PlaceTL((RectTransform)scrap.transform, 868f, 160f, 176f, 60f);

            var buy = UIKit.MakeTile(sheet, "truck", Theme.TextSoft, Money.Format(watch.purchasePrice), "alış fiyatın", 96f, 36);
            UIKit.PlaceTL(buy, 36f, 256f, 322f, 96f);
            bool trending = g.IsTrending(watch);
            bool fxNotable = !watch.KnownFake && g.FxNotable(watch.Model);
            double fxPercent = g.FxPercent(watch.Model);
            string fxText = UIKit.UpperTr(Fx.Label(watch.Model)) + " " + Fx.PercentText(fxPercent);
            var fxColor = fxPercent > 0 ? Theme.FxUp : Theme.FxDown;
            var market = trending
                ? UIKit.MakeTile(sheet, "arrowup", Theme.PositiveText, Money.Format(g.ValueToday(watch)),
                    "TREND +%" + Mathf.RoundToInt((float)(g.TrendMultiplier(watch.Model) - 1) * 100f) + "!" +
                    (fxNotable ? "  ·  " + fxText : ""), 96f, 36, Theme.PositiveText)
                : fxNotable
                    ? UIKit.MakeTile(sheet, fxPercent > 0 ? "arrowup" : "arrowdown", fxColor, Money.Format(g.ValueToday(watch)),
                        "bugün  ·  kur " + fxText, 96f, 36, fxColor)
                    : UIKit.MakeTile(sheet, "search", Theme.TextSoft, Money.Format(watch.MarketValue), "piyasa değeri", 96f, 36);
            UIKit.PlaceTL(market, 372f, 256f, 322f, 96f);
            ProfitBox(sheet, watch.listPrice - watch.purchasePrice);

            int id = watch.id;
            ExtrasRow(sheet, watch, 372f);
            float dy = ExtrasRowHeight;
            if (watch.defects != 0)
            {
                RepairRow(sheet, watch, 372f + dy);
                dy += RepairRowHeight;
            }
            var minus = UIKit.MakeRoundButton(sheet, "minus", Act(() => g.AdjustListPrice(id, -1)));
            UIKit.PlaceTL((RectTransform)minus.transform, 36f, 372f + dy, 108f, 108f);
            Tutorial.Tag(minus, "cab.minus");
            PriceBox(sheet, watch.listPrice, 372f + dy);
            var plus = UIKit.MakeRoundButton(sheet, "plus", Act(() => g.AdjustListPrice(id, +1)));
            Tutorial.Tag(plus, "cab.plus");
            UIKit.PlaceTL((RectTransform)plus.transform, 698f, 372f + dy, 108f, 108f);
            var done = UIKit.MakeButton(sheet, "Tamam", ButtonStyle.Green, () =>
            {
                _selectedId = -1;
                Ui.RefreshNow();
            }, "check", 120f, 40);
            UIKit.PlaceTL((RectTransform)done.transform, 826f, 366f + dy, 218f, 120f);
            Tutorial.Tag(done, "cab.done");
        }

        /// <summary>Saati hurdaya yollamadan önce "emin misin" diye sorar.</summary>
        private void AskScrap(int watchId)
        {
            var g = Game;
            var w = g.FindWatch(watchId);
            if (w == null) return;
            Modal.Confirm(Ui.OverlayLayer, "Hurdaya yolla",
                "Emin misin hocam? " + w.Model.FullName + " (değeri " + Money.Format(w.MarketValue) + ") hurdaya gidecek, geri dönüşü yok. " +
                "Hurdacı sadece " + Money.Format(g.ScrapValue(w)) + " verir.",
                "Evet, yolla", ButtonStyle.Red, () =>
                {
                    var r = g.ScrapWatch(watchId);
                    Ui.Report(r);
                    if (r.Ok) _selectedId = -1;
                    Ui.RefreshNow();
                }, "warning");
        }

        /// <summary>Kutu ve garanti belgesi durumu, kayıp kutuyu bulma ve koleksiyona asma.</summary>
        private void ExtrasRow(RectTransform sheet, WatchItem watch, float y)
        {
            var g = Game;
            var box = UIKit.MakePanel(sheet, Theme.WithAlpha(Theme.Gold, 0.12f), 26f, "Extras");
            UIKit.PlaceTL(box.rectTransform, 36f, y, 1008f, 88f);
            var h = UIKit.HStack(box.gameObject, 12f, 0, TextAnchor.MiddleLeft);
            h.padding = new RectOffset(18, 10, 0, 0);
            h.childControlHeight = false;
            h.childForceExpandWidth = false;
            int id = watch.id;

            if (FullSet.Applies(watch.Model))
            {
                Mark(box.transform, "box", "Kutu", watch.box);
                Mark(box.transform, "doc", "Belge", watch.papers);
                string bonus = FullSet.BonusText(watch.Model, watch.box, watch.papers);
                if (bonus.Length > 0 && !watch.KnownFake)
                {
                    var b = UIKit.MakeBold(box.transform, bonus, 26, Theme.PositiveText);
                    UIKit.FitTextHeight(b, 26);
                }
            }
            else
            {
                var t = UIKit.MakeLabel(box.transform, "Markasız: kutu/belge aranmaz", 24, Theme.TextMuted);
                UIKit.FitTextHeight(t, 24);
            }
            UIKit.MakeSpacer(box.transform, -1f, 1f);

            if (FullSet.Applies(watch.Model) && !watch.box && !watch.KnownFake)
            {
                long price = FullSet.SpareBoxPrice(watch.Model);
                var find = UIKit.MakeButton(box.transform, "KUTU BUL", ButtonStyle.Dark, Act(() => g.BuySpareBox(id)), "box", 72f, 24,
                    Money.Format(price) + " · Sarı Site");
                UIKit.SetLayout(find.gameObject, minWidth: 250f, preferredWidth: 250f, minHeight: 72f, preferredHeight: 72f);
                UIKit.SetInteractable(find, g.State.money >= price);
            }
            var museum = UIKit.MakeButton(box.transform, "KOLEKSİYON", ButtonStyle.Gold, () =>
            {
                var r = g.AddToCollection(id);
                Ui.Report(r);
                if (r.Ok)
                {
                    _selectedId = -1;
                    Ui.RefreshNow();
                }
            }, "museum", 72f, 24, "duvara as");
            UIKit.SetLayout(museum.gameObject, minWidth: 250f, preferredWidth: 250f, minHeight: 72f, preferredHeight: 72f);
        }

        /// <summary>Kutu / belge işareti: varsa yeşil, yoksa soluk.</summary>
        private static void Mark(Transform parent, string icon, string label, bool has)
        {
            var color = has ? Theme.PositiveText : Theme.WithAlpha(Theme.TextMuted, 0.6f);
            UIKit.MakeIcon(parent, icon, 38f, color);
            var t = UIKit.MakeBold(parent, label + (has ? " var" : " yok"), 26, color);
            UIKit.FitTextHeight(t, 26);
        }

        /// <summary>Kusurlu saatte: kusurlar + atölyeye götüren BAKIM butonu.</summary>
        private void RepairRow(RectTransform sheet, WatchItem watch, float y)
        {
            var box = UIKit.MakePanel(sheet, Theme.WithAlpha(watch.IsBroken ? Theme.Negative : Theme.Warning, 0.18f), 26f, "Defects");
            UIKit.PlaceTL(box.rectTransform, 36f, y, 1008f, 88f);
            var h = UIKit.HStack(box.gameObject, 14f, 0, TextAnchor.MiddleLeft);
            h.padding = new RectOffset(20, 10, 0, 0);
            h.childControlHeight = false;
            h.childForceExpandWidth = false;
            UIKit.MakeIcon(box.transform, "wrench", 44f, watch.IsBroken ? Theme.NegativeText : Theme.Warning);
            // Kusur ve bakımın kazandıracağı değer: oyuncu bakımın neye yaradığını görsün.
            var col = UIKit.MakeRect("Text", box.transform);
            var v = UIKit.VStack(col.gameObject, 0f, 0, TextAnchor.MiddleLeft);
            v.childForceExpandWidth = false;
            col.sizeDelta = new Vector2(0f, 80f);
            UIKit.SetLayout(col.gameObject, flexibleWidth: 1f);
            UIKit.MakeBold(col, Repairs.Names(watch.defects), 30, Theme.Text);
            long gain = watch.RepairedValue - watch.MarketValue;
            string why = watch.KnownFake ? "" : gain > 0 ? "bakımdan sonra değeri +" + Money.Format(gain) : "";
            if (watch.IsBroken) why = "bozuk saati alıcılar almaz" + (why.Length > 0 ? "  ·  " + why : "");
            if (why.Length > 0) UIKit.MakeBold(col, why, 25, watch.IsBroken ? Theme.NegativeText : Theme.PositiveText);
            int id = watch.id;
            var button = UIKit.MakeButton(box.transform, "BAKIM", ButtonStyle.Gold, () => OpenRepairs(id), "wrench", 72f, 30);
            if (Repairs.Has(watch.defects, WatchDefect.Kirli)) Tutorial.Tag(button, "cab.repair");
            UIKit.SetLayout(button.gameObject, minWidth: 250f, preferredWidth: 250f, minHeight: 72f, preferredHeight: 72f);
        }

        /// <summary>Bakım atölyesi penceresi (vitrindeki saat).</summary>
        private void OpenRepairs(int watchId) => RepairWorkshop.Open(Ui, watchId, GameUI.Place.Cabinet);

        private static void ProfitBox(RectTransform sheet, long profit)
        {
            var color = profit >= 0 ? Theme.Positive : Theme.Negative;
            var textColor = Theme.SignColor(profit);
            var box = UIKit.MakePanel(sheet, Theme.WithAlpha(color, 0.18f), 26f, "Profit");
            UIKit.MakeOutline(box.transform, color, 26f);
            UIKit.PlaceTL(box.rectTransform, 708f, 254f, 336f, 100f);
            var h = UIKit.HStack(box.gameObject, 10f, 0, TextAnchor.MiddleCenter);
            h.childControlHeight = false;
            UIKit.MakeIcon(box.transform, profit >= 0 ? "arrowup" : "arrowdown", 44f, textColor);
            var col = UIKit.MakeRect("Text", box.transform);
            var v = UIKit.VStack(col.gameObject, -4f, 0, TextAnchor.MiddleLeft);
            v.childForceExpandWidth = false;
            col.sizeDelta = new Vector2(0f, 84f);
            var value = UIKit.MakeBold(col, Money.Digits(Math.Abs(profit)) + " TL", 38, textColor);
            UIKit.AddShadow(value, null, 2f);
            UIKit.MakeBold(col, profit >= 0 ? "etiketten satarsan kâr" : "etiketten satarsan zarar", 22, Theme.TextMuted);
        }

        private static void PriceBox(RectTransform sheet, long price, float y)
        {
            var box = UIKit.MakePanel(sheet, Theme.Well, 28f, "PriceBox");
            UIKit.MakeOutline(box.transform, new Color(1f, 1f, 1f, 0.08f), 28f);
            UIKit.PlaceTL(box.rectTransform, 162f, y, 520f, 108f);
            var h = UIKit.HStack(box.gameObject, 16f, 0, TextAnchor.MiddleCenter);
            h.childControlHeight = false;
            UIKit.MakeIcon(box.transform, "tag", 60f, Theme.Gold);
            var text = UIKit.MakeBold(box.transform, UIKit.BigMoney(price, 34, Theme.TextMuted), 52, Theme.Text, TextAnchor.MiddleCenter);
            UIKit.FitTextHeight(text, 52);
            UIKit.AddShadow(text);
        }

        // ------------------------------------------------------------------

        private void OpenQuickPrices()
        {
            var g = Game;
            var modal = Modal.Open(Ui.OverlayLayer, "Etiketler", "tag");
            UIKit.MakeLabel(modal.Body, "Vitrindeki bütün saatlerin etiketini piyasa değerine göre ayarla:", 34,
                Theme.TextSoft, TextAnchor.MiddleCenter);
            for (int r = 0; r < 2; r++)
            {
                var row = UIKit.MakeRow(modal.Body, 18f, true);
                for (int c = 0; c < 2; c++)
                {
                    int i = r * 2 + c;
                    double markup = QuickMarkups[i];
                    bool suggested = Math.Abs(markup - ShopGame.DefaultMarkup) < 0.001;
                    var button = UIKit.MakeButton(row, QuickLabels[i], suggested ? ButtonStyle.Gold : ButtonStyle.Dark, () =>
                    {
                        modal.Close();
                        Ui.Report(g.SetAllListPrices(markup));
                    }, null, 124f, 46, QuickHints[i]);
                    UIKit.EqualWidth(button);
                }
            }
            UIKit.MakeButton(modal.Body, "Vazgeç", ButtonStyle.Dark, modal.Close, "x", 110f, 40);
        }
    }
}
