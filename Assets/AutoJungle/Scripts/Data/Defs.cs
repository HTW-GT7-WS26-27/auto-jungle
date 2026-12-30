using System;
using System.Collections.Generic;

namespace AutoJungle
{
    /// <summary>Which collection an animal belongs to. A run uses two collections; Mythic animals belong to none.</summary>
    public enum Tribe { Homestead, Woodland, Wilds, Water, Mythic }
    public enum Role { Guardian, Striker, Ranger, Mystic }

    /// <summary>Additive bonuses. Items, synergies, relics and enemy scaling are all expressed as Mods.</summary>
    [Serializable]
    public class Mods
    {
        public float Hp, Atk, Haste, Crit, Lifesteal, Reduct, Energy, EnergyGain, Power, Thorns, Splash, Dodge;
        /// <summary>Fraction taken off the energy an ability costs.</summary>
        public float Thrift;
        // Keyword effects of items. Fractions add up across attacks, so half an item (a Donkey's neighbour) works every other time.
        /// <summary>Poison stacks added per attack.</summary>
        public float PoisonHit;
        /// <summary>Soaks added per attack.</summary>
        public float SoakHit;
        /// <summary>Extra damage against Poisoned enemies.</summary>
        public float VsPoisoned;
        /// <summary>Freezes the holder applies last this much longer. The first Soaked enemy it hits each fight Freezes.</summary>
        public float FreezeLong;
        /// <summary>Attacks on Prey heal this fraction of the damage; kills of Prey give 25 energy for each whole point.</summary>
        public float PreyLeech;
        /// <summary>Hits on sleeping, stunned or Frozen enemies crit.</summary>
        public float LullCrit;
        /// <summary>Melee attackers gain Poison stacks.</summary>
        public float ThornPoison;
        /// <summary>The first death turns into an egg that revives the holder with this fraction of its health.</summary>
        public float Phoenix;
        /// <summary>Summons the holder makes copy its items and get this much more health and attack.</summary>
        public float Nest;
        /// <summary>Lifesteal is multiplied by 1 + this while standing in an allied zone.</summary>
        public float ZoneLeech;
        /// <summary>Splash also copies the target's debuffs.</summary>
        public float SplashCopy;
        /// <summary>Energy per ally death; attack per ally death is a tenth of it in percent.</summary>
        public float DeathFury;

        public Mods Add(Mods o, float f = 1)
        {
            Hp += o.Hp * f; Atk += o.Atk * f; Haste += o.Haste * f; Crit += o.Crit * f; Lifesteal += o.Lifesteal * f; Reduct += o.Reduct * f;
            Energy += o.Energy * f; EnergyGain += o.EnergyGain * f; Power += o.Power * f; Thorns += o.Thorns * f;
            Splash += o.Splash * f; Dodge += o.Dodge * f; Thrift += o.Thrift * f;
            PoisonHit += o.PoisonHit * f; SoakHit += o.SoakHit * f; VsPoisoned += o.VsPoisoned * f; FreezeLong += o.FreezeLong * f; PreyLeech += o.PreyLeech * f;
            LullCrit += o.LullCrit * f; ThornPoison += o.ThornPoison * f; Phoenix = Math.Max(Phoenix, o.Phoenix * f); Nest += o.Nest * f;
            ZoneLeech += o.ZoneLeech * f; SplashCopy += o.SplashCopy * f; DeathFury += o.DeathFury * f;
            return this;
        }

        /// <summary>The plain stat bonuses in words. Keyword effects are described by their item's own text.</summary>
        public string Describe()
        {
            var p = new List<string>();
            void Pct(float v, string s) { if (v != 0) p.Add($"+{v * 100:0}% {s}"); }
            Pct(Hp, "health"); Pct(Atk, "attack"); Pct(Haste, "attack speed"); Pct(Crit, "crit chance");
            Pct(Lifesteal, "lifesteal"); Pct(Power, "ability power"); Pct(EnergyGain, "energy gain"); Pct(Dodge, "dodge");
            if (Reduct != 0) p.Add($"take {Reduct * 100:0}% less damage");
            if (Energy != 0) p.Add($"start with +{Energy:0} energy");
            if (Thorns != 0) p.Add($"reflect {Thorns * 100:0}% of attack damage");
            if (Splash != 0) p.Add($"attacks splash for {Splash * 100:0}% damage");
            if (Thrift != 0) p.Add($"abilities cost {Thrift * 100:0}% less energy");
            return string.Join(", ", p);
        }
    }

