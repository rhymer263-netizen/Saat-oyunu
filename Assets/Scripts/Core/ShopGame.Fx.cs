using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Döviz kuru: İsviçre (frank), Japon (yen) ve Amerikan (dolar) saatlerinin fiyatı her gün kurla oynar. Toptancı,
    /// bayi, fuar, satıcı ve alıcı fiyatları bugünkü kuru izler; kur sıçramadan önce stok yapan kazanır. İthal saat
    /// pahalanınca markasız (yerli) saatlere ilgi artar.
    /// </summary>
    public sealed partial class ShopGame
    {
        private const int SaltFxWalk = 50; // (başka günlük zarlarla çakışmasın)

        // Kur yolu tohumdan hesaplanır ve bellekte tutulur (kayda girmez).
        private int _fxSeed;
        private bool _fxReady;
        private readonly List<double[]> _fxRates = new List<double[]>();

        /// <summary>Bir günün kurları (1 = başlangıç kuru), [frank, yen, dolar].</summary>
        public double[] FxRates(int day)
        {
            if (!_fxReady || _fxSeed != State.seed)
            {
                _fxRates.Clear();
                _fxSeed = State.seed;
                _fxReady = true;
            }
            if (day < 1) day = 1;
            if (_fxRates.Count == 0) _fxRates.Add(new[] { 1.0, 1.0, 1.0 }); // 1. gün
            while (_fxRates.Count < day)
            {
                int d = _fxRates.Count + 1;
                var prev = _fxRates[_fxRates.Count - 1];
                var rng = Rng.For(State.seed, d, SaltFxWalk);
                var ev = Fx.EventOn(State.seed, d);
                var next = new double[Fx.Count];
                for (int c = 0; c < Fx.Count; c++)
                {
                    double shock = ev != null && ev.Real && (int)ev.Currency == c ? ev.Percent : 0;
                    next[c] = Fx.Step(prev[c], rng, shock);
                }
                _fxRates.Add(next);
            }
            return _fxRates[day - 1];
        }

        /// <summary>Bugünkü kur (1 = başlangıç).</summary>
        public double FxRate(Currency c) => FxRates(State.day)[(int)c];

        /// <summary>Kurun dünden bugüne yüzde değişimi.</summary>
        public double FxChange(Currency c)
        {
            if (State.day <= 1) return 0;
            double before = FxRates(State.day - 1)[(int)c];
            return (FxRate(c) / before - 1.0) * 100.0;
        }

        /// <summary>Kurun başlangıca göre yüzde farkı.</summary>
        public double FxLevel(Currency c) => (FxRate(c) - 1.0) * 100.0;

        /// <summary>Son günlerin kurları (grafik için, en eskiden bugüne).</summary>
        public List<double> FxHistory(Currency c, int days = Fx.HistoryDays)
        {
            var list = new List<double>();
            int first = Math.Max(1, State.day - days + 1);
            for (int d = first; d <= State.day; d++) list.Add(FxRates(d)[(int)c]);
            return list;
        }

        /// <summary>Üç kurun ortalaması (ithal saatlerin genel pahalılığı).</summary>
        public double FxAverage
        {
            get
            {
                var r = FxRates(State.day);
                return (r[0] + r[1] + r[2]) / 3.0;
            }
        }

        /// <summary>İthal saatler pahalı mı? (O zaman alıcılar yerli saatlere yönelir.)</summary>
        public bool ImportsExpensive => FxAverage >= Fx.ExpensiveAt;

        public bool ImportsCheap => FxAverage <= Fx.CheapAt;

        /// <summary>
        /// Bu saatin bugünkü kur çarpanı. İthal saat: kurun %80'i fiyata yansır. Yerli (markasız) saat: ithal pahalanınca
        /// talep ona kayar, fiyatı biraz artar.
        /// </summary>
        public double FxMultiplier(WatchModel model) => FxMultiplierOn(model, State.day);

        /// <summary>Belli bir günün kur çarpanı (fuar fiyatları açılış gününün kuruyla belirlenir).</summary>
        public double FxMultiplierOn(WatchModel model, int day)
        {
            if (model == null) return 1.0;
            var r = FxRates(day);
            var c = Fx.Of(model);
            if (!c.HasValue) return 1.0 + Fx.LocalShare * Math.Max(0.0, (r[0] + r[1] + r[2]) / 3.0 - 1.0);
            return 1.0 + Fx.PassThrough * (r[(int)c.Value] - 1.0);
        }

        /// <summary>Kurun bu saatin fiyatına bugünkü etkisi (yüzde).</summary>
        public double FxPercent(WatchModel model) => (FxMultiplier(model) - 1.0) * 100.0;

        /// <summary>Kur etkisi gösterilecek kadar büyük mü (etiketin yanındaki KUR çipi)?</summary>
        public bool FxNotable(WatchModel model) => Math.Abs(FxPercent(model)) >= Fx.ChipPercent;

        /// <summary>Trend ve kur birlikte: bugünkü fiyat çarpanı.</summary>
        public double PriceFactor(WatchModel model) => TrendMultiplier(model) * FxMultiplier(model);

        /// <summary>Saatin bugünkü piyasa değeri: trend ve kur dahil (sahte olduğu bilinen saatte ikisi de işlemez).</summary>
        public long ValueToday(WatchItem watch)
        {
            if (watch == null) return 0;
            if (watch.KnownFake) return watch.MarketValue;
            return Money.RoundNice(watch.MarketValue * PriceFactor(watch.Model));
        }

        /// <summary>Yeni gelen saatin etiket fiyatı: piyasa değeri x bugünkü kur x 1.3 (trend katılmaz).</summary>
        public long DefaultListPrice(WatchItem watch) => DefaultListPrice(watch, watch.MarketValue);

        public long DefaultListPrice(WatchItem watch, long value)
        {
            double fx = watch.KnownFake ? 1.0 : FxMultiplier(watch.Model);
            return Math.Max(PriceStep(watch), Money.RoundNice(value * fx * DefaultMarkup));
        }

        /// <summary>Bugün duyulan kulis (yarınki kur hareketi; yoksa null).</summary>
        public FxRumor FxRumorToday => Fx.EventOn(State.seed, State.day + 1);

        /// <summary>Bugün gerçekleşen (ya da boş çıkan) kur olayı.</summary>
        public FxRumor FxEventToday => Fx.EventOn(State.seed, State.day);

        /// <summary>Sabah: dünkü kulis doğru çıktıysa kur haberi, bugün yeni kulis varsa o da haberlere düşer.</summary>
        private void FxMorning()
        {
            var ev = FxEventToday;
            if (ev != null)
            {
                if (ev.Real) AddNews(Fx.ResultTitle(ev), Fx.ResultBody(ev, FxRate(ev.Currency)), false, ev.Up ? "arrowup" : "arrowdown");
                else AddNews(Fx.FalseTitle, Fx.FalseBody(ev), false, "bank");
            }
            var rumor = FxRumorToday;
            if (rumor != null) AddNews(Fx.RumorTitle, Fx.RumorText(rumor), false, "bank");
        }
    }
}
