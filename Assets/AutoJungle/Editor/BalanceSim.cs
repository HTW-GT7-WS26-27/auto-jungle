using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace AutoJungle.EditorTools
{
    /// <summary>Plays whole runs headless with a simple bot and reports win rates per battle.</summary>
    public static class BalanceSim
    {
        [MenuItem("AutoJungle/Simulate Balance (300 runs)")]
        public static void Menu() { Debug.Log(Report(300)); Debug.Log(BondCheck(400)); }

        /// <summary>Every pair of collections a run can use.</summary>
        static IEnumerable<Tribe[]> Pairs() =>
            from a in Enumerable.Range(0, GameData.CollectionCount) from b in Enumerable.Range(a + 1, GameData.CollectionCount - a - 1) select new[] { (Tribe)a, (Tribe)b };

        public static string Report(int runs, bool takeEggs = true, int seedShift = 0)
        {
            int last = GameData.FinalBattle; int[] fought = new int[last + 1], won = new int[last + 1]; float time = 0; int battles = 0, cleared = 0;
            var dmg = new Dictionary<AnimalDef, (float won, int n)>();
            var pairs = Pairs().ToList(); var pairCleared = new int[pairs.Count]; var pairRuns = new int[pairs.Count]; int eggs = 0;
            for (int i = 0; i < runs; i++)
            {
                int pair = i % pairs.Count; pairRuns[pair]++;
                var run = new RunState(i * 7919 + 1 + seedShift, pairs[pair]);
                while (run.Hearts > 0)
                {
                    BotShop(run); var sim = run.StartBattle();
                    while (sim.Winner < 0 && sim.Time < 120) { sim.Tick(); sim.Events.Clear(); }
                    bool win = sim.Winner == 0; fought[run.Battle]++; if (win) won[run.Battle]++; time += sim.Time; battles++;
                    foreach (var a in run.Team) { dmg.TryGetValue(a.Def, out var d); dmg[a.Def] = (d.won + (win ? 1 : 0), d.n + 1); }
                    run.FinishBattle(win);
                    if (win && run.Battle == last) { cleared++; pairCleared[pair]++; break; }
                    if (run.Hearts <= 0) break;
                    // The bot always takes the egg when a boss offers one.
                    if (takeEggs && run.EggDue(win)) { run.TakeEgg(); eggs++; }
                    else if (run.DraftDue(win)) run.TakeRelic(run.DraftChoices()[0]);
                    run.NextShop(win);
                    if (run.Hatch() != null && run.MustSell) run.Sell(run.Animals.Where(a => !a.Def.Mythic).OrderBy(Value).First());
                }
            }
            var sb = new StringBuilder($"AutoJungle balance: {runs} bot runs, {100f * cleared / runs:0}% cleared, average battle {time / battles:0.0}s\n");
            for (int p = 0; p < pairs.Count; p++) sb.AppendLine($"  {string.Join(" + ", pairs[p].Select(t => GameData.Collection(t).Name)),-20} cleared {100f * pairCleared[p] / pairRuns[p]:0}% of {pairRuns[p]}");
            sb.AppendLine($"  eggs taken: {eggs}");
            for (int b = 1; b <= last; b++) sb.AppendLine($"  battle {b,2}: reached {fought[b],4}, won {(fought[b] > 0 ? 100f * won[b] / fought[b] : 0):0}%");
            sb.AppendLine("  win rate when fielded: " + string.Join(", ", dmg.OrderByDescending(d => d.Value.won / d.Value.n).Select(d => $"{d.Key.Name} {100 * d.Value.won / d.Value.n:0}%")));
            return sb.ToString();
        }

        /// <summary>Fights the same enemies with a team of mixed roles, placed to form bonds, and with teams of a single role.
        /// Teams are built from the same tiers and stars, so the difference is down to bonds and role mix.</summary>
        public static string BondCheck(int trials)
        {
            var rng = new System.Random(5); int bonded = 0, apart = 0, single = 0; float bonds = 0;
            var regular = GameData.Regular.Where(a => a.Tier <= 3).ToList();
            AnimalDef Pick(Role r, int tier) => regular.Where(a => a.Role == r && a.Tier == tier).DefaultIfEmpty(regular.First(a => a.Role == r)).OrderBy(_ => rng.Next()).First();
            // Guardians in front, a striker behind each, ranged animals at the back: every animal has a neighbour of another role.
            var roles = new[] { Role.Guardian, Role.Guardian, Role.Striker, Role.Striker, Role.Ranger, Role.Mystic };
            int[] together = { 2, 3, 8, 9, 14, 15 }, spread = { 0, 5, 12, 17, 7, 10 }, block = { 2, 3, 1, 4, 8, 9 };
            for (int t = 0; t < trials; t++)
            {
                var enemies = EnemyGen.Make(10, rng);
                var tiers = roles.Select(_ => 2 + rng.Next(2)).ToArray();
                var mixed = roles.Select((r, i) => new UnitSpec { Def = Pick(r, tiers[i]), Star = 2, Cell = together[i] }).ToList();
                bonds += BattleSim.BondsOf(mixed).Count;
                if (Fight(mixed, enemies, rng)) bonded++;
                // Same animals with no neighbours, so no bonds: shows what the bonds themselves add.
                if (Fight(mixed.Select((m, i) => new UnitSpec { Def = m.Def, Star = 2, Cell = spread[i] }).ToList(), enemies, rng)) apart++;
                var role = (Role)rng.Next(4);
                if (Fight(tiers.Select((tier, i) => new UnitSpec { Def = Pick(role, tier), Star = 2, Cell = block[i] }).ToList(), enemies, rng)) single++;
            }
            return $"AutoJungle bond check against battle-10 enemies: mixed roles side by side won {100f * bonded / trials:0}% (about {bonds / trials:0.0} bonds), " +
                   $"the same animals kept apart {100f * apart / trials:0}%, a single role {100f * single / trials:0}%.";
        }

        static bool Fight(List<UnitSpec> team, List<UnitSpec> enemies, System.Random rng)
        {
            var sim = new BattleSim(team, enemies, null, rng.Next());
            while (sim.Winner < 0 && sim.Time < 120) { sim.Tick(); sim.Events.Clear(); }
            return sim.Winner == 0;
        }

        /// <summary>Buys duplicates, animals of its collections and roles it lacks first, expands when it can, trains with what's left.</summary>
        static void BotShop(RunState run)
        {
            for (int guard = 0; guard < 40; guard++)
            {
                if (run.CapCost > 0 && run.Gold >= run.CapCost + 1 && run.Animals.Count >= run.Cap) run.ExpandCap();
                int best = -1; float bs = 0;
                for (int i = 0; i < run.Offers.Length; i++)
                {
                    if (run.WhyNotBuy(i) != null) continue;
                    var d = run.Offers[i]; int copies = run.Animals.Count(a => a.Def == d);
                    float s = d.Tier * .8f + copies * 3 + (run.Team.Any(a => a.Def.Role == d.Role) ? 0 : 1.5f) + (run.CollectionCounts[(int)d.Tribe] < GameData.PerkNeeds ? .8f : 0);
                    if (run.Animals.Count < run.Cap) s += 5;
                    if (s > bs) { bs = s; best = i; }
                }
                if (best >= 0 && bs > 3) { run.Buy(best); Arrange(run); continue; }
                int it = System.Array.FindIndex(run.ItemOffers, x => x != null && run.Gold >= run.ItemCost(x) + 2);
                if (it >= 0)
                {
                    var onto = run.Team.Where(t => t.Items.Count < GameData.ItemSlots(t.Def)).OrderByDescending(Value).FirstOrDefault();
                    if (onto != null && run.BuyItem(it, onto)) continue;
                }
                if (run.Gold >= 3 + run.CapLevel && guard < 14) { run.Reroll(); continue; }
                break;
            }
            Arrange(run);
            foreach (var item in run.Bag.ToList()) { var a = run.Team.Where(t => t.Items.Count < GameData.ItemSlots(t.Def)).OrderByDescending(Value).FirstOrDefault(); if (a != null) run.Equip(item, a); }
            while (run.Battle > 3) { var a = run.Team.Where(t => run.TrainCost(t) > 0).OrderBy(t => run.TrainCost(t)).ThenByDescending(Value).FirstOrDefault(); if (a == null || !run.Train(a)) break; }
        }

        static float Value(OwnedAnimal a) => (1 + .25f * a.Def.Tier) * GameData.StarScale[a.Star - 1] * (1 + .1f * a.Train);

        static void Arrange(RunState run)
        {
            foreach (var b in run.Animals.Where(a => !a.OnBoard).OrderByDescending(Value).ToList())
            {
                if (run.TeamCount < run.Cap) { int free = Enumerable.Range(0, BattleSim.Cells).First(c => run.At(c) == null); run.Move(b, free); continue; }
                var worst = run.Team.OrderBy(Value).First(); if (Value(b) > Value(worst) * 1.05f) run.Move(b, worst.Slot);
            }
            // Keep the bench from filling up with animals the bot will not use.
            foreach (var a in run.Animals.Where(a => !a.OnBoard).OrderBy(Value).ToList()) if (run.Animals.Count(x => !x.OnBoard) > 5) run.Sell(a);
            var order = run.Team.OrderBy(a => a.Def.Role == Role.Guardian ? 0 : a.Def.Role == Role.Striker ? 1 : 2).ToList(); int n = 0;
            foreach (var a in order) a.Slot = -1 - n++;
            n = 0; foreach (var a in order) { int row = a.Def.Role == Role.Guardian ? 0 : a.Def.Role == Role.Striker ? 1 : 2; a.Slot = Enumerable.Range(0, BattleSim.Cells).OrderBy(c => Mathf.Abs(c / 6 - row) * 10 + Mathf.Abs(c % 6 - 2.4f)).First(c => run.At(c) == null); }
        }
    }
}
