using System.Collections.Generic;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    // Telefon: Sarı Site — sahibinden dükkân ilanları, dükkânlarım (kira, ev sahibi), eleman ilanları ve vasıta (araba).
    public sealed partial class PhoneScreen
    {
        private enum SiteTab { Shops = 0, Listings = 1, Staff = 2, Cars = 3 }

        private SiteTab _siteTab;

        private static readonly Color SiteYellow = Theme.Hex(0xFFD43B);
        private static readonly Color SiteInk = Theme.Hex(0x2A2200);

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
            var tabs = UIKit.MakeRect("Tabs", area);
            UIKit.DockTop(tabs, 110f);
            var h = UIKit.HStack(tabs.gameObject, 12f, 0, TextAnchor.MiddleCenter, true);
            h.padding = new RectOffset(22, 22, 18, 6);
            h.childControlHeight = false;
            SiteTabButton(tabs, SiteTab.Shops, "Dükkânlarım", "shop");
            SiteTabButton(tabs, SiteTab.Listings, "Emlak", "key");
            SiteTabButton(tabs, SiteTab.Staff, "Eleman", "people");
            SiteTabButton(tabs, SiteTab.Cars, "Vasıta", "car");

            var listArea = UIKit.MakeRect("ListArea", area);
            UIKit.Stretch(listArea, 0f, 0f, 110f, 0f);
            var list = host.MakeScrollIn(listArea, 18f, 40f, 20f, 24);
            switch (_siteTab)
            {
                case SiteTab.Shops: BuildMyShops(list); break;
                case SiteTab.Listings: BuildListings(list); break;
                case SiteTab.Cars: BuildCars(list); break;
                default: BuildStaff(list); break;
            }
        }

        private void SiteTabButton(RectTransform parent, SiteTab tab, string label, string icon)
        {
            var b = UIKit.MakeButton(parent, label, _siteTab == tab ? ButtonStyle.Gold : ButtonStyle.Dark, () =>
            {
                _siteTab = tab;
                Ui.RefreshNow();
            }, icon, 80f, 26);
            UIKit.EqualWidth(b);
        }

        private static RectTransform YellowCard(RectTransform list)
        {
            var card = UIKit.MakeCard(list, SiteYellow, 26, 8f, false);
            return card;
        }

        // ------------------------------------------------------------------
        //  Dükkânlarım

        private void BuildMyShops(RectTransform list)
        {
            var g = Game;
            var head = YellowCard(list);
            UIKit.MakeBold(head, "sarı site", 46, SiteInk);
            UIKit.MakeLabel(head, "Kira her PAZAR akşamı ödenir (" + (g.DaysToRent == 0 ? "bu akşam" : g.DaysToRent + " gün sonra") +
                                  "). Bu hafta ödenecek: " + Money.Format(g.RentDueThisWeek), 24, SiteInk);
            UIKit.MakeLabel(head, "Günlük maaşlar: " + Money.Format(g.TotalWages), 24, SiteInk);

            for (int i = 0; i < g.State.shops.Count; i++)
            {
                int index = i;
                var shop = g.State.shops[i];
                bool active = i == g.State.activeShop;
                var card = Card(list, 26, 10f);
                var row = UIKit.MakeRow(card, 14f);
                UIKit.MakeIcon(row, "shop", 60f, active ? Theme.GoldLight : Theme.TextSoft);
                var col = UIKit.MakeColumn(row, 0f, 1f);
                UIKit.MakeBold(col, ShopNames.Label(shop) + (active ? "  (bugün buradasın)" : ""), 32, Theme.Text);
                UIKit.MakeLabel(col, shop.owned ? "Tapusu sende: kira yok" : "Ev sahibi: " + shop.landlord, 24,
                    shop.owned ? Theme.PositiveText : Theme.TextMuted);
                var rename = UIKit.MakeButton(row, "AD", ButtonStyle.Dark, () => FurnitureStoreScreen.AskShopName(Ui, index), "tag", 72f, 24);
                UIKit.SetLayout(rename.gameObject, 140f, 72f, 0f, -1f);

                if (!shop.owned)
                {
                    UIKit.MakeInfoRow(card, "Haftalık kira", Money.Format(shop.weeklyRent), Theme.NegativeText, 26);
                    UIKit.MakeInfoRow(card, "Depozito (geri alınır)", Money.Format(shop.deposit), null, 24);
                }
                UIKit.MakeInfoRow(card, "Temizlik", Property.DirtName(shop.dirt) + " (%" + shop.dirt + ")",
                    shop.dirt >= Property.DirtyLevel ? Theme.NegativeText : (Color?)null, 24);

                var teller = g.TellerOf(shop);
                var cleaner = g.CleanerOf(shop);
                UIKit.MakeInfoRow(card, "Tezgâhtar", teller != null ? teller.name + " " + Property.StarText(teller.stars) : "YOK",
                    teller == null && !active ? Theme.NegativeText : (Color?)null, 24);
                UIKit.MakeInfoRow(card, "Temizlikçi", cleaner != null ? cleaner.name : "yok (kendin temizle)", null, 24);
                var stock = g.StockOf(shop);
                UIKit.MakeInfoRow(card, active ? "Tezgâhtaki saatler" : "Şube vitrini",
                    stock.Count + "/" + g.CapacityOf(shop) + " saat · " + Money.Format(g.StockValueOf(shop)), null, 24);
                if (!active)
                {
                    if (teller == null)
                        UIKit.MakeWarning(card, shop.owned
                            ? "Şube kapalı! Tezgâhtar tutmazsan vitrinindeki saatler satılmaz, para kazandırmaz."
                            : "Şube kapalı ama kirası işliyor! Tezgâhtar tut ya da kullanmıyorsan dükkânı kapat.", Theme.NegativeText);
                    else
                    {
                        UIKit.MakeInfoRow(card, "Ortalama günlük kâr (maaş " + Money.Format(g.WageOf(teller)) + ")",
                            Money.Format(g.ExpectedBranchProfit(shop)), Theme.PositiveText, 24);
                        UIKit.MakeInfoRow(card, "Sormadan alabileceği en pahalı saat", Money.Format(g.TellerLimit(shop, teller)), null, 22);
                        if (shop.branchDay > 0 && shop.branchDay >= g.State.day - 1)
                            BranchDiary(card, shop);
                    }
                }

                if (shop.evictionDay > 0)
                    UIKit.MakeWarning(card, "TAHLİYE İHTARI: " + System.Math.Max(0, shop.evictionDay - g.State.day) +
                                            " gün içinde çıkman gerekiyor. Satın alırsan kalırsın!", Theme.NegativeText, "key");
                if (shop.hikeRent > 0)
                {
                    UIKit.MakeWarning(card, shop.landlord + ": \"Kira artık haftalık " + Money.Format(shop.hikeRent) +
                                            ". Kabul etmezsen düşünürüm...\" (Pazara kadar cevap vermezsen kabul sayılır.)",
                        Theme.Warning, "key");
                    var hr = UIKit.MakeRow(card, 12f, true);
                    var ok = UIKit.MakeButton(hr, "Kabul", ButtonStyle.Green, Act(() => g.AcceptHike(index)), "check", 84f, 26);
                    UIKit.EqualWidth(ok);
                    var no = UIKit.MakeButton(hr, "Reddet", ButtonStyle.Red, Act(() => g.RejectHike(index)), "x", 84f, 26);
                    UIKit.EqualWidth(no);
                }

                var br = UIKit.MakeRow(card, 12f, true);
                if (!shop.owned)
                {
                    long price = Property.BuyOutPrice(g.State.seed, g.State.day, shop);
                    var buy = UIKit.MakeButton(br, "Satın al", ButtonStyle.Gold, Act(() => g.BuyOutShop(index)), "key", 92f, 26,
                        Money.Format(price));
                    UIKit.EqualWidth(buy);
                    UIKit.SetInteractable(buy, g.State.money >= price);
                }
                if (!active)
                {
                    var courier = UIKit.MakeButton(br, "Kurye", ButtonStyle.Blue, () => CourierModal.Open(Ui, index), "truck", 92f, 26,
                        "saat getir / gönder");
                    UIKit.EqualWidth(courier);
                }
                if (!active && g.State.shops.Count > 1)
                {
                    var leave = UIKit.MakeButton(br, shop.owned ? "Sat" : "Kapat", ButtonStyle.Red, () => AskCloseShop(shop), "x", 92f, 26,
                        "+" + Money.Format(g.CloseRefund(shop)) + " geri");
                    UIKit.EqualWidth(leave);
                }
            }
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

        // ------------------------------------------------------------------
        //  Emlak ilanları

        private void BuildListings(RectTransform list)
        {
            var g = Game;
            var head = YellowCard(list);
            UIKit.MakeBold(head, "sahibinden dükkân", 40, SiteInk);
            UIKit.MakeLabel(head, "Kiralarsan depozito verirsin, kira her hafta biraz artar; ev sahibi zam isteyebilir ya da seni çıkarabilir. " +
                                  "Satın alırsan kimse karışamaz. Fiyatlar her pazartesi değişir.", 22, SiteInk)
                .horizontalOverflow = HorizontalWrapMode.Wrap;

            var listings = g.ShopListings;
            if (listings.Count == 0)
            {
                var c = Card(list);
                UIKit.MakeLabel(c, "Bütün semtlerde dükkânın var. Tebrikler!", 28, Theme.TextSoft);
                return;
            }
            foreach (var l in listings)
            {
                var d = l.District;
                bool rep = g.State.reputation >= d.RequiredReputation;
                var card = Card(list, 24, 10f);
                UIKit.MakeTag(card, "SAHİBİNDEN", SiteYellow, SiteInk, 22, 40f, "key");
                UIKit.MakeBold(card, l.Title + " – " + d.Name, 30, Theme.Text).horizontalOverflow = HorizontalWrapMode.Wrap;
                UIKit.MakeLabel(card, d.Description, 22, Theme.TextMuted).horizontalOverflow = HorizontalWrapMode.Wrap;
                UIKit.MakeInfoRow(card, "İlan sahibi", l.Landlord, null, 24);
                UIKit.MakeInfoRow(card, "Haftalık kira", Money.Format(l.WeeklyRent), null, 26);
                UIKit.MakeInfoRow(card, "Depozito", Money.Format(l.Deposit), null, 24);
                UIKit.MakeInfoRow(card, "Satış fiyatı", Money.Format(l.BuyPrice), Theme.GoldLight, 26);
                UIKit.MakeInfoRow(card, "Gereken itibar", d.RequiredReputation.ToString(), rep ? Theme.PositiveText : Theme.NegativeText, 24);
                string id = d.Id;
                var r = UIKit.MakeRow(card, 12f, true);
                var rent = UIKit.MakeButton(r, "Kirala", ButtonStyle.Green, Act(() => g.RentShop(id)), "key", 92f, 26, Money.Format(l.Deposit));
                UIKit.EqualWidth(rent);
                UIKit.SetInteractable(rent, rep && g.State.money >= l.Deposit);
                var buy = UIKit.MakeButton(r, "Satın al", ButtonStyle.Gold, Act(() => g.BuyShop(id)), "home", 92f, 26, Money.Format(l.BuyPrice));
                UIKit.EqualWidth(buy);
                UIKit.SetInteractable(buy, rep && g.State.money >= l.BuyPrice);
            }
        }

        // ------------------------------------------------------------------
        //  Eleman

        private void BuildStaff(RectTransform list)
        {
            var g = Game;
            var head = YellowCard(list);
            UIKit.MakeBold(head, "iş ilanları", 40, SiteInk);
            UIKit.MakeLabel(head, "Senin olmadığın dükkânı tezgâhtar işletir (günde 3-4 müşteri). Yıldızı yüksek olan daha iyi pazarlık yapar, " +
                                  "sahteyi tanır ama maaşı yüksektir. Büyük işlerde seni arar. Temizlikçi ucuzdur, dükkânı her akşam temizler.",
                22, SiteInk).horizontalOverflow = HorizontalWrapMode.Wrap;

            if (g.State.employees.Count > 0)
            {
                Section(list, "Elemanlarım");
                foreach (var e in g.State.employees) EmployeeCard(list, e, false);
            }
            Section(list, "Bu haftanın ilanları");
            var cands = g.Candidates;
            if (cands.Count == 0)
            {
                var c = Card(list);
                UIKit.MakeLabel(c, "Bu hafta başka başvuru yok. Pazartesi yeni ilanlar gelir.", 26, Theme.TextSoft);
            }
            foreach (var e in cands) EmployeeCard(list, e, true);
        }

        private void EmployeeCard(RectTransform list, Employee e, bool candidate)
        {
            var g = Game;
            var card = Card(list, 22, 10f);
            var row = UIKit.MakeRow(card, 16f);
            var face = UIKit.MakePanel(row, Theme.Hex(0x3A3445), 22f, "Face");
            UIKit.FixedSize(face.gameObject, 120f, 140f);
            face.gameObject.AddComponent<Mask>().showMaskGraphic = true; // yuvarlak köşeli kırp
            var cust = new Customer { Name = e.name, Female = e.female, Look = e.look, Tier = e.IsTeller ? WatchTier.OrtaSegment : WatchTier.Markasiz };
            var avatar = CustomerAvatar.Create(face.transform, cust, 120f, Expression.Happy);
            var art = (RectTransform)avatar.transform;
            art.anchorMin = art.anchorMax = new Vector2(0.5f, 1f);
            art.pivot = new Vector2(0.5f, 1f);
            art.anchoredPosition = new Vector2(0f, 6f);

            var col = UIKit.MakeColumn(row, 2f, 1f);
            UIKit.MakeBold(col, e.name, 32, Theme.Text);
            UIKit.MakeBold(col, Property.RoleName(e.Role) + (e.IsTeller ? "  " + Property.StarText(e.stars) : ""), 26,
                e.IsTeller ? Theme.GoldLight : Theme.TextSoft);
            string blurb = e.IsTeller ? Property.StarBlurb(e.stars) : "Dükkânı her akşam pırıl pırıl yapar. Müşteriler temiz dükkânı sever.";
            UIKit.MakeLabel(col, blurb, 22, Theme.TextMuted).horizontalOverflow = HorizontalWrapMode.Wrap;
            if (!candidate)
            {
                var shop = g.State.shops.Find(s => s.districtId == e.shop);
                UIKit.MakeInfoRow(card, "Çalıştığı yer", shop != null ? shop.District.Name : "BOŞTA", shop == null ? Theme.Warning : (Color?)null, 24);
                UIKit.MakeInfoRow(card, "Günlük maaş", Money.Format(g.WageOf(e)), Theme.NegativeText, 24);
            }

            // Dükkân seçimi: işe al / gönder
            var buttons = UIKit.MakeRow(card, 10f, true);
            int shown = 0;
            for (int i = 0; i < g.State.shops.Count; i++)
            {
                var shop = g.State.shops[i];
                if (!candidate && e.shop == shop.districtId) continue;
                int index = i;
                int id = e.id;
                string label = (candidate ? "Al: " : "→ ") + ShortName(shop.District);
                var b = UIKit.MakeButton(buttons, label, candidate ? ButtonStyle.Green : ButtonStyle.Blue,
                    Act(() => candidate ? g.Hire(id, index) : g.Transfer(id, index)), null, 84f, 22,
                    Money.Format(g.WageAt(e, shop)) + "/gün");
                UIKit.EqualWidth(b);
                if (++shown % 3 == 0 && i < g.State.shops.Count - 1) buttons = UIKit.MakeRow(card, 10f, true);
            }
            if (!candidate)
            {
                int id = e.id;
                UIKit.MakeButton(card, "İşten çıkar", ButtonStyle.Dark, () =>
                    Modal.Confirm(Ui.OverlayLayer, e.name + " işten çıkarılsın mı?", "Maaşı kesilir; şube tezgâhtarsız kalırsa kapanır.", "Çıkar",
                        ButtonStyle.Red, Act(() => g.Fire(id))), "x", 72f, 24);
            }
        }

        // ------------------------------------------------------------------
        //  Vasıta (araba)

        private void BuildCars(RectTransform list)
        {
            var g = Game;
            var head = YellowCard(list);
            UIKit.MakeBold(head, "vasıta", 40, SiteInk);
            UIKit.MakeLabel(head, "Kapının önündeki araba, marinadaki yat, helipattaki helikopter konuşur: aldığın her vasıta prestij katar, prestij dükkânlarına zengin müşteri çeker. " +
                                  "Bir vasıtayı ilk kez alınca itibar da kazanırsın. Satarsan parasının %" + (int)(Cars.ResaleRate * 100) +
                                  "'ini geri alırsın.", 22, SiteInk).horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.MakeInfoRow(head, "Vasıtaların", g.State.cars.Count + "/" + Cars.All.Count, SiteInk, 24);
            UIKit.MakeInfoRow(head, "Vasıta prestiji", g.CarPrestige.ToString(), SiteInk, 26);
            UIKit.MakeInfoRow(head, "Zengin müşteri şansı", "+%" + (g.CarRichChance * 100).ToString("0.#"), SiteInk, 24);
            if (g.ParkRichChance > 0)
                UIKit.MakeInfoRow(head, "Kapıdaki araba (bu dükkân)", "+%" + (g.ParkRichChance * 100).ToString("0.#"), SiteInk, 24);

            foreach (var car in Cars.All)
            {
                bool owned = g.OwnsCar(car.Id);
                var card = Card(list, 24, 10f);
                UIKit.MakeTag(card, owned ? (car.IsBoat ? "MARİNADA" : car.IsHeli ? "HELİPATTA" : "GARAJINDA") : "SAHİBİNDEN", owned ? Theme.GoldLight : SiteYellow, SiteInk, 22, 40f,
                    owned ? "check" : "car");

                var photo = UIKit.MakePanel(card, Theme.Hex(0xE9E5D8), 18f, "Photo");
                UIKit.SetLayout(photo.gameObject, -1f, 380f, -1f, 380f, 1f, 0f);
                var img = UIKit.MakeArt(photo.transform, "Cars/" + car.Id, "Car");
                img.preserveAspect = true;
                UIKit.Stretch(img.rectTransform, 12f, 12f, 6f, 6f);

                UIKit.MakeBold(card, car.Name, 32, Theme.Text).horizontalOverflow = HorizontalWrapMode.Wrap;
                UIKit.MakeLabel(card, car.Detail, 22, Theme.TextMuted).horizontalOverflow = HorizontalWrapMode.Wrap;
                UIKit.MakeInfoRow(card, "Fiyat", Money.Format(car.Price), Theme.GoldLight, 28);
                UIKit.MakeInfoRow(card, "Prestij", "+" + car.Prestige, null, 24);
                int rep = g.CarReputationOnBuy(car);
                if (!owned && rep > 0)
                    UIKit.MakeInfoRow(card, "İlk alışta itibar", "+" + rep, Theme.PositiveText, 24);

                string id = car.Id;
                if (owned) VehicleJobs(card, car);
                if (owned)
                {
                    UIKit.MakeButton(card, "Sat", ButtonStyle.Red, () =>
                        Modal.Confirm(Ui.OverlayLayer, car.Name + " satılsın mı?",
                            Money.Format(car.ResalePrice) + " alırsın. Prestiji gider; tekrar alırsan itibar gelmez.", "Sat",
                            ButtonStyle.Red, Act(() => g.SellCar(id))), "x", 84f, 26, "+" + Money.Format(car.ResalePrice));
                }
                else
                {
                    var buy = UIKit.MakeButton(card, "Satın al", ButtonStyle.Gold, Act(() => g.BuyCar(id)), "car", 84f, 26,
                        Money.Format(car.Price));
                    UIKit.SetInteractable(buy, g.State.money >= car.Price);
                }
            }
        }

        /// <summary>Sahip olunan vasıtanın işleri: araba kapıya park edilir, yatta parti ve vitrin, helikopterle Cenevre.</summary>
        private void VehicleJobs(RectTransform card, CarDef car)
        {
            var g = Game;
            if (car.Kind == VehicleKind.Car)
            {
                int at = g.ParkedShopOf(car.Id);
                UIKit.MakeInfoRow(card, "Nerede", at >= 0 ? g.State.shops[at].District.Name + " kapısında" : "Garajda",
                    at >= 0 ? Theme.PositiveText : Theme.TextMuted, 24);
                UIKit.MakeButton(card, at >= 0 ? "Yerini değiştir" : "Kapıya park et", ButtonStyle.Blue, () => VehicleModals.OpenPark(Ui, car),
                    "map", 84f, 26, "o dükkâna zengin müşteri +%" + (Vehicles.ParkRichChance(car) * 100).ToString("0.#"));
                return;
            }
            if (car.IsBoat)
            {
                int wait = g.PartyWait;
                UIKit.MakeLabel(card, "Yat partisi: ertesi gün dükkâna +" + Vehicles.PartyExtraCustomers + " müşteri, zengin müşteri +%" +
                                      (int)(Vehicles.PartyRichChance * 100) + " ve bir ünlü gelir; itibar +" + Vehicles.PartyReputation +
                                      ". Haftada bir verilir.", 22, Theme.TextSoft).horizontalOverflow = HorizontalWrapMode.Wrap;
                var party = UIKit.MakeButton(card, g.PartyToday ? "Parti dün akşamdı" : wait > 0 ? wait + " gün sonra parti" : "Parti ver",
                    ButtonStyle.Gold, Act(g.ThrowParty), "music", 84f, 26, Money.Format(Vehicles.PartyCost));
                UIKit.SetInteractable(party, g.CanThrowParty().Ok);

                UIKit.MakeInfoRow(card, "Yattaki vitrin", g.State.yachtStock.Count + "/" + Vehicles.YachtCapacity +
                                                         (g.BodrumSeason ? " · Bodrum sezonu açık" : " · sezon Haziran'da"),
                    g.BodrumSeason ? Theme.PositiveText : Theme.TextMuted, 24);
                UIKit.MakeButton(card, "Yattaki vitrin", ButtonStyle.Blue, () => VehicleModals.OpenYacht(Ui, g.State.yachtStock.Count > 0),
                    "watch", 84f, 26, "turistlere piyasanın üstüne sat");
                foreach (var line in g.State.yachtLog)
                    UIKit.MakeLabel(card, "• " + line, 20, Theme.TextMuted).horizontalOverflow = HorizontalWrapMode.Wrap;
                return;
            }
            if (car.IsHeli)
            {
                UIKit.MakeLabel(card, "Cumartesileri helikopterle Cenevre fuarına uçarsın: lüks ve ultra lüks saatler piyasanın altında.",
                    22, Theme.TextSoft).horizontalOverflow = HorizontalWrapMode.Wrap;
                if (g.AtGeneva)
                    UIKit.MakeButton(card, "Fuar stantları", ButtonStyle.Gold, () => VehicleModals.OpenGeneva(Ui), "tent", 84f, 26,
                        "bugün Cenevre'desin");
                else
                {
                    var fly = UIKit.MakeButton(card, g.GenevaToday ? "Cenevre'ye uç" : "Cenevre: cumartesi", ButtonStyle.Gold, () =>
                    {
                        var r = g.FlyToGeneva();
                        Ui.Report(r);
                        if (r.Ok) VehicleModals.OpenGeneva(Ui);
                    }, "tent", 84f, 26, "yakıt " + Money.Format(Vehicles.GenevaFuel));
                    UIKit.SetInteractable(fly, g.GenevaToday && g.State.money >= Vehicles.GenevaFuel && g.Phase != DayPhase.Evening);
                }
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
