using System;
using System.Collections.Generic;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Mobilyacı: içinde gezilen mağaza. Eşya reyonunda semtin parçaları gerçek boylarıyla sergilenir, beğenilen parça
    /// "DÜKKÂNDA GÖR" ile kendi dükkânında denenir. Vitrin, duvar boyası, cam ve tabela kendi reyonlarındadır.
    /// </summary>
    public sealed class FurnitureStoreScreen : StoreScreen
    {
        private const int Items = 0, Cabinet = 1;

        private static readonly (string, string)[] Sections =
        {
            ("EŞYA", "sofa"), ("VİTRİN", "cabinet"), ("DUVAR", "home"), ("CAM", "sparkle"), ("TABELA", "flag"),
        };

        /// <summary>Açılacak reyon (vitrin ekranındaki "büyüt" kutusu vitrin reyonunu açar).</summary>
        public static int OpenSection = Items;

        private int _section;
        private MiniVenue _scene;
        private string _sceneKey;
        private string _item;       // seçili eşya
        private int _look = -1;     // denenen boya / cam / tabela
        private bool _atHome;       // "dükkânda gör" açık mı

        public FurnitureStoreScreen(GameUI ui) : base(ui)
        {
        }

        protected override string VenueId => "mobilyaci";
        protected override string Title => "Mobilyacı";
        protected override string Icon => "sofa";
        protected override string VendorName => "Selin Hanım";
        protected override Customer Vendor => new Customer { Female = true, Look = 4242, Tier = WatchTier.OrtaSegment };
        protected override bool Drags => _section == Items;

        public override void OnShow()
        {
            _section = OpenSection;
            OpenSection = Items;
            _scene = null;
            _sceneKey = null;
            _item = null;
            _look = -1;
            _atHome = false;
        }

        // ------------------------------------------------------------------
        //  Sahne

        protected override MiniVenue Stage()
        {
            var g = Game;
            var shop = g.ActiveShop;
            string key = _section + "|" + shop.districtId;
            if (_scene != null && _sceneKey == key) return _scene;
            _sceneKey = key;
            int seed = Environment.TickCount;
            if (_section == Items)
            {
                var room = new MiniShowroom(shop.districtId, Vendor, shop.furniture, seed);
                room.Picked = id =>
                {
                    _item = id;
                    var def = Furniture.Get(id);
                    room.Say(shop.HasFurniture(id) ? "Bu zaten sende, çok yakıştı!" : ItemPitch(def));
                    Ui.RefreshNow();
                };
                room.Say(Hello(shop));
                room.Select(Chosen().Id, false);
                _scene = room;
            }
            else if (_section == Cabinet)
            {
                var cabinet = new MiniCabinet(Vendor, Models(), shop.Level(UpgradeType.Vitrin), seed);
                cabinet.Say(g.IsMaxed(UpgradeType.Vitrin) ? "Bundan büyüğü yok, saray dolabı gibi!" : g.InventoryFull ? "Dolabın tıka basa! Bir göz daha açalım." : "Dolabı büyüt, daha çok saat sığsın.");
                _scene = cabinet;
            }
            else
            {
                var part = Part;
                var booth = new MiniBooth(Vendor, part, Looks.Selected(shop, part), i => g.LookCost(part, i), UIKit.UpperTr(ShopNames.Title(shop)), Models(), seed);
                booth.Picked = i =>
                {
                    _look = i;
                    booth.Say(Looks.Options(part)[i].Quality >= 2 ? "Zevkine sağlık! En iyisi bu." : i == Looks.Selected(shop, part) ? "Şu an dükkânında bu var." : "Nasıl, yakıştı mı?");
                    Ui.RefreshNow();
                };
                booth.Say(part == LookPart.Wall ? "Bir renge dokun, duvarda görelim." : part == LookPart.Glass ? "Camı değiştir, saatler parlasın." : "Tabela dükkânın yüzüdür!");
                _scene = booth;
            }
            return _scene;
        }

        private LookPart Part => _section == 2 ? LookPart.Wall : _section == 3 ? LookPart.Glass : LookPart.Sign;

        private IEnumerable<WatchModel> Models()
        {
            foreach (var w in Game.State.inventory) yield return w.Model;
        }

        protected override void BuildStage(ScreenHost host, RectTransform area)
        {
            if (_section == Items && _atHome) AtHome(host, area, Chosen());
            else base.BuildStage(host, area);
        }

        private string Hello(ShopState shop)
        {
            int forSale = Game.FurnitureForSale.Count, owned = Furniture.OwnedInDistrict(shop);
            if (forSale > 0 && owned >= forSale) return "Dükkânında eksik kalmadı, maşallah! Saray gibi.";
            if (owned > 0) return "Yine hoş geldin! Gez, beğendiğine dokun.";
            switch (shop.districtId)
            {
                case "mahalle": return "Hoş geldin! Mahalleye sıcacık parçalar: semaver, tavla...";
                case "carsi": return "Hoş geldin! Çarşıya yakışır işler: çini, fener, sedef...";
                case "kadikoy": return "Hoş geldin! Kadıköy'e bohem bir hava lazım!";
                case "bagdat": return "Hoş geldin! Caddeye şıklık lazım, hepsi son moda.";
                case "nisantasi": return "Hoş geldin! Nişantaşı'na ancak en iyisi yakışır.";
                default: return "Hoş geldin! Gez, beğendiğine dokun.";
            }
        }

        private static string ItemPitch(FurnitureDef def)
        {
            switch (def.Effect)
            {
                case FurnitureEffect.Customers: return "Bunu görenin dükkâna giresi gelir!";
                case FurnitureEffect.SellPrice: return "Bunun yanında saatin daha pahalı durur, benden söylemesi.";
                case FurnitureEffect.BuyDiscount: return "Bunu gören satıcı sana güvenir, fiyatı kırar.";
                case FurnitureEffect.Patience: return "Müşteri rahat edince pazarlıkta acele etmez.";
                case FurnitureEffect.RichCustomers: return "Zengin müşteri bunu görünce içeri girer!";
                case FurnitureEffect.Safe: return "Gece rahat uyu, en değerli saatlerin bunda kalır.";
                default: return "Gözün iyi seçti! İstersen dükkânında bir görelim.";
            }
        }

        // ------------------------------------------------------------------
        //  Panel

        protected override void BuildPanel(RectTransform panel)
        {
            Tabs(panel, _section, i =>
            {
                _section = i;
                _look = -1;
                _atHome = false;
                Ui.RefreshNow();
            }, Sections);
            if (_section == Items) ItemPanel(panel);
            else if (_section == Cabinet)
            {
                int level = Game.ActiveShop.Level(UpgradeType.Vitrin);
                UpgradePanel(panel, UpgradeType.Vitrin, "cabinet", "Vitrin doluysa müşteriden saat alamazsın. Şu an " + Game.StockCount + " / " + Game.DisplayCapacity + " dolu.",
                    Upgrades.DisplayCapacity(level) + " saat", Upgrades.DisplayCapacity(level + 1) + " saat", () => (_scene as MiniCabinet)?.Grow());
            }
            else LookPanel(panel);
        }

        /// <summary>Seçili eşya; seçilmediyse (rehberin ve öğreticinin de göstereceği) alınabilecek ilk parça.</summary>
        private FurnitureDef Chosen()
        {
            var g = Game;
            if (_item != null) return Furniture.Get(_item);
            FurnitureDef first = null;
            foreach (var def in g.FurnitureForSale)
            {
                if (first == null) first = def;
                if (g.ActiveShop.HasFurniture(def.Id)) continue;
                _item = def.Id;
                return def;
            }
            _item = first.Id;
            return first;
        }

        private void ItemPanel(RectTransform panel)
        {
            Tutorial.Offer("furniture"); // kısa film: eşya al, dükkân güzelleşsin, müşteri gelsin
            var g = Game;
            var shop = g.ActiveShop;
            var def = Chosen();
            bool owned = shop.HasFurniture(def.Id);

            var row = UIKit.MakeRow(panel, 16f);
            UIKit.MakeRoundButton(row, "arrowleft", () => Step(-1), 92f);
            var col = UIKit.MakeColumn(row, 4f, 1f, TextAnchor.MiddleCenter);
            var name = UIKit.MakeBold(col, def.Name, 40, Theme.TextWarm, TextAnchor.MiddleCenter);
            UIKit.AddShadow(name);
            var tags = UIKit.MakeRow(col, 10f, false, TextAnchor.MiddleCenter);
            UIKit.MakeTag(tags, Furniture.EffectText(def), Theme.WithAlpha(Theme.Positive, 0.22f), Theme.PositiveText, 26, 48f);
            var right = UIKit.MakeRoundButton(row, "arrowleft", () => Step(1), 92f);
            Flip(right);

            var desc = UIKit.MakeLabel(panel, def.Description, 27, Theme.TextSoft, TextAnchor.MiddleCenter);
            desc.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.SetLayout(desc.gameObject, minHeight: 72f, preferredHeight: 72f);

            var buttons = UIKit.MakeRow(panel, 14f, true);
            var see = UIKit.MakeButton(buttons, _atHome ? "MAĞAZAYA DÖN" : "DÜKKÂNDA GÖR", ButtonStyle.Dark, () =>
            {
                _atHome = !_atHome;
                Ui.RefreshNow();
            }, _atHome ? "sofa" : "home", 112f, 30);
            UIKit.SetLayout(see.gameObject, preferredWidth: 0f, flexibleWidth: 1f);
            if (owned)
            {
                var b = UIKit.MakeButton(buttons, "DÜKKÂNINDA", ButtonStyle.Green, null, "check", 112f, 34);
                UIKit.SetLayout(b.gameObject, preferredWidth: 0f, flexibleWidth: 1.15f);
                UIKit.SetInteractable(b, false);
            }
            else
            {
                long cost = g.FurnitureCost(def);
                bool can = g.State.money >= cost;
                var buy = UIKit.MakeButton(buttons, "AL  ·  " + Money.Format(cost), ButtonStyle.Gold, () => Buy(def), "coin", 112f, 36, can ? null : "kasada yeterli para yok");
                UIKit.SetLayout(buy.gameObject, preferredWidth: 0f, flexibleWidth: 1.15f);
                UIKit.SetInteractable(buy, can);
                if (can) Tutorial.Tag(buy, "shop.buyitem");
            }

            var foot = UIKit.MakeRow(panel, 12f, false, TextAnchor.MiddleCenter);
            int have = Furniture.OwnedInDistrict(shop), all = g.FurnitureForSale.Count;
            UIKit.MakeBold(foot, shop.District.Name + " eşyaları: " + have + " / " + all, 25, have >= all ? Theme.PositiveText : Theme.TextMuted);
            if (shop.furniture.Count > 0)
            {
                var info = UIKit.MakeTag(foot, "Etkileri gör", Theme.Shade, Theme.GoldLight, 24, 46f, "info");
                var hit = info.GetComponent<Image>();
                UIKit.AddButton(hit, Bonuses);
            }
        }

        private static void Flip(Button button)
        {
            var icon = button.transform.childCount > 0 ? button.transform.GetChild(button.transform.childCount - 1) : null;
            if (icon != null) icon.localScale = new Vector3(-1f, 1f, 1f);
        }

        /// <summary>Mağazadaki sırayla önceki / sonraki eşya.</summary>
        private void Step(int by)
        {
            var room = Stage() as MiniShowroom;
            if (room == null) return;
            var order = new List<string>(room.Order);
            int i = order.IndexOf(Chosen().Id);
            _item = order[(i + by + order.Count) % order.Count];
            room.Select(_item, true);
            Ui.RefreshNow();
        }

        private void Buy(FurnitureDef def)
        {
            var g = Game;
            var r = g.BuyFurniture(def.Id);
            Ui.Report(r);
            if (!r.Ok) return;
            var room = _scene as MiniShowroom;
            if (room != null && !_atHome)
            {
                room.Pack(def.Id);
                room.Say(Furniture.OwnedInDistrict(g.ActiveShop) >= g.FurnitureForSale.Count ? "Hepsi senin oldu! Dükkân saraya döndü." : "Hayırlı olsun! Hemen paketleyip dükkânına yolluyorum.");
            }
            else
            {
                // Dükkânında bakarken aldı: mağazaya dönünce eşya "dükkânında" görünsün
                _scene = null;
                Sfx.Play(Sfx.Kind.Star, 0.7f);
            }
            Ui.RefreshNow();
        }

        /// <summary>Bu dükkândaki eşyaların toplam etkisi (başka semtten gelenler dahil).</summary>
        private void Bonuses()
        {
            var shop = Game.ActiveShop;
            var modal = Modal.Open(Ui.OverlayLayer, "Dükkânındaki eşyalar", "sofa");
            foreach (FurnitureEffect effect in Enum.GetValues(typeof(FurnitureEffect)))
            {
                double total = Furniture.Total(shop, effect);
                if (total <= 0) continue;
                var row = UIKit.MakeRow(modal.Body, 12f);
                UIKit.MakeIcon(row, "check", 36f, Theme.PositiveText);
                UIKit.MakeLabel(row, Furniture.EffectText(effect, total), 32, Theme.PositiveText, TextAnchor.MiddleLeft, FontStyle.Bold);
            }
            string here = "", other = "";
            foreach (var def in Furniture.All)
            {
                if (!shop.HasFurniture(def.Id)) continue;
                if (Furniture.SoldIn(def, shop.districtId)) here += (here.Length > 0 ? ", " : "") + def.Name;
                else other += (other.Length > 0 ? ", " : "") + def.Name;
            }
            if (here.Length > 0) UIKit.MakeLabel(modal.Body, here, 28, Theme.TextSoft).horizontalOverflow = HorizontalWrapMode.Wrap;
            if (other.Length > 0) UIKit.MakeLabel(modal.Body, "Başka semtten: " + other, 28, Theme.TextMuted).horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.MakeLabel(modal.Body, "Her semtin mobilyacısı kendi tarzında eşya satar; yeni semtte dükkân açınca yeni parçalar çıkar.", 25, Theme.TextMuted)
                .horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.MakeButton(modal.Body, "Kapat", ButtonStyle.Dark, modal.Close, "x", 92f, 32);
        }

        // ------------------------------------------------------------------
        //  Duvar, cam, tabela

        private void LookPanel(RectTransform panel)
        {
            var g = Game;
            var shop = g.ActiveShop;
            var part = Part;
            var options = Looks.Options(part);
            int current = Looks.Selected(shop, part);
            int index = _look >= 0 && _look < options.Count ? _look : current;
            var o = options[index];
            int quality = Looks.Quality(shop), after = quality - options[current].Quality + o.Quality;

            var row = UIKit.MakeRow(panel, 18f);
            var swatch = UIKit.MakePanel(row, Theme.Hex((uint)o.Color), 22f, "Swatch");
            UIKit.FixedSize(swatch.gameObject, 104f, 104f);
            UIKit.MakeOutline(swatch.transform, Theme.Gold, 22f, "Border", true);
            var col = UIKit.MakeColumn(row, 2f);
            var nameRow = UIKit.MakeRow(col, 8f);
            var name = UIKit.MakeBold(nameRow, o.Name, 38, Theme.TextWarm);
            UIKit.AddShadow(name);
            for (int q = 0; q < o.Quality; q++) UIKit.MakeIcon(nameRow, "star", 34f, Theme.GoldLight);
            UIKit.MakeLabel(col, o.Description, 26, Theme.TextSoft).horizontalOverflow = HorizontalWrapMode.Wrap;

            var effects = UIKit.MakeRow(panel, 14f, true);
            UIKit.SetLayout(effects.gameObject, minHeight: 100f);
            effects.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = true;
            Effect(effects, "Dükkânın şıklığı", quality + " / 6" + (after != quality ? "  >  " + after + " / 6" : ""), after > quality ? Theme.PositiveText : after < quality ? Theme.Warning : Theme.Text, Theme.Shade);
            Effect(effects, "Zengin müşteri", "+%" + Mathf.RoundToInt((float)(after * Looks.RichPerQuality) * 100f) + " şans", after > quality ? Theme.PositiveText : Theme.Text, Theme.Shade);

            var buttons = UIKit.MakeRow(panel, 14f, true);
            if (part == LookPart.Sign)
            {
                var rename = UIKit.MakeButton(buttons, "ADINI DEĞİŞTİR", ButtonStyle.Dark, () =>
                {
                    _scene = null; // tabela yeni adla çizilsin
                    AskShopName(Ui, g.State.activeShop);
                }, "tag", 112f, 30, "ücretsiz");
                UIKit.SetLayout(rename.gameObject, preferredWidth: 0f, flexibleWidth: 1f);
            }
            if (index == current)
            {
                var b = UIKit.MakeButton(buttons, "DÜKKÂNINDA BU VAR", ButtonStyle.Green, null, "check", 112f, part == LookPart.Sign ? 28 : 36);
                UIKit.SetLayout(b.gameObject, preferredWidth: 0f, flexibleWidth: 1.15f);
                UIKit.SetInteractable(b, false);
                return;
            }
            long cost = g.LookCost(part, index);
            string verb = part == LookPart.Wall ? "BOYAT" : part == LookPart.Glass ? "TAKTIR" : "ASTIR";
            var buy = UIKit.MakeButton(buttons, verb + "  ·  " + (cost > 0 ? Money.Format(cost) : "ÜCRETSİZ"), ButtonStyle.Gold, () =>
            {
                var r = g.BuyLook(part, index);
                Ui.Report(r);
                var booth = _scene as MiniBooth;
                if (r.Ok && booth != null)
                {
                    booth.Bought(index);
                    booth.Say("Ustalar hemen yola çıkıyor!");
                }
                Ui.RefreshNow();
            }, "coin", 112f, 36, g.State.money >= cost ? null : "kasada yeterli para yok");
            UIKit.SetLayout(buy.gameObject, preferredWidth: 0f, flexibleWidth: 1.15f);
            UIKit.SetInteractable(buy, g.State.money >= cost);
        }

        // ------------------------------------------------------------------
        //  Dükkânda gör

        /// <summary>Kendi dükkânının sahnesi, seçilen eşya yerinde: almadan önce nasıl duracağını gösterir.</summary>
        private void AtHome(ScreenHost host, RectTransform area, FurnitureDef def)
        {
            const float counterBottom = 530f;
            var shop = Game.ActiveShop;
            bool owned = shop.HasFurniture(def.Id);
            var copy = new ShopState
            {
                districtId = shop.districtId, wall = shop.wall, glass = shop.glass, sign = shop.sign, name = shop.name, furniture = new List<string>(shop.furniture),
            };
            if (!owned) copy.furniture.Add(def.Id);

            area.gameObject.AddComponent<RectMask2D>();
            Canvas.ForceUpdateCanvases();
            float height = area.rect.height > 200f ? area.rect.height : 1500f;
            var slot = FurnitureSlot(def.Id);
            // Alttan tezgâh görünsün; yüksekteki eşya üst çiplerin altında kalmasın
            float itemTop = 1210f - slot.y;
            float bottom = Mathf.Max(counterBottom, itemTop - height + host.MiniRowBottom + 110f);
            var stage = UIKit.MakeRect("ShopPreview", area);
            UIKit.Set(stage, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, -bottom), new Vector2(1080f, 2340f));
            var bg = ShopBackdrop(stage, copy);
            for (int i = 0; i < bg.transform.childCount; i++)
            {
                var child = bg.transform.GetChild(i);
                if (child.name != def.Id) continue;
                var glow = UIKit.MakeArt(bg.transform, "UI/glow", "Glow");
                glow.color = Theme.WithAlpha(Theme.GoldLight, 0.55f);
                float size = Mathf.Max(slot.width, slot.height) * 1.5f;
                UIKit.Set(glow.rectTransform, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(slot.x + slot.width / 2f, -(1100f + slot.y + slot.height / 2f)), new Vector2(size, size));
                glow.transform.SetSiblingIndex(i);
                Pulse.Attach(child, 0.03f, 1.6f);
                break;
            }
            CounterWithStock(stage, Game.State.inventory, counterBottom);
            CounterGlass(stage, copy, counterBottom);

            var tag = UIKit.MakeTag(stage, owned ? "DÜKKÂNINDA" : "BURAYA GELECEK", owned ? Theme.Positive : Theme.Gold, owned ? Theme.Text : Theme.OnGold, 30, 58f, owned ? "check" : "arrowdown");
            float x = Mathf.Clamp(slot.x + slot.width / 2f - 540f, -350f, 350f);
            UIKit.FitContent(tag.gameObject, true, false);
            UIKit.PlaceBottom(tag, x, itemTop + 10f, tag.sizeDelta.x, 58f);
        }

        // ------------------------------------------------------------------
        //  Dükkânın adı

        /// <summary>Dükkân adı penceresi (başka ekranlardan da açılır).</summary>
        public static void AskShopName(GameUI ui, int shopIndex, bool first = false)
        {
            var g = ui.Game;
            if (shopIndex < 0 || shopIndex >= g.State.shops.Count) return;
            if (first && _firstNameInput != null) return; // pencere zaten açık (yok edildiyse Unity null sayar)
            var shop = g.State.shops[shopIndex];
            var modal = Modal.Open(ui.OverlayLayer, first ? "Dükkânına bir ad ver" : shop.District.Name + " dükkânının adı", "tag", !first);
            string text = first
                ? "Hayırlı olsun, ilk dükkânın " + shop.District.Name + "'nda! Tabelaya ne yazalım? En çok " + ShopNames.MaxLength +
                  " harf. Sonra Mobilyacı'dan değiştirebilirsin."
                : "Tabelaya ne yazalım? En çok " + ShopNames.MaxLength + " harf. Boş bırakırsan \"" + ShopNames.Default + "\" yazar.";
            var hint = UIKit.MakeLabel(modal.Body, text, 30, Theme.TextSoft);
            hint.horizontalOverflow = HorizontalWrapMode.Wrap;
            var input = UIKit.MakeInput(modal.Body, shop.name, "Örn: Zaman Ustası", ShopNames.MaxLength);
            var row = UIKit.MakeRow(modal.Body, 20f, true);
            if (first) _firstNameInput = input.gameObject;
            System.Action done = () =>
            {
                if (first) _firstNameInput = null;
                modal.Close();
                if (first) g.MarkNamePrompted();
                ui.RefreshNow();
            };
            var cancel = UIKit.MakeButton(row, first ? ShopNames.Default + " kalsın" : "Vazgeç", ButtonStyle.Dark, done, null, 110f, 34);
            UIKit.EqualWidth(cancel);
            var ok = UIKit.MakeButton(row, "Tabelaya yaz", ButtonStyle.Gold, () =>
            {
                var r = g.RenameShop(shopIndex, input.text);
                if (r.Ok) ui.Report(r);
                done();
            }, "check", 110f, 34);
            UIKit.EqualWidth(ok);
        }

        private static GameObject _firstNameInput;
    }
}
