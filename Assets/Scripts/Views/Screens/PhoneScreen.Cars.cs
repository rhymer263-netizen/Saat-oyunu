using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    // Sarı Site'nin Vasıta sekmesi: araç listesi (Mülklerim'deki vasıtaların da) ve resme dokununca açılan ilan sayfası (kaydırmalı fotoğraflar, satın alma).
    public sealed partial class PhoneScreen
    {
        private static readonly string[] CarPhotoNames = { "Önden", "Yandan", "Burnu", "Arkadan", "İçeriden" };
        private static readonly string[] BoatPhotoNames = { "Marinada", "Seyirde", "Yukarıdan", "Kıçtan", "Kaptan köprüsü" };
        private static readonly string[] HeliPhotoNames = { "Önden", "Yandan", "Burnu", "Arkadan", "Kokpit" };

        // ------------------------------------------------------------------
        //  Liste

        private void BuildCars(ScreenHost host, RectTransform list)
        {
            var g = Game;
            var head = YellowCard(list);
            UIKit.MakeBold(head, "vasıta", 40, SiteInk);
            UIKit.MakeLabel(head, "Kapının önündeki araba, marinadaki yat, helipattaki helikopter konuşur: aldığın her vasıta prestij katar, prestij dükkânlarına zengin müşteri çeker. " +
                                  "Fotoğrafları görmek ve satın almak için ilana dokun.", 22, SiteInk).horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.MakeInfoRow(head, "Vasıtaların", g.State.cars.Count + "/" + Cars.All.Count, SiteInk, 24);
            UIKit.MakeInfoRow(head, "Vasıta prestiji", g.CarPrestige.ToString(), SiteInk, 26);
            UIKit.MakeInfoRow(head, "Zengin müşteri şansı", "+%" + (g.CarRichChance * 100).ToString("0.#"), SiteInk, 24);
            if (g.ParkRichChance > 0)
                UIKit.MakeInfoRow(head, "Kapıdaki araba (bu dükkân)", "+%" + (g.ParkRichChance * 100).ToString("0.#"), SiteInk, 24);

            foreach (var car in Cars.All)
            {
                string id = car.Id;
                bool owned = g.OwnsCar(id);
                RectTransform photo;
                var body = AdCard(host, list, id, AdCardWidth(host) * 0.56f, out photo);
                CoverPhoto(UIKit.MakeArt(photo, car.Photo(0), "Photo"));
                AdTag(photo, OwnedTag(car, owned), owned ? Theme.GoldLight : SiteYellow, SiteInk, owned ? "check" : "car");
                PhotoCounter(photo, "1 / " + Cars.PhotoCount);
                AdTitle(body, car.Name, Money.Format(car.Price), Theme.GoldLight, 32);
            }
        }

        private string OwnedTag(CarDef car, bool owned)
        {
            if (!owned) return "SAHİBİNDEN";
            return car.IsBoat ? "MARİNADA" : car.IsHeli ? "HELİPATTA" : Game.ParkedShopOf(car.Id) >= 0 ? "KAPIDA" : "GARAJINDA";
        }

        // ------------------------------------------------------------------
        //  Mülklerim: garajın, marinan, helipatın

        /// <summary>Senin vasıtaların, en gösterişlisi başta: ikişer ikişer; sayı tekse ilki geniş durur.</summary>
        private void MyCars(ScreenHost host, RectTransform list)
        {
            var cars = Game.OwnedCars;
            cars.Sort((a, b) => b.Prestige.CompareTo(a.Prestige));
            float width = AdCardWidth(host);
            int i = 0;
            if (cars.Count % 2 == 1) MyCar(host, list, cars[i++], width * 0.56f, 34);
            for (; i + 1 < cars.Count; i += 2)
            {
                var row = UIKit.MakeRow(list, 18f, true);
                for (int k = 0; k < 2; k++) UIKit.EqualWidth(MyCar(host, row, cars[i + k], width * 0.34f, 27));
            }
        }

        private Component MyCar(ScreenHost host, RectTransform parent, CarDef car, float photoHeight, int size)
        {
            bool small = size < 30;
            RectTransform photo;
            var body = AdCard(host, parent, car.Id, photoHeight, out photo, small ? 18 : 26);
            CoverPhoto(UIKit.MakeArt(photo, car.Photo(0), "Photo"));
            if (small)
            {
                var name = UIKit.MakeBold(body, car.Name, size, Theme.Text);
                UIKit.FitTextHeight(name, size);
                var where = UIKit.MakeLabel(body, WhereIs(car), 23, WhereColor(car));
                UIKit.FitTextHeight(where, 23);
            }
            else AdTitle(body, car.Name, WhereIs(car), WhereColor(car));
            return body.parent;
        }

        /// <summary>Vasıtanın şu an nerede olduğu ya da bugün ne işe yarayacağı.</summary>
        private string WhereIs(CarDef car)
        {
            var g = Game;
            if (car.IsBoat) return g.PartyWait == 0 ? "Marinada, parti verilebilir" : "Marinada";
            if (car.IsHeli) return g.GenevaToday ? "Bugün Cenevre fuarı var" : "Helipatta";
            int at = g.ParkedShopOf(car.Id);
            return at >= 0 ? g.State.shops[at].District.Name + " kapısında" : "Garajda";
        }

        private Color WhereColor(CarDef car)
        {
            var g = Game;
            return (car.IsHeli ? g.GenevaToday : car.IsBoat ? g.PartyWait == 0 : g.ParkedShopOf(car.Id) >= 0) ? Theme.PositiveText : Theme.TextMuted;
        }

        // ------------------------------------------------------------------
        //  İlan sayfası

        private void BuildCarListing(ScreenHost host, RectTransform area, CarDef car)
        {
            var g = Game;
            string id = car.Id;
            bool owned = g.OwnsCar(id);

            var list = _siteTab == SiteTab.Shops
                ? AdPage(host, area, "Mülklerim", WhereIs(car))
                : AdPage(host, area, "Bütün ilanlar", "İlan No " + ListingNo(id));

            float width = PhotoWidth(host);
            var photo = PhotoFrame(list, width * 0.75f);
            var names = car.IsBoat ? BoatPhotoNames : car.IsHeli ? HeliPhotoNames : CarPhotoNames;
            PhotoStrip.Create(photo, host.Scroll, width, Cars.PhotoCount, _adPhoto, i => car.Photo(i), i => names[i], i => _adPhoto = i);

            var body = AdBody(list);

            var title = Card(body, 26, 8f);
            UIKit.MakeBold(title, car.Name, 40, Theme.Text).horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.MakeLabel(title, car.Detail, 26, Theme.TextMuted).horizontalOverflow = HorizontalWrapMode.Wrap;

            var card = Card(body, 26, 12f);
            UIKit.MakeInfoRow(card, "Fiyat", Money.Format(car.Price), Theme.GoldLight, 32);
            UIKit.MakeInfoRow(card, "Prestij", "+" + car.Prestige, null, 28);
            int rep = g.CarReputationOnBuy(car);
            if (!owned && rep > 0)
                UIKit.MakeInfoRow(card, "İlk alışta itibar", "+" + rep, Theme.PositiveText, 28);
            if (car.Kind == VehicleKind.Car)
                UIKit.MakeInfoRow(card, "Kapıya park edince", "zengin müşteri +%" + (Vehicles.ParkRichChance(car) * 100).ToString("0.#"), null, 28);

            if (!owned)
            {
                var buy = UIKit.MakeButton(card, "Satın al", ButtonStyle.Gold, Act(() => g.BuyCar(id)), "car", 116f, 38, Money.Format(car.Price));
                bool can = g.State.money >= car.Price;
                UIKit.SetInteractable(buy, can);
                if (!can)
                    UIKit.MakeLabel(card, "Kasanda " + Money.Format(g.State.money) + " var, " + Money.Format(car.Price - g.State.money) + " daha lazım.",
                        24, Theme.TextMuted, TextAnchor.MiddleCenter).horizontalOverflow = HorizontalWrapMode.Wrap;
                UIKit.MakeLabel(card, "Satarsan parasının %" + (int)(Cars.ResaleRate * 100) + "'ini geri alırsın.", 24, Theme.TextMuted,
                    TextAnchor.MiddleCenter).horizontalOverflow = HorizontalWrapMode.Wrap;
                return;
            }

            var jobs = Card(body, 26, 12f);
            var tag = UIKit.MakeTag(jobs, "SENİN · " + OwnedTag(car, true), Theme.GoldLight, SiteInk, 24, 46f, "check");
            tag.name = "OwnedTag";
            VehicleJobs(jobs, car);
            UIKit.MakeButton(jobs, "Sat", ButtonStyle.Red, () =>
                Modal.Confirm(Ui.OverlayLayer, car.Name + " satılsın mı?",
                    Money.Format(car.ResalePrice) + " alırsın. Prestiji gider; tekrar alırsan itibar gelmez.", "Sat",
                    ButtonStyle.Red, Act(() => g.SellCar(id))), "x", 84f, 26, "+" + Money.Format(car.ResalePrice));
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
    }
}
