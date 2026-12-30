using System;
using System.Collections.Generic;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Mobilyacı: içinde gezilen mağaza. Semte özel parçalar ve her semtte satılan renkli mobilyalar kendi reyonlarında,
    /// gerçek boylarıyla sergilenir; beğenilen parça "DÜKKÂNDA GÖR" ile dükkânı döşeme ekranında denenir. Duvar, zemin ve
    /// tezgâh da o ekrandan seçilir; vitrin, cam ve tabelanın kendi reyonları vardır.
    /// </summary>
    public sealed class FurnitureStoreScreen : StoreScreen
    {
        private const int Items = 0, Goods = 1, Walls = 2, Glass = 4;
        public const int Cabinet = 3;

        private static readonly (string, string)[] Sections =
        {
            ("SEMTE ÖZEL", "star"), ("MOBİLYA", "sofa"), ("DUVAR ZEMİN", "home"), ("VİTRİN", "cabinet"), ("CAM", "sparkle"), ("TABELA", "flag"),
        };

        /// <summary>Açılacak reyon (vitrin ekranındaki "büyüt" kutusu vitrin reyonunu açar).</summary>
        public static int OpenSection = Items;

        private int _section;
        private MiniVenue _scene;
        private string _sceneKey;
        private string _item;       // seçili eşya
        private int _color;         // mobilyanın seçilen rengi
        private int _look = -1;     // denenen cam / tabela
        private bool _stay;         // dükkânı döşeme ekranından dönülüyor: reyon ve seçim kalsın

        public FurnitureStoreScreen(GameUI ui) : base(ui)
        {
        }

        protected override string VenueId => "mobilyaci";
        protected override string Title => "Mobilyacı";
        protected override string Icon => "sofa";
        protected override string VendorName => "Selin Hanım";
        protected override Customer Vendor => new Customer { Female = true, Look = 4242, Tier = WatchTier.OrtaSegment };
        protected override bool Drags => Showing;

        /// <summary>Eşyaların sergilendiği reyonlardan birinde miyiz?</summary>
        private bool Showing => _section == Items || _section == Goods;

        public override void OnShow()
        {
            _scene = null;
            _sceneKey = null;
            if (_stay)
            {
                _stay = false;
                return;
            }
            _section = OpenSection;
            OpenSection = Items;
            _item = null;
            _color = 0;
            _look = -1;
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
            if (Showing)
            {
                var room = new MiniShowroom(shop, Vendor, _section == Goods, seed);
                room.Picked = id =>
                {
                    if (id != _item) _color = 0;
                    _item = id;
                    var good = RoomGoods.Get(id);
                    room.Say(shop.Owns(good) >= good.Max ? "Bu zaten sende, çok yakıştı!" : Pitch(good));
                    Ui.RefreshNow();
                };
                room.Say(_section == Goods ? "Bunlar her dükkâna uyar; rengini sen seç!" : Hello(shop));
                room.Select(Chosen().Id, _item != null && _section == Goods);
                room.Dye(Chosen().Id, _color);
                room.Sounds.Clear();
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
                    booth.Say(Looks.Options(part, shop.districtId)[i].Quality >= 2 ? "Zevkine sağlık! En iyisi bu." : i == Looks.Selected(shop, part) ? "Şu an dükkânında bu var." : "Nasıl, yakıştı mı?");
                    Ui.RefreshNow();
                };
                booth.Say(part == LookPart.Glass ? "Camı değiştir, saatler parlasın." : "Tabela dükkânın yüzüdür!");
                _scene = booth;
            }
            return _scene;
        }

        private LookPart Part => _section == Glass ? LookPart.Glass : LookPart.Sign;

        private IEnumerable<WatchModel> Models()
        {
            foreach (var w in Game.State.inventory) yield return w.Model;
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

        private static string Pitch(RoomGood good)
        {
            if (good.District == null)
            {
                if (good.Is("otur")) return "Yanına sıcak bir şey koy, müşteri kalkmak istemez!";
                if (good.Is("isik")) return "Akşam bunu yak, dükkânın havası değişir.";
                if (good.Is("saat")) return "Saatçiye saat yakışır! Üç tanesini yan yana diz.";
                if (good.Is("yesil")) return "Biraz yeşillik her dükkâna iyi gelir.";
                if (good.Is("resim") || good.Is("ayna")) return "Boş duvar bırakma, hepsini doldur!";
                if (good.Is("usta")) return "Bunu gören, ustanın işi bildiğini anlar.";
                return "Dört rengi var, hangisi yakışırsa!";
            }
            switch (Furniture.Get(good.Id).Effect)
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
                if (i == Walls)
                {
                    _stay = true;
                    RoomScreen.OpenFromStore(Ui, MiniRoom.Oda);
                    return;
                }
                _section = i;
                _item = null;
                _color = 0;
                _look = -1;
                Ui.RefreshNow();
            }, Sections);
            if (Showing) ItemPanel(panel);
            else if (_section == Cabinet)
            {
                int level = Game.ActiveShop.Level(UpgradeType.Vitrin);
                UpgradePanel(panel, UpgradeType.Vitrin, "cabinet", "Vitrin doluysa müşteriden saat alamazsın. Şu an " + Game.StockCount + " / " + Game.DisplayCapacity + " dolu.",
                    Upgrades.DisplayCapacity(level) + " saat", Upgrades.DisplayCapacity(level + 1) + " saat", () => (_scene as MiniCabinet)?.Grow());
            }
            else LookPanel(panel);
        }

        /// <summary>Seçili eşya; seçilmediyse (rehberin ve öğreticinin de göstereceği) alınabilecek ilk parça.</summary>
        private RoomGood Chosen()
        {
            if (_item != null) return RoomGoods.Get(_item);
            var shop = Game.ActiveShop;
            RoomGood first = null;
            foreach (var good in OnSale())
            {
                if (first == null) first = good;
                if (shop.Owns(good) >= good.Max) continue;
                first = good;
                break;
            }
            _item = first.Id;
            return first;
        }

        /// <summary>Bu reyonda satılanlar.</summary>
        private IEnumerable<RoomGood> OnSale()
        {
            if (_section == Goods)
            {
                foreach (var good in RoomGoods.All) if (good.District == null && !good.Fixed) yield return good;
            }
            else foreach (var def in Game.FurnitureForSale) yield return RoomGoods.Get(def.Id);
        }

        private void ItemPanel(RectTransform panel)
        {
            Tutorial.Offer("furniture"); // kısa film: eşya al, dükkân güzelleşsin, müşteri gelsin
            var g = Game;
            var shop = g.ActiveShop;
            var good = Chosen();
            int have = shop.Owns(good);
            bool full = have >= good.Max;

            var row = UIKit.MakeRow(panel, 16f);
            UIKit.MakeRoundButton(row, "arrowleft", () => Step(-1), 92f);
            var col = UIKit.MakeColumn(row, 4f, 1f, TextAnchor.MiddleCenter);
            var name = UIKit.MakeBold(col, good.Name, 40, Theme.TextWarm, TextAnchor.MiddleCenter);
            UIKit.AddShadow(name);
            var tags = UIKit.MakeRow(col, 10f, false, TextAnchor.MiddleCenter);
            string effect = RoomGoods.EffectText(good, shop.districtId);
            UIKit.MakeTag(tags, effect, Theme.WithAlpha(Theme.Positive, 0.22f), Theme.PositiveText, effect.Length > 34 ? 22 : 26, 48f);
            var right = UIKit.MakeRoundButton(row, "arrowleft", () => Step(1), 92f);
            Flip(right);

            if (good.ColorNames != null) Colors(panel, good);
            else
            {
                var desc = UIKit.MakeLabel(panel, good.Description, 27, Theme.TextSoft, TextAnchor.MiddleCenter);
                desc.horizontalOverflow = HorizontalWrapMode.Wrap;
                UIKit.SetLayout(desc.gameObject, minHeight: 72f, preferredHeight: 72f);
            }

            var buttons = UIKit.MakeRow(panel, 14f, true);
            var see = UIKit.MakeButton(buttons, "DÜKKÂNDA GÖR", ButtonStyle.Dark, () =>
            {
                _stay = true;
                RoomScreen.OpenFromStore(Ui, MiniRoom.ShelfOf(good), good.Id, _color);
            }, "home", 112f, 30);
            UIKit.SetLayout(see.gameObject, preferredWidth: 0f, flexibleWidth: 1f);
            if (full)
            {
                var b = UIKit.MakeButton(buttons, "DÜKKÂNINDA", ButtonStyle.Green, null, "check", 112f, 34, good.Max > 1 ? good.Max + " tane var" : null);
                UIKit.SetLayout(b.gameObject, preferredWidth: 0f, flexibleWidth: 1.15f);
                UIKit.SetInteractable(b, false);
            }
            else
            {
                long cost = g.GoodCost(good);
                bool can = g.State.money >= cost;
                var buy = UIKit.MakeButton(buttons, "AL  ·  " + Money.Format(cost), ButtonStyle.Gold, () => Buy(good), "coin", 112f, 36,
                    !can ? "kasada yeterli para yok" : have > 0 ? "dükkânında " + have + " tane var" : null);
                UIKit.SetLayout(buy.gameObject, preferredWidth: 0f, flexibleWidth: 1.15f);
                UIKit.SetInteractable(buy, can);
                if (can) Tutorial.Tag(buy, "shop.buyitem");
            }

            var foot = UIKit.MakeRow(panel, 12f, false, TextAnchor.MiddleCenter);
            if (_section == Goods) UIKit.MakeBold(foot, "Dükkânında " + shop.goods.Count + " mobilya var", 25, Theme.TextMuted);
            else
            {
                int owned = Furniture.OwnedInDistrict(shop), all = g.FurnitureForSale.Count;
                UIKit.MakeBold(foot, shop.District.Name + " eşyaları: " + owned + " / " + all, 25, owned >= all ? Theme.PositiveText : Theme.TextMuted);
            }
            var info = UIKit.MakeTag(foot, "Etkileri gör", Theme.Shade, Theme.GoldLight, 24, 46f, "info");
            UIKit.AddButton(info.GetComponent<Image>(), Bonuses);
        }

        /// <summary>Mobilyanın dört rengi.</summary>
        private void Colors(RectTransform panel, RoomGood good)
        {
            var row = UIKit.MakeRow(panel, 18f, false, TextAnchor.MiddleCenter);
            UIKit.SetLayout(row.gameObject, minHeight: 72f, preferredHeight: 72f);
            for (int i = 0; i < good.ColorNames.Length; i++)
            {
                int color = i;
                bool on = i == _color;
                var dot = UIKit.MakePanel(row, on ? Theme.GoldLight : Theme.ShadeBorder, 36f, "Color");
                UIKit.FixedSize(dot.gameObject, 72f, 72f);
                var fill = UIKit.MakePanel(dot.transform, Theme.Hex((uint)good.Swatches[i]), 30f, "Fill");
                UIKit.Place(fill.rectTransform, on ? 58f : 64f, on ? 58f : 64f);
                fill.raycastTarget = false;
                UIKit.AddButton(dot, () =>
                {
                    _color = color;
                    (_scene as MiniShowroom)?.Dye(good.Id, color);
                    Ui.RefreshNow();
                });
            }
            var label = UIKit.MakeBold(row, good.ColorNames[_color], 30, Theme.TextSoft);
            UIKit.SetLayout(label.gameObject, minWidth: 190f, preferredWidth: 190f);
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
            _color = 0;
            room.Select(_item, true);
            room.Dye(_item, 0);
            Ui.RefreshNow();
        }

        private void Buy(RoomGood good)
        {
            var g = Game;
            var r = g.BuyGood(good.Id, good.ColorNames != null ? _color : -1);
            Ui.Report(r);
            if (!r.Ok) return;
            var room = _scene as MiniShowroom;
            if (room != null)
            {
                room.Pack(good.Id);
                room.Say(good.District != null && Furniture.OwnedInDistrict(g.ActiveShop) >= g.FurnitureForSale.Count ? "Hepsi senin oldu! Dükkân saraya döndü."
                    : "Hayırlı olsun! Yerini beğenmezsen dükkânda \"Döşe\"den değiştir.");
            }
            Ui.RefreshNow();
        }

        /// <summary>Bu dükkândaki eşyaların ve yerleşimin toplam etkisi (başka semtten gelenler dahil).</summary>
        private void Bonuses()
        {
            var shop = Game.ActiveShop;
            var plan = RoomPlan.Load(shop, Game.State.trophies.Count > 0);
            var modal = Modal.Open(Ui.OverlayLayer, "Dükkânındaki eşyalar", "sofa");
            foreach (FurnitureEffect effect in Enum.GetValues(typeof(FurnitureEffect)))
            {
                double total = Furniture.Total(shop, effect);
                if (total <= 0) continue;
                var row = UIKit.MakeRow(modal.Body, 12f);
                UIKit.MakeIcon(row, "check", 36f, Theme.PositiveText);
                UIKit.MakeLabel(row, Furniture.EffectText(effect, total), 32, Theme.PositiveText, TextAnchor.MiddleLeft, FontStyle.Bold);
            }
            string other = "";
            foreach (var def in Furniture.All)
                if (shop.HasFurniture(def.Id) && !Furniture.SoldIn(def, shop.districtId)) other += (other.Length > 0 ? ", " : "") + def.Name;
            if (other.Length > 0) UIKit.MakeLabel(modal.Body, "Başka semtten: " + other, 28, Theme.TextMuted).horizontalOverflow = HorizontalWrapMode.Wrap;

            var stars = UIKit.MakeRow(modal.Body, 12f);
            UIKit.MakeBold(stars, "Yerleşimin şıklığı", 30, Theme.TextWarm);
            UIKit.MakeStars(stars, plan.Stars, 5, 36f);
            string nooks = "";
            foreach (int i in plan.Nooks) nooks += (nooks.Length > 0 ? "\n" : "") + RoomGoods.Nooks[i].Name + ": " + RoomGoods.Nooks[i].Bonus;
            UIKit.MakeLabel(modal.Body, nooks.Length > 0 ? nooks : "Henüz kurulu köşe yok.", 28, nooks.Length > 0 ? Theme.PositiveText : Theme.TextMuted).horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.MakeLabel(modal.Body, "Birbirine yakışan eşyaları yan yana koyunca köşe olur ve bonus verir: koltukla sehpa çay köşesi, üç saat saat duvarı. Yerlerini dükkândaki \"Döşe\"den değiştirirsin.", 25, Theme.TextMuted)
                .horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.MakeButton(modal.Body, "Kapat", ButtonStyle.Dark, modal.Close, "x", 92f, 32);
        }

        // ------------------------------------------------------------------
        //  Cam ve tabela

        private void LookPanel(RectTransform panel)
        {
            var g = Game;
            var shop = g.ActiveShop;
            var part = Part;
            var options = Looks.Options(part, shop.districtId);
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
            Effect(effects, "Dükkânın şıklığı", quality + " / " + Looks.MaxQuality + (after != quality ? "  >  " + after + " / " + Looks.MaxQuality : ""), after > quality ? Theme.PositiveText : after < quality ? Theme.Warning : Theme.Text, Theme.Shade);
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
            string verb = part == LookPart.Glass ? "TAKTIR" : "ASTIR";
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
