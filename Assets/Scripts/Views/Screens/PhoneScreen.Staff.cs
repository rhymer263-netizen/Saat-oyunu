using System.Collections.Generic;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    // Sarı Site'nin Eleman sekmesi: fotoğraflı iş ilanları, kendi elemanların ve kişinin sayfası (yetenekler, işe alma).
    public sealed partial class PhoneScreen
    {
        private void BuildStaff(ScreenHost host, RectTransform list)
        {
            var g = Game;
            if (g.State.employees.Count > 0)
            {
                AdHeading(list, "Elemanların");
                StaffGrid(host, list, g.State.employees, false);
            }
            AdHeading(list, "Bu haftanın ilanları");
            AdNote(list, "Tezgâhtar, senin olmadığın dükkânı açar ve işletir. Temizlikçi dükkânı her akşam temizler. İşe almak için fotoğrafa dokun.");
            var cands = g.Candidates;
            if (cands.Count == 0)
                UIKit.MakeLabel(Card(list), "Bu hafta başka başvuru yok. Pazartesi yeni ilanlar gelir.", 26, Theme.TextSoft);
            else
                StaffGrid(host, list, cands, true);
        }

        /// <summary>Yan yana ikişer fotoğraflı kart.</summary>
        private void StaffGrid(ScreenHost host, RectTransform list, List<Employee> people, bool candidate)
        {
            var g = Game;
            const float gap = 18f;
            float cell = (AdCardWidth(host) - gap) * 0.5f;
            RectTransform row = null;
            for (int i = 0; i < people.Count; i++)
            {
                var e = people[i];
                if (i % 2 == 0) row = UIKit.MakeRow(list, gap, true, TextAnchor.UpperLeft);
                RectTransform photo;
                var body = AdCard(host, row, e.id.ToString(), cell * 0.8f, out photo, 18);
                UIKit.EqualWidth(body.parent);
                body.GetComponent<VerticalLayoutGroup>().spacing = 2f;
                StaffPhoto(photo, e, cell * 0.8f * 4f / 3f);
                if (!candidate)
                {
                    var shop = ShopOf(e);
                    AdTag(photo, shop != null ? ShortName(shop.District) : "BOŞTA", shop != null ? AdGreen : AdRed, Color.white,
                        shop != null ? "shop" : "warning");
                }

                var top = UIKit.MakeRow(body, 8f);
                UIKit.SetLayout(UIKit.MakeBold(top, e.name, 31, Theme.Text).gameObject, flexibleWidth: 1f);
                if (e.IsTeller) UIKit.MakeStars(top, e.stars, Property.MaxStars, 23f);
                UIKit.MakeInfoRow(body, Property.RoleName(e.Role), Money.Format(g.WageOf(e)) + "/gün", Theme.GoldLight, 23);
            }
            if (people.Count % 2 == 1) UIKit.EqualWidth(UIKit.MakeSpacer(row, 1f)); // son kart yarım genişlikte kalsın
        }

        private ShopState ShopOf(Employee e) =>
            string.IsNullOrEmpty(e.shop) ? null : Game.State.shops.Find(s => s.districtId == e.shop);

        private static Customer StaffLook(Employee e) => new Customer
        {
            Name = e.name, Female = e.female, Look = e.look, Tier = e.IsTeller ? WatchTier.OrtaSegment : WatchTier.Markasiz,
        };

        /// <summary>
        /// Elemanın fotoğrafı: arkada yıldızına göre bir yer (1 sokak tezgâhı ... 5 lüks butik; temizlikçide pencere ya da dolap),
        /// ortada kendisi, önde tezgâh. width: 4:3 fotoğrafın tam genişliği.
        /// </summary>
        private static void StaffPhoto(RectTransform frame, Employee e, float width)
        {
            string art = "Site/staff_" + (e.IsTeller ? "t" + Property.ClampStars(e.stars) : "c" + (1 + Mathf.Abs(e.look) % 2));
            var back = UIKit.MakeArt(frame, art, "Back");
            CoverPhoto(back, 0f); // kırpılırsa üstten: tezgâh hep görünsün
            var person = (RectTransform)CustomerAvatar.Create(back.transform, StaffLook(e), width * 0.625f, Expression.Happy).transform;
            UIKit.Set(person, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, person.sizeDelta);
            var front = UIKit.MakeArt(back.transform, art + "_front", "Front");
            front.rectTransform.anchorMin = Vector2.zero;
            front.rectTransform.anchorMax = new Vector2(1f, 0.35f);
            front.rectTransform.offsetMin = front.rectTransform.offsetMax = Vector2.zero;
        }

        /// <summary>Numarası verilen eleman ya da aday (yoksa null: ilan kalkmış).</summary>
        private Employee FindStaff(string id)
        {
            int n;
            if (!int.TryParse(id, out n)) return null;
            var e = Game.FindEmployee(n);
            return e != null ? e : Game.Candidates.Find(c => c.id == n);
        }

        private void BuildStaffPage(ScreenHost host, RectTransform area, Employee e)
        {
            var g = Game;
            bool mine = g.FindEmployee(e.id) != null;
            var at = mine ? ShopOf(e) : null;
            int id = e.id;

            var list = AdPage(host, area, mine ? "Bütün elemanlar" : "Bütün ilanlar", mine ? "Elemanın" : "İlan No " + ListingNo("eleman" + id));
            float width = PhotoWidth(host);
            var photo = PhotoFrame(list, width * 0.75f);
            StaffPhoto(photo, e, width);
            if (!mine) AdTag(photo, "İŞ ARIYOR", SiteYellow, SiteInk, "people");
            else if (at != null) AdTag(photo, UIKit.UpperTr(at.District.Name), AdGreen, Color.white, "shop");
            else AdTag(photo, "BOŞTA", AdRed, Color.white, "warning");

            var body = AdBody(list);
            var title = Card(body, 26, 6f);
            var row = UIKit.MakeRow(title, 14f);
            UIKit.SetLayout(UIKit.MakeBold(row, e.name, 42, Theme.Text).gameObject, flexibleWidth: 1f);
            if (e.IsTeller) UIKit.MakeStars(row, e.stars, Property.MaxStars, 44f);
            UIKit.MakeBold(title, Property.RoleName(e.Role), 27, Theme.GoldLight);
            UIKit.MakeLabel(title, e.IsTeller ? Property.StarBlurb(e.stars) : "Dükkânı her akşam pırıl pırıl yapar. Müşteriler temiz dükkânı sever.",
                27, Theme.TextSoft).horizontalOverflow = HorizontalWrapMode.Wrap;
            if (mine)
            {
                UIKit.MakeInfoRow(title, "Günlük maaşı", Money.Format(g.WageOf(e)), Theme.NegativeText, 27);
                if (at == null)
                    AdStrip(title, "Boşta ama maaşı işliyor. Bir dükkâna gönder ya da işten çıkar.", AdRed, "warning");
            }

            if (e.IsTeller)
            {
                var skills = Card(body, 26, 14f);
                AdHeading(skills, "Neyi ne kadar iyi yapar");
                SkillBar(skills, "Pazarlık", e.stars / (double)Property.MaxStars, e.stars + "/" + Property.MaxStars);
                SkillBar(skills, "Sahteyi tanıma", Property.SenseFake(e.stars));
                SkillBar(skills, "Değer biçme", 1 - Property.Noise(e.stars));
                SkillBar(skills, "Hatasız çalışma", 1 - Property.Mistake(e.stars));
            }

            var shops = Card(body, 26, 16f);
            AdHeading(shops, mine ? "Nerede çalışsın?" : "Hangi dükkâna alıyorsun?");
            for (int i = 0; i < g.State.shops.Count; i++)
            {
                int index = i;
                var shop = g.State.shops[i];
                var line = UIKit.MakeRow(shops, 20f);
                Thumb(line, shop);
                var col = UIKit.MakeColumn(line, 0f);
                UIKit.MakeBold(col, shop.District.Name, 29, Theme.Text).horizontalOverflow = HorizontalWrapMode.Wrap;
                var old = e.IsTeller ? g.TellerOf(shop) : g.CleanerOf(shop);
                bool empty = old == null && e.IsTeller && shop != g.ActiveShop;
                string who = mine && at == shop ? "Burada çalışıyor"
                    : old != null ? "Şu an " + old.name + (e.IsTeller ? " çalışıyor" : " temizliyor")
                    : empty ? "Kapalı, tezgâhtar bekliyor"
                    : e.IsTeller ? "Tezgâhtar yok, sen bakıyorsun" : "Temizlikçi yok";
                UIKit.MakeLabel(col, who, 23, mine && at == shop ? Theme.PositiveText : empty ? Theme.NegativeText : Theme.TextMuted)
                    .horizontalOverflow = HorizontalWrapMode.Wrap;
                if (mine && at == shop) continue;
                var b = UIKit.MakeButton(line, mine ? "Gönder" : "İşe al", mine ? ButtonStyle.Blue : ButtonStyle.Green,
                    Act(() => mine ? g.Transfer(id, index) : g.Hire(id, index)), null, 92f, 30, Money.Format(g.WageAt(e, shop)) + "/gün");
                UIKit.SetLayout(b.gameObject, minWidth: 236f, preferredWidth: 236f, flexibleWidth: 0f);
            }

            if (!mine) return;
            UIKit.MakeButton(body, "İşten çıkar", ButtonStyle.Dark, () =>
                Modal.Confirm(Ui.OverlayLayer, e.name + " işten çıkarılsın mı?", "Maaşı kesilir; şube tezgâhtarsız kalırsa kapanır.", "Çıkar",
                    ButtonStyle.Red, () =>
                    {
                        Ui.Report(g.Fire(id));
                        BackToList();
                    }), "x", 84f, 28);
        }

        /// <summary>Yetenek çubuğu: ad, dolu çubuk, sağda yüzde.</summary>
        private static void SkillBar(RectTransform card, string label, double value, string text = null)
        {
            var row = UIKit.MakeRow(card, 18f);
            var name = UIKit.MakeLabel(row, label, 26, Theme.TextSoft);
            UIKit.SetLayout(name.gameObject, minWidth: 230f, preferredWidth: 230f, flexibleWidth: 0f);
            var track = UIKit.MakePanel(row, Theme.Hex(0x3A3445), 10f, "Track");
            UIKit.SetLayout(track.gameObject, minHeight: 20f, preferredHeight: 20f, flexibleWidth: 1f);
            var fill = UIKit.MakePanel(track.transform, Theme.GoldLight, 10f, "Fill");
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp((float)value, 0.04f, 1f), 1f);
            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
            var right = UIKit.MakeBold(row, text != null ? text : "%" + Mathf.RoundToInt((float)value * 100f), 26, Theme.Text, TextAnchor.MiddleRight);
            UIKit.SetLayout(right.gameObject, minWidth: 74f, preferredWidth: 74f, flexibleWidth: 0f);
        }

        /// <summary>Dükkânın küçük, yuvarlak köşeli fotoğrafı.</summary>
        private void Thumb(RectTransform row, ShopState shop)
        {
            var frame = UIKit.MakePanel(row, AdInner, 18f, "Thumb");
            UIKit.FixedSize(frame.gameObject, 156f, 104f);
            frame.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            CoverPhoto(UIKit.MakeArt(frame.transform, ShopPhoto(shop, false), "Photo"), ShopPhotoKeep);
        }
    }
}
