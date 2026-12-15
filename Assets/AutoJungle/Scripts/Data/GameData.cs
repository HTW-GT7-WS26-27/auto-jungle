using System.Collections.Generic;
using System.Linq;

namespace AutoJungle
{
    /// <summary>All tunable content. Add an animal, item or relic here and it appears in the game.
    /// Icons and models are names of files in Assets/Packs, resolved through <see cref="AssetCatalog"/>.</summary>
    public static class GameData
    {
        public const int FinalBattle = 12;
        public const int StartGold = 9, StartHearts = 3, StartCap = 3, MaxCap = 7, MaxTrain = 5, MaxItems = 2;
        public static readonly int[] CapCosts = { 4, 7, 10, 14 };
        public static readonly float[] StarScale = { 1f, 1.8f, 3.2f };
        public const float TrainBonus = 0.12f;

        // Health, attack, attack interval, range, move speed for a tier-1 animal of each role.
        static readonly float[][] RoleStats =
        {
            new[] { 130f,  9f, 1.10f, 1.35f, 2.6f }, // Guardian
            new[] {  92f, 14f, 0.85f, 1.35f, 3.4f }, // Striker
            new[] {  66f, 12f, 1.00f, 5.50f, 2.4f }, // Ranger
            new[] {  78f,  9f, 1.15f, 4.50f, 2.4f }, // Mystic
        };
        static readonly float[] TierScale = { 1f, 1.25f, 1.55f, 1.95f };

        static AnimalDef A(string id, string name, int tier, Tribe tribe, Role role, float energy,
            string ability, string text, params Effect[] fx)
        {
            var s = RoleStats[(int)role]; float k = TierScale[tier - 1];
            return new AnimalDef
            {
                Id = id, Name = name, Tier = tier, Tribe = tribe, Role = role, EnergyCost = energy,
                AbilityName = ability, AbilityText = text, Effects = fx,
                Hp = s[0] * k, Atk = s[1] * k, Interval = s[2], Range = s[3], Speed = s[4]
            };
        }

