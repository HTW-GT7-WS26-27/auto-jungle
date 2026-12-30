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
        /// <summary>The owned animal this came from; null for enemies and summons.</summary>
        public OwnedAnimal Owner;
    }

    public class Unit
    {
        public UnitSpec Spec; public int Side; public Vector2 Pos; public Mods Mods;
        public float MaxHp, Hp, Atk, Shield, Energy;
        public Unit Target;
        public float AttackTimer, CastLock;
        public readonly Status[] S = new Status[Statuses.Count];
        /// <summary>Bonds. A Ranger with a Mark bond marks what it hits for <see cref="MarkFor"/>; a Mystic with a Ward bond also heals and shields <see cref="WardOf"/>.</summary>
        public Unit MarkFor, WardOf, MarkedBy; public float MarkT;
        public bool Moving, Revived;
        public Ability Ab;
        /// <summary>Summons: who made it. Its damage and healing count for the maker.</summary>
        public Unit Maker;
        /// <summary>Lasting bonuses gained during the fight.</summary>
        public float GrowAtk, GrowHaste, GrowPower;
        /// <summary>Who last hit this unit, for the Dog.</summary>
        public Unit LastHitBy;
        /// <summary>Shield given since it last broke, for the Crystal Golem.</summary>
        public float ShieldPool;
        /// <summary>Fractions of keyword items carried over between attacks.</summary>
        public float PoisonAcc, SoakAcc;
        public bool FreezeFirstUsed;
        /// <summary>Time since damage over time last ticked.</summary>
        public float PoisonClock, BurnClock;
        /// <summary>Battle totals. Damage taken counts what shields absorbed too, so it matches the attacker's damage done.
        /// Shield counts only what fit under the cap; energy counts what this unit gained for itself
        /// (attacking, being hit) plus what its ability gave allies.</summary>
        public float DamageDone, DamageTaken, HealingDone, ShieldDone, EnergyGained;
        public bool Alive => Hp > 0;
        public AnimalDef Def => Spec.Def;
        public bool Summon => Def.Summon;
        public float Radius => Spec.Boss ? 1f : Def.Id == "dam" ? .7f : Def.Id == "egg" ? .35f : Def.Id == "chickling" ? .4f : 0.56f;
        /// <summary>Energy needed to use the ability, after Focus. Zero for animals without one.</summary>
        public float CastCost => Ab == null || Ab.Passive ? 0 : Def.EnergyCost * (1 - Mathf.Min(Mods.Thrift, .5f));
        public bool Has(St s) => S[(int)s].T > 0;
        public ref Status Get(St s) => ref S[(int)s];
        public bool Disabled => Has(St.Stun) || Has(St.Frozen) || Has(St.Sleep);
        public int Debuffs => Statuses.Debuffs.Count(Has);
        public bool Star3 => Spec.Star >= 3;
        /// <summary>The unit that gets credit: the maker of a summon, otherwise itself.</summary>
        public Unit Credit => Maker ?? this;
    }

    public enum Ev { Attack, Damage, Heal, Shield, Dodge, Cast, Stun, Buff, Death, Revive, Leap, Area, Summon, Status, Vanish, Text }

    public struct BattleEvent
    {
        public Ev Type; public Unit Src, Dst; public float Value; public bool Crit, Ability; public Vector2 Pos;
        /// <summary>For <see cref="Ev.Status"/>: which status was applied.</summary>
        public St Status;
        /// <summary>For <see cref="Ev.Text"/>: the words and their colour.</summary>
        public string Text, Hex;
    }

    /// <summary>A patch of ground with an effect, made by an ability.</summary>
    public class Zone
    {
        public string Kind; public Unit Src; public int Side; public Vector2 Pos; public float Radius, T, Grow, Every, Clock;
        /// <summary>Follows this unit while it lives.</summary>
        public Unit Follow;
        public Action<Zone> Each, End;
        public bool Has(Unit u) => (u.Pos - Pos).magnitude <= Radius + u.Radius * .5f;
    }

    /// <summary>Deterministic battle with no Unity scene dependency, so it can be run headless for balancing.
    /// Call <see cref="Tick"/> at <see cref="Dt"/> and read <see cref="Events"/> to draw it.
    /// The rules every ability shares live here; what each animal does is in <see cref="Abilities"/>.</summary>
    public class BattleSim
    {
        public const float Dt = 1f / 30f, CellSize = 1.5f, ProjectileSpeed = 13f, SuddenDeathAt = 35f, MarkBonus = .15f, MarkTime = 3f;
        public const int Cols = 6, Rows = 3, Cells = Cols * Rows, MaxSummons = 6, MaxPoison = 15;
        /// <summary>How close counts as next to each other during a fight.</summary>
        public const float NearBy = 1.95f;
        const float HalfWidth = 4.7f, HalfDepth = 4.7f;

        public readonly List<Unit> Units = new List<Unit>();
        public readonly List<BattleEvent> Events = new List<BattleEvent>();
        public readonly List<Zone> Zones = new List<Zone>();
        public float Time { get; private set; }
        /// <summary>-1 while running, otherwise the winning side.</summary>
        public int Winner { get; private set; } = -1;
        /// <summary>Gold the player kept, for the Dragon.</summary>
        public readonly int Gold;

        struct Pending { public float At; public Unit Src, Dst; public float Amount; public bool Crit; }
        readonly List<Pending> pending = new List<Pending>();
        readonly List<(float At, Action Do)> later = new List<(float, Action)>();
        readonly List<Unit> born = new List<Unit>();
        /// <summary>Revivals scheduled for each side. A side with one coming has not lost yet.</summary>
        readonly int[] waking = new int[2];
        readonly bool[,] perks = new bool[2, GameData.CollectionCount];
        readonly System.Random rng;

        /// <summary>Cells count from the front row outwards: row 0 faces the enemy.</summary>
        public static Vector2 CellPos(int cell, int side)
        {
            float x = (cell % Cols - (Cols - 1) * .5f) * CellSize, z = (cell / Cols + .5f) * CellSize;
            return new Vector2(x, side == 0 ? -z : z);
        }

        /// <summary>Towards the enemy for a side.</summary>
        public static Vector2 Forward(int side) => new Vector2(0, side == 0 ? 1 : -1);

        public BattleSim(List<UnitSpec> player, List<UnitSpec> enemy, Mods playerTeam, int seed, int gold = 0)
        {
            rng = new System.Random(seed); Gold = gold;
            AddTeam(player, 0, playerTeam); AddTeam(enemy, 1, null);
            foreach (var u in Units.ToList()) u.Ab?.Start();
            if (born.Count > 0) { Units.AddRange(born); born.Clear(); }
        }

        // ---------------- team building ----------------

        /// <summary>How many animals of each collection one side has on the board. Mythic animals belong to none;
        /// a Jackalope counts for every collection already on the side.</summary>
        public static int[] CountCollections(IEnumerable<AnimalDef> defs)
        {
            var counts = new int[GameData.CollectionCount]; var list = defs.ToList();
            foreach (var d in list) if (GameData.Collection(d.Tribe) != null) counts[(int)d.Tribe]++;
            if (list.Any(d => d.Id == "jackalope")) for (int c = 0; c < counts.Length; c++) if (counts[c] > 0) counts[c]++;
            return counts;
        }

        public static bool Adjacent(int a, int b) =>
            a >= 0 && b >= 0 && a < Cells && b < Cells && (a / Cols == b / Cols && Math.Abs(a - b) == 1 || a % Cols == b % Cols && Math.Abs(a / Cols - b / Cols) == 1);

        /// <summary>Item bonuses a Donkey next to this animal passes on to it.</summary>
        public static Mods Shared(UnitSpec s, IEnumerable<UnitSpec> side)
        {
            var m = new Mods();
            foreach (var d in side)
                if (d != s && d.Def.Id == "donkey" && Adjacent(d.Cell, s.Cell))
                    foreach (var i in d.Items) m.Add(i.Mods, d.Star >= 3 ? 1 : .5f);
            return m;
        }

        /// <summary>Final bonuses for one fighter: its own extras and items, the team's relics, collection perks, its bonds and items shared by a Donkey.</summary>
        public static Mods TotalMods(UnitSpec s, int[] collections, Mods team, IEnumerable<Bond> bonds, Mods shared = null)
        {
            var m = new Mods().Add(s.Extra);
            if (team != null) m.Add(team);
            foreach (var i in s.Items) m.Add(i.Mods);
            for (int c = 0; c < collections.Length; c++) if (collections[c] >= GameData.PerkNeeds) m.Add(GameData.Collections[c].Perk);
            foreach (var b in bonds) m.Add(b.For(s.Cell));
            if (shared != null) m.Add(shared);
            return m;
        }

        public static List<Bond> BondsOf(IEnumerable<UnitSpec> specs) => GameData.FindBonds(specs.Select(s => (s.Cell, s.Def.Role, s.Def.Id == "platypus" ? s.Star : 0)));

        public static float StatScale(UnitSpec s) => GameData.StarScale[s.Star - 1] * (1 + GameData.TrainBonus * s.Train);
        public static float MaxHpOf(UnitSpec s, Mods m) => s.Def.Hp * StatScale(s) * (1 + m.Hp);
        public static float AtkOf(UnitSpec s, Mods m) => s.Def.Atk * StatScale(s) * (1 + m.Atk);

        void AddTeam(List<UnitSpec> specs, int side, Mods team)
        {
            var counts = CountCollections(specs.Select(s => s.Def));
            for (int c = 0; c < counts.Length; c++) perks[side, c] = counts[c] >= GameData.PerkNeeds;
            var bonds = BondsOf(specs); var byCell = new Dictionary<int, Unit>();
            foreach (var s in specs)
            {
                var m = TotalMods(s, counts, team, bonds.Where(b => b.Has(s.Cell)), Shared(s, specs));
                var u = new Unit { Spec = s, Side = side, Pos = CellPos(s.Cell, side), Mods = m, MaxHp = MaxHpOf(s, m), Atk = AtkOf(s, m), Energy = m.Energy };
                u.Hp = u.MaxHp; u.AttackTimer = .3f + .3f * (float)rng.NextDouble();
                u.Ab = Abilities.Make(s.Def.Id); u.Ab?.Bind(this, u);
                Units.Add(u); byCell[s.Cell] = u;
            }
            foreach (var b in bonds)
            {
                Unit x = byCell[b.CellA], y = byCell[b.CellB]; // x plays role A
                if (b.Def.Mark) y.MarkFor = x;  // the Ranger marks for the Striker
                if (b.Def.Ward) y.WardOf = x;   // the Mystic also looks after the Guardian
            }
        }

        public bool Perk(int side, Tribe t) => (int)t < GameData.CollectionCount && perks[side, (int)t];

        // ---------------- the loop ----------------

        public void Tick()
        {
            if (Winner >= 0) return;
            Time += Dt;
            for (int i = pending.Count - 1; i >= 0; i--)
            {
                if (pending[i].At > Time) continue;
                var p = pending[i]; pending.RemoveAt(i); LandAttack(p);
            }
            for (int i = 0; i < later.Count; i++)
            {
                if (later[i].At > Time) continue;
                var a = later[i].Do; later.RemoveAt(i--); a();
            }
            foreach (var u in Units) if (u.Alive) Step(u);
            TickZones();
            if (born.Count > 0) { Units.AddRange(born); born.Clear(); }
            Separate();
            bool a0 = Standing(0), b1 = Standing(1);
            if (!a0 || !b1) Winner = a0 ? 0 : 1;
        }

        bool Standing(int side) => waking[side] > 0 || Units.Any(u => u.Side == side && u.Alive) || born.Any(u => u.Side == side && u.Alive);

        /// <summary>Runs an action after a delay, in the order it was asked for.</summary>
        public void Later(float delay, Action a) => later.Add((Time + delay, a));

        void Step(Unit u)
        {
            u.CastLock -= Dt; u.MarkT -= Dt;
            TickStatuses(u); if (!u.Alive) return;
            u.Ab?.Tick(); if (!u.Alive) return;
            u.Moving = false;
            if (u.Disabled || u.CastLock > 0 || u.Def.Fixed) return;

            bool confused = u.Has(St.Confused);
            ref var taunt = ref u.Get(St.Taunt);
            if (confused) u.Target = NearestAlly(u) ?? Nearest(u);
            else if (taunt.On && taunt.Src != null && taunt.Src.Alive && !taunt.Src.Has(St.Hidden)) u.Target = taunt.Src;
            else if (u.Target == null || !CanTarget(u, u.Target) || (u.Def.Melee && !InRange(u, u.Target))) u.Target = Nearest(u);
            if (u.Target == null) return;

            float slow = SpeedFactor(u);
            u.AttackTimer -= Dt * slow * (1 + u.Mods.Haste + u.GrowHaste + (u.Has(St.Haste) ? u.Get(St.Haste).Amt : 0));
            if (!InRange(u, u.Target))
            {
                if (u.Has(St.Rooted)) return;
                u.Moving = true;
                u.Pos += (u.Target.Pos - u.Pos).normalized * (u.Def.Speed * slow * Dt);
                return;
            }
            if (!confused && u.CastCost > 0 && u.Energy >= u.CastCost) { Cast(u); return; }
            if (u.AttackTimer > 0) return;

            u.AttackTimer = u.Def.Interval;
            GainEnergy(u, u, 12 * (1 + u.Mods.EnergyGain));
            bool crit = rng.NextDouble() < .05 + u.Mods.Crit;
            float delay = u.Def.Melee ? .12f : (u.Target.Pos - u.Pos).magnitude / ProjectileSpeed;
            pending.Add(new Pending { At = Time + delay, Src = u, Dst = u.Target, Amount = CurrentAtk(u) * (crit ? 1.8f : 1), Crit = crit });
            Emit(Ev.Attack, u, u.Target, delay);
            // Attacking gives a hidden animal away.
            if (u.Has(St.Hidden)) Cure(u, St.Hidden);
        }

        static float SpeedFactor(Unit u) => (u.Has(St.Slow) ? 1 - u.Get(St.Slow).Amt : 1) * (u.Has(St.Soaked) ? .8f : 1);

        void TickStatuses(Unit u)
        {
            for (int i = 0; i < Statuses.Count; i++)
            {
                ref var s = ref u.S[i];
                if (s.T <= 0) continue;
                s.T -= Dt;
                if (s.T > 0) continue;
                // Just ran out.
                var st = (St)i;
                if (st == St.Poison) { s.Stacks = 0; s.Amt = 0; }
                if (st == St.Frozen && s.Stacks > 0) Soak(s.Src, u, 4f);
                u.Ab?.Expired(st);
            }
            if (u.Has(St.Poison) && (u.PoisonClock += Dt) >= .5f) { u.PoisonClock -= .5f; Hurt(u.Get(St.Poison).Src, u, u.Get(St.Poison).Amt * .5f, false, false, false, true); }
            if (u.Alive && u.Has(St.Burn) && (u.BurnClock += Dt) >= .5f) { u.BurnClock -= .5f; Hurt(u.Get(St.Burn).Src, u, u.Get(St.Burn).Amt * .5f, false, false, false, true); }
        }

        public float CurrentAtk(Unit u) =>
            u.Atk * (1 + (u.Has(St.Might) ? u.Get(St.Might).Amt : 0) + u.GrowAtk) * (u.Has(St.Weak) ? 1 - u.Get(St.Weak).Amt : 1);
        /// <summary>The multiplier on everything an ability does.</summary>
        public float PowerOf(Unit u) => 1 + u.Mods.Power + u.GrowPower;
        static bool InRange(Unit a, Unit b) => (a.Pos - b.Pos).magnitude <= a.Def.Range + a.Radius + b.Radius - 1f + .05f;

        // ---------------- who is where ----------------

        /// <summary>Enemies that can be hit at all: alive and not Hidden.</summary>
        public IEnumerable<Unit> Foes(Unit u) => Units.Where(o => o.Side != u.Side && o.Alive && !o.Has(St.Hidden));
        /// <summary>Living allies, including <paramref name="u"/>.</summary>
        public IEnumerable<Unit> Friends(Unit u) => Units.Where(o => o.Side == u.Side && o.Alive);
        /// <summary>Living allies near <paramref name="u"/>, not including it.</summary>
        public IEnumerable<Unit> Neighbours(Unit u, float reach = NearBy) => Friends(u).Where(o => o != u && (o.Pos - u.Pos).magnitude <= reach + o.Radius);
        public IEnumerable<Unit> FoesNear(Unit u, Vector2 at, float r) => Foes(u).Where(o => (o.Pos - at).magnitude <= r + o.Radius);
        /// <summary>Enemies that attacks and single-target abilities can pick.</summary>
        public IEnumerable<Unit> Targets(Unit u) => Foes(u).Where(o => !Sheltered(o));
        public bool CanTarget(Unit by, Unit o) => o != null && o.Alive && !o.Has(St.Hidden) && (o.Side == by.Side ? by.Has(St.Confused) && o != by : !Sheltered(o));

        /// <summary>A Clownfish next to a living Guardian of its team can't be picked out.</summary>
        static bool Sheltered(Unit o) => o.Ab is Abilities.Clownfish c && c.Guard != null && c.Guard.Alive;

        public Unit Nearest(Unit u) => Closest(Targets(u), u.Pos) ?? Closest(Foes(u), u.Pos);
        Unit NearestAlly(Unit u) => Closest(Friends(u).Where(o => o != u && !o.Has(St.Hidden)), u.Pos);
        public static Unit Closest(IEnumerable<Unit> list, Vector2 at)
        {
            Unit best = null; float bd = float.MaxValue;
            foreach (var o in list) { float d = (o.Pos - at).sqrMagnitude; if (d < bd) { bd = d; best = o; } }
            return best;
        }
        /// <summary>A random pick, from the battle's own generator so that the fight stays repeatable.</summary>
        public T Pick<T>(IList<T> list) => list.Count == 0 ? default : list[rng.Next(list.Count)];
        public List<T> Shuffle<T>(IEnumerable<T> list) => list.OrderBy(_ => rng.Next()).ToList();
        public bool Chance(float p) => rng.NextDouble() < p;

        // ---------------- attacks ----------------

        void LandAttack(Pending p)
        {
            var dst = p.Dst; var src = p.Src;
            if (!dst.Alive || dst.Has(St.Hidden)) return;
            if (rng.NextDouble() < Mathf.Min(dst.Mods.Dodge, .6f)) { Emit(Ev.Dodge, src, dst); return; }
            if (Zones.Any(z => z.Kind == "stink" && z.Side != src.Side && z.Has(src)) && Chance(.25f)) { Emit(Ev.Dodge, src, dst); return; }
            var m = src.Mods; float amount = p.Amount; bool crit = p.Crit;
            if (m.LullCrit > 0 && !crit && dst.Disabled && !dst.Has(St.Sleep)) { amount *= 1.8f; crit = true; }
            if (m.VsPoisoned > 0 && dst.Has(St.Poison)) amount *= 1 + m.VsPoisoned;
            bool prey = dst.Has(St.Prey);
            float dealt = Hurt(src, dst, amount, crit, false, true); Mark(src, dst);
            if (src.Alive && prey && m.PreyLeech > 0) Heal(src, src, dealt * m.PreyLeech, false);

            // Keyword items: fractions carry over, so half a Poison per hit adds a stack every other hit.
            if (m.PoisonHit > 0 && dst.Alive) { src.PoisonAcc += m.PoisonHit; int n = (int)src.PoisonAcc; if (n > 0) { src.PoisonAcc -= n; Poison(src, dst, n); } }
            if (m.SoakHit > 0 && dst.Alive) { src.SoakAcc += m.SoakHit; if (src.SoakAcc >= .999f) { src.SoakAcc -= 1; Soak(src, dst, 4f); } }
            if (m.FreezeLong > 0 && !src.FreezeFirstUsed && dst.Alive && dst.Has(St.Soaked)) { src.FreezeFirstUsed = true; Freeze(src, dst, 1.2f); }
            ref var pollen = ref src.Get(St.Pollen);
            if (pollen.On && pollen.Stacks > 0 && dst.Alive)
            {
                Poison(pollen.Src ?? src, dst, 1);
                if (pollen.Amt > 0) Slow(dst, .25f, 2f);
                if (--pollen.Stacks <= 0) pollen.T = 0;
            }
            if (m.Splash > 0)
                foreach (var o in Foes(src).ToList())
                    if (o != dst && (o.Pos - dst.Pos).magnitude < 1.9f)
                    {
                        Hurt(src, o, p.Amount * m.Splash, false, false, false);
                        if (m.SplashCopy > 0 && o.Alive) foreach (var st in Statuses.Debuffs) if (dst.Has(st) && st != St.Prey && st != St.Taunt) Inflict(st, src, o, .6f);
                    }
            if (src.Alive && dst.Mods.Thorns > 0) Hurt(dst, src, p.Amount * dst.Mods.Thorns, false, false, false);
            if (src.Alive && src.Def.Melee && dst.Mods.ThornPoison > 0) Poison(dst, src, Mathf.Max(1, (int)dst.Mods.ThornPoison));
            if (src.Side == dst.Side && src.Has(St.Confused)) src.Get(St.Confused).Src?.Ab?.ConfusedHit(src, dst);
            if (src.Alive) src.Ab?.Landed(dst, dealt);
            if (dst.Alive) dst.Ab?.Struck(src, dealt);
        }

        void Mark(Unit src, Unit dst) { if (src.MarkFor != null && dst.Alive) { dst.MarkedBy = src.MarkFor; dst.MarkT = MarkTime; } }

        /// <summary>Ability damage. A Ranger's ability marks for its Striker just as its attacks do.</summary>
        public float Strike(Unit src, Unit dst, float amount, bool crit = false)
        {
            if (dst == null || !dst.Alive) return 0;
            float dealt = Hurt(src, dst, amount, crit, true); Mark(src, dst); return dealt;
        }

        /// <summary>Deals damage after every bonus and reduction, and returns what was dealt.</summary>
        public float Hurt(Unit src, Unit dst, float amount, bool crit, bool ability, bool attack = false, bool dot = false)
        {
            if (!dst.Alive || amount <= 0) return 0;
            if (dst.Has(St.Invulnerable)) { if (!dot) Text(dst, "Immune", "FFFFFF"); return 0; }
            if (src != null && dst.MarkT > 0 && dst.MarkedBy == src) amount *= 1 + MarkBonus;
            if (dst.Has(St.Prey) && src != null && src.Side != dst.Side) amount *= 1.1f + (Perk(src.Side, Tribe.Wilds) ? .15f : 0);
            if (dst.Has(St.Duel)) amount *= 1 - dst.Get(St.Duel).Amt;
            if (dst.Has(St.Frozen)) amount *= 1 + dst.Get(St.Frozen).Amt;
            amount *= 1 - Mathf.Min(dst.Mods.Reduct, .7f);
            // Long stalemates are broken by ever-growing damage.
            if (Time > SuddenDeathAt) amount *= 1 + (Time - SuddenDeathAt) * .25f;
            // The hit that wakes a sleeper crits.
            if (!dot && dst.Has(St.Sleep)) { amount *= dst.Get(St.Sleep).Amt; crit = true; Cure(dst, St.Sleep); }
            // A Panda next to the target takes part of the blow.
            if (!dot && src != null)
                foreach (var g in Friends(dst).ToList())
                {
                    if (g == dst || g.Ab == null) continue;
                    float take = g.Ab.Redirect(dst, amount);
                    if (take > 0) { amount -= take; Apply(src, g, take, false, ability, false); }
                }
            return Apply(src, dst, amount, crit, ability, dot);
        }

        float Apply(Unit src, Unit dst, float amount, bool crit, bool ability, bool dot)
        {
            if (!dst.Alive) return 0;
            float shieldBefore = dst.Shield, absorbed = Mathf.Min(dst.Shield, amount);
            dst.Shield -= absorbed; dst.Hp -= amount - absorbed;
            GainEnergy(dst, dst, 45 * amount / dst.MaxHp * (1 + dst.Mods.EnergyGain));
            if (src != null) src.Credit.DamageDone += amount;
            dst.DamageTaken += amount;
            if (src != null && src.Side != dst.Side && !dot) dst.LastHitBy = src;
            Emit(Ev.Damage, src, dst, amount, crit, ability);
            if (shieldBefore > 0 && dst.Shield <= .01f) { dst.Shield = 0; ShieldBroke(dst); }
            if (src != null && src.Alive && src.Mods.Lifesteal > 0 && !dot)
            {
                float zone = Zones.Any(z => z.Side == src.Side && z.Has(src)) ? 1 + src.Mods.ZoneLeech : 1;
                Heal(src, src, amount * src.Mods.Lifesteal * zone, false);
            }
            if (dst.Alive && dst.Hp > 0) dst.Ab?.Hurt(src, amount, dot);
            if (dst.Hp <= 0 && dst.Alive == false && !dead.Contains(dst)) Kill(dst, src);
            return amount;
        }

        // Guards against a unit dying twice while its death is being handled.
        readonly HashSet<Unit> dead = new HashSet<Unit>();

        void ShieldBroke(Unit u)
        {
            float pool = u.ShieldPool; u.ShieldPool = 0;
            foreach (var g in Friends(u).ToList()) g.Ab?.ShieldBroke(u, pool);
        }

        void Kill(Unit dst, Unit src)
        {
            dead.Add(dst);
            bool prey = dst.Has(St.Prey); var burn = dst.Get(St.Burn);
            dst.Hp = 0; dst.Shield = 0;
            for (int i = 0; i < Statuses.Count; i++) dst.S[i] = default;
            Emit(Ev.Death, src, dst);

            if (burn.On && burn.Src != null)
                foreach (var o in Friends(dst).Where(o => (o.Pos - dst.Pos).magnitude <= 2.2f).ToList()) Burn(burn.Src, o, burn.Amt, 4f);

            if (dst.Mods.Phoenix > 0 && !dst.Revived && !dst.Summon)
            {
                dst.Revived = true; var egg = MakeSummon(dst, GameData.Egg, dst.Pos, .3f, 0, false);
                if (egg != null) { Text(dst, "Phoenix Egg", "FF9D5C"); ReviveLater(dst, 3f, dst.Mods.Phoenix, () => Vanish(egg), () => egg.Alive); }
            }
            dst.Ab?.Died(src);
            foreach (var o in Units.ToList())
            {
                if (!o.Alive || o == dst) continue;
                o.Ab?.Death(dst, src);
                if (o.Side == dst.Side && !dst.Summon && o.Mods.DeathFury > 0) { GainEnergy(o, o, o.Mods.DeathFury); o.GrowAtk += o.Mods.DeathFury / 200f; }
            }
            if (src != null && src.Alive && src.Side != dst.Side)
            {
                src.Ab?.Kill(dst);
                if (prey && src.Mods.PreyLeech > 0) GainEnergy(src, src, 25);
            }
            if (prey) foreach (var o in Units.ToList()) if (o.Alive && o.Side != dst.Side) o.Ab?.PreyFell(dst, src);
            if (!Standing(dst.Side))
                foreach (var o in Units.ToList()) if (o.Side == dst.Side && o.Ab != null && o.Ab.Wiped()) break;
            dead.Remove(dst);
        }

        /// <summary>Takes a unit off the field quietly, as when an egg hatches.</summary>
        public void Vanish(Unit u)
        {
            if (!u.Alive) return;
            u.Hp = 0; u.Shield = 0; for (int i = 0; i < Statuses.Count; i++) u.S[i] = default;
            Emit(Ev.Vanish, u, u);
        }

        /// <summary>Brings a fallen unit back where it fell.</summary>
        public void Revive(Unit u, float health)
        {
            if (u.Alive) return;
            u.Hp = Mathf.Max(1, u.MaxHp * health); u.Shield = 0; u.CastLock = .4f; u.AttackTimer = .5f; u.Target = null;
            for (int i = 0; i < Statuses.Count; i++) u.S[i] = default;
            Emit(Ev.Revive, u, u);
        }

        /// <summary>Revives after a delay, if <paramref name="still"/> holds then. The side does not lose while the revival is coming.</summary>
        public void ReviveLater(Unit u, float delay, float health, Action after = null, Func<bool> still = null)
        {
            waking[u.Side]++;
            Later(delay, () =>
            {
                waking[u.Side]--;
                if (Winner >= 0 || u.Alive || still != null && !still()) return;
                after?.Invoke(); Revive(u, health);
            });
        }

        public void GainEnergy(Unit src, Unit dst, float amount) { if (!dst.Alive) return; dst.Energy += amount; src.Credit.EnergyGained += amount; }

        public void Heal(Unit src, Unit dst, float amount, bool show = true)
        {
            if (!dst.Alive || amount <= 0) return;
            float healed = Mathf.Min(amount, dst.MaxHp - dst.Hp);
            dst.Hp += healed; src.Credit.HealingDone += healed;
            if (show) Emit(Ev.Heal, src, dst, amount);
        }

        /// <summary>Heals and returns what did not fit.</summary>
        public float HealOver(Unit src, Unit dst, float amount)
        {
            if (!dst.Alive) return 0;
            float room = dst.MaxHp - dst.Hp; Heal(src, dst, amount);
            return Mathf.Max(0, amount - room);
        }

        public void GiveShield(Unit src, Unit dst, float amount)
        {
            if (!dst.Alive || amount <= 0) return;
            float before = dst.Shield; dst.Shield = Mathf.Min(dst.Shield + amount, dst.MaxHp);
            dst.ShieldPool += dst.Shield - before; src.Credit.ShieldDone += dst.Shield - before;
            Emit(Ev.Shield, src, dst, amount);
        }

        // ---------------- abilities ----------------

        void Cast(Unit u)
        {
            u.Energy = 0; u.CastLock = .35f;
            if (u.Has(St.Hidden)) Cure(u, St.Hidden);
            Emit(Ev.Cast, u, u.Target);
            u.Ab.Cast(PowerOf(u));
            foreach (var o in Units.ToList()) if (o.Alive && o.Side != u.Side) o.Ab?.EnemyCast(u);
        }

        /// <summary>Shows an area effect.</summary>
        public void Area(Unit src, Vector2 at, float radius) => Events.Add(new BattleEvent { Type = Ev.Area, Src = src, Pos = at, Value = radius });

        // ---------------- statuses ----------------

        static float BossCut(Unit t) => t.Spec.Boss ? .5f : 1;

        public void Stun(Unit src, Unit t, float dur)
        {
            if (!t.Alive) return;
            ref var s = ref t.Get(St.Stun); s.T = Mathf.Max(s.T, dur * BossCut(t)); s.Src = src;
            Emit(Ev.Status, src, t, dur, st: St.Stun);
        }

        /// <summary>Freezes for a time, longer on Soaked units. <paramref name="resoak"/> Soaks it again when it thaws;
        /// <paramref name="brittle"/> is extra damage it takes while Frozen.</summary>
        public void Freeze(Unit src, Unit t, float dur, bool resoak = false, float brittle = 0)
        {
            if (!t.Alive) return;
            dur *= (t.Has(St.Soaked) ? 1.5f : 1) * (1 + (src?.Mods.FreezeLong ?? 0)) * BossCut(t);
            ref var s = ref t.Get(St.Frozen); bool fresh = !s.On;
            s.T = Mathf.Max(s.T, dur); s.Src = src; s.Stacks = resoak || !fresh && s.Stacks > 0 ? 1 : 0; s.Amt = Mathf.Max(fresh ? 0 : s.Amt, brittle);
            Emit(Ev.Status, src, t, dur, st: St.Frozen);
        }

        public void Sleep(Unit src, Unit t, float dur, float wakeCrit)
        {
            if (!t.Alive) return;
            ref var s = ref t.Get(St.Sleep); s.T = Mathf.Max(s.T, dur * BossCut(t)); s.Src = src; s.Amt = wakeCrit;
            Emit(Ev.Status, src, t, dur, st: St.Sleep);
        }

        public void Soak(Unit src, Unit t, float dur)
        {
            if (!t.Alive) return;
            if (src != null && Perk(src.Side, Tribe.Water)) dur *= 2;
            ref var s = ref t.Get(St.Soaked); bool fresh = !s.On; s.T = Mathf.Max(s.T, dur); s.Src = src;
            if (fresh) Emit(Ev.Status, src, t, dur, st: St.Soaked);
        }

        /// <summary>Adds Poison stacks. Each deals 30% of the poisoner's attack per second. Woodland's perk adds a stack to every application.</summary>
        public void Poison(Unit src, Unit t, int stacks)
        {
            if (!t.Alive || stacks <= 0 || src == null) return;
            if (Perk(src.Side, Tribe.Woodland)) stacks++;
            ref var s = ref t.Get(St.Poison);
            int add = Mathf.Min(stacks, MaxPoison - s.Stacks);
            if (add > 0) { s.Stacks += add; s.Amt += add * .3f * src.Credit.Atk; }
            bool fresh = !s.On; s.T = 4f; s.Src = src;
            if (fresh) Emit(Ev.Status, src, t, 4f, st: St.Poison);
        }

        /// <summary>Damage the Poison on a unit would still deal.</summary>
        public static float PoisonLeft(Unit t) => t.Has(St.Poison) ? t.Get(St.Poison).Amt * t.Get(St.Poison).T : 0;
        public static void Cure(Unit t, St s) => t.S[(int)s] = default;

        public void Burn(Unit src, Unit t, float dps, float dur)
        {
            if (!t.Alive) return;
            ref var s = ref t.Get(St.Burn); bool fresh = !s.On; s.T = Mathf.Max(s.T, dur); s.Amt = Mathf.Max(fresh ? 0 : s.Amt, dps); s.Src = src;
            if (fresh) Emit(Ev.Status, src, t, dur, st: St.Burn);
        }

        public void Prey(Unit src, Unit t, float dur)
        {
            if (!t.Alive) return;
            ref var s = ref t.Get(St.Prey); bool fresh = !s.On; s.T = Mathf.Max(s.T, dur); s.Src = src;
            if (fresh) Emit(Ev.Status, src, t, dur, st: St.Prey);
        }

        public void Confuse(Unit src, Unit t, float dur)
        {
            if (!t.Alive) return;
            ref var s = ref t.Get(St.Confused); s.T = Mathf.Max(s.T, dur * BossCut(t)); s.Src = src; t.Target = null;
            Emit(Ev.Status, src, t, dur, st: St.Confused);
        }

        public void Root(Unit src, Unit t, float dur)
        {
            if (!t.Alive) return;
            ref var s = ref t.Get(St.Rooted); s.T = Mathf.Max(s.T, dur); s.Src = src;
            Emit(Ev.Status, src, t, dur, st: St.Rooted);
        }

        public void Slow(Unit t, float amt, float dur)
        {
            if (!t.Alive) return;
            ref var s = ref t.Get(St.Slow); s.Amt = s.On ? Mathf.Max(s.Amt, amt) : amt; s.T = Mathf.Max(s.T, dur);
        }

        public void Taunt(Unit src, Unit t, float dur)
        {
            if (!t.Alive) return;
            ref var s = ref t.Get(St.Taunt); s.T = dur; s.Src = src;
        }

        public void Weaken(Unit src, Unit t, float amt, float dur)
        {
            if (!t.Alive) return;
            ref var s = ref t.Get(St.Weak); s.Amt = Mathf.Max(s.On ? s.Amt : 0, amt); s.T = Mathf.Max(s.T, dur); s.Src = src;
        }

        public void Buff(Unit src, Unit t, St st, float amt, float dur, int stacks = 0)
        {
            if (!t.Alive) return;
            ref var s = ref t.Get(st); s.Amt = s.On ? Mathf.Max(s.Amt, amt) : amt; s.T = Mathf.Max(s.T, dur); s.Src = src; s.Stacks = Mathf.Max(s.On ? s.Stacks : 0, stacks);
            Emit(Ev.Buff, src, t);
        }

        public void Hide(Unit t, float dur)
        {
            ref var s = ref t.Get(St.Hidden); s.T = Mathf.Max(s.T, dur);
            foreach (var o in Units) if (o.Target == t && o.Side != t.Side) o.Target = null;
        }
        public static void Protect(Unit t, float dur) { ref var s = ref t.Get(St.Invulnerable); s.T = Mathf.Max(s.T, dur); }

        /// <summary>Puts a debuff of the given kind on a unit, as the Elephant and Splat Melon pass them on. <paramref name="scale"/> shortens it.</summary>
        public void Inflict(St st, Unit src, Unit t, float scale = 1)
        {
            switch (st)
            {
                case St.Poison: Poison(src, t, Mathf.Max(1, (int)(3 * scale))); break;
                case St.Burn: Burn(src, t, .35f * src.Credit.Atk, 4 * scale); break;
                case St.Soaked: Soak(src, t, 4 * scale); break;
                case St.Frozen: Freeze(src, t, 1.2f * scale); break;
                case St.Stun: Stun(src, t, 1f * scale); break;
                case St.Sleep: Sleep(src, t, 2f * scale, 1.8f); break;
                case St.Slow: Slow(t, .3f, 2.5f * scale); break;
                case St.Prey: Prey(src, t, 6 * scale); break;
                case St.Confused: Confuse(src, t, 1.5f * scale); break;
                case St.Rooted: Root(src, t, 2f * scale); break;
                case St.Taunt: Taunt(src, t, 2f * scale); break;
                case St.Weak: Weaken(src, t, .2f, 3 * scale); break;
            }
        }

        /// <summary>Removes every debuff and says which ones it removed.</summary>
        public static List<St> Cleanse(Unit t)
        {
            var gone = Statuses.Debuffs.Where(t.Has).ToList();
            foreach (var s in gone) Cure(t, s);
            return gone;
        }

        // ---------------- movement ----------------

        /// <summary>Jumps next to a unit, unless Rooted. Giraffes on the other side may intercept it.</summary>
        public bool Leap(Unit u, Unit to)
        {
            if (to == null || !to.Alive) return false;
            u.Target = to;
            if (u.Has(St.Rooted)) return false;
            var away = u.Pos - to.Pos; if (away.sqrMagnitude < .001f) away = -Forward(u.Side);
            u.Pos = Clamp(to.Pos + away.normalized * (to.Radius + u.Radius));
            Emit(Ev.Leap, u, to);
            Moved(u);
            return true;
        }

        /// <summary>Tells the other side that a unit leapt or charged.</summary>
        public void Moved(Unit u) { foreach (var o in Units.ToList()) if (o.Alive && o.Side != u.Side) o.Ab?.EnemyLeapt(u); }

        /// <summary>Pushes a unit away from another. Returns the ally of the pushed unit it crashed into, if any.</summary>
        public Unit Knock(Unit from, Unit t, float dist)
        {
            if (!t.Alive || t.Def.Fixed || t.Spec.Boss) return null;
            var dir = t.Pos - from.Pos; dir = dir.sqrMagnitude > .001f ? dir.normalized : Forward(from.Side);
            var start = t.Pos; t.Pos = Clamp(t.Pos + dir * dist);
            Emit(Ev.Leap, t, t);
            return Friends(t).Where(o => o != t && DistToSegment(o.Pos, start, t.Pos) <= o.Radius + t.Radius).OrderBy(o => (o.Pos - start).sqrMagnitude).FirstOrDefault();
        }

        /// <summary>Charges through a line of enemies, past the point it aims at. Returns who was in the way.</summary>
        public List<Unit> Charge(Unit u, Vector2 towards, float beyond)
        {
            var start = u.Pos; var dir = towards - start; dir = dir.sqrMagnitude > .001f ? dir.normalized : Forward(u.Side);
            var end = Clamp(towards + dir * beyond);
            var hit = Foes(u).Where(o => DistToSegment(o.Pos, start, end) <= o.Radius + .55f).ToList();
            if (!u.Has(St.Rooted)) { u.Pos = end; Emit(Ev.Leap, u, u); Moved(u); }
            return hit;
        }

        public static float DistToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a; float t = ab.sqrMagnitude < .0001f ? 0 : Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return (p - (a + ab * t)).magnitude;
        }

        public static Vector2 Clamp(Vector2 p) => new Vector2(Mathf.Clamp(p.x, -HalfWidth, HalfWidth), Mathf.Clamp(p.y, -HalfDepth, HalfDepth));

        // ---------------- summons and zones ----------------

        /// <summary>Makes a helper on <paramref name="maker"/>'s side with a share of its health and attack. Null when the side has too many.</summary>
        public Unit MakeSummon(Unit maker, AnimalDef def, Vector2 at, float hp, float atk, bool tell = true)
        {
            int side = maker.Side;
            if (Units.Concat(born).Count(o => o.Side == side && o.Alive && o.Summon) >= MaxSummons) return null;
            var owner = maker.Credit;
            float k = (Perk(side, Tribe.Homestead) ? 1.5f : 1) * (1 + owner.Mods.Nest);
            var m = new Mods(); if (owner.Mods.Nest > 0) foreach (var i in owner.Spec.Items) m.Add(i.Mods);
            m.Phoenix = 0; m.Nest = 0;
            var spec = new UnitSpec { Def = def, Star = owner.Spec.Star, Cell = -1 };
            var u = new Unit
            {
                Spec = spec, Side = side, Pos = Clamp(at), Mods = m, Maker = owner,
                MaxHp = Mathf.Max(1, owner.MaxHp * hp * k), Atk = owner.Atk * atk * k, AttackTimer = .6f
            };
            u.Hp = u.MaxHp;
            u.Ab = Abilities.Make(def.Id); if (u.Ab != null) { u.Ab.Bind(this, u); u.Ab.Start(); }
            born.Add(u);
            Emit(Ev.Summon, maker, u);
            if (tell) foreach (var o in Units.Concat(born).ToList()) if (o.Alive && o != u) o.Ab?.Summoned(u);
            return u;
        }

        public Zone MakeZone(Unit src, string kind, Vector2 at, float radius, float dur, float every, Action<Zone> each, Action<Zone> end = null)
        {
            var z = new Zone { Kind = kind, Src = src, Side = src.Side, Pos = at, Radius = radius, T = dur, Every = every, Each = each, End = end };
            Zones.Add(z);
            return z;
        }

        void TickZones()
        {
            for (int i = 0; i < Zones.Count; i++)
            {
                var z = Zones[i];
                if (z.Follow != null && z.Follow.Alive) z.Pos = z.Follow.Pos;
                z.Radius += z.Grow * Dt; z.T -= Dt; z.Clock += Dt;
                if (z.Clock >= z.Every) { z.Clock -= z.Every; z.Each?.Invoke(z); }
                if (z.T > 0) continue;
                z.End?.Invoke(z); Zones.RemoveAt(i--);
            }
        }

        // ---------------- crowding ----------------

        void Separate()
        {
            for (int i = 0; i < Units.Count; i++)
                for (int j = i + 1; j < Units.Count; j++)
                {
                    Unit a = Units[i], b = Units[j];
                    if (!a.Alive || !b.Alive || a.Def.Fixed && b.Def.Fixed) continue;
                    var d = b.Pos - a.Pos; float dist = d.magnitude, min = a.Radius + b.Radius;
                    if (dist >= min) continue;
                    var n = dist > .001f ? d / dist : new Vector2(1, 0);
                    // Slide sideways a little so that units flow around each other. Eggs and dams don't budge.
                    var push = (n + new Vector2(-n.y, n.x) * .35f) * ((min - dist) * .25f);
                    if (a.Def.Fixed) b.Pos += push * 2;
                    else if (b.Def.Fixed) a.Pos -= push * 2;
                    else { a.Pos -= push; b.Pos += push; }
                }
            foreach (var u in Units) u.Pos = Clamp(u.Pos);
        }

        public void Emit(Ev type, Unit src, Unit dst, float value = 0, bool crit = false, bool ability = false, St st = default) =>
            Events.Add(new BattleEvent { Type = type, Src = src, Dst = dst, Value = value, Crit = crit, Ability = ability, Status = st, Pos = dst?.Pos ?? default });

        /// <summary>Floating words over a unit.</summary>
        public void Text(Unit at, string words, string hex) => Events.Add(new BattleEvent { Type = Ev.Text, Src = at, Dst = at, Text = words, Hex = hex, Pos = at.Pos });
    }
}
