using System.Collections.Generic;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Harita: İstanbul üstünde semt raptiyeleri ve mekân tabelaları. Bir semte dokununca alttaki sayfada
    /// bilgileri ve "Dükkân aç" / "Bugün burada çalış" seçenekleri görünür. Bir mekâna (toptancı, mobilyacı,
    /// reklam ajansı, güvenlik şirketi) dokununca oraya gidilir.
    /// </summary>
    public sealed class DistrictsScreen : ScreenView
    {
        private const float MapTop = 70f;      // haritanın üst kenarı (çentiğin altından)
        private const float MapWidth = 1080f;
        private const float MapHeight = 1160f;
        private const float SheetHeight = 610f;
        private const float PinWidth = 140f;
        private const float PinHeight = 176f;
        private const float PinTip = 10f;
        private const float PinHeadCenter = 100f; // raptiyenin yuvarlak başının merkezi, ucun bu kadar üstünde      // raptiyenin ucu, resmin altından bu kadar yukarıda

        /// <summary>Raptiyelerin haritadaki uç noktaları (haritanın sol üstünden).</summary>
        private static readonly Dictionary<string, Vector2> Positions = new Dictionary<string, Vector2>
        {
            { "mahalle", new Vector2(106f, 655f) },
            { "carsi", new Vector2(372f, 852f) },
            { "nisantasi", new Vector2(415f, 565f) },
            { "kadikoy", new Vector2(692f, 880f) },
            { "bagdat", new Vector2(846f, 985f) },
        };

        /// <summary>Kapıya park edilen arabanın raptiyeye göre yeri ve (z) genişliği: yazıların üstüne gelmesin, denize düşmesin.</summary>
        private static readonly Dictionary<string, Vector3> CarSpots = new Dictionary<string, Vector3>
        {
            { "mahalle", new Vector3(134f, -10f, 150f) },
            { "carsi", new Vector3(-126f, -10f, 156f) },
            { "nisantasi", new Vector3(-66f, 8f, 122f) },
            { "kadikoy", new Vector3(24f, 118f, 150f) },
            { "bagdat", new Vector3(124f, -10f, 156f) },
        };

        private static readonly Dictionary<string, string> ShortNames = new Dictionary<string, string>
        {
            { "mahalle", "Mahalle" },
            { "carsi", "Kapalıçarşı" },
            { "nisantasi", "Nişantaşı" },
            { "kadikoy", "Kadıköy" },
            { "bagdat", "Bağdat Cd." },
        };

        private static readonly Color IncomeColor = Theme.Hex(0x2E8B4E);

        private const float MarkerWidth = 150f;
        private const float MarkerHeight = 190f;

        /// <summary>Haritadaki mekânlar: tabelanın dibi (haritanın sol üstünden), adı, gidilecek yer.</summary>
        private static readonly (string Id, string Name, Vector2 Point, GameUI.Place Place)[] Venues =
        {
            ("toptanci", "Toptancı", new Vector2(98f, 285f), GameUI.Place.Supplier),
            ("mobilyaci", "Mobilyacı", new Vector2(978f, 310f), GameUI.Place.Furniture),
            ("reklam", "Reklam Ajansı", new Vector2(966f, 590f), GameUI.Place.Ads),
            ("guvenlik", "Güvenlik", new Vector2(100f, 900f), GameUI.Place.Security),
        };

        private static readonly Vector2 FairPoint = new Vector2(646f, 270f);
        private static readonly Vector2 WorkshopPoint = new Vector2(1004f, 850f);  // Bağdat Caddesi'nin üstünde
        private static readonly Vector2 FactoryPoint = new Vector2(246f, 506f);    // Nişantaşı'nın batısında
        private static readonly Vector2 HallPoint = new Vector2(436f, 252f);       // Boğaz'ın kıyısında
        private static readonly Vector2 TowerPoint = new Vector2(765f, 520f);      // karşı yakada meydan
        private static readonly Vector2 FleaPoint = new Vector2(255f, 252f);

        private string _selectedId;
        private string _shownId;

        public DistrictsScreen(GameUI ui) : base(ui)
        {
        }

        public override string StateKey => "semtler";

        public override void OnShow()
        {
            _selectedId = null;
            _shownId = null;
        }

        public override void Build(ScreenHost host)
        {
            var sea = UIKit.MakeImage(host.Root, null, Theme.Sea, "Sea");
            UIKit.Stretch(sea.rectTransform);
            var map = UIKit.MakeArt(host.Root, "Map/istanbul", "Map");
            UIKit.PlaceTop(map.rectTransform, 0f, host.TopInset + MapTop, MapWidth, MapHeight);

            var selected = Selected();
            var districts = Districts.All;
            int fallback = 0;
            var points = new Vector2[districts.Count];
            for (int i = 0; i < districts.Count; i++)
            {
                Vector2 p;
                if (!Positions.TryGetValue(districts[i].Id, out p)) p = new Vector2(540f, 420f + 120f * fallback++);
                points[i] = p;
            }

            // Önce raptiyeler, sonra yazılar (yazılar raptiyelerin altında kalmasın), en son dokunma alanları.
            for (int i = 0; i < districts.Count; i++) Pin(map.rectTransform, districts[i], points[i], districts[i] == selected);
            for (int i = 0; i < districts.Count; i++) PinLabels(map.rectTransform, districts[i], points[i]);
            foreach (var v in Venues) VenueMarker(map.rectTransform, v.Id, v.Name, v.Point, v.Place);
            // Fuar ve bit pazarı sadece kuruldukları günlerde görünür.
            if (Game.FairOpen) VenueMarker(map.rectTransform, "fuar", "Saat Fuarı", FairPoint, GameUI.Place.Fair, true);
            if (Game.FleaOpen) VenueMarker(map.rectTransform, "bitpazari", "Bit Pazarı", FleaPoint, GameUI.Place.Flea, true);
            // Atölye ve fabrika, semtlerinde dükkân açılınca görünür.
            // Toplu sipariş hazırsa yapıldığı yer "Teslim Et!" der.
            var bulk = Game.ActiveBulk;
            bool deliver = bulk != null && Game.BulkReady(bulk) >= bulk.count;
            bool factory = deliver && Game.BulkSite(bulk) == CraftSite.Fabrika;
            if (Game.SiteUnlocked(CraftSite.Atolye))
                VenueMarker(map.rectTransform, "atolye", deliver && !factory ? "Teslim Et!" : "Atölye", WorkshopPoint, GameUI.Place.Workshop, deliver && !factory);
            if (Game.SiteUnlocked(CraftSite.Fabrika))
                VenueMarker(map.rectTransform, "fabrika", factory ? "Teslim Et!" : "Fabrika", FactoryPoint, GameUI.Place.Factory, factory);
            // Mezat salonu hep yerinde durur; pazar günü açılınca öne çıkar.
            VenueMarker(map.rectTransform, "mezat", Game.HallOpen && Game.HallLotsLeft > 0 ? "Mezat Bugün!" : "Mezat Salonu", HallPoint, GameUI.Place.AuctionHall,
                Game.HallOpen && Game.HallLotsLeft > 0);
            if (Game.Tower.Started) TowerMarker(map.rectTransform);
            for (int i = 0; i < districts.Count; i++) PinHit(map.rectTransform, districts[i], points[i]);

            bool animate = selected.Id != _shownId;
            _shownId = selected.Id;
            Sheet(host.Root, selected, animate);
        }

        /// <summary>Seçili semt; seçim yoksa henüz dükkânın olmayan ilk semt (hepsinde varsa bulunduğun semt).</summary>
        private District Selected()
        {
            var g = Game;
            if (_selectedId != null)
            {
                var d = Districts.Get(_selectedId);
                if (d != null) return d;
            }
            foreach (var d in Districts.All)
                if (!g.Owns(d.Id)) return d;
            return g.ActiveDistrict;
        }

        private string PinKind(District d)
        {
            var g = Game;
            int index = g.IndexOfShop(d.Id);
            if (index >= 0) return index == g.State.activeShop ? "active" : "owned";
            return g.State.reputation >= d.RequiredReputation ? "open" : "locked";
        }

        private static string ShortName(District d)
        {
            string name;
            return ShortNames.TryGetValue(d.Id, out name) ? name : d.Name;
        }

        /// <summary>Haritanın sol üstüne göre (y aşağı doğru) yerleştirir.</summary>
        private static void At(RectTransform rt, Vector2 point, Vector2 size, Vector2 pivot)
        {
            UIKit.Set(rt, new Vector2(0f, 1f), pivot, new Vector2(point.x, -point.y), size);
        }

        // ------------------------------------------------------------------
        //  Harita
        // ------------------------------------------------------------------

        private void Pin(RectTransform map, District d, Vector2 p, bool selected)
        {
            string kind = PinKind(d);
            bool active = kind == "active";
            float s = active ? 1.15f : 1f;

            if (active)
            {
                var pulse = UIKit.MakeCircle(map, Theme.WithAlpha(Theme.Gold, 0.28f), "Pulse");
                At(pulse.rectTransform, p, new Vector2(180f, 80f), new Vector2(0.5f, 0.5f));
                var edge = UIKit.MakeImage(pulse.transform, Sprites.Ring, Theme.WithAlpha(Theme.Gold, 0.7f), "Edge");
                UIKit.Stretch(edge.rectTransform);
                Pulse.Attach(pulse, 0.25f, 1.4f);
            }
            if (selected)
            {
                // Halka raptiyenin yuvarlak başını ortalar (başın merkezi ucun ~100 px üstünde)
                var center = new Vector2(p.x, p.y - PinHeadCenter * s);
                var halo = UIKit.MakeImage(map, Sprites.Ring, new Color(1f, 1f, 1f, 0.25f), "Halo");
                At(halo.rectTransform, center, new Vector2(164f, 164f) * s, new Vector2(0.5f, 0.5f));
                Pulse.Attach(halo, 0.08f, 1.2f);
                var ring = UIKit.MakeImage(map, Sprites.Ring, new Color(1f, 1f, 1f, 0.9f), "Selected");
                At(ring.rectTransform, center, new Vector2(144f, 144f) * s, new Vector2(0.5f, 0.5f));
            }

            var pin = UIKit.MakeArt(map, "Map/pin_" + kind, "Pin");
            At(pin.rectTransform, p, new Vector2(PinWidth, PinHeight) * s, new Vector2(0.5f, PinTip / PinHeight));
            if (active) Pulse.Attach(pin, 0.05f, 1.4f);
        }

        private void PinLabels(RectTransform map, District d, Vector2 p)
        {
            var g = Game;
            var label = UIKit.MakeBold(map, ShortName(d), 31, Theme.Text, TextAnchor.UpperCenter);
            At(label.rectTransform, new Vector2(p.x, p.y + 12f), new Vector2(300f, 44f), new Vector2(0.5f, 1f));
            var outline = label.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.7f);
            outline.effectDistance = new Vector2(2f, -2f);
            UIKit.AddShadow(label, new Color(0f, 0f, 0f, 0.5f), 4f);

            int index = g.IndexOfShop(d.Id);
            if (index < 0) return;
            // Kapının önüne park edilen araba raptiyenin yanında durur.
            var parked = ShopGame.ParkedCarAt(g.State.shops[index]);
            if (parked != null)
            {
                var car = UIKit.MakeArt(map, "Cars/" + parked.Id, "ParkedCar");
                car.preserveAspect = true;
                car.raycastTarget = false;
                Vector3 spot;
                if (!CarSpots.TryGetValue(d.Id, out spot)) spot = new Vector3(-120f, -10f, 156f);
                At(car.rectTransform, p + new Vector2(spot.x, spot.y), new Vector2(spot.z, spot.z * 0.42f), new Vector2(0.5f, 0f));
            }
            if (index == g.State.activeShop)
            {
                var here = UIKit.MakeTag(map, "Buradasın", Theme.Gold, Theme.OnGold, 28, 50f, "flag");
                UIKit.FitContent(here.gameObject, true, false);
                At(here, new Vector2(p.x, p.y - 262f), new Vector2(0f, 50f), new Vector2(0.5f, 1f));
                UIKit.AddShadow(here.GetComponent<Image>(), new Color(0f, 0f, 0f, 0.4f), 4f);
            }
            else
            {
                var branch = g.State.shops[index];
                long income = g.ExpectedBranchProfit(branch);
                bool staffed = g.TellerOf(branch) != null;
                var chip = UIKit.MakeTag(map, staffed ? "+" + Money.Digits(income) + "/gün" : "Kapalı",
                    staffed ? IncomeColor : Theme.Negative, Theme.Text, 26, 48f);
                UIKit.FitContent(chip.gameObject, true, false);
                At(chip, new Vector2(p.x, p.y - 226f), new Vector2(0f, 50f), new Vector2(0.5f, 1f));
                UIKit.AddShadow(chip.GetComponent<Image>(), new Color(0f, 0f, 0f, 0.4f), 4f);
            }
        }

        /// <summary>Mekân tabelası: dokununca o mekâna gidilir.</summary>
        private void VenueMarker(RectTransform map, string id, string name, Vector2 p, GameUI.Place place, bool special = false)
        {
            var marker = UIKit.MakeArt(map, "Map/venue_" + id, "Venue");
            At(marker.rectTransform, p, new Vector2(MarkerWidth, MarkerHeight), new Vector2(0.5f, 8f / MarkerHeight));
            if (special) Pulse.Attach(marker, 0.04f, 1.6f);

            var label = UIKit.MakeTag(map, name, special ? Theme.WithAlpha(Theme.Hex(0x8A2E2E), 0.92f) : Theme.WithAlpha(Theme.Well, 0.85f),
                special ? Theme.Text : Theme.TextWarm, 26, 46f);
            UIKit.FitContent(label.gameObject, true, false);
            At(label, new Vector2(p.x, p.y + 4f), new Vector2(0f, 46f), new Vector2(0.5f, 1f));

            // Toptancıda bayiden gelen sipariş bekliyorsa kırmızı rozet
            int badge = place == GameUI.Place.Supplier ? Game.ReadyDealerOrders
                : place == GameUI.Place.Workshop ? Game.Site(CraftSite.Atolye).output.Count
                : place == GameUI.Place.Factory ? Game.Site(CraftSite.Fabrika).output.Count : 0;
            if (badge > 0)
            {
                var dot = UIKit.MakeCircle(map, Theme.Hex(0xE5483D), "Badge");
                At(dot.rectTransform, new Vector2(p.x + MarkerWidth * 0.36f, p.y - MarkerHeight + 18f), new Vector2(54f, 54f),
                    new Vector2(0.5f, 0.5f));
                UIKit.AddShadow(dot, new Color(0f, 0f, 0f, 0.4f), 3f);
                var n = UIKit.MakeBold(dot.transform, badge.ToString(), 32, Theme.Text, TextAnchor.MiddleCenter);
                UIKit.Stretch(n.rectTransform);
                Pulse.Attach(dot, 0.08f, 1.2f);
            }

            var go = UIKit.AddButton(marker, () => Ui.GoTo(place));
            UIKit.AddButton(label.GetComponent<Image>(), () => Ui.GoTo(place));
            Tutorial.Tag(go, "map." + place.ToString().ToLowerInvariant()); // map.supplier, map.furniture, map.ads, map.security
        }

        /// <summary>Saat kulesi: inşaat başlayınca şantiye, dikilince kulenin kendisi haritada durur, bitince gerçek saati gösterir.</summary>
        private void TowerMarker(RectTransform map)
        {
            var g = Game;
            var t = g.Tower;
            if (t.Stage < TowerStage.Building)
            {
                VenueMarker(map, "kule", t.Stage == TowerStage.Design ? "Kule Alanı" : "Kule Atölyesi", TowerPoint, GameUI.Place.Tower, true);
                return;
            }
            const float width = 170f, height = 330f;
            var area = UIKit.MakeRect("Tower", map);
            At(area, TowerPoint, new Vector2(width, height), new Vector2(0.5f, 10f / height));
            bool special = t.Stage == TowerStage.Opening || g.TowerWork, built = t.StarsOf(TowerJob.Insaat) > 0;
            var icon = new MiniTowerIcon(t, 1)
            {
                Built = t.Stage == TowerStage.Building && !built ? 0 : -1,
                Covered = t.Stage == TowerStage.Opening || t.Stage == TowerStage.Building && t.StarsOf(TowerJob.Makine) > 0,
            };
            SetTime(icon);
            var stage = MiniHost.Create(area, icon, width, height, height, false);
            stage.Every = 5f;
            stage.Tick = () => SetTime(icon);
            var label = UIKit.MakeTag(map, t.Stage == TowerStage.Opening ? "Açılış Bugün!" : t.Stage == TowerStage.Done ? g.TowerName
                    : !special ? (built ? "Yarın açılıyor" : "Vinç yarın geliyor") : built ? "Makineyi Kur!" : "Kuleyi Diz!",
                special ? Theme.WithAlpha(Theme.Hex(0x8A2E2E), 0.92f) : Theme.WithAlpha(Theme.Well, 0.85f), special ? Theme.Text : Theme.TextWarm, 26, 46f);
            UIKit.FitContent(label.gameObject, true, false);
            At(label, new Vector2(TowerPoint.x, TowerPoint.y + 4f), new Vector2(0f, 46f), new Vector2(0.5f, 1f));
            UIKit.AddButton(label.GetComponent<Image>(), () => Ui.GoTo(GameUI.Place.Tower));
            var hit = UIKit.MakeImage(map, null, new Color(0f, 0f, 0f, 0f), "TowerHit");
            At(hit.rectTransform, TowerPoint, new Vector2(width * 0.8f, height), new Vector2(0.5f, 0f));
            UIKit.AddButton(hit, () => Ui.GoTo(GameUI.Place.Tower));
        }

        private static void SetTime(MiniTowerIcon icon)
        {
            var now = System.DateTime.Now;
            icon.Hour = now.Hour + now.Minute / 60f;
            icon.Minute = now.Minute;
        }

        private void PinHit(RectTransform map, District d, Vector2 p)
        {
            var hit = UIKit.MakeImage(map, null, new Color(0f, 0f, 0f, 0f), "Hit");
            At(hit.rectTransform, new Vector2(p.x, p.y + 56f), new Vector2(190f, 270f), new Vector2(0.5f, 0f));
            string id = d.Id;
            UIKit.AddButton(hit, () =>
            {
                _selectedId = id;
                Ui.RefreshNow();
            });
        }

        // ------------------------------------------------------------------
        //  Seçili semtin sayfası
        // ------------------------------------------------------------------

        private void Sheet(RectTransform root, District d, bool animate)
        {
            var g = Game;
            int index = g.IndexOfShop(d.Id);
            bool owned = index >= 0;
            bool active = owned && index == g.State.activeShop;
            bool reputationOk = g.State.reputation >= d.RequiredReputation;
            bool moneyOk = g.State.money >= Property.DepositFor(d);
            string kind = PinKind(d);

            var sheet = UIKit.MakeSheet(root, SheetHeight);
            if (animate) SlideIn.Play((RectTransform)sheet.parent, new Vector2(0f, -80f), 0.22f);

            // Başlık: raptiye, ad, açıklama, durum
            var pin = UIKit.MakeArt(sheet, "Map/pin_" + kind, "Pin");
            UIKit.PlaceTL(pin.rectTransform, 36f, 40f, 62f, 78f);

            string status;
            Color statusColor, statusText = Theme.Text;
            if (active)
            {
                status = "BURADASIN";
                statusColor = Theme.Gold;
                statusText = Theme.OnGold;
            }
            else if (owned)
            {
                status = "ŞUBEN";
                statusColor = Theme.Positive;
            }
            else if (reputationOk && moneyOk)
            {
                status = "AÇILABİLİR";
                statusColor = Theme.Info;
            }
            else
            {
                status = "KİLİTLİ";
                statusColor = Theme.ButtonDark;
                statusText = Theme.TextSoft;
            }
            var tag = UIKit.MakeTag(sheet, status, statusColor, statusText, 26, 52f, active ? "flag" : owned ? "check" : kind == "locked" ? "lock" : null);
            UIKit.FitContent(tag.gameObject, true, false);
            UIKit.Set(tag, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-36f, -46f), new Vector2(0f, 52f));

            var name = UIKit.MakeBold(sheet, d.Name, 52, Theme.Text);
            UIKit.PlaceTL(name.rectTransform, 116f, 36f, 640f, 64f);
            UIKit.AddShadow(name);
            var description = UIKit.MakeLabel(sheet, d.Description, 26, Theme.TextMuted, TextAnchor.UpperLeft);
            UIKit.PlaceTL(description.rectTransform, 116f, 102f, 928f, 64f);

            // Kutucuklar
            var customers = UIKit.MakeTile(sheet, "people", Theme.TextSoft, "~" + d.BaseCustomers, "müşteri / gün", 130f, 46);
            UIKit.PlaceTL(customers, 36f, 172f, 322f, 130f);
            var shopState = owned ? g.State.shops[index] : null;
            long weekly = owned ? (shopState.owned ? 0 : shopState.weeklyRent) : g.ListingFor(d).WeeklyRent;
            var rent = UIKit.MakeTile(sheet, "coin", null, owned && shopState.owned ? "Tapulu" : Money.Format(weekly),
                owned && shopState.owned ? "kira yok" : "kira / hafta", 130f, 40);
            UIKit.PlaceTL(rent, 372f, 172f, 322f, 130f);
            if (owned)
            {
                var income = UIKit.MakeTile(sheet, "arrowup", Theme.PositiveText,
                    active ? "-" : g.TellerOf(shopState) == null ? "Kapalı" : "+" + Money.Format(g.ExpectedBranchProfit(shopState)),
                    active ? "şube geliri / gün" : g.TellerOf(shopState) == null ? "tezgâhtar tut" : "şube kârı / gün", 130f, 40,
                    Theme.PositiveText);
                UIKit.PlaceTL(income, 708f, 172f, 336f, 130f);
            }
            else
            {
                var rep = UIKit.MakeTile(sheet, "star", null, d.RequiredReputation.ToString(), "gereken itibar", 130f, 46,
                    reputationOk ? Theme.Text : Theme.Warning);
                UIKit.PlaceTL(rep, 708f, 172f, 336f, 130f);
                if (reputationOk)
                {
                    var ok = UIKit.MakeCircle(rep, Theme.Positive, "Ok");
                    UIKit.FixedSize(ok.gameObject, 44f, 44f);
                    var check = UIKit.MakeIcon(ok.transform, "check", 30f, Theme.Text);
                    UIKit.Place(check.rectTransform, 30f, 30f);
                }
            }

            // Müşteri profili: hangi sınıftan saat isteyenler gelir
            var caption = UIKit.MakeBold(sheet, "Gelen müşteriler", 27, Theme.TextMuted);
            UIKit.PlaceTL(caption.rectTransform, 36f, 318f, 600f, 36f);
            TierBar(sheet, d, 36f, 360f, 1008f);

            // Eylem
            ActionArea(sheet, d, index, owned, active, reputationOk, moneyOk);
        }

        private static void TierBar(RectTransform sheet, District d, float x, float y, float width)
        {
            const float h = 42f, r = 21f;
            var back = UIKit.MakePanel(sheet, Theme.Well, r, "TierBar");
            UIKit.PlaceTL(back.rectTransform, x, y, width, h);
            // Parçalar düz dikdörtgen; çubuğun yuvarlak uçlarını maske verir.
            var mask = back.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = true;

            int last = -1;
            for (int t = 0; t < Catalog.TierCount; t++)
                if (d.TierPercent(t) > 0) last = t;
            float start = 0f;
            for (int t = 0; t < Catalog.TierCount; t++)
            {
                int pct = d.TierPercent(t);
                if (pct <= 0) continue;
                float w = width * pct / 100f;
                if (t == last) w = width - start; // yuvarlama artığı son parçaya
                var color = Theme.TierColor((WatchTier)t);
                var seg = UIKit.MakePanel(back.transform, color, 0f, "Tier");
                UIKit.PlaceTL(seg.rectTransform, start, 0f, w, h);
                var shine = UIKit.MakePanel(seg.transform, new Color(1f, 1f, 1f, 0.18f), 0f, "Shine");
                UIKit.Stretch(shine.rectTransform, 0f, 0f, 0f, h * 0.55f);
                var label = UIKit.MakeBold(sheet, (pct >= 15 ? Catalog.TierName((WatchTier)t) + " " : "") + "%" + pct, 23,
                    color, TextAnchor.MiddleCenter);
                UIKit.PlaceTL(label.rectTransform, x + start, y + h + 6f, Mathf.Max(w, 60f), 32f);
                start += w;
            }
        }

        private void ActionArea(RectTransform sheet, District d, int index, bool owned, bool active, bool reputationOk,
            bool moneyOk)
        {
            var g = Game;
            const float x = 36f, y = 448f, w = 1008f, h = 132f;

            if (active)
            {
                var info = UIKit.MakePanel(sheet, Theme.Shade, 34f, "Here");
                UIKit.MakeOutline(info.transform, Theme.ShadeBorder, 34f);
                UIKit.PlaceTL(info.rectTransform, x, y, w, h);
                var row = UIKit.HStack(info.gameObject, 18f, 0, TextAnchor.MiddleCenter);
                row.childControlHeight = false;
                UIKit.MakeIcon(info.transform, "flag", 56f, Theme.Gold);
                var t = UIKit.MakeBold(info.transform, "Bugün bu dükkânda çalışıyorsun.", 36, Theme.TextSoft);
                UIKit.FitTextHeight(t, 36);
                return;
            }

            if (owned)
            {
                bool morning = g.Phase == DayPhase.Morning;
                var shop = g.State.shops[index];
                float closeW = 330f, goW = w - closeW - 18f;
                var go = UIKit.MakeButton(sheet, "BUGÜN BURADA ÇALIŞ", ButtonStyle.Blue, () => AskSwitchShop(shop),
                    "flag", h, 40, morning ? null : "dükkân ancak sabah değiştirilebilir");
                UIKit.PlaceTL((RectTransform)go.transform, x, y, goW, h);
                UIKit.SetInteractable(go, morning);
                var close = UIKit.MakeButton(sheet, shop.owned ? "SAT" : "KAPAT", ButtonStyle.Red, () => AskCloseShop(shop), "x", h, 40,
                    "+" + Money.Format(g.CloseRefund(shop)) + " geri");
                UIKit.PlaceTL((RectTransform)close.transform, x + goW + 18f, y, closeW, h);
                return;
            }

            if (reputationOk && moneyOk)
            {
                string id = d.Id;
                var listing = g.ListingFor(d);
                string question = "Sarı Site ilanı: " + listing.Title + "\nEv sahibi " + listing.Landlord + ", haftalık kira " +
                                  Money.Format(listing.WeeklyRent) + ".\nDepozito: " + Money.Format(listing.Deposit) + " (çıkarken geri alınır)";
                float half = (w - 18f) / 2f;
                var open = UIKit.MakeButton(sheet, "KİRALA", ButtonStyle.Green,
                    () => Modal.Confirm(Ui.OverlayLayer, "Dükkân kirala", question, "Kirala", ButtonStyle.Green,
                        () => Ui.Report(g.RentShop(id)), "key"), "key", h, 40, Money.Format(listing.Deposit) + " depozito");
                UIKit.PlaceTL((RectTransform)open.transform, x, y, half, h);
                var buy = UIKit.MakeButton(sheet, "SATIN AL", ButtonStyle.Gold,
                    () => Modal.Confirm(Ui.OverlayLayer, "Dükkân satın al", d.Name + " dükkânı " + Money.Format(listing.BuyPrice) +
                                                                          " karşılığında senin olsun mu?\nKira yok, kimse seni çıkaramaz.", "Satın al", ButtonStyle.Gold,
                        () => Ui.Report(g.BuyShop(id)), "home"), "home", h, 40, Money.Format(listing.BuyPrice));
                UIKit.PlaceTL((RectTransform)buy.transform, x + half + 18f, y, half, h);
                UIKit.SetInteractable(buy, g.State.money >= listing.BuyPrice);
                return;
            }

            // Kilitli: ne kadar kaldığını gösteren dolum çubuğu
            float progress;
            string detail;
            if (!reputationOk)
            {
                progress = d.RequiredReputation > 0 ? Mathf.Clamp01((float)g.State.reputation / d.RequiredReputation) : 0f;
                detail = "itibarın " + g.State.reputation + " / " + d.RequiredReputation;
            }
            else
            {
                long need = Property.DepositFor(d);
                progress = need > 0 ? Mathf.Clamp01((float)((double)g.State.money / need)) : 0f;
                detail = "kasan " + Money.Format(g.State.money) + " / " + Money.Format(need);
            }

            // Dolum, yazının altından geçen ince bir çubuk: altın zeminin üstünde beyaz yazı okunmuyordu.
            const float barHeight = 16f;
            var box = UIKit.MakePanel(sheet, Theme.Well, 34f, "Locked");
            UIKit.MakeOutline(box.transform, new Color(1f, 1f, 1f, 0.08f), 34f);
            UIKit.PlaceTL(box.rectTransform, x, y, w, h);
            float barWidth = w - 72f;
            var track = UIKit.MakePanel(box.transform, new Color(1f, 1f, 1f, 0.12f), barHeight * 0.5f, "Track");
            UIKit.PlaceTL(track.rectTransform, 36f, h - barHeight - 14f, barWidth, barHeight);
            if (progress > 0f)
            {
                var fill = UIKit.MakePanel(track.transform, Theme.Gold, barHeight * 0.5f, "Fill");
                UIKit.PlaceTL(fill.rectTransform, 0f, 0f, Mathf.Max(barHeight, barWidth * progress), barHeight);
            }

            var content = UIKit.MakeRect("Content", box.transform);
            UIKit.Stretch(content, 20f, 20f, 0f, barHeight + 12f);
            var row2 = UIKit.HStack(content.gameObject, 18f, 0, TextAnchor.MiddleCenter);
            row2.childControlHeight = false;
            UIKit.MakeIcon(content, "lock", 52f, Theme.TextWarm);
            var col = UIKit.MakeRect("Text", content);
            var v = UIKit.VStack(col.gameObject, -2f, 0, TextAnchor.MiddleLeft);
            v.childForceExpandWidth = false;
            col.sizeDelta = new Vector2(0f, 96f);
            var main = UIKit.MakeBold(col, "Kirala  ·  " + Money.Format(Property.DepositFor(d)) + " depozito", 36, Theme.TextWarm);
            UIKit.AddShadow(main);
            var sub = UIKit.MakeBold(col, detail, 26, Theme.TextSoft);
            UIKit.AddShadow(sub, null, 2f);
        }
    }
}
