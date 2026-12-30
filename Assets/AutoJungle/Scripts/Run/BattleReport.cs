using System.Collections.Generic;
using System.Linq;

namespace AutoJungle
{
    /// <summary>What every animal did in one battle. The run keeps one per battle for the history tab in the shop.</summary>
    public class BattleReport
    {
        public class Line { public AnimalDef Def; public int Star; public float Damage, Taken, Healed, Shield, Energy; }

        public int Battle; public bool Won;
        /// <summary>The heading over the enemy table: the boss's name, or "Enemies".</summary>
        public string Enemy;
        public List<Line> Team, Enemies;

        public static BattleReport From(BattleSim sim, int battle, bool won) => new BattleReport
        {
            Battle = battle, Won = won, Enemy = EnemyGen.IsBoss(battle) ? EnemyGen.BossName(battle) : "Enemies",
            Team = Lines(sim, 0), Enemies = Lines(sim, 1)
        };

        static List<Line> Lines(BattleSim sim, int side) => sim.Units.Where(u => u.Side == side && !u.Summon).Select(u => new Line
        {
            Def = u.Def, Star = u.Spec.Star, Damage = u.DamageDone, Taken = u.DamageTaken, Healed = u.HealingDone, Shield = u.ShieldDone, Energy = u.EnergyGained
        }).OrderByDescending(l => l.Damage).ToList();
    }
}
