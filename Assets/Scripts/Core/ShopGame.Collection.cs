using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>Kutu ve belge, yetkili bayi siparişleri ve koleksiyon (müze duvarı).</summary>
    public sealed partial class ShopGame
    {
        private const int SaltCollection = 41;

        // =====================================================================
        //  Satılan modeller (bayinin açtığı modeller)
        // =====================================================================

        /// <summary>Satılan saati kaydeder: model bayide açılır, tam takımsa istatistiğe yazılır.</summary>
        private void RecordSold(WatchItem w)
        {
            if (w == null || string.IsNullOrEmpty(w.modelId)) return;
            if (Crafting.IsCustom(w.modelId)) NoteCustomSold(w); // kendi saatin: bayide yok, markan duyulur
            else if (!State.soldModels.Contains(w.modelId)) State.soldModels.Add(w.modelId);
            if (w.FullSetComplete && FullSet.Applies(w.Model) && !w.KnownFake) State.stats.fullSetsSold++;
        }

        /// <summary>Bu modelden daha önce sattın mı (bayide açık mı)?</summary>
        public bool HasSold(string modelId) => State.soldModels.Contains(modelId);

        // =====================================================================
        //  Kayıp kutu (Sarı Site'den ikinci el orijinal kutu)
        // =====================================================================

        public ActionResult CanBuySpareBox(WatchItem w)
        {
            if (w == null) return ActionResult.Fail("Saat bulunamadı.");
            if (!FullSet.Applies(w.Model)) return ActionResult.Fail("Markasız saatin kutusu aranmaz.");
            if (w.box) return ActionResult.Fail("Bu saatin kutusu zaten var.");
            if (w.KnownFake) return ActionResult.Fail("Sahte saate orijinal kutu yakışmaz.");
            long price = FullSet.SpareBoxPrice(w.Model);
            if (State.money < price) return ActionResult.Fail("Yeterli paran yok (" + Money.Format(price) + ").");
            return ActionResult.Success();
        }

        /// <summary>Saatin orijinal kutusunu Sarı Site'den bul: değeri artar (etiketi de oranla), parası bakım giderine yazılır.</summary>
        public ActionResult BuySpareBox(int watchId)
        {
            var hours = CheckBusinessHours();
            if (!hours.Ok) return hours;
            var w = FindWatch(watchId);
            if (w != null && IsInNegotiation(w)) return ActionResult.Fail("Müşteri şu an bu saate bakıyor.");
            var check = CanBuySpareBox(w);
            if (!check.Ok) return check;

            long price = FullSet.SpareBoxPrice(w.Model);
            long before = w.MarketValue;
            State.money -= price;
            State.today.repairs += price;
            w.purchasePrice += price;
            w.box = true;
            long after = w.MarketValue;
            if (before > 0) w.listPrice = Math.Max(PriceStep(w), Money.RoundNice(w.listPrice * (double)after / before));
            NotifyChanged();
            return ActionResult.Success("Sarı Site'den orijinal " + w.Model.Brand + " kutusu geldi (" + Money.Format(price) + "). Değeri " +
                                        Money.Format(before) + " → " + Money.Format(after) +
                                        (w.FullSetComplete ? ". Artık tam takım!" : "."));
        }

        // =====================================================================
        //  Yetkili bayi
        // =====================================================================

        /// <summary>Bu markadan bayiden teslim alınan sipariş sayısı (en fazla Dealer.MaxLoyalty).</summary>
        public int DealerLoyalty(string brand)
        {
            int n = 0;
            foreach (string b in State.dealerLoyalty)
                if (b == brand) n++;
            return Math.Min(n, Dealer.MaxLoyalty);
        }

        public long DealerPrice(WatchModel model) =>
            Money.RoundNice(Dealer.Price(model, DealerLoyalty(model.Brand)) * FxMultiplier(model)); // bayi de kuru izler
        public int DealerDays(WatchModel model) => Dealer.Days(model, DealerLoyalty(model.Brand));

        public List<DealerOrder> OpenDealerOrders => State.dealerOrders.FindAll(o => o.Open);

        /// <summary>Gelmiş ama vitrin dolu olduğu için bayide bekleyen siparişler.</summary>
        public int ReadyDealerOrders => State.dealerOrders.FindAll(o => o.Status == DealerOrderStatus.Ready).Count;

        /// <summary>Bayide sipariş edilebilen (daha önce satılmış, markalı) modeller: sınıfa ve fiyata göre.</summary>
        public List<WatchModel> DealerModels
        {
            get
            {
                var list = new List<WatchModel>();
                foreach (var m in Catalog.Models)
                    if (Dealer.Sells(m) && HasSold(m.Id)) list.Add(m);
                list.Sort((a, b) => a.Tier != b.Tier ? a.Tier.CompareTo(b.Tier) : a.BasePrice.CompareTo(b.BasePrice));
                return list;
            }
        }

        public ActionResult CanOrderFromDealer(WatchModel model)
        {
            if (model == null) return ActionResult.Fail("Böyle bir saat yok.");
            if (!Dealer.Sells(model))
                return ActionResult.Fail(model.IsBranded ? "Ultra lüks saat bayiden alınmaz: ancak Nişantaşı'nda müşteriden gelir."
                    : "Markasız saatin yetkili bayisi olmaz.");
            if (!HasSold(model.Id)) return ActionResult.Fail("Bayi bu modeli ancak bir tanesini satmış dükkâna verir. Önce bir tane alıp sat.");
            if (OpenDealerOrders.Count >= Dealer.MaxOpenOrders)
                return ActionResult.Fail("En fazla " + Dealer.MaxOpenOrders + " açık siparişin olabilir. Önce gelenleri teslim al.");
            long price = DealerPrice(model);
            if (State.money < price) return ActionResult.Fail("Kasada yeterli para yok (" + Money.Format(price) + ").");
            return ActionResult.Success();
        }

        /// <summary>Bayiye sipariş ver: para peşin ödenir, saat teslim günü sabah vitrine gelir.</summary>
        public ActionResult OrderFromDealer(string modelId)
        {
            var hours = CheckBusinessHours();
            if (!hours.Ok) return hours;
            var model = Catalog.Get(modelId);
            var check = CanOrderFromDealer(model);
            if (!check.Ok) return check;

            long price = DealerPrice(model);
            int days = DealerDays(model);
            State.money -= price;
            State.today.spent += price;
            var order = new DealerOrder
            {
                id = State.nextDealerOrderId++,
                modelId = model.Id,
                price = price,
                orderDay = State.day,
                arriveDay = State.day + days,
                status = (int)DealerOrderStatus.OnTheWay,
            };
            State.dealerOrders.Add(order);
            TrimDealerOrders();
            NotifyChanged();
            return ActionResult.Success(model.FullName + " sipariş edildi (" + Money.Format(price) + "). " +
                                        (Dealer.OnWaitlist(model) ? "Bekleme listesine yazıldın: " : "Teslim: ") +
                                        Dealer.ArrivalText(order.arriveDay, State.day) + ".");
        }

        /// <summary>Yoldaki siparişi iptal et: kesinti düşülerek para geri gelir.</summary>
        public ActionResult CancelDealerOrder(int orderId)
        {
            var hours = CheckBusinessHours();
            if (!hours.Ok) return hours;
            var o = State.dealerOrders.Find(x => x.id == orderId);
            if (o == null || !o.Open) return ActionResult.Fail("Böyle bir açık sipariş yok.");
            if (o.Status == DealerOrderStatus.Ready) return ActionResult.Fail("Saat geldi bile; iptal olmaz, teslim al.");
            long refund = Dealer.CancelRefund(o);
            State.money += refund;
            State.today.other += refund;
            o.status = (int)DealerOrderStatus.Cancelled;
            o.doneDay = State.day;
            NotifyChanged();
            return ActionResult.Success("Sipariş iptal edildi. " + Money.Format(refund) + " iade edildi (kesinti " +
                                        Money.Format(o.price - refund) + ").");
        }

        /// <summary>Bayinin deposunda bekleyen saati teslim al (vitrinde yer olmalı).</summary>
        public ActionResult ClaimDealerOrder(int orderId)
        {
            var hours = CheckBusinessHours();
            if (!hours.Ok) return hours;
            var o = State.dealerOrders.Find(x => x.id == orderId);
            if (o == null || o.Status != DealerOrderStatus.Ready) return ActionResult.Fail("Teslim alınacak bir saat yok.");
            if (InventoryFull) return ActionResult.Fail("Vitrin dolu! Önce saat sat ya da koleksiyona kaldır.");
            var w = DeliverDealerOrder(o);
            NotifyChanged();
            return ActionResult.Success(w.Model.FullName + " vitrine kondu: sıfır, kutulu, garanti belgeli.");
        }

        /// <summary>Sabah: günü gelen siparişler vitrine konur (vitrin doluysa bayide bekler).</summary>
        private void DeliverDealerOrders()
        {
            var arrived = new List<string>();
            int waiting = 0;
            foreach (var o in State.dealerOrders)
            {
                bool due = o.Status == DealerOrderStatus.Ready
                           || (o.Status == DealerOrderStatus.OnTheWay && o.arriveDay <= State.day);
                if (!due) continue;
                if (InventoryFull)
                {
                    if (o.Status == DealerOrderStatus.OnTheWay) waiting++;
                    o.status = (int)DealerOrderStatus.Ready;
                    continue;
                }
                DeliverDealerOrder(o);
                arrived.Add(o.Model.FullName);
            }
            if (arrived.Count > 0)
                AddNews("BAYİDEN SAAT GELDİ", string.Join(" ve ", arrived) + " sıfır, kutulu ve garanti belgeli olarak vitrine kondu.",
                    false, "truck");
            if (waiting > 0)
                AddNews("BAYİ SİPARİŞİ BEKLİYOR", "Siparişin geldi ama vitrin dolu! Yer açınca toptancıdaki BAYİ dergisinin fişinden teslim al.",
                    true, "truck");
        }

        private WatchItem DeliverDealerOrder(DealerOrder o)
        {
            var model = o.Model;
            var w = new WatchItem
            {
                id = State.nextWatchId++,
                modelId = model.Id,
                condition = (int)WatchCondition.Sifir,
                purchasePrice = o.price,
                acquiredDay = State.day,
                serial = Fakes.MakeSerial(model, State.nextWatchId * 7919 + o.id),
                verified = true, // bayiden gelen saat orijinaldir
                box = true,
                papers = true,
            };
            w.listPrice = DefaultListPrice(w);
            State.inventory.Add(w);
            o.status = (int)DealerOrderStatus.Delivered;
            o.doneDay = State.day;
            State.today.bought++;
            State.stats.watchesBought++;
            State.stats.dealerOrders++;
            if (DealerLoyalty(model.Brand) < Dealer.MaxLoyalty) State.dealerLoyalty.Add(model.Brand);
            return w;
        }

        /// <summary>Eski (bitmiş) siparişleri listeden at: açıklar ve son birkaç tanesi kalır.</summary>
        private void TrimDealerOrders()
        {
            while (State.dealerOrders.Count > 12)
            {
                int old = State.dealerOrders.FindIndex(o => !o.Open);
                if (old < 0) break;
                State.dealerOrders.RemoveAt(old);
            }
        }

        // =====================================================================
        //  Koleksiyon (müze duvarı)
        // =====================================================================

        public int CollectionCapacity => Collection.Capacity(State.reputation);
        public int CollectionPrestige => Collection.TotalPrestige(State.collection) + (HeirloomDone ? Heirloom.Prestige : 0);
        public long CollectionIncome => Collection.DailyIncome(State.collection);
        public bool CollectionFull => State.collection.Count >= CollectionCapacity;

        public WatchItem FindCollected(int watchId) => State.collection.Find(w => w.id == watchId);

        public ActionResult CanAddToCollection(WatchItem w)
        {
            if (w == null) return ActionResult.Fail("Saat bulunamadı.");
            if (CollectionFull)
            {
                int next = Collection.NextSlotReputation(State.reputation);
                return ActionResult.Fail("Koleksiyon duvarın dolu (" + CollectionCapacity + " yer)." +
                                         (next > 0 ? " İtibarın " + next + " olunca yeni yer açılır." : ""));
            }
            if (w.KnownFake) return ActionResult.Fail("Sahte olduğu bilinen saat müzeye konmaz.");
            if (w.IsBroken) return ActionResult.Fail("Çalışmayan saat sergilenmez. Önce tamir ettir.");
            if (IsWanted(w)) return ActionResult.Fail("Polis bu saati arıyor! Saklamak olmaz.");
            if (IsInNegotiation(w)) return ActionResult.Fail("Müşteri şu an bu saate bakıyor.");
            return ActionResult.Success();
        }

        /// <summary>Vitrindeki saati koleksiyona kaldır: satılmaz, sergilenir. Yeni tamamlanan setin ödülü hemen gelir.</summary>
        public ActionResult AddToCollection(int watchId)
        {
            var hours = CheckBusinessHours();
            if (!hours.Ok) return hours;
            var w = FindWatch(watchId);
            var check = CanAddToCollection(w);
            if (!check.Ok) return check;

            State.inventory.Remove(w);
            State.collection.Add(w);
            State.stats.collected++;
            string text = w.Model.FullName + " koleksiyon duvarına asıldı. Prestij +" + Collection.Prestige(w) + ".";
            string sets = ClaimCompletedSets();
            if (sets.Length > 0) text += " " + sets;
            NotifyChanged();
            return ActionResult.Success(text);
        }

        /// <summary>Koleksiyondaki saati vitrine geri al (yeniden satılabilir).</summary>
        public ActionResult RemoveFromCollection(int watchId)
        {
            var hours = CheckBusinessHours();
            if (!hours.Ok) return hours;
            var w = FindCollected(watchId);
            if (w == null) return ActionResult.Fail("Saat koleksiyonda değil.");
            if (InventoryFull) return ActionResult.Fail("Vitrin dolu! Önce yer aç.");
            State.collection.Remove(w);
            State.inventory.Add(w);
            NotifyChanged();
            return ActionResult.Success(w.Model.FullName + " vitrine döndü.");
        }

        /// <summary>İlk kez tamamlanan setlerin ödülünü verir; mesaj döner (yoksa boş).</summary>
        private string ClaimCompletedSets()
        {
            var parts = new List<string>();
            foreach (var set in Collection.CompleteSets(State.collection))
            {
                if (State.collectionSets.Contains(set.Id)) continue;
                long reward = Collection.SetReward(set, State.collection);
                State.collectionSets.Add(set.Id);
                State.money += reward;
                State.today.other += reward;
                AddReputation(set.Reputation);
                parts.Add("SET TAMAM: " + set.Name + "! Ödül " + Money.Format(reward) + ", itibar +" + set.Reputation + ".");
            }
            return string.Join(" ", parts);
        }

        /// <summary>Akşam: ziyaretçiler bilet parası bırakır; taklit varsa biri fark edebilir.</summary>
        private long CollectionEvening()
        {
            if (State.collection.Count == 0) return 0;
            var rng = Rng.For(State.seed, State.day, SaltCollection);
            foreach (var w in State.collection)
            {
                if (!w.fake || w.fakeKnown || !rng.Chance(Collection.FakeSpotChance)) continue;
                RevealFake(w);
                AddReputation(-Collection.FakeReputation);
                AddNews("KOLEKSİYONDA SAHTE!", string.Format(rng.Pick(Collection.FakeSpottedLines), w.Model.FullName) +
                                               " İtibar -" + Collection.FakeReputation + ".", true, "warning");
            }
            // Ortaya çıkan taklit duvardan indirilip vitrine konur.
            var exposed = State.collection.FindAll(x => x.KnownFake);
            foreach (var w in exposed)
            {
                State.collection.Remove(w);
                State.inventory.Add(w);
            }
            long income = Collection.DailyIncome(State.collection);
            State.money += income;
            State.today.collection += income;
            return income;
        }
    }
}
