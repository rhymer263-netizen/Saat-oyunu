using System;
using System.Collections.Generic;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    // Telefon: Zaman Bank — hesap (kart, servet grafiği, kumbara, hareketler), döviz, kredi ve saat sigortası.
    public sealed partial class PhoneScreen
    {
        private enum BankTab { Account, Fx, Loan, Insurance }

        private BankTab _bankTab;
        private Currency _fxPick;    // Döviz'de grafiği açık olan para
        private bool _withdraw;      // kumbara: yatır mı, çek mi
        private int _savePart = 25;  // kumbarada seçili yüzde
        private int _loanPart = 50;  // kredide seçili yüzde

        private static readonly int[] SaveParts = { 10, 25, 50, 100 };
        private static readonly int[] LoanParts = { 25, 50, 75, 100 };
        private static readonly Color BankOn = Theme.Hex(0xE8F6F3);
        private static readonly Color BankInk = Theme.Hex(0x0E4650);
        private static readonly Color BankTeal = Theme.Hex(0x5FD0BE);

        private void ResetBank()
        {
            _bankTab = BankTab.Account;
            _withdraw = false;
            _savePart = 25;
            _loanPart = 50;
        }

        private void OpenLoan() => OpenBank(BankTab.Loan);

        private void OpenInsurance() => OpenBank(BankTab.Insurance);

        private void OpenBank(BankTab tab)
        {
            _bankTab = tab;
            Open(App.Bank);
        }

        private bool BankClosed => Game.Phase == DayPhase.Evening;

        private void BuildBank(ScreenHost host, RectTransform area)
        {
            var g = Game;
            RectTransform tabs;
            var page = TabBar(area, AppShade(App.Bank), out tabs);
            BankTabButton(tabs, BankTab.Account, "Hesap", "coin", false);
            BankTabButton(tabs, BankTab.Fx, "Döviz", "swap", g.FxRumorToday != null);
            BankTabButton(tabs, BankTab.Loan, "Kredi", "bank", g.State.bankDebt > 0 && (g.LoanDaysLeft <= 3 || g.State.collectorDay > 0));
            BankTabButton(tabs, BankTab.Insurance, "Sigorta", "shield", false);
            var list = host.MakeScrollIn(page, 24f, 40f, 20f, AdSide);
            if (BankClosed && _bankTab != BankTab.Fx)
                AdStrip(list, "Mesai bitti. Banka işlemleri yarın sabah.", Theme.Hex(0x3B4668), "moon");
            switch (_bankTab)
            {
                case BankTab.Fx: BuildFx(list); break;
                case BankTab.Loan: BuildLoan(list); break;
                case BankTab.Insurance: BuildInsurance(list); break;
                default: BuildAccount(host, list); break;
            }
        }

        private void BankTabButton(RectTransform tabs, BankTab tab, string label, string icon, bool dot)
        {
            TabButton(tabs, _bankTab == tab, label, icon, Theme.Text, BankOn, BankInk, dot, () =>
            {
                _bankTab = tab;
                Ui.RefreshNow();
            });
        }

        /// <summary>Tutarın seçilen yüzdesi (yuvarlak); %100 kuruşu kuruşuna hepsi.</summary>
        private static long PartOf(long total, int percent)
        {
            if (total <= 0) return 0;
            return percent >= 100 ? total : Math.Min(total, Math.Max(1, Money.RoundNice(total * percent / 100.0)));
        }

        /// <summary>Yüzde hapları: %25, %50... Hepsi.</summary>
        private void PartPills(RectTransform card, int[] parts, int selected, string all, Action<int> pick)
        {
            var row = UIKit.MakeRow(card, 10f, true);
            foreach (int p in parts)
            {
                int part = p;
                Pill(row, selected == p, p >= 100 ? all : "%" + p, BankTeal, BankInk, () => pick(part), 70f);
            }
        }

        private void BigButton(RectTransform card, string label, long amount, ButtonStyle style, string icon, Func<ActionResult> action, bool enabled)
        {
            var b = UIKit.MakeButton(card, amount > 0 ? label + "  ·  " + Money.Format(amount) : label, style, Act(action), icon, 100f, 34);
            UIKit.SetInteractable(b, enabled && amount > 0 && !BankClosed);
        }

        /// <summary>Kartın başlığı: küçük harfli açıklama, altında kocaman tutar.</summary>
        private static RectTransform BigNumber(Transform parent, string caption, string value, Color color, int size = 52)
        {
            var col = UIKit.MakeColumn(parent, 0f);
            UIKit.MakeLabel(col, caption, 25, Theme.TextMuted);
            UIKit.MakeBold(col, value, size, color);
            return col;
        }

        // ------------------------------------------------------------------
        //  Hesap
        // ------------------------------------------------------------------

        private void BuildAccount(ScreenHost host, RectTransform list)
        {
            var g = Game;
            var s = g.State;
            float width = AdCardWidth(host);
            DebitCard(list, width);

            var row = UIKit.MakeRow(list, 16f, true);
            Holding(row, "Kumbaran", s.bankSavings, BankTeal, null);
            Holding(row, "Kredi borcun", s.bankDebt, s.bankDebt > 0 ? Theme.NegativeText : Theme.TextMuted, () => _bankTab = BankTab.Loan);

            WealthCard(list);
            SavingsCard(list);
            Statement(list, s.today, "Bugünkü hareketler");
            if (s.lastReport != null && s.lastReport.day > 0) Statement(list, s.lastReport, "Dünkü hareketler");
        }

        /// <summary>Banka kartı: kasadaki para ve dükkânın adı.</summary>
        private void DebitCard(RectTransform list, float width)
        {
            var g = Game;
            var card = UIKit.MakePanel(list, Theme.Hex(0x0F5A66), 40f, "DebitCard");
            card.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            UIKit.SetLayout(card.gameObject, minHeight: width * 0.56f, preferredHeight: width * 0.56f);
            CoverPhoto(UIKit.MakeArt(card.transform, "Bank/card", "Art"), 0.6f, 1000f / 600f);
            var caption = UIKit.MakeLabel(card.transform, "Kasandaki para", 28, Theme.Hex(0xBFE6DF));
            UIKit.Set(caption.rectTransform, Vector2.zero, Vector2.zero, new Vector2(54f, 162f), new Vector2(520f, 40f));
            var money = UIKit.MakeBold(card.transform, Money.Format(g.State.money), 62, g.State.money < 0 ? Theme.NegativeText : Color.white);
            UIKit.AddShadow(money, new Color(0f, 0f, 0f, 0.35f), 3f);
            UIKit.Set(money.rectTransform, Vector2.zero, Vector2.zero, new Vector2(54f, 86f), new Vector2(760f, 78f));
            var name = UIKit.MakeBold(card.transform, UIKit.UpperTr(ShopNames.Label(g.ActiveShop)), 27, Theme.Hex(0xE8C566));
            UIKit.Set(name.rectTransform, Vector2.zero, Vector2.zero, new Vector2(54f, 36f), new Vector2(760f, 40f));
        }

        private void Holding(RectTransform row, string caption, long amount, Color color, Action open)
        {
            var box = UIKit.MakePanel(row, CardDark, 24f, "Holding");
            UIKit.VStack(box.gameObject, 2f, 0, TextAnchor.MiddleLeft).padding = new RectOffset(26, 20, 18, 18);
            UIKit.EqualWidth(box);
            UIKit.MakeLabel(box.transform, caption, 25, Theme.TextMuted);
            UIKit.MakeBold(box.transform, Money.Format(amount), 36, color);
            if (open == null) return;
            UIKit.AddButton(box, () =>
            {
                open();
                Ui.RefreshNow();
            });
        }

        /// <summary>Servetin (kasa + kumbara - borç) son günlerdeki seyri.</summary>
        private void WealthCard(RectTransform list)
        {
            var g = Game;
            var values = new List<double>();
            foreach (long v in g.State.wealthLog) values.Add(v);
            values.Add(g.Wealth);
            int days = values.Count - 1;

            var card = Card(list, 28, 14f);
            var row = UIKit.MakeRow(card, 16f);
            BigNumber(row, "Servetin (kasa + kumbara − borç)", Money.Format(g.Wealth), Theme.Text, 46);
            if (days < 2)
            {
                Wrapped(card, "Servetinin grafiği birkaç gün sonra burada çizilmeye başlar.", 25, Theme.TextMuted);
                return;
            }
            long change = g.Wealth - g.State.wealthLog[0];
            var diff = UIKit.MakeColumn(row, 0f, 0f, TextAnchor.MiddleRight);
            UIKit.MakeBold(diff, Money.FormatSigned(change), 30, Theme.SignColor(change), TextAnchor.MiddleRight);
            UIKit.MakeLabel(diff, "son " + days + " günde", 23, Theme.TextMuted, TextAnchor.MiddleRight);

            double lo = values[0], hi = values[0];
            foreach (double v in values)
            {
                lo = Math.Min(lo, v);
                hi = Math.Max(hi, v);
            }
            Chart(card, values, lo, hi, values.Count, null, change >= 0 ? BankTeal : Theme.Hex(0xE58A6E), Money.Format((long)hi), Money.Format((long)lo),
                Calendar.DateText(Math.Max(1, g.State.day - days)));
        }

        /// <summary>Çizgi grafik: sol üstte en yüksek, sol altta en düşük değer; altında başlangıç günü ve "bugün".</summary>
        private static void Chart(RectTransform card, List<double> values, double lo, double hi, int slots, double? baseline, Color color,
            string high, string low, string start)
        {
            double pad = Math.Max((hi - lo) * 0.12, Math.Max(1e-6, Math.Abs(hi) * 0.002));
            var box = UIKit.MakePanel(card, Theme.Hex(0x1C1922), 20f, "Chart");
            UIKit.SetLayout(box.gameObject, minHeight: 270f, preferredHeight: 270f);
            var line = UIKit.MakeRect("Line", box.transform).gameObject.AddComponent<LineChart>();
            line.color = color;
            line.raycastTarget = false;
            line.Set(values, lo - pad, hi + pad, slots, baseline);
            UIKit.Stretch(line.rectTransform, 12f, 18f, 44f, 44f);
            var top = UIKit.MakeLabel(box.transform, "en yüksek " + high, 22, Theme.TextMuted);
            UIKit.Set(top.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -10f), new Vector2(420f, 32f));
            var bottom = UIKit.MakeLabel(box.transform, "en düşük " + low, 22, Theme.TextMuted);
            UIKit.Set(bottom.rectTransform, Vector2.zero, Vector2.zero, new Vector2(20f, 10f), new Vector2(420f, 32f));
            var dates = UIKit.MakeRow(card, 10f, true);
            UIKit.EqualWidth(UIKit.MakeLabel(dates, start, 22, Theme.TextDim));
            UIKit.EqualWidth(UIKit.MakeLabel(dates, "bugün", 22, Theme.TextDim, TextAnchor.MiddleRight));
        }

        /// <summary>Vadeli hesap: kumbara, işleyecek faiz ve tek düğmeyle yatırma / çekme.</summary>
        private void SavingsCard(RectTransform list)
        {
            var g = Game;
            var s = g.State;
            var card = Card(list, 28, 18f);
            var row = UIKit.MakeRow(card, 26f);
            var pig = UIKit.MakeArt(row, "Bank/kumbara", "Kumbara");
            UIKit.FixedSize(pig.gameObject, 230f, 212f);
            var col = BigNumber(row, "Kumbaran (vadeli hesap)", Money.Format(s.bankSavings), BankTeal, 44);
            long night = Bank.SavingsInterest(s.bankSavings);
            if (s.bankSavings > 0)
                Wrapped(col, "Bu gece +" + Money.Format(night) + ", bir haftada +" +
                             Money.Format(Bank.SavingsAfter(s.bankSavings, 7) - s.bankSavings) + " faiz işler.", 25, Theme.TextSoft);
            else
                Wrapped(col, "Kasada duran para uyur; buraya koyduğuna her gece %0,2 faiz işler. İstediğin gün geri alırsın.", 25, Theme.TextSoft);

            bool take = _withdraw && s.bankSavings > 0;
            if (s.bankSavings > 0)
            {
                var way = UIKit.MakeRow(card, 10f, true);
                Pill(way, !take, "Para yatır", Theme.Hex(0xF3E6C4), Theme.Ink, () => _withdraw = false);
                Pill(way, take, "Para çek", Theme.Hex(0xF3E6C4), Theme.Ink, () => _withdraw = true);
            }
            PartPills(card, SaveParts, _savePart, "Hepsi", p => _savePart = p);
            long amount = PartOf(take ? s.bankSavings : s.money, _savePart);
            BigButton(card, take ? "KASAYA ÇEK" : "KUMBARAYA AT", amount, take ? ButtonStyle.Dark : ButtonStyle.Green, take ? "arrowup" : "arrowdown",
                () => take ? g.Withdraw(amount) : g.Deposit(amount), true);
        }

        /// <summary>Hesap hareketleri: o günün gelir ve giderleri, altında kasanın değişimi.</summary>
        private static void Statement(RectTransform list, DayReport r, string title)
        {
            var lines = new List<(string icon, string name, long amount)>
            {
                ("tag", "Saat satışları", r.revenue),
                ("wrench", "Servis ücretleri", r.service),
                ("shop", "Şubelerden gelen", r.branchIncome),
                ("museum", "Koleksiyon ziyaretçileri", r.collection),
                ("watch", "Saat alımları", -r.spent),
                ("hammer", "Dükkâna yatırım", -r.invested),
                ("key", "Haftalık kira", -r.rent),
                ("people", "Eleman maaşları", -r.wages),
                ("gear", "Bakım ve tamir", -r.repairs),
                ("bank", "Kredi ve kumbara", r.bank),
                ("coin", "Diğer (ödül, sigorta, ceza...)", r.other),
            };
            lines.RemoveAll(l => l.amount == 0);
            if (lines.Count == 0 && r.interestEarned == 0 && r.interestPaid == 0) return;
            AdHeading(list, title);
            var card = Card(list, 26, 14f);
            long sum = 0;
            foreach (var l in lines)
            {
                sum += l.amount;
                var row = UIKit.MakeRow(card, 16f);
                IconDisc(row, l.icon, l.amount > 0 ? Theme.PositiveText : Theme.TextMuted, 54f);
                UIKit.SetLayout(UIKit.MakeLabel(row, l.name, 27, Theme.Text).gameObject, flexibleWidth: 1f);
                UIKit.MakeBold(row, Money.FormatSigned(l.amount), 28, l.amount > 0 ? Theme.PositiveText : Theme.Text, TextAnchor.MiddleRight);
            }
            if (r.interestEarned > 0) UIKit.MakeInfoRow(card, "Kumbaraya işleyen faiz", "+" + Money.Format(r.interestEarned), Theme.PositiveText, 25);
            if (r.interestPaid > 0) UIKit.MakeInfoRow(card, "Borca eklenen faiz", "+" + Money.Format(r.interestPaid), Theme.NegativeText, 25);
            if (lines.Count < 2) return;
            UIKit.MakeDivider(card);
            UIKit.MakeInfoRow(card, "Kasanın değişimi", Money.FormatSigned(sum), Theme.SignColor(sum), 30, Theme.Text);
        }

        // ------------------------------------------------------------------
        //  Döviz
        // ------------------------------------------------------------------

        private static Color FxColor(double percent) =>
            percent >= 0.05 ? Theme.FxUp : percent <= -0.05 ? Theme.FxDown : Theme.TextMuted;

        private static string FxFlag(Currency c) => "Bank/" + Fx.Codes[(int)c].ToLowerInvariant();

        /// <summary>Üç döviz: bugünkü kur ve günlük değişim; seçilenin 30 günlük grafiği ve saatlere etkisi; varsa yarının kulisi.</summary>
        private void BuildFx(RectTransform list)
        {
            var g = Game;
            var rumor = g.FxRumorToday;
            if (rumor != null)
            {
                var tip = UIKit.MakeCard(list, Theme.Hex(0x3A2E1C), 26, 10f, false);
                UIKit.MakeOutline(tip, Theme.WithAlpha(Theme.Gold, 0.55f), Theme.CardRadius);
                var head = UIKit.MakeRow(tip, 12f);
                UIKit.MakeIcon(head, "chat", 44f, Theme.Gold);
                UIKit.MakeBold(head, Fx.RumorTitle, 28, Theme.Gold);
                Wrapped(tip, Fx.RumorText(rumor), 26, Theme.TextSoft);
            }

            var row = UIKit.MakeRow(list, 14f, true);
            for (int i = 0; i < Fx.Count; i++) FxTile(row, (Currency)i);

            var c = _fxPick;
            double level = g.FxLevel(c);
            var card = Card(list, 28, 14f);
            var title = UIKit.MakeRow(card, 18f);
            BigNumber(title, Fx.Names[(int)c] + "  ·  " + Fx.Units[(int)c], Fx.TlText(c, g.FxRate(c)), Theme.Text, 46);
            var diff = UIKit.MakeColumn(title, 0f, 0f, TextAnchor.MiddleRight);
            UIKit.MakeBold(diff, Fx.PercentText(level), 30, FxColor(level), TextAnchor.MiddleRight);
            UIKit.MakeLabel(diff, "normal kura göre", 23, Theme.TextMuted, TextAnchor.MiddleRight);
            var values = g.FxHistory(c);
            double min = values[0], max = values[0];
            foreach (double v in values)
            {
                min = Math.Min(min, v);
                max = Math.Max(max, v);
            }
            Chart(card, values, Math.Min(min, 0.98), Math.Max(max, 1.02), Fx.HistoryDays, 1.0, Theme.GoldLight, Fx.TlText(c, max), Fx.TlText(c, min),
                Calendar.DateText(Math.Max(1, g.State.day - values.Count + 1)));
            Wrapped(card, "Kesik çizgi normal kur. Son " + values.Count + " gün.", 22, Theme.TextDim);

            // Saat fiyatlarına etkisi: kurun %80'i yansır.
            double effect = Fx.PassThrough * level;
            bool normal = Math.Abs(effect) < 0.5;
            int stock = g.State.inventory.FindAll(w => Fx.Of(w.Model) == c).Count;
            var act = Card(list, 26, 16f);
            string advice = normal ? "Kur bu saatlerin fiyatını şimdilik oynatmıyor."
                : effect > 0 ? (stock > 0 ? "Vitrininde bu saatlerden " + stock + " tane var: satma zamanı, etiketlerini güncelle." : "Almak için pahalı bir gün; acele etme.")
                : "Toptancıdan ve bayiden bu saatleri almak için iyi zaman.";
            IconLine(act, normal ? "check" : effect > 0 ? "arrowup" : "arrowdown", normal ? Theme.TextSoft : FxColor(effect),
                Fx.Origins[(int)c] + " saatleri " + (normal ? "normal fiyatında" : Fx.PercentText(effect, false) + (effect > 0 ? " pahalı" : " ucuz")), advice);
            Wrapped(act, "Bu kura bağlı markalar: " + string.Join(", ", Fx.BrandsOf(c)), 24, Theme.TextMuted);

            double local = Fx.LocalShare * Math.Max(0.0, g.FxAverage - 1.0) * 100.0;
            var note = Card(list, 26, 12f);
            if (g.ImportsExpensive)
                IconLine(note, "home", Theme.FxUp, "Yerli saatler gözde", "İthal saatler pahalanınca müşteri markasız saatlere yöneldi, fiyatları da " +
                                                                              Fx.PercentText(local) + " arttı.");
            else if (g.ImportsCheap)
                IconLine(note, "truck", Theme.FxDown, "İthal saatler ucuz", "Üç kur da düşük: stok yapmak için iyi zaman.");
            else
                IconLine(note, "home", Theme.TextSoft, "Yerli saatler kurdan etkilenmez", "Markasız saatlerin fiyatı oynamaz; ithal pahalanınca onlara ilgi artar.");
            Wrapped(list, "Vitrindeki etiketler kendiliğinden değişmez: kur oynayınca Vitrin'deki Etiketler düğmesiyle güncelle.", 23, Theme.TextDim);
        }

        private void FxTile(RectTransform row, Currency c)
        {
            bool on = _fxPick == c;
            double change = Game.FxChange(c);
            var box = UIKit.MakePanel(row, on ? Theme.Hex(0x3A3344) : CardDark, 24f, "Currency");
            if (on) UIKit.MakeOutline(box.transform, Theme.GoldLight, 24f, "On", true);
            UIKit.VStack(box.gameObject, 6f, 0, TextAnchor.MiddleCenter).padding = new RectOffset(8, 8, 20, 18);
            UIKit.EqualWidth(box);
            var hold = UIKit.MakeRow(box.transform, 12f, false, TextAnchor.MiddleCenter);
            UIKit.FixedSize(UIKit.MakeArt(hold, FxFlag(c), "Flag").gameObject, 66f, 66f);
            UIKit.MakeBold(hold, Fx.Short[(int)c], 28, Theme.Text);
            UIKit.MakeBold(box.transform, Fx.TlText(c, Game.FxRate(c)), 31, Theme.Text, TextAnchor.MiddleCenter);
            var day = UIKit.MakeRow(box.transform, 6f, false, TextAnchor.MiddleCenter);
            if (Math.Abs(change) >= 0.05) UIKit.MakeIcon(day, change > 0 ? "arrowup" : "arrowdown", 24f, FxColor(change));
            UIKit.MakeBold(day, "bugün " + Fx.PercentText(change), 23, FxColor(change));
            UIKit.AddButton(box, () =>
            {
                _fxPick = c;
                Ui.RefreshNow();
            });
        }

        // ------------------------------------------------------------------
        //  Kredi
        // ------------------------------------------------------------------

        private void BuildLoan(RectTransform list)
        {
            var g = Game;
            if (g.State.bankDebt > 0) DebtCard(list);
            else BorrowCard(list);

            AdHeading(list, "Kredi nasıl işler?");
            var rules = Card(list, 26, 18f);
            IconLine(rules, "arrowup", Theme.FxUp, "Her gece %1 faiz", "Borcun gün sonunda biraz büyür; erken ödeyen az öder.");
            IconLine(rules, "calendar", BankTeal, Bank.LoanDays + " günde kapat", "Son gün takvimde görünür. Aynı anda tek kredi olur, kapanınca " + Bank.LoanCooldownDays + " gün beklersin.");
            IconLine(rules, "people", Theme.Hex(0xD9AE80), "Gecikirse " + Bank.CollectorName + " gelir", "Dükkâna uğrar ve " + Bank.CollectorGraceDays + " gün daha süre verir.");
            IconLine(rules, "lock", Theme.NegativeText, "Sonra haciz", "Borç kadar saatine el konur; yetmezse her satışının yarısı kesilir.");
            Wrapped(list, "Limitin itibarın ve dükkânlarınla büyür.", 24, Theme.TextDim);
        }

        /// <summary>Borç yokken: limit halkası, tutar seçimi ve on gün sonunda ödenecek toplam.</summary>
        private void BorrowCard(RectTransform list)
        {
            var g = Game;
            string block = g.BorrowBlock;
            var card = Card(list, 28, 20f);
            var row = UIKit.MakeRow(card, 28f);
            long amount = PartOf(g.LoanAvailable, _loanPart);
            Ring(row, g.LoanLimit > 0 ? (float)amount / g.LoanLimit : 0f, BankTeal, block != null ? "lock" : "coin");
            var col = BigNumber(row, "Kredi limitin", Money.Format(g.LoanLimit), Theme.Text, 48);
            if (block != null)
            {
                Wrapped(col, block, 26, Theme.Warning);
                return;
            }
            Wrapped(col, "Seçtiğin tutar hemen kasana geçer.", 25, Theme.TextSoft);
            PartPills(card, LoanParts, _loanPart, "Tamamı", p => _loanPart = p);
            long total = Bank.DebtAfter(amount, Bank.LoanDays);
            AdPair(card, "Kasana girer", Money.Format(amount), Theme.PositiveText,
                Bank.LoanDays + " gün beklersen ödersin", Money.Format(total), Theme.FxUp);
            BigButton(card, "KREDİ ÇEK", amount, ButtonStyle.Green, "bank", () => g.Borrow(amount), true);
        }

        /// <summary>Borç varken: görevlinin sözü, on günlük vade ve ödeme.</summary>
        private void DebtCard(RectTransform list)
        {
            var g = Game;
            var s = g.State;
            int left = g.LoanDaysLeft;
            bool late = s.collectorDay > 0;
            string line = s.garnish ? "Borç bitene kadar satışlarının yarısı bizde kalacak. Ne kadar erken, o kadar iyi."
                : late ? "Süre veriyorum ama fazla değil: son gün " + Calendar.DateText(g.CollectorDeadline) + ". Sonra saatleri toplarım."
                : left <= 0 ? "Vade bugün doluyor. Ödemezsen görüşürüz."
                : left <= 3 ? "Şunun şurasında " + left + " gün kaldı. Beni oraya getirtme."
                : "Acele etme ama unutma da. " + Calendar.DateText(g.LoanDueDay) + " günü hesabı kapatalım.";

            var card = Card(list, 28, 20f);
            var say = UIKit.MakeRow(card, 20f);
            var man = new Customer { Index = -3, Name = Bank.CollectorName, Female = false, Look = Bank.CollectorLook, Tier = WatchTier.Premium };
            RoundFace(say, man, 132f, Theme.Hex(0x4A5B78), late ? Expression.Annoyed : Expression.Neutral);
            var bubble = UIKit.MakePanel(say, Theme.Bubble, 26f, "Bubble");
            UIKit.VStack(bubble.gameObject, 2f).padding = new RectOffset(24, 24, 16, 18);
            UIKit.SetLayout(bubble.gameObject, flexibleWidth: 1f);
            UIKit.MakeBold(bubble.transform, Bank.CollectorName, 24, Theme.Hex(0x1C6E70));
            Wrapped(bubble.transform, line, 27, Theme.Ink);

            var row = UIKit.MakeRow(card, 20f);
            BigNumber(row, "Kredi borcun", Money.Format(s.bankDebt), Theme.NegativeText);
            var due = UIKit.MakeColumn(row, 0f, 0f, TextAnchor.MiddleRight);
            UIKit.MakeLabel(due, "Bu gece işleyecek faiz", 23, Theme.TextMuted, TextAnchor.MiddleRight);
            UIKit.MakeBold(due, "+" + Money.Format(Bank.LoanInterest(s.bankDebt)), 30, Theme.FxUp, TextAnchor.MiddleRight);

            // On günlük vade: geçen günler dolu, bugün parlak
            int gone = Mathf.Clamp(Bank.LoanDays - left, 0, Bank.LoanDays);
            var color = s.garnish || late || left <= 3 ? Theme.Hex(0xE5594B) : BankTeal;
            var days = UIKit.MakeRow(card, 8f, true);
            for (int i = 0; i < Bank.LoanDays; i++)
            {
                var pip = UIKit.MakePanel(days, i < gone ? color : AdInner, 8f, "Day");
                UIKit.SetLayout(pip.gameObject, minHeight: 20f, preferredHeight: 20f);
                UIKit.EqualWidth(pip);
            }
            UIKit.MakeBold(card, s.garnish ? "Haciz: satışlarından kesiliyor" : late ? "Vade doldu, görevli geldi"
                : left <= 0 ? "Bugün son gün" : "Son ödeme " + Calendar.DateText(g.LoanDueDay) + ", " + left + " gün kaldı", 26, left <= 3 || late ? Theme.NegativeText : Theme.TextSoft);

            PartPills(card, LoanParts, _loanPart, "Tamamı", p => _loanPart = p);
            long amount = PartOf(s.bankDebt, _loanPart);
            BigButton(card, amount == s.bankDebt ? "BORCU KAPAT" : "ÖDE", amount, ButtonStyle.Gold, "check", () => g.Repay(amount), s.money >= amount);
            if (s.money < amount) Wrapped(card, "Kasanda " + Money.Format(Math.Max(0, s.money)) + " var, bu tutara yetmiyor.", 24, Theme.Warning);
        }

        /// <summary>Halka gösterge, ortasında simge.</summary>
        private static void Ring(Transform parent, float value, Color color, string icon, float size = 190f)
        {
            var box = UIKit.MakeRect("Ring", parent);
            UIKit.FixedSize(box.gameObject, size, size);
            var ring = box.gameObject.AddComponent<RingGauge>();
            ring.color = color;
            ring.raycastTarget = false;
            ring.Set(value, size * 0.12f);
            var ic = UIKit.MakeIcon(box, icon, size * 0.42f, IconTint(icon, color));
            UIKit.Place(ic.rectTransform, size * 0.42f, size * 0.42f);
        }

        // ------------------------------------------------------------------
        //  Saat sigortası: saatler tek tek ya da topluca sigortalanır
        // ------------------------------------------------------------------

        private void BuildInsurance(RectTransform list)
        {
            var g = Game;
            var s = g.State;
            int total = s.inventory.Count, insured = g.InsuredCount, open = total - insured;
            string rate = "%" + Mathf.RoundToInt((float)(SaatOyunu.Core.Security.InsuranceRate * 100));
            string payout = "%" + Mathf.RoundToInt((float)(SaatOyunu.Core.Security.InsurancePayout * 100));

            var card = Card(list, 28, 18f);
            var row = UIKit.MakeRow(card, 24f);
            UIKit.FixedSize(UIKit.MakeArt(row, "Bank/kasa", "Kasa").gameObject, 240f, 222f);
            var col = BigNumber(row, "Sigortalı saat", insured + " / " + total, insured > 0 ? Theme.PositiveText : Theme.Warning);
            if (insured > 0) Progress(col, (float)insured / total, Theme.Positive);
            Wrapped(col, insured > 0 ? "Çalınırsa sana " + Money.Format(Money.RoundNice(g.InsuredValue * SaatOyunu.Core.Security.InsurancePayout)) + " ödenir."
                : "Hırsız girerse sigortasız saatler için para alamazsın.", 25, Theme.TextSoft);
            AdPair(card, "Bu gece hırsız riski", "%" + (g.RobberyRisk * 100).ToString("0.0").Replace('.', ','), g.RobberyRisk > 0.02 ? Theme.NegativeText : Theme.Text,
                "Kasada korunan", g.SafeSlots > 0 ? "en değerli " + g.SafeSlots + " saat" : "kasan yok", g.SafeSlots > 0 ? Theme.PositiveText : Theme.TextMuted);
            Wrapped(card, "Prim bir kere ödenir: saatin değerinin " + rate + "'u. Çalınırsa değerinin " + payout + "'i geri gelir, satılınca sigorta biter.", 24, Theme.TextMuted);
            long all = g.InsureAllPremium;
            if (open > 1)
            {
                BigButton(card, open + " SAATİ SİGORTALA", all, ButtonStyle.Green, "shield", g.InsureAll, s.money >= all);
                if (s.money < all) Wrapped(card, "Hepsine kasan yetmiyor; değerlilerden başla.", 24, Theme.Warning);
            }
            if (total == 0) UIKit.MakeWarning(card, "Vitrinde sigortalanacak saat yok.", Theme.TextSoft, "info");

            var sorted = new List<WatchItem>(s.inventory);
            sorted.Sort((a, b) => a.insured != b.insured ? a.insured.CompareTo(b.insured) : b.MarketValue.CompareTo(a.MarketValue));
            if (total > 0) AdHeading(list, "Vitrindeki saatlerin");
            foreach (var w in sorted) InsuranceRow(list, w);
        }

        private void InsuranceRow(RectTransform list, WatchItem w)
        {
            var g = Game;
            var card = Card(list, 18, 0f);
            var row = UIKit.MakeRow(card, 18f);
            WatchFrame(row, w.Model, w.defects, 96f);
            var col = UIKit.MakeColumn(row, 0f);
            UIKit.MakeBold(col, BrandText(w.Model), 21, Theme.TierColor(w.Model.Tier));
            UIKit.MakeBold(col, w.Model.Name, 28, Theme.Text).horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.MakeLabel(col, "Değeri " + Money.Format(w.MarketValue), 24, Theme.TextMuted);
            if (w.insured)
            {
                UIKit.MakeTag(row, "SİGORTALI", Theme.Hex(0x23573A), Theme.PositiveText, 23, 52f, "shield");
                return;
            }
            int id = w.id;
            long premium = g.InsurancePremium(w);
            var b = UIKit.MakeButton(row, "SİGORTALA", ButtonStyle.Green, Act(() => g.InsureWatch(id)), null, 92f, 27, Money.Format(premium));
            UIKit.SetLayout(b.gameObject, minWidth: 236f, preferredWidth: 236f);
            UIKit.SetInteractable(b, !BankClosed && premium <= g.State.money);
        }
    }
}
