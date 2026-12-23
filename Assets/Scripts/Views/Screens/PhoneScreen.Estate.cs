using System;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    // Sarı Site'nin Emlak sekmesi: sahibinden kiralık / satılık dükkânlar ve fotoğraflı ilan sayfası.
    public sealed partial class PhoneScreen
    {
        private static readonly string[] EstatePhotos = { "empty", "inside", "night" };
        private static readonly string[] EstatePhotoNames = { "Dışarıdan", "İçeriden", "Akşam" };

        private void BuildListings(ScreenHost host, RectTransform list)
        {
            var g = Game;
            var listings = g.ShopListings;
            if (listings.Count > 0 || !g.SiteOpen(CraftSite.Atolye) || !g.SiteOpen(CraftSite.Fabrika))
                AdNote(list, "Dükkân fiyatları her pazartesi değişir. Fotoğraflar, kiralamak ve satın almak için ilana dokun.");
            SiteListings(host, list, true); // semtinde dükkânın varsa atölye ve fabrika en üstte
            if (listings.Count == 0)
            {
                UIKit.MakeLabel(Card(list), "Bütün semtlerde dükkânın var. Tebrikler!", 28, Theme.TextSoft);
                return;
            }
            foreach (var l in listings)
            {
                var d = l.District;
                RectTransform photo;
                var body = AdCard(host, list, d.Id, AdCardWidth(host) * 0.48f, out photo);
                CoverPhoto(UIKit.MakeArt(photo, EstatePhoto(d, 0), "Photo"), ShopPhotoKeep);
                AdTag(photo, "SAHİBİNDEN", SiteYellow, SiteInk, "key");
                if (g.State.reputation < d.RequiredReputation)
                    AdTag(photo, d.RequiredReputation + " itibar gerekli", new Color(0f, 0f, 0f, 0.68f), Color.white, "lock", true);
                PhotoCounter(photo, "1 / " + EstatePhotos.Length);
                AdTitle(body, d.Name, l.Title, Theme.TextMuted);
                AdPair(body, "Haftalık kira", Money.Format(l.WeeklyRent), Theme.Text, "Satılık", Money.Format(l.BuyPrice), Theme.GoldLight);
            }
            SiteListings(host, list, false);
        }

        private static string EstatePhoto(District d, int index) => "Site/" + d.Id + "_" + EstatePhotos[index];

        private void BuildListingPage(ScreenHost host, RectTransform area, ShopListing l)
        {
            var g = Game;
            var d = l.District;
            string id = d.Id;
            bool rep = g.State.reputation >= d.RequiredReputation;

            var list = AdPage(host, area, "Bütün ilanlar", "İlan No " + ListingNo(id));
            float width = PhotoWidth(host);
            PhotoStrip.Create(PhotoFrame(list, width * 0.75f), host.Scroll, width, EstatePhotos.Length, _adPhoto,
                i => EstatePhoto(d, i), i => EstatePhotoNames[i], i => _adPhoto = i);

            var body = AdBody(list);
            var title = Card(body, 26, 6f);
            UIKit.MakeBold(title, d.Name, 42, Theme.Text);
            UIKit.MakeLabel(title, l.Title, 28, Theme.TextSoft).horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.MakeLabel(title, d.Description, 25, Theme.TextMuted).horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.MakeSpacer(title, 8f);
            var stats = AdStats(title);
            AdStat(stats, "people", d.BaseCustomers.ToString(), "günlük müşteri");
            AdStat(stats, "watch", Catalog.TierName(TopTier(d)), "en çok sorulan");
            AdStat(stats, "star", d.RequiredReputation.ToString(), "gereken itibar", rep ? Theme.PositiveText : Theme.NegativeText);

            LandlordRow(Card(body, 26, 0f), l.Landlord, "İlan sahibi. Kiralarsan ev sahibin olur.");

            var card = Card(body, 26, 10f);
            UIKit.MakeInfoRow(card, "Haftalık kira", Money.Format(l.WeeklyRent), null, 30);
            UIKit.MakeInfoRow(card, "Depozito (çıkınca geri alırsın)", Money.Format(l.Deposit), null, 27);
            UIKit.MakeInfoRow(card, "Satış fiyatı", Money.Format(l.BuyPrice), Theme.GoldLight, 32);
            var row = UIKit.MakeRow(card, 14f, true);
            var rent = UIKit.MakeButton(row, "Kirala", ButtonStyle.Green, () => TakeShop(() => g.RentShop(id), id), "key", 120f, 36,
                Money.Format(l.Deposit) + " depozito");
            UIKit.EqualWidth(rent);
            UIKit.SetInteractable(rent, rep && g.State.money >= l.Deposit);
            var buy = UIKit.MakeButton(row, "Satın al", ButtonStyle.Gold, () => TakeShop(() => g.BuyShop(id), id), "home", 120f, 36,
                Money.Format(l.BuyPrice));
            UIKit.EqualWidth(buy);
            UIKit.SetInteractable(buy, rep && g.State.money >= l.BuyPrice);

            string why = !rep
                ? "İtibarın " + g.State.reputation + ". Bu dükkân için " + d.RequiredReputation + " itibar gerekiyor."
                : g.State.money < l.Deposit
                    ? "Kasanda " + Money.Format(g.State.money) + " var, depozito için " + Money.Format(l.Deposit - g.State.money) + " daha lazım."
                    : null;
            if (why != null)
                UIKit.MakeBold(card, why, 25, Theme.NegativeText, TextAnchor.MiddleCenter).horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.MakeLabel(card, "Kiralarsan ev sahibi zam isteyebilir ya da seni çıkarabilir. Satın alırsan kimse karışamaz.", 23,
                Theme.TextMuted, TextAnchor.MiddleCenter).horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        /// <summary>Dükkânı tutar; olduysa yeni dükkânının sayfası açılır (tezgâhtar aramaya oradan geçilir).</summary>
        private void TakeShop(Func<ActionResult> take, string districtId)
        {
            var r = take();
            Ui.Report(r);
            if (r.Ok) GoToSiteTab(SiteTab.Shops, districtId);
        }

        /// <summary>Semtte en çok sorulan saat sınıfı.</summary>
        private static WatchTier TopTier(District d)
        {
            int best = 0;
            for (int i = 1; i < d.TierWeights.Length; i++)
                if (d.TierWeights[i] > d.TierWeights[best]) best = i;
            return (WatchTier)best;
        }

        /// <summary>Ev sahibinin yüzü, adı ve altında bir satır.</summary>
        private static void LandlordRow(RectTransform card, string name, string text)
        {
            var row = UIKit.MakeRow(card, 20f);
            RoundFace(row, LandlordLook(name), 116f, Theme.Hex(0x7A6A72));
            var col = UIKit.MakeColumn(row, 2f);
            UIKit.MakeBold(col, name, 32, Theme.Text);
            UIKit.MakeLabel(col, text, 25, Theme.TextMuted).horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        /// <summary>Ev sahibinin görünüşü adından çıkar: aynı kişi hep aynı yüzle görünür.</summary>
        private static Customer LandlordLook(string name)
        {
            int look = 17;
            foreach (char c in name) look = unchecked(look * 31 + c);
            bool female = name.EndsWith("Hanım", StringComparison.Ordinal);
            return new Customer
            {
                Name = name, Female = female, Look = look & 0x7fffff, Tier = WatchTier.OrtaSegment,
                Persona = female ? Persona.Teyze : Persona.Emekli,
            };
        }
    }
}
