using System;
using System.Collections.Generic;
using System.Linq;
using SaatOyunu.Core;

namespace SaatOyunu.Tests
{
    internal static partial class MiniTests
    {
        /// <summary>Gece kapısı: her ziyaretçi, her gölge ayrıntısı, her son; sahne bozulmadan akar ve çizimleri vardır.</summary>
        public static void RunKnock(Action<bool, string> check)
        {
            LoadPeople();
            var art = new HashSet<string>();
            int most = 0, run = 0;
            var models = Catalog.Models.Where(m => m.IsBranded).ToList();
            var ends = new Dictionary<KnockKind, KnockEnd[]>
            {
                [KnockKind.Robber] = new[] { KnockEnd.Robbed, KnockEnd.Saved, KnockEnd.Ignored },
                [KnockKind.Finder] = new[] { KnockEnd.Friendly, KnockEnd.Ignored },
                [KnockKind.Riza] = new[] { KnockEnd.Friendly, KnockEnd.Ignored },
            };
            foreach (KnockKind kind in Enum.GetValues(typeof(KnockKind)))
                foreach (var end in ends.TryGetValue(kind, out var list) ? list : new[] { KnockEnd.Bought, KnockEnd.Declined, KnockEnd.WalkedOff, KnockEnd.Ignored })
                    foreach (float height in new[] { 760f, 1200f, 1700f })
                    {
                        run++;
                        string who = "gece " + kind + " " + end + " " + height;
                        var k = new KnockState
                        {
                            day = 9, kind = (int)kind, look = run * 911 + 7, female = run % 3 == 0, name = "Ayşe Yılmaz", voice = run, price = 4_200,
                            signs = 1 << run % 8 | 1 << (run + 3) % 8,
                            watch = new WatchItem { modelId = models[run * 7 % models.Count].Id, condition = 2, serial = "A" },
                        };
                        k.line = NightKnocks.Voice(k);
                        var g = new MiniKnock(k, (Weather)(run % 4), run % 2 == 0, run) { Top = 230f };
                        g.Resize(height);
                        void Go(float seconds)
                        {
                            for (int f = 0; f < seconds * 60f; f++)
                            {
                                g.Advance(Dt);
                                g.Step(Dt);
                                if (f % 15 == 0) Inspect(g, who, art, check, ref most);
                            }
                        }
                        Go(2.5f);
                        k.asked = 1 + run % 2;
                        k.line = NightKnocks.Answer(k);
                        g.Update();
                        Go(1.5f);
                        if (end != KnockEnd.Ignored)
                        {
                            k.line = NightKnocks.DoorLine(k);
                            if (end != KnockEnd.Friendly && kind != KnockKind.Robber)
                            {
                                k.stage = (int)KnockStage.Offer;
                                g.Update();
                                Go(1.5f);
                            }
                        }
                        k.stage = (int)KnockStage.Done;
                        k.end = (int)end;
                        g.Update();
                        Go(6f);
                        check(g.Ended && !g.Done, who + ": sahne bitişi");
                        // Kayıttan dönünce son hâliyle kurulur
                        g = new MiniKnock(k, Weather.Gunesli, true, run) { Top = 230f };
                        g.Resize(height);
                        Go(0.5f);
                        check(g.Ended, who + ": yeniden kurulan sahne");
                    }
            check(most < 20000, "gece sahnesi çok kalabalık: " + most);
            Exists(art, check);
        }
    }
}