        public static readonly AnimalDef[] Animals =
        {
            // Tier 1
            A("pig", "Pig", 1, Tribe.Farm, Role.Guardian, 80, "Mud Bath", "Heals itself for 25% of its max health.",
                new Effect(Fx.HealHp, Who.Self, .25f)),
            A("chick", "Chick", 1, Tribe.Farm, Role.Ranger, 70, "Egg Barrage", "Pelts 3 random enemies for 160% attack.",
                new Effect(Fx.Damage, Who.RandomEnemies, 1.6f)),
            A("bunny", "Bunny", 1, Tribe.Forest, Role.Striker, 75, "Thumper", "Stomps around its target for 150% attack and stuns for 1s.",
                new Effect(Fx.Damage, Who.TargetArea, 1.5f, 0, 1.6f), new Effect(Fx.Stun, Who.TargetArea, 0, 1f, 1.6f)),
            A("beaver", "Beaver", 1, Tribe.Forest, Role.Guardian, 80, "Dam Up", "Shields itself for 30% max health and taunts nearby enemies.",
                new Effect(Fx.Shield, Who.Self, .3f), new Effect(Fx.Taunt, Who.SelfArea, 0, 2.5f, 4f)),
            A("hog", "Warthog", 1, Tribe.Savanna, Role.Guardian, 80, "Boar Rush", "Rams its target for 220% attack and stuns for 1.2s.",
                new Effect(Fx.Damage, Who.Target, 2.2f), new Effect(Fx.Stun, Who.Target, 0, 1.2f)),
            A("monkey", "Monkey", 1, Tribe.Jungle, Role.Ranger, 70, "Banana Toss", "Hits its target for 240% attack and slows it by 35%.",
                new Effect(Fx.Damage, Who.Target, 2.4f), new Effect(Fx.Slow, Who.Target, .35f, 3f)),
            A("crab", "Crab", 1, Tribe.Tide, Role.Guardian, 85, "Hard Shell", "Shields nearby allies for 16% of its own max health.",
                new Effect(Fx.Shield, Who.NearAllies, .16f, 0, 2.6f)),
            // Tier 2
            A("dog", "Dog", 2, Tribe.Farm, Role.Striker, 85, "Pack Howl", "The whole team gains 22% attack for 4s.",
                new Effect(Fx.Might, Who.AllAllies, .22f, 4f)),
            A("cow", "Cow", 2, Tribe.Farm, Role.Mystic, 70, "Fresh Milk", "Heals the weakest ally for 450% attack.",
                new Effect(Fx.Heal, Who.LowestAlly, 4.5f)),
            A("caterpillar", "Caterpillar", 2, Tribe.Forest, Role.Mystic, 75, "Silk Cocoon", "Wraps the weakest ally in a shield worth 40% of its own max health and hastes it.",
                new Effect(Fx.Shield, Who.LowestAlly, .4f), new Effect(Fx.Haste, Who.LowestAlly, .3f, 4f)),
            A("bee", "Bee", 2, Tribe.Forest, Role.Ranger, 70, "Venom Sting", "Poisons its target for 550% attack over 4s.",
                new Effect(Fx.Poison, Who.Target, 5.5f, 4f)),
            A("koala", "Koala", 2, Tribe.Jungle, Role.Mystic, 85, "Sleepy Haze", "Puts enemies around its target to sleep for 1.6s.",
                new Effect(Fx.Damage, Who.TargetArea, 1.2f, 0, 1.8f), new Effect(Fx.Stun, Who.TargetArea, 0, 1.6f, 1.8f)),
            A("fish", "Clownfish", 2, Tribe.Tide, Role.Ranger, 75, "Bubble Burst", "Bursts around its target for 200% attack and slows by 30%.",
                new Effect(Fx.Damage, Who.TargetArea, 2f, 0, 1.8f), new Effect(Fx.Slow, Who.TargetArea, .3f, 3f, 1.8f)),
            A("giraffe", "Giraffe", 2, Tribe.Savanna, Role.Ranger, 75, "Long Reach", "Strikes the farthest enemy for 350% attack.",
                new Effect(Fx.Damage, Who.Farthest, 3.5f)),
            // Tier 3
            A("cat", "Cat", 3, Tribe.Farm, Role.Striker, 65, "Pounce", "Leaps to the farthest enemy and strikes for 280% attack.",
                new Effect(Fx.Leap, Who.Farthest), new Effect(Fx.Damage, Who.Target, 2.8f)),
            A("fox", "Fox", 3, Tribe.Forest, Role.Striker, 70, "Cunning Flurry", "Hits for 260% attack and gains 60% attack speed for 4s.",
                new Effect(Fx.Damage, Who.Target, 2.6f), new Effect(Fx.Haste, Who.Self, .6f, 4f)),
            A("parrot", "Parrot", 3, Tribe.Jungle, Role.Ranger, 85, "Piercing Squawk", "Hits every enemy for 110% attack and slows by 20%.",
                new Effect(Fx.Damage, Who.AllEnemies, 1.1f), new Effect(Fx.Slow, Who.AllEnemies, .2f, 2.5f)),
            A("panda", "Panda", 3, Tribe.Jungle, Role.Guardian, 85, "Bamboo Feast", "Heals 22% max health, shields for 18% and taunts nearby enemies.",
                new Effect(Fx.HealHp, Who.Self, .22f), new Effect(Fx.Shield, Who.Self, .18f), new Effect(Fx.Taunt, Who.SelfArea, 0, 2.5f, 4f)),
            A("penguin", "Penguin", 3, Tribe.Tide, Role.Mystic, 80, "Snow Slide", "Slows enemies around its target by 50% and gives the team 15 energy.",
                new Effect(Fx.Damage, Who.TargetArea, 2f, 0, 2.2f), new Effect(Fx.Slow, Who.TargetArea, .5f, 3f, 2.2f), new Effect(Fx.Energy, Who.AllAllies, 15)),
            // Tier 4
            A("deer", "Deer", 4, Tribe.Forest, Role.Mystic, 90, "Forest Blessing", "Heals the team for 200% attack and hastes it by 25% for 4s.",
                new Effect(Fx.Heal, Who.AllAllies, 2f), new Effect(Fx.Haste, Who.AllAllies, .25f, 4f)),
            A("tiger", "Tiger", 4, Tribe.Jungle, Role.Striker, 70, "Ambush", "Leaps to the farthest enemy and strikes for 420% attack.",
                new Effect(Fx.Leap, Who.Farthest), new Effect(Fx.Damage, Who.Target, 4.2f)),
            A("polar", "Polar Bear", 4, Tribe.Tide, Role.Striker, 85, "Avalanche", "Crushes enemies around its target for 280% attack and stuns for 1.4s.",
                new Effect(Fx.Damage, Who.TargetArea, 2.8f, 0, 2f), new Effect(Fx.Stun, Who.TargetArea, 0, 1.4f, 2f)),
            A("lion", "Lion", 4, Tribe.Savanna, Role.Striker, 85, "King's Roar", "Hits nearby enemies for 200% attack and gives the team 30% attack for 5s.",
                new Effect(Fx.Damage, Who.SelfArea, 2f, 0, 2.4f), new Effect(Fx.Might, Who.AllAllies, .3f, 5f)),
            A("elephant", "Elephant", 4, Tribe.Savanna, Role.Guardian, 95, "Earthquake", "Shakes nearby enemies for 300% attack, stuns for 1.5s and shields itself for 18%.",
                new Effect(Fx.Damage, Who.SelfArea, 3f, 0, 2.6f), new Effect(Fx.Stun, Who.SelfArea, 0, 1.5f, 2.6f), new Effect(Fx.Shield, Who.Self, .18f)),
        };

