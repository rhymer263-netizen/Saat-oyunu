using System.Collections.Generic;

namespace SaatOyunu.Core
{
    // Sarı Site "Vasıta": araba alıp satma, garajın prestiji.
    public sealed partial class ShopGame
    {
        public bool OwnsCar(string carId) => State.cars.Contains(carId);

        /// <summary>Garajdaki arabalar (listedeki sırayla).</summary>
        public List<CarDef> OwnedCars
        {
            get
            {
                var list = new List<CarDef>();
                foreach (var c in Cars.All) if (OwnsCar(c.Id)) list.Add(c);
                return list;
            }
        }

        public int CarPrestige => Cars.TotalPrestige(State.cars);
        public double CarRichChance => Cars.RichChance(CarPrestige);

        /// <summary>Bu arabayı daha önce hiç almadıysan ilk alışta gelecek itibar (yoksa 0).</summary>
        public int CarReputationOnBuy(CarDef car) => car == null || State.carHistory.Contains(car.Id) ? 0 : car.FirstBuyReputation;

        public ActionResult CanBuyCar(string carId)
        {
            var car = Cars.Get(carId);
            if (car == null) return ActionResult.Fail("Böyle bir ilan yok.");
            if (OwnsCar(carId)) return ActionResult.Fail(car.Name + " zaten garajında.");
            if (State.money < car.Price)
                return ActionResult.Fail("Almak için " + Money.Format(car.Price) + " gerekli.");
            return ActionResult.Success();
        }

        public ActionResult BuyCar(string carId)
        {
            var check = CanBuyCar(carId);
            if (!check.Ok) return check;
            var car = Cars.Get(carId);
            State.money -= car.Price;
            State.today.invested += car.Price;
            State.cars.Add(car.Id);
            int rep = CarReputationOnBuy(car);
            if (rep > 0)
            {
                State.carHistory.Add(car.Id);
                AddReputation(rep);
            }
            NotifyChanged();
            return ActionResult.Success(car.Name + " hayırlı olsun! Garajın prestiji " + CarPrestige + " oldu" +
                                        (rep > 0 ? ", itibarın +" + rep + "." : "."));
        }

        public ActionResult SellCar(string carId)
        {
            var car = Cars.Get(carId);
            if (car == null || !OwnsCar(carId)) return ActionResult.Fail("Bu vasıta sende yok.");
            if (car.IsBoat && State.yachtStock.Count > 0) return ActionResult.Fail("Önce yattaki saatleri tezgâha indir.");
            int parked = ParkedShopOf(car.Id);
            if (parked >= 0) State.shops[parked].parkedCar = null;
            long price = car.ResalePrice;
            State.cars.Remove(car.Id);
            State.money += price;
            State.today.other += price;
            NotifyChanged();
            return ActionResult.Success(car.Name + " satıldı, " + Money.Format(price) + " cebine girdi.");
        }
    }
}
