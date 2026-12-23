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
        // Mythic animals start a little above a two-star tier-4 animal (1.95 x 1.8) and can still be trained.
        static readonly float[] TierScale = { 1f, 1.25f, 1.55f, 1.95f, 4f };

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
            // ---- Homestead: farm animals and pets ----
            A("pig", "Pig", 1, Tribe.Homestead, Role.Guardian, 80, "Mud Bath", "Heals itself for 25% of its max health.",
                new Effect(Fx.HealHp, Who.Self, .25f)),
            A("chick", "Chick", 1, Tribe.Homestead, Role.Ranger, 70, "Egg Barrage", "Pelts 3 random enemies for 160% attack.",
                new Effect(Fx.Damage, Who.RandomEnemies, 1.6f)),
            A("mouse", "Mouse", 1, Tribe.Homestead, Role.Striker, 70, "Nibble Frenzy", "Bites its target for 180% attack and gains 40% attack speed for 3s.",
                new Effect(Fx.Damage, Who.Target, 1.8f), new Effect(Fx.Haste, Who.Self, .4f, 3f)),
            A("dog", "Dog", 2, Tribe.Homestead, Role.Striker, 85, "Pack Howl", "The whole team gains 22% attack for 4s.",
                new Effect(Fx.Might, Who.AllAllies, .22f, 4f)),
            A("cow", "Cow", 2, Tribe.Homestead, Role.Mystic, 70, "Fresh Milk", "Heals the weakest ally for 450% attack.",
                new Effect(Fx.Heal, Who.LowestAlly, 4.5f)),
            A("goat", "Goat", 2, Tribe.Homestead, Role.Guardian, 80, "Headbutt", "Butts enemies around its target for 160% attack, stuns them for 1s and shields itself for 15%.",
                new Effect(Fx.Damage, Who.TargetArea, 1.6f, 0, 1.4f), new Effect(Fx.Stun, Who.TargetArea, 0, 1f, 1.4f), new Effect(Fx.Shield, Who.Self, .15f)),
            A("parrot", "Parrot", 3, Tribe.Homestead, Role.Ranger, 85, "Piercing Squawk", "Hits every enemy for 110% attack and slows by 20%.",
                new Effect(Fx.Damage, Who.AllEnemies, 1.1f), new Effect(Fx.Slow, Who.AllEnemies, .2f, 2.5f)),
            A("hamster", "Hamster", 3, Tribe.Homestead, Role.Mystic, 80, "Seed Stash", "Gives the team 20 energy and heals the weakest ally for 350% attack.",
                new Effect(Fx.Energy, Who.AllAllies, 20), new Effect(Fx.Heal, Who.LowestAlly, 3.5f)),
            A("cat", "Cat", 4, Tribe.Homestead, Role.Striker, 65, "Pounce", "Leaps to the farthest enemy and strikes for 400% attack.",
                new Effect(Fx.Leap, Who.Farthest), new Effect(Fx.Damage, Who.Target, 4f)),
            A("donkey", "Donkey", 4, Tribe.Homestead, Role.Guardian, 90, "Mule Kick", "Kicks nearby enemies for 280% attack, stuns them for 1.3s and heals itself for 18% of its max health.",
                new Effect(Fx.Damage, Who.SelfArea, 2.8f, 0, 2.4f), new Effect(Fx.Stun, Who.SelfArea, 0, 1.3f, 2.4f), new Effect(Fx.HealHp, Who.Self, .18f)),

            // ---- Woodland: creatures of the forest ----
            A("bunny", "Bunny", 1, Tribe.Woodland, Role.Striker, 75, "Thumper", "Stomps around its target for 150% attack and stuns for 1s.",
                new Effect(Fx.Damage, Who.TargetArea, 1.5f, 0, 1.6f), new Effect(Fx.Stun, Who.TargetArea, 0, 1f, 1.6f)),
            A("squirrel", "Squirrel", 1, Tribe.Woodland, Role.Ranger, 70, "Acorn Lob", "Lobs an acorn at the farthest enemy for 220% attack and slows it by 30%.",
                new Effect(Fx.Damage, Who.Farthest, 2.2f), new Effect(Fx.Slow, Who.Farthest, .3f, 3f)),
            A("beetle", "Beetle", 1, Tribe.Woodland, Role.Guardian, 75, "Carapace", "Shields itself for 40% of its max health.",
                new Effect(Fx.Shield, Who.Self, .4f)),
            A("caterpillar", "Caterpillar", 2, Tribe.Woodland, Role.Mystic, 75, "Silk Cocoon", "Wraps the weakest ally in a shield worth 40% of its own max health and hastes it.",
                new Effect(Fx.Shield, Who.LowestAlly, .4f), new Effect(Fx.Haste, Who.LowestAlly, .3f, 4f)),
            A("bee", "Bee", 2, Tribe.Woodland, Role.Ranger, 70, "Venom Sting", "Poisons its target for 550% attack over 4s.",
                new Effect(Fx.Poison, Who.Target, 5.5f, 4f)),
            A("skunk", "Skunk", 2, Tribe.Woodland, Role.Mystic, 80, "Stink Cloud", "Poisons enemies around its target for 300% attack over 4s and slows them by 20%.",
                new Effect(Fx.Poison, Who.TargetArea, 3f, 4f, 1.8f), new Effect(Fx.Slow, Who.TargetArea, .2f, 3f, 1.8f)),
            A("fox", "Fox", 3, Tribe.Woodland, Role.Striker, 70, "Cunning Flurry", "Hits for 260% attack and gains 60% attack speed for 4s.",
                new Effect(Fx.Damage, Who.Target, 2.6f), new Effect(Fx.Haste, Who.Self, .6f, 4f)),
            A("raccoon", "Raccoon", 3, Tribe.Woodland, Role.Guardian, 85, "Trash Fort", "Shields itself and nearby allies for 20% of its max health and taunts nearby enemies.",
                new Effect(Fx.Shield, Who.NearAllies, .2f, 0, 2.6f), new Effect(Fx.Taunt, Who.SelfArea, 0, 2.5f, 4f)),
            A("deer", "Deer", 4, Tribe.Woodland, Role.Mystic, 90, "Forest Blessing", "Heals the team for 260% attack and hastes it by 35% for 4s.",
                new Effect(Fx.Heal, Who.AllAllies, 2.6f), new Effect(Fx.Haste, Who.AllAllies, .35f, 4f)),
            A("eagle", "Eagle", 4, Tribe.Woodland, Role.Ranger, 70, "Sky Dive", "Dives on the farthest enemy for 450% attack and stuns it for 1.5s.",
                new Effect(Fx.Damage, Who.Farthest, 4.5f), new Effect(Fx.Stun, Who.Farthest, 0, 1.5f)),

            // ---- Wilds: savanna and jungle ----
            A("hog", "Warthog", 1, Tribe.Wilds, Role.Guardian, 80, "Boar Rush", "Rams its target for 220% attack and stuns for 1.2s.",
                new Effect(Fx.Damage, Who.Target, 2.2f), new Effect(Fx.Stun, Who.Target, 0, 1.2f)),
            A("monkey", "Monkey", 1, Tribe.Wilds, Role.Ranger, 70, "Banana Toss", "Hits its target for 240% attack and slows it by 35%.",
                new Effect(Fx.Damage, Who.Target, 2.4f), new Effect(Fx.Slow, Who.Target, .35f, 3f)),
            A("zebra", "Zebra", 1, Tribe.Wilds, Role.Striker, 70, "Stripe Kick", "Kicks enemies around its target for 140% attack and slows them by 25%.",
                new Effect(Fx.Damage, Who.TargetArea, 1.4f, 0, 1.6f), new Effect(Fx.Slow, Who.TargetArea, .25f, 3f, 1.6f)),
            A("giraffe", "Giraffe", 2, Tribe.Wilds, Role.Ranger, 75, "Long Reach", "Strikes the farthest enemy for 350% attack.",
                new Effect(Fx.Damage, Who.Farthest, 3.5f)),
            A("koala", "Koala", 2, Tribe.Wilds, Role.Mystic, 85, "Sleepy Haze", "Puts enemies around its target to sleep for 1.6s.",
                new Effect(Fx.Damage, Who.TargetArea, 1.2f, 0, 1.8f), new Effect(Fx.Stun, Who.TargetArea, 0, 1.6f, 1.8f)),
            A("hyena", "Hyena", 2, Tribe.Wilds, Role.Striker, 75, "Cackle", "Hits its target for 260% attack and gains 25% attack for 4s.",
                new Effect(Fx.Damage, Who.Target, 2.6f), new Effect(Fx.Might, Who.Self, .25f, 4f)),
            A("panda", "Panda", 3, Tribe.Wilds, Role.Guardian, 85, "Bamboo Feast", "Heals 22% max health, shields for 18% and taunts nearby enemies.",
                new Effect(Fx.HealHp, Who.Self, .22f), new Effect(Fx.Shield, Who.Self, .18f), new Effect(Fx.Taunt, Who.SelfArea, 0, 2.5f, 4f)),
            A("tiger", "Tiger", 3, Tribe.Wilds, Role.Striker, 70, "Ambush", "Leaps to the farthest enemy and strikes for 330% attack.",
                new Effect(Fx.Leap, Who.Farthest), new Effect(Fx.Damage, Who.Target, 3.3f)),
            A("lion", "Lion", 4, Tribe.Wilds, Role.Striker, 85, "King's Roar", "Hits nearby enemies for 200% attack and gives the team 30% attack for 5s.",
                new Effect(Fx.Damage, Who.SelfArea, 2f, 0, 2.4f), new Effect(Fx.Might, Who.AllAllies, .3f, 5f)),
            A("elephant", "Elephant", 4, Tribe.Wilds, Role.Guardian, 95, "Earthquake", "Shakes nearby enemies for 300% attack, stuns for 1.5s and shields itself for 25%.",
                new Effect(Fx.Damage, Who.SelfArea, 3f, 0, 2.6f), new Effect(Fx.Stun, Who.SelfArea, 0, 1.5f, 2.6f), new Effect(Fx.Shield, Who.Self, .25f)),

            // ---- Water: rivers, seas and ice ----
            A("crab", "Crab", 1, Tribe.Water, Role.Guardian, 85, "Hard Shell", "Shields nearby allies for 16% of its own max health.",
                new Effect(Fx.Shield, Who.NearAllies, .16f, 0, 2.6f)),
            A("beaver", "Beaver", 1, Tribe.Water, Role.Guardian, 80, "Dam Up", "Shields itself for 30% max health and taunts nearby enemies.",
                new Effect(Fx.Shield, Who.Self, .3f), new Effect(Fx.Taunt, Who.SelfArea, 0, 2.5f, 4f)),
            A("mallard", "Mallard", 1, Tribe.Water, Role.Mystic, 70, "Preening", "Heals the weakest ally for 320% attack.",
                new Effect(Fx.Heal, Who.LowestAlly, 3.2f)),
            A("fish", "Clownfish", 2, Tribe.Water, Role.Ranger, 75, "Bubble Burst", "Bursts around its target for 200% attack and slows by 30%.",
                new Effect(Fx.Damage, Who.TargetArea, 2f, 0, 1.8f), new Effect(Fx.Slow, Who.TargetArea, .3f, 3f, 1.8f)),
            A("axolotl", "Axolotl", 2, Tribe.Water, Role.Mystic, 80, "Regrowth", "Heals the whole team for 120% attack.",
                new Effect(Fx.Heal, Who.AllAllies, 1.2f)),
            A("platypus", "Platypus", 2, Tribe.Water, Role.Striker, 75, "Venom Spur", "Hits its target for 200% attack and poisons it for 250% attack over 4s.",
                new Effect(Fx.Damage, Who.Target, 2f), new Effect(Fx.Poison, Who.Target, 2.5f, 4f)),
            A("penguin", "Penguin", 3, Tribe.Water, Role.Mystic, 80, "Snow Slide", "Slows enemies around its target by 50% and gives the team 15 energy.",
                new Effect(Fx.Damage, Who.TargetArea, 2f, 0, 2.2f), new Effect(Fx.Slow, Who.TargetArea, .5f, 3f, 2.2f), new Effect(Fx.Energy, Who.AllAllies, 15)),
            A("tapir", "Tapir", 3, Tribe.Water, Role.Guardian, 85, "Wallow", "Heals itself for 20% of its max health, shields nearby allies for 12% and taunts nearby enemies.",
                new Effect(Fx.HealHp, Who.Self, .2f), new Effect(Fx.Shield, Who.NearAllies, .12f, 0, 2.6f), new Effect(Fx.Taunt, Who.SelfArea, 0, 2.5f, 4f)),
            A("polar", "Polar Bear", 4, Tribe.Water, Role.Striker, 85, "Avalanche", "Crushes enemies around its target for 280% attack and stuns for 1.4s.",
                new Effect(Fx.Damage, Who.TargetArea, 2.8f, 0, 2f), new Effect(Fx.Stun, Who.TargetArea, 0, 1.4f, 2f)),
            A("buffalo", "Buffalo", 4, Tribe.Water, Role.Guardian, 90, "Horn Charge", "Charges enemies around its target for 260% attack, stuns them for 1.3s and shields itself for 20%.",
                new Effect(Fx.Damage, Who.TargetArea, 2.6f, 0, 1.8f), new Effect(Fx.Stun, Who.TargetArea, 0, 1.3f, 1.8f), new Effect(Fx.Shield, Who.Self, .2f)),

            // ---- Mythic: never in the shop, hatched from a Mythic Egg ----
            A("crystal-golem", "Crystal Golem", 5, Tribe.Mythic, Role.Guardian, 100, "Crystal Bulwark", "Shields the whole team for 12% of its own max health and taunts nearby enemies.",
                new Effect(Fx.Shield, Who.AllAllies, .12f), new Effect(Fx.Taunt, Who.SelfArea, 0, 3f, 4f)),
            A("dragon", "Dragon", 5, Tribe.Mythic, Role.Ranger, 100, "Dragonfire", "Breathes fire on every enemy for 150% attack and burns them for 200% attack over 4s.",
                new Effect(Fx.Damage, Who.AllEnemies, 1.5f), new Effect(Fx.Poison, Who.AllEnemies, 2f, 4f)),
            A("unicorn", "Unicorn", 5, Tribe.Mythic, Role.Mystic, 95, "Rainbow Blessing", "Heals the whole team for 200% attack and gives it 25% attack for 5s.",
                new Effect(Fx.Heal, Who.AllAllies, 2f), new Effect(Fx.Might, Who.AllAllies, .25f, 5f)),
            A("yeti", "Yeti", 5, Tribe.Mythic, Role.Striker, 95, "Blizzard", "Smashes nearby enemies for 250% attack, stuns them for 1.5s and slows them by 40%.",
                new Effect(Fx.Damage, Who.SelfArea, 2.5f, 0, 2.6f), new Effect(Fx.Stun, Who.SelfArea, 0, 1.5f, 2.6f), new Effect(Fx.Slow, Who.SelfArea, .4f, 3f, 2.6f)),
            A("jackalope", "Jackalope", 5, Tribe.Mythic, Role.Striker, 80, "Trick Hop", "Leaps to the farthest enemy, strikes for 300% attack and gains 50% attack speed for 4s.",
                new Effect(Fx.Leap, Who.Farthest), new Effect(Fx.Damage, Who.Target, 3f), new Effect(Fx.Haste, Who.Self, .5f, 4f)),
        };

        // ---- collections ----
        public const int CollectionCount = 4, CollectionsPerRun = 2, PerkNeeds = 2, MythicTier = 5;

        public static readonly CollectionDef[] Collections =
        {
            new CollectionDef { Tribe = Tribe.Homestead, Name = "Homestead", Theme = "Farm animals and pets", PerkName = "Well Fed", Perk = new Mods { Hp = .12f } },
            new CollectionDef { Tribe = Tribe.Woodland, Name = "Woodland", Theme = "Creatures of the forest", PerkName = "Bramble", Perk = new Mods { Poison = .2f } },
            new CollectionDef { Tribe = Tribe.Wilds, Name = "Wilds", Theme = "Savanna and jungle", PerkName = "The Hunt", Perk = new Mods { Atk = .1f } },
            new CollectionDef { Tribe = Tribe.Water, Name = "Water", Theme = "Rivers, seas and ice", PerkName = "Tidal Flow", Perk = new Mods { Energy = 15 } },
        };
        public static CollectionDef Collection(Tribe t) => (int)t < CollectionCount ? Collections[(int)t] : null;
        public static IEnumerable<AnimalDef> Members(Tribe t) => Animals.Where(a => a.Tribe == t);
        public static IEnumerable<AnimalDef> Mythics => Animals.Where(a => a.Mythic);
        /// <summary>Every animal that can appear in a shop or an enemy team.</summary>
        public static IEnumerable<AnimalDef> Regular => Animals.Where(a => !a.Mythic);

        // ---- bonds ----
        /// <summary>Most bonds one animal can have. Each animal takes each kind of bond only once.</summary>
        public const int MaxBonds = 2;

        public static readonly BondDef[] Bonds =
        {
            new BondDef { Name = "Cover", A = Role.Guardian, B = Role.Ranger, Text = "The Ranger attacks 20% faster.", ForB = new Mods { Haste = .2f } },
            new BondDef { Name = "Vanguard", A = Role.Guardian, B = Role.Striker, Text = "Both take 10% less damage.", ForA = new Mods { Reduct = .1f }, ForB = new Mods { Reduct = .1f } },
            new BondDef { Name = "Ward", A = Role.Guardian, B = Role.Mystic, Text = "The Mystic's heals and shields also reach the Guardian.", Ward = true },
            new BondDef { Name = "Mark", A = Role.Striker, B = Role.Ranger, Text = "Enemies the Ranger hits take 15% more damage from the Striker for 3s.", Mark = true },
            new BondDef { Name = "Rally", A = Role.Striker, B = Role.Mystic, Text = "The Striker starts with 30 energy.", ForA = new Mods { Energy = 30 } },
            new BondDef { Name = "Focus", A = Role.Ranger, B = Role.Mystic, Text = "The Ranger's ability costs 15% less energy.", ForA = new Mods { Thrift = .15f } },
        };

        /// <summary>The bonds between neighbouring cells of one side's board. Cells are checked front row first, left to right,
        /// each with its right then its rear neighbour, so the result does not depend on the order of <paramref name="team"/>.</summary>
        public static List<Bond> FindBonds(IEnumerable<(int Cell, Role Role)> team)
        {
            var at = new Dictionary<int, Role>();
            foreach (var t in team) if (t.Cell >= 0 && t.Cell < BattleSim.Cells) at[t.Cell] = t.Role;
            var bonds = new List<Bond>();
            bool Free(int cell, BondDef d) => bonds.Count(b => b.Has(cell)) < MaxBonds && !bonds.Any(b => b.Def == d && b.Has(cell));
            for (int c = 0; c < BattleSim.Cells; c++)
            {
                if (!at.TryGetValue(c, out var role)) continue;
                foreach (int n in new[] { c % BattleSim.Cols < BattleSim.Cols - 1 ? c + 1 : -1, c + BattleSim.Cols })
                {
                    if (n < 0 || !at.TryGetValue(n, out var other)) continue;
                    var def = Bonds.FirstOrDefault(b => b.Joins(role, other));
                    if (def != null && Free(c, def) && Free(n, def)) bonds.Add(new Bond(def, c, n));
                }
            }
            return bonds;
        }

        /// <summary>Chip indices: collections (and Mythic) first, then roles. Colours come from <see cref="Palette.Trait"/>.</summary>
        public const int TribeCount = 5;
        public static int TraitIndex(Tribe t) => (int)t;
        public static int TraitIndex(Role r) => TribeCount + (int)r;
        public static string TraitName(int i) => i < TribeCount ? (i < CollectionCount ? Collections[i].Name : "Mythic") : ((Role)(i - TribeCount)).ToString();


        public static readonly ItemDef[] Items =
        {
            new ItemDef { Name = "Fire Pepper", Icon = "pepper", Cost = 4, Mods = new Mods { Atk = .3f } },
            new ItemDef { Name = "Brain Freeze", Icon = "ice-cream", Cost = 4, Mods = new Mods { Power = .45f } },
            new ItemDef { Name = "Wild Mushroom", Icon = "mushroom", Cost = 4, Mods = new Mods { Poison = .45f } },
            new ItemDef { Name = "Espresso", Icon = "cup-coffee", Cost = 4, Mods = new Mods { Haste = .28f } },
            new ItemDef { Name = "Fizzy Soda", Icon = "soda-can", Cost = 3, Mods = new Mods { Energy = 35, EnergyGain = .15f } },
            new ItemDef { Name = "Hearty Ham", Icon = "whole-ham", Cost = 3, Mods = new Mods { Hp = .3f } },
            new ItemDef { Name = "Coconut Shell", Icon = "coconut", Cost = 4, Mods = new Mods { Reduct = .18f } },
            new ItemDef { Name = "Prickly Pineapple", Icon = "pineapple", Cost = 3, Mods = new Mods { Thorns = .3f, Hp = .1f } },
            new ItemDef { Name = "Blood Beet", Icon = "beet", Cost = 5, Mods = new Mods { Lifesteal = .25f } },
            new ItemDef { Name = "Lucky Cherries", Icon = "cherries", Cost = 4, Mods = new Mods { Crit = .3f } },
            new ItemDef { Name = "Phoenix Egg", Icon = "egg", Cost = 6, Mods = new Mods { Revive = .4f } },
            new ItemDef { Name = "Splat Melon", Icon = "watermelon", Cost = 5, Mods = new Mods { Splash = .4f } },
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
        public static List<AnimalDef> OfTier(int tier, IEnumerable<AnimalDef> pool) => pool.Where(a => a.Tier == tier).ToList();
    }
}
