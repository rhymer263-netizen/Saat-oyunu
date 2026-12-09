using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Kredi vadesi ve tahsilat. Kredi çekilince Bank.LoanDays (10) gün içinde tamamen kapatılmalı. Kapatılmazsa sabah
    /// dükkâna bankanın tahsilat görevlisi (takım elbiseli, çantalı Necmi Bey) gelir ve Bank.CollectorGraceDays (2) gün
    /// süre verir. Süre bitince borç kadar saate el konur (saat piyasa değerinin %80'inden sayılır); saatler yetmezse
    /// borç bitene kadar her satıştan yarısı kesilir. Aynı anda tek kredi olur; kapanınca 2 gün yeni kredi çekilmez.
    /// </summary>
    public sealed partial class ShopGame
    {
        /// <summary>Şu an kredi çekilemiyorsa nedeni (çekilebiliyorsa null).</summary>
        public string BorrowBlock
        {
            get
            {
                if (State.bankDebt > 0) return "Önce mevcut kredini kapat: aynı anda tek kredi çekilebilir.";
                int wait = CooldownLeft;
                if (wait > 0) return "Son krediyi yeni kapattın: yeni kredi " + wait + " gün sonra çekilebilir.";
                return null;
            }
        }

        /// <summary>Yeni kredi için kalan gün (0: çekilebilir).</summary>
        public int CooldownLeft =>
            State.loanClosedDay <= 0 ? 0 : Math.Max(0, State.loanClosedDay + Bank.LoanCooldownDays - State.day);

        /// <summary>Kredinin son ödeme günü (borç yoksa 0).</summary>
        public int LoanDueDay => State.bankDebt > 0 && State.loanDay > 0 ? State.loanDay + Bank.LoanDays : 0;

        /// <summary>Kredinin kapanmasına kalan gün (bugün dahil değil; 0: bugün son gün, eksi: gecikti).</summary>
        public int LoanDaysLeft => LoanDueDay - State.day;

        /// <summary>Tahsilat görevlisinin verdiği sürenin son günü (görevli gelmediyse 0); ertesi sabah haciz.</summary>
        public int CollectorDeadline => State.collectorDay > 0 ? State.collectorDay + Bank.CollectorGraceDays - 1 : 0;

        /// <summary>Bu sabah tahsilat görevlisi dükkânda mı (ilk uyarı)?</summary>
        public bool CollectorVisitToday => State.collectorDay == State.day && State.bankDebt > 0 && Phase == DayPhase.Morning;

        /// <summary>Bu sabah haciz yapıldı mı (görevli saatleri alıp gitti)?</summary>
        public bool SeizureToday => State.seizeDay == State.day && Phase == DayPhase.Morning;

        /// <summary>Borç kapandı: vade, görevli ve kesinti sıfırlanır; yeni kredi için bekleme başlar.</summary>
        private void LoanClosed()
        {
            State.loanDay = 0;
            State.collectorDay = 0;
            State.garnish = false;
            State.loanClosedDay = State.day;
        }

        /// <summary>Sabah: vadesi geçen kredi için görevli gelir; verdiği süre de geçtiyse haciz yapılır.</summary>
        private void LoanMorning()
        {
            if (State.bankDebt <= 0) return;
            if (State.loanDay <= 0) State.loanDay = State.day;
            if (State.collectorDay == 0)
            {
                if (State.day < LoanDueDay) return;
                State.collectorDay = State.day;
                AddNews("TAHSİLAT GÖREVLİSİ", Bank.AppName + "'tan " + Bank.CollectorName + " geldi: " + Bank.LoanDays +
                                               " günlük kredinin vadesi doldu. Borç " + Money.Format(State.bankDebt) + ". " +
                                               Bank.CollectorGraceDays + " gün içinde ödemezsen saatlerine el konacak.", true, "warning");
                return;
            }
            if (!State.garnish && State.day > CollectorDeadline) Seize();
        }

        /// <summary>Haciz: borç kadar saat alınır; yetmezse borç bitene kadar satışlardan kesinti başlar.</summary>
        private void Seize()
        {
            State.seizeDay = State.day;
            State.seizedWatches.Clear();
            long covered = 0;
            var pool = State.inventory.FindAll(w => w.Model != null);
            while (State.bankDebt - covered > 0 && pool.Count > 0)
            {
                long remaining = State.bankDebt - covered;
                // Borcu aşmayan en değerli saat; hiçbiri sığmıyorsa kalanı kapatan en ucuz saat (fazlası geri verilmez).
                WatchItem pick = null;
                foreach (var w in pool)
                {
                    long v = Bank.SeizeValue(w);
                    if (v <= remaining && (pick == null || v > Bank.SeizeValue(pick))) pick = w;
                }
                if (pick == null)
                    foreach (var w in pool)
                        if (pick == null || Bank.SeizeValue(w) < Bank.SeizeValue(pick)) pick = w;
                pool.Remove(pick);
                State.inventory.Remove(pick);
                covered += Bank.SeizeValue(pick);
                State.seizedWatches.Add(pick.Model.FullName);
            }
            covered = Math.Min(covered, State.bankDebt);
            State.bankDebt -= covered;
            State.today.seized += covered;

            string list = State.seizedWatches.Count == 0 ? "Vitrinde alınacak saat yoktu." :
                State.seizedWatches.Count + " saate el konuldu (" + Money.Format(covered) + ").";
            if (State.bankDebt <= 0)
            {
                LoanClosed();
                AddNews("HACİZ", Bank.CollectorName + " sözünü tuttu: " + list + " Kredi borcun kapandı.", true, "warning");
            }
            else
            {
                State.garnish = true;
                AddNews("HACİZ", Bank.CollectorName + " geldi: " + list + " Kalan borç " + Money.Format(State.bankDebt) +
                                 ": bitene kadar her satışının %" + (int)(Bank.GarnishRatio * 100) + "'si bankaya kesilecek.", true, "warning");
            }
        }

        /// <summary>
        /// Haciz sonrası satıştan kesinti: satış tutarının yarısı (kasadaki kadarı) borca gider. Kesilen tutarı döndürür.
        /// </summary>
        private long Garnish(long amount)
        {
            LastGarnish = 0;
            if (!State.garnish || State.bankDebt <= 0 || amount <= 0) return 0;
            long take = Math.Min(State.bankDebt, Math.Max(1, (long)Math.Round(amount * Bank.GarnishRatio)));
            take = Math.Min(take, Math.Max(0, State.money));
            if (take <= 0) return 0;
            State.money -= take;
            State.bankDebt -= take;
            State.today.bank -= take;
            State.today.garnished += take;
            LastGarnish = take;
            if (State.bankDebt <= 0) LoanClosed();
            return take;
        }

        /// <summary>Son satışta bankanın kestiği (arayüzde gösterilir; kayda yazılmaz).</summary>
        public long LastGarnish { get; private set; }
    }
}