        static TraitDef T(string name, bool team, params (int step, Mods mods)[] levels) => new TraitDef
        { Name = name, TeamWide = team, Steps = levels.Select(l => l.step).ToArray(), Bonus = levels.Select(l => l.mods).ToArray() };

        /// <summary>Indexed by tribe, then by role: use <see cref="Trait(Tribe)"/> and <see cref="Trait(Role)"/>.</summary>
        public static readonly TraitDef[] Traits =
        {
            T("Farm", true, (2, new Mods { Hp = .15f }), (4, new Mods { Hp = .38f })),
            T("Forest", false, (2, new Mods { Poison = .3f }), (4, new Mods { Poison = .7f }), (6, new Mods { Poison = 1.2f })),
            T("Savanna", true, (2, new Mods { Atk = .14f }), (4, new Mods { Atk = .38f })),
            T("Jungle", false, (2, new Mods { Crit = .2f, Dodge = .12f }), (4, new Mods { Crit = .4f, Dodge = .25f })),
            T("Tide", true, (2, new Mods { Energy = 20, EnergyGain = .15f }), (4, new Mods { Energy = 45, EnergyGain = .35f })),
            T("Guardian", false, (2, new Mods { Reduct = .18f }), (4, new Mods { Reduct = .35f })),
            T("Striker", false, (2, new Mods { Lifesteal = .15f }), (4, new Mods { Lifesteal = .35f })),
            T("Ranger", false, (2, new Mods { Haste = .22f }), (4, new Mods { Haste = .55f })),
            T("Mystic", true, (2, new Mods { Power = .25f }), (4, new Mods { Power = .65f })),
        };
        public const int TribeCount = 5;
        public static int TraitIndex(Tribe t) => (int)t;
        public static int TraitIndex(Role r) => TribeCount + (int)r;

