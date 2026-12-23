using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    // Sarı Site'de atölye ve fabrika: Emlak'ta satılık ilanı, alınınca Dükkânlarım'da kendi kartı ve sayfası.
    // (Haritadaki tabelaları da çalışır; kurulum aynı kuraldır: ShopGame.OpenSite.)
    public sealed partial class PhoneScreen
    {
        private static readonly string[] SiteAdIds = { "atolye", "fabrika" };
        private static readonly string[] SiteForSale = { "empty", "inside", "night" };
        private static readonly string[] SiteForSaleNames = { "Dışarıdan", "İçeriden", "Akşam" };
        private static readonly string[] SiteAtWork = { "open", "evening", "work" };
        private static readonly string[] SiteAtWorkNames = { "Gündüz", "Akşam", "İçeriden" };

        private static readonly string[] SiteTitles = { "Sahibinden satılık saat atölyesi", "Sahibinden satılık saat fabrikası" };

        private static readonly string[] SiteTexts =
        {
            "Arka sokakta, tezgâhı ve alet panosu içinde. Saatleri sök, parçalarını birleştir, kadrana kendi logonu bas.",
            "Bant hattı ve robot kolu çalışır durumda. Tasarımını ver, geceleri toplu üretsin. Premium ve Lüks saatler de yapılır.",
        };

        /// <summary>İlan kimliği atölye ya da fabrikaysa sırası (0, 1), değilse -1.</summary>
        private static int SiteOfAd(string id) => System.Array.IndexOf(SiteAdIds, id);

        private static string SitePhoto(int site, string photo) => "Site/" + SiteAdIds[site] + "_" + photo;

        private static string SiteIcon(int site) => (CraftSite)site == CraftSite.Atolye ? "wrench" : "gear";

        // ------------------------------------------------------------------
        //  Emlak: satılık

        /// <summary>Satılık atölye ve fabrika. open: semtinde dükkânın olanlar (hemen alınabilir) mı, kilitliler mi?</summary>
        private void SiteListings(ScreenHost host, RectTransform list, bool open)
        {
            var g = Game;
            for (int i = 0; i < SiteAdIds.Length; i++)
            {
                var site = (CraftSite)i;
                if (g.SiteOpen(site) || g.SiteUnlocked(site) != open) continue;
                var d = Districts.Get(Crafting.SiteDistricts[i]);
                RectTransform photo;
                var body = AdCard(host, list, SiteAdIds[i], AdCardWidth(host) * 0.48f, out photo);
                CoverPhoto(UIKit.MakeArt(photo, SitePhoto(i, SiteForSale[0]), "Photo"), ShopPhotoKeep);
                AdTag(photo, "SAHİBİNDEN", SiteYellow, SiteInk, SiteIcon(i));
                if (!open) AdTag(photo, "Önce burada dükkân aç", new Color(0f, 0f, 0f, 0.68f), Color.white, "lock", true);
                PhotoCounter(photo, "1 / " + SiteForSale.Length);
                AdTitle(body, "Saat " + SmallName(site) + " · " + d.Name, SiteTitles[i], Theme.TextMuted);
                AdPair(body, "Üretim", "Günde " + Crafting.Capacity(site, 0) + " saat", Theme.Text, "Satılık", Money.Format(g.SiteOpenCost(site)), Theme.GoldLight);
            }
        }

        private static string SmallName(CraftSite site) => site == CraftSite.Atolye ? "atölyesi" : "fabrikası";

        private void BuildSiteListing(ScreenHost host, RectTransform area, int index)
        {
            var g = Game;
            var site = (CraftSite)index;
            var d = Districts.Get(Crafting.SiteDistricts[index]);
            long cost = g.SiteOpenCost(site);
            bool unlocked = g.SiteUnlocked(site);

            var list = AdPage(host, area, "Bütün ilanlar", "İlan No " + ListingNo(SiteAdIds[index]));
            SitePhotos(host, list, index, SiteForSale, SiteForSaleNames);

            var body = AdBody(list);
            var title = Card(body, 26, 6f);
            UIKit.MakeBold(title, "Saat " + SmallName(site), 42, Theme.Text);
            UIKit.MakeLabel(title, d.Name, 28, Theme.TextSoft);
            UIKit.MakeLabel(title, SiteTexts[index], 25, Theme.TextMuted).horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.MakeSpacer(title, 8f);
            var stats = AdStats(title);
            AdStat(stats, "watch", "Günde " + Crafting.Capacity(site, 0), "saat yapar");
            if (site == CraftSite.Fabrika) AdStat(stats, "gear", "Günde " + Crafting.Capacity(site, Crafting.UpgradesOf(site)[Crafting.UpBant].MaxLevel), "geliştirince");
            AdStat(stats, "tag", "Kendi logon", "kadranda");
            AdStat(stats, "shop", unlocked ? "Var" : "Lazım", "semtte dükkân", unlocked ? Theme.PositiveText : Theme.NegativeText);

            var card = Card(body, 26, 10f);
            UIKit.MakeInfoRow(card, "Satış fiyatı", Money.Format(cost), Theme.GoldLight, 32);
            UIKit.MakeInfoRow(card, "Kira", "Yok, tapusu senin", Theme.PositiveText, 27);
            if (unlocked)
            {
                var buy = UIKit.MakeButton(card, "Satın al", ButtonStyle.Gold, () => TakeSite(index), SiteIcon(index), 120f, 36, Money.Format(cost));
                UIKit.SetInteractable(buy, g.CanOpenSite(site).Ok);
                if (g.State.money < cost)
                    SiteWarning(card, "Kasanda " + Money.Format(g.State.money) + " var, " + Money.Format(cost - g.State.money) + " daha lazım.");
            }
            else
            {
                SiteWarning(card, "Satın almak için önce " + Crafting.SitePlace(site) + " dükkânın olmalı.");
                UIKit.MakeButton(card, d.Name + " dükkânına bak", ButtonStyle.Blue, () => GoToSiteTab(SiteTab.Listings, d.Id), "key", 100f, 32);
            }
        }

        private static void SiteWarning(RectTransform card, string text)
        {
            UIKit.MakeBold(card, text, 25, Theme.NegativeText, TextAnchor.MiddleCenter).horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        private void TakeSite(int index)
        {
            var r = Game.OpenSite((CraftSite)index);
            Ui.Report(r);
            if (r.Ok) GoToSiteTab(SiteTab.Shops, SiteAdIds[index]);
        }

        // ------------------------------------------------------------------
        //  Dükkânlarım: senin atölyen, fabrikan

        private void MySites(ScreenHost host, RectTransform list)
        {
            var g = Game;
            for (int i = 0; i < SiteAdIds.Length; i++)
            {
                var site = (CraftSite)i;
                if (!g.SiteOpen(site)) continue;
                var s = g.Site(site);
                RectTransform photo;
                var body = AdCard(host, list, SiteAdIds[i], AdCardWidth(host) * 0.48f, out photo);
                CoverPhoto(UIKit.MakeArt(photo, SitePhoto(i, g.Phase == DayPhase.Evening ? "evening" : "open"), "Photo"), ShopPhotoKeep);
                SiteTag(photo, s);
                AdTitle(body, Crafting.SiteName(site) + "n", Districts.Get(Crafting.SiteDistricts[i]).Name + ", tapusu sende", Theme.PositiveText);
                AdPair(body, "Hazır", s.output.Count + " saat", s.output.Count > 0 ? Theme.PositiveText : Theme.Text, "Sırada", s.Queued + " saat", Theme.Text);
            }
        }

        private static void SiteTag(RectTransform photo, CraftSiteState s)
        {
            if (s.output.Count > 0) AdTag(photo, "SAATLER HAZIR", Theme.GoldLight, SiteInk, "check");
            else if (s.Queued > 0) AdTag(photo, "ÇALIŞIYOR", AdGreen, Color.white, "check");
            else AdTag(photo, "İŞ BEKLİYOR", AdRed, Color.white, "clock");
        }

        private void BuildSitePage(ScreenHost host, RectTransform area, int index)
        {
            var g = Game;
            var site = (CraftSite)index;
            var s = g.Site(site);
            var d = Districts.Get(Crafting.SiteDistricts[index]);

            var list = AdPage(host, area, "Dükkânlarım", d.Name);
            SiteTag(SitePhotos(host, list, index, SiteAtWork, SiteAtWorkNames), s);

            var body = AdBody(list);
            var title = Card(body, 26, 8f);
            UIKit.MakeBold(title, Crafting.SiteName(site) + "n", 40, Theme.Text);
            UIKit.MakeLabel(title, "Gece çalışır, saatler sabaha hazır olur.", 25, Theme.TextMuted).horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.MakeSpacer(title, 6f);
            var stats = AdStats(title);
            AdStat(stats, "watch", s.output.Count.ToString(), "hazır saat", s.output.Count > 0 ? Theme.PositiveText : (Color?)null);
            AdStat(stats, "clock", s.Queued.ToString(), "sırada");
            AdStat(stats, SiteIcon(index), "Günde " + g.SiteCapacity(site), "üretim");
            UIKit.MakeInfoRow(title, "Bugüne kadar yapılan", s.made + " saat", null, 25);
            UIKit.MakeInfoRow(title, "Tapu", "Sende, kira yok", Theme.PositiveText, 25);

            var card = Card(body, 26, 10f);
            if (s.output.Count == 0 && s.Queued == 0) AdStrip(card, "Boş duruyor! Bir saat tasarla, gece yapılsın.", HikeBack, SiteIcon(index));
            UIKit.MakeButton(card, site == CraftSite.Atolye ? "Atölyeye git" : "Fabrikaya git", ButtonStyle.Gold,
                () => Ui.GoTo(site == CraftSite.Atolye ? GameUI.Place.Workshop : GameUI.Place.Factory), SiteIcon(index), 110f, 36,
                s.output.Count > 0 ? "saatleri al" : "saat tasarla, geliştir");
        }

        private RectTransform SitePhotos(ScreenHost host, RectTransform list, int site, string[] photos, string[] names)
        {
            float width = PhotoWidth(host);
            var frame = PhotoFrame(list, width * 0.75f);
            PhotoStrip.Create(frame, host.Scroll, width, photos.Length, _adPhoto, i => SitePhoto(site, photos[i]), i => names[i], i => _adPhoto = i);
            return frame;
        }
    }
}
