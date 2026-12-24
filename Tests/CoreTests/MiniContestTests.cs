using System;
using System.Collections.Generic;
using System.Linq;
using SaatOyunu.Core;

namespace SaatOyunu.Tests
{
    internal static partial class MiniTests
    {
        /// <summary>Kupa, ustanın atölyesi ve televizyon stüdyosu: her durumu her ekran boyunda çizilir, akış takılmaz.</summary>
        public static void RunContests(Action<bool, string> check)
        {
            LoadPeople();
            var art = new HashSet<string>();
            int most = 0;
            float[] heights = { 1000f, 1300f, 1900f };

            void Run(MiniPlay g, float seconds, string who, float height)
            {
                g.Resize(height);
                for (int f = 0; f < seconds * 60f; f++)
                {
                    g.Advance(Dt);
                    g.Step(Dt);
                    if (f % 30 == 0) Inspect(g, who, art, check, ref most);
                }
                check(!g.Done, who + ": kendi kendine bitti");
            }

            // Kupa: her tur sonucu, tören, atlama
            for (int k = 0; k < 6; k++)
            {
                var cup = new Bracket(20 + k, 30, 5, 3);
                var scores = new List<double>();
                var g = new MiniBracket(cup, scores, k % 2 == 0 ? "kenan" : "", false, k);
                int settled = 0;
                g.Settling = () => settled++;
                string who = "kupa " + k;
                Run(g, 0.5f, who, heights[k % 3]);
                bool win = k % 3 != 0;
                for (int round = 0; round < Bracket.Rounds && !cup.Over(scores); round++)
                {
                    scores.Add(win || round < k / 2 ? 1.0 : 0.0);
                    g.Continue();
                    if (k == 4) g.Skip();
                    Run(g, 7f, who + " tur " + round, heights[(k + round) % 3]);
                    check(g.Settled, who + ": ağaç yerine oturmadı (tur " + round + ")");
                }
                check(settled > 0, who + ": bitişi haber vermedi");
                g.Ceremony(cup.PlaceOf(scores));
                check(g.InCeremony, who + ": tören başlamadı");
                Run(g, 4f, who + " tören", heights[k % 3]);
            }

            // Ustanın atölyesi: her dert, üç muayene, mühür ve hediye
            foreach (var r in Repairs.All)
                for (int k = 0; k < 3; k++)
                {
                    var model = Catalog.Models[(int)r.Defect * 3 + k * 11];
                    var g = new MiniMaster(model, r.Defect, Contests.RareTools.Take(k).Select(t => t.Id), k * 2, k) { Hour = 3.5f, Minute = 40f, Second = 12.5f };
                    g.Say("Kulağını iyice daya. Saat konuşur evlat, yeter ki dinlemesini bil.");
                    string who = "usta " + r.Name + " " + k;
                    for (int look = 0; look < Contests.LookNames.Length; look++)
                    {
                        g.Look(look);
                        Run(g, 2.4f, who + " muayene " + look, heights[k]);
                    }
                    g.Pass(Contests.RareTools[k].Id);
                    Run(g, 4f, who + " mühür", heights[k]);
                    Run(new MiniMaster(null, r.Defect, new string[0], 0, k), 0.6f, who + " kapalı", heights[k]);
                }

            // Fiyat yayını: cetvel sürüklenir, uçlarda durur, açılış haber verir
            for (int seed = 1; seed <= 4; seed++)
            {
                var guests = PriceShow.PickGuests(Rng.For(seed, 1, 1));
                var rounds = PriceShow.Make(Rng.For(seed, 1, 2), 1 + seed % 4, guests);
                var g = new MiniShow(guests, seed) { Active = true };
                int revealed = 0;
                g.Revealed = () => revealed++;
                for (int i = 0; i < rounds.Count; i++)
                {
                    string who = "fiyat " + seed + "/" + i;
                    g.SetRound(rounds[i], i, new int[3], i > 0);
                    g.Active = true;
                    if (i == 1) g.ShowHint();
                    Run(g, 0.5f, who, heights[seed % 3]);
                    float y = g.Height / 2f - 74f;
                    g.PointerDown(0f, y);
                    for (int f = 0; f < 60; f++) { g.PointerMove((i % 2 == 0 ? -8f : 8f) * f, y); g.Advance(Dt); g.Step(Dt); }
                    g.PointerUp(0f, y);
                    check(i % 2 == 0 ? g.Price > rounds[i].Low : g.Price < rounds[i].High, who + ": cetvel kaymadı");
                    long was = g.Price;
                    g.Nudge(i % 2 == 0 ? -1 : 1);
                    check(i % 2 == 0 ? g.Price <= was : g.Price >= was, who + ": ince ayar ters");
                    check(g.Price >= rounds[i].Low && g.Price <= rounds[i].High, who + ": fiyat cetvelin dışında");
                    int winner;
                    g.Reveal(new ShowTurn
                    {
                        Round = i, Value = rounds[i].Value, Guesses = new[] { g.Price, rounds[i].Guesses[0], rounds[i].Guesses[1] },
                        Points = PriceShow.Points(rounds[i], i, g.Price, out winner), Winner = winner, Bullseye = new[] { false, true, false },
                    });
                    check(g.Revealing, who + ": açılış başlamadı");
                    Run(g, 4.5f, who + " açılış", heights[seed % 3]);
                    check(!g.Revealing && revealed == i + 1, who + ": açılış bitmedi");
                }
                g.Finale(1 + seed % 3);
                Run(g, 2f, "fiyat final " + seed, heights[seed % 3]);
            }

            // Marka yayını: üç aşama ve açılış; markanın yazısı bandın altında kalır
            for (int seed = 1; seed <= 6; seed++)
            {
                var guests = PriceShow.PickGuests(Rng.For(seed, 2, 1));
                var rounds = BrandShow.Make(Rng.For(seed, 2, 2), seed % 6, guests);
                var g = new MiniBrand(guests, seed);
                int revealed = 0;
                g.Revealed = () => revealed++;
                for (int i = 0; i < rounds.Count; i++)
                {
                    var r = rounds[i];
                    string who = "marka " + seed + "/" + i;
                    g.SetRound(r, i, 0, new int[3], i > 0);
                    g.Active = true;
                    Run(g, 0.4f, who, heights[seed % 3]);
                    for (int s = 1; s <= i % 3; s++)
                    {
                        g.Open(s);
                        Run(g, 0.8f, who + " aşama " + s, heights[seed % 3]);
                    }
                    int code = BrandShow.Code(i % 3, (r.Answer + i % 2) % 4);
                    g.Reveal(new BrandTurn
                    {
                        Round = i, Brand = r.Model.Brand, Picks = new[] { r.Choices[BrandShow.ChoiceOf(code)], r.Choices[r.Picks[0]], r.Choices[r.Picks[1]] },
                        Stages = new[] { i % 3, r.Stages[0], r.Stages[1] }, Right = new[] { i % 2 == 0, r.Picks[0] == r.Answer, r.Picks[1] == r.Answer },
                        Points = BrandShow.Points(r, i, code),
                    });
                    Run(g, 4.5f, who + " açılış", heights[seed % 3]);
                    check(!g.Revealing && revealed == i + 1, who + ": açılış bitmedi");
                }
                g.Finale(1 + seed % 3);
                Run(g, 1f, "marka final " + seed, heights[seed % 3]);
            }
            check(most > 500, "sahneler boş");
            Exists(art, check);
        }
    }
}
