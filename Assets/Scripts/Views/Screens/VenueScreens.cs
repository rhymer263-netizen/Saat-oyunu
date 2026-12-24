using System;
using System.Collections.Generic;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Reklam ajansı: her reklamın dükkânının adıyla basılmış hâli görünür. Sabahları o güne özel bir kampanya, ayrıca
    /// mahalleye asılan kalıcı reklam (her gün +müşteri).
    /// </summary>
    public sealed class AdAgencyScreen : StoreScreen
    {
        private MiniAgency _scene;
        private int _tab;

        public AdAgencyScreen(GameUI ui) : base(ui)
        {
        }

        public override string StateKey => base.StateKey + "|" + _tab;

        protected override string VenueId => "reklam";
        protected override string Title => "Reklam Ajansı";
        protected override string Icon => "megaphone";
        protected override string VendorName => "Deniz";
        protected override Customer Vendor => new Customer { Female = true, Look = 717, Tier = WatchTier.Ekonomik };
        protected override float PanelHeight => 540f;

        public override void OnShow()
        {
            _scene = null;
            var g = Game;
            // Kampanya yapılabiliyorsa vitrinde ilan, yayındaysa o kampanya, yoksa kalıcı reklam açılır
            _tab = g.TodayCampaign != null ? IndexOf(g.TodayCampaign.Id) : g.Phase == DayPhase.Morning && !g.CampaignBoughtToday ? 0 : MiniAgency.Permanent;
        }

        private static int IndexOf(string id)
        {
            for (int i = 0; i < Campaigns.All.Count; i++) if (Campaigns.All[i].Id == id) return i;
            return 0;
        }

        protected override MiniVenue Stage()
        {
            var g = Game;
            if (_scene == null)
            {
                _scene = new MiniAgency(Vendor, ShopNames.Title(g.ActiveShop), g.ActiveShop.Level(UpgradeType.Reklam), g.TodayCampaign?.Id, StoreWatches.Of(g), Environment.TickCount);
                _scene.Say(g.TodayCampaign != null ? "Kampanyan yayında! Kapın bugün hiç durmayacak."
                    : g.CampaignBoughtToday ? "Bugünkü kampanyan öbür dükkânın için. Yarın yine bekleriz!"
                    : g.Phase != DayPhase.Morning ? "Kampanyalar sabah başlar, dükkân açılmadan. Yarın erkenden uğra!"
                    : "Bak, dükkânının adıyla bastım bile! Hangisini patlatalım?");
            }
            _scene.Show(_tab);
            return _scene;
        }

        private static readonly (string, string)[] Sections =
            { ("EL İLANI", "tag"), ("GAZETE", "doc"), ("RADYO", "music"), ("FENOMEN", "camera"), ("KALICI", "megaphone") };

        protected override void BuildPanel(RectTransform panel)
        {
            var g = Game;
            Tabs(panel, _tab, i =>
            {
                _tab = i;
                _scene.Show(i);
                _scene.Say(Pitch(i));
                Ui.RefreshNow();
            }, Sections);
            if (_tab == MiniAgency.Permanent)
            {
                int level = g.ActiveShop.Level(UpgradeType.Reklam);
                bool maxed = g.IsMaxed(UpgradeType.Reklam);
                UpgradePanel(panel, UpgradeType.Reklam, "megaphone",
                    maxed ? "Mahallede adını duymayan kalmadı." : "Sıradaki: " + MiniAgency.Steps[Mathf.Min(level, MiniAgency.Steps.Length - 1)] + ". Kalıcıdır, her gün müşteri getirir.",
                    Upgrades.EffectText(UpgradeType.Reklam, level), Upgrades.EffectText(UpgradeType.Reklam, level + 1), () =>
                    {
                        _scene.Hang();
                        _scene.Say(g.IsMaxed(UpgradeType.Reklam) ? "Artık bütün mahalle seni konuşuyor!" : "Astık bile! Yarından tezi yok, kapın çalar.");
                        Ui.RefreshNow();
                    });
                return;
            }
            CampaignPanel(panel, Campaigns.All[_tab]);
        }

        private static string Pitch(int tab)
        {
            switch (tab)
            {
                case 0: return "Bizim çocuklar çarşıda dağıtır. Ucuz ama iş görür.";
                case 1: return "Yarım sayfa! Kahvede herkesin elinde sen varsın.";
                case 2: return "Sabah programında adını üç kere söyletirim!";
                case 3: return "Selin paylaşırsa kapında kuyruk olur, benden söylemesi.";
                default: return "Bir kere asarız, her gün müşteri getirir. En sağlamı bu.";
            }
        }

        private void CampaignPanel(RectTransform panel, CampaignDef def)
        {
            var g = Game;
            string id = def.Id;
            long cost = g.CampaignCost(def);
            bool live = g.TodayCampaign != null && g.TodayCampaign.Id == id;
            Head(panel, Sections[_tab].Item2, UIKit.UpperTr(def.Name), def.Description);

            var tiles = UIKit.MakeRow(panel, 12f, true);
            UIKit.MakeTile(tiles, "people", Theme.PositiveText, "+" + def.Customers + " müşteri", "sadece bugün", 108f, 33, Theme.PositiveText);
            int usual = g.ExpectedCustomers - g.CampaignCustomers;
            UIKit.MakeTile(tiles, "shop", Theme.TextSoft, usual + " yerine " + (usual + def.Customers), "beklenen müşteri", 108f, 33);
            UIKit.MakeTile(tiles, "coin", Theme.GoldLight, Money.Format(Money.RoundNice(cost / (double)def.Customers)), "müşteri başı", 108f, 33);

            bool can = g.Phase == DayPhase.Morning && !g.CampaignBoughtToday;
            string sub = live || can && g.State.money >= cost ? null
                : g.CampaignBoughtToday ? "günde bir kampanya yapılır" : g.Phase != DayPhase.Morning ? "sabah, dükkân açılmadan" : "kasada yeterli para yok";
            var note = UIKit.MakeLabel(panel, live ? "Müşteriler bugün boyunca gelecek." : "Bu dükkânda, sadece bugün geçerli. Günde bir kampanya yapılır.", 25, Theme.TextMuted, TextAnchor.MiddleCenter);
            note.horizontalOverflow = HorizontalWrapMode.Wrap;
            var buy = UIKit.MakeButton(panel, live ? "YAYINDA" : "YAYINLA  ·  " + Money.Format(cost), live ? ButtonStyle.Green : ButtonStyle.Gold, () =>
            {
                var r = g.BuyCampaign(id);
                Ui.Report(r);
                if (!r.Ok) return;
                _scene.Launch(id);
                _scene.Say("Yayındayız! Kepengi aç, geliyorlar!");
                Ui.RefreshNow();
            }, live ? "check" : "megaphone", 116f, 40, sub);
            UIKit.SetInteractable(buy, !live && sub == null);
        }
    }

    /// <summary>
    /// Güvenlik şirketi: kontrol odasındaki ekranda dükkânının gece hâli. Cihazlar takıldıkça ekranda görünür, "hırsız
    /// denemesi" farkı gösterir. Premium ve üstü saat müşterileri için şart.
    /// </summary>
    public sealed class SecurityScreen : StoreScreen
    {
        private static readonly string[] Packs = { "", "Alarm + çelik kepenk", "Kameralar + kırılmaz cam", "Lazer, kafes + gece bekçisi" };

        private MiniGuard _scene;

        public SecurityScreen(GameUI ui) : base(ui)
        {
        }

        protected override string VenueId => "guvenlik";
        protected override string Title => "Güvenlik";
        protected override string Icon => "shield";
        protected override string VendorName => "Kemal Bey";
        protected override Customer Vendor => new Customer { Female = false, Look = 31337, Tier = WatchTier.Premium };
        protected override float PanelHeight => 640f;

        public override void OnShow() => _scene = null;

        protected override MiniVenue Stage()
        {
            var g = Game;
            if (_scene != null) return _scene;
            _scene = new MiniGuard(Vendor, g.ActiveShop.Level(UpgradeType.Guvenlik), ShopNames.Title(g.ActiveShop), StoreWatches.Of(g), Environment.TickCount);
            _scene.Say(g.IsMaxed(UpgradeType.Guvenlik) ? "Dükkânın kale gibi! Gönül rahatlığıyla lüks saat sat."
                : g.SecurityLimitsCustomers ? "Zengin müşteri bu güvenlikle kapına gelmez! Mavi çizgiler sıradaki paket."
                : "Dükkânını canlı izliyoruz. Bir hırsız denemesi yapalım mı?");
            return _scene;
        }

        protected override void BuildPanel(RectTransform panel)
        {
            var g = Game;
            int level = g.ActiveShop.Level(UpgradeType.Guvenlik);

            // Hangi saatin müşterisi gelir: sınıf merdiveni
            var title = UIKit.MakeRow(panel, 12f);
            var t = UIKit.MakeBold(title, "BU DÜKKÂNA GELEN MÜŞTERİLER", 25, Theme.TextDim);
            UIKit.SetLayout(t.gameObject, flexibleWidth: 1f);
            var test = UIKit.MakeButton(title, "HIRSIZ DENEMESİ", ButtonStyle.Red, _scene.Test, "mask", 76f, 26);
            UIKit.SetLayout(test.gameObject, minWidth: 340f, preferredWidth: 340f);
            var ladder = UIKit.MakeRow(panel, 8f, true);
            for (int tier = (int)WatchTier.OrtaSegment; tier <= (int)WatchTier.UltraLuks; tier++)
            {
                bool safe = tier <= Upgrades.SecurityTierCap(level), here = tier <= g.ActiveDistrict.MaxTier;
                Step(ladder, (WatchTier)tier, safe && here, !here ? "semtte yok" : "Sv. " + (tier - (int)WatchTier.OrtaSegment) + " ister");
            }

            bool maxed = g.IsMaxed(UpgradeType.Guvenlik);
            UpgradePanel(panel, UpgradeType.Guvenlik, "shield", maxed ? "Bütün cihazlar takılı." : "Sıradaki paket: " + Packs[level + 1] + ".",
                Risk(level), Risk(level + 1), () =>
                {
                    _scene.Upgrade();
                    _scene.Say(g.IsMaxed(UpgradeType.Guvenlik) ? "Kale oldu burası! Lazer, kafes, bekçi: hepsi tamam." : "Ekip takıyor! Bitince bir hırsız denemesi yap da gör.");
                    Ui.RefreshNow();
                });
        }

        private static string Risk(int level) =>
            level == 0 ? "Hırsıza açık" : "Hırsızlık %" + Mathf.RoundToInt((float)(1.0 - Core.Security.SecurityFactor(level)) * 100f) + " daha az";

        private static void Step(RectTransform row, WatchTier tier, bool open, string need)
        {
            var color = Theme.TierColor(tier);
            var bg = UIKit.MakePanel(row, open ? Theme.WithAlpha(color, 0.24f) : Theme.Shade, 18f, "Tier");
            UIKit.MakeOutline(bg.transform, open ? color : Theme.ShadeBorder, 18f);
            UIKit.SetLayout(bg.gameObject, minHeight: 88f, preferredHeight: 88f, preferredWidth: 0f, flexibleWidth: 1f);
            var v = UIKit.VStack(bg.gameObject, 0f, 4, TextAnchor.MiddleCenter);
            v.childControlWidth = true;
            UIKit.FitTextHeight(UIKit.MakeBold(bg.transform, Catalog.TierName(tier), 25, open ? Theme.Text : Theme.TextDim, TextAnchor.MiddleCenter), 27);
            UIKit.FitTextHeight(UIKit.MakeLabel(bg.transform, open ? "gelir" : need, 21, open ? Theme.PositiveText : Theme.Warning, TextAnchor.MiddleCenter), 23);
        }
    }

    /// <summary>Sahnelerde dükkânın gerçek saatleri görünsün: vitrindekiler, en pahalıdan başlayarak.</summary>
    internal static class StoreWatches
    {
        public static List<WatchModel> Of(ShopGame g)
        {
            var list = new List<WatchModel>();
            foreach (var w in g.State.inventory) if (w.Model != null && !list.Contains(w.Model)) list.Add(w.Model);
            list.Sort((a, b) => b.BasePrice.CompareTo(a.BasePrice));
            return list;
        }
    }
}
