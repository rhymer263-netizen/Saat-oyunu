using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>Şirketlerden toplu sipariş (bkz. <see cref="BulkOrders"/>).</summary>
    public sealed partial class ShopGame
    {
        private const int SaltBulk = 18400;

        /// <summary>Bu sabah dükkânda bekleyen şirket temsilcisi (yoksa null).</summary>
        public BulkOrder BulkOffer =>
            State.bulkOrders.Find(o => o.Status == OrderStatus.Offered && o.offeredDay == State.day && Phase == DayPhase.Morning);

        /// <summary>Süresi işleyen toplu sipariş (yoksa null).</summary>
        public BulkOrder ActiveBulk => State.bulkOrders.Find(o => o.Status == OrderStatus.Accepted);

        /// <summary>Sipariş edilen tasarımın bugünkü modeli (resim ve değer için).</summary>
        public WatchModel BulkModel(BulkOrder o) =>
            o == null ? null : PreviewModel(SiteOpen(CraftSite.Fabrika) ? CraftSite.Fabrika : CraftSite.Atolye, o.parts, o.design);

        /// <summary>Teslime hazır saatler: depolarda, bu vitrinde ve şubelerde.</summary>
        public int BulkReady(BulkOrder o)
        {
            if (o == null) return 0;
            int n = o.packed.Count;
            foreach (var s in State.craftSites) foreach (var w in s.output) if (o.Matches(w)) n++;
            foreach (var w in State.inventory) if (o.Matches(w) && !IsInNegotiation(w)) n++;
            for (int i = 0; i < State.shops.Count; i++)
                if (i != State.activeShop) foreach (var w in State.shops[i].stock) if (o.Matches(w)) n++;
            return n;
        }

        /// <summary>Atölye ve fabrikada bu tasarımdan sırada bekleyenler.</summary>
        public int BulkQueued(BulkOrder o)
        {
            int n = 0;
            if (o == null) return 0;
            foreach (var s in State.craftSites)
                foreach (var q in s.queue)
                    if (SameParts(q.parts, o.parts)) n += q.Left;
            return n;
        }

        /// <summary>Hâlâ iş emri verilmesi gereken saat sayısı.</summary>
        public int BulkMissing(BulkOrder o) => o == null ? 0 : Math.Max(0, o.count - BulkReady(o) - BulkQueued(o));

        /// <summary>Siparişin yapılacağı yer: bu sınıfı yapabilen, kapasitesi en yüksek açık yer.</summary>
        public CraftSite BulkSite(BulkOrder o)
        {
            var model = BulkModel(o);
            var best = CraftSite.Atolye;
            int cap = -1;
            foreach (var s in State.craftSites)
            {
                if (!s.open || (model != null && !Crafting.CanMakeAt(s.Site, model.Tier)) || SiteCapacity(s.Site) <= cap) continue;
                cap = SiteCapacity(s.Site);
                best = s.Site;
            }
            return best;
        }

        /// <summary>Eksik saatlerin maliyeti (parça + işçilik).</summary>
        public CraftQuote BulkQuote(BulkOrder o) => Quote(BulkSite(o), o.parts, BulkMissing(o), true);

        /// <summary>Eksikler için iş emri: sıranın başına girer.</summary>
        public ActionResult OrderForBulk()
        {
            var o = ActiveBulk;
            if (o == null) return ActionResult.Fail("Süren bir toplu sipariş yok.");
            int missing = BulkMissing(o);
            if (missing <= 0) return ActionResult.Fail("Hepsi hazır ya da sırada.");
            return OrderCraft(BulkSite(o), o.parts, missing, true);
        }

        private void BulkMorning()
        {
            foreach (var o in State.bulkOrders)
            {
                if (o.Status == OrderStatus.Offered && o.offeredDay < State.day) { o.status = (int)OrderStatus.Declined; o.resultDay = State.day; }
                if (o.Status != OrderStatus.Accepted || State.day <= o.LastDay) continue;
                o.status = (int)OrderStatus.Failed;
                o.resultDay = State.day;
                if (o.packed.Count > 0) Site(BulkSite(o)).output.AddRange(o.packed); // yapılanlar sende kalır
                o.packed.Clear();
                long back = Math.Max(0, Math.Min(State.money, o.deposit));
                State.money -= back;
                State.today.other -= back;
                AddReputation(-BulkOrders.FailReputation);
                AddNews("TOPLU SİPARİŞ YETİŞMEDİ", o.company + " beklediği " + o.count + " saati alamadı. Kapora geri gitti (" + Money.Format(back) +
                                                   "), itibar -" + BulkOrders.FailReputation + ".", true, "box");
            }
            if (State.bulkOrders.Count > 6) State.bulkOrders.RemoveAll(o => o.Status != OrderStatus.Accepted && o.Status != OrderStatus.Offered && o.resultDay < State.day);

            int opened = 0;
            foreach (var s in State.craftSites) if (s.open && (opened == 0 || s.openedDay < opened)) opened = s.openedDay;
            if (opened == 0) return;
            var rng = Rng.For(State.seed, State.day, SaltBulk);
            if (State.nextBulkDay <= 0) State.nextBulkDay = Math.Max(State.day, opened + BulkOrders.AfterOpenDays) + rng.NextInt(0, 6);
            if (State.day < State.nextBulkDay || State.day < opened + BulkOrders.AfterOpenDays) return;
            if (ActiveBulk != null || MorningTaken || !rng.Chance(BulkOrders.DailyChance)) return;

            var designs = State.designs.FindAll(d => d.made > 0);
            if (designs.Count == 0) return;
            var design = designs[rng.NextInt(0, Math.Min(4, designs.Count))];
            var site = SiteOpen(CraftSite.Fabrika) ? CraftSite.Fabrika : CraftSite.Atolye;
            var model = PreviewModel(site, design.parts, design.name);
            if (model == null) return;

            int perDay = 0;
            foreach (var s in State.craftSites)
                if (s.open && Crafting.CanMakeAt(s.Site, model.Tier)) perDay += SiteCapacity(s.Site);
            if (perDay <= 0) return;
            int days = rng.NextInt(8, 12);
            int count = (int)Math.Round(perDay * (days - 1) * rng.NextRange(0.5, 0.75));
            count = Math.Max(BulkOrders.MinCount, Math.Min(BulkOrders.MaxCount, count));
            if (count >= 10) count = count / 5 * 5; // yuvarlak sayılar: 10, 15, 20...

            var order = new BulkOrder
            {
                status = (int)OrderStatus.Offered,
                offeredDay = State.day,
                days = days,
                company = rng.Pick(BulkOrders.Companies),
                female = rng.Chance(0.5),
                look = rng.NextInt(0, int.MaxValue),
                reason = rng.NextInt(0, BulkOrders.Reasons.Length),
                design = string.IsNullOrEmpty(design.name) ? "Model" : design.name,
                parts = (string[])design.parts.Clone(),
                count = count,
                unitPrice = Math.Max(20, Money.RoundNice(Catalog.MarketValue(model, WatchCondition.Sifir) * rng.NextRange(1.14, 1.28))),
                reputation = 5 + count / 5,
            };
            order.contact = Dialogue.Address(Dialogue.RandomName(rng, order.female), order.female, AddressStyle.Kibar);
            order.deposit = Money.RoundNice(order.Total * BulkOrders.DepositRate);
            State.bulkOrders.Add(order);
            State.nextBulkDay = State.day + rng.NextInt(BulkOrders.GapMin, BulkOrders.GapMax + 1);
        }

        public ActionResult AcceptBulk()
        {
            var o = BulkOffer;
            if (o == null) return ActionResult.Fail("Bekleyen bir şirket yok.");
            o.status = (int)OrderStatus.Accepted;
            State.money += o.deposit;
            State.today.other += o.deposit;
            foreach (var s in State.craftSites) Collect(s.output, o, o.packed); // depoda hazır olanlar koliye
            NotifyChanged();
            return ActionResult.Success("Anlaştınız! " + Money.Format(o.deposit) + " kapora kasada. " + o.days + " gün içinde " + o.count +
                                        " tane \"" + o.design + "\" hazır olsun.");
        }

        public ActionResult DeclineBulk()
        {
            var o = BulkOffer;
            if (o == null) return ActionResult.Fail("Bekleyen bir şirket yok.");
            o.status = (int)OrderStatus.Declined;
            o.resultDay = State.day;
            NotifyChanged();
            return ActionResult.Success(o.contact + " teşekkür edip ayrıldı.");
        }

        /// <summary>Hepsi hazırsa teslim et: kurye depolardan ve vitrinlerden toplar.</summary>
        public ActionResult DeliverBulk()
        {
            var hours = CheckBusinessHours();
            if (!hours.Ok) return hours;
            var o = ActiveBulk;
            if (o == null) return ActionResult.Fail("Süren bir toplu sipariş yok.");
            int ready = BulkReady(o);
            if (ready < o.count) return ActionResult.Fail("Henüz hazır değil: " + ready + " / " + o.count + ".");

            var given = new List<WatchItem>(o.packed);
            o.packed.Clear();
            foreach (var s in State.craftSites) Collect(s.output, o, given);
            for (int i = 0; i < State.shops.Count; i++) if (i != State.activeShop) Collect(State.shops[i].stock, o, given);
            Collect(State.inventory, o, given);

            long cost = 0;
            foreach (var w in given) cost += w.purchasePrice;
            State.money += o.Remaining;
            State.today.other -= o.deposit;  // kapora satışa sayılır
            State.today.sold += given.Count;
            State.today.revenue += o.Total;
            State.today.profit += o.Total - cost;
            State.stats.watchesSold += given.Count;
            State.stats.totalRevenue += o.Total;
            State.stats.totalProfit += o.Total - cost;
            State.stats.bulkDelivered++;
            Garnish(o.Remaining);
            State.craftSold += given.Count;
            int fame = 2 + given.Count / 5; // herkesin kolunda aynı saat: marka duyulur
            State.craftFame = Math.Min(Crafting.MaxFame, State.craftFame + fame);
            AddReputation(o.reputation);
            o.status = (int)OrderStatus.Delivered;
            o.resultDay = State.day;
            NotifyChanged();
            return ActionResult.Success(o.company + " " + given.Count + " saati teslim aldı: " + Money.Format(o.Remaining) +
                                        " daha ödendi (kâr " + Money.FormatSigned(o.Total - cost) + "). İtibar +" + o.reputation + ", marka +" + fame + ".");
        }

        private void Collect(List<WatchItem> from, BulkOrder o, List<WatchItem> into)
        {
            for (int i = from.Count - 1; i >= 0 && into.Count < o.count; i--)
            {
                if (!o.Matches(from[i]) || IsInNegotiation(from[i])) continue;
                into.Add(from[i]);
                from.RemoveAt(i);
            }
        }
    }
}
