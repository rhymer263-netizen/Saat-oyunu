using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>Film setine kiralık saat (bkz. <see cref="FilmSets"/>).</summary>
    public sealed partial class ShopGame
    {
        private const int SaltFilm = 18300;
        private const int SaltFilmBack = 18301;

        /// <summary>Bu sabah bekleyen set sorumlusu (yoksa null).</summary>
        public FilmJob FilmOffer =>
            State.films.Find(f => f.Status == FilmStatus.Offered && f.day == State.day && Phase == DayPhase.Morning);

        /// <summary>Saati sette olan iş (yoksa null).</summary>
        public FilmJob FilmAway => State.films.Find(f => f.Status == FilmStatus.Away);

        /// <summary>Bu sabah setten dönen iş (sabah notu ve haber için).</summary>
        public FilmJob FilmBackToday =>
            State.films.Find(f => (f.Status == FilmStatus.Returned || f.Status == FilmStatus.Lost) && f.resultDay == State.day);

        /// <summary>Sete verilebilecek saatler, en çok kira getiren başta.</summary>
        public List<WatchItem> FilmCandidates(FilmJob j)
        {
            var list = State.inventory.FindAll(w => FilmSets.Suits(j, w) && !IsWanted(w));
            list.Sort((a, b) => FilmFee(j, b).CompareTo(FilmFee(j, a)));
            return list;
        }

        public long FilmFee(FilmJob j, WatchItem w) => FilmSets.Fee(j, w, ValueToday(w));

        /// <summary>Bu sabah başka bir misafir var mı (tezgâha aynı anda tek kişi gelir)?</summary>
        private bool MorningTaken =>
            CollectorVisitToday || SeizureToday || OfferedOrder != null || MasterVisitToday || CompetitionToday || ShowToday || BrandToday ||
            FilmOffer != null || BulkOffer != null || MayorVisitToday;

        private void FilmMorning()
        {
            foreach (var f in State.films)
            {
                if (f.Status == FilmStatus.Offered && f.day < State.day) f.status = (int)FilmStatus.Declined;
                if (f.Status == FilmStatus.Away && State.day >= f.backDay) FilmReturns(f);
            }
            if (State.films.Count > 6) State.films.RemoveAll(f => !(f.Status == FilmStatus.Away || f.Status == FilmStatus.Offered) && f.resultDay < State.day);

            var rng = Rng.For(State.seed, State.day, SaltFilm);
            if (State.nextFilmDay <= 0) State.nextFilmDay = Math.Max(State.day, FilmSets.FirstDay) + rng.NextInt(0, 8);
            if (State.day < State.nextFilmDay || State.reputation < FilmSets.MinReputation || FilmAway != null || MorningTaken) return;
            if (!rng.Chance(FilmSets.DailyChance)) return;

            int maxTier = MaxTradeTier;
            var job = new FilmJob
            {
                status = (int)FilmStatus.Offered,
                day = State.day,
                days = rng.NextInt(3, 6),
                title = rng.Pick(FilmSets.Titles),
                movie = rng.Chance(0.35),
                role = rng.NextInt(0, FilmSets.Roles.Length),
                female = rng.Chance(0.55),
                look = rng.NextInt(0, int.MaxValue),
                minTier = Math.Max(0, maxTier - rng.NextInt(1, 3)),
            };
            job.who = Dialogue.RandomName(rng, job.female);
            // Tarz: vitrindeki uygun saatlerden birinin tarzı (boşuna gelmesin).
            var fit = FilmCandidates(job);
            if (fit.Count == 0) return;
            var cats = new List<WatchCategory>();
            foreach (var w in fit) foreach (var c in Trends.CategoriesOf(w.Model)) if (!cats.Contains(c)) cats.Add(c);
            job.category = cats.Count > 0 ? (int)rng.Pick(cats) : (int)WatchCategory.CelikBilezik;
            State.films.Add(job);
            State.nextFilmDay = State.day + rng.NextInt(FilmSets.GapMin, FilmSets.GapMax + 1);
        }

        /// <summary>Saati sete ver: kira peşin, saat birkaç gün yok.</summary>
        public ActionResult RentToFilm(int watchId)
        {
            var j = FilmOffer;
            if (j == null) return ActionResult.Fail("Setten gelen kimse yok.");
            var w = FindWatch(watchId);
            if (w == null) return ActionResult.Fail("Saat bulunamadı.");
            if (!FilmSets.Suits(j, w)) return ActionResult.Fail("Bu saat sete uygun değil.");
            j.value = ValueToday(w);
            j.fee = FilmFee(j, w);
            j.watch = w;
            j.status = (int)FilmStatus.Away;
            j.backDay = State.day + j.days;
            State.inventory.Remove(w);
            State.money += j.fee;
            State.today.other += j.fee;
            State.stats.filmRentals++;
            NotifyChanged();
            return ActionResult.Success(w.Model.FullName + " \"" + j.title + "\" setine gitti. Kira " + Money.Format(j.fee) + " kasada, saat " +
                                        j.days + " gün sonra döner.");
        }

        public ActionResult DeclineFilm()
        {
            var j = FilmOffer;
            if (j == null) return ActionResult.Fail("Setten gelen kimse yok.");
            j.status = (int)FilmStatus.Declined;
            NotifyChanged();
            return ActionResult.Success(j.who + ": \"Peki, başka saatçiye sorarız.\"");
        }

        /// <summary>Saat setten döner: çoğu zaman sağlam, bazen çizik; yapım tuttuysa artık ünlü.</summary>
        private void FilmReturns(FilmJob j)
        {
            var w = j.watch;
            j.watch = null;
            j.resultDay = State.day;
            if (w == null) { j.status = (int)FilmStatus.Returned; return; }
            var rng = Rng.For(State.seed, j.day, SaltFilmBack);
            if (rng.Chance(FilmSets.LostChance))
            {
                j.status = (int)FilmStatus.Lost;
                j.extra = Money.RoundNice(j.value * FilmSets.LostPay);
                State.money += j.extra;
                State.today.other += j.extra;
                AddNews("SETTE KAYBOLDU", w.Model.FullName + " \"" + j.title + "\" setinde kaybolmuş. Yapımcı özür diledi, bedelini fazlasıyla ödedi: " +
                                          Money.Format(j.extra) + ".", false, "camera");
                return;
            }

            j.status = (int)FilmStatus.Returned;
            j.hit = rng.Chance(FilmSets.HitChance);
            j.scratched = !w.HasDefect(WatchDefect.Cizik) && rng.Chance(FilmSets.ScratchChance);
            string body = w.Model.FullName + " \"" + j.title + "\" setinden döndü.";
            if (j.scratched)
            {
                w.defects |= (int)WatchDefect.Cizik;
                j.extra = Math.Max(20, Money.RoundNice(j.value * FilmSets.ScratchPay));
                State.money += j.extra;
                State.today.other += j.extra;
                body += " Çekimde çizilmiş, " + Money.Format(j.extra) + " tazminat ödediler.";
            }
            if (j.hit)
            {
                int fame = rng.NextInt(FilmSets.FameMin, FilmSets.FameMax + 1);
                w.fame = Math.Min(WatchItem.MaxFame, w.fame + fame);
                w.fameNote = "\"" + j.title + "\" " + (j.movie ? "filmindeki saat" : "dizisindeki saat");
                State.stats.filmHits++;
                AddReputation(FilmSets.HitReputation);
                State.followers += 40 + Math.Min(400, State.followers / 20);
                body += " " + (j.movie ? "Film gişede patladı" : "Dizi reyting rekoru kırdı") + ": saatin değeri +%" + fame + "!";
            }
            else if (!j.scratched) body += " Yapım pek ses getirmedi ama kira cebinde.";
            w.listPrice = Math.Max(w.listPrice, DefaultListPrice(w));
            State.inventory.Add(w);
            AddNews(j.hit ? "DİZİDEKİ SAAT SENDE" : "SAAT SETTEN DÖNDÜ", body, false, "camera");
            if (j.hit && j.movie) State.news[State.news.Count - 1].title = "FİLMDEKİ SAAT SENDE";
        }
    }
}
