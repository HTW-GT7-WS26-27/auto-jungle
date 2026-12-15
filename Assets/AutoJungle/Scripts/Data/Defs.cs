using System;
using System.Collections.Generic;

namespace AutoJungle
{
    public enum Tribe { Farm, Forest, Savanna, Jungle, Tide }
    public enum Role { Guardian, Striker, Ranger, Mystic }

    /// <summary>What an ability effect does. See <see cref="BattleSim"/> for how power is interpreted.</summary>
    public enum Fx
    {
        Damage,   // power x caster ATK
        Heal,     // power x caster ATK
        HealHp,   // power x caster max HP
        Shield,   // power x caster max HP
        Stun,     // duration in seconds
        Slow,     // power = fraction of speed removed
        Haste,    // power = attack speed bonus
        Might,    // power = ATK bonus
        Poison,   // power x caster ATK, spread over duration
        Energy,   // flat energy
        Taunt,    // duration in seconds
        Leap      // jump next to the affected unit and retarget it
    }

    public enum Who
    {
        Self, Target, TargetArea, SelfArea, Farthest, RandomEnemies, AllEnemies,
        LowestAlly, NearAllies, AllAllies
    }

    public readonly struct Effect
    {
        public readonly Fx Fx; public readonly Who Who; public readonly float Power, Duration, Radius;
        public Effect(Fx fx, Who who, float power = 0, float duration = 0, float radius = 2f)
        { Fx = fx; Who = who; Power = power; Duration = duration; Radius = radius; }
    }

    /// <summary>Additive bonuses. Items, synergies, relics and enemy scaling are all expressed as Mods.</summary>
    public class Mods
    {
        public float Hp, Atk, Haste, Crit, Lifesteal, Reduct, Energy, EnergyGain, Power, Thorns, Poison, Splash, Revive, Dodge;

        public Mods Add(Mods o)
        {
            Hp += o.Hp; Atk += o.Atk; Haste += o.Haste; Crit += o.Crit; Lifesteal += o.Lifesteal; Reduct += o.Reduct;
            Energy += o.Energy; EnergyGain += o.EnergyGain; Power += o.Power; Thorns += o.Thorns; Poison += o.Poison;
            Splash += o.Splash; Revive = Math.Max(Revive, o.Revive); Dodge += o.Dodge;
            return this;
        }

        public string Describe()
        {
            var p = new List<string>();
            void Pct(float v, string s) { if (v != 0) p.Add($"+{v * 100:0}% {s}"); }
            Pct(Hp, "health"); Pct(Atk, "attack"); Pct(Haste, "attack speed"); Pct(Crit, "crit chance");
            Pct(Lifesteal, "lifesteal"); Pct(Power, "ability power"); Pct(EnergyGain, "energy gain"); Pct(Dodge, "dodge");
            if (Reduct != 0) p.Add($"take {Reduct * 100:0}% less damage");
            if (Energy != 0) p.Add($"start with +{Energy:0} energy");
            if (Thorns != 0) p.Add($"reflect {Thorns * 100:0}% of attack damage");
            if (Poison != 0) p.Add($"attacks poison for {Poison * 100:0}% of attack");
            if (Splash != 0) p.Add($"attacks splash for {Splash * 100:0}% damage");
            if (Revive != 0) p.Add($"revive once with {Revive * 100:0}% health");
            return string.Join(", ", p);
        }
    }

    public class AnimalDef
    {
        public string Id, Name, AbilityName, AbilityText;
        public int Tier;
        public Tribe Tribe; public Role Role;
        public float Hp, Atk, Interval, Range, Speed, EnergyCost;
        public Effect[] Effects;
        public string Model => "animal-" + Id;
        public bool Melee => Range < 2f;
    }

    public class TraitDef
    {
        public string Name; public bool TeamWide; public int[] Steps; public Mods[] Bonus;
        /// <summary>Highest reached step index, or -1.</summary>
        public int LevelFor(int count)
        {
            int lv = -1;
            for (int i = 0; i < Steps.Length; i++) if (count >= Steps[i]) lv = i;
            return lv;
        }
    }

    public class ItemDef { public string Name, Icon; public int Cost; public Mods Mods; }

    public class RelicDef
    {
        public string Name, Icon, Text;
        public Mods Team = new Mods();
        public int Income, Cap, Hearts, FreeRerolls, ItemDiscount, TrainDiscount;
        public string Description => Text ?? "Whole team: " + Team.Describe() + ".";
    }
}
