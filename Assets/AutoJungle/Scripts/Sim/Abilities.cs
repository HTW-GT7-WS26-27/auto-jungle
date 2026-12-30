using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AutoJungle
{
    /// <summary>What one animal does in a fight. Each fighter gets its own copy, bound to it by <see cref="Bind"/>;
    /// <see cref="BattleSim"/> calls the hooks as things happen. Numbers in <see cref="Text"/> must match the code below it.</summary>
    public abstract class Ability
    {
        protected BattleSim Sim; protected Unit Me;
        public void Bind(BattleSim sim, Unit me) { Sim = sim; Me = me; }

        public abstract string Name { get; }
        public abstract string Text { get; }
        /// <summary>What changes at three stars.</summary>
        public virtual string Star3 => null;
        /// <summary>No ability to use: the animal never spends energy.</summary>
        public virtual bool Passive => false;
        /// <summary>Keywords this ability creates and those it pays off, for the shop's synergy hint.</summary>
        public virtual Kw[] Feeds => None;
        public virtual Kw[] Uses => None;
        protected static readonly Kw[] None = { };

        public virtual void Start() { }
        public virtual void Cast(float power) { }
        public virtual void Tick() { }
        /// <summary>This animal's attack landed.</summary>
        public virtual void Landed(Unit target, float dealt) { }
        /// <summary>An attack landed on this animal.</summary>
        public virtual void Struck(Unit by, float dealt) { }
        public virtual void Hurt(Unit src, float amount, bool dot) { }
        public virtual void Died(Unit killer) { }
        /// <summary>Someone else fell, on either side.</summary>
        public virtual void Death(Unit dead, Unit killer) { }
        public virtual void Kill(Unit victim) { }
        /// <summary>An enemy marked as Prey fell.</summary>
        public virtual void PreyFell(Unit prey, Unit killer) { }
        /// <summary>Its whole side has fallen. True if it did something about it.</summary>
        public virtual bool Wiped() => false;
        /// <summary>How much of a blow aimed at an ally this animal takes instead.</summary>
        public virtual float Redirect(Unit ally, float amount) => 0;
        public virtual void EnemyLeapt(Unit mover) { }
        public virtual void EnemyCast(Unit caster) { }
        /// <summary>The shield of an ally (or its own) just broke. <paramref name="size"/> is how big it had been.</summary>
        public virtual void ShieldBroke(Unit owner, float size) { }
        public virtual void Summoned(Unit summon) { }
        public virtual void Expired(St s) { }
        /// <summary>An enemy this animal Confused hit one of its own allies.</summary>
        public virtual void ConfusedHit(Unit confused, Unit ally) { }

        protected float Atk => Sim.CurrentAtk(Me);
        protected bool Top => Me.Star3;
        /// <summary>The current target if it can still be hit, otherwise the nearest enemy.</summary>
        protected Unit Target => Me.Target != null && Me.Target.Side != Me.Side && Sim.CanTarget(Me, Me.Target) ? Me.Target : Sim.Nearest(Me);
        protected float Hit(Unit t, float times, float power) => Sim.Strike(Me, t, times * Atk * power);
        /// <summary>A heal or shield of a Mystic with a Ward bond also reaches its Guardian.</summary>
        protected List<Unit> Warded(IEnumerable<Unit> list)
        {
            var l = list.ToList();
            if (Me.WardOf != null && Me.WardOf.Alive && !l.Contains(Me.WardOf)) l.Add(Me.WardOf);
            return l;
        }
        protected Unit Weakest => Sim.Friends(Me).Where(o => !o.Def.Fixed).OrderBy(o => o.Hp / o.MaxHp).FirstOrDefault();
        protected Vector2 Behind(float d) => Me.Pos - BattleSim.Forward(Me.Side) * d;
        protected Vector2 Ahead(float d) => Me.Pos + BattleSim.Forward(Me.Side) * d;
    }

    /// <summary>Every animal's ability, by animal id.</summary>
    public static class Abilities
    {
        static readonly Dictionary<string, Func<Ability>> all = new Dictionary<string, Func<Ability>>
        {
            ["pig"] = () => new Pig(), ["chick"] = () => new Chick(), ["mouse"] = () => new Mouse(), ["dog"] = () => new Dog(), ["cow"] = () => new Cow(),
            ["goat"] = () => new Goat(), ["parrot"] = () => new Parrot(), ["hamster"] = () => new Hamster(), ["cat"] = () => new Cat(), ["donkey"] = () => new Donkey(),
            ["bunny"] = () => new Bunny(), ["squirrel"] = () => new Squirrel(), ["beetle"] = () => new Beetle(), ["caterpillar"] = () => new Caterpillar(), ["bee"] = () => new Bee(),
            ["skunk"] = () => new Skunk(), ["fox"] = () => new Fox(), ["raccoon"] = () => new Raccoon(), ["deer"] = () => new Deer(), ["eagle"] = () => new Eagle(),
            ["hog"] = () => new Warthog(), ["monkey"] = () => new Monkey(), ["zebra"] = () => new Zebra(), ["giraffe"] = () => new Giraffe(), ["koala"] = () => new Koala(),
            ["hyena"] = () => new Hyena(), ["panda"] = () => new Panda(), ["tiger"] = () => new Tiger(), ["lion"] = () => new Lion(), ["elephant"] = () => new Elephant(),
            ["crab"] = () => new Crab(), ["beaver"] = () => new Beaver(), ["mallard"] = () => new Mallard(), ["fish"] = () => new Clownfish(), ["axolotl"] = () => new Axolotl(),
            ["platypus"] = () => new Platypus(), ["penguin"] = () => new Penguin(), ["tapir"] = () => new Tapir(), ["polar"] = () => new PolarBear(), ["buffalo"] = () => new Buffalo(),
            ["crystal-golem"] = () => new CrystalGolem(), ["dragon"] = () => new Dragon(), ["unicorn"] = () => new Unicorn(), ["yeti"] = () => new Yeti(), ["jackalope"] = () => new Jackalope(),
            ["egg"] = () => new Egg(), ["chickling"] = () => new Chickling(), ["dam"] = () => new Dam(),
        };

        /// <summary>A fresh ability for an animal, or null if it has none (the Phoenix Egg).</summary>
        public static Ability Make(string id) => all.TryGetValue(id, out var f) ? f() : null;

        // ================= Homestead: brood and care =================

        public class Pig : Ability
        {
            float bank, power;
            public override string Name => "Pigpen";
            public override string Text => "Taunts nearby enemies for 3s and banks the damage it takes meanwhile, then heals itself and its neighbours for 60% of it.";
            public override string Star3 => "The heal also removes their debuffs.";
            public override Kw[] Feeds => new[] { Kw.Taunt };
            public override void Cast(float power)
            {
                this.power = power; bank = 0;
                foreach (var e in Sim.FoesNear(Me, Me.Pos, 4f)) Sim.Taunt(Me, e, 3f);
                Sim.Buff(Me, Me, St.Bank, 0, 3f); Sim.Area(Me, Me.Pos, 4f);
            }
            public override void Hurt(Unit src, float amount, bool dot) { if (Me.Has(St.Bank)) bank += amount; }
            public override void Expired(St s)
            {
                if (s != St.Bank || bank <= 0) return;
                foreach (var a in Sim.Neighbours(Me).Append(Me).ToList()) { Sim.Heal(Me, a, bank * .6f * power); if (Top) BattleSim.Cleanse(a); }
                bank = 0;
            }
        }

        public class Chick : Ability
        {
            public override string Name => "Lay Egg";
            public override string Text => "Lays an egg behind itself. After 4s it hatches into a Chickling with 35% of the Chick's health and 45% of its attack.";
            public override string Star3 => "Lays two eggs, and its Chicklings lay eggs too.";
            public override Kw[] Feeds => new[] { Kw.Summon, Kw.Death };
            public override void Cast(float power) => Lay(Sim, Me, Top ? 2 : 1);

            public static void Lay(BattleSim sim, Unit me, int count)
            {
                for (int i = 0; i < count; i++)
                {
                    var at = me.Pos - BattleSim.Forward(me.Side) * 1.1f + new Vector2((i - (count - 1) * .5f) * 1f, 0);
                    sim.MakeSummon(me, GameData.Egg, at, .3f, 0);
                }
            }
        }

        public class Egg : Ability
        {
            public override string Name => "Egg";
            public override string Text => "Hatches into a Chickling after 4s, unless it breaks first.";
            public override bool Passive => true;
            public override void Start() => Sim.Later(4f, () =>
            {
                if (!Me.Alive) return;
                var pos = Me.Pos; Sim.Vanish(Me);
                Sim.MakeSummon(Me.Credit, GameData.Chickling, pos, .35f, .45f);
            });
        }

        public class Chickling : Ability
        {
            public override string Name => "Chickling";
            public override string Text => "A young chick. Hatchlings of a three-star Chick lay eggs of their own.";
            public override bool Passive => Me == null || !Me.Credit.Star3;
            public override void Cast(float power) => Chick.Lay(Sim, Me, 1);
        }

        public class Mouse : Ability
        {
            public override string Name => "Scurry";
            public override string Text => "Every time an ally falls, it gains 20% attack speed for the rest of the fight.";
            public override string Star3 => "Summons falling count too, and each attack drains 10 energy from its target for the ally closest to its ability.";
            public override bool Passive => true;
            public override Kw[] Uses => new[] { Kw.Death, Kw.Summon };
            public override void Death(Unit dead, Unit killer)
            {
                if (dead.Side != Me.Side || dead.Summon && !Top) return;
                Me.GrowHaste += .2f; Sim.Text(Me, "Faster!", "FFE08A");
            }
            public override void Landed(Unit target, float dealt)
            {
                if (!Top) return;
                float take = Mathf.Min(10, target.Energy); target.Energy -= take;
                var to = Sim.Friends(Me).Where(o => o.CastCost > 0).OrderByDescending(o => o.Energy / o.CastCost).FirstOrDefault();
                if (to != null) Sim.GainEnergy(Me, to, take);
            }
        }

        public class Dog : Ability
        {
            public override string Name => "Loyal";
            public override string Text => "Dashes to the weakest ally, Shields it for 25% of the Dog's health and bites whoever hit it last for 220% attack.";
            public override string Star3 => "The ally also gains 30% attack for 4s.";
            public override Kw[] Feeds => new[] { Kw.Shield };
            public override void Cast(float power)
            {
                var ally = Sim.Friends(Me).Where(o => o != Me && !o.Def.Fixed).OrderBy(o => o.Hp / o.MaxHp).FirstOrDefault() ?? Me;
                var foe = ally.LastHitBy != null && ally.LastHitBy.Alive && Sim.CanTarget(Me, ally.LastHitBy) ? ally.LastHitBy : Target;
                if (ally != Me) Sim.Leap(Me, ally);
                Sim.GiveShield(Me, ally, Me.MaxHp * .25f * power);
                if (Top) Sim.Buff(Me, ally, St.Might, .3f * power, 4f);
                if (foe != null) { Hit(foe, 2.2f, power); Me.Target = foe; }
            }
        }

        public class Cow : Ability
        {
            public override string Name => "Fresh Milk";
            public override string Text => "Heals the weakest ally for 400% attack. Healing beyond its full health becomes a Shield.";
            public override string Star3 => "That Shield is also given to the ally's neighbours.";
            public override Kw[] Feeds => new[] { Kw.Shield };
            public override void Cast(float power)
            {
                var t = Weakest; if (t == null) return;
                foreach (var a in Warded(new[] { t }))
                {
                    float over = Sim.HealOver(Me, a, Atk * 4f * power);
                    if (over <= 0) continue;
                    Sim.GiveShield(Me, a, over);
                    if (Top && a == t) foreach (var n in Sim.Neighbours(a).ToList()) Sim.GiveShield(Me, n, over);
                }
            }
        }

        public class Goat : Ability
        {
            public override string Name => "Headbutt";
            public override string Text => "Butts its target for 170% attack and knocks it back a row. If it crashes into another enemy, both are Stunned for 1.2s.";
            public override string Star3 => "Knocks it back two rows, and the crash also Roots both for 2s.";
            public override Kw[] Feeds => new[] { Kw.Stun, Kw.Rooted };
            public override void Cast(float power)
            {
                var t = Target; if (t == null) return;
                Hit(t, 1.7f, power);
                var crash = Sim.Knock(Me, t, Top ? 3f : 1.5f);
                if (crash == null) return;
                foreach (var v in new[] { t, crash }) { Sim.Stun(Me, v, 1.2f); if (Top) Sim.Root(Me, v, 2f); }
                Sim.Area(Me, crash.Pos, .8f);
            }
        }

        public class Parrot : Ability
        {
            readonly List<Ability> copies = new List<Ability>();
            public override string Name => "Mimic";
            public override string Text => "Uses the ability of the animal on its left at 80% power (or on its right, if there is none on the left).";
            public override string Star3 => "Uses the abilities of both neighbours, at full power.";
            public override void Start()
            {
                int cell = Me.Spec.Cell;
                var left = Sim.Friends(Me).FirstOrDefault(o => o.Spec.Cell == cell - 1 && cell % BattleSim.Cols > 0 && Copyable(o));
                var right = Sim.Friends(Me).FirstOrDefault(o => o.Spec.Cell == cell + 1 && cell % BattleSim.Cols < BattleSim.Cols - 1 && Copyable(o));
                foreach (var o in Top ? new[] { left, right } : new[] { left ?? right })
                {
                    if (o == null) continue;
                    var a = Make(o.Def.Id); a.Bind(Sim, Me); copies.Add(a);
                }
            }
            static bool Copyable(Unit o) => o.Ab != null && !o.Ab.Passive && !(o.Ab is Parrot);
            public override void Cast(float power)
            {
                if (copies.Count == 0)
                {
                    // Nobody to copy: a plain squawk at every enemy.
                    foreach (var e in Sim.Foes(Me).ToList()) Hit(e, .9f, power);
                    return;
                }
                foreach (var c in copies) { Sim.Text(Me, c.Name, "F2C14E"); c.Cast(power * (Top ? 1f : .8f)); }
            }
        }

        public class Hamster : Ability
        {
            public override string Name => "Seed Stash";
            public override string Text => "Gives the two allies closest to using their ability 50 energy each and Shields them for 15% of the Hamster's health.";
            public override string Star3 => "Keeps half of the energy it gives away.";
            public override Kw[] Feeds => new[] { Kw.Shield };
            public override void Cast(float power)
            {
                var picks = Sim.Friends(Me).Where(o => o != Me && o.CastCost > 0).OrderByDescending(o => o.Energy / o.CastCost).Take(2).ToList();
                foreach (var p in picks) { Sim.GainEnergy(Me, p, 50 * power); Sim.GiveShield(Me, p, Me.MaxHp * .15f * power); }
                if (Top) Me.Energy += picks.Count * 25 * power;
            }
        }

        public class Cat : Ability
        {
            public override string Name => "Pounce";
            public override string Text => "Leaps onto the enemy with the least health and strikes for 350% attack. A kill makes it pounce again, up to 3 times in a row.";
            public override string Star3 => "Each pounce in a row deals 50% more.";
            public override void Cast(float power) => Pounce(power, 0);
            void Pounce(float power, int chain)
            {
                var t = Sim.Targets(Me).OrderBy(o => o.Hp + o.Shield).FirstOrDefault(); if (t == null) return;
                Sim.Leap(Me, t);
                Hit(t, 3.5f * (Top ? 1 + .5f * chain : 1), power);
                if (!t.Alive && chain < 2 && Me.Alive) { Sim.Text(Me, "Again!", "FFCC00"); Pounce(power, chain + 1); }
            }
        }

        public class Donkey : Ability
        {
            public override string Name => "Pack Mule";
            public override string Text => "Carries a third item. Animals next to it on the board get its items' bonuses at half strength.";
            public override string Star3 => "Its neighbours get its items' bonuses in full.";
            public override bool Passive => true;
            public override Kw[] Uses => new[] { Kw.Items };
        }

        // ================= Woodland: venom and renewal =================

        public class Bunny : Ability
        {
            public override string Name => "Burrow";
            public override string Text => "Burrows, Hidden and safe for 0.8s, then pops up under the most Poisoned enemy, striking for 160% attack and Stunning it for 1s.";
            public override string Star3 => "Pops up a second time, under the next most Poisoned enemy.";
            public override Kw[] Feeds => new[] { Kw.Stun, Kw.Hidden };
            public override Kw[] Uses => new[] { Kw.Poison };
            public override void Cast(float power) => Dig(power, Top ? 2 : 1, null);
            void Dig(float power, int left, Unit last)
            {
                Sim.Hide(Me, .8f); BattleSim.Protect(Me, .8f); Me.CastLock = .8f;
                Sim.Later(.8f, () =>
                {
                    if (!Me.Alive) return;
                    BattleSim.Cure(Me, St.Hidden);
                    var t = Sim.Targets(Me).Where(o => o != last).OrderByDescending(o => o.Has(St.Poison) ? o.Get(St.Poison).Stacks : 0)
                        .ThenBy(o => (o.Pos - Me.Pos).sqrMagnitude).FirstOrDefault();
                    if (t == null) return;
                    Sim.Leap(Me, t); Hit(t, 1.6f, power); Sim.Stun(Me, t, 1f); Sim.Area(Me, t.Pos, .9f);
                    if (left > 1) Dig(power, left - 1, t);
                });
            }
        }

        public class Squirrel : Ability
        {
            public override string Name => "Acorn Volley";
            public override string Text => "Throws 4 acorns at random enemies. Each hits for 70% attack and adds 1 Poison.";
            public override string Star3 => "An acorn that hits an already Poisoned enemy bounces on to another.";
            public override Kw[] Feeds => new[] { Kw.Poison };
            public override Kw[] Uses => new[] { Kw.Poison };
            public override void Cast(float power)
            {
                for (int i = 0; i < 4; i++)
                {
                    var t = Sim.Pick(Sim.Foes(Me).ToList()); if (t == null) return;
                    Throw(t, power, Top && t.Has(St.Poison));
                }
            }
            void Throw(Unit t, float power, bool bounce)
            {
                Hit(t, .7f, power); Sim.Poison(Me, t, 1);
                if (!bounce) return;
                var next = Sim.Pick(Sim.Foes(Me).Where(o => o != t).ToList());
                if (next != null) Throw(next, power, false);
            }
        }

        public class Beetle : Ability
        {
            bool armoured;
            public override string Name => "Carapace";
            public override string Text => "Shields itself for 30% of its health. While the Shield holds, enemies that attack it gain 1 Poison.";
            public override string Star3 => "When the Shield breaks, it bursts, adding 3 Poison to enemies around it.";
            public override Kw[] Feeds => new[] { Kw.Poison, Kw.Shield };
            public override void Cast(float power) { Sim.GiveShield(Me, Me, Me.MaxHp * .3f * power); armoured = true; }
            public override void Struck(Unit by, float dealt) { if (armoured && by.Alive) Sim.Poison(Me, by, 1); }
            public override void ShieldBroke(Unit owner, float size)
            {
                if (owner != Me || !armoured) return;
                armoured = false;
                if (!Top) return;
                Sim.Area(Me, Me.Pos, 2.2f);
                foreach (var e in Sim.FoesNear(Me, Me.Pos, 2.2f).ToList()) Sim.Poison(Me, e, 3);
            }
        }

        public class Caterpillar : Ability
        {
            bool grown;
            public override string Name => "Cocoon";
            public override string Text => "The first time: wraps itself in a cocoon, safe from harm for 2s, and comes out with 60% more ability power. After that: heals the whole team for 130% attack.";
            public override string Star3 => "The cocoon also covers its neighbours.";
            public override void Cast(float power)
            {
                if (!grown)
                {
                    grown = true; Me.CastLock = 2f;
                    foreach (var u in Top ? Sim.Neighbours(Me).Append(Me).ToList() : new List<Unit> { Me }) { BattleSim.Protect(u, 2f); Sim.Text(u, "Cocoon", "F5D142"); }
                    Sim.Later(2f, () => { if (Me.Alive) { Me.GrowPower += .6f; Sim.Text(Me, "Butterfly!", "F5D142"); } });
                    return;
                }
                foreach (var a in Warded(Sim.Friends(Me)).ToList()) Sim.Heal(Me, a, Atk * 1.3f * power);
            }
        }

        public class Bee : Ability
        {
            public override string Name => "Pollinate";
            public override string Text => "For 6s, the next 2 attacks of every ally each add 1 Poison.";
            public override string Star3 => "Those attacks also Slow by 25% for 2s.";
            public override Kw[] Feeds => new[] { Kw.Poison };
            public override void Cast(float power)
            {
                foreach (var a in Sim.Friends(Me).Where(o => !o.Def.Fixed).ToList()) Sim.Buff(null, a, St.Pollen, Top ? 1 : 0, 6f, 2);
            }
        }

        public class Skunk : Ability
        {
            public override string Name => "Stink Cloud";
            public override string Text => "Leaves a stink cloud around its target for 4s. Enemies in it gain 1 Poison every second and miss 25% of their attacks.";
            public override string Star3 => "The cloud follows its target.";
            public override Kw[] Feeds => new[] { Kw.Poison, Kw.Zone };
            public override void Cast(float power)
            {
                var t = Target; if (t == null) return;
                var z = Sim.MakeZone(Me, "stink", t.Pos, 1.8f, 4f, 1f, zone => { foreach (var e in Sim.Foes(Me).Where(zone.Has).ToList()) Sim.Poison(Me, e, 1); });
                if (Top) z.Follow = t;
                foreach (var e in Sim.Foes(Me).Where(z.Has).ToList()) Sim.Poison(Me, e, 1);
            }
        }

        public class Fox : Ability
        {
            public override string Name => "Detonate";
            public override string Text => "Strikes the most Poisoned enemy in reach for 100% attack plus 150% of all the Poison damage still on it, and removes the Poison.";
            public override string Star3 => "Half of the burst also hits enemies around it.";
            public override Kw[] Uses => new[] { Kw.Poison };
            public override void Cast(float power)
            {
                var t = Sim.Targets(Me).Where(o => (o.Pos - Me.Pos).magnitude < 3.2f).OrderByDescending(BattleSim.PoisonLeft).FirstOrDefault() ?? Target;
                if (t == null) return;
                float burst = BattleSim.PoisonLeft(t) * 1.5f * power; BattleSim.Cure(t, St.Poison);
                if (burst > 0) Sim.Text(t, "Detonate!", "8BD34A");
                Sim.Strike(Me, t, Atk * power + burst);
                if (!Top || burst <= 0) return;
                Sim.Area(Me, t.Pos, 1.8f);
                foreach (var e in Sim.FoesNear(Me, t.Pos, 1.8f).Where(o => o != t).ToList()) Sim.Strike(Me, e, burst * .5f);
            }
        }

        public class Raccoon : Ability
        {
            public override string Name => "Pilfer";
            public override string Text => "Steals its target's Shield and buffs (at least a Shield of 15% of its own health), then Taunts nearby enemies for 2.5s.";
            public override string Star3 => "Shares the stolen buffs with its neighbours.";
            public override Kw[] Feeds => new[] { Kw.Shield, Kw.Taunt };
            public override void Cast(float power)
            {
                var t = Target;
                float stolen = 0; var buffs = new List<Status>(); var kinds = new List<St>();
                if (t != null)
                {
                    stolen = t.Shield; t.Shield = 0; t.ShieldPool = 0;
                    foreach (var b in Statuses.Buffs) if (t.Has(b)) { buffs.Add(t.Get(b)); kinds.Add(b); BattleSim.Cure(t, b); }
                }
                Sim.GiveShield(Me, Me, Mathf.Max(stolen, Me.MaxHp * .15f * power));
                var takers = Top ? Sim.Neighbours(Me).Append(Me).ToList() : new List<Unit> { Me };
                for (int i = 0; i < kinds.Count; i++) foreach (var u in takers) Sim.Buff(Me, u, kinds[i], buffs[i].Amt, buffs[i].T, buffs[i].Stacks);
                if (kinds.Count > 0) Sim.Text(Me, "Mine now!", "FFB347");
                foreach (var e in Sim.FoesNear(Me, Me.Pos, 3.5f).ToList()) Sim.Taunt(Me, e, 2.5f);
            }
        }

        public class Deer : Ability
        {
            readonly List<Unit> fallen = new List<Unit>(); readonly HashSet<Unit> saved = new HashSet<Unit>();
            public override string Name => "Renewal";
            public override string Text => "Revives the last ally to fall with 50% health (each ally once). With nobody to revive, heals the team for 220% attack.";
            public override string Star3 => "Revives with 70% health and full energy.";
            public override Kw[] Uses => new[] { Kw.Death };
            public override void Death(Unit dead, Unit killer) { if (dead.Side == Me.Side && !dead.Summon && !saved.Contains(dead)) fallen.Add(dead); }
            public override void Cast(float power)
            {
                fallen.RemoveAll(u => u.Alive);
                if (fallen.Count > 0)
                {
                    var u = fallen[fallen.Count - 1]; fallen.RemoveAt(fallen.Count - 1); saved.Add(u);
                    Sim.Revive(u, Top ? .7f : .5f); if (Top) u.Energy = u.CastCost;
                    Sim.Text(u, "Renewed", "8BD34A");
                    return;
                }
                foreach (var a in Warded(Sim.Friends(Me)).ToList()) Sim.Heal(Me, a, Atk * 2.2f * power);
            }
        }

        public class Eagle : Ability
        {
            public override string Name => "Hunter's Eye";
            public override string Text => "Dives on the enemy with the most kinds of debuffs, striking for 300% attack plus 25% for each kind.";
            public override string Star3 => "A kill makes it dive again on the next one, up to twice more.";
            public override Kw[] Uses => new[] { Kw.Poison, Kw.Soaked, Kw.Prey, Kw.Stun, Kw.Frozen, Kw.Sleep, Kw.Confused, Kw.Rooted, Kw.Burn };
            public override void Cast(float power) => Dive(power, 0);
            void Dive(float power, int chain)
            {
                var t = Sim.Targets(Me).OrderByDescending(o => o.Debuffs).ThenByDescending(o => (o.Pos - Me.Pos).sqrMagnitude).FirstOrDefault();
                if (t == null) return;
                Hit(t, 3f + .25f * t.Debuffs, power);
                if (Top && !t.Alive && chain < 2) Dive(power, chain + 1);
            }
        }

        // ================= Wilds: the hunt =================

        public class Warthog : Ability
        {
            int stacks;
            public override string Name => "Thick Hide";
            public override string Text => "Every hit it takes gives it 3% more attack, up to 20 times.";
            public override string Star3 => "At 20 it charges, striking and Stunning the enemies in front of it for 1.2s, then starts counting again.";
            public override bool Passive => true;
            public override Kw[] Uses => new[] { Kw.Taunt };
            public override void Hurt(Unit src, float amount, bool dot)
            {
                if (dot || src == null || src.Side == Me.Side || stacks >= 20) return;
                stacks++; Me.GrowAtk += .03f;
                if (stacks < 20 || !Top) return;
                Me.GrowAtk -= .6f; stacks = 0; Sim.Text(Me, "Charge!", "FF5A5A");
                var front = Ahead(1.2f); Sim.Area(Me, front, 2f);
                foreach (var e in Sim.FoesNear(Me, front, 2f).ToList()) { Hit(e, 2f, Sim.PowerOf(Me)); Sim.Stun(Me, e, 1.2f); }
            }
        }

        public class Monkey : Ability
        {
            readonly HashSet<Unit> marked = new HashSet<Unit>();
            public override string Name => "Point and Shriek";
            public override string Text => "Marks the enemy with the highest attack as Prey for 8s and pelts it for 150% attack.";
            public override string Star3 => "Marks the two strongest, and Prey it marked falling refills its energy.";
            public override Kw[] Feeds => new[] { Kw.Prey };
            public override Kw[] Uses => new[] { Kw.Prey };
            public override void Cast(float power)
            {
                foreach (var t in Sim.Foes(Me).OrderByDescending(o => Sim.CurrentAtk(o)).Take(Top ? 2 : 1).ToList())
                {
                    Sim.Prey(Me, t, 8f); marked.Add(t); Hit(t, 1.5f, power);
                }
            }
            public override void PreyFell(Unit prey, Unit killer) { if (Top && marked.Remove(prey)) Me.Energy = Me.CastCost; }
        }

        public class Zebra : Ability
        {
            public override string Name => "Dazzle";
            public override string Text => "Kicks its target for 140% attack and Confuses enemies around it for 2s.";
            public override string Star3 => "Enemies it Confused mark the allies they hit as Prey.";
            public override Kw[] Feeds => new[] { Kw.Confused };
            public override void Cast(float power)
            {
                var t = Target; if (t == null) return;
                Hit(t, 1.4f, power); Sim.Area(Me, t.Pos, 1.6f);
                foreach (var e in Sim.FoesNear(Me, t.Pos, 1.6f).ToList()) Sim.Confuse(Me, e, 2f);
            }
            public override void ConfusedHit(Unit confused, Unit ally) { if (Top) Sim.Prey(Me, ally, 5f); }
        }

        public class Giraffe : Ability
        {
            float ready;
            public override string Name => "Overwatch";
            public override string Text => "When an enemy leaps or charges, it strikes that enemy for 200% attack and Stuns it for 1s. Once every 3s.";
            public override string Star3 => "Also strikes enemies in its lane that use their ability, and it is ready every 2s.";
            public override bool Passive => true;
            public override Kw[] Feeds => new[] { Kw.Stun };
            float Lane => BattleSim.CellPos(Mathf.Max(0, Me.Spec.Cell), Me.Side).x;
            public override void EnemyLeapt(Unit mover) => Watch(mover);
            public override void EnemyCast(Unit caster) { if (Top && Mathf.Abs(caster.Pos.x - Lane) < 1.1f) Watch(caster); }
            void Watch(Unit e)
            {
                if (Sim.Time < ready || Me.Disabled || !e.Alive || e.Has(St.Hidden)) return;
                ready = Sim.Time + (Top ? 2f : 3f);
                Sim.Text(Me, "Overwatch", "FFD54A");
                Hit(e, 2f, Sim.PowerOf(Me)); Sim.Stun(Me, e, 1f);
            }
        }

        public class Koala : Ability
        {
            public override string Name => "Lullaby";
            public override string Text => "Puts enemies around its target to Sleep for 3s. The hit that wakes one crits for 180%.";
            public override string Star3 => "The waking hit crits for 250%.";
            public override Kw[] Feeds => new[] { Kw.Sleep };
            public override void Cast(float power)
            {
                var t = Target; if (t == null) return;
                Sim.Area(Me, t.Pos, 2f);
                foreach (var e in Sim.FoesNear(Me, t.Pos, 2f).ToList()) Sim.Sleep(Me, e, 3f, Top ? 2.5f : 1.8f);
            }
        }

        public class Hyena : Ability
        {
            public override string Name => "Scavenge";
            public override string Text => "Gains 25 energy whenever anyone falls. Its ability leaps onto Prey (or the weakest enemy) and bites for 280% attack.";
            public override string Star3 => "Also heals 15% of its health whenever anyone falls.";
            public override Kw[] Uses => new[] { Kw.Death, Kw.Prey };
            public override void Death(Unit dead, Unit killer)
            {
                Sim.GainEnergy(Me, Me, 25);
                if (Top) Sim.Heal(Me, Me, Me.MaxHp * .15f);
            }
            public override void Cast(float power)
            {
                var t = Sim.Targets(Me).OrderByDescending(o => o.Has(St.Prey)).ThenBy(o => o.Hp).FirstOrDefault(); if (t == null) return;
                Sim.Leap(Me, t); Hit(t, 2.8f, power);
            }
        }

        public class Panda : Ability
        {
            float absorbed;
            public override string Name => "Gentle Giant";
            public override string Text => "Takes 40% of the damage aimed at its neighbours. Its ability heals it for all it took (at least 15% of its health) and Taunts nearby enemies for 2.5s.";
            public override string Star3 => "Protects allies up to two places away.";
            public override Kw[] Feeds => new[] { Kw.Taunt };
            public override float Redirect(Unit ally, float amount)
            {
                if (Me.Has(St.Hidden) || (ally.Pos - Me.Pos).magnitude > (Top ? 3.4f : BattleSim.NearBy) + ally.Radius) return 0;
                float take = amount * .4f; absorbed += take; return take;
            }
            public override void Cast(float power)
            {
                Sim.Heal(Me, Me, Mathf.Max(absorbed, Me.MaxHp * .15f) * power); absorbed = 0;
                foreach (var e in Sim.FoesNear(Me, Me.Pos, 3.5f).ToList()) Sim.Taunt(Me, e, 2.5f);
            }
        }

        public class Tiger : Ability
        {
            float readyAt = .8f;
            public override string Name => "Ambush";
            public override string Text => "Starts the fight Hidden. Its first strike leaps onto Prey (or the farthest enemy) for 300% attack; its ability does the same.";
            public override string Star3 => "Hides again after every kill.";
            public override Kw[] Feeds => new[] { Kw.Hidden };
            public override Kw[] Uses => new[] { Kw.Prey };
            public override void Start() => Sim.Hide(Me, 99f);
            public override void Tick() { if (Me.Has(St.Hidden) && Sim.Time >= readyAt && !Me.Disabled) Pounce(Sim.PowerOf(Me)); }
            public override void Cast(float power) => Pounce(power);
            void Pounce(float power)
            {
                BattleSim.Cure(Me, St.Hidden);
                var t = Sim.Targets(Me).OrderByDescending(o => o.Has(St.Prey)).ThenByDescending(o => (o.Pos - Me.Pos).sqrMagnitude).FirstOrDefault();
                if (t == null) return;
                Sim.Leap(Me, t); Hit(t, 3f, power);
            }
            public override void Kill(Unit victim)
            {
                if (!Top) return;
                Sim.Hide(Me, 99f); readyAt = Sim.Time + .6f;
            }
        }

        public class Lion : Ability
        {
            public override string Name => "Pride";
            public override string Text => "Roars: hits nearby enemies for 180% attack and marks the healthiest enemy as Prey for 8s. Each time Prey falls, the team gains 8% attack for the fight and new Prey is marked.";
            public override string Star3 => "Each Prey that falls also gives the team 8% attack speed.";
            public override Kw[] Feeds => new[] { Kw.Prey };
            public override Kw[] Uses => new[] { Kw.Prey };
            public override void Cast(float power)
            {
                Sim.Area(Me, Me.Pos, 2.4f);
                foreach (var e in Sim.FoesNear(Me, Me.Pos, 2.4f).ToList()) Hit(e, 1.8f, power);
                MarkNew();
            }
            void MarkNew() { var t = Sim.Foes(Me).OrderByDescending(o => o.Hp).FirstOrDefault(); if (t != null) Sim.Prey(Me, t, 8f); }
            public override void PreyFell(Unit prey, Unit killer)
            {
                foreach (var a in Sim.Friends(Me).ToList()) { a.GrowAtk += .08f; if (Top) a.GrowHaste += .08f; }
                Sim.Text(Me, "Pride!", "FFB347"); MarkNew();
            }
        }

        public class Elephant : Ability
        {
            public override string Name => "Trumpet";
            public override string Text => "Removes every debuff from its allies, each becoming a Shield of 6% of the Elephant's health. Stuns nearby enemies for 1s and Shields itself for 15%.";
            public override string Star3 => "The removed debuffs are thrown at the nearest enemies.";
            public override Kw[] Feeds => new[] { Kw.Shield, Kw.Stun };
            public override void Cast(float power)
            {
                foreach (var a in Sim.Friends(Me).ToList())
                {
                    var gone = BattleSim.Cleanse(a);
                    if (gone.Count > 0) Sim.GiveShield(Me, a, Me.MaxHp * .06f * gone.Count * power);
                    if (!Top) continue;
                    var foe = BattleSim.Closest(Sim.Foes(Me), a.Pos);
                    if (foe != null) foreach (var st in gone) Sim.Inflict(st, Me, foe);
                }
                Sim.Area(Me, Me.Pos, 2.4f);
                foreach (var e in Sim.FoesNear(Me, Me.Pos, 2.4f).ToList()) Sim.Stun(Me, e, 1f);
                Sim.GiveShield(Me, Me, Me.MaxHp * .15f * power);
            }
        }

        // ================= Water: tide and ice =================

        public class Crab : Ability
        {
            public override string Name => "Pinch";
            public override string Text => "Grabs its target for 120% attack: both are Rooted for 3s, and the Crab takes 30% less damage meanwhile.";
            public override string Star3 => "Also steals 30% of the target's attack for the duel.";
            public override Kw[] Feeds => new[] { Kw.Rooted };
            public override void Cast(float power)
            {
                var t = Target; if (t == null) return;
                Hit(t, 1.2f, power); Sim.Root(Me, t, 3f); Sim.Root(Me, Me, 3f); Sim.Buff(Me, Me, St.Duel, .3f, 3f);
                if (!Top) return;
                Sim.Weaken(Me, t, .3f, 3f); Sim.Buff(Me, Me, St.Might, .3f * Sim.CurrentAtk(t) / Mathf.Max(1, Me.Atk), 3f);
            }
        }

        public class Beaver : Ability
        {
            readonly List<Unit> dams = new List<Unit>();
            public override string Name => "Dam";
            public override string Text => "Builds a dam in front of itself with 70% of its health. The dam blocks the way and Taunts nearby enemies for 2s. Up to 2 dams at a time.";
            public override string Star3 => "Builds two dams at once (up to 4), and a dam that falls Soaks the enemies around it.";
            public override Kw[] Feeds => new[] { Kw.Summon, Kw.Taunt, Kw.Soaked };
            public override void Cast(float power)
            {
                dams.RemoveAll(d => !d.Alive);
                int build = Mathf.Min(Top ? 2 : 1, (Top ? 4 : 2) - dams.Count);
                for (int i = 0; i < build; i++)
                {
                    var at = Ahead(1.3f) + new Vector2(build > 1 ? (i - .5f) * 1.5f : 0, 0);
                    var d = Sim.MakeSummon(Me, GameData.Dam, at, .7f * power, 0); if (d == null) break;
                    dams.Add(d);
                    foreach (var e in Sim.FoesNear(Me, at, 3f).ToList()) Sim.Taunt(d, e, 2f);
                }
            }
        }

        public class Dam : Ability
        {
            public override string Name => "Dam";
            public override string Text => "A wall of sticks that blocks the way.";
            public override bool Passive => true;
            public override void Died(Unit killer)
            {
                if (!Me.Credit.Star3) return;
                Sim.Area(Me, Me.Pos, 2.2f);
                foreach (var e in Sim.FoesNear(Me, Me.Pos, 2.2f).ToList()) Sim.Soak(Me.Credit, e, 4f);
            }
        }

        public class Mallard : Ability
        {
            public override string Name => "Splash";
            public override string Text => "Heals the weakest ally for 300% attack and Soaks the enemies around that ally for 4s.";
            public override string Star3 => "Enemies it Soaks also lose 20 energy.";
            public override Kw[] Feeds => new[] { Kw.Soaked };
            public override void Cast(float power)
            {
                var t = Weakest; if (t == null) return;
                foreach (var a in Warded(new[] { t })) Sim.Heal(Me, a, Atk * 3f * power);
                Sim.Area(Me, t.Pos, 2.2f);
                foreach (var e in Sim.FoesNear(Me, t.Pos, 2.2f).ToList()) { Sim.Soak(Me, e, 4f); if (Top) e.Energy = Mathf.Max(0, e.Energy - 20); }
            }
        }

        public class Clownfish : Ability
        {
            /// <summary>The Guardian next to it at the start of the fight.</summary>
            public Unit Guard;
            public override string Name => "Anemone";
            public override string Text => "Can't be targeted while a Guardian that started next to it is alive. Effects on an area still reach it.";
            public override string Star3 => "Its attacks Soak, and Shield its Guardian for 30% of the damage.";
            public override bool Passive => true;
            public override Kw[] Feeds => new[] { Kw.Soaked };
            public override void Start() =>
                Guard = Sim.Friends(Me).Where(o => o.Def.Role == Role.Guardian && BattleSim.Adjacent(o.Spec.Cell, Me.Spec.Cell)).OrderBy(o => o.Spec.Cell).FirstOrDefault();
            public override void Landed(Unit target, float dealt)
            {
                if (!Top) return;
                Sim.Soak(Me, target, 4f);
                if (Guard != null && Guard.Alive) Sim.GiveShield(Me, Guard, dealt * .3f);
            }
        }

        public class Axolotl : Ability
        {
            int regrown;
            public override string Name => "Regrow";
            public override string Text => "When it falls, it regrows 4s later with full health, but 25% smaller each time (less health and attack). Up to 3 times.";
            public override string Star3 => "It doesn't shrink, and each regrowth heals the whole team for 100% attack.";
            public override bool Passive => true;
            public override Kw[] Feeds => new[] { Kw.Death };
            public override void Died(Unit killer)
            {
                if (regrown >= 3) return;
                regrown++;
                if (!Top) { Me.MaxHp *= .75f; Me.Atk *= .75f; }
                Sim.ReviveLater(Me, 4f, 1f, () => { if (Top) Sim.Later(0, () => { foreach (var a in Sim.Friends(Me).ToList()) Sim.Heal(Me, a, Atk * Sim.PowerOf(Me)); }); });
            }
        }

        public class Platypus : Ability
        {
            public override string Name => "Oddball";
            public override string Text => "Counts as whatever role makes a bond with each neighbour. Its ability strikes for 180% attack and adds 3 Poison.";
            public override string Star3 => "Bonds with all four neighbours, even twice of a kind.";
            public override Kw[] Feeds => new[] { Kw.Poison };
            public override void Cast(float power) { var t = Target; if (t == null) return; Hit(t, 1.8f, power); Sim.Poison(Me, t, 3); }
        }

        public class Penguin : Ability
        {
            public override string Name => "Flash Freeze";
            public override string Text => "Freezes every Soaked enemy for 1.4s (2.1s, being Soaked), striking each for 100% attack, and Soaks every other enemy for 4s.";
            public override string Star3 => "Enemies it Freezes are Soaked again when they thaw.";
            public override Kw[] Feeds => new[] { Kw.Frozen, Kw.Soaked };
            public override Kw[] Uses => new[] { Kw.Soaked };
            public override void Cast(float power)
            {
                foreach (var e in Sim.Foes(Me).ToList())
                {
                    if (e.Has(St.Soaked)) { Sim.Freeze(Me, e, 1.4f, Top); Hit(e, 1f, power); }
                    else Sim.Soak(Me, e, 4f);
                }
            }
        }

        public class Tapir : Ability
        {
            public override string Name => "Wallow";
            public override string Text => "Makes a mud pool at its feet for 5s. Allies in it heal 4% of their health every second; enemies in it are Soaked. Also Taunts nearby enemies for 2s.";
            public override string Star3 => "The pool spreads every second, and Roots the enemies in it for 1.5s when it dries.";
            public override Kw[] Feeds => new[] { Kw.Soaked, Kw.Zone, Kw.Taunt };
            public override void Cast(float power)
            {
                var z = Sim.MakeZone(Me, "mud", Me.Pos, 2.2f, 5f, 1f, zone =>
                {
                    foreach (var a in Sim.Friends(Me).Where(zone.Has).ToList()) Sim.Heal(Me, a, a.MaxHp * .04f * power, false);
                    foreach (var e in Sim.Foes(Me).Where(zone.Has).ToList()) Sim.Soak(Me, e, 2f);
                }, zone => { if (Top) foreach (var e in Sim.Foes(Me).Where(zone.Has).ToList()) Sim.Root(Me, e, 1.5f); });
                if (Top) z.Grow = .25f;
                foreach (var e in Sim.FoesNear(Me, Me.Pos, 3f).ToList()) Sim.Taunt(Me, e, 2f);
            }
        }

        public class PolarBear : Ability
        {
            public override string Name => "Shatter";
            public override string Text => "Strikes for 250% attack, three times as hard against a Frozen, Stunned or sleeping enemy, and ends that. Leaps to such an enemy if one is close.";
            public override string Star3 => "Freezes the enemies around its target for 1.2s.";
            public override Kw[] Feeds => new[] { Kw.Frozen };
            public override Kw[] Uses => new[] { Kw.Frozen, Kw.Stun, Kw.Sleep };
            public override void Cast(float power)
            {
                var t = Sim.Targets(Me).Where(o => o.Disabled && (o.Pos - Me.Pos).magnitude < 4.5f).OrderBy(o => (o.Pos - Me.Pos).sqrMagnitude).FirstOrDefault();
                if (t != null && t != Me.Target) Sim.Leap(Me, t);
                t ??= Target; if (t == null) return;
                bool shatter = t.Disabled;
                if (shatter) { BattleSim.Cure(t, St.Frozen); BattleSim.Cure(t, St.Stun); Sim.Text(t, "Shatter!", "BDEBFF"); }
                Hit(t, shatter ? 7.5f : 2.5f, power);
                if (!Top) return;
                foreach (var e in Sim.FoesNear(Me, t.Pos, 1.6f).Where(o => o != t).ToList()) Sim.Freeze(Me, e, 1.2f);
            }
        }

        public class Buffalo : Ability
        {
            public override string Name => "Stampede";
            public override string Text => "Charges through its target and the enemies behind it, striking each for 240% attack. Soaked ones are knocked aside and Stunned for 1.2s.";
            public override string Star3 => "Charges back the same way.";
            public override Kw[] Feeds => new[] { Kw.Stun };
            public override Kw[] Uses => new[] { Kw.Soaked };
            public override void Cast(float power)
            {
                var t = Target; if (t == null) return;
                var from = Me.Pos; Run(t.Pos, power);
                if (Top) Sim.Later(.45f, () => { if (Me.Alive && !Me.Disabled) Run(from, power); });
            }
            void Run(Vector2 to, float power)
            {
                foreach (var e in Sim.Charge(Me, to, 1.6f))
                {
                    Hit(e, 2.4f, power);
                    if (!e.Alive || !e.Has(St.Soaked)) continue;
                    Sim.Knock(Me, e, 1.2f); Sim.Stun(Me, e, 1.2f);
                }
            }
        }

        // ================= Mythic: rule benders =================

        public class CrystalGolem : Ability
        {
            public override string Name => "Prism";
            public override string Text => "When an ally's Shield breaks, it shatters for its full size as damage to enemies around. Its ability Shields the team for 12% of the Golem's health and Taunts nearby enemies for 3s.";
            public override string Star3 => "Each shatter also Shields the weakest ally for half as much.";
            public override Kw[] Feeds => new[] { Kw.Shield, Kw.Taunt };
            public override Kw[] Uses => new[] { Kw.Shield };
            public override void Cast(float power)
            {
                foreach (var a in Sim.Friends(Me).ToList()) Sim.GiveShield(Me, a, Me.MaxHp * .12f * power);
                foreach (var e in Sim.FoesNear(Me, Me.Pos, 4f).ToList()) Sim.Taunt(Me, e, 3f);
            }
            public override void ShieldBroke(Unit owner, float size)
            {
                if (size < 1) return;
                Sim.Area(Me, owner.Pos, 1.8f);
                foreach (var e in Sim.FoesNear(Me, owner.Pos, 1.8f).ToList()) Sim.Strike(Me, e, size);
                if (Top) { var w = Weakest; if (w != null) Sim.GiveShield(Me, w, size * .5f); }
            }
        }

        public class Dragon : Ability
        {
            float clock;
            public override string Name => "Hoard";
            public override string Text => "Gains 3% ability power for each gold you kept (up to 90%). Its ability breathes fire on every enemy for 120% attack and Burns them for 35% attack per second.";
            public override string Star3 => "Burn jumps to another enemy nearby every second.";
            public override Kw[] Feeds => new[] { Kw.Burn };
            public override void Start() { if (Me.Side == 0) Me.GrowPower += Mathf.Min(.9f, .03f * Sim.Gold); }
            public override void Cast(float power)
            {
                foreach (var e in Sim.Foes(Me).ToList()) { Hit(e, 1.2f, power); Sim.Burn(Me, e, Atk * .35f * power, 4f); }
            }
            public override void Tick()
            {
                if (!Top || (clock += BattleSim.Dt) < 1f) return;
                clock -= 1f;
                foreach (var e in Sim.Foes(Me).Where(o => o.Has(St.Burn)).ToList())
                {
                    var next = BattleSim.Closest(Sim.Foes(Me).Where(o => !o.Has(St.Burn) && (o.Pos - e.Pos).magnitude < 2.2f), e.Pos);
                    if (next != null) Sim.Burn(Me, next, e.Get(St.Burn).Amt, 4f);
                }
            }
        }

        public class Unicorn : Ability
        {
            int wishes = 1;
            public override string Name => "Wish";
            public override string Text => "Once per fight, when your last animal falls, the team comes back with 30% health. Its ability heals the team for 180% attack and gives 25% attack for 5s.";
            public override string Star3 => "The wish works twice.";
            public override Kw[] Uses => new[] { Kw.Death };
            public override void Start() { if (Top) wishes = 2; }
            public override void Cast(float power)
            {
                foreach (var a in Warded(Sim.Friends(Me)).ToList()) { Sim.Heal(Me, a, Atk * 1.8f * power); Sim.Buff(Me, a, St.Might, .25f * power, 5f); }
            }
            public override bool Wiped()
            {
                if (wishes <= 0) return false;
                wishes--;
                foreach (var u in Sim.Units.Where(o => o.Side == Me.Side && !o.Summon && !o.Alive).ToList()) Sim.ReviveLater(u, .8f, .3f);
                Sim.Text(Me, "A wish!", "D9A6FF");
                return true;
            }
        }

        public class Yeti : Ability
        {
            public override string Name => "Whiteout";
            public override string Text => "Its attacks Soak. Its ability smashes nearby enemies for 250% attack and Freezes every Soaked or slowed enemy for 1.2s.";
            public override string Star3 => "Enemies it Freezes take 30% more damage from everyone.";
            public override Kw[] Feeds => new[] { Kw.Frozen, Kw.Soaked };
            public override Kw[] Uses => new[] { Kw.Soaked };
            public override void Landed(Unit target, float dealt) => Sim.Soak(Me, target, 4f);
            public override void Cast(float power)
            {
                Sim.Area(Me, Me.Pos, 2.6f);
                foreach (var e in Sim.FoesNear(Me, Me.Pos, 2.6f).ToList()) Hit(e, 2.5f, power);
                foreach (var e in Sim.Foes(Me).Where(o => o.Has(St.Soaked) || o.Has(St.Slow)).ToList()) Sim.Freeze(Me, e, 1.2f, false, Top ? .3f : 0);
            }
        }

        public class Jackalope : Ability
        {
            public override string Name => "Trickster";
            public override string Text => "Counts as a member of every collection on your team, so their perks need one animal fewer. Its ability hops through up to 4 enemies, striking each for 150% attack.";
            public override string Star3 => "Takes the buffs of every enemy it hops through.";
            public override void Cast(float power)
            {
                foreach (var t in Sim.Shuffle(Sim.Targets(Me)).Take(4).ToList())
                {
                    if (!Me.Alive) return;
                    Sim.Leap(Me, t); Hit(t, 1.5f, power);
                    if (!Top) continue;
                    foreach (var b in Statuses.Buffs) if (t.Has(b)) { var s = t.Get(b); BattleSim.Cure(t, b); Sim.Buff(Me, Me, b, s.Amt, s.T, s.Stacks); }
                }
            }
        }
    }
}
