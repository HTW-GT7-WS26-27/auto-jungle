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
        public static void Menu() => Debug.Log(Report(300));

        public static string Report(int runs)
        {
            int last = GameData.FinalBattle; int[] fought = new int[last + 1], won = new int[last + 1]; float time = 0; int battles = 0, cleared = 0;
            var dmg = new Dictionary<AnimalDef, (float won, int n)>();
            for (int i = 0; i < runs; i++)
            {
                var run = new RunState(i * 7919 + 1);
                while (run.Hearts > 0)
                {
                    BotShop(run); var sim = run.StartBattle();
                    while (sim.Winner < 0 && sim.Time < 120) { sim.Tick(); sim.Events.Clear(); }
                    bool win = sim.Winner == 0; fought[run.Battle]++; if (win) won[run.Battle]++; time += sim.Time; battles++;
                    foreach (var a in run.Team) { dmg.TryGetValue(a.Def, out var d); dmg[a.Def] = (d.won + (win ? 1 : 0), d.n + 1); }
                    run.FinishBattle(win);
                    if (win && run.Battle == last) { cleared++; break; }
                    if (run.Hearts <= 0) break;
                    if (run.DraftDue(win)) run.TakeRelic(run.DraftChoices()[0]);
                    run.NextShop(win);
                }
            }
            var sb = new StringBuilder($"AutoJungle balance: {runs} bot runs, {100f * cleared / runs:0}% cleared, average battle {time / battles:0.0}s\n");
            for (int b = 1; b <= last; b++) sb.AppendLine($"  battle {b,2}: reached {fought[b],4}, won {(fought[b] > 0 ? 100f * won[b] / fought[b] : 0):0}%");
            sb.AppendLine("  win rate when fielded: " + string.Join(", ", dmg.OrderByDescending(d => d.Value.won / d.Value.n).Select(d => $"{d.Key.Name} {100 * d.Value.won / d.Value.n:0}%")));
            return sb.ToString();
        }

        /// <summary>Buys duplicates and shared tribes first, expands when it can, trains with what's left.</summary>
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
                    float s = d.Tier * .8f + copies * 3 + run.Animals.Where(a => a.Def != d).Select(a => a.Def).Distinct().Sum(o => (o.Tribe == d.Tribe ? 1 : 0) + (o.Role == d.Role ? .6f : 0));
                    if (run.Animals.Count < run.Cap) s += 5;
                    if (s > bs) { bs = s; best = i; }
                }
                if (best >= 0 && bs > 3) { run.Buy(best); Arrange(run); continue; }
                int it = System.Array.FindIndex(run.ItemOffers, x => x != null && run.Gold >= run.ItemCost(x) + 2);
                if (it >= 0)
                {
                    var onto = run.Team.Where(t => t.Items.Count < GameData.MaxItems).OrderByDescending(Value).FirstOrDefault();
                    if (onto != null && run.BuyItem(it, onto)) continue;
                }
                if (run.Gold >= 3 + run.CapLevel && guard < 14) { run.Reroll(); continue; }
                break;
            }
            Arrange(run);
            foreach (var item in run.Bag.ToList()) { var a = run.Team.Where(t => t.Items.Count < GameData.MaxItems).OrderByDescending(Value).FirstOrDefault(); if (a != null) run.Equip(item, a); }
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
