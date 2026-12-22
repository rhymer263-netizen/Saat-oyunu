using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    // Sarı Site'nin Vasıta sekmesi: araç listesi ve resme dokununca açılan ilan sayfası (kaydırmalı fotoğraflar, satın alma).
    public sealed partial class PhoneScreen
    {
        private static readonly string[] CarPhotoNames = { "Önden", "Yandan", "Burnu", "Arkadan", "İçeriden" };
        private static readonly string[] BoatPhotoNames = { "Marinada", "Seyirde", "Yukarıdan", "Kıçtan", "Kaptan köprüsü" };
        private static readonly string[] HeliPhotoNames = { "Önden", "Yandan", "Burnu", "Arkadan", "Kokpit" };

        private string _openCar;       // ilanı açık olan vasıta (null: liste)
        private int _carPhoto;         // ilanda gösterilen fotoğraf (0'dan başlar)
        private float _carsScroll;     // ilandan dönünce listede kalınan yer
        private bool _restoreCars;

        private void OpenCarListing(ScreenHost host, string id)
        {
            _carsScroll = host.Scroll != null ? host.Scroll.content.anchoredPosition.y : 0f;
            _openCar = id;
            _carPhoto = 0;
            Ui.RefreshNow();
        }

        private void BackToCars()
        {
            CloseCarListing();
            _restoreCars = true;
            Ui.RefreshNow();
        }

        private void CloseCarListing()
        {
            _openCar = null;
            _carPhoto = 0;
            _restoreCars = false;
        }

        public override void AfterLayout(ScreenHost host)
        {
            if (!_restoreCars) return;
            _restoreCars = false;
            if (_app != App.SariSite || host.Scroll == null) return;
            var list = host.Scroll.content;
            float max = Mathf.Max(0f, list.rect.height - host.Scroll.viewport.rect.height);
            list.anchoredPosition = new Vector2(0f, Mathf.Clamp(_carsScroll, 0f, max));
        }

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
                // Kartın her yeri ilanı açar.
                var card = UIKit.MakePanel(list, CardDark, Theme.CardRadius, "Listing");
                var v = UIKit.VStack(card.gameObject, 12f, 18, TextAnchor.UpperLeft);
                v.padding = new RectOffset(18, 18, 18, 22);
                UIKit.AddButton(card, () => OpenCarListing(host, id));

                var photo = PhotoFrame(card.transform, ListPhotoHeight(host));
                var img = UIKit.MakeArt(photo, car.Photo(0), "Photo");
                CoverPhoto(img);
                var tag = UIKit.MakeTag(photo, OwnedTag(car, owned), owned ? Theme.GoldLight : SiteYellow, SiteInk, 22, 44f, owned ? "check" : "car");
                UIKit.FitContent(tag.gameObject, true, false);
                UIKit.PlaceTL(tag, 16f, 16f, 0f, 44f);
                PhotoCounter(photo, "1 / " + Cars.PhotoCount);

                var row = UIKit.MakeRow(card.transform, 14f);
                var col = UIKit.MakeColumn(row, 2f, 1f);
                UIKit.MakeBold(col, car.Name, 32, Theme.Text).horizontalOverflow = HorizontalWrapMode.Wrap;
                UIKit.MakeBold(col, Money.Format(car.Price), 32, Theme.GoldLight);
                var go = UIKit.MakeIcon(row, "arrowleft", 38f, Theme.TextMuted);
                go.rectTransform.localScale = new Vector3(-1f, 1f, 1f); // sağa bakan ok
            }
        }

        private static string OwnedTag(CarDef car, bool owned)
        {
            if (!owned) return "SAHİBİNDEN";
            return car.IsBoat ? "MARİNADA" : car.IsHeli ? "HELİPATTA" : "GARAJINDA";
        }

        // ------------------------------------------------------------------
        //  İlan sayfası

        private void BuildCarListing(ScreenHost host, RectTransform area, CarDef car)
        {
            var g = Game;
            string id = car.Id;
            bool owned = g.OwnsCar(id);

            // Sarı başlık: geri dön + ilan numarası
            var bar = UIKit.MakeImage(area, null, SiteYellow, "ListingBar");
            UIKit.DockTop(bar.rectTransform, 92f);
            UIKit.AddButton(bar, BackToCars);
            var arrow = UIKit.MakeIcon(bar.transform, "arrowleft", 40f, SiteInk);
            UIKit.Set(arrow.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(28f, 0f), new Vector2(40f, 40f));
            var back = UIKit.MakeBold(bar.transform, "Bütün ilanlar", 34, SiteInk);
            UIKit.Stretch(back.rectTransform, 84f, 320f, 0f, 0f);
            var no = UIKit.MakeLabel(bar.transform, "İlan No " + ListingNo(car), 24, SiteInk, TextAnchor.MiddleRight);
            UIKit.Stretch(no.rectTransform, 400f, 28f, 0f, 0f);

            var listArea = UIKit.MakeRect("ListArea", area);
            UIKit.Stretch(listArea, 0f, 0f, 92f, 0f);
            var list = host.MakeScrollIn(listArea, 0f, 40f, 18f, 0);

            float width = PhotoWidth(host);
            var photo = PhotoFrame(list, width * 0.75f);
            var names = car.IsBoat ? BoatPhotoNames : car.IsHeli ? HeliPhotoNames : CarPhotoNames;
            PhotoStrip.Create(photo, host.Scroll, width, Cars.PhotoCount, _carPhoto, i => car.Photo(i), i => names[i], i => _carPhoto = i);

            var body = UIKit.MakeColumn(list, 18f, 1f);
            body.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(24, 24, 0, 0);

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

        /// <summary>Her vasıtanın hep aynı kalan ilan numarası.</summary>
        private static string ListingNo(CarDef car)
        {
            int n = 0;
            foreach (char c in car.Id) n = (n * 31 + c) % 9_000_000;
            return (1_000_000 + n).ToString();
        }

        /// <summary>Telefon ekranının iç genişliği (fotoğraf kenardan kenara).</summary>
        private static float PhotoWidth(ScreenHost host)
        {
            float w = host.Root.rect.width;
            if (w < 100f) w = SafeAreaFitter.ReferenceWidth;
            return w - 2f * (SideMargin + Bezel);
        }

        /// <summary>Listedeki fotoğraf: 4:3 resmin alt ve üstü biraz kırpılır, bir ekrana daha çok ilan sığar.</summary>
        private static float ListPhotoHeight(ScreenHost host) => (PhotoWidth(host) - 84f) * 0.58f;

        /// <summary>Taşanı kesen fotoğraf çerçevesi.</summary>
        private static RectTransform PhotoFrame(Transform parent, float height)
        {
            var frame = UIKit.MakeRect("Photo", parent);
            UIKit.SetLayout(frame.gameObject, -1f, height, -1f, height, 1f, 0f);
            frame.gameObject.AddComponent<RectMask2D>();
            return frame;
        }

        /// <summary>4:3 fotoğrafı çerçeveyi dolduracak şekilde ortalar.</summary>
        private static void CoverPhoto(Image img)
        {
            img.raycastTarget = false;
            var fit = img.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = 4f / 3f;
        }

        /// <summary>Fotoğrafın sağ altındaki koyu "1 / 5" etiketi.</summary>
        private static Text PhotoCounter(RectTransform photo, string text)
        {
            var chip = UIKit.MakePanel(photo, new Color(0f, 0f, 0f, 0.62f), 14f, "Count");
            UIKit.Set(chip.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-16f, 16f), new Vector2(110f, 46f));
            var label = UIKit.MakeBold(chip.transform, text, 26, Color.white, TextAnchor.MiddleCenter);
            UIKit.Stretch(label.rectTransform);
            return label;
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
