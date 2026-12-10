using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    // Hileler: Ayarlar ekranındaki "Hileler" bölümünden kullanılır. Kaç kez kullanıldığı kayda yazılır.
    public sealed partial class ShopGame
    {
        private ActionResult Cheat(string message)
        {
            State.cheatsUsed++;
            NotifyChanged();
            return ActionResult.Success("Hile: " + message);
        }

        public ActionResult CheatMoney(long amount)
        {
            State.money += amount;
            return Cheat("kasaya " + Money.Format(amount) + " eklendi.");
        }

        public ActionResult CheatReputation(int amount)
        {
            AddReputation(amount);
            return Cheat("itibar +" + amount + ".");
        }

        /// <summary>Tezgâha verilen sınıftan rastgele, sıfır, kutulu ve belgeli bir saat koyar.</summary>
        public ActionResult CheatWatch(WatchTier tier)
        {
            if (State.inventory.Count >= DisplayCapacity) return ActionResult.Fail("Vitrin dolu, önce yer aç.");
            var rng = Rng.For(State.seed, State.day, 9000 + State.cheatsUsed);
            var model = rng.Pick(Catalog.ModelsOfTier(tier));
            var w = new WatchItem
            {
                id = State.nextWatchId++,
                modelId = model.Id,
                condition = (int)WatchCondition.Sifir,
                acquiredDay = State.day,
                serial = Fakes.MakeSerial(model, rng),
                box = FullSet.Applies(model),
                papers = FullSet.Applies(model),
                verified = true,
            };
            w.listPrice = Money.RoundNice(w.MarketValue * DefaultMarkup);
            State.inventory.Add(w);
            return Cheat(model.FullName + " vitrine kondu (değeri " + Money.Format(w.MarketValue) + ").");
        }

        /// <summary>Bütün dükkânlardaki saatlerin kusurlarını giderir.</summary>
        public ActionResult CheatRepairAll()
        {
            int n = 0;
            foreach (var shop in State.shops)
                foreach (var w in StockOf(shop))
                {
                    if (w.defects == 0) continue;
                    w.defects = 0;
                    w.listPrice = Math.Max(w.listPrice, Money.RoundNice(w.MarketValue * DefaultMarkup));
                    n++;
                }
            return Cheat(n + " saat tamir edildi.");
        }

        public ActionResult CheatClean()
        {
            foreach (var shop in State.shops) shop.dirt = 0;
            return Cheat("bütün dükkânlar pırıl pırıl.");
        }

        public ActionResult CheatTools()
        {
            foreach (var t in Repairs.Tools)
                if (!State.tools.Contains(t.Id)) State.tools.Add(t.Id);
            return Cheat("bütün atölye aletleri senin.");
        }

        public ActionResult CheatPayDebt()
        {
            if (State.bankDebt <= 0) return ActionResult.Fail("Bankaya borcun yok.");
            State.bankDebt = 0;
            State.loanDay = 0;
            State.collectorDay = 0;
            State.garnish = false;
            return Cheat("kredi borcun silindi.");
        }
    }
}
