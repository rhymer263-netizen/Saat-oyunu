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
            w.listPrice = DefaultListPrice(w);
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
                    w.listPrice = Math.Max(w.listPrice, DefaultListPrice(w));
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

        /// <summary>Bugün elektrikleri keser.</summary>
        public ActionResult CheatPowerCut()
        {
            if (PowerCutToday) return ActionResult.Fail("Elektrikler zaten kesik.");
            if (Phase == DayPhase.Evening) return ActionResult.Fail("Dükkân kapandı. Yarın sabah dene.");
            State.powerCutDay = State.day;
            PowerCutMorning();
            return Cheat("elektrikler kesildi. Dükkâna dön, bir saati incele.");
        }

        /// <summary>Dükkân kapanınca kapı çalar (akşamsa hemen).</summary>
        public ActionResult CheatKnock()
        {
            if (KnockPending) return ActionResult.Fail("Kapıda zaten biri var.");
            if (State.money < 1_000) return ActionResult.Fail("Kasada en az " + Money.Format(1_000) + " olsun: kapıya saat satan gelecek.");
            State.nextKnockDay = State.day;
            if (Phase == DayPhase.Evening)
            {
                if (State.knock.day == State.day) return ActionResult.Fail("Bu gece kapın bir kez çaldı.");
                KnockEvening();
            }
            return Cheat(KnockPending ? "kapıda biri var." : "bu gece dükkânı kapatınca kapı çalacak.");
        }

        /// <summary>Sıradaki müşteri deli müşteri olur (dükkân kapalıysa bir sonraki açılışta gelir).</summary>
        public ActionResult CheatOddball()
        {
            if (Phase == DayPhase.Open && State.oddSlot >= State.customerIndex && State.oddSlot > 0) return ActionResult.Fail("Bugün zaten bir tane gelecek.");
            if (Phase == DayPhase.Open)
            {
                InsertOddball(Rng.For(State.seed, State.day, SaltOddball + 10 + State.cheatsUsed),
                    _current != null && _current.IsOpen ? State.customerIndex + 1 : State.customerIndex);
                return Cheat("sıradaki müşteri biraz tuhaf.");
            }
            State.oddForced = true;
            return Cheat("dükkânı açınca tuhaf biri uğrayacak.");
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
