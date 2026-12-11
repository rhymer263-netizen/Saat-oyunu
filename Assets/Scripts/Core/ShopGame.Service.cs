using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Servis tezgâhı: müşteri kendi saatini bakıma bırakır (ücret pazarlıkla), saat servis rafında bekler, sen
    /// mini oyunlarla (ya da ustaya vererek) işi bitirirsin. Söz verilen gün müşteri gelir: hazırsa ücreti öder (iyi
    /// işe bahşiş), değilse söylenir. Teslimden sonra "yenisine bakar mısınız?" diye yeni saat önerebilirsin.
    /// </summary>
    public sealed partial class ShopGame
    {
        private const int SaltServiceBase = 12000;
        private const int SaltServiceDeal = 12500;
        private const int SaltServicePickup = 13000;
        private const int SaltServiceUpsell = 13500;
        private const int SaltUpsellBuyer = 15000;
        private const int SaltUpsellBrowse = 15500;

        // =====================================================================
        //  Servis rafı
        // =====================================================================

        /// <summary>Bir dükkânın servis rafı kaç saat alır (saatçi tezgâhı rafı büyütür).</summary>
        public int ServiceCapacity => Services.Capacity(HasTool("saatci_tezgahi"));

        /// <summary>Bu dükkânın servis rafındaki işler (teslim gününe göre sıralı).</summary>
        public List<ServiceJob> ServiceJobsAt(ShopState shop)
        {
            var list = shop == null ? new List<ServiceJob>() : State.serviceJobs.FindAll(j => j.shop == shop.districtId);
            list.Sort((a, b) => a.dueDay != b.dueDay ? a.dueDay.CompareTo(b.dueDay) : a.id.CompareTo(b.id));
            return list;
        }

        /// <summary>Bugün çalıştığın dükkânın servis rafı.</summary>
        public List<ServiceJob> ServiceShelf => ServiceJobsAt(ActiveShop);

        public int ServiceShelfFree => Math.Max(0, ServiceCapacity - ServiceShelf.Count);

        public ServiceJob FindServiceJob(int jobId) => State.serviceJobs.Find(j => j.id == jobId);

        /// <summary>Bu saat bugünkü dükkânın servis rafındaki bir müşteri saati mi? (değilse null)</summary>
        public ServiceJob ServiceJobOf(int watchId)
        {
            string here = ActiveShop.districtId;
            return State.serviceJobs.Find(j => j.shop == here && j.watch != null && j.watch.id == watchId);
        }

        /// <summary>
        /// Atölyede üstünde çalışılabilecek saat: vitrindeki saatler, bugünkü dükkânın servis rafındaki müşteri saatleri
        /// ve (eline geçtiyse) dedenin saati.
        /// </summary>
        public WatchItem FindWorkbenchWatch(int watchId)
        {
            var w = FindWatch(watchId);
            if (w != null) return w;
            var job = ServiceJobOf(watchId);
            if (job != null) return job.watch;
            if (State.heirloom != null && State.heirloom.id == watchId) return State.heirloom;
            return null;
        }

        /// <summary>Bu saat bir müşterinin servis saati ya da dedenin saati mi (vitrindeki satılık saat değil)?</summary>
        public bool IsWorkbenchOnly(int watchId) => FindWatch(watchId) == null && FindWorkbenchWatch(watchId) != null;

        /// <summary>Bugün gelecek (ya da daha önce gelip ertelenen) servis müşterisi sayısı (bu dükkânda).</summary>
        public int ServicePickupsToday =>
            State.serviceJobs.FindAll(j => j.shop == ActiveShop.districtId && j.dueDay <= State.day).Count;

        /// <summary>Bugün teslim günü gelmiş ama işi bitmemiş saatler (bu dükkânda).</summary>
        public List<ServiceJob> ServiceDueNotReady =>
            State.serviceJobs.FindAll(j => j.shop == ActiveShop.districtId && j.dueDay <= State.day && !j.Ready);

        /// <summary>Başka dükkânlarda (sen orada değilken) bekleyen servis işi var mı?</summary>
        public int ServiceJobsElsewhere => State.serviceJobs.FindAll(j => j.shop != ActiveShop.districtId).Count;

        // =====================================================================
        //  Müşteri: saatini bakıma bırakmaya gelir
        // =====================================================================

        /// <summary>Bu sıradaki müşteri saatini bakıma mı getiriyor?</summary>
        private bool WantsService(int index)
        {
            if (State.day < Services.FirstDay || ServiceShelfFree <= 0) return false;
            double chance = Services.Chance;
            if (TodayWeather == Weather.Yagmurlu) chance += Services.RainBonus;
            double avg = TodayCustomerAverage;
            if (avg < Services.QuietBelow) chance += Services.QuietBonus * (Services.QuietBelow - avg) / Services.QuietBelow;
            return Rng.For(State.seed, State.day, SaltServiceBase + index).Chance(chance);
        }

        /// <summary>Saatini bakıma getiren müşteri: ücreti pazarlıkla belirlenir (o az verir, sen tarifene doğru istersin).</summary>
        private Negotiation CreateServiceDeal(Customer customer, ShopState shop)
        {
            var rng = Rng.For(State.seed, State.day, SaltServiceDeal + customer.Index);
            int work = Services.RollWork(rng, CanDoRepair);
            if (work == 0) return null;
            var model = rng.Pick(Catalog.ModelsOfTier(customer.Tier));
            var condition = (WatchCondition)rng.WeightedIndex(Services.ConditionWeights);
            int due = Services.RollDueDays(rng, work);

            long fair = Services.FairFee(work, model);
            long tariff = Services.Tariff(fair);
            var persona = Personas.Get(customer.Persona);
            double willingness = rng.NextRange(Services.ReserveMin, Services.ReserveMax) + persona.Willingness
                                 + Furniture.Total(shop, FurnitureEffect.SellPrice);
            if (customer.LikesYou) willingness += Regulars.GoodWillingness;
            else if (customer.HatesYou) willingness += Regulars.BadWillingness;
            long reservation = Math.Max(Money.StepFor(fair), Money.RoundNice(fair * willingness));
            long ceiling = Math.Min(reservation, tariff);
            bool haggler = rng.Chance(0.65);
            long offer = ceiling >= tariff && !haggler ? tariff : Money.RoundNice(ceiling * rng.NextRange(0.7, 0.9));
            if (offer > ceiling || offer <= 0) offer = ceiling;
            int patience = rng.NextInt(4, 8) + FurniturePatience(shop) + Calendar.WeatherPatience(TodayWeather) + RegularPatience(customer)
                           + Property.DirtPatience(shop.dirt);
            patience = Math.Max(2, patience);

            customer.Kind = CustomerKind.Service;
            customer.Watch = new WatchItem
            {
                modelId = model.Id,
                condition = (int)condition,
                defects = work,
                acquiredDay = State.day,
                serial = Fakes.MakeSerial(model, rng),
            };
            customer.MarketValue = fair;

            var n = NewDeal(customer, rng, offer, ceiling, patience, tariff);
            n.Service = new ServiceVisit
            {
                Work = work,
                DueDays = due,
                MasterCost = Services.MasterCost(work, model),
                SelfCost = Services.SelfCost(work, model),
            };
            n.Line = RegularGreeting(customer, rng) + Services.Opening(n.Talk, work, offer, model.FullName, State.day + due, State.day);
            return n;
        }

        /// <summary>Ücrette anlaştınız: saat servis rafına girer, müşteri söz verilen gün gelip alır (ücreti o zaman öder).</summary>
        private ActionResult CloseService(Negotiation n, long price)
        {
            var v = n.Service;
            var c = n.Customer;
            if (ServiceShelfFree <= 0)
            {
                n.State = DealState.Left;
                n.Line = Services.GoodbyeLine(n.Talk);
                n.ResultText = "Servis rafında yer kalmadı, müşteri saatini başka yere götürdü.";
                Resolve(n);
                NotifyChanged();
                return ActionResult.Success();
            }

            var w = c.Watch;
            w.id = State.nextWatchId++;
            w.purchasePrice = 0; // servis masrafları buraya yazılır (bilgi için)
            w.listPrice = 0;
            var job = new ServiceJob
            {
                id = State.nextServiceId++,
                watch = w,
                work = v.Work,
                fee = price,
                dayIn = State.day,
                dueDay = State.day + Math.Max(1, v.DueDays),
                shop = ActiveShop.districtId,
                name = c.Name,
                female = c.Female,
                look = c.Look,
                tier = (int)c.Tier,
            };
            State.serviceJobs.Add(job);
            v.Job = job;
            n.State = DealState.Deal;
            n.FinalPrice = price;
            State.stats.servicesTaken++;
            State.today.serviceIn++;

            n.Line = Services.DropDealLine(n.Talk, job.dueDay, State.day);
            n.ResultText = c.Watch.Model.FullName + " servis rafına kondu: " + Services.WorkText(v.Work) + ". Teslim " +
                           Services.DueText(job.dueDay, State.day) + ", ücret " + Money.Format(price) + " (teslimde alınır).";
            AfterDeal(n, price);
            Resolve(n);
            NotifyChanged();
            return ActionResult.Success();
        }

        // =====================================================================
        //  Müşteri: saatini almaya gelir
        // =====================================================================

        /// <summary>
        /// Sabah: teslim günü gelmiş (ya da geçmiş) saatlerin sahipleri bugünün müşterileri arasına yerleşir; gün boyu
        /// aralıklarla gelirler.
        /// </summary>
        private void PlanServicePickups()
        {
            foreach (var j in State.serviceJobs) j.pickupSlot = -1;
            var due = State.serviceJobs.FindAll(j => j.shop == ActiveShop.districtId && j.dueDay <= State.day);
            if (due.Count == 0) return;
            due.Sort((a, b) => a.dueDay != b.dueDay ? a.dueDay.CompareTo(b.dueDay) : a.id.CompareTo(b.id));
            int total = State.customersToday + due.Count;
            State.customersToday = total;
            int prev = -1;
            for (int i = 0; i < due.Count; i++)
            {
                int slot = (int)((long)(i + 1) * total / (due.Count + 1));
                if (slot <= prev) slot = prev + 1;
                due[i].pickupDay = State.day;
                due[i].pickupSlot = slot;
                prev = slot;
            }
        }

        private ServiceJob PickupAt(int index) =>
            State.serviceJobs.Find(j => j.pickupDay == State.day && j.pickupSlot == index && j.shop == ActiveShop.districtId);

        private Negotiation CreatePickup(ServiceJob job, int index)
        {
            var rng = Rng.For(State.seed, State.day, SaltServicePickup + index);
            var customer = new Customer
            {
                Index = index,
                Kind = CustomerKind.Service,
                Name = job.name,
                Female = job.female,
                Look = job.look,
                Tier = (WatchTier)Math.Max(0, Math.Min(Catalog.TierCount - 1, job.tier)),
                Watch = job.watch,
                MarketValue = job.fee,
            };
            customer.Persona = Personas.Roll(job.look, job.female, job.tier, job.shop);
            int patience = Math.Max(1, Services.MaxDelays - job.delays + 1);
            var n = NewDeal(customer, rng, job.fee, job.fee, patience, job.fee);
            n.Service = new ServiceVisit
            {
                Pickup = true,
                Job = job,
                Work = job.work,
                MasterCost = Services.MasterCost(job.Remaining, job.Model),
                SelfCost = Services.SelfCost(job.Remaining, job.Model),
            };
            n.Line = Services.Greeting(n.Talk, job);
            return n;
        }

        private ActionResult CheckPickup(out Negotiation n)
        {
            n = _current;
            if (Phase != DayPhase.Open || n == null || !n.IsOpen || !n.IsPickup)
                return ActionResult.Fail("Saatini almaya gelen bir müşteri yok.");
            return ActionResult.Success();
        }

        /// <summary>Teslim edebilir misin? (Bütün istenen bakımlar bitmeli.)</summary>
        public bool CanDeliverService
        {
            get
            {
                var n = _current;
                return Phase == DayPhase.Open && n != null && n.IsOpen && n.IsPickup && !n.Service.Delivered && n.Service.Job.Ready;
            }
        }

        /// <summary>Saati teslim et: ücret (ve iyi işe bahşiş) kasaya girer; zamanında teslimde itibar artar.</summary>
        public ActionResult DeliverService()
        {
            var check = CheckPickup(out var n);
            if (!check.Ok) return check;
            var v = n.Service;
            var job = v.Job;
            if (v.Delivered) return ActionResult.Fail("Saat zaten teslim edildi.");
            if (!job.Ready)
                return ActionResult.Fail("Saat daha hazır değil: " + Repairs.Names(job.Remaining).ToLowerInvariant() + " kaldı.");

            long tip = job.watch.craft >= Services.TipCraft ? Math.Max(10, Money.RoundNice(job.fee * Services.TipShare)) : 0;
            long paid = job.fee + tip;
            State.money += paid;
            Garnish(paid);
            State.today.service += paid;
            State.today.serviceOut++;
            State.stats.servicesDone++;
            State.stats.serviceIncome += paid;
            State.serviceJobs.Remove(job);
            if (job.delays == 0) AddReputation(Services.OnTimeReputation);
            Regulars.Remember(State.regulars, n.Customer, job.shop, State.day, 1);

            // Müşteri tezgâhta kalır (yeni saat önerilebilir): oyun kapanıp açılsa da yine o gelsin.
            job.paid = paid;
            job.tip = tip;
            job.upsold = false;
            State.serviceCounter.Clear();
            State.serviceCounter.Add(job);
            MarkDelivered(n, job);

            // Vitrinde saat varsa "yenisine bakar mısınız?" denebilir; yoksa müşteri uğurlanır.
            if (State.inventory.Count == 0) FinishPickup(n);
            NotifyChanged();
            return ActionResult.Success(n.ResultText);
        }

        private void MarkDelivered(Negotiation n, ServiceJob job)
        {
            var v = n.Service;
            long tip = job.tip;
            bool onTime = job.delays == 0;
            v.Delivered = true;
            v.Paid = job.paid;
            v.Tip = tip;
            n.FinalPrice = job.paid;
            n.Line = Services.DeliveredLine(n.Talk, tip > 0);
            n.ResultText = job.Model.FullName + " teslim edildi: " + Money.Format(job.fee) + " servis ücreti" +
                           (tip > 0 ? " + " + Money.Format(tip) + " bahşiş" : "") +
                           (onTime ? ", itibar +" + Services.OnTimeReputation + "." : ".");
            if (job.watch.purchasePrice > 0)
                n.ResultText += " İşin maliyeti " + Money.Format(job.watch.purchasePrice) + ", kârın " +
                                Money.FormatSigned(job.paid - job.watch.purchasePrice) + ".";
        }

        private ServiceJob CounterAt(int index) =>
            State.serviceCounter.Find(j => j.pickupDay == State.day && j.pickupSlot == index && j.shop == ActiveShop.districtId);

        /// <summary>Kayıttan dönüş: saatini teslim almış (belki yeni saate bakan) müşteri aynen tezgâhtadır.</summary>
        private Negotiation RestoreCounter(ServiceJob job, int index)
        {
            var n = CreatePickup(job, index);
            MarkDelivered(n, job);
            if (!job.upsold) return n;
            n.Service.Offered = true;
            return UpsoldBrowser(n);
        }

        /// <summary>Teslimden sonra yeni saat önerilebilir mi (bir kez, vitrinde saat varsa)?</summary>
        public bool CanOfferNewWatch
        {
            get
            {
                var n = _current;
                return Phase == DayPhase.Open && n != null && n.IsOpen && n.IsPickup && n.Service.Delivered && !n.Service.Offered
                       && State.inventory.Count > 0;
            }
        }

        /// <summary>Yeni saat önerme ihtimali (arayüzde gösterilir).</summary>
        public double UpsellChance => _current != null && _current.IsPickup ? Services.UpsellChance(_current.Service.Job) : 0;

        /// <summary>
        /// "Bu saat eskimiş, yenisine bakar mısınız?" Müşteri razı olursa vitrinden saat göstermeni bekleyen kararsız
        /// alıcıya döner; olmazsa teşekkür edip gider.
        /// </summary>
        public ActionResult OfferNewWatch()
        {
            var check = CheckPickup(out var n);
            if (!check.Ok) return check;
            if (!CanOfferNewWatch) return ActionResult.Fail(n.Service.Delivered ? "Vitrinde gösterecek saat yok." : "Önce saatini teslim et.");
            var v = n.Service;
            v.Offered = true;
            var c = n.Customer;
            var rng = Rng.For(State.seed, State.day, SaltServiceUpsell + c.Index);
            if (!rng.Chance(Services.UpsellChance(v.Job)))
            {
                n.Line = Services.UpsellNoLine(n.Talk);
                FinishPickup(n);
                NotifyChanged();
                return ActionResult.Success();
            }

            State.stats.serviceUpsells++;
            v.Job.upsold = true; // kayıtta da kalsın
            _current = UpsoldBrowser(n);
            NotifyChanged();
            return ActionResult.Success("İkna ettin! Vitrinden bir saat göster.");
        }

        /// <summary>
        /// "Yenisine bakar mısınız?"a evet diyen müşteri kararsız alıcıya döner: bütçesi sınıfına göre, memnun ayrıldığı
        /// için biraz cömert. (Gün + sıradan deterministik: kayıttan dönünce aynı müşteri.)
        /// </summary>
        private Negotiation UpsoldBrowser(Negotiation n)
        {
            var c = n.Customer;
            var rng = Rng.For(State.seed, State.day, SaltUpsellBuyer + c.Index);
            string yes = Services.UpsellYesLine(rng);
            var persona = Personas.Get(c.Persona);
            c.Kind = CustomerKind.Buyer;
            c.Watch = null;
            c.MarketValue = 0;
            c.Budget = Money.RoundNice(Catalog.TypicalPrice(c.Tier) * rng.NextRange(0.8, 1.6) * ActiveDistrict.BudgetMultiplier * persona.Budget);
            double willingness = rng.NextRange(1.0, 1.25) + persona.Willingness + 0.05;
            bool haggler = rng.Chance(0.5);
            int patience = Math.Max(2, rng.NextInt(4, 8) + FurniturePatience(ActiveShop) + persona.Patience);
            var browse = Rng.For(State.seed, State.day, SaltUpsellBrowse + c.Index);
            var b = StartBrowsing(c, rng, browse, willingness, haggler, patience);
            b.Line = yes + " " + b.Line;
            return b;
        }

        /// <summary>Teslim ettikten sonra müşteriyi uğurla.</summary>
        public ActionResult SeeOffService()
        {
            var check = CheckPickup(out var n);
            if (!check.Ok) return check;
            if (!n.Service.Delivered) return ActionResult.Fail("Önce saatini teslim et ya da ne olacağını konuş.");
            n.Line = Services.GoodbyeLine(n.Talk);
            FinishPickup(n);
            NotifyChanged();
            return ActionResult.Success();
        }

        private void FinishPickup(Negotiation n)
        {
            n.State = DealState.Deal;
            Resolve(n);
        }

        /// <summary>Saat hazır değilse yarına kalabilir mi? (Müşteri en çok iki kez razı olur.)</summary>
        public bool CanPostponeService
        {
            get
            {
                var n = _current;
                return Phase == DayPhase.Open && n != null && n.IsOpen && n.IsPickup && !n.Service.Delivered && !n.Service.Job.Ready
                       && n.Service.Job.delays < Services.MaxDelays;
            }
        }

        /// <summary>"Yarına kalsın": müşteri söylenir (itibar -1), ücretten indirim ister, yarın yine gelir.</summary>
        public ActionResult PostponeService()
        {
            var check = CheckPickup(out var n);
            if (!check.Ok) return check;
            if (!CanPostponeService)
                return ActionResult.Fail(n.Service.Job.Ready ? "Saat hazır: teslim et!" : "Müşteri artık beklemiyor: saati ya hazır ya olduğu gibi ver.");
            var job = n.Service.Job;
            long before = job.fee;
            job.delays++;
            job.dueDay = State.day + 1;
            job.pickupSlot = -1;
            job.fee = Math.Max(Money.StepFor(before), Money.RoundNice(before * (1 - Services.LateDiscount)));
            AddReputation(-Services.LateReputation);
            n.State = DealState.Rejected;
            n.Line = Services.PostponeLine(n.Talk);
            n.ResultText = "Saat yarına kaldı. Müşteri söylendi ve ücreti " + Money.Format(before) + "'den " + Money.Format(job.fee) +
                           "'ye indirdi. İtibar -" + Services.LateReputation + ".";
            Resolve(n);
            NotifyChanged();
            return ActionResult.Success();
        }

        /// <summary>Saati olduğu gibi (işi bitmeden) geri ver: ücret alınmaz, müşteri kızgın gider (itibar -2).</summary>
        public ActionResult ReturnServiceUnfinished()
        {
            var check = CheckPickup(out var n);
            if (!check.Ok) return check;
            if (n.Service.Delivered) return ActionResult.Fail("Saat zaten teslim edildi.");
            var job = n.Service.Job;
            if (job.Ready) return ActionResult.Fail("Saat hazır: teslim et, ücretini al!");
            State.serviceJobs.Remove(job);
            AddReputation(-Services.ReturnReputation);
            Regulars.Remember(State.regulars, n.Customer, job.shop, State.day, -1);
            n.State = DealState.Left;
            n.Line = Services.ReturnLine(n.Talk);
            n.ResultText = "Saat işi bitmeden geri verildi: ücret yok. Müşteri kızgın gitti, itibar -" + Services.ReturnReputation + ".";
            if (job.watch.purchasePrice > 0) n.ResultText += " Harcadığın " + Money.Format(job.watch.purchasePrice) + " boşa gitti.";
            Resolve(n);
            NotifyChanged();
            return ActionResult.Success();
        }

        // =====================================================================
        //  Akşam: başka dükkânlardaki servis işleri
        // =====================================================================

        /// <summary>
        /// Gün sonu: bugün gelmesi gereken ama sırası gelmeden gün kapanan müşteriler söylenir. Başka dükkânlarda teslim günü
        /// gelen saatleri tezgâhtar teslim eder (iş bitmemişse ustaya yaptırır); tezgâhtar yoksa müşteri kapıyı kapalı
        /// bulur.
        /// </summary>
        private void ServiceEvening()
        {
            var report = State.today;
            foreach (var job in State.serviceJobs.ToArray())
            {
                if (job.shop == ActiveShop.districtId)
                {
                    if (job.pickupDay == State.day && job.pickupSlot >= State.customerIndex)
                    {
                        // Sırası gelmeden dükkânı kapattın: yarın yine gelir, biraz da kırılır.
                        job.delays++;
                        job.dueDay = State.day + 1;
                        job.pickupSlot = -1;
                        AddReputation(-Services.LateReputation);
                    }
                    continue;
                }
                if (job.dueDay > State.day) continue;

                int index = IndexOfShop(job.shop);
                var shop = index >= 0 ? State.shops[index] : null;
                var teller = shop != null ? TellerOf(shop) : null;
                if (teller != null)
                {
                    long cost = job.Ready ? 0 : Services.MasterCost(job.Remaining, job.Model);
                    job.watch.defects &= ~job.work;
                    State.money += job.fee - cost;
                    report.service += job.fee;
                    report.repairs += cost;
                    report.serviceOut++;
                    State.stats.servicesDone++;
                    State.stats.serviceIncome += job.fee;
                    State.serviceJobs.Remove(job);
                    shop.branchCash += job.fee - cost;
                    shop.branchProfit += job.fee - cost;
                    Log(shop.branchLog, "Servis: " + job.name + " saatini aldı (" + Money.Format(job.fee) + ")" +
                                        (cost > 0 ? ", bitmemiş işi ustaya yaptırdı (" + Money.Format(cost) + ")" : ""));
                    continue;
                }

                // Dükkân kapalı: müşteri kapıdan döner.
                job.delays++;
                job.dueDay = State.day + 1;
                job.pickupSlot = -1;
                AddReputation(-Services.LateReputation);
                string where = shop != null ? shop.District.Name : "eski";
                if (job.delays >= Services.MaxClosedVisits)
                {
                    State.serviceJobs.Remove(job);
                    AddReputation(-Services.ReturnReputation);
                    AddNews("SERVİS ŞİKÂYETİ", job.name + " saatini almak için " + where + " dükkânına " + job.delays +
                                               " kez geldi, hep kapalıydı. Sonunda komşu esnaftan anahtarı aldırıp saatini götürdü ve " +
                                               "herkese anlattı. Ücret yok, itibar -" + (Services.ReturnReputation + Services.LateReputation) + ".",
                        true, "warning");
                }
                else
                {
                    AddNews("DÜKKÂN KAPALIYDI", job.name + " bakımdaki saatini almaya " + where + " dükkânına geldi, kapıyı kapalı buldu. " +
                                                "Orada tezgâhtarın yok! İtibar -" + Services.LateReputation + ".", true, "warning");
                }
            }
        }

        /// <summary>Kapanan dükkânın servis rafı bugünkü dükkâna taşınır (müşteriler oraya gelir).</summary>
        private int MoveServiceJobs(string fromDistrict, string toDistrict)
        {
            int moved = 0;
            foreach (var j in State.serviceJobs)
            {
                if (j.shop != fromDistrict) continue;
                j.shop = toDistrict;
                j.pickupSlot = -1;
                moved++;
            }
            return moved;
        }
    }
}
