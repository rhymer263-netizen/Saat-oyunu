using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    // Vasıtaların işleri: kapıya park, müşteri yorumu, yat partisi, yattaki vitrin (Bodrum), Cenevre fuarı (helikopter).
    public sealed partial class ShopGame
    {
        private const int SaltVehicleRemark = 17000;
        private const int SaltYachtNight = 17600;
        private const int SaltGeneva = 17700;

        public bool OwnsBoat => State.cars.Exists(id => Cars.Get(id) != null && Cars.Get(id).IsBoat);
        public bool OwnsHeli => State.cars.Exists(id => Cars.Get(id) != null && Cars.Get(id).IsHeli);

        // =====================================================================
        //  Kapının önüne park
        // =====================================================================

        /// <summary>Dükkânın kapısının önündeki araba (yoksa null).</summary>
        public static CarDef ParkedCarAt(ShopState shop) =>
            shop == null || string.IsNullOrEmpty(shop.parkedCar) ? null : Cars.Get(shop.parkedCar);

        /// <summary>Arabanın park edildiği dükkân (garajdaysa -1).</summary>
        public int ParkedShopOf(string carId)
        {
            for (int i = 0; i < State.shops.Count; i++)
                if (State.shops[i].parkedCar == carId) return i;
            return -1;
        }

        /// <summary>Bugün çalıştığın dükkânın kapısındaki arabanın getirdiği zengin müşteri şansı.</summary>
        public double ParkRichChance => Vehicles.ParkRichChance(ParkedCarAt(ActiveShop));

        public ActionResult ParkCar(string carId, int shopIndex)
        {
            var car = Cars.Get(carId);
            if (car == null || !OwnsCar(carId)) return ActionResult.Fail("Bu araba sende yok.");
            if (car.Kind != VehicleKind.Car) return ActionResult.Fail(car.Name + " kapının önüne park edilmez.");
            if (shopIndex < 0 || shopIndex >= State.shops.Count) return ActionResult.Fail("Böyle bir dükkân yok.");
            var shop = State.shops[shopIndex];
            if (shop.parkedCar == carId) return ActionResult.Fail(car.Name + " zaten orada.");
            int from = ParkedShopOf(carId);
            if (from >= 0) State.shops[from].parkedCar = null;
            var old = ParkedCarAt(shop);
            shop.parkedCar = carId;
            NotifyChanged();
            return ActionResult.Success(car.Name + " " + shop.District.Name + " dükkânının önüne park edildi: zengin müşteri şansı +%" +
                                        (Vehicles.ParkRichChance(car) * 100).ToString("0.#") +
                                        (old != null ? ". " + old.Name + " garaja çekildi." : "."));
        }

        public ActionResult UnparkCar(string carId)
        {
            var car = Cars.Get(carId);
            int at = ParkedShopOf(carId);
            if (car == null || at < 0) return ActionResult.Fail("Bu araba zaten garajda.");
            State.shops[at].parkedCar = null;
            NotifyChanged();
            return ActionResult.Success(car.Name + " garaja çekildi.");
        }

        // =====================================================================
        //  Müşteri yorumu
        // =====================================================================

        /// <summary>Müşteri vasıtalarından birini görüp laf atar mı? (Kapıdaki araba öncelikli.)</summary>
        private CarDef RollVehicleRemark(int index, ShopState shop)
        {
            if (State.cars.Count == 0) return null;
            var rng = Rng.For(State.seed, State.day, SaltVehicleRemark + index);
            var parked = ParkedCarAt(shop);
            if (parked != null && rng.Chance(Vehicles.RemarkChanceParked)) return parked;
            var fleet = new List<CarDef>();
            foreach (var id in State.cars)
            {
                var c = Cars.Get(id);
                if (c != null && c.Kind != VehicleKind.Car) fleet.Add(c);
            }
            if (fleet.Count > 0 && rng.Chance(Vehicles.RemarkChanceFleet)) return rng.Pick(fleet);
            return null;
        }

        /// <summary>Lafı müşterinin ilk cümlesinin başına ekler.</summary>
        private Negotiation WithVehicleRemark(Negotiation n)
        {
            var car = n?.Customer?.Vehicle;
            if (car == null || n.TryOn || n.State == DealState.NoMatch) return n;
            var rng = Rng.For(State.seed, State.day, SaltVehicleRemark + 500 + n.Customer.Index);
            n.Line = Vehicles.Remark(rng, car, n.Customer.Kind == CustomerKind.Seller) + n.Line;
            return n;
        }

        // =====================================================================
        //  Yat partisi
        // =====================================================================

        /// <summary>Dün yatta parti verildi: bugün dükkâna fazladan, zengin müşteri ve bir ünlü gelir.</summary>
        public bool PartyToday => State.yachtPartyDay > 0 && State.day == State.yachtPartyDay + 1;

        /// <summary>Bir sonraki partiye kaç gün var (0: verilebilir).</summary>
        public int PartyWait => State.yachtPartyDay <= 0 ? 0 : Math.Max(0, State.yachtPartyDay + Vehicles.PartyCooldown - State.day);

        public ActionResult CanThrowParty()
        {
            if (!OwnsBoat) return ActionResult.Fail("Parti için önce bir yat lazım.");
            var hours = CheckBusinessHours();
            if (!hours.Ok) return hours;
            if (PartyWait > 0) return ActionResult.Fail("Yeni parti için " + PartyWait + " gün daha bekle.");
            if (State.money < Vehicles.PartyCost) return ActionResult.Fail("Parti için " + Money.Format(Vehicles.PartyCost) + " gerekli.");
            return ActionResult.Success();
        }

        public ActionResult ThrowParty()
        {
            var check = CanThrowParty();
            if (!check.Ok) return check;
            State.money -= Vehicles.PartyCost;
            State.today.other -= Vehicles.PartyCost;
            State.yachtPartyDay = State.day;
            AddReputation(Vehicles.PartyReputation);
            NotifyChanged();
            return ActionResult.Success("Yatta parti verdin! İtibar +" + Vehicles.PartyReputation +
                                        ". Yarın dükkâna kalabalık, zengin müşteri ve bir ünlü gelecek.");
        }

        // =====================================================================
        //  Yattaki vitrin (Bodrum sezonu)
        // =====================================================================

        public bool BodrumSeason => Vehicles.IsBodrumSeason(State.day);

        public ActionResult SendToYacht(int watchId)
        {
            if (!OwnsBoat) return ActionResult.Fail("Yatın yok.");
            if (_current != null && _current.IsOpen) return ActionResult.Fail("Müşteri varken saat taşıyamazsın.");
            var w = State.inventory.Find(x => x.id == watchId);
            if (w == null) return ActionResult.Fail("Bu saat tezgâhta değil.");
            if (State.yachtStock.Count >= Vehicles.YachtCapacity)
                return ActionResult.Fail("Yattaki vitrin dolu (" + State.yachtStock.Count + "/" + Vehicles.YachtCapacity + ").");
            State.inventory.Remove(w);
            State.yachtStock.Add(w);
            NotifyChanged();
            return ActionResult.Success(w.Model.FullName + " yattaki vitrine kondu." +
                                        (BodrumSeason ? " Bodrum'da turistler bakıyor." : " Sezon Haziran'da açılır, o zamana kadar bekler."));
        }

        public ActionResult BringFromYacht(int watchId)
        {
            if (_current != null && _current.IsOpen) return ActionResult.Fail("Müşteri varken saat taşıyamazsın.");
            var w = State.yachtStock.Find(x => x.id == watchId);
            if (w == null) return ActionResult.Fail("Bu saat yatta değil.");
            if (InventoryFull) return ActionResult.Fail("Tezgâhın dolu (" + State.inventory.Count + "/" + DisplayCapacity + ").");
            State.yachtStock.Remove(w);
            State.inventory.Add(w);
            NotifyChanged();
            return ActionResult.Success(w.Model.FullName + " yattan indi, tezgâhta.");
        }

        /// <summary>Gün sonu: Bodrum sezonunda yattaki saatler turistlere piyasanın üstünde satılır.</summary>
        private void YachtEvening()
        {
            if (!BodrumSeason || State.yachtStock.Count == 0 || !OwnsBoat) return;
            var rng = Rng.For(State.seed, State.day, SaltYachtNight);
            foreach (var w in new List<WatchItem>(State.yachtStock))
            {
                if (w.IsBroken || w.fake) continue; // bozuk saat satılmaz, taklidi turist de anlar
                if (!rng.Chance(Vehicles.YachtSellChance)) continue;
                long price = Money.RoundNice(w.MarketValue * rng.NextRange(Vehicles.YachtPriceMin, Vehicles.YachtPriceMax));
                State.yachtStock.Remove(w);
                State.money += price;
                State.today.sold++;
                State.today.revenue += price;
                State.today.profit += price - w.purchasePrice;
                State.yachtLog.Insert(0, Calendar.DateText(State.day) + ": " + w.Model.FullName + " bir turiste " + Money.Format(price) + "'ye satıldı.");
            }
            while (State.yachtLog.Count > Vehicles.YachtLogMax) State.yachtLog.RemoveAt(State.yachtLog.Count - 1);
        }

        // =====================================================================
        //  Cenevre fuarı (helikopter)
        // =====================================================================

        /// <summary>Bugün Cenevre'ye uçulabilir mi (helikopter var ve cumartesi)?</summary>
        public bool GenevaToday => OwnsHeli && Vehicles.IsGenevaDay(State.day);

        /// <summary>Bugün Cenevre fuarındasın (uçtun).</summary>
        public bool AtGeneva => GenevaToday && State.genevaDay == State.day;

        public ActionResult FlyToGeneva()
        {
            if (!OwnsHeli) return ActionResult.Fail("Cenevre'ye uçmak için helikopter lazım.");
            if (!GenevaToday) return ActionResult.Fail("Cenevre fuarı sadece cumartesileri.");
            if (AtGeneva) return ActionResult.Fail("Bugün zaten fuardasın.");
            var hours = CheckBusinessHours();
            if (!hours.Ok) return hours;
            if (State.money < Vehicles.GenevaFuel) return ActionResult.Fail("Yakıt için " + Money.Format(Vehicles.GenevaFuel) + " gerekli.");
            State.money -= Vehicles.GenevaFuel;
            State.today.other -= Vehicles.GenevaFuel;
            State.genevaDay = State.day;
            State.genevaOffers = GenerateGeneva(Rng.For(State.seed, State.day, SaltGeneva));
            NotifyChanged();
            return ActionResult.Success("Helikopterle Cenevre fuarına uçtun! Stantlarda " + State.genevaOffers.Count + " saat var.");
        }

        private List<FairOffer> GenerateGeneva(Rng rng)
        {
            var list = new List<FairOffer>();
            for (int i = 0; i < Vehicles.GenevaOffers; i++)
            {
                var tier = rng.Chance(0.55) ? WatchTier.Luks : WatchTier.UltraLuks;
                var models = Catalog.ModelsOfTier(tier);
                if (models.Count == 0) continue;
                var model = rng.Pick(models);
                int condition = rng.NextInt((int)WatchCondition.Iyi, (int)WatchCondition.Sifir + 1);
                long value = Catalog.MarketValue(model, (WatchCondition)condition, 0);
                long price = Money.RoundNice(value * rng.NextRange(Vehicles.GenevaPriceMin, Vehicles.GenevaPriceMax) * FxMultiplier(model));
                list.Add(new FairOffer { stand = i, modelId = model.Id, condition = condition, defects = 0, price = Math.Max(10, price) });
            }
            return list;
        }

        public ActionResult BuyGenevaOffer(int index)
        {
            if (!AtGeneva) return ActionResult.Fail("Cenevre fuarında değilsin.");
            var hours = CheckBusinessHours();
            if (!hours.Ok) return hours;
            if (index < 0 || index >= State.genevaOffers.Count) return ActionResult.Fail("Böyle bir saat yok.");
            var o = State.genevaOffers[index];
            if (o.sold) return ActionResult.Fail("Bu saat satıldı.");
            var check = CanBuyWatch(o.price);
            if (!check.Ok) return check;
            o.sold = true;
            AddBoughtWatch(o.modelId, o.condition, o.defects, o.price, false, 0, false);
            NotifyChanged();
            return ActionResult.Success(o.Model.FullName + " Cenevre'den alındı, vitrine kondu.");
        }
    }
}
