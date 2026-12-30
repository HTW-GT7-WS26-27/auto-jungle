using System;
using System.Collections.Generic;
using System.Linq;

namespace AutoJungle
{
    /// <summary>Builds the enemy team for a battle. Difficulty grows through team size, tiers, stars, items and flat scaling.</summary>
    public static class EnemyGen
    {
        public static bool IsBoss(int battle) => battle % 4 == 0;

        // Tuning knobs. Check changes with the menu AutoJungle > Simulate Balance.
        static float HpScale(int b) => .02f + .022f * (b - 1) + (b > GameData.FinalBattle ? .22f * (b - GameData.FinalBattle) : 0);
        static float AtkScale(int b) => .02f + .016f * (b - 1) + (b > GameData.FinalBattle ? .16f * (b - GameData.FinalBattle) : 0);

        static readonly string[] Bosses = { "hog", "panda", "lion", "polar", "elephant" };

        public static string BossName(int battle) => Bosses[(battle / 4 - 1) % Bosses.Length] switch
        {
            "hog" => "Old Tusker", "panda" => "Bamboo Baron", "lion" => "The Jungle King", "polar" => "Avalanche", _ => "Mount Trunk"
        };

        public static List<UnitSpec> Make(int battle, Random rng)
        {
            bool boss = IsBoss(battle);
            int count = Math.Min(8, 2 + battle / 2);
            if (boss) count = Math.Max(2, count - 2 - battle / 12);
            float star2 = battle < 4 ? 0 : Math.Min(.95f, (battle - 3) * .08f), star3 = battle < 12 ? 0 : Math.Min(.8f, (battle - 11) * .08f);

            // A theme tribe makes enemy teams trigger synergies of their own.
            var theme = (Tribe)rng.Next(GameData.CollectionCount);
            var team = new List<UnitSpec>();
            for (int i = 0; i < count; i++)
            {
                int tier = GameData.RollTier(battle, rng);
                var pool = GameData.Regular.Where(a => a.Tier <= tier && a.Tier >= tier - 1 && team.All(t => t.Def != a)).ToList();
                var themed = pool.Where(a => a.Tribe == theme).ToList();
                if (themed.Count > 0 && rng.NextDouble() < .6) pool = themed;
                if (pool.Count == 0) pool = GameData.Regular.ToList();
                double r = rng.NextDouble();
                team.Add(new UnitSpec
                {
                    Def = pool[rng.Next(pool.Count)], Star = r < star3 ? 3 : r < star3 + star2 ? 2 : 1,
                    Train = Math.Min(GameData.MaxTrain, Math.Max(0, (battle - 4) / 3))
                });
            }
            // Never field a team without a front line.
            if (!boss && team.All(t => !t.Def.Melee)) team[0].Def = GameData.Find("hog");
            if (boss)
                team.Add(new UnitSpec
                {
                    Def = GameData.Find(Bosses[(battle / 4 - 1) % Bosses.Length]), Boss = true, Star = battle < 12 ? 1 : 2,
                    Train = battle / 4, Extra = new Mods { Hp = battle < 12 ? 2.2f : 1f, Atk = battle < 12 ? .35f : .2f, EnergyGain = .4f }
                });

            for (int i = 0; i < battle / 3; i++)
            {
                var u = team[rng.Next(team.Count)];
                if (u.Items.Count < GameData.ItemSlots(u.Def)) u.Items.Add(GameData.Items[rng.Next(GameData.Items.Length)]);
            }
            foreach (var u in team) u.Extra.Add(new Mods { Hp = HpScale(battle), Atk = AtkScale(battle) });
            Place(team, rng);
            return team;
        }

        static void Place(List<UnitSpec> team, Random rng)
        {
            var used = new HashSet<int>();
            foreach (var u in team.OrderByDescending(t => t.Boss))
            {
                int row = u.Boss ? 1 : u.Def.Role == Role.Guardian ? 0 : u.Def.Role == Role.Striker ? rng.Next(2) : 2;
                int[] cols = u.Boss ? new[] { 2 } : new[] { 2, 3, 1, 4, 0, 5 }.OrderBy(_ => rng.Next()).ToArray();
                u.Cell = new[] { row, 2, 1, 0 }.SelectMany(r => cols.Select(c => r * BattleSim.Cols + c)).First(c => !used.Contains(c));
                used.Add(u.Cell);
                // A boss takes up its neighbours too.
                if (u.Boss) foreach (int n in new[] { 1, 3, -6, 6, 7, -5 }) used.Add(u.Cell + n);
            }
        }
    }
}
