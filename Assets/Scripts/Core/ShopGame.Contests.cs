using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>Ayda bir gelen üç davet: Hikmet Usta'nın sınavı, Tamirciler Kupası ve "Kaç Para Eder?" yayını.</summary>
    public sealed partial class ShopGame
    {
        private const int SaltExam = 45;
        private const int SaltCompetition = 46;
        private const int SaltShowGuests = 18100;
        private const int SaltShowRounds = 18101;

        // =====================================================================
        //  Usta-çırak sınavı
        // =====================================================================

        /// <summary>Bu sabah usta dükkânda, sınav teklifi bekliyor.</summary>
        public bool MasterVisitToday =>
            Phase == DayPhase.Morning && Calendar.IsMasterVisitDay(State.seed, State.day) && State.examMonth != MonthNumber + 1;

        /// <summary>Ustanın getirdiği saat ve kusuru (her seferinde aynı).</summary>
        public WatchItem ExamWatch(out WatchDefect defect) =>
            Contests.ExamWatch(Rng.For(State.seed, State.day, SaltExam), MarketMaxTier, out defect);

        /// <summary>Saatin hikâyesi (ay ay değişir). Oyun tohumu eksi de olabilir: işaretsiz bölünür.</summary>
        public string ExamStory => Contests.ExamStories[(int)((unchecked((uint)State.seed) % 97u + (uint)MonthNumber) % (uint)Contests.ExamStories.Length)];

        private bool ExamStarted => State.examTryDay == State.day;

        private void StartExamDay()
        {
            if (ExamStarted) return;
            State.examTryDay = State.day;
            State.examLooks = State.examGuess = 0;
        }

        /// <summary>Bu muayene yapıldı mı?</summary>
        public bool ExamLooked(Contests.Look look) => ExamStarted && (State.examLooks & (1 << (int)look)) != 0;

        public int ExamLooksLeft
        {
            get
            {
                int n = Contests.ExamLooks;
                for (int i = 0; i < Contests.LookNames.Length; i++) if (ExamLooked((Contests.Look)i)) n--;
                return Math.Max(0, n);
            }
        }

        /// <summary>Saati muayene et (en çok iki muayene). Dönen metin görülendir.</summary>
        public ActionResult ExamInspect(Contests.Look look)
        {
            if (!MasterVisitToday) return ActionResult.Fail("Usta bugün gelmedi.");
            if (ExamDiagnosed) return ActionResult.Fail("Teşhisini söyledin.");
            WatchDefect defect;
            ExamWatch(out defect);
            if (!ExamLooked(look))
            {
                if (ExamLooksLeft == 0) return ActionResult.Fail("Muayene hakkın bitti, kararını ver.");
                StartExamDay();
                State.examLooks |= 1 << (int)look;
                NotifyChanged();
            }
            return ActionResult.Success(Contests.LookText(look, defect));
        }

        public bool ExamDiagnosed => ExamStarted && State.examGuess != 0;

        /// <summary>Teşhis doğru mu? (Doğruysa usta tamirde acele ettirmez.)</summary>
        public bool ExamKnown
        {
            get
            {
                WatchDefect defect;
                ExamWatch(out defect);
                return ExamDiagnosed && State.examGuess == (int)defect;
            }
        }

        /// <summary>"Nesi var bunun evlat?" Cevap bir kez verilir.</summary>
        public ActionResult ExamDiagnose(WatchDefect guess)
        {
            if (!MasterVisitToday) return ActionResult.Fail("Usta bugün gelmedi.");
            if (ExamDiagnosed) return ActionResult.Fail("Teşhisini söyledin.");
            if (Repairs.Get(guess) == null) return ActionResult.Fail("Böyle bir dert yok.");
            StartExamDay();
            State.examGuess = (int)guess;
            NotifyChanged();
            return ExamKnown ? ActionResult.Success("Bildin evlat!") : ActionResult.Fail("Yok evlat, bir daha bak.");
        }

        /// <summary>Sınavı reddet (usta gider).</summary>
        public ActionResult DeclineExam()
        {
            if (!MasterVisitToday) return ActionResult.Fail("Usta bugün gelmedi.");
            State.examMonth = MonthNumber + 1;
            State.examStars = -1;
            NotifyChanged();
            return ActionResult.Success(Contests.MasterName + ": \"Peki evlat, başka sefere.\"");
        }

        /// <summary>
        /// Sınavın sonucu (mini oyun puanı, zorlukla hesaplanmış). 3 yıldız: mühür ve sıradaki hediye; 2 yıldız: itibar.
        /// </summary>
        public ActionResult FinishExam(double score)
        {
            if (!MasterVisitToday) return ActionResult.Fail("Usta bugün gelmedi.");
            WatchDefect defect;
            ExamWatch(out defect);
            var grade = Repairs.Grade(defect, Math.Max(0, score));
            int stars = grade == RepairGrade.Perfect ? 3 : grade == RepairGrade.Good ? 2 : grade == RepairGrade.Ok ? 1 : 0;
            State.examMonth = MonthNumber + 1;
            State.examStars = stars;
            string msg;
            if (stars == 3)
            {
                var reward = NextRareReward();
                State.examsPassed++;
                if (reward.Id == "isvicre_parca")
                {
                    foreach (var r in Repairs.All)
                    {
                        State.supplies[Repairs.SupplySlot(r.Defect, 3)] += 2;
                        State.supplies[Repairs.SupplySlot(r.Defect, 4)] += 2;
                    }
                }
                if (!State.rareTools.Contains(reward.Id)) State.rareTools.Add(reward.Id);
                AddReputation(ExamPerfectReputation);
                msg = Contests.MasterName + ": \"Aferin evlat, eline sağlık!\" Hediye: " + reward.Name + " — " + reward.Description;
            }
            else if (stars == 2)
            {
                AddReputation(Contests.ExamGoodReputation);
                msg = Contests.MasterName + ": \"Fena değil, ama daha hızlı olmalısın.\" İtibar +" + Contests.ExamGoodReputation + ".";
            }
            else
            {
                AddReputation(Contests.ExamTryReputation);
                msg = Contests.MasterName + ": \"Daha çok çalışman lazım. Gelecek ay yine uğrarım.\"";
            }
            NotifyChanged();
            return stars == 3 ? ActionResult.Success(msg) : ActionResult.Fail(msg);
        }

        public const int ExamPerfectReputation = 5;

        /// <summary>Sınavı 3 yıldızla geçersen ustanın vereceği hediye.</summary>
        public RareTool NextExamReward => NextRareReward();

        /// <summary>Sıradaki nadir ödül: önce aletler, sonra (tekrar tekrar) parça seti.</summary>
        private RareTool NextRareReward()
        {
            foreach (var t in Contests.RareTools)
                if (t.Id != "isvicre_parca" && !State.rareTools.Contains(t.Id)) return t;
            return Contests.GetRareTool("isvicre_parca");
        }

        /// <summary>Ustanın mührü: her anlaşmada ek itibar şansı.</summary>
        private double SealRepChance => State.rareTools.Contains("usta_muhru") ? 0.08 : 0;

        // =====================================================================
        //  Tamirciler Kupası
        // =====================================================================

        /// <summary>Bugün kupa var ve henüz katılmadın (sadece sabah).</summary>
        public bool CompetitionToday =>
            Phase == DayPhase.Morning && Calendar.IsCompetitionDay(State.seed, State.day) && State.competitionMonth != MonthNumber + 1;

        /// <summary>Kupaya girildi ama bitmedi: sıradaki maç bekliyor.</summary>
        public bool CompetitionRunning =>
            Phase == DayPhase.Morning && State.competitionMonth == MonthNumber + 1 && State.competitionPlace == 0 &&
            Calendar.IsCompetitionDay(State.seed, State.day);

        /// <summary>Bugünkü kupa bitti (ağaç hâlâ asılı).</summary>
        public bool CompetitionDoneToday =>
            State.competitionMonth == MonthNumber + 1 && State.competitionPlace != 0 && Calendar.IsCompetitionDay(State.seed, State.day);

        public long CompetitionFee => Contests.EntryFee(MarketMaxTier);

        private Bracket _cup;
        private int _cupDay = -1, _cupTier;

        /// <summary>Bugünkü eleme ağacı (her açılışta aynı).</summary>
        public Bracket Cup
        {
            get
            {
                if (_cup == null || _cupDay != State.day || _cupTier != MarketMaxTier)
                {
                    _cupDay = State.day;
                    _cupTier = MarketMaxTier;
                    _cup = new Bracket(State.seed, State.day, SaltCompetition, _cupTier);
                }
                return _cup;
            }
        }

        /// <summary>Kupadaki sıradaki tur (0 çeyrek final, 1 yarı final, 2 final).</summary>
        public int CupRound => Math.Min(Bracket.Rounds - 1, State.cupScores.Count);

        /// <summary>Sıradaki rakip (kupa sürerken).</summary>
        public Rival CupRival
        {
            get
            {
                int who = Cup.Opponent(CupRound, State.cupScores);
                return who >= 0 ? Rivals.All[who] : null;
            }
        }

        /// <summary>Son kupayı alan rakip; oyuncuysa null. Hiç oynanmadıysa Kenan.</summary>
        public Rival LastChampion => string.IsNullOrEmpty(State.cupChampion) ? Rivals.Get("kenan") : Rivals.Get(State.cupChampion);

        /// <summary>Bir rakiple aradaki skor.</summary>
        public RivalRecord RecordOf(string rival) => State.rivals.Find(r => r.id == rival) ?? new RivalRecord { id = rival };

        public ActionResult EnterCompetition()
        {
            if (!CompetitionToday) return ActionResult.Fail("Bugün kupa yok.");
            long fee = CompetitionFee;
            if (State.money < fee) return ActionResult.Fail("Katılım ücreti için paran yetmiyor (" + Money.Format(fee) + ").");
            State.money -= fee;
            State.today.other -= fee;
            State.competitionMonth = MonthNumber + 1;
            State.competitionPlace = 0;
            State.cupScores.Clear();
            NotifyChanged();
            return ActionResult.Success();
        }

        /// <summary>
        /// Sıradaki maç oynandı. Kazanırsan üst dala çıkarsın; elenir ya da finali kazanırsan derece, ödül ve itibar yazılır.
        /// Kupa sürmüyorsa null.
        /// </summary>
        public MatchResult PlayMatch(double score)
        {
            if (!CompetitionRunning) return null;
            var cup = Cup;
            int round = CupRound;
            var rival = CupRival;
            if (rival == null) return null;
            score = Math.Round(Math.Max(0, Math.Min(1, score)), 2);
            State.cupScores.Add(score);
            var r = new MatchResult
            {
                Round = round, Rival = rival, Mine = score, Theirs = cup.ScoreOf(Rivals.IndexOf(rival.Id), round),
            };
            r.Won = Bracket.Beats(r.Mine, r.Theirs);
            var record = State.rivals.Find(x => x.id == rival.Id);
            if (record == null) State.rivals.Add(record = new RivalRecord { id = rival.Id });
            if (r.Won) record.wins++;
            else record.losses++;

            int place = cup.PlaceOf(State.cupScores);
            if (place != 0) FinishCup(r, place);
            NotifyChanged();
            return r;
        }

        private void FinishCup(MatchResult r, int place)
        {
            r.Over = true;
            r.Place = place;
            State.competitionPlace = place;
            int champion = Cup.Champion(State.cupScores);
            State.cupChampion = champion == Bracket.Player ? "sen" : champion >= 0 ? Rivals.All[champion].Id : State.cupChampion;
            if (place > 3) return;
            r.Reputation = Contests.PlaceReputation[place - 1];
            r.Prize = CompetitionFee * Contests.PrizeMultiplier[place - 1];
            AddReputation(r.Reputation);
            if (r.Prize > 0)
            {
                State.money += r.Prize;
                State.today.other += r.Prize;
            }
            State.trophies.Add(new Trophy { day = State.day, place = place });
            string text = place == 1 ? "Finalde " + r.Rival.FullName + "'ı geçtin, kupa dükkânının rafında!"
                : place == 2 ? "Finalde " + r.Rival.FullName + "'a kaybettin ama gümüş madalya senin." : "Yarı finale kadar geldin, bronz madalya rafta.";
            text += " İtibar +" + r.Reputation + (r.Prize > 0 ? ", ödül " + Money.Format(r.Prize) : "") + ".";
            AddNews(place == 1 ? "KUPA SENİN!" : place == 2 ? "KUPADA İKİNCİLİK" : "KUPADA YARI FİNAL", text, false, "trophy");
        }

        /// <summary>Kazanılan kupalar (birincilikler).</summary>
        public int Cups => State.trophies.FindAll(t => t.place == 1).Count;

        /// <summary>Kupalardan gelen ek itibar şansı (her anlaşmada).</summary>
        private double TrophyRepChance => Cups * Contests.TrophyRepChance;

        // =====================================================================
        //  "Kaç Para Eder?" yayını
        // =====================================================================

        /// <summary>Bu sabah yayın var, stüdyo seni bekliyor.</summary>
        public bool ShowToday =>
            Phase == DayPhase.Morning && Calendar.IsShowDay(State.seed, State.day) && State.showMonth != MonthNumber + 1;

        public bool ShowRunning =>
            Phase == DayPhase.Morning && State.showMonth == MonthNumber + 1 && State.showPlace == 0 && Calendar.IsShowDay(State.seed, State.day);

        /// <summary>Yayının dükkâna getirdiği fazla müşteri (kazandıktan sonra birkaç gün).</summary>
        public int ShowCustomers =>
            State.showFameDay > 0 && State.day >= State.showFameDay && State.day < State.showFameDay + PriceShow.FameDays ? PriceShow.FameCustomers : 0;

        private ShowGuest[] _showGuests;
        private List<ShowRound> _showRounds;
        private int _showDay = -1, _showTier;

        private void LoadShow()
        {
            if (_showRounds != null && _showDay == State.day && _showTier == MarketMaxTier) return;
            _showDay = State.day;
            _showTier = MarketMaxTier;
            _showGuests = PriceShow.PickGuests(Rng.For(State.seed, State.day, SaltShowGuests));
            _showRounds = PriceShow.Make(Rng.For(State.seed, State.day, SaltShowRounds), _showTier, _showGuests);
        }

        /// <summary>Bugünkü iki rakip.</summary>
        public ShowGuest[] ShowGuests
        {
            get
            {
                LoadShow();
                return _showGuests;
            }
        }

        public List<ShowRound> ShowRounds
        {
            get
            {
                LoadShow();
                return _showRounds;
            }
        }

        /// <summary>Sıradaki saat (0-4).</summary>
        public int ShowRoundIndex => Math.Min(PriceShow.Rounds - 1, State.showGuesses.Count);

        /// <summary>Birincinin para ödülü.</summary>
        public long ShowPrize => Contests.EntryFee(MarketMaxTier) * PriceShow.PrizeMultiplier[0];

        /// <summary>Şimdiye kadarki puanlar: 0 sen, 1 ve 2 konuklar.</summary>
        public int[] ShowPoints()
        {
            var total = new int[3];
            for (int i = 0; i < State.showGuesses.Count; i++)
            {
                var p = PriceShow.Points(ShowRounds[i], i, State.showGuesses[i], out _);
                for (int k = 0; k < 3; k++) total[k] += p[k];
            }
            return total;
        }

        public ActionResult EnterShow()
        {
            if (!ShowToday) return ActionResult.Fail("Bugün yayın yok.");
            State.showMonth = MonthNumber + 1;
            State.showPlace = 0;
            State.showHint = 0;
            State.showGuesses.Clear();
            NotifyChanged();
            return ActionResult.Success();
        }

        /// <summary>Telefon hakkı duruyor mu, bu turda mı kullanıldı?</summary>
        public bool ShowHintLeft => ShowRunning && State.showHint == 0;
        public bool ShowHintNow => ShowRunning && State.showHint == State.showGuesses.Count + 1;

        /// <summary>Telefonla Hikmet Usta'yı ara: bu saat için bir fiyat aralığı söyler (yayında bir kez).</summary>
        public ActionResult UseShowHint()
        {
            if (!ShowHintLeft) return ActionResult.Fail("Telefon hakkını kullandın.");
            State.showHint = State.showGuesses.Count + 1;
            NotifyChanged();
            return ActionResult.Success();
        }

        /// <summary>Tahminini söyle. Beşinci saatten sonra derece ve ödüller yazılır. Yayın yoksa null.</summary>
        public ShowTurn GuessPrice(long guess)
        {
            if (!ShowRunning) return null;
            int i = ShowRoundIndex;
            var round = ShowRounds[i];
            guess = Math.Max(round.Low, Math.Min(round.High, guess));
            State.showGuesses.Add(guess);
            int winner;
            var t = new ShowTurn
            {
                Round = i, Value = round.Value, Guesses = new[] { guess, round.Guesses[0], round.Guesses[1] },
                Points = PriceShow.Points(round, i, guess, out winner), Bullseye = new bool[3],
            };
            t.Winner = winner;
            for (int k = 0; k < 3; k++) t.Bullseye[k] = PriceShow.IsBull(t.Guesses[k], round.Value);
            if (State.showGuesses.Count >= PriceShow.Rounds) FinishShow(t);
            NotifyChanged();
            return t;
        }

        private void FinishShow(ShowTurn t)
        {
            // Puan eşitse toplamda fiyata daha yakın olan önde
            var points = ShowPoints();
            var off = new double[3];
            for (int i = 0; i < PriceShow.Rounds; i++)
            {
                var r = ShowRounds[i];
                off[0] += PriceShow.Off(State.showGuesses[i], r.Value);
                for (int k = 0; k < 2; k++) off[k + 1] += PriceShow.Off(r.Guesses[k], r.Value);
            }
            int place = 1;
            for (int k = 1; k < 3; k++) if (points[k] > points[0] || points[k] == points[0] && off[k] < off[0]) place++;
            State.showPlace = place;
            if (place == 1) State.showWins++;
            PayShow(t, place, PriceShow.Title);
        }

        /// <summary>Yayının sonu: ödül, takipçi, itibar; birinciye birkaç gün "sizi ekranda gördük" müşterisi.</summary>
        private void PayShow(ShowResult t, int place, string title)
        {
            t.Over = true;
            t.Place = place;
            t.Prize = Contests.EntryFee(MarketMaxTier) * PriceShow.PrizeMultiplier[place - 1];
            t.Reputation = PriceShow.Reputation[place - 1];
            t.Followers = Math.Max(PriceShow.MinFollowers[place - 1], (int)(State.followers * PriceShow.FollowerShare[place - 1]));
            State.money += t.Prize;
            State.today.other += t.Prize;
            State.followers += t.Followers;
            AddReputation(t.Reputation);
            if (place != 1) return;
            State.showFameDay = State.day;
            AddNews("EKRANLARIN SAATÇİSİ", title + " birincisi sensin! Ödül " + Money.Format(t.Prize) + ", +" + t.Followers +
                                           " takipçi. Üç gün dükkâna seni ekranda görenler uğrayacak.", false, "play");
        }

        // ------------------------------------------------------------------
        //  Televizyonda "Hangi Marka?"

        public bool BrandToday =>
            Phase == DayPhase.Morning && Calendar.IsBrandDay(State.seed, State.day) && State.brandMonth != MonthNumber + 1;

        public bool BrandRunning =>
            Phase == DayPhase.Morning && State.brandMonth == MonthNumber + 1 && State.brandPlace == 0 && Calendar.IsBrandDay(State.seed, State.day);

        private ShowGuest[] _brandGuests;
        private List<BrandRound> _brandRounds;
        private int _brandDay = -1, _brandTier;

        private void LoadBrand()
        {
            if (_brandRounds != null && _brandDay == State.day && _brandTier == MarketMaxTier) return;
            _brandDay = State.day;
            _brandTier = MarketMaxTier;
            _brandGuests = PriceShow.PickGuests(Rng.For(State.seed, State.day, SaltShowGuests));
            _brandRounds = BrandShow.Make(Rng.For(State.seed, State.day, SaltShowRounds), _brandTier, _brandGuests);
        }

        /// <summary>Bugünkü iki rakip.</summary>
        public ShowGuest[] BrandGuests
        {
            get
            {
                LoadBrand();
                return _brandGuests;
            }
        }

        public List<BrandRound> BrandRounds
        {
            get
            {
                LoadBrand();
                return _brandRounds;
            }
        }

        /// <summary>Sıradaki saat (0-4) ve kaçıncı aşamada olduğu.</summary>
        public int BrandRoundIndex => Math.Min(BrandShow.Rounds - 1, State.brandAnswers.Count);
        public int BrandStage => State.brandStage;

        /// <summary>Şimdiye kadarki puanlar: 0 sen, 1 ve 2 konuklar.</summary>
        public int[] BrandPoints()
        {
            var total = new int[3];
            for (int i = 0; i < State.brandAnswers.Count; i++)
            {
                var p = BrandShow.Points(BrandRounds[i], i, State.brandAnswers[i]);
                for (int k = 0; k < 3; k++) total[k] += p[k];
            }
            return total;
        }

        public ActionResult EnterBrand()
        {
            if (!BrandToday) return ActionResult.Fail("Bugün yayın yok.");
            State.brandMonth = MonthNumber + 1;
            State.brandPlace = State.brandHint = State.brandStage = 0;
            State.brandAnswers.Clear();
            NotifyChanged();
            return ActionResult.Success();
        }

        /// <summary>Saatin bir sonraki aşamasını açtır (doğru cevabın puanı düşer).</summary>
        public ActionResult BrandReveal()
        {
            if (!BrandRunning) return ActionResult.Fail("Yayın bitti.");
            if (State.brandStage >= BrandShow.Stages - 1) return ActionResult.Fail("Açılacak bir şey kalmadı.");
            State.brandStage++;
            NotifyChanged();
            return ActionResult.Success();
        }

        public bool BrandHintLeft => BrandRunning && State.brandHint == 0;
        public bool BrandHintNow => BrandRunning && State.brandHint == State.brandAnswers.Count + 1;

        /// <summary>Telefonla Hikmet Usta'yı ara: iki yanlış şıkkı eler (yayında bir kez).</summary>
        public ActionResult UseBrandHint()
        {
            if (!BrandHintLeft) return ActionResult.Fail("Telefon hakkını kullandın.");
            State.brandHint = State.brandAnswers.Count + 1;
            NotifyChanged();
            return ActionResult.Success();
        }

        /// <summary>Şu şık bu turda ustanın elediklerinden mi?</summary>
        public bool BrandRemoved(int choice) => BrandHintNow && Array.IndexOf(BrandRounds[BrandRoundIndex].Removed, choice) >= 0;

        /// <summary>Cevabını yaz (0-3). Beşinci saatten sonra derece ve ödüller yazılır. Yayın yoksa null.</summary>
        public BrandTurn AnswerBrand(int choice)
        {
            if (!BrandRunning || choice < 0 || choice >= BrandShow.ChoiceCount || BrandRemoved(choice)) return null;
            int i = BrandRoundIndex, code = BrandShow.Code(State.brandStage, choice);
            var round = BrandRounds[i];
            State.brandAnswers.Add(code);
            var t = new BrandTurn
            {
                Round = i, Brand = round.Choices[round.Answer],
                Picks = new[] { round.Choices[choice], round.Choices[round.Picks[0]], round.Choices[round.Picks[1]] },
                Stages = new[] { State.brandStage, round.Stages[0], round.Stages[1] },
                Right = new[] { choice == round.Answer, round.Picks[0] == round.Answer, round.Picks[1] == round.Answer },
                Points = BrandShow.Points(round, i, code),
            };
            State.brandStage = 0;
            if (State.brandAnswers.Count >= BrandShow.Rounds)
            {
                // Puan eşitse daha çok saat bilen önde, o da eşitse sen
                var points = BrandPoints();
                var right = new int[3];
                for (int r = 0; r < BrandShow.Rounds; r++)
                {
                    var q = BrandRounds[r];
                    if (BrandShow.ChoiceOf(State.brandAnswers[r]) == q.Answer) right[0]++;
                    for (int k = 0; k < 2; k++) if (q.Picks[k] == q.Answer) right[k + 1]++;
                }
                int place = 1;
                for (int k = 1; k < 3; k++) if (points[k] > points[0] || points[k] == points[0] && right[k] > right[0]) place++;
                State.brandPlace = place;
                if (place == 1) State.brandWins++;
                PayShow(t, place, BrandShow.Title);
            }
            NotifyChanged();
            return t;
        }
    }
}
