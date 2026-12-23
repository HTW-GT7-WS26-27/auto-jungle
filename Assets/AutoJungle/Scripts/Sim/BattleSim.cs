using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AutoJungle
{
    /// <summary>Everything the simulation needs to know about one fighter.</summary>
    public class UnitSpec
    {
        public AnimalDef Def; public int Star = 1, Train, Cell; public bool Boss;
        public List<ItemDef> Items = new List<ItemDef>();
        public Mods Extra = new Mods();
        /// <summary>The owned animal this came from; null for enemies.</summary>
        public OwnedAnimal Owner;
    }

    public class Unit
    {
        public UnitSpec Spec; public int Side; public Vector2 Pos; public Mods Mods;
        public float MaxHp, Hp, Atk, Shield, Energy;
        public Unit Target;
        public float AttackTimer, CastLock, StunT, SlowT, SlowAmt, HasteT, HasteAmt, MightT, MightAmt, PoisonT, PoisonDps, PoisonTick, TauntT;
        public Unit Taunter, Poisoner;
        /// <summary>Bonds. A Ranger with a Mark bond marks what it hits for <see cref="MarkFor"/>; a Mystic with a Ward bond also heals and shields <see cref="WardOf"/>.</summary>
        public Unit MarkFor, WardOf, MarkedBy; public float MarkT;
        public bool Moving, Revived;
        /// <summary>Battle totals. Damage taken counts what shields absorbed too, so it matches the attacker's damage done.
        /// Shield counts only what fit under the cap; energy counts what this unit gained for itself
        /// (attacking, being hit) plus what its ability gave allies.</summary>
        public float DamageDone, DamageTaken, HealingDone, ShieldDone, EnergyGained;
        public bool Alive => Hp > 0;
        public AnimalDef Def => Spec.Def;
        public float Radius => Spec.Boss ? 1f : 0.56f;
        /// <summary>Energy needed to use the ability, after Focus.</summary>
        public float CastCost => Def.EnergyCost * (1 - Mathf.Min(Mods.Thrift, .5f));
    }

    public enum Ev { Attack, Damage, Heal, Shield, Dodge, Cast, Stun, Buff, Death, Revive, Leap, Area }

    public struct BattleEvent
    {
        public Ev Type; public Unit Src, Dst; public float Value; public bool Crit, Ability; public Vector2 Pos;
    }

    /// <summary>Deterministic battle with no Unity scene dependency, so it can be run headless for balancing.
    /// Call <see cref="Tick"/> at <see cref="Dt"/> and read <see cref="Events"/> to draw it.</summary>
    public class BattleSim
    {
        public const float Dt = 1f / 30f, CellSize = 1.5f, ProjectileSpeed = 13f, SuddenDeathAt = 35f, MarkBonus = .15f, MarkTime = 3f;
        public const int Cols = 6, Rows = 3, Cells = Cols * Rows;
        const float HalfWidth = 4.7f, HalfDepth = 4.7f;

        public readonly List<Unit> Units = new List<Unit>();
        public readonly List<BattleEvent> Events = new List<BattleEvent>();
        public float Time { get; private set; }
        /// <summary>-1 while running, otherwise the winning side.</summary>
        public int Winner { get; private set; } = -1;

        struct Pending { public float At; public Unit Src, Dst; public float Amount; public bool Crit; }
        readonly List<Pending> pending = new List<Pending>();
        readonly System.Random rng;

        /// <summary>Cells count from the front row outwards: row 0 faces the enemy.</summary>
        public static Vector2 CellPos(int cell, int side)
        {
            float x = (cell % Cols - (Cols - 1) * .5f) * CellSize, z = (cell / Cols + .5f) * CellSize;
            return new Vector2(x, side == 0 ? -z : z);
        }

        public BattleSim(List<UnitSpec> player, List<UnitSpec> enemy, Mods playerTeam, int seed)
        {
            rng = new System.Random(seed);
            AddTeam(player, 0, playerTeam); AddTeam(enemy, 1, null);
        }

        /// <summary>How many animals of each collection one side has on the board. Mythic animals belong to none.</summary>
        public static int[] CountCollections(IEnumerable<AnimalDef> defs)
        {
            var counts = new int[GameData.CollectionCount];
            foreach (var d in defs) if (GameData.Collection(d.Tribe) != null) counts[(int)d.Tribe]++;
            return counts;
        }

        /// <summary>Final bonuses for one fighter: its own extras and items, the team's relics, collection perks and its bonds.</summary>
        public static Mods TotalMods(UnitSpec s, int[] collections, Mods team, IEnumerable<BondDef> bonds)
        {
            var m = new Mods().Add(s.Extra);
            if (team != null) m.Add(team);
            foreach (var i in s.Items) m.Add(i.Mods);
            for (int c = 0; c < collections.Length; c++) if (collections[c] >= GameData.PerkNeeds) m.Add(GameData.Collections[c].Perk);
            foreach (var b in bonds) m.Add(b.For(s.Def.Role));
            return m;
        }

        public static List<Bond> BondsOf(IEnumerable<UnitSpec> specs) => GameData.FindBonds(specs.Select(s => (s.Cell, s.Def.Role)));

        public static float StatScale(UnitSpec s) => GameData.StarScale[s.Star - 1] * (1 + GameData.TrainBonus * s.Train);
        public static float MaxHpOf(UnitSpec s, Mods m) => s.Def.Hp * StatScale(s) * (1 + m.Hp);
        public static float AtkOf(UnitSpec s, Mods m) => s.Def.Atk * StatScale(s) * (1 + m.Atk);

        void AddTeam(List<UnitSpec> specs, int side, Mods team)
        {
            var counts = CountCollections(specs.Select(s => s.Def));
            var bonds = BondsOf(specs); var byCell = new Dictionary<int, Unit>();
            foreach (var s in specs)
            {
                var m = TotalMods(s, counts, team, bonds.Where(b => b.Has(s.Cell)).Select(b => b.Def));
                var u = new Unit { Spec = s, Side = side, Pos = CellPos(s.Cell, side), Mods = m, MaxHp = MaxHpOf(s, m), Atk = AtkOf(s, m), Energy = m.Energy };
                u.Hp = u.MaxHp; u.AttackTimer = .3f + .3f * (float)rng.NextDouble();
                Units.Add(u); byCell[s.Cell] = u;
            }
            foreach (var b in bonds)
            {
                Unit x = byCell[b.CellA], y = byCell[b.CellB];
                if (x.Def.Role == b.Def.B) (x, y) = (y, x); // x has role A
                if (b.Def.Mark) y.MarkFor = x;  // the Ranger marks for the Striker
                if (b.Def.Ward) y.WardOf = x;   // the Mystic also looks after the Guardian
            }
        }

        public void Tick()
        {
            if (Winner >= 0) return;
            Time += Dt;
            for (int i = pending.Count - 1; i >= 0; i--)
            {
                if (pending[i].At > Time) continue;
                var p = pending[i]; pending.RemoveAt(i); LandAttack(p);
            }
            foreach (var u in Units) if (u.Alive) Step(u);
            Separate();
            bool a = Units.Any(u => u.Side == 0 && u.Alive), b = Units.Any(u => u.Side == 1 && u.Alive);
            if (!a || !b) Winner = a ? 0 : 1;
        }

        void Step(Unit u)
        {
            u.StunT -= Dt; u.SlowT -= Dt; u.HasteT -= Dt; u.MightT -= Dt; u.TauntT -= Dt; u.CastLock -= Dt; u.MarkT -= Dt;
            if (u.PoisonT > 0)
            {
                u.PoisonT -= Dt; u.PoisonTick += Dt;
                if (u.PoisonTick >= .5f) { u.PoisonTick -= .5f; Hurt(u.Poisoner, u, u.PoisonDps * .5f, false, false, false); if (!u.Alive) return; }
            }
            u.Moving = false;
            if (u.StunT > 0 || u.CastLock > 0) return;

            if (u.TauntT > 0 && u.Taunter != null && u.Taunter.Alive) u.Target = u.Taunter;
            else if (u.Target == null || !u.Target.Alive || (u.Def.Melee && !InRange(u, u.Target))) u.Target = Nearest(u);
            if (u.Target == null) return;

            float slow = u.SlowT > 0 ? 1 - u.SlowAmt : 1;
            u.AttackTimer -= Dt * slow * (1 + u.Mods.Haste + (u.HasteT > 0 ? u.HasteAmt : 0));
            if (!InRange(u, u.Target))
            {
                u.Moving = true;
                u.Pos += (u.Target.Pos - u.Pos).normalized * (u.Def.Speed * slow * Dt);
                return;
            }
            if (u.Energy >= u.CastCost) { Cast(u); return; }
            if (u.AttackTimer > 0) return;

            u.AttackTimer = u.Def.Interval;
            GainEnergy(u, u, 12 * (1 + u.Mods.EnergyGain));
            bool crit = rng.NextDouble() < .05 + u.Mods.Crit;
            float delay = u.Def.Melee ? .12f : (u.Target.Pos - u.Pos).magnitude / ProjectileSpeed;
            pending.Add(new Pending { At = Time + delay, Src = u, Dst = u.Target, Amount = CurrentAtk(u) * (crit ? 1.8f : 1), Crit = crit });
            Emit(Ev.Attack, u, u.Target, delay);
        }

        static float CurrentAtk(Unit u) => u.Atk * (u.MightT > 0 ? 1 + u.MightAmt : 1);
        static bool InRange(Unit a, Unit b) => (a.Pos - b.Pos).magnitude <= a.Def.Range + a.Radius + b.Radius - 1f + .05f;
        IEnumerable<Unit> Foes(Unit u) => Units.Where(o => o.Side != u.Side && o.Alive);
        IEnumerable<Unit> Friends(Unit u) => Units.Where(o => o.Side == u.Side && o.Alive);

        Unit Nearest(Unit u)
        {
            Unit best = null; float bd = float.MaxValue;
            foreach (var o in Units)
            {
                if (o.Side == u.Side || !o.Alive) continue;
                float d = (o.Pos - u.Pos).sqrMagnitude;
                if (d < bd) { bd = d; best = o; }
            }
            return best;
        }

        void LandAttack(Pending p)
        {
            if (!p.Dst.Alive) return;
            if (rng.NextDouble() < Mathf.Min(p.Dst.Mods.Dodge, .6f)) { Emit(Ev.Dodge, p.Src, p.Dst); return; }
            Hurt(p.Src, p.Dst, p.Amount, p.Crit, false, true); Mark(p.Src, p.Dst);
            var m = p.Src.Mods;
            if (m.Poison > 0) AddPoison(p.Src, p.Dst, m.Poison * CurrentAtk(p.Src), 3f);
            if (m.Splash > 0)
                foreach (var o in Foes(p.Src).ToList())
                    if (o != p.Dst && (o.Pos - p.Dst.Pos).magnitude < 1.9f) Hurt(p.Src, o, p.Amount * m.Splash, false, false, false);
            if (p.Dst.Mods.Thorns > 0 && p.Src.Alive) Hurt(p.Dst, p.Src, p.Amount * p.Dst.Mods.Thorns, false, false, false);
        }

        static void AddPoison(Unit src, Unit dst, float total, float duration)
        {
            float left = dst.PoisonT > 0 ? dst.PoisonDps * dst.PoisonT : 0;
            dst.PoisonT = duration; dst.PoisonDps = (left + total) / duration; dst.Poisoner = src;
        }

        static void Mark(Unit src, Unit dst) { if (src.MarkFor != null && dst.Alive) { dst.MarkedBy = src.MarkFor; dst.MarkT = MarkTime; } }

        void Hurt(Unit src, Unit dst, float amount, bool crit, bool ability, bool attack)
        {
            if (!dst.Alive) return;
            if (dst.MarkT > 0 && dst.MarkedBy == src) amount *= 1 + MarkBonus;
            amount *= 1 - Mathf.Min(dst.Mods.Reduct, .7f);
            // Long stalemates are broken by ever-growing damage.
            if (Time > SuddenDeathAt) amount *= 1 + (Time - SuddenDeathAt) * .25f;
            float absorbed = Mathf.Min(dst.Shield, amount);
            dst.Shield -= absorbed; dst.Hp -= amount - absorbed;
            GainEnergy(dst, dst, 45 * amount / dst.MaxHp * (1 + dst.Mods.EnergyGain));
            src.DamageDone += amount; dst.DamageTaken += amount;
            Emit(Ev.Damage, src, dst, amount, crit, ability);
            if (src.Alive && src.Mods.Lifesteal > 0 && (attack || ability)) Mend(src, src, amount * src.Mods.Lifesteal, false);
            if (dst.Hp > 0) return;
            if (dst.Mods.Revive > 0 && !dst.Revived)
            {
                dst.Revived = true; dst.Hp = dst.MaxHp * dst.Mods.Revive; dst.PoisonT = 0; Emit(Ev.Revive, dst, dst);
            }
            else { dst.Hp = 0; dst.Shield = 0; Emit(Ev.Death, src, dst); }
        }

        static void GainEnergy(Unit src, Unit dst, float amount) { dst.Energy += amount; src.EnergyGained += amount; }

        void Mend(Unit src, Unit dst, float amount, bool show = true)
        {
            if (!dst.Alive) return;
            float healed = Mathf.Min(amount, dst.MaxHp - dst.Hp);
            dst.Hp += healed; src.HealingDone += healed;
            if (show) Emit(Ev.Heal, src, dst, amount);
        }

        void Cast(Unit u)
        {
            u.Energy = 0; u.CastLock = .35f;
            Emit(Ev.Cast, u, u.Target);
            float power = 1 + u.Mods.Power;
            foreach (var e in u.Def.Effects)
            {
                if (u.Target == null || !u.Target.Alive) u.Target = Nearest(u) ?? u.Target;
                if (e.Who == Who.TargetArea || e.Who == Who.SelfArea)
                    Events.Add(new BattleEvent { Type = Ev.Area, Src = u, Pos = e.Who == Who.SelfArea ? u.Pos : u.Target.Pos, Value = e.Radius });
                var targets = Affected(u, e).ToList();
                bool care = e.Fx == Fx.Heal || e.Fx == Fx.HealHp || e.Fx == Fx.Shield;
                if (care && e.Who != Who.Self && u.WardOf != null && u.WardOf.Alive && !targets.Contains(u.WardOf)) targets.Add(u.WardOf);
                foreach (var t in targets) Apply(u, t, e, power);
            }
        }

        IEnumerable<Unit> Affected(Unit u, Effect e)
        {
            switch (e.Who)
            {
                case Who.Self: return new[] { u };
                case Who.Target: return new[] { u.Target };
                case Who.TargetArea: { var c = u.Target.Pos; return Foes(u).Where(o => (o.Pos - c).magnitude <= e.Radius + o.Radius); }
                case Who.SelfArea: return Foes(u).Where(o => (o.Pos - u.Pos).magnitude <= e.Radius + o.Radius);
                case Who.Farthest: return Foes(u).OrderByDescending(o => (o.Pos - u.Pos).sqrMagnitude).Take(1);
                case Who.RandomEnemies: return Foes(u).OrderBy(_ => rng.Next()).Take(3);
                case Who.AllEnemies: return Foes(u);
                case Who.LowestAlly: return Friends(u).OrderBy(o => o.Hp / o.MaxHp).Take(1);
                case Who.NearAllies: return Friends(u).Where(o => (o.Pos - u.Pos).magnitude <= e.Radius);
                default: return Friends(u);
            }
        }

        void Apply(Unit u, Unit t, Effect e, float power)
        {
            switch (e.Fx)
            {
                case Fx.Damage: Hurt(u, t, e.Power * CurrentAtk(u) * power, false, true, false); Mark(u, t); break;
                case Fx.Heal: Mend(u, t, e.Power * CurrentAtk(u) * power); break;
                case Fx.HealHp: Mend(u, t, e.Power * u.MaxHp * power); break;
                case Fx.Shield:
                    float s = e.Power * u.MaxHp * power, before = t.Shield; t.Shield = Mathf.Min(t.Shield + s, t.MaxHp); u.ShieldDone += t.Shield - before;
                    Emit(Ev.Shield, u, t, s); break;
                case Fx.Stun:
                    // Bosses shrug off half of every stun.
                    t.StunT = Mathf.Max(t.StunT, e.Duration * (t.Spec.Boss ? .5f : 1)); Emit(Ev.Stun, u, t, e.Duration); break;
                case Fx.Slow: t.SlowAmt = t.SlowT > 0 ? Mathf.Max(t.SlowAmt, e.Power) : e.Power; t.SlowT = e.Duration; break;
                case Fx.Haste: t.HasteAmt = e.Power * power; t.HasteT = e.Duration; Emit(Ev.Buff, u, t); break;
                case Fx.Might: t.MightAmt = e.Power * power; t.MightT = e.Duration; Emit(Ev.Buff, u, t); break;
                case Fx.Poison: AddPoison(u, t, e.Power * CurrentAtk(u) * power, e.Duration); break;
                case Fx.Energy: if (t != u) GainEnergy(u, t, e.Power * power); break;
                case Fx.Taunt: t.Taunter = u; t.TauntT = e.Duration; break;
                case Fx.Leap:
                    u.Target = t;
                    u.Pos = Clamp(t.Pos + (t.Pos - u.Pos).normalized * (t.Radius + u.Radius)); Emit(Ev.Leap, u, t); break;
            }
        }

        static Vector2 Clamp(Vector2 p) => new Vector2(Mathf.Clamp(p.x, -HalfWidth, HalfWidth), Mathf.Clamp(p.y, -HalfDepth, HalfDepth));

        void Separate()
        {
            for (int i = 0; i < Units.Count; i++)
                for (int j = i + 1; j < Units.Count; j++)
                {
                    Unit a = Units[i], b = Units[j];
                    if (!a.Alive || !b.Alive) continue;
                    var d = b.Pos - a.Pos; float dist = d.magnitude, min = a.Radius + b.Radius;
                    if (dist >= min) continue;
                    var n = dist > .001f ? d / dist : new Vector2(1, 0);
                    // Slide sideways a little so that units flow around each other.
                    var push = (n + new Vector2(-n.y, n.x) * .35f) * ((min - dist) * .25f);
                    a.Pos -= push; b.Pos += push;
                }
            foreach (var u in Units) u.Pos = Clamp(u.Pos);
        }

        void Emit(Ev type, Unit src, Unit dst, float value = 0, bool crit = false, bool ability = false) =>
            Events.Add(new BattleEvent { Type = type, Src = src, Dst = dst, Value = value, Crit = crit, Ability = ability, Pos = dst?.Pos ?? default });
    }
}
