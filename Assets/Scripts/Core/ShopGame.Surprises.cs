using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    // Sürprizler: elektrik kesintisi (PowerCuts), gece kapıyı çalan (NightKnocks), deli müşteriler (Oddballs).
    public sealed partial class ShopGame
    {
        private const int SaltOddball = 17910;
        private const int SaltKnock = 17920;
        private const int SaltKnockOpen = 17921;
        private const int SaltKnockHaggle = 17922;
        private const int SaltKnockGap = 17923;

        // =====================================================================
        //  Elektrik kesintisi
        // =====================================================================

        /// <summary>Bugün elektrikler kesik mi? (akşama gelir)</summary>
        public bool PowerCutToday => PowerCutOn(State.day);

        private bool PowerCutOn(int day) => day == State.powerCutDay || PowerCuts.On(State.seed, day);

        /// <summary>Kesinti o sabah öğrenilir: takvimde önceden görünmez, sabah notuna yazılır.</summary>
        private void PowerCutMorning()
        {
            if (PowerCutToday) AddNews("ELEKTRİKLER KESİK!", PowerCuts.Event.Description, true, PowerCuts.Event.Icon);
        }

        // =====================================================================
        //  Deli müşteriler
        // =====================================================================

        /// <summary>Bugün deli müşteri gelecekse günün müşterilerinin arasına eklenir (kimsenin yerini almaz).</summary>
        private void PlanOddball()
        {
            State.oddSlot = 0;
            State.oddId = null;
            var rng = Rng.For(State.seed, State.day, SaltOddball);
            bool comes = rng.Chance(Oddballs.Chance);
            if (!State.oddForced && (!comes || State.day < Oddballs.FirstDay)) return;
            State.oddForced = false;
            InsertOddball(rng, 1 + rng.NextInt(0, Math.Max(1, State.customersToday)));
        }

        private void InsertOddball(Rng rng, int slot)
        {
            State.customersToday++;
            slot = Math.Max(1, Math.Min(slot, State.customersToday - 1));
            if (slot == CelebritySlotToday) slot = slot + 1 < State.customersToday ? slot + 1 : Math.Max(1, slot - 1); // ünlünün sırasını kapmasın
            foreach (var j in State.serviceJobs)
                if (j.pickupDay == State.day && j.pickupSlot >= slot) j.pickupSlot++;
            State.oddSlot = slot;
            State.oddId = Oddballs.Roll(rng, State.oddSeen).Id;
        }

        private Negotiation CreateVisit(int index)
        {
            var odd = Oddballs.Get(State.oddId) ?? Oddballs.All[0];
            var rng = Rng.For(State.seed, State.day, SaltOddball + 1);
            var customer = new Customer
            {
                Index = index,
                Kind = CustomerKind.Visitor,
                Name = odd.Name,
                Female = odd.Female,
                Look = odd.Look,
                Persona = odd.Persona,
                Tier = WatchTier.Markasiz,
            };
            var n = NewDeal(customer, rng, 0, 0, 1, 0);
            n.Odd = odd;
            n.Line = OddText(odd.Line, index);
            return n;
        }

        private string OddText(string text, int index) => text
            .Replace("{saat}", Oddballs.ClockText(index, State.customersToday, State.seed + State.day))
            .Replace("{gun}", DayEvents.WeekdayName(State.day))
            .Replace("{semt}", ActiveDistrict.Name);

        /// <summary>Deli müşteriye cevap ver (0 ya da 1): karşılığını söyler ve gider.</summary>
        public ActionResult AnswerVisitor(int reply)
        {
            var n = _current;
            if (Phase != DayPhase.Open || n == null || !n.IsOpen || !n.IsVisit) return ActionResult.Fail("Cevap bekleyen biri yok.");
            if (reply < 0 || reply >= n.Odd.Replies.Length) return ActionResult.Fail("Geçersiz cevap.");
            var r = n.Odd.Replies[reply];
            n.OddAnswer = reply;
            n.State = DealState.Visited;
            n.Line = OddText(r.Line, n.Customer.Index);
            n.ResultText = r.Result;
            if (r.Reputation > 0)
            {
                AddReputation(r.Reputation);
                n.ResultText += " (+" + r.Reputation + " itibar)";
            }
            if (r.Tip > 0)
            {
                State.money += r.Tip;
                State.today.other += r.Tip;
                n.ResultText += " (+" + Money.Format(r.Tip) + ")";
            }
            State.oddSeen.Add(n.Odd.Id);
            State.stats.oddVisits++;
            Resolve(n);
            NotifyChanged();
            return ActionResult.Success();
        }

        // =====================================================================
        //  Gece kapı çalıyor
        // =====================================================================

        /// <summary>Bu gece kapıda biri var (ya da vardı); yoksa null.</summary>
        public KnockState TonightKnock => Phase == DayPhase.Evening && !State.bankrupt && State.knock.day == State.day ? State.knock : null;

        /// <summary>Kapıdakiyle işin bitmedi mi? (bitmeden gün sonu fişi gösterilmez)</summary>
        public bool KnockPending
        {
            get
            {
                var k = TonightKnock;
                return k != null && k.Stage != KnockStage.Done;
            }
        }

        private void KnockEvening()
        {
            if (State.bankrupt) return;
            if (State.nextKnockDay <= 0)
                State.nextKnockDay = Math.Max(NightKnocks.FirstDay, State.day + 1) + Rng.For(State.seed, 0, SaltKnockGap).NextInt(0, NightKnocks.FirstSpread);
            if (State.day < State.nextKnockDay || State.money < 400) return;
            var k = RollKnock();
            if (k == null) return;
            State.knock = k;
            State.nextKnockDay = State.day + NightKnocks.GapMin + Rng.For(State.seed, State.day, SaltKnockGap).NextInt(0, NightKnocks.GapSpread);
        }

        private KnockState RollKnock()
        {
            var rng = Rng.For(State.seed, State.day, SaltKnock);
            var kind = (KnockKind)rng.WeightedIndex(NightKnocks.Weights);
            bool honest = kind == KnockKind.Bargain || kind == KnockKind.Treasure;
            // İstenen para kasaya göre: hem cazip hem de kasanın kaldırabileceği kadar.
            double ratio = NightKnocks.PriceRatio(kind, rng);
            double budget = State.money * rng.NextRange(0.22, 0.42);
            if (kind == KnockKind.Finder || kind == KnockKind.Riza) budget = Math.Min(budget, 600);
            var model = PickKnockModel(rng, budget / ratio, kind == KnockKind.Fake);
            if (model == null) return null;

            var watch = new WatchItem
            {
                modelId = model.Id,
                condition = kind == KnockKind.Treasure ? (int)WatchCondition.CokIyi + rng.NextInt(0, 2)
                    : kind == KnockKind.Finder || kind == KnockKind.Riza ? (int)WatchCondition.Yipranmis
                    : (int)WatchCondition.Iyi + rng.NextInt(0, 2),
                fake = kind == KnockKind.Fake,
                hot = kind == KnockKind.Stolen,
                serial = Fakes.MakeSerial(model, rng),
            };
            if (watch.fake) watch.fakeTells = Fakes.RollTells(rng);
            if (kind == KnockKind.Treasure && FullSet.Applies(model)) watch.box = watch.papers = true;
            else if (honest && FullSet.Applies(model)) watch.box = rng.Chance(0.5);
            if (kind == KnockKind.Riza) watch.defects = (int)WatchDefect.Bozuk;

            var k = new KnockState { day = State.day, kind = (int)kind, watch = watch, voice = rng.NextInt(0, 60) };
            k.female = kind != KnockKind.Robber && kind != KnockKind.Riza && rng.Chance(0.4);
            k.look = rng.NextInt(1, int.MaxValue);
            var persona = KnockPersona(kind);
            k.name = kind == KnockKind.Riza ? Oddballs.RizaName : Personas.NameFor(persona, k.female, State.seed, State.day * 7 + 3);
            if (kind == KnockKind.Riza) k.look = Oddballs.RizaLook;
            k.signs = (int)NightKnocks.RollSigns(kind, rng);
            k.price = honest || watch.fake || watch.hot ? Math.Max(50, Money.RoundNice(watch.MarketValue * FxMultiplier(model) * ratio)) : 0;
            if (kind == KnockKind.Bargain && k.price > 0) k.price = Margins.NotTooCheap(k.price, Money.RoundNice(watch.MarketValue * FxMultiplier(model)), model);
            if (k.price > State.money) return null; // en ucuz saat bile kasaya büyük: başka gece
            k.line = NightKnocks.Voice(k);
            return k;
        }

        /// <summary>Kapıdakinin tipi (görünüşü ve ismi).</summary>
        public static Persona KnockPersona(KnockKind kind)
        {
            switch (kind)
            {
                case KnockKind.Treasure:
                case KnockKind.Riza: return Persona.Emekli;
                case KnockKind.Finder: return Persona.Esnaf;
                default: return Persona.Siradan;
            }
        }

        /// <summary>Değeri istenene en yakın birkaç modelden biri.</summary>
        private static WatchModel PickKnockModel(Rng rng, double value, bool fakeable)
        {
            var list = new List<WatchModel>();
            foreach (var m in Catalog.Models)
                if (m.IsBranded && (!fakeable || Fakes.CanBeFaked(m))) list.Add(m);
            if (list.Count == 0) return null;
            double Far(WatchModel m) => Math.Abs(Math.Log(Math.Max(1.0, m.BasePrice) / Math.Max(1.0, value)));
            list.Sort((a, b) =>
            {
                int c = Far(a).CompareTo(Far(b));
                return c != 0 ? c : string.CompareOrdinal(a.Id, b.Id);
            });
            return list[rng.NextInt(0, Math.Min(5, list.Count))];
        }

        private ActionResult CheckKnock(KnockStage stage)
        {
            var k = TonightKnock;
            if (k == null) return ActionResult.Fail("Kapıda kimse yok.");
            return k.Stage == stage ? ActionResult.Success() : ActionResult.Fail(stage == KnockStage.Waiting ? "Kapı zaten açık." : "Önce kapıyı aç.");
        }

        /// <summary>Camdan tek soru: 1 "kimsin", 2 "saati cama tut".</summary>
        public ActionResult AskKnock(int question)
        {
            var ok = CheckKnock(KnockStage.Waiting);
            if (!ok.Ok) return ok;
            var k = State.knock;
            if (k.asked != 0) return ActionResult.Fail("Sabırsızlanıyor: ya aç ya açma.");
            if (question != 1 && question != 2) return ActionResult.Fail("Geçersiz soru.");
            k.asked = question;
            k.line = question == 1 ? NightKnocks.Answer(k) : "Cama tuttum. Işık az, iyi bak.";
            NotifyChanged();
            return ActionResult.Success();
        }

        /// <summary>Kapıyı açma: gölge uzaklaşır. Kim olduğunu bazen sabah öğrenirsin.</summary>
        public ActionResult IgnoreKnock()
        {
            var ok = CheckKnock(KnockStage.Waiting);
            if (!ok.Ok) return ok;
            EndKnock(KnockEnd.Ignored, "", "Kapıyı açmadın. Gölge biraz bekledi, sonra uzaklaştı.");
            return ActionResult.Success();
        }

        private void LeaveKnock()
        {
            if (!KnockPending) return;
            if (State.knock.Stage == KnockStage.Waiting) IgnoreKnock();
            else DeclineKnock();
        }

        public ActionResult OpenKnock()
        {
            var ok = CheckKnock(KnockStage.Waiting);
            if (!ok.Ok) return ok;
            var k = State.knock;
            var rng = Rng.For(State.seed, State.day, SaltKnockOpen);
            k.line = NightKnocks.DoorLine(k);
            State.stats.knocksOpened++;
            switch (k.Kind)
            {
                case KnockKind.Robber:
                    Rob(k, rng);
                    break;
                case KnockKind.Finder:
                    AddNightWatch(k.watch, 0);
                    AddReputation(1);
                    EndKnock(KnockEnd.Friendly, k.line, k.watch.Model.FullName + " vitrine kondu. Sahibi çıkmazsa senin. (+1 itibar)");
                    break;
                case KnockKind.Riza:
                    AddReputation(1);
                    EndKnock(KnockEnd.Friendly, k.line, "Saati söyledin, sevinerek evine gitti. Gece gece bunun için gelmiş. (+1 itibar)");
                    break;
                default:
                    k.stage = (int)KnockStage.Offer;
                    NotifyChanged();
                    break;
            }
            return ActionResult.Success();
        }

        /// <summary>İçeri dalan hırsız: alarm varsa kaçar, yoksa kasaya kilitlenmemiş saatlerden birini kapar.</summary>
        private void Rob(KnockState k, Rng rng)
        {
            State.lastRobberyDay = State.day; // aynı gece bir de soygun olmasın
            if (rng.Chance(NightKnocks.SaveChance(SecurityLevel)))
            {
                AddReputation(1);
                EndKnock(KnockEnd.Saved, "Alarm mı bu? Kaç, kaç!", (SecurityLevel > 0 ? "Alarm çaldı, hırsız arkasına bakmadan kaçtı." : "Bağırınca komşuların ışıkları yandı, hırsız kaçtı.") +
                                                                     " Bir şey alamadı. (+1 itibar)");
                return;
            }
            var locked = Security.Locked(State.inventory, SafeSlots);
            var exposed = State.inventory.FindAll(w => !locked.Contains(w));
            if (exposed.Count > 0)
            {
                var w = rng.Pick(exposed);
                State.inventory.Remove(w);
                RecordStolen(w, false, rng);
                k.lostModel = w.modelId;
                k.lost = w.MarketValue;
                k.insurance = InsurancePayout(new[] { w });
                EndKnock(KnockEnd.Robbed, k.line, w.Model.FullName + " gitti (değeri " + Money.Format(k.lost) + "). " +
                                                  (k.insurance > 0 ? "Sigorta " + Money.Format(k.insurance) + " ödedi." : "Sigortası da yoktu.") +
                                                  " Belki birkaç gün içinde mezatta çıkar.");
                return;
            }
            k.lost = Math.Min(State.money, Math.Max(50, Money.RoundNice(State.money * 0.08)));
            State.money -= k.lost;
            State.today.other -= k.lost;
            EndKnock(KnockEnd.Robbed, k.line, "Tezgâhta saat bulamayınca kasadan " + Money.Format(k.lost) + " alıp kaçtı.");
        }

        /// <summary>Kapıdakinin saatini al.</summary>
        public ActionResult BuyKnock()
        {
            var ok = CheckKnock(KnockStage.Offer);
            if (!ok.Ok) return ok;
            var k = State.knock;
            if (State.money < k.price) return ActionResult.Fail("Kasada " + Money.Format(k.price) + " yok.");
            var rng = Rng.For(State.seed, State.day, SaltKnockOpen + 100);
            if (k.watch.hot) k.watch.hotNoticeDay = State.day + rng.NextInt(1, 4);
            AddNightWatch(k.watch, k.price);
            EndKnock(KnockEnd.Bought, k.Kind == KnockKind.Bargain ? "Allah razı olsun ustam, hakkını helal et."
                : k.Kind == KnockKind.Treasure ? "Ona iyi bak evladım."
                : "Tamamdır. Hadi bana eyvallah.", k.watch.Model.FullName + " " + Money.Format(k.price) + "'ye alındı ve vitrine kondu. Hayırlısı!");
            return ActionResult.Success();
        }

        /// <summary>Dörtte üçünü teklif et (bir kez): razı olur, "son fiyat" der ya da kızıp gider.</summary>
        public ActionResult HaggleKnock()
        {
            var ok = CheckKnock(KnockStage.Offer);
            if (!ok.Ok) return ok;
            var k = State.knock;
            if (k.haggled) return ActionResult.Fail("Son fiyatını söyledi.");
            k.haggled = true;
            var rng = Rng.For(State.seed, State.day, SaltKnockHaggle);
            if (rng.Chance(NightKnocks.HaggleChance(k.Kind)))
            {
                k.price = HagglePrice(k);
                k.line = k.watch.fake || k.watch.hot ? "Tamam tamam, " + Money.Format(k.price) + ". Ver gitsin." : "Peki... " + Money.Format(k.price) + " olsun. Mecburum.";
            }
            else if (rng.Chance(NightKnocks.WalkChance))
            {
                EndKnock(KnockEnd.WalkedOff, "Yok artık. Bu paraya vereceğime sandıkta dursun.", "Teklifine kırıldı, saati cebine koyup gitti.");
                return ActionResult.Success();
            }
            else k.line = "Olmaz ustam. " + Money.Format(k.price) + " son fiyat.";
            NotifyChanged();
            return ActionResult.Success();
        }

        public static long HagglePrice(KnockState k) => Math.Max(50, Money.RoundNice(k.price * NightKnocks.HaggleRatio));

        public ActionResult DeclineKnock()
        {
            var ok = CheckKnock(KnockStage.Offer);
            if (!ok.Ok) return ok;
            EndKnock(KnockEnd.Declined, "Sen bilirsin. İyi geceler.", "Saati almadın, karanlıkta kayboldu.");
            return ActionResult.Success();
        }

        private void AddNightWatch(WatchItem w, long price)
        {
            State.money -= price;
            w.id = State.nextWatchId++;
            w.purchasePrice = price;
            w.acquiredDay = State.day;
            w.listPrice = DefaultListPrice(w);
            State.inventory.Add(w);
            State.today.bought++;
            State.today.spent += price;
            State.stats.watchesBought++;
            if (w.fake) State.stats.fakesBought++;
        }

        /// <summary>Kapıdakiyle iş bitti: gün sonu fişi yeni duruma göre düzelir.</summary>
        private void EndKnock(KnockEnd end, string line, string result)
        {
            var k = State.knock;
            k.stage = (int)KnockStage.Done;
            k.end = (int)end;
            k.line = line;
            k.result = result;
            State.today.moneyEnd = State.money;
            State.today.reputationEnd = State.reputation;
            NotifyChanged();
        }

        /// <summary>Kapıyı açmadıysan sabah kimi kaçırdığını (ya da neyden kurtulduğunu) duyarsın.</summary>
        private void KnockMorning()
        {
            var k = State.knock;
            if (k.day != State.day - 1 || k.End != KnockEnd.Ignored || k.watch == null) return;
            string watch = k.watch.Model.FullName;
            switch (k.Kind)
            {
                case KnockKind.Bargain:
                case KnockKind.Treasure:
                    AddNews("GECE KAPIYI ÇALAN", k.name + " saatini otogarda bir yolcuya satmış: " + watch + ", " + Money.Format(k.price) + ". Piyasası " +
                                                  Money.Format(k.watch.MarketValue) + ". Kapıyı açsaydın senin olacaktı.", true, "moon");
                    break;
                case KnockKind.Stolen:
                    AddNews("İYİ Kİ AÇMADIN", "Dün gece kapını çalan, çalıntı " + watch + " satmaya çalışırken yakalandı.", false, "shield");
                    break;
                case KnockKind.Fake:
                    AddNews("İYİ Kİ AÇMADIN", "Dün gece kapını çalan, kapı kapı sahte " + watch + " satan dolandırıcıymış.", false, "shield");
                    break;
                case KnockKind.Robber:
                    AddNews("İYİ Kİ AÇMADIN", "Dün gece saat bahanesiyle kapı açtıran bir soyguncu dolaşmış. Kapını açmadığın iyi oldu.", false, "shield");
                    break;
                case KnockKind.Riza:
                    AddNews("GECE KAPIYI ÇALAN", "Dalgın Rıza'ymış. Saati soracakmış, sabaha kadar merak etmiş.", false, "moon");
                    break;
                default:
                    AddNews("GECE KAPIYI ÇALAN", k.name + " yerde bulduğu saati sana getirmiş. Açan olmayınca karakola bırakmış.", false, "moon");
                    break;
            }
        }
    }
}
