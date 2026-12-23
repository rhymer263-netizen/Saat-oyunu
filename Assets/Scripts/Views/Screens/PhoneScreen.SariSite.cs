using System.Collections.Generic;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    // Telefon: Sarı Site — sekmeler ve Mülklerim (dükkân, atölye, fabrika ve vasıta kartları; şubenin sayfası: ekip, ev sahibi, defter). Diğer sekmeler: .Estate.cs, .Staff.cs, .Cars.cs; ortak parçalar: .Ads.cs.
    public sealed partial class PhoneScreen
    {
        private enum SiteTab { Shops = 0, Listings = 1, Staff = 2, Cars = 3 }

        /// <summary>Mülklerim'de gösterilen çeşit.</summary>
        private enum MineKind { All, Shops, Sites, Cars }

        private SiteTab _siteTab;
        private MineKind _mine;

        private static readonly Color SiteYellow = Theme.Hex(0xFFD43B);
        private static readonly Color SiteInk = Theme.Hex(0x2A2200);
        private static readonly Color TellerBack = Theme.Hex(0x4A5B78);
        private static readonly Color CleanerBack = Theme.Hex(0x7FB7C4);
        private static readonly Color HikeBack = Theme.Hex(0xB06A1E);
        private const float TabsHeight = 150f;
        private const float ShopPhotoKeep = 0.38f; // dükkân fotoğrafı kırpılırken tabela ve vitrin çerçevede kalsın

        /// <summary>Dikkat isteyen durumlar: zam isteği, tahliye ihtarı, tezgâhtarsız şube.</summary>
        private int SariSiteBadge
        {
            get
            {
                var g = Game;
                int n = 0;
                for (int i = 0; i < g.State.shops.Count; i++)
                {
                    var shop = g.State.shops[i];
                    if (shop.hikeRent > 0) n++;
                    if (shop.evictionDay > 0) n++;
                    if (i != g.State.activeShop && g.TellerOf(shop) == null) n++;
                }
                return n;
            }
        }

        private string SariSiteAlert()
        {
            var g = Game;
            for (int i = 0; i < g.State.shops.Count; i++)
            {
                var shop = g.State.shops[i];
                if (shop.evictionDay > 0)
                    return "TAHLİYE: " + shop.District.Name + " dükkânını " + (shop.evictionDay - g.State.day) +
                           " gün içinde boşaltman gerekiyor! Satın alırsan kalırsın.";
                if (shop.hikeRent > 0)
                    return shop.landlord + " " + shop.District.Name + " için zam istiyor: haftalık " + Money.Format(shop.hikeRent) + ".";
            }
            for (int i = 0; i < g.State.shops.Count; i++)
                if (i != g.State.activeShop && g.TellerOf(g.State.shops[i]) == null)
                    return g.State.shops[i].District.Name + " şuben kapalı: tezgâhtar yok! İlanlara bak.";
            return "Yeni ilanlar var.";
        }

        private void BuildSariSite(ScreenHost host, RectTransform area)
        {
            if (_openAd != null)
            {
                if (BuildAdPage(host, area)) return;
                CloseAd(); // ilan kalkmış, dükkân kapanmış ya da eleman gitmiş: listeye dön
                _restoreList = true;
            }
            var tabs = UIKit.MakeImage(area, null, SiteYellow, "Tabs");
            UIKit.DockTop(tabs.rectTransform, TabsHeight);
            var h = UIKit.HStack(tabs.gameObject, 10f, 0, TextAnchor.MiddleCenter, true);
            h.padding = new RectOffset(16, 16, 4, 14);
            h.childForceExpandHeight = true;
            SiteTabButton(tabs.rectTransform, SiteTab.Shops, "Mülklerim", "home");
            SiteTabButton(tabs.rectTransform, SiteTab.Listings, "Emlak", "key");
            SiteTabButton(tabs.rectTransform, SiteTab.Staff, "Eleman", "people");
            SiteTabButton(tabs.rectTransform, SiteTab.Cars, "Vasıta", "car");

            var listArea = UIKit.MakeRect("ListArea", area);
            UIKit.Stretch(listArea, 0f, 0f, TabsHeight, 0f);
            var list = host.MakeScrollIn(listArea, 22f, 40f, 22f, AdSide);
            switch (_siteTab)
            {
                case SiteTab.Shops: BuildMine(host, list); break;
                case SiteTab.Listings: BuildListings(host, list); break;
                case SiteTab.Cars: BuildCars(host, list); break;
                default: BuildStaff(host, list); break;
            }
        }

        /// <summary>Dokunulan ilanın sayfası. İlan artık yoksa false döner.</summary>
        private bool BuildAdPage(ScreenHost host, RectTransform area)
        {
            var g = Game;
            switch (_siteTab)
            {
                case SiteTab.Shops:
                    int mine = SiteOfAd(_openAd);
                    if (mine >= 0)
                    {
                        if (!g.SiteOpen((CraftSite)mine)) return false;
                        BuildSitePage(host, area, mine);
                        return true;
                    }
                    var myCar = Cars.Get(_openAd);
                    if (myCar != null)
                    {
                        if (!g.OwnsCar(_openAd)) return false; // satıldı
                        BuildCarListing(host, area, myCar);
                        return true;
                    }
                    int index = g.State.shops.FindIndex(s => s.districtId == _openAd);
                    if (index < 0) return false;
                    BuildShopPage(host, area, index);
                    return true;
                case SiteTab.Listings:
                    int site = SiteOfAd(_openAd);
                    if (site >= 0)
                    {
                        if (g.SiteOpen((CraftSite)site)) return false;
                        BuildSiteListing(host, area, site);
                        return true;
                    }
                    var listing = g.ShopListings.Find(l => l.District.Id == _openAd);
                    if (listing == null) return false;
                    BuildListingPage(host, area, listing);
                    return true;
                case SiteTab.Staff:
                    var e = FindStaff(_openAd);
                    if (e == null) return false;
                    BuildStaffPage(host, area, e);
                    return true;
                default:
                    var car = Cars.Get(_openAd);
                    if (car == null) return false;
                    BuildCarListing(host, area, car);
                    return true;
            }
        }

        private void SiteTabButton(RectTransform parent, SiteTab tab, string label, string icon)
        {
            bool on = _siteTab == tab;
            var ink = on ? SiteYellow : SiteInk;
            var b = UIKit.MakePanel(parent, on ? SiteInk : new Color(0f, 0f, 0f, 0f), 22f, "Tab");
            UIKit.VStack(b.gameObject, 4f, 0, TextAnchor.MiddleCenter);
            UIKit.EqualWidth(b);
            UIKit.MakeIcon(b.transform, icon, 50f, ink);
            UIKit.MakeBold(b.transform, label, 25, ink, TextAnchor.MiddleCenter);
            UIKit.AddButton(b, () => GoToSiteTab(tab));
        }

        private static RectTransform YellowCard(RectTransform list)
        {
            var card = UIKit.MakeCard(list, SiteYellow, 26, 8f, false);
            return card;
        }

        // ------------------------------------------------------------------
        //  Mülklerim: liste

        private void BuildMine(ScreenHost host, RectTransform list)
        {
            var g = Game;
            var head = UIKit.MakePanel(list, SiteYellow, 26f, "Summary");
            var h = UIKit.HStack(head.gameObject, 0f, 0, TextAnchor.MiddleCenter, true);
            h.padding = new RectOffset(8, 8, 16, 16);
            Sum(head.transform, g.State.shops.Count.ToString(), "dükkân");
            if (g.State.cars.Count > 0) Sum(head.transform, g.State.cars.Count.ToString(), "vasıta");
            Sum(head.transform, Money.Format(g.RentDueThisWeek), g.DaysToRent == 0 ? "kira, bu akşam" : "kira, pazar günü");
            Sum(head.transform, Money.Format(g.TotalWages), "günlük maaş");

            MineFilters(list);
            if (ShowMine(MineKind.Shops)) MyShopCards(host, list);
            if (ShowMine(MineKind.Sites)) MySites(host, list);
            if (ShowMine(MineKind.Cars)) MyCars(host, list);
            if (g.State.cars.Count == 0) AdNote(list, "Aldığın araba, yat ve helikopter de burada durur.");
        }

        private void MyShopCards(ScreenHost host, RectTransform list)
        {
            var g = Game;
            float width = AdCardWidth(host);
            foreach (var shop in g.State.shops)
            {
                bool active = shop == g.ActiveShop;
                var teller = g.TellerOf(shop);
                var cleaner = g.CleanerOf(shop);
                RectTransform photo;
                var body = AdCard(host, list, shop.districtId, width * 0.48f, out photo);
                var img = UIKit.MakeArt(photo, ShopPhoto(shop, g.Phase == DayPhase.Evening), "Photo");
                CoverPhoto(img, ShopPhotoKeep);
                SignName(img.rectTransform, shop, width);
                if (active) AdTag(photo, "BUGÜN BURADASIN", Theme.GoldLight, SiteInk, "check");
                else if (teller != null) AdTag(photo, "AÇIK", AdGreen, Color.white, "check");
                else AdTag(photo, "KAPALI", AdRed, Color.white, "x");

                float x = 18f;
                foreach (var e in new[] { teller, cleaner })
                {
                    if (e == null) continue;
                    var face = RoundFace(photo, StaffLook(e), 92f, e.IsTeller ? TellerBack : CleanerBack);
                    UIKit.Set(face, Vector2.zero, Vector2.zero, new Vector2(x, 16f), new Vector2(92f, 92f));
                    x += 102f;
                }

                AdTitle(body, ShopNames.Label(shop), shop.owned ? "Tapusu sende, kira yok" : "Haftalık kira " + Money.Format(shop.weeklyRent),
                    shop.owned ? Theme.PositiveText : Theme.TextMuted);
                if (!active && teller != null)
                {
                    if (DiaryFresh(shop))
                        AdPair(body, shop.branchDay == g.State.day ? "Bugün" : "Dün", shop.branchSold + " satış, " + shop.branchBought + " alış", Theme.Text,
                            "Kâr", Money.FormatSigned(shop.branchProfit), shop.branchProfit >= 0 ? Theme.PositiveText : Theme.NegativeText);
                    else
                        AdPair(body, "Vitrini", g.StockOf(shop).Count + "/" + g.CapacityOf(shop) + " saat", Theme.Text,
                            "Günlük kârı", Money.Format(g.ExpectedBranchProfit(shop)), Theme.PositiveText);
                }
                if (shop.evictionDay > 0)
                    AdStrip(body, "TAHLİYE: " + DaysLeft(shop) + " gün içinde çıkman gerekiyor!", AdRed, "warning");
                if (shop.hikeRent > 0)
                    AdStrip(body, shop.landlord + " zam istiyor: haftalık " + Money.Format(shop.hikeRent) + ". Cevap vermek için dokun.", HikeBack, "key");
                if (!active && teller == null)
                    AdStrip(body, shop.owned ? "Tezgâhtar yok! Vitrindeki saatler satılmıyor." : "Tezgâhtar yok! Kira işliyor ama satış yok.", AdRed, "warning");
            }
        }

        /// <summary>Listeyi süzen düğmeler; tek çeşit mülkün varsa görünmez.</summary>
        private void MineFilters(RectTransform list)
        {
            var g = Game;
            bool sites = g.AnySiteOpen, cars = g.State.cars.Count > 0;
            if ((_mine == MineKind.Sites && !sites) || (_mine == MineKind.Cars && !cars)) _mine = MineKind.All;
            if (!sites && !cars) return;
            var row = UIKit.MakeRow(list, 12f, true);
            MineFilter(row, MineKind.All, "Hepsi");
            MineFilter(row, MineKind.Shops, "Dükkân");
            if (sites) MineFilter(row, MineKind.Sites, "Üretim");
            if (cars) MineFilter(row, MineKind.Cars, "Vasıta");
        }

        private void MineFilter(RectTransform row, MineKind kind, string label)
        {
            bool on = _mine == kind;
            var b = UIKit.MakePanel(row, on ? SiteYellow : AdInner, 30f, "Filter");
            UIKit.SetLayout(b.gameObject, flexibleWidth: 1f, minHeight: 72f, preferredHeight: 72f);
            UIKit.EqualWidth(b);
            var t = UIKit.MakeBold(b.transform, label, 27, on ? SiteInk : Theme.Text, TextAnchor.MiddleCenter);
            UIKit.Stretch(t.rectTransform);
            UIKit.AddButton(b, () =>
            {
                _mine = kind;
                Ui.RefreshNow();
            });
        }

        private bool ShowMine(MineKind kind) => _mine == MineKind.All || _mine == kind;

        private static void Sum(Transform row, string value, string caption)
        {
            var col = UIKit.MakeColumn(row, 0f);
            UIKit.EqualWidth(col);
            UIKit.MakeBold(col, value, 32, SiteInk, TextAnchor.MiddleCenter);
            UIKit.MakeLabel(col, caption, 23, SiteInk, TextAnchor.MiddleCenter);
        }

        private bool DiaryFresh(ShopState shop) => shop.branchDay > 0 && shop.branchDay >= Game.State.day - 1;

        private int DaysLeft(ShopState shop) => Mathf.Max(0, shop.evictionDay - Game.State.day);

        // ------------------------------------------------------------------
        //  Dükkânın fotoğrafı

        /// <summary>Dükkânının bugünkü hâli: açıksa ışıklı vitrin (akşam ya da gündüz), tezgâhtarsız şubede kepenk inik.</summary>
        private string ShopPhoto(ShopState shop, bool evening) =>
            "Site/" + shop.District.Id + (!Game.BranchOpen(shop) ? "_closed" : evening ? "_evening" : "_open");

        /// <summary>Fotoğraftaki boş tabelaya dükkânın adını yazar. width: 4:3 fotoğrafın genişliği.</summary>
        private static void SignName(RectTransform photo, ShopState shop, float width)
        {
            // Ölçüler 1600x1200 çizimden (Tools/CarStudio/dukkan.py): zemin 905, cephe yüksekliği semte göre
            float front;
            uint ink;
            switch (shop.District.Id)
            {
                case "carsi": front = 520f; ink = 0xFFE9A8; break;
                case "kadikoy": front = 505f; ink = 0xFFF1DC; break;
                case "bagdat": front = 515f; ink = 0xFFF8E6; break;
                case "nisantasi": front = 515f; ink = 0xF5D88A; break;
                default: front = 500f; ink = 0xF2C84B; break;
            }
            float middle = 1f - (905f - front + 72f) / 1200f;
            string name = UIKit.UpperTr(ShopNames.Title(shop));
            float k = width / 1600f;
            var label = UIKit.MakeBold(photo, name, Mathf.Max(8, Mathf.FloorToInt(k * Mathf.Min(54f, 860f / (name.Length * 0.76f)))),
                Theme.Hex(ink), TextAnchor.MiddleCenter);
            label.rectTransform.anchorMin = new Vector2(370f / 1600f, middle - 37f / 1200f);
            label.rectTransform.anchorMax = new Vector2(1240f / 1600f, middle + 37f / 1200f);
            label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
        }

        // ------------------------------------------------------------------
        //  Mülklerim: şubenin sayfası

        private void BuildShopPage(ScreenHost host, RectTransform area, int index)
        {
            var g = Game;
            var shop = g.State.shops[index];
            bool active = shop == g.ActiveShop, open = g.BranchOpen(shop);
            var teller = g.TellerOf(shop);

            var list = AdPage(host, area, "Mülklerim", shop.District.Name);
            float width = PhotoWidth(host);
            var photo = PhotoFrame(list, width * 0.75f);
            PhotoStrip.Create(photo, host.Scroll, width, open ? 2 : 1, _adPhoto, i => ShopPhoto(shop, i == 1),
                i => !open ? "Kepenk inik" : i == 0 ? "Gündüz" : "Akşam", i => _adPhoto = i, (i, rt) => SignName(rt, shop, width));
            if (active) AdTag(photo, "BUGÜN BURADASIN", Theme.GoldLight, SiteInk, "check");
            else if (open) AdTag(photo, "AÇIK", AdGreen, Color.white, "check");
            else AdTag(photo, "KAPALI", AdRed, Color.white, "x");

            var body = AdBody(list);
            var title = Card(body, 26, 8f);
            UIKit.MakeBold(title, ShopNames.Label(shop), 40, Theme.Text).horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.MakeLabel(title, shop.District.Description, 25, Theme.TextMuted).horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.MakeSpacer(title, 6f);
            var stats = AdStats(title);
            AdStat(stats, "watch", g.StockOf(shop).Count + " / " + g.CapacityOf(shop), active ? "saat tezgâhta" : "saat vitrinde");
            if (!active && teller != null)
                AdStat(stats, "coin", Money.Format(g.ExpectedBranchProfit(shop)), "ortalama günlük kâr");
            else
                AdStat(stats, "coin", Money.Format(g.StockValueOf(shop)), "saatlerin değeri");
            AdStat(stats, "sparkle", Property.DirtName(shop.dirt), "%" + shop.dirt + " kir",
                shop.dirt >= Property.DirtyLevel ? Theme.NegativeText : (Color?)null);
            if (!active && teller != null)
            {
                UIKit.MakeInfoRow(title, "Vitrindeki saatlerin değeri", Money.Format(g.StockValueOf(shop)), null, 25);
                UIKit.MakeInfoRow(title, "Sana sormadan alabileceği en pahalı saat", Money.Format(g.TellerLimit(shop, teller)), null, 25);
            }

            // Ekip
            var team = Card(body, 26, 16f);
            if (!active && teller == null)
                AdStrip(team, shop.owned
                    ? "Şube kapalı! Tezgâhtar tutmazsan vitrindeki saatler satılmaz, para kazandırmaz."
                    : "Şube kapalı ama kirası işliyor! Tezgâhtar tut ya da kullanmıyorsan dükkânı kapat.", AdRed, "warning");
            TeamRow(team, teller, "Tezgâhtar yok", active ? "Bugün sen buradasın." : "Dükkân kapalı kalır.");
            UIKit.MakeDivider(team, new Color(1f, 1f, 1f, 0.08f), 2f);
            TeamRow(team, g.CleanerOf(shop), "Temizlikçi yok", "Kendin temizlersin.");

            // Ev sahibi
            var rent = Card(body, 26, 16f);
            if (shop.owned)
                UIKit.MakeInfoRow(rent, "Tapu", "Sende, kira yok", Theme.PositiveText, 28);
            else
            {
                LandlordRow(rent, shop.landlord, "Ev sahibin. Kira haftada " + Money.Format(shop.weeklyRent) + ", pazar akşamı ödenir.");
                UIKit.MakeInfoRow(rent, "Depozito (çıkınca geri alırsın)", Money.Format(shop.deposit), null, 25);
            }
            if (shop.evictionDay > 0)
                AdStrip(rent, "TAHLİYE İHTARI: " + DaysLeft(shop) + " gün içinde çıkman gerekiyor. Satın alırsan kalırsın!", AdRed, "key");
            if (shop.hikeRent > 0)
            {
                var say = UIKit.MakePanel(rent, Theme.Cream, 22f, "Speech");
                UIKit.VStack(say.gameObject, 6f).padding = new RectOffset(24, 24, 18, 18);
                UIKit.MakeLabel(say.transform, "Kira artık haftalık " + Money.Format(shop.hikeRent) + ". Kabul etmezsen düşünürüm...", 28, Theme.Ink)
                    .horizontalOverflow = HorizontalWrapMode.Wrap;
                UIKit.MakeLabel(say.transform, "Pazara kadar cevap vermezsen kabul sayılır.", 23, Theme.InkMuted).horizontalOverflow = HorizontalWrapMode.Wrap;
                var hr = UIKit.MakeRow(rent, 14f, true);
                UIKit.EqualWidth(UIKit.MakeButton(hr, "Kabul", ButtonStyle.Green, Act(() => g.AcceptHike(index)), "check", 88f, 30));
                UIKit.EqualWidth(UIKit.MakeButton(hr, "Reddet", ButtonStyle.Red, Act(() => g.RejectHike(index)), "x", 88f, 30));
            }

            if (!active && teller != null && DiaryFresh(shop)) BranchDiary(Card(body, 26, 10f), shop);

            bool canLeave = !active && g.State.shops.Count > 1;
            if (shop.owned && active) return; // yapılacak iş yok
            var br = UIKit.MakeRow(Card(body, 26, 10f), 14f, true);
            if (!shop.owned)
            {
                long price = Property.BuyOutPrice(g.State.seed, g.State.day, shop);
                var buy = UIKit.MakeButton(br, "Satın al", ButtonStyle.Gold, Act(() => g.BuyOutShop(index)), "key", 100f, 28, Money.Format(price));
                UIKit.EqualWidth(buy);
                UIKit.SetInteractable(buy, g.State.money >= price);
            }
            if (!active)
                UIKit.EqualWidth(UIKit.MakeButton(br, "Kurye", ButtonStyle.Blue, () => CourierModal.Open(Ui, index), "truck", 100f, 28, "saat getir / gönder"));
            if (canLeave)
                UIKit.EqualWidth(UIKit.MakeButton(br, shop.owned ? "Sat" : "Kapat", ButtonStyle.Red, () => AskCloseShop(shop), "x", 100f, 28,
                    "+" + Money.Format(g.CloseRefund(shop)) + " geri"));
        }

        /// <summary>Şubedeki bir çalışan: yüzü, adı, maaşı ve "Değiştir". Kimse yoksa "Eleman bul" düğmesi iş ilanlarını açar.</summary>
        private void TeamRow(RectTransform card, Employee e, string none, string noneText)
        {
            var row = UIKit.MakeRow(card, 20f);
            if (e != null) RoundFace(row, StaffLook(e), 112f, e.IsTeller ? TellerBack : CleanerBack);
            else
            {
                var hole = UIKit.MakeCircle(row, AdInner, "NoFace");
                UIKit.FixedSize(hole.gameObject, 112f, 112f);
                UIKit.Place(UIKit.MakeIcon(hole.transform, "people", 56f, Theme.TextMuted).rectTransform, 56f, 56f);
            }
            var col = UIKit.MakeColumn(row, 4f);
            UIKit.MakeBold(col, e != null ? e.name : none, 31, Theme.Text);
            if (e != null && e.IsTeller) UIKit.MakeStars(col, e.stars, Property.MaxStars, 28f);
            UIKit.MakeLabel(col, e != null ? Property.RoleName(e.Role) + ", " + Money.Format(Game.WageOf(e)) + "/gün" : noneText, 24, Theme.TextMuted)
                .horizontalOverflow = HorizontalWrapMode.Wrap;
            var b = UIKit.MakeButton(row, e != null ? "Değiştir" : "Eleman bul", e != null ? ButtonStyle.Dark : ButtonStyle.Green,
                () => GoToSiteTab(SiteTab.Staff), null, 80f, 27);
            UIKit.SetLayout(b.gameObject, minWidth: 210f, preferredWidth: 210f, flexibleWidth: 0f);
        }

        /// <summary>Şubenin defteri: tezgâhtarın gün içinde yaptıkları (sattı, aldı, onardı, hata).</summary>
        private void BranchDiary(RectTransform card, ShopState shop)
        {
            var g = Game;
            bool today = shop.branchDay == g.State.day;
            string head = (today ? "Bugün " : "Dün ") + shop.branchCustomers + " müşteri · " + shop.branchSold + " satış · " +
                          shop.branchBought + " alış · " + shop.branchRepaired + " tamir";
            UIKit.MakeInfoRow(card, head, Money.FormatSigned(shop.branchProfit) + " kâr",
                shop.branchProfit >= 0 ? Theme.PositiveText : Theme.NegativeText, 24);
            if (shop.branchCash != shop.branchProfit)
                UIKit.MakeInfoRow(card, "Kasaya giren/çıkan (alımlar dahil)", Money.FormatSigned(shop.branchCash), null, 22);
            if (!string.IsNullOrEmpty(shop.branchNote))
                UIKit.MakeWarning(card, shop.branchNote, Theme.Warning, "phone");
            if (shop.branchLog.Count == 0) return;
            var diary = UIKit.MakeCard(card, Theme.Hex(0x221C26), 16, 4f, false);
            UIKit.MakeBold(diary, "Tezgâhtarın defteri", 24, Theme.GoldLight);
            foreach (var line in shop.branchLog)
            {
                UIKit.MakeLabel(diary, "- " + line, 22, Theme.TextSoft);
            }
        }

        private static string ShortName(District d)
        {
            string n = d.Name;
            int sp = n.IndexOf(' ');
            return sp > 0 ? n.Substring(0, sp) : n;
        }
    }
}
