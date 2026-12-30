using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    // Sarı Site: dükkân kiralama / satın alma, ev sahibi, elemanlar, şube aramaları ve temizlik.
    public sealed partial class ShopGame
    {
        // =====================================================================
        //  İlanlar
        // =====================================================================

        public ShopListing ListingFor(District d) => Property.Listing(State.seed, State.day, d);

        /// <summary>Sarı Site'de duran dükkân ilanları (henüz sende olmayan semtler).</summary>
        public List<ShopListing> ShopListings
        {
            get
            {
                var list = new List<ShopListing>();
                foreach (var d in Districts.All)
                    if (!Owns(d.Id)) list.Add(ListingFor(d));
                return list;
            }
        }

        public long RentCost(District d) => Property.DepositFor(d);

        /// <summary>Sarı Site'den dükkân kirala: depozito peşin, kira her pazar akşamı.</summary>
        public ActionResult RentShop(string districtId)
        {
            var d = Districts.Get(districtId);
            var check = CanTakeShop(d);
            if (!check.Ok) return check;
            var listing = ListingFor(d);
            if (State.money < listing.Deposit)
                return ActionResult.Fail("Depozito için " + Money.Format(listing.Deposit) + " gerekli.");

            State.money -= listing.Deposit;
            State.today.invested += listing.Deposit;
            var shop = AddShop(d);
            shop.weeklyRent = listing.WeeklyRent;
            shop.deposit = listing.Deposit;
            shop.landlord = listing.Landlord;
            NotifyChanged();
            return ActionResult.Success(d.Name + " dükkânını kiraladın! Ev sahibi " + listing.Landlord +
                                        ", haftalık kira " + Money.Format(listing.WeeklyRent) + "." + SecurityNote(d));
        }

        /// <summary>Sarı Site'den dükkânı satın al: kira yok, kimse seni çıkaramaz.</summary>
        public ActionResult BuyShop(string districtId)
        {
            var d = Districts.Get(districtId);
            var check = CanTakeShop(d);
            if (!check.Ok) return check;
            var listing = ListingFor(d);
            if (State.money < listing.BuyPrice)
                return ActionResult.Fail("Satın almak için " + Money.Format(listing.BuyPrice) + " gerekli.");

            State.money -= listing.BuyPrice;
            State.today.invested += listing.BuyPrice;
            var shop = AddShop(d);
            shop.owned = true;
            shop.weeklyRent = 0;
            shop.landlord = listing.Landlord;
            NotifyChanged();
            return ActionResult.Success(d.Name + " dükkânı artık senin malın! Kira derdi bitti." + SecurityNote(d));
        }

        /// <summary>Eski adıyla: dükkânı kirala.</summary>
        public ActionResult OpenNewShop(string districtId) => RentShop(districtId);

        private ActionResult CanTakeShop(District d)
        {
            if (d == null) return ActionResult.Fail("Böyle bir semt yok.");
            if (Owns(d.Id)) return ActionResult.Fail("Bu semtte zaten dükkânın var.");
            if (State.reputation < d.RequiredReputation)
                return ActionResult.Fail("İtibarın yetmiyor (" + d.RequiredReputation + " gerekli).");
            return ActionResult.Success();
        }

        private ShopState AddShop(District d)
        {
            var shop = new ShopState { districtId = d.Id, openedDay = State.day, leaseDay = State.day };
            shop.Normalize(); // lüks semtte güvenlik hazır gelir
            State.shops.Add(shop);
            return shop;
        }

        private static string SecurityNote(District d)
        {
            return d.BuiltInSecurity > 0
                ? " Binada güvenlik hazır: premium" + (d.BuiltInSecurity >= 2 ? " ve lüks" : "") + " müşteriler hemen gelir."
                : "";
        }

        /// <summary>Kiradaki dükkânı ev sahibinden satın al (depozito fiyattan düşülür).</summary>
        public ActionResult BuyOutShop(int shopIndex)
        {
            if (shopIndex < 0 || shopIndex >= State.shops.Count) return ActionResult.Fail("Böyle bir dükkân yok.");
            var shop = State.shops[shopIndex];
            if (shop.owned) return ActionResult.Fail("Bu dükkân zaten senin.");
            long price = Property.BuyOutPrice(State.seed, State.day, shop);
            if (State.money < price) return ActionResult.Fail("Ev sahibi " + Money.Format(price) + " istiyor.");
            State.money -= price;
            State.today.invested += price;
            shop.owned = true;
            shop.weeklyRent = 0;
            shop.deposit = 0;
            shop.hikeRent = 0;
            bool wasEvicting = shop.evictionDay > 0;
            shop.evictionDay = 0;
            NotifyChanged();
            return ActionResult.Success(shop.landlord + " tapuyu verdi: " + shop.District.Name + " dükkânı artık senin!" +
                                        (wasEvicting ? " Tahliye ihtarı da çöpe gitti." : ""));
        }

        /// <summary>
        /// Çalışmadığın bir dükkânı kapat (kiralıksa bırakırsın, tapuluysa satarsın): depozito, mülk bedeli ve eşyaların
        /// bir kısmı geri gelir, o dükkânın kirası biter. Günün her saatinde olur; bugün çalıştığın dükkân kapatılamaz.
        /// </summary>
        public ActionResult LeaveShop(int shopIndex)
        {
            if (shopIndex < 0 || shopIndex >= State.shops.Count) return ActionResult.Fail("Böyle bir dükkân yok.");
            if (State.shops.Count < 2) return ActionResult.Fail("Tek dükkânını kapatamazsın.");
            if (shopIndex == State.activeShop)
                return ActionResult.Fail("Bugün bu dükkândasın: önce başka dükkâna geç (ya da oraya taşın).");
            var shop = State.shops[shopIndex];
            string staff;
            long back = CloseShop(shopIndex, out staff);
            NotifyChanged();
            return ActionResult.Success(shop.District.Name + " dükkânını " + (shop.owned ? "sattın" : "kapattın, kirası bitti") +
                                        ". Kasaya " + Money.Format(back) + " girdi." + staff);
        }

        /// <summary>
        /// Başka dükkânına taşın: bugünden orada çalışırsın ve şu an çalıştığın dükkân kapanır (kirası biter,
        /// depozito ve eşyaların bir kısmı geri gelir). Yalnız sabah.
        /// </summary>
        public ActionResult MoveToShop(int shopIndex)
        {
            if (shopIndex < 0 || shopIndex >= State.shops.Count) return ActionResult.Fail("Böyle bir dükkân yok.");
            if (shopIndex == State.activeShop) return ActionResult.Fail("Zaten bu dükkândasın.");
            if (Phase != DayPhase.Morning) return ActionResult.Fail("Taşınmak için sabahı beklemelisin.");
            var old = ActiveShop;
            var target = State.shops[shopIndex];
            var switched = SwitchActiveShop(shopIndex);
            if (!switched.Ok) return switched;
            string staff;
            long back = CloseShop(State.shops.IndexOf(old), out staff);
            NotifyChanged();
            string message = target.District.Name + " dükkânına taşındın! " + old.District.Name + " dükkânını " +
                             (old.owned ? "sattın" : "kapattın") + ", kasaya " + Money.Format(back) + " girdi." + staff;
            if (State.inventory.Count > DisplayCapacity) message += " Saatler vitrine sığmadı, önce biraz sat.";
            return ActionResult.Success(message);
        }

        /// <summary>Dükkân kapanırsa kasaya ne geri gelir (depozito + mülkün %85'i + eşyaların iadesi).</summary>
        public long CloseRefund(ShopState shop)
        {
            var d = shop.District;
            long back = shop.deposit;
            if (shop.owned) back += Money.RoundNice(ListingFor(d).BuyPrice * Property.SellBackShare); // mülkü satarsın
            foreach (string id in shop.furniture)
            {
                var def = Furniture.Get(id);
                if (def != null) back += Money.RoundNice(Furniture.Cost(def) * Property.FurnitureRefund);
            }
            foreach (string id in shop.goods) back += Money.RoundNice(RoomGoods.Cost(RoomGoods.Get(id), d) * Property.FurnitureRefund);
            return back;
        }

        /// <summary>Kimse çalışmayan (sen orada değilsin, tezgâhtar yok) ama kirası işleyen dükkân: boşuna para yer.</summary>
        public bool IdleRentedShop(ShopState shop) => shop != ActiveShop && !shop.owned && TellerOf(shop) == null;

        /// <summary>
        /// Dükkânı kapatır; geri gelen parayı döndürür. Temizlikçi, temizlikçisi olmayan aktif dükkâna geçer;
        /// tezgâhtar boşta kalır (maaşı sürer). staff: elemanlara ne olduğunu anlatan cümle.
        /// </summary>
        private long CloseShop(int shopIndex, out string staff)
        {
            var shop = State.shops[shopIndex];
            bool wasActive = shopIndex == State.activeShop;
            long back = CloseRefund(shop);
            State.money += back;
            State.today.other += back;
            State.calls.RemoveAll(c => c.shop == shop.districtId && c.Status == CallStatus.Pending);
            var active = ActiveShop;
            State.shops.RemoveAt(shopIndex);
            int idx = State.shops.IndexOf(active);
            State.activeShop = idx >= 0 ? idx : 0;

            staff = "";
            var here = ActiveShop;
            // Kapanan dükkânın saatleri kamyonetle bugünkü dükkâna taşınır.
            int moved;
            if (wasActive)
            {
                moved = State.inventory.Count;
                if (here.stock != null) State.inventory.AddRange(here.stock);
                here.stock = new List<WatchItem>();
            }
            else
            {
                moved = shop.stock != null ? shop.stock.Count : 0;
                if (moved > 0) State.inventory.AddRange(shop.stock);
                shop.stock = new List<WatchItem>();
            }
            if (moved > 0) staff += " Vitrindeki " + moved + " saat " + here.District.Name + " dükkânına taşındı.";
            int jobs = MoveServiceJobs(shop.districtId, here.districtId);
            if (jobs > 0) staff += " Servis rafındaki " + jobs + " müşteri saati de oraya taşındı; sahipleri oraya gelecek.";
            foreach (var e in State.employees)
            {
                if (e.shop != shop.districtId) continue;
                if (!e.IsTeller && here != null && CleanerOf(here) == null)
                {
                    e.shop = here.districtId;
                    staff += " Temizlikçin " + e.name + " artık " + here.District.Name + " dükkânında.";
                }
                else
                {
                    e.shop = null;
                    staff += " " + e.name + " boşta kaldı (maaşı sürüyor: Sarı Site'den başka şubeye gönder ya da yollarınızı ayırın).";
                }
            }
            return back;
        }

        // =====================================================================
        //  Kira ve ev sahibi
        // =====================================================================

        public long TotalWeeklyRent
        {
            get
            {
                long sum = 0;
                foreach (var shop in State.shops) if (!shop.owned) sum += shop.weeklyRent;
                return sum;
            }
        }

        /// <summary>Eski arayüz için: haftalık kiranın günlük karşılığı.</summary>
        public long TotalDailyRent => Money.RoundNice(TotalWeeklyRent / 7.0);

        public int DaysToRent => 6 - DayEvents.WeekdayIndex(State.day);

        /// <summary>Bu pazar ödenecek kira (bu hafta kiralanan dükkân, kiraladığın günden itibaren öder).</summary>
        public long RentDueOf(ShopState shop)
        {
            if (shop.owned) return 0;
            long rent = shop.hikeRent > 0 ? shop.hikeRent : shop.weeklyRent;
            int weekStart = State.day - DayEvents.WeekdayIndex(State.day);
            int days = Math.Min(7, Math.Max(1, State.day - Math.Max(weekStart, shop.leaseDay) + 1 + DaysToRent));
            return days >= 7 ? rent : Money.RoundNice(rent * days / 7.0);
        }

        public long RentDueThisWeek
        {
            get
            {
                long sum = 0;
                foreach (var shop in State.shops) sum += RentDueOf(shop);
                return sum;
            }
        }

        /// <summary>Ev sahibinin zam isteğini kabul et.</summary>
        public ActionResult AcceptHike(int shopIndex)
        {
            if (shopIndex < 0 || shopIndex >= State.shops.Count) return ActionResult.Fail("Böyle bir dükkân yok.");
            var shop = State.shops[shopIndex];
            if (shop.hikeRent <= 0) return ActionResult.Fail("Zam isteği yok.");
            shop.weeklyRent = shop.hikeRent;
            shop.hikeRent = 0;
            NotifyChanged();
            return ActionResult.Success(shop.landlord + " memnun. Yeni haftalık kira " + Money.Format(shop.weeklyRent) + ".");
        }

        /// <summary>Zammı reddet: ev sahibi ya yumuşar ya da tahliye ihtarı çeker.</summary>
        public ActionResult RejectHike(int shopIndex)
        {
            if (shopIndex < 0 || shopIndex >= State.shops.Count) return ActionResult.Fail("Böyle bir dükkân yok.");
            var shop = State.shops[shopIndex];
            if (shop.hikeRent <= 0) return ActionResult.Fail("Zam isteği yok.");
            var rng = Rng.For(State.seed, State.day, Property.SaltWeekly + 100 + shopIndex);
            shop.hikeRent = 0;
            if (State.shops.Count < 2 || rng.Chance(0.5))
            {
                shop.weeklyRent = Money.RoundNice(shop.weeklyRent * (1 + Property.HikeSoftened));
                NotifyChanged();
                return ActionResult.Success(shop.landlord + " biraz söylendi ama yumuşadı: sadece %5 zam. Yeni kira " +
                                            Money.Format(shop.weeklyRent) + ".");
            }
            shop.evictionDay = State.day + Property.NoticeDays;
            AddNews("TAHLİYE İHTARI", shop.landlord + " zammı kabul etmediğin için " + shop.District.Name +
                                      " dükkânını " + Property.NoticeDays + " gün içinde boşaltmanı istiyor. Dükkânı satın alırsan kurtulursun.",
                true, "key");
            NotifyChanged();
            return ActionResult.Fail(shop.landlord + " çok kızdı: " + Property.NoticeDays + " gün içinde dükkânı boşalt dedi! " +
                                     "Dükkânı satın alırsan kurtulursun.");
        }

        /// <summary>Pazartesi sabahı: kiralar artar, ev sahipleri zam / tahliye ister, tahliyeler gerçekleşir.</summary>
        private void WeeklyLandlords()
        {
            // Süresi dolan tahliyeler (her sabah bakılır).
            for (int i = State.shops.Count - 1; i >= 0; i--)
            {
                var shop = State.shops[i];
                if (shop.evictionDay <= 0 || State.day < shop.evictionDay) continue;
                if (shop.owned || State.shops.Count < 2) { shop.evictionDay = 0; continue; }
                string name = shop.District.Name, lord = shop.landlord;
                string staff;
                long back = CloseShop(i, out staff);
                AddNews("DÜKKÂNDAN ÇIKARILDIN!", lord + " " + name + " dükkânını boşalttırdı. Depozito ve eşyalardan " +
                                                Money.Format(back) + " geri aldın." + staff, true, "key");
            }

            if (!Property.IsMonday(State.day) || State.day <= 1) return;
            for (int i = 0; i < State.shops.Count; i++)
            {
                var shop = State.shops[i];
                if (shop.owned) continue;
                var rng = Rng.For(State.seed, State.day, Property.SaltWeekly + i);
                shop.weeklyRent = Money.RoundNice(shop.weeklyRent * (1 + rng.NextRange(Property.WeeklyRaiseMin, Property.WeeklyRaiseMax)));
                int weeks = (State.day - shop.leaseDay) / 7;
                if (shop.hikeRent > 0 || shop.evictionDay > 0) continue;
                if (weeks >= 2 && rng.Chance(Property.HikeChance))
                {
                    shop.hikeRent = Money.RoundNice(shop.weeklyRent * (1 + rng.NextRange(Property.HikeMin, Property.HikeMax)));
                    AddNews("EV SAHİBİ ZAM İSTİYOR", shop.landlord + " " + shop.District.Name + " dükkânı için haftalık " +
                                                     Money.Format(shop.hikeRent) + " istiyor. Pazara kadar cevap vermezsen kabul etmiş sayılırsın.",
                        true, "key");
                }
                else if (weeks >= Property.EvictionMinWeeks && State.shops.Count >= 2 && rng.Chance(Property.EvictionChance))
                {
                    shop.evictionDay = State.day + Property.NoticeDays;
                    AddNews("TAHLİYE İHTARI", shop.landlord + ": \"Dükkânı oğluma vereceğim.\" " + shop.District.Name +
                                              " dükkânını " + Property.NoticeDays + " gün içinde boşaltman gerekiyor. Satın alırsan kalırsın.",
                        true, "key");
                }
            }
        }

        // =====================================================================
        //  Elemanlar
        // =====================================================================

        /// <summary>Bu haftanın iş ilanları (Sarı Site).</summary>
        public List<Employee> Candidates
        {
            get
            {
                int week = Property.WeekOf(State.day);
                if (State.candidatesWeek != week)
                {
                    State.candidatesWeek = week;
                    State.candidates = Property.Candidates(State.seed, State.day, ref State.nextEmployeeId);
                }
                return State.candidates;
            }
        }

        public Employee TellerOf(ShopState shop) =>
            State.employees.Find(e => e.shop == shop.districtId && e.IsTeller);

        public Employee CleanerOf(ShopState shop) =>
            State.employees.Find(e => e.shop == shop.districtId && !e.IsTeller);

        public Employee FindEmployee(int id) => State.employees.Find(e => e.id == id);

        /// <summary>Elemanın şu anki (ya da ilk dükkândaki) günlük maaşı.</summary>
        public long WageOf(Employee e)
        {
            var shop = string.IsNullOrEmpty(e.shop) ? null : State.shops.Find(s => s.districtId == e.shop);
            return Property.Wage(e, shop != null ? shop.District : ActiveDistrict);
        }

        public long WageAt(Employee e, ShopState shop) => Property.Wage(e, shop.District);

        public long TotalWages
        {
            get
            {
                long sum = 0;
                foreach (var e in State.employees) sum += WageOf(e);
                return sum;
            }
        }

        /// <summary>İlandaki elemanı bir dükkâna işe al (o dükkândaki aynı görevdeki eleman boşa çıkar).</summary>
        public ActionResult Hire(int candidateId, int shopIndex)
        {
            var c = Candidates.Find(e => e.id == candidateId);
            if (c == null) return ActionResult.Fail("Bu ilan kalkmış.");
            if (shopIndex < 0 || shopIndex >= State.shops.Count) return ActionResult.Fail("Böyle bir dükkân yok.");
            var shop = State.shops[shopIndex];
            State.candidates.Remove(c);
            c.hiredDay = State.day;
            State.employees.Add(c);
            string replaced = Assign(c, shop);
            NotifyChanged();
            return ActionResult.Success(c.name + " " + shop.District.Name + " dükkânında " + Property.RoleName(c.Role).ToLowerInvariant() +
                                        " olarak başladı. Günlük " + Money.Format(WageOf(c)) + "." + replaced);
        }

        /// <summary>Elemanı başka dükkâna gönder.</summary>
        public ActionResult Transfer(int employeeId, int shopIndex)
        {
            var e = FindEmployee(employeeId);
            if (e == null) return ActionResult.Fail("Böyle bir eleman yok.");
            if (shopIndex < 0 || shopIndex >= State.shops.Count) return ActionResult.Fail("Böyle bir dükkân yok.");
            var shop = State.shops[shopIndex];
            if (e.shop == shop.districtId) return ActionResult.Success();
            string replaced = Assign(e, shop);
            NotifyChanged();
            return ActionResult.Success(e.name + " artık " + shop.District.Name + " dükkânında." + replaced);
        }

        private string Assign(Employee e, ShopState shop)
        {
            var old = e.IsTeller ? TellerOf(shop) : CleanerOf(shop);
            if (e.IsTeller && old != e) shop.branchDays = 0; // yeni tezgâhtar: şubenin ortalaması baştan hesaplanır
            e.shop = shop.districtId;
            if (old == null || old == e) return "";
            old.shop = null;
            return " " + old.name + " boşta kaldı.";
        }

        public ActionResult Fire(int employeeId)
        {
            var e = FindEmployee(employeeId);
            if (e == null) return ActionResult.Fail("Böyle bir eleman yok.");
            State.employees.Remove(e);
            State.calls.RemoveAll(c => c.employeeId == e.id && c.Status == CallStatus.Pending);
            NotifyChanged();
            return ActionResult.Success(e.name + " ile yollarınızı ayırdınız.");
        }

        /// <summary>Şube bugün açık mı? (Sen oradaysan ya da tezgâhtar varsa.)</summary>
        public bool BranchOpen(ShopState shop) => shop == ActiveShop || TellerOf(shop) != null;

        // =====================================================================
        //  Şube aramaları (ayrıntılar: ShopGame.Branches.cs)
        // =====================================================================

        /// <summary>Bugün çalan, henüz cevap verilmemiş şube araması (aktif dükkânda sırası geldiyse).</summary>
        public BranchCall IncomingCall =>
            Phase == DayPhase.Open
                ? State.calls.Find(c => c.day == State.day && c.Status == CallStatus.Pending && c.atCustomer <= State.customerIndex)
                : null;

        public List<BranchCall> TodayCalls => State.calls.FindAll(c => c.day == State.day);

        public Employee CallerOf(BranchCall c) => FindEmployee(c.employeeId);

        // =====================================================================
        //  Temizlik
        // =====================================================================

        public int ActiveDirt => ActiveShop.dirt;

        /// <summary>Temizlik mini oyununun sonucu (0..1: silinen kir oranı).</summary>
        public ActionResult Clean(double score)
        {
            if (_current != null && _current.IsOpen) return ActionResult.Fail("Müşteri varken temizlik olmaz.");
            if (ActiveShop.dirt <= 0) return ActionResult.Fail("Dükkân zaten pırıl pırıl.");
            score = Math.Max(0, Math.Min(1, score));
            int before = ActiveShop.dirt;
            ActiveShop.dirt = Property.ClampDirt((int)Math.Round(before * (1 - score)));
            NotifyChanged();
            return ActionResult.Success("Dükkân " + Property.DirtName(ActiveShop.dirt).ToLowerInvariant() +
                                        " oldu (kir %" + before + " → %" + ActiveShop.dirt + ").");
        }
    }
}
