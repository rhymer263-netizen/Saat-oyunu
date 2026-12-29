using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>Saatgram'dan mesajla alım satım (bkz. <see cref="SocialTrade"/>).</summary>
    public sealed partial class ShopGame
    {
        private const int SaltSocialBuyer = 18000;
        private const int SaltSocialListing = 18001;
        private const int SaltSocialTalk = 600_000; // + mesajlaşma kimliği * 32 + mesaj sayısı

        /// <summary>Mesaj kutusu: süren ve son biten konuşmalar (yeniden eskiye).</summary>
        public List<SocialDeal> SocialInbox
        {
            get
            {
                var list = State.socialDeals.FindAll(d => d.Status != SocialDealStatus.Listed && d.messages.Count > 0);
                list.Sort((a, b) => b.id.CompareTo(a.id));
                return list;
            }
        }

        /// <summary>Akıştaki satılık gönderi (yoksa null).</summary>
        public SocialDeal SocialListing => State.socialDeals.Find(d => d.IsBuy && d.Status == SocialDealStatus.Listed);

        public SocialDeal FindSocialDeal(int id) => State.socialDeals.Find(d => d.id == id);

        /// <summary>Okunmamış mesajlar.</summary>
        public int SocialUnread => State.socialDeals.FindAll(d => !d.seen && d.Status != SocialDealStatus.Listed && d.messages.Count > 0).Count;

        public void MarkSocialSeen(SocialDeal d)
        {
            if (d == null || d.seen) return;
            d.seen = true;
            NotifyChanged();
        }

        /// <summary>Konuşulan saat: satışta vitrindeki saatin kendisi, alışta karşıdaki saat (yoksa null).</summary>
        public WatchItem SocialWatch(SocialDeal d) => d == null ? null : d.IsBuy ? d.watch : FindWatch(d.watchId);

        /// <summary>Mesajla önerilebilecek fiyatlar (satışta yukarı, alışta aşağı).</summary>
        public List<long> SocialPrices(SocialDeal d)
        {
            var list = new List<long>();
            if (d == null || !d.Talking) return list;
            double[] steps = d.IsBuy ? new[] { 0.95, 0.9, 0.82, 0.72 } : new[] { 1.05, 1.12, 1.2, 1.35 };
            foreach (double k in steps)
            {
                long p = Math.Max(10, Money.RoundNice(d.price * k));
                if (p != d.price && !list.Contains(p)) list.Add(p);
            }
            return list;
        }

        private Rng SocialRng(SocialDeal d) =>
            Rng.For(State.seed, State.day, SaltSocialTalk + d.id * 32 + Math.Min(31, d.messages.Count));

        // ------------------------------------------------------------------
        //  Sabah: kurye gelir, eski konuşmalar kapanır, arada bir yenisi başlar
        // ------------------------------------------------------------------

        private void SocialMorning()
        {
            var plan = Rng.For(State.seed, State.day, SaltSocialListing);
            if (State.nextBuyerDay <= 0) State.nextBuyerDay = Math.Max(State.day, SocialTrade.FirstBuyerDay) + plan.NextInt(0, 4);
            if (State.nextListingDay <= 0) State.nextListingDay = Math.Max(State.day, SocialTrade.FirstListingDay) + plan.NextInt(0, 4);

            foreach (var d in State.socialDeals)
            {
                if (d.Status == SocialDealStatus.Shipping && State.day >= d.arriveDay) ArriveSocial(d);
                else if (d.Status == SocialDealStatus.Listed && State.day >= d.day + SocialTrade.ListingDays) d.status = (int)SocialDealStatus.Dead;
                else if (d.Status == SocialDealStatus.Open && State.day >= d.day + SocialTrade.AnswerDays)
                {
                    d.Say(false, d.IsBuy ? "Ses çıkmadı, saati başkasına verdim." : "Cevap gelmeyince başka saat aldım, kolay gelsin.");
                    d.status = (int)SocialDealStatus.Dead;
                }
            }

            RollSocialBuyer();
            RollSocialListing(plan);

            // Eski konuşmaları temizle (sürenler kalır)
            while (State.socialDeals.Count > SocialTrade.MaxStored)
            {
                int old = State.socialDeals.FindIndex(d => !d.Active);
                if (old < 0) break;
                State.socialDeals.RemoveAt(old);
            }
        }

        /// <summary>Paylaştığın saatlerden birine talip çıkar mı?</summary>
        private void RollSocialBuyer()
        {
            if (State.day < State.nextBuyerDay || State.socialDeals.Exists(d => !d.IsBuy && d.Active)) return;
            var rng = Rng.For(State.seed, State.day, SaltSocialBuyer);
            var posts = State.posts.FindAll(p =>
            {
                if (!p.revealed || p.watchId <= 0 || State.day - p.day > SocialTrade.PostFreshDays) return false;
                var w = FindWatch(p.watchId);
                return w != null && w.modelId == p.modelId && !w.IsBroken && !w.KnownFake && !IsWanted(w);
            });
            if (posts.Count == 0 || !rng.Chance(SocialTrade.BuyerChance)) return;
            var post = rng.Pick(posts);
            var watch = FindWatch(post.watchId);
            long value = ValueToday(watch);
            // Hesap büyüdükçe daha hevesli alıcılar yazar.
            double fans = Math.Min(0.08, State.followers / 25_000.0);
            var deal = new SocialDeal
            {
                id = State.nextSocialId++,
                buy = false,
                status = (int)SocialDealStatus.Open,
                day = State.day,
                who = rng.Pick(SocialMedia.Nicknames),
                look = rng.NextInt(0, int.MaxValue),
                modelId = watch.modelId,
                watchId = watch.id,
                scene = post.scene,
                patience = rng.NextInt(3, 5),
                price = Math.Max(10, Money.RoundNice(value * rng.NextRange(0.84, 1.0))),
            };
            deal.limit = Math.Max(deal.price, Money.RoundNice(value * Margins.Willing(rng.NextRange(0.98, 1.2) + fans, watch.Model)));
            deal.Say(false, SocialTrade.BuyerLine(rng, watch.Model, deal.price), deal.price);
            State.socialDeals.Add(deal);
            State.nextBuyerDay = State.day + rng.NextInt(SocialTrade.BuyerGapMin, SocialTrade.BuyerGapMax + 1);
        }

        /// <summary>Akışa satılık bir gönderi düşer mi?</summary>
        private void RollSocialListing(Rng rng)
        {
            if (State.day < State.nextListingDay || State.socialDeals.Exists(d => d.IsBuy && d.Active)) return;
            var deal = SocialTrade.MakeListing(rng, State.day, ActiveDistrict.TierWeights, MaxTradeTier, FxMultiplier);
            deal.id = State.nextSocialId++;
            State.socialDeals.Add(deal);
            State.nextListingDay = State.day + rng.NextInt(SocialTrade.ListingGapMin, SocialTrade.ListingGapMax + 1);
        }

        /// <summary>Kurye geldi: alınan saat vitrine girer; sattığın sahteyse geri döner.</summary>
        private void ArriveSocial(SocialDeal d)
        {
            d.status = (int)SocialDealStatus.Done;
            if (!d.IsBuy)
            {
                var back = d.watch;
                d.watch = null;
                if (back == null) return;
                long refund = Math.Max(0, Math.Min(State.money, d.agreed));
                State.money -= refund;
                State.today.other -= refund;
                back.fakeKnown = true;
                State.inventory.Add(back);
                AddReputation(-SocialTrade.FakeReturnReputation);
                d.Say(false, "Saatçime gösterdim, sahteymiş! Geri yolladım, paramı istiyorum.");
                d.seen = false;
                AddNews("SAATGRAM'DAN İADE", "@" + d.who + " " + back.Model.FullName + " için sahte dedi ve geri yolladı. " +
                                             Money.Format(refund) + " iade ettin, itibar -" + SocialTrade.FakeReturnReputation + ".", true, "camera");
                return;
            }

            var w = d.watch;
            w.id = State.nextWatchId++;
            w.purchasePrice = d.agreed;
            w.acquiredDay = State.day;
            w.listPrice = DefaultListPrice(w);
            State.inventory.Add(w);
            d.watch = null;
            d.watchId = w.id;
            State.stats.watchesBought++;
            State.stats.socialBuys++;
            if (w.fake) State.stats.fakesBought++;
            bool surprise = w.IsBroken && d.hides;
            AddNews("KURYE GELDİ", "@" + d.who + " " + w.Model.FullName + " saatini yolladı, vitrinde." +
                                   (surprise ? " Ama saat çalışmıyor!" : w.condition < d.claimed ? " Fotoğraftakinden biraz yorgun." : " İncele, sonra etiketle."),
                surprise, "truck");
        }

        // ------------------------------------------------------------------
        //  Yazışma
        // ------------------------------------------------------------------

        /// <summary>Satılık gönderiye ilk mesajı at: satıcı fiyatını söyler.</summary>
        public ActionResult MessageSeller(int id)
        {
            var hours = CheckBusinessHours();
            if (!hours.Ok) return hours;
            var d = FindSocialDeal(id);
            if (d == null || !d.IsBuy || d.Status != SocialDealStatus.Listed) return ActionResult.Fail("Bu gönderi artık yayında değil.");
            var rng = SocialRng(d);
            d.status = (int)SocialDealStatus.Open;
            d.day = State.day;
            d.seen = true;
            d.Say(true, "Merhaba, " + d.Model.FullName + " duruyor mu?");
            d.Say(false, SocialTrade.SellerLine(rng, d.price), d.price);
            NotifyChanged();
            return ActionResult.Success();
        }

        /// <summary>Satıcıya soru sor. İlk iki soru sorunsuz; fazlası satıcıyı sıkar.</summary>
        public ActionResult AskSeller(int id, SocialAsk ask)
        {
            var hours = CheckBusinessHours();
            if (!hours.Ok) return hours;
            var d = FindSocialDeal(id);
            if (d == null || !d.IsBuy || !d.Talking) return ActionResult.Fail("Bu konuşma bitti.");
            if (d.Asked(ask)) return ActionResult.Fail("Bunu zaten sordun.");
            int before = 0;
            for (int i = 0; i < SocialTrade.AskTexts.Length; i++) if (d.Asked((SocialAsk)i)) before++;
            var rng = SocialRng(d);
            d.asked |= 1 << (int)ask;
            d.Say(true, SocialTrade.AskTexts[(int)ask]);
            if (before >= SocialTrade.FreeQuestions)
            {
                d.patience--;
                if (d.patience <= 0)
                {
                    d.Say(false, SocialTrade.SellerNoLine(rng));
                    d.status = (int)SocialDealStatus.Dead;
                    NotifyChanged();
                    return ActionResult.Success();
                }
                d.Say(false, SocialTrade.BoredLine(rng));
            }
            d.messages.Add(SocialTrade.Answer(rng, d, ask));
            d.seen = true;
            NotifyChanged();
            return ActionResult.Success();
        }

        /// <summary>Fiyat öner. Karşı taraf kabul eder, yeni fiyat yazar ya da konuşmayı bırakır.</summary>
        public ActionResult CounterSocial(int id, long price)
        {
            var hours = CheckBusinessHours();
            if (!hours.Ok) return hours;
            var d = FindSocialDeal(id);
            if (d == null || !d.Talking) return ActionResult.Fail("Bu konuşma bitti.");
            if (price <= 0) return ActionResult.Fail("Geçersiz fiyat.");
            var ready = SocialReady(d);
            if (!ready.Ok) return ready;
            // Kabul ettiği fiyata zaten razı: daha kötüsünü istemek yok.
            if (d.IsBuy ? price >= d.price : price <= d.price) return AcceptSocial(id);
            if (d.IsBuy)
            {
                var can = CanBuyWatch(price);
                if (!can.Ok) return can;
            }

            var rng = SocialRng(d);
            d.seen = true;
            d.Say(true, d.IsBuy ? Money.Format(price) + " olsa hemen alırım." : Money.Format(price) + " olursa yollarım.", price);

            bool within = d.IsBuy ? price >= d.limit : price <= d.limit;
            double span = Math.Max(1, Math.Abs(d.limit - d.price));
            double reach = Math.Abs(price - d.price) / span; // 0: istediği fiyat, 1: tam sınırı
            if (within && rng.Chance(1.0 - 0.55 * reach)) return CloseSocial(d, price, rng);

            // Sınırın çok ötesi canını sıkar.
            d.patience -= reach > 2.2 ? 2 : 1;
            if (d.patience <= 0)
            {
                d.Say(false, d.IsBuy ? SocialTrade.SellerNoLine(rng) : SocialTrade.BuyerNoLine(rng));
                d.status = (int)SocialDealStatus.Dead;
                NotifyChanged();
                return ActionResult.Success();
            }
            long target = within ? price : d.limit;
            long next = Money.RoundNice(d.price + (target - d.price) * rng.NextRange(0.35, 0.65));
            next = d.IsBuy ? Math.Max(Math.Max(d.limit, price), Math.Min(d.price, next)) : Math.Min(Math.Min(d.limit, price), Math.Max(d.price, next));
            bool moved = next != d.price;
            d.price = next;
            d.Say(false, moved
                ? (d.IsBuy ? SocialTrade.DropLine(rng, next) : SocialTrade.RaiseLine(rng, next))
                : (d.IsBuy ? SocialTrade.SellerFirmLine(rng, next) : SocialTrade.BuyerFirmLine(rng, next)), next);
            NotifyChanged();
            return ActionResult.Success();
        }

        /// <summary>Karşı tarafın yazdığı fiyatı kabul et.</summary>
        public ActionResult AcceptSocial(int id)
        {
            var hours = CheckBusinessHours();
            if (!hours.Ok) return hours;
            var d = FindSocialDeal(id);
            if (d == null || !d.Talking) return ActionResult.Fail("Bu konuşma bitti.");
            var ready = SocialReady(d);
            if (!ready.Ok) return ready;
            if (d.IsBuy)
            {
                var can = CanBuyWatch(d.price);
                if (!can.Ok) return can;
            }
            d.Say(true, d.IsBuy ? "Tamam, " + Money.Format(d.price) + ". Alıyorum." : "Tamam, " + Money.Format(d.price) + ". Bugün yolluyorum.", d.price);
            return CloseSocial(d, d.price, SocialRng(d));
        }

        public ActionResult DeclineSocial(int id)
        {
            var d = FindSocialDeal(id);
            if (d == null || !d.Talking) return ActionResult.Fail("Bu konuşma bitti.");
            d.Say(true, d.IsBuy ? "Teşekkürler, almayacağım." : "Teşekkürler, satmayacağım.");
            d.Say(false, "Sağlık olsun.");
            d.status = (int)SocialDealStatus.Dead;
            d.seen = true;
            NotifyChanged();
            return ActionResult.Success();
        }

        /// <summary>Satışta saat hâlâ vitrinde mi, satılabilir durumda mı?</summary>
        private ActionResult SocialReady(SocialDeal d)
        {
            if (d.IsBuy) return ActionResult.Success();
            var w = FindWatch(d.watchId);
            if (w == null || w.modelId != d.modelId)
            {
                d.Say(true, "Kusura bakma, saat az önce satıldı.");
                d.Say(false, "Tüh, geç kalmışım.");
                d.status = (int)SocialDealStatus.Dead;
                NotifyChanged();
                return ActionResult.Fail("Saat artık bu vitrinde değil.");
            }
            if (IsInNegotiation(w)) return ActionResult.Fail("Müşteri şu an bu saate bakıyor. O gidince yaz.");
            if (IsWanted(w)) return ActionResult.Fail("Bu saatin seri numarası polisin kayıp mal ilanında! Kargo kabul etmez.");
            return ActionResult.Success();
        }

        private ActionResult CloseSocial(SocialDeal d, long price, Rng rng)
        {
            d.agreed = price;
            d.price = price;
            d.seen = true;
            if (d.IsBuy)
            {
                State.money -= price;
                State.today.bought++;
                State.today.spent += price;
                d.status = (int)SocialDealStatus.Shipping;
                d.arriveDay = State.day + 1;
                d.Say(false, SocialTrade.SellerYesLine(rng));
                NotifyChanged();
                return ActionResult.Success("Anlaştınız! " + d.Model.FullName + " yarın sabah kuryeyle gelecek.");
            }

            var w = FindWatch(d.watchId);
            State.money += price;
            State.inventory.Remove(w);
            RecordSold(w);
            Garnish(price);
            long profit = price - w.purchasePrice;
            State.today.sold++;
            State.today.revenue += price;
            State.today.profit += profit;
            State.stats.watchesSold++;
            State.stats.socialSales++;
            State.stats.totalRevenue += price;
            State.stats.totalProfit += profit;
            if (price > State.stats.bestSale) State.stats.bestSale = price;
            d.Say(false, SocialTrade.BuyerYesLine(rng));
            if (w.fake && rng.Chance(0.7))
            {
                d.watch = w; // alıcı ekspertize götürür, birkaç güne geri yollar
                d.arriveDay = State.day + 2;
                d.status = (int)SocialDealStatus.Shipping;
            }
            else d.status = (int)SocialDealStatus.Done;
            NotifyChanged();
            return ActionResult.Success(w.Model.FullName + " kuryeyle yola çıktı: " + Money.Format(price) + " kasada (kâr " +
                                        Money.FormatSigned(profit) + ").");
        }
    }
}
