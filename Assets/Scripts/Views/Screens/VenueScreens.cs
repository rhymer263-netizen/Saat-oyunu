using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>Mobilyacı: vitrin dolabını büyütme ve dükkâna eşya (tablo, dış vitrin, koltuk...) alma.</summary>
    public sealed class FurnitureStoreScreen : VenueScreen
    {
        public FurnitureStoreScreen(GameUI ui) : base(ui)
        {
        }

        protected override string VenueId => "mobilyaci";
        protected override string Title => "Mobilyacı";
        protected override string Icon => "sofa";
        protected override string VendorName => "Selin Hanım";
        protected override Customer Vendor => new Customer { Female = true, Look = 4242, Tier = WatchTier.OrtaSegment };

        protected override string Greeting()
        {
            var shop = Game.ActiveShop;
            int forSale = Game.FurnitureForSale.Count;
            if (forSale > 0 && Furniture.OwnedInDistrict(shop) >= forSale && Game.IsMaxed(UpgradeType.Vitrin))
                return "Dükkânında eksik bir şey kalmadı, maşallah! Saray gibi oldu.";
            if (Furniture.OwnedInDistrict(shop) == 0)
                return DistrictPitch(shop.districtId);
            return "Yine hoş geldin! Bu semte özel parçalarım var, dükkânına çok yakışır.";
        }

        /// <summary>Her semtin mobilyacısı kendi tarzını över (eşyalar semte özel).</summary>
        private static string DistrictPitch(string districtId)
        {
            switch (districtId)
            {
                case "mahalle": return "Mahalle dükkânına sıcacık parçalarım var: semaver, tavla, guguklu saat... Tekir'in sepeti bile!";
                case "carsi": return "Çarşıya yakışır işler getirdim: İznik çinisi, mozaik fenerler, sedef kakmalı sehpa...";
                case "kadikoy": return "Kadıköy'e bohem bir hava lazım: sokak sanatı, vapur maketi, espresso... Bir de bronz boğa!";
                case "bagdat": return "Caddeye şıklık lazım: akvaryum, makaron ikramlığı, parmak izli kasa... Hepsi son moda.";
                case "nisantasi": return "Nişantaşı'na ancak en iyisi yakışır: kuyruklu piyano, mermer büst, kırmızı halı...";
                default: return "Dükkânını güzelleştirelim! Bu semte özel parçalarım var.";
            }
        }

        protected override void BuildList(RectTransform list)
        {
            Tutorial.Offer("furniture"); // kısa film: eşya al, dükkân güzelleşsin, müşteri gelsin
            var quest = Game.CurrentGuide;
            _tagBuy = true;
            if (quest != null && quest.Id == "furniture")
            {
                // Rehber buraya getirdi: alabileceği eşyalar en üstte dursun
                Section(list, Game.ActiveShop.District.Name + " eşyaları");
                foreach (var def in Game.FurnitureForSale) Item(list, def);
                Section(list, "Vitrin dolabı");
                UpgradeCard(list, UpgradeType.Vitrin, "cabinet");
                return;
            }

            Section(list, "Vitrin dolabı");
            UpgradeCard(list, UpgradeType.Vitrin, "cabinet");

            Section(list, "Dükkânın görünüşü");
            LooksCard(list, LookPart.Wall, "Duvar rengi");
            LooksCard(list, LookPart.Glass, "Tezgâh camı");
            LooksCard(list, LookPart.Sign, "Tabela");
            NameCard(list);

            var shop = Game.ActiveShop;
            Section(list, shop.District.Name + " eşyaları");
            Bonuses(list);
            var note = UIKit.MakeLabel(list, "Her semtin mobilyacısı kendi tarzında eşya satar; yeni semtte dükkân açınca yeni parçalar çıkar.",
                24, Theme.TextMuted);
            note.horizontalOverflow = HorizontalWrapMode.Wrap;
            foreach (var def in Game.FurnitureForSale) Item(list, def);

            // Eski kayıtlardan kalan, başka semtin eşyaları (etkisi sürer)
            bool header = false;
            foreach (var def in Furniture.All)
            {
                if (!shop.HasFurniture(def.Id) || Furniture.SoldIn(def, shop.districtId)) continue;
                if (!header)
                {
                    Section(list, "Başka semtten gelenler");
                    header = true;
                }
                Item(list, def);
            }
        }

        /// <summary>Dükkânın adı: tabelada ne yazacağı. Ücretsiz.</summary>
        private void NameCard(RectTransform list)
        {
            var g = Game;
            var shop = g.ActiveShop;
            var card = UIKit.MakeCard(list, null, 26, 12);
            var head = UIKit.MakeRow(card, 14f);
            UIKit.MakeIcon(head, "tag", 50f, Theme.GoldLight);
            var col = UIKit.MakeColumn(head, 0f, 1f);
            UIKit.MakeBold(col, "Dükkânın adı", 34, Theme.TextWarm);
            UIKit.MakeLabel(col, "Tabelada yazar: " + ShopNames.Title(shop), 26,
                string.IsNullOrEmpty(shop.name) ? Theme.TextMuted : Theme.GoldLight);
            var b = UIKit.MakeButton(head, "AD VER", ButtonStyle.Gold, () => AskShopName(Ui, g.State.activeShop), "tag", 84f, 28);
            UIKit.SetLayout(b.gameObject, 230f, 84f, 0f, -1f);
        }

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

        /// <summary>Duvar / cam / tabela seçenekleri: renk örneği, fiyat; şık seçenekler zengin müşteri çeker.</summary>
        private void LooksCard(RectTransform list, LookPart part, string title)
        {
            var g = Game;
            var shop = g.ActiveShop;
            int selected = Looks.Selected(shop, part);
            var card = UIKit.MakeCard(list, null, 26, 12);
            var head = UIKit.MakeRow(card, 14f);
            UIKit.MakeIcon(head, part == LookPart.Wall ? "home" : part == LookPart.Glass ? "sparkle" : "flag", 50f, Theme.GoldLight);
            var col = UIKit.MakeColumn(head, 0f, 1f);
            UIKit.MakeBold(col, title, 34, Theme.TextWarm);
            int quality = Looks.Quality(shop);
            UIKit.MakeLabel(col, "Şıklık " + quality + "/6  ·  zengin müşteri +%" + Mathf.RoundToInt((float)Looks.RichBonus(shop) * 100f), 24,
                quality > 0 ? Theme.PositiveText : Theme.TextMuted);

            var options = Looks.Options(part);
            for (int i = 0; i < options.Count; i++)
            {
                var o = options[i];
                int index = i;
                bool current = i == selected;
                var row = UIKit.MakeRow(card, 16f);
                var swatch = UIKit.MakePanel(row, Theme.Hex((uint)o.Color), 18f, "Swatch");
                UIKit.FixedSize(swatch.gameObject, 84f, 84f);
                UIKit.MakeOutline(swatch.transform, current ? Theme.Gold : new Color(0f, 0f, 0f, 0.4f), 18f, "Border", current);
                var c = UIKit.MakeColumn(row, 0f, 1f);
                var nameRow = UIKit.MakeRow(c, 10f);
                UIKit.MakeBold(nameRow, o.Name, 28, current ? Theme.GoldLight : Theme.Text);
                for (int q = 0; q < o.Quality; q++) UIKit.MakeIcon(nameRow, "star", 26f, Theme.GoldLight);
                var d = UIKit.MakeLabel(c, o.Description, 22, Theme.TextMuted);
                d.horizontalOverflow = HorizontalWrapMode.Wrap;
                Button b;
                if (current)
                {
                    b = UIKit.MakeButton(row, "SEÇİLİ", ButtonStyle.Green, null, "check", 76f, 26);
                    UIKit.SetInteractable(b, false);
                }
                else
                {
                    long cost = g.LookCost(part, i);
                    b = UIKit.MakeButton(row, cost > 0 ? Money.Format(cost) : "ÜCRETSİZ", ButtonStyle.Gold, Act(() => g.BuyLook(part, index)),
                        null, 76f, 26);
                    UIKit.SetInteractable(b, g.State.money >= cost);
                }
                UIKit.SetLayout(b.gameObject, minWidth: 230f, preferredWidth: 230f, flexibleWidth: 0f);
            }
        }

        /// <summary>Bu dükkândaki eşyaların toplam etkisi.</summary>
        private void Bonuses(RectTransform list)
        {
            var shop = Game.ActiveShop;
            if (shop.furniture.Count == 0) return;

            var card = UIKit.MakeCard(list, null, 28, 10);
            UIKit.MakeBold(card, "DÜKKÂNINDAKİ ETKİLER  ·  " + Furniture.OwnedInDistrict(shop) + "/" + Game.FurnitureForSale.Count + " EŞYA",
                24, Theme.TextDim);
            foreach (FurnitureEffect effect in System.Enum.GetValues(typeof(FurnitureEffect)))
            {
                double total = Furniture.Total(shop, effect);
                if (total <= 0) continue;
                var row = UIKit.MakeRow(card, 12f);
                UIKit.MakeIcon(row, "check", 34f, Theme.PositiveText);
                UIKit.MakeLabel(row, Furniture.EffectText(effect, total), 30, Theme.PositiveText, TextAnchor.MiddleLeft,
                    FontStyle.Bold);
            }
        }

        private void Item(RectTransform list, FurnitureDef def)
        {
            var g = Game;
            var card = ProductCard(list, "Furniture/" + def.Id, FurnitureSize(def.Id), null, def.Name,
                Furniture.EffectText(def), def.Description);
            string id = def.Id;
            bool tag = _tagBuy && !g.ActiveShop.HasFurniture(id) && g.State.money >= g.FurnitureCost(def);
            if (tag) _tagBuy = false;
            BuyButton(card, g.ActiveShop.HasFurniture(id), "DÜKKÂNINDA", g.FurnitureCost(def), true,
                () => g.BuyFurniture(id), null, tag ? "shop.buyitem" : null);
        }

        private bool _tagBuy; // öğreticinin eli ilk alınabilen eşyayı gösterir
    }

    /// <summary>Reklam ajansı: kalıcı reklam (her gün +müşteri) ve sabahları o güne özel kampanyalar.</summary>
    public sealed class AdAgencyScreen : VenueScreen
    {
        public AdAgencyScreen(GameUI ui) : base(ui)
        {
        }

        protected override string VenueId => "reklam";
        protected override string Title => "Reklam Ajansı";
        protected override string Icon => "megaphone";
        protected override string VendorName => "Deniz";
        protected override Customer Vendor => new Customer { Female = true, Look = 777, Tier = WatchTier.Ekonomik };

        protected override string Greeting()
        {
            var g = Game;
            if (g.TodayCampaign != null) return "Kampanyan yayında! Bugün dükkânının kapısı hiç durmayacak.";
            if (g.CampaignBoughtToday) return "Bugünkü kampanyan başka dükkânın için. Yarın yine bekleriz!";
            if (g.Phase != DayPhase.Morning) return "Kampanyalar sabah başlar, dükkân açılmadan. Yarın erkenden uğra!";
            return "Bugün dükkânına müşteri mi lazım? Hemen bir kampanya patlatalım!";
        }

        protected override void BuildList(RectTransform list)
        {
            var g = Game;
            Section(list, "Bugünlük kampanya");
            if (g.Phase != DayPhase.Morning && !g.CampaignBoughtToday)
                UIKit.MakeWarning(list, "Kampanya ancak sabah, dükkân açılmadan yapılabilir.", Theme.TextSoft, "info");
            foreach (var def in Campaigns.All) Campaign(list, def);

            Section(list, "Kalıcı reklam");
            UpgradeCard(list, UpgradeType.Reklam, "megaphone");
        }

        private void Campaign(RectTransform list, CampaignDef def)
        {
            var g = Game;
            var card = ProductCard(list, null, Vector2.zero, CampaignIcon(def.Id), def.Name,
                "Bugün +" + def.Customers + " müşteri", def.Description);
            bool bought = g.CampaignBoughtToday && g.State.campaignId == def.Id;
            bool can = g.Phase == DayPhase.Morning && !g.CampaignBoughtToday;
            string reason = g.CampaignBoughtToday ? "bugün zaten bir kampanya yaptın" : "sadece sabah";
            string id = def.Id;
            BuyButton(card, bought, "BUGÜN YAYINDA", g.CampaignCost(def), can, () => g.BuyCampaign(id), reason);
        }

        private static string CampaignIcon(string id)
        {
            switch (id)
            {
                case "ilan": return "tag";
                case "gazete": return "chat";
                case "radyo": return "megaphone";
                default: return "sparkle";
            }
        }
    }

    /// <summary>Güvenlik şirketi: kasa, alarm, kamera. Premium ve Lüks saat müşterileri için şart.</summary>
    public sealed class SecurityScreen : VenueScreen
    {
        public SecurityScreen(GameUI ui) : base(ui)
        {
        }

        protected override string VenueId => "guvenlik";
        protected override string Title => "Güvenlik";
        protected override string Icon => "shield";
        protected override string VendorName => "Kemal Bey";
        protected override Customer Vendor => new Customer { Female = false, Look = 31337, Tier = WatchTier.Premium };

        protected override string Greeting()
        {
            var g = Game;
            if (g.IsMaxed(UpgradeType.Guvenlik)) return "Dükkânın kale gibi. Gönül rahatlığıyla lüks saat satabilirsin.";
            if (g.SecurityLimitsCustomers)
                return "Bu semtte pahalı saat müşterisi var ama dükkânın güvensiz. Onlar kapına gelmez!";
            return "Pahalı saat işine girmeden önce kasa, alarm ve kamera şart. Ben buradayım.";
        }

        protected override void BuildList(RectTransform list)
        {
            var g = Game;
            var card = UIKit.MakeCard(list, null, 28, 10);
            UIKit.MakeBold(card, "BU DÜKKÂNA GELEN EN PAHALI SAAT", 24, Theme.TextDim);
            var tier = (WatchTier)g.MaxTradeTier;
            var row = UIKit.MakeRow(card, 14f);
            TierTag(row, tier, 30, 56f);
            if (g.SecurityLimitsCustomers)
                UIKit.MakeWarning(card, "Semtte daha pahalı saat isteyenler var; güvenliği artırınca onlar da gelir.");
            else
                UIKit.MakeLabel(card, "Semtin bütün müşterileri dükkânına gelebiliyor.", Theme.FontSmall, Theme.PositiveText);

            UpgradeCard(list, UpgradeType.Guvenlik, "shield");
        }
    }
}
