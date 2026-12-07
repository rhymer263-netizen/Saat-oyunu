using SaatOyunu.Core;
using UnityEngine;

namespace SaatOyunu.Views
{
    /// <summary>Semtler: yeni dükkan açma ve hangi dükkanda çalışacağını seçme.</summary>
    public sealed class DistrictsScreen : ScreenView
    {
        public DistrictsScreen(GameUI ui) : base(ui)
        {
        }

        public override string StateKey => "semtler";

        public override void Build(RectTransform list)
        {
            var g = Game;

            var header = UIKit.MakeCard(list);
            Title(header, "Semtler");
            Hint(header, "Pahalı semtlerde zengin müşteriler ve pahalı markalar var. Yeni dükkan açınca eskisi " +
                         "şube olarak kazandırmaya devam eder; her sabah hangi dükkanda çalışacağını seçebilirsin.");
            UIKit.MakeInfoRow(header, "İtibarın", g.State.reputation.ToString());
            UIKit.MakeInfoRow(header, "Kasa", Money.Format(g.State.money), Theme.Accent);

            foreach (var district in Districts.All) BuildDistrictCard(list, district);
        }

        private void BuildDistrictCard(RectTransform list, District d)
        {
            var g = Game;
            int index = g.IndexOfShop(d.Id);
            bool owned = index >= 0;
            bool active = owned && index == g.State.activeShop;
            bool reputationOk = g.State.reputation >= d.RequiredReputation;
            bool moneyOk = g.State.money >= d.OpenCost;

            var card = UIKit.MakeCard(list, active ? Theme.SurfaceAlt : Theme.Surface, 30, 12);
            var titleRow = UIKit.MakeRow(card, 12f);
            var name = UIKit.MakeLabel(titleRow, d.Name, Theme.FontLarge, Theme.Text, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.SetLayout(name.gameObject, flexibleWidth: 1f);
            if (active) UIKit.MakeChip(titleRow, "BURADASIN", Theme.Accent);
            else if (owned) UIKit.MakeChip(titleRow, "ŞUBEN", Theme.Positive);
            else if (reputationOk && moneyOk) UIKit.MakeChip(titleRow, "AÇILABİLİR", Theme.Positive);
            else UIKit.MakeChip(titleRow, "KİLİTLİ", Theme.Neutral, Theme.TextMuted);

            Hint(card, d.Description);
            UIKit.MakeInfoRow(card, "Günlük kira", Money.Format(d.DailyRent), Theme.Text, Theme.FontSmall);
            UIKit.MakeInfoRow(card, "Günlük müşteri", "~" + d.BaseCustomers, Theme.Text, Theme.FontSmall);
            var mix = UIKit.MakeLabel(card, "Müşteri profili: " + TierMix(d), Theme.FontSmall, Theme.TextMuted);
            mix.supportRichText = true;

            if (active)
            {
                Hint(card, "Bugün bu dükkanda çalışıyorsun.");
                return;
            }

            if (owned)
            {
                var shop = g.State.shops[index];
                UIKit.MakeInfoRow(card, "Şube geliri (sen yokken)", "+" + Money.Format(g.BranchIncomeOf(shop)) + " / gün",
                    Theme.Positive, Theme.FontSmall);
                bool morning = g.Phase == DayPhase.Morning;
                int shopIndex = index;
                var go = UIKit.MakeButton(card, "BUGÜN BURADA ÇALIŞ", Theme.Neutral, Act(() => g.SwitchActiveShop(shopIndex)),
                    Theme.FontBody, null, 110f);
                go.interactable = morning;
                if (!morning) Hint(card, "Dükkan değiştirmek için ertesi sabahı bekle.");
                return;
            }

            UIKit.MakeInfoRow(card, "Gereken itibar", d.RequiredReputation + (reputationOk ? "  (tamam)" : "  (sende " + g.State.reputation + ")"),
                reputationOk ? Theme.Positive : Theme.Warning, Theme.FontSmall);
            UIKit.MakeInfoRow(card, "Açılış bedeli", Money.Format(d.OpenCost), moneyOk ? Theme.Positive : Theme.Warning, Theme.FontSmall);

            string id = d.Id;
            string question = d.Name + " semtinde " + Money.Format(d.OpenCost) + " karşılığında dükkan açılsın mı?\n" +
                              "Günlük kira: " + Money.Format(d.DailyRent);
            var open = UIKit.MakeButton(card, "DÜKKAN AÇ  ·  " + Money.Format(d.OpenCost), Theme.Accent,
                () => Modal.Confirm(Ui.OverlayLayer, "Yeni dükkan", question, "Aç", Theme.Accent,
                    () => Ui.Report(g.OpenNewShop(id))),
                Theme.FontBody, Theme.OnAccent, 110f);
            open.interactable = reputationOk && moneyOk;
        }
    }
}
