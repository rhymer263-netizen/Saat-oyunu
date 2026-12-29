using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Müşterinin kişiliği: tipi (öğrenci, emekli, turist...), hikâyesi (arkadaşının saatini kırmış, iş görüşmesi var...),
    /// tekrar etmeyen konuşmaları ve ne alacağını bilmeyen kararsız müşteri (vitrinden saat göster, ikna et).
    /// </summary>
    public sealed partial class ShopGame
    {
        private const int SaltStoryBase = 8000;
        private const int SaltStoryModelBase = 8500;
        private const int SaltBrowseBase = 9000;
        private const int SaltTalkBase = 11000;

        /// <summary>Konuşma hafızası: aynı cümle kısa süre içinde tekrar söylenmez.</summary>
        private readonly Voice _voice = new Voice();

        /// <summary>Müşterinin tipine göre bir cümle söylemesi ihtimali (yoksa genel havuzdan).</summary>
        private const double PersonaLineChance = 0.7;
        /// <summary>Senaryolu müşterinin pazarlık ortasında hikâyesinden bahsetme ihtimali (bir kez).</summary>
        private const double StoryBeatChance = 0.6;
        /// <summary>Cümlenin başına müşterinin lafını ("Evladım, ") ekleme ihtimali.</summary>
        private const double TicChance = 0.3;

        private Negotiation NewDeal(Customer customer, Rng rng, long offer, long reservation, int patience, long listPrice)
        {
            var n = new Negotiation(customer, rng, offer, reservation, patience, listPrice);
            n.Talk = Rng.For(State.seed, State.day, SaltTalkBase + customer.Index);
            return n;
        }

        /// <summary>
        /// Müşterinin bu an için söyleyeceği cümle: önce hikâyesinden, sonra tipine özgü, sonra genel cümlelerden;
        /// yakında söylenmiş olanları atlar.
        /// </summary>
        private string Say(Negotiation n, LineKind kind, long price = 0, string watch = null)
        {
            var c = n.Customer;
            var talk = n.Talk ?? n.Rng;
            if (n.IsService)
            {
                // Servis müşterisi bakım ücretini pazarlık eder: kendi cümleleri var.
                var service = Services.Lines(kind);
                if (service != null) return Voice.Format(_voice.Pick(talk, new[] { service }), price, WatchName(c, watch), "");
            }
            var info = Personas.Get(c.Persona);
            var pools = new List<IReadOnlyList<string>>(4);

            if (c.Story != null)
            {
                var storyLines = c.Story.LinesFor(kind);
                if (storyLines == null && kind == LineKind.BuyerFullPrice) storyLines = c.Story.LinesFor(LineKind.BuyerOpening);
                bool counter = kind == LineKind.BuyerCounter || kind == LineKind.SellerCounter;
                if (storyLines != null && (!counter || !n.StoryBeat && talk.Chance(StoryBeatChance)))
                {
                    pools.Add(storyLines);
                    if (counter) n.StoryBeat = true;
                    // Hikâyenin kendisini anlatan cümleler başka havuza düşmez (tekrar etse de hikâye kaybolmasın).
                    if (kind == LineKind.BuyerOpening || kind == LineKind.BuyerFullPrice || kind == LineKind.StoryExact
                        || kind == LineKind.SellerOpening || kind == LineKind.BuyerNoMatch)
                        return Voice.Format(_voice.Pick(talk, pools.ToArray()), price, WatchName(c, watch), StoryExtra(c));
                }
            }

            var personaLines = info.LinesFor(kind);
            bool persona = personaLines != null && talk.Chance(PersonaLineChance);
            if (persona) pools.Add(personaLines);
            pools.Add(Dialogue.Lines(kind));
            if (!persona && personaLines != null) pools.Add(personaLines);

            string template = _voice.Pick(talk, pools.ToArray(), t => FullSet.LineFits(t, c.Watch));
            bool deal = kind == LineKind.SellerDeal || kind == LineKind.BuyerDeal;
            if (!deal && info.Tics.Length > 0 && talk.Chance(TicChance)) template = Voice.WithTic(talk.Pick(info.Tics), template);

            return Voice.Format(template, price, WatchName(c, watch), StoryExtra(c));
        }

        private static string WatchName(Customer c, string watch) => watch ?? (c.Watch != null ? c.Watch.Model.FullName : "");
        private static string StoryExtra(Customer c) => c.StoryModel != null ? c.StoryModel.FullName : "";

        /// <summary>Hazır bir havuzdan tekrar etmeyen cümle (kararsız müşteri tepkileri gibi).</summary>
        private string SayFrom(Negotiation n, IReadOnlyList<string> lines, long price = 0, string watch = null)
        {
            var talk = n.Talk ?? n.Rng;
            string template = _voice.Pick(talk, new[] { lines });
            return Voice.Format(template, price, WatchName(n.Customer, watch), StoryExtra(n.Customer));
        }

        /// <summary>
        /// Müşterinin tipini ve ismini belirle (oyunun rastgele akışını değiştirmez). İsimler sırayla dağıtılır:
        /// aynı gün iki Barış Bey gelmez, bir isim ancak günler sonra yeniden çıkar.
        /// </summary>
        private void ApplyPersona(Customer customer, District district)
        {
            customer.Persona = Personas.Roll(customer.Look, customer.Female, (int)customer.Tier, district.Id);
            string name = Personas.NameFor(customer.Persona, customer.Female, State.seed, State.day * Personas.NamesPerDay + customer.Index);
            customer.Name = Personas.Address(customer.Persona, name, customer.Female, district.Address);
        }

        /// <summary>Arada bir müşteri bir hikâyeyle gelir.</summary>
        private void RollStory(Customer customer)
        {
            if (customer.Celebrity != null || State.day < Stories.FirstDay) return;
            var rng = Rng.For(State.seed, State.day, SaltStoryBase + customer.Index);
            bool seller = customer.Kind == CustomerKind.Seller;
            if (!rng.Chance(seller ? Stories.SellerChance : Stories.BuyerChance)) return;
            customer.Story = Stories.Roll(rng, seller, customer.Persona);
        }

        /// <summary>
        /// Arkadaşının kırılan saati: çoğu zaman vitrindeki saatlerden biridir (aynısını bulabilir), bazen başka bir
        /// modeldir (ancak benzerini bulabilir).
        /// </summary>
        private WatchModel PickStoryModel(Customer customer)
        {
            var rng = Rng.For(State.seed, State.day, SaltStoryModelBase + customer.Index);
            int tier = (int)customer.Tier;
            var shop = new List<WatchItem>();
            foreach (var item in State.inventory)
            {
                if (item.IsBroken || item.KnownFake) continue;
                int diff = (int)item.Model.Tier - tier;
                if (diff < -1 || diff > 1) continue;
                if (item.listPrice > customer.Budget * 1.6) continue;
                shop.Add(item);
            }
            if (shop.Count > 0 && rng.Chance(Stories.FriendFromShopChance)) return rng.Pick(shop).Model;

            var models = Catalog.ModelsOfTier(customer.Tier);
            var branded = new List<WatchModel>();
            foreach (var m in models)
                if (m.IsBranded) branded.Add(m);
            return branded.Count > 0 ? rng.Pick(branded) : rng.Pick(models);
        }

        /// <summary>Alıcının tipine ve hikâyesine göre bir saatin puanı (uymuyorsa false: hiç bakmaz).</summary>
        private static bool StoryAndTasteScore(Customer customer, WatchItem item, out double score, out int similarity)
        {
            score = 0;
            similarity = 0;
            var story = customer.Story;
            if (story != null)
            {
                if (!story.Accepts(item.Model)) return false;
                if (story.WantsModel)
                {
                    similarity = Stories.Similarity(customer.StoryModel, item.Model);
                    if (similarity < Stories.SimilarEnough) return false;
                    score += similarity;
                }
                if (story.Prefer(item.Model)) score += 2.0;
            }
            var info = Personas.Get(customer.Persona);
            if (info.LikesModel(item.Model)) score += 1.2;
            if (info.DislikesModel(item.Model)) score -= 1.5;
            return true;
        }

        // =====================================================================
        //  Kararsız müşteri: vitrinden saat göster, ikna et
        // =====================================================================

        /// <summary>Kararsız müşteri başlat: ne alacağını bilmiyor, vitrinden saat göstermeni bekliyor.</summary>
        private Negotiation StartBrowsing(Customer customer, Rng rng, Rng browse, double willingness, bool haggler, int patience)
        {
            var n = NewDeal(customer, rng, 0, 0, patience, 0);
            var info = Personas.Get(customer.Persona);
            var b = new BrowseState
            {
                Rng = browse,
                Willingness = willingness,
                Haggler = haggler,
                Patience = patience,
                Pickiness = Browsing.RollPickiness(browse, customer.Persona),
            };

            var likes = new List<WatchCategory>();
            if (info.Likes.Length > 0) likes.Add(browse.Pick(info.Likes));
            else if (browse.Chance(0.6)) likes.Add((WatchCategory)browse.NextInt(0, 7));
            var dislikes = new List<WatchCategory>();
            if (info.Dislikes.Length > 0) dislikes.Add(browse.Pick(info.Dislikes));
            else if (browse.Chance(0.4)) dislikes.Add((WatchCategory)browse.NextInt(0, 7));
            dislikes.RemoveAll(likes.Contains);
            b.Likes = likes.ToArray();
            b.Dislikes = dislikes.ToArray();

            b.Left = b.MaxLeft = Browsing.RollLooks(browse, b.Pickiness);
            b.Hint = Browsing.Hint(n.Talk, b.Pickiness, b.Likes, b.Dislikes, Money.RoundNice(customer.Budget));
            n.Browse = b;
            string hint = b.Hint;
            if (info.Tics.Length > 0 && n.Talk.Chance(0.5)) hint = Voice.WithTic(n.Talk.Pick(info.Tics), hint);
            n.Line = RegularGreeting(customer, rng) + hint;
            return n;
        }

        /// <summary>Kararsız müşteriye vitrinden bir saat göster: beğenirse pazarlık başlar.</summary>
        public ActionResult ShowWatch(int watchId)
        {
            var n = _current;
            if (Phase != DayPhase.Open || n == null || !n.Browsing) return ActionResult.Fail("Şu an saat bakan bir müşteri yok.");
            var b = n.Browse;
            var watch = FindWatch(watchId);
            if (watch == null) return ActionResult.Fail("Saat bulunamadı.");
            if (b.WasShown(watchId)) return ActionResult.Fail("Bu saate zaten baktı.");

            b.ShownIds.Add(watchId);
            b.LastShown = watchId;
            b.Left--;
            var customer = n.Customer;

            if (watch.fake && !watch.KnownFake)
            {
                // Müşteri saati yakından inceler ve taklit olduğunu anlar: dükkânın adı kötüye çıkar.
                b.Reactions[watchId] = Taste.Dislike;
                b.Active = false;
                RevealFake(watch);
                AddReputation(-Fakes.SoldFakeReputation);
                customer.Watch = watch;
                customer.MarketValue = watch.MarketValue;
                n.State = DealState.NoMatch;
                n.Line = Dialogue.BuyerSpotsFakeLine(n.Talk, watch.Model.FullName);
                n.ResultText = "Müşteri gösterdiğin " + watch.Model.FullName + " saatinin sahte olduğunu anladı! İtibar -" +
                               Fakes.SoldFakeReputation + ". Saat artık taklit fiyatında (" + Money.Format(watch.MarketValue) + ").";
                State.today.missedBuyers++;
                Resolve(n);
                NotifyChanged();
                return ActionResult.Success(n.ResultText);
            }

            TasteReason reason;
            WatchCategory? category;
            var taste = Judge(n, watch, out reason, out category);
            b.Reactions[watchId] = taste;
            b.LastReason = reason;

            if (taste == Taste.Like)
            {
                OpenBrowseDeal(n, watch, Browsing.LoveWillingness, Browsing.LoveLines, false);
                NotifyChanged();
                return ActionResult.Success();
            }

            n.Line = taste == Taste.Meh
                ? SayFrom(n, Browsing.MehLines(reason), 0, watch.Model.FullName)
                : Browsing.DislikeLine(n.Talk, reason, category);
            EndBrowseIfDone(n);
            NotifyChanged();
            return ActionResult.Success();
        }

        /// <summary>Kararsız kaldığı saat için müşteriyi ikna etmeyi dene (her saatte bir kez).</summary>
        public ActionResult Pitch()
        {
            var n = _current;
            if (Phase != DayPhase.Open || n == null || !n.Browsing) return ActionResult.Fail("Şu an saat bakan bir müşteri yok.");
            var b = n.Browse;
            if (!b.CanPitch) return ActionResult.Fail("İkna edilecek bir saat yok. Önce bir saat göster.");
            int id = b.LastShown;
            var watch = FindWatch(id);
            if (watch == null) return ActionResult.Fail("Saat bulunamadı.");
            b.Pitched.Add(id);

            if (b.Rng.Chance(PitchChance(n, watch)))
            {
                b.Reactions[id] = Taste.Like;
                State.stats.pitchesWon++;
                OpenBrowseDeal(n, watch, Browsing.PitchedWillingness, Browsing.PitchWinLines, true);
                NotifyChanged();
                return ActionResult.Success("İkna ettin! Şimdi fiyatta anlaşın.");
            }

            b.Reactions[id] = Taste.Dislike;
            b.Left--;
            n.Line = SayFrom(n, Browsing.PitchFailLines, 0, watch.Model.FullName);
            EndBrowseIfDone(n);
            NotifyChanged();
            return ActionResult.Success();
        }

        /// <summary>İkna etme şansı: müşterinin ne kadar zor beğendiğine, tipine ve saatin zevkine uymasına bağlı.</summary>
        public double PitchChance(Negotiation n, WatchItem watch)
        {
            var b = n?.Browse;
            if (b == null || b.Pickiness == Pickiness.Begenmez) return 0;
            double chance = Browsing.PitchChance(b.Pickiness) + Personas.Get(n.Customer.Persona).Pitch;
            foreach (var c in b.Likes)
                if (Trends.Matches(watch.Model, c)) chance += 0.1;
            return Math.Max(0, Math.Min(0.95, chance));
        }

        /// <summary>Daha gösterilmemiş saat kaldı mı?</summary>
        private bool AnyUnshown(BrowseState b)
        {
            foreach (var w in State.inventory)
                if (!b.WasShown(w.id)) return true;
            return false;
        }

        /// <summary>Bakacak hakkı ya da gösterilecek saat kalmadıysa (ve ikna edilecek saat yoksa) müşteri gider.</summary>
        private void EndBrowseIfDone(Negotiation n)
        {
            var b = n.Browse;
            if (b.CanPitch) return;
            bool tired = b.Left <= 0;
            if (!tired && AnyUnshown(b)) return;
            b.Active = false;
            n.State = DealState.NoMatch;
            n.Line += " " + SayFrom(n, tired ? Browsing.GiveUpLines : Browsing.NothingLeftLines);
            n.ResultText = "Gösterdiğin saatlerin hiçbirini beğenmedi, eli boş gitti.";
            State.today.missedBuyers++;
            Resolve(n);
        }

        /// <summary>Müşteri bir saati beğendi: o saat için pazarlık başlar.</summary>
        private void OpenBrowseDeal(Negotiation n, WatchItem watch, double willingnessBonus, IReadOnlyList<string> lines, bool pitched)
        {
            var b = n.Browse;
            var customer = n.Customer;
            b.Active = false;
            customer.Watch = watch;
            customer.MarketValue = ValueToday(watch); // trend ve kur dahil
            double trend = TrendMultiplier(watch.Model);
            if (trend > 1.0) customer.Budget = Money.RoundNice(customer.Budget * trend);

            long list = watch.listPrice;
            long reservation = Math.Min(customer.Budget, Money.RoundNice(customer.MarketValue * Margins.Willing(b.Willingness + willingnessBonus, watch.Model)));
            long ceiling = Math.Max(Money.StepFor(list), Math.Min(reservation, list));
            bool haggler = b.Haggler || pitched;
            long offer = list <= reservation && !haggler ? list : Money.RoundNice(ceiling * b.Rng.NextRange(0.8, 0.95));
            if (offer > ceiling || offer <= 0) offer = ceiling;
            n.Restart(offer, ceiling, Math.Max(2, b.Patience), list);
            n.Line = SayFrom(n, lines, offer, watch.Model.FullName);
        }

        /// <summary>Bütçenin bu katından pahalı saate kararsız müşteri bakmaz bile.</summary>
        private const double BrowseBudgetLimit = 1.35;

        /// <summary>Bu saatin etiketi kararsız müşterinin bütçesini çok aşıyor mu (gösterirsen bir bakış boşa gider)?</summary>
        public bool OverBudget(Negotiation n, WatchItem watch) =>
            n != null && watch != null && watch.Model != null
            && watch.listPrice > n.Customer.Budget * TrendMultiplier(watch.Model) * BrowseBudgetLimit;

        /// <summary>Kararsız müşteri gösterilen saati beğendi mi?</summary>
        private Taste Judge(Negotiation n, WatchItem watch, out TasteReason reason, out WatchCategory? category)
        {
            var customer = n.Customer;
            var b = n.Browse;
            category = null;
            reason = TasteReason.None;
            if (watch.IsBroken)
            {
                reason = TasteReason.Broken;
                return Taste.Dislike;
            }
            if (watch.KnownFake)
            {
                reason = TasteReason.Fake;
                return Taste.Dislike;
            }

            int diff = (int)watch.Model.Tier - (int)customer.Tier;
            double trend = TrendMultiplier(watch.Model);
            double budget = customer.Budget * trend;
            if (OverBudget(n, watch))
            {
                reason = TasteReason.TooExpensive;
                return Taste.Dislike;
            }
            if (diff >= 2)
            {
                reason = TasteReason.TooFancy;
                return Taste.Dislike;
            }
            if (diff <= -2)
            {
                reason = TasteReason.TooSimple;
                return Taste.Dislike;
            }

            double score = diff == 0 ? 1.0 : 0.3;
            double worst = 0;
            if (diff < 0)
            {
                reason = TasteReason.TooSimple;
                worst = 0.7;
            }
            if (watch.listPrice > budget)
            {
                score -= 0.8;
                if (0.8 > worst) { reason = TasteReason.Pricey; worst = 0.8; }
            }
            foreach (var c in b.Likes)
                if (Trends.Matches(watch.Model, c)) score += 1.4;
            foreach (var c in b.Dislikes)
            {
                if (!Trends.Matches(watch.Model, c)) continue;
                score -= 2.2;
                if (2.2 > worst) { reason = TasteReason.Category; category = c; worst = 2.2; }
            }
            var info = Personas.Get(customer.Persona);
            if (info.LikesModel(watch.Model)) score += 0.4;
            if (info.DislikesModel(watch.Model)) score -= 0.5;
            if (watch.Condition <= WatchCondition.Yipranmis)
            {
                score -= 0.6;
                if (0.6 > worst) { reason = TasteReason.Worn; worst = 0.6; }
            }
            if (trend > 1.0) score += 0.6;
            if (watch.FullSetComplete) score += 0.3;
            score += (Personas.Hash(customer.Look, watch.id) % 1000 / 1000.0 - 0.5) * 1.4;

            Browsing.Thresholds(b.Pickiness, out double like, out double meh);
            if (score >= like) return Taste.Like;
            return score >= meh ? Taste.Meh : Taste.Dislike;
        }
    }
}