    public class AnimalDef
    {
        public string Id, Name;
        public int Tier;
        public Tribe Tribe; public Role Role;
        public float Hp, Atk, Interval, Range, Speed, EnergyCost;
        /// <summary>Summons only: the model to show, when it is not the animal's own.</summary>
        public string ModelName;
        /// <summary>A helper made during a fight, never bought.</summary>
        public bool Summon;
        /// <summary>Stays where it is put and never attacks (eggs, dams).</summary>
        public bool Fixed;
        public string Model => ModelName ?? "animal-" + Id;
        public bool Melee => Range < 2f;
        public bool Mythic => Tier == GameData.MythicTier;

        Ability info;
        /// <summary>A template of this animal's ability, for its name, text and keywords. Fights make their own copies.</summary>
        public Ability Info => info ??= Abilities.Make(Id);
        public string AbilityName => Info.Name;
        public string AbilityText => Info.Text;
        public string Star3Text => Info.Star3;
        public bool Passive => Info.Passive;
        /// <summary>Text for tooltips: the ability, its three-star twist and the keywords it mentions.</summary>
        public string FullText(int star = 1)
        {
            var text = Statuses.Highlight(AbilityText);
            if (!string.IsNullOrEmpty(Star3Text))
                text += star >= 3 ? $"\n<size=88%><color=#E0A800><b>3 stars:</b></color> {Statuses.Highlight(Star3Text)}</size>"
                    : $"\n<size=88%><color=#9AA3AD><b>3 stars:</b> {Star3Text}</color></size>";
            return text;
        }
        public string Glossary => Statuses.Glossary(AbilityText + " " + Star3Text);
    }

    /// <summary>A themed set of ten animals. Two are chosen for each run; fielding <see cref="GameData.PerkNeeds"/> of one switches on its perk for the whole team.</summary>
    public class CollectionDef
    {
        public Tribe Tribe; public string Name, Theme, PerkName, PerkEffect; public Mods Perk = new Mods();
        public string PerkText => $"{GameData.PerkNeeds}+ {Name} animals on the green: {PerkEffect}";
    }

    /// <summary>Two neighbouring animals of different roles. Plain bonuses go in <see cref="ForA"/> and <see cref="ForB"/>;
    /// Mark and Ward are handled by <see cref="BattleSim"/>.</summary>
    public class BondDef
    {
        public string Name, Text; public Role A, B;
        public Mods ForA = new Mods(), ForB = new Mods();
        public bool Mark, Ward;
        public bool Joins(Role x, Role y) => x == A && y == B || x == B && y == A;
        public Mods For(Role r) => r == A ? ForA : ForB;
    }

    /// <summary>A bond formed on the board, between the animals in two cells. The animal in <see cref="CellA"/> plays the bond's role A.</summary>
    public readonly struct Bond
    {
        public readonly BondDef Def; public readonly int CellA, CellB;
        public Bond(BondDef def, int a, int b) { Def = def; CellA = a; CellB = b; }
        public bool Has(int cell) => cell == CellA || cell == CellB;
        public int Other(int cell) => cell == CellA ? CellB : CellA;
        public Mods For(int cell) => cell == CellA ? Def.ForA : Def.ForB;
    }

    public class ItemDef
    {
        public string Name, Icon, Text; public int Cost; public Mods Mods = new Mods();
        /// <summary>A few words for the shop card; the tooltip gives <see cref="Text"/> in full.</summary>
        public string Short;
        /// <summary>Keywords the item creates and those it pays off, for the shop's synergy hint.</summary>
        public Kw[] Feeds = { }, Uses = { };
        public string Description => Text != null ? Statuses.Highlight(Text) : Mods.Describe() + ".";
        public string Glossary => Text != null ? Statuses.Glossary(Text) : "";
        public string CardText => Short != null ? Statuses.Highlight(Short) : Description;
    }

    public class RelicDef
    {
        public string Name, Icon, Text;
        public Mods Team = new Mods();
        public int Income, Cap, Hearts, FreeRerolls, ItemDiscount, TrainDiscount;
        public string Description => Text ?? "Whole team: " + Team.Describe() + ".";
    }
}