        public static readonly ItemDef[] Items =
        {
            new ItemDef { Name = "Ember Club", Icon = "club-red", Cost = 4, Mods = new Mods { Atk = .3f } },
            new ItemDef { Name = "Frost Club", Icon = "club-blue", Cost = 4, Mods = new Mods { Power = .45f } },
            new ItemDef { Name = "Venom Club", Icon = "club-green", Cost = 4, Mods = new Mods { Poison = .45f } },
            new ItemDef { Name = "Fury Berry", Icon = "ball-red", Cost = 4, Mods = new Mods { Haste = .28f } },
            new ItemDef { Name = "Moon Berry", Icon = "ball-blue", Cost = 3, Mods = new Mods { Energy = 35, EnergyGain = .15f } },
            new ItemDef { Name = "Vital Berry", Icon = "ball-green", Cost = 3, Mods = new Mods { Hp = .3f } },
            new ItemDef { Name = "Clay Plate", Icon = "obstacle-diamond", Cost = 4, Mods = new Mods { Reduct = .18f } },
            new ItemDef { Name = "Spiked Plate", Icon = "obstacle-triangle", Cost = 3, Mods = new Mods { Thorns = .3f, Hp = .1f } },
            new ItemDef { Name = "Blood Pennant", Icon = "flag-red", Cost = 5, Mods = new Mods { Lifesteal = .25f } },
            new ItemDef { Name = "Lucky Pennant", Icon = "flag-blue", Cost = 4, Mods = new Mods { Crit = .3f } },
            new ItemDef { Name = "Second Wind", Icon = "flag-green", Cost = 6, Mods = new Mods { Revive = .4f } },
            new ItemDef { Name = "Thunder Log", Icon = "support", Cost = 5, Mods = new Mods { Splash = .4f } },
        };

        public static readonly RelicDef[] Relics =
        {
            new RelicDef { Name = "War Banner", Icon = "flag-large-red", Team = new Mods { Atk = .15f } },
            new RelicDef { Name = "Tide Banner", Icon = "flag-large-blue", Team = new Mods { Energy = 25 } },
            new RelicDef { Name = "Life Banner", Icon = "flag-large-green", Team = new Mods { Hp = .15f } },
            new RelicDef { Name = "Windmill", Icon = "structure-windmill", Team = new Mods { Haste = .12f } },
            new RelicDef { Name = "Gatehouse", Icon = "structure-gate-building", Team = new Mods { Reduct = .09f } },
            new RelicDef { Name = "Ruby Mound", Icon = "hill-round", Team = new Mods { Crit = .12f, Lifesteal = .05f } },
            new RelicDef { Name = "Castle", Icon = "castle", Cap = 1, Text = "Your team can hold one more animal." },
            new RelicDef { Name = "Wishing Well", Icon = "hole-round", Income = 2, Text = "Gain 2 extra gold after every battle." },
            new RelicDef { Name = "Burrow", Icon = "tunnel-wide", FreeRerolls = 2, Text = "Your first 2 rerolls in every shop are free." },
            new RelicDef { Name = "Trading Post", Icon = "structure-gates", ItemDiscount = 2, Text = "Items cost 2 gold less." },
            new RelicDef { Name = "Training Ramp", Icon = "ramp-medium", TrainDiscount = 1, Text = "Training costs 1 gold less." },
            new RelicDef { Name = "Healing Spring", Icon = "bump-down-walls", Hearts = 1, Text = "Gain 1 heart right now." },
        };

        /// <summary>Chance of each tier appearing in the shop, by battle number.</summary>
        public static int RollTier(int battle, System.Random rng)
        {
            int t4 = battle < 5 ? 0 : System.Math.Min(24, (battle - 4) * 4);
            int t3 = battle < 3 ? 0 : System.Math.Min(30, (battle - 2) * 7);
            int t2 = System.Math.Min(34, 12 + battle * 6);
            int r = rng.Next(100);
            return r < t4 ? 4 : r < t4 + t3 ? 3 : r < t4 + t3 + t2 ? 2 : 1;
        }

        public static AnimalDef Find(string id) => Animals.First(a => a.Id == id);
        public static List<AnimalDef> OfTier(int tier) => Animals.Where(a => a.Tier == tier).ToList();
    }
}
