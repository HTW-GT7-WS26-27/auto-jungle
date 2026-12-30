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

        static AnimalDef A(string id, string name, int tier, Tribe tribe, Role role, float energy, float hp = 1, float atk = 1)
        {
            var s = RoleStats[(int)role]; float k = TierScale[tier - 1];
            return new AnimalDef
            {
                Id = id, Name = name, Tier = tier, Tribe = tribe, Role = role, EnergyCost = energy,
                Hp = s[0] * k * hp, Atk = s[1] * k * atk, Interval = s[2], Range = s[3], Speed = s[4]
            };
        }

        /// <summary>Every animal. What each one does is in <see cref="Abilities"/>, under its id.</summary>
        public static readonly AnimalDef[] Animals =
        {
            // ---- Homestead: brood and care ----
            A("pig", "Pig", 1, Tribe.Homestead, Role.Guardian, 80),
            A("chick", "Chick", 1, Tribe.Homestead, Role.Ranger, 75),
            A("mouse", "Mouse", 1, Tribe.Homestead, Role.Striker, 0, 1, 1.1f),
            A("dog", "Dog", 2, Tribe.Homestead, Role.Striker, 80),
            A("cow", "Cow", 2, Tribe.Homestead, Role.Mystic, 70),
            A("goat", "Goat", 2, Tribe.Homestead, Role.Guardian, 75),
            A("parrot", "Parrot", 3, Tribe.Homestead, Role.Ranger, 80),
            A("hamster", "Hamster", 3, Tribe.Homestead, Role.Mystic, 70),
            A("cat", "Cat", 4, Tribe.Homestead, Role.Striker, 70),
            A("donkey", "Donkey", 4, Tribe.Homestead, Role.Guardian, 0, 1.25f, 1.15f),

            // ---- Woodland: venom and renewal ----
            A("bunny", "Bunny", 1, Tribe.Woodland, Role.Striker, 70),
            A("squirrel", "Squirrel", 1, Tribe.Woodland, Role.Ranger, 70),
            A("beetle", "Beetle", 1, Tribe.Woodland, Role.Guardian, 75),
            A("caterpillar", "Caterpillar", 2, Tribe.Woodland, Role.Mystic, 75),
            A("bee", "Bee", 2, Tribe.Woodland, Role.Ranger, 70),
            A("skunk", "Skunk", 2, Tribe.Woodland, Role.Mystic, 75),
            A("fox", "Fox", 3, Tribe.Woodland, Role.Striker, 70),
            A("raccoon", "Raccoon", 3, Tribe.Woodland, Role.Guardian, 80),
            A("deer", "Deer", 4, Tribe.Woodland, Role.Mystic, 90),
            A("eagle", "Eagle", 4, Tribe.Woodland, Role.Ranger, 70),

            // ---- Wilds: the hunt ----
            A("hog", "Warthog", 1, Tribe.Wilds, Role.Guardian, 0, 1.1f),
            A("monkey", "Monkey", 1, Tribe.Wilds, Role.Ranger, 70),
            A("zebra", "Zebra", 1, Tribe.Wilds, Role.Striker, 75),
            A("giraffe", "Giraffe", 2, Tribe.Wilds, Role.Ranger, 0, 1.1f, 1.1f),
            A("koala", "Koala", 2, Tribe.Wilds, Role.Mystic, 85),
            A("hyena", "Hyena", 2, Tribe.Wilds, Role.Striker, 80),
            A("panda", "Panda", 3, Tribe.Wilds, Role.Guardian, 85),
            A("tiger", "Tiger", 3, Tribe.Wilds, Role.Striker, 75),
            A("lion", "Lion", 4, Tribe.Wilds, Role.Striker, 85),
            A("elephant", "Elephant", 4, Tribe.Wilds, Role.Guardian, 90),

            // ---- Water: tide and ice ----
            A("crab", "Crab", 1, Tribe.Water, Role.Guardian, 75),
            A("beaver", "Beaver", 1, Tribe.Water, Role.Guardian, 80),
            A("mallard", "Mallard", 1, Tribe.Water, Role.Mystic, 70),
            A("fish", "Clownfish", 2, Tribe.Water, Role.Ranger, 0),
            A("axolotl", "Axolotl", 2, Tribe.Water, Role.Mystic, 0, 1, 1.2f),
            A("platypus", "Platypus", 2, Tribe.Water, Role.Striker, 75),
            A("penguin", "Penguin", 3, Tribe.Water, Role.Mystic, 85),
            A("tapir", "Tapir", 3, Tribe.Water, Role.Guardian, 85),
            A("polar", "Polar Bear", 4, Tribe.Water, Role.Striker, 80),
            A("buffalo", "Buffalo", 4, Tribe.Water, Role.Guardian, 90),

            // ---- Mythic: never in the shop, hatched from a Mythic Egg ----
            A("crystal-golem", "Crystal Golem", 5, Tribe.Mythic, Role.Guardian, 100),
            A("dragon", "Dragon", 5, Tribe.Mythic, Role.Ranger, 100),
            A("unicorn", "Unicorn", 5, Tribe.Mythic, Role.Mystic, 95),
            A("yeti", "Yeti", 5, Tribe.Mythic, Role.Striker, 95),
            A("jackalope", "Jackalope", 5, Tribe.Mythic, Role.Striker, 80),
        };

        // ---- summons: made during fights, never bought ----
        /// <summary>Laid by a Chick; hatches into a <see cref="Chickling"/>.</summary>
        public static readonly AnimalDef Egg = new AnimalDef
        { Id = "egg", Name = "Egg", ModelName = "summon-egg", Summon = true, Fixed = true, Tier = 1, Tribe = Tribe.Homestead, Role = Role.Guardian, Interval = 1, Range = 0, Speed = 0 };
        /// <summary>What a Phoenix Egg leaves behind. It never hatches; its holder revives from it.</summary>
        public static readonly AnimalDef PhoenixEgg = new AnimalDef
        { Id = "phoenix-egg", Name = "Phoenix Egg", ModelName = "summon-egg", Summon = true, Fixed = true, Tier = 1, Tribe = Tribe.Mythic, Role = Role.Guardian, Interval = 1, Range = 0, Speed = 0 };
        public static readonly AnimalDef Chickling = new AnimalDef
        { Id = "chickling", Name = "Chickling", ModelName = "animal-chick", Summon = true, Tier = 1, Tribe = Tribe.Homestead, Role = Role.Ranger, EnergyCost = 90, Interval = 1, Range = 4.5f, Speed = 2.6f };
        /// <summary>Built by a Beaver.</summary>
        public static readonly AnimalDef Dam = new AnimalDef
        { Id = "dam", Name = "Dam", ModelName = "summon-dam", Summon = true, Fixed = true, Tier = 1, Tribe = Tribe.Water, Role = Role.Guardian, Interval = 1, Range = 0, Speed = 0 };
        public static readonly AnimalDef[] Summons = { Egg, PhoenixEgg, Chickling, Dam };

        /// <summary>How many items an animal can hold. The Donkey carries one more.</summary>
        public static int ItemSlots(AnimalDef d) => d.Id == "donkey" ? MaxItems + 1 : MaxItems;

        // ---- collections ----
        public const int CollectionCount = 4, CollectionsPerRun = 2, PerkNeeds = 2, MythicTier = 5;

        public static readonly CollectionDef[] Collections =
        {
            // The keyword part of each perk is applied by BattleSim (see BattleSim.Perk); Perk holds the plain bonus, if any.
            new CollectionDef { Tribe = Tribe.Homestead, Name = "Homestead", Theme = "Brood and care: summons, falling allies, items", PerkName = "Well Fed",
                PerkEffect = "summons get 50% more health and attack, and the whole team 8% more health.", Perk = new Mods { Hp = .08f } },
            new CollectionDef { Tribe = Tribe.Woodland, Name = "Woodland", Theme = "Venom and renewal: Poison and revivals", PerkName = "Bramble",
                PerkEffect = "every Poison the team applies adds 1 more stack." },
            new CollectionDef { Tribe = Tribe.Wilds, Name = "Wilds", Theme = "The hunt: Prey, kills and momentum", PerkName = "The Hunt",
                PerkEffect = "Prey takes 15% more damage from the team." },
            new CollectionDef { Tribe = Tribe.Water, Name = "Water", Theme = "Tide and ice: Soak, Freeze and position", PerkName = "Tidal Flow",
                PerkEffect = "Soaks the team applies last twice as long." },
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
        /// each with its right then its rear neighbour, so the result does not depend on the order of <paramref name="team"/>.
        /// <paramref name="team"/> gives each animal's cell, role and, for a Platypus, its star level (0 for everyone else):
        /// a Platypus plays whatever role makes a bond, and at three stars bonds with every neighbour.</summary>
        public static List<Bond> FindBonds(IEnumerable<(int Cell, Role Role, int Odd)> team)
        {
            var at = new Dictionary<int, (Role Role, int Odd)>();
            foreach (var t in team) if (t.Cell >= 0 && t.Cell < BattleSim.Cells) at[t.Cell] = (t.Role, t.Odd);
            var bonds = new List<Bond>();
            bool Free(int cell, BondDef d)
            {
                bool wild = at[cell].Odd >= 3;
                return bonds.Count(b => b.Has(cell)) < (wild ? 4 : MaxBonds) && (wild || !bonds.Any(b => b.Def == d && b.Has(cell)));
            }
            for (int c = 0; c < BattleSim.Cells; c++)
            {
                if (!at.ContainsKey(c)) continue;
                foreach (int n in new[] { c % BattleSim.Cols < BattleSim.Cols - 1 ? c + 1 : -1, c + BattleSim.Cols })
                {
                    if (n < 0 || !at.ContainsKey(n)) continue;
                    var (rc, rn) = Roles(at[c], at[n]);
                    var def = Bonds.FirstOrDefault(b => b.Joins(rc, rn));
                    if (def == null || !Free(c, def) || !Free(n, def)) continue;
                    bonds.Add(rc == def.A ? new Bond(def, c, n) : new Bond(def, n, c));
                }
            }
            return bonds;
        }

        /// <summary>The roles two neighbours play in a bond. A Platypus keeps its own role when it can, otherwise takes the first that bonds.</summary>
        static (Role, Role) Roles((Role Role, int Odd) a, (Role Role, int Odd) b)
        {
            if (a.Odd > 0 && b.Odd == 0) return (a.Role != b.Role ? a.Role : Others(b.Role), b.Role);
            if (b.Odd > 0 && a.Odd == 0) return (a.Role, b.Role != a.Role ? b.Role : Others(a.Role));
            return (a.Role, b.Role);
        }
        static Role Others(Role r) => r == Role.Guardian ? Role.Ranger : Role.Guardian;

        /// <summary>Chip indices: collections (and Mythic) first, then roles. Colours come from <see cref="Palette.Trait"/>.</summary>
        public const int TribeCount = 5;
        public static int TraitIndex(Tribe t) => (int)t;
        public static int TraitIndex(Role r) => TribeCount + (int)r;
        public static string TraitName(int i) => i < TribeCount ? (i < CollectionCount ? Collections[i].Name : "Mythic") : ((Role)(i - TribeCount)).ToString();


        // Items keep their names across versions: saved runs refer to them by name.
        public static readonly ItemDef[] Items =
        {
            // Plain stats.
            new ItemDef { Name = "Fire Pepper", Icon = "pepper", Cost = 4, Mods = new Mods { Atk = .3f } },
            new ItemDef { Name = "Hearty Ham", Icon = "whole-ham", Cost = 3, Mods = new Mods { Hp = .3f } },
            new ItemDef { Name = "Espresso", Icon = "cup-coffee", Cost = 4, Mods = new Mods { Haste = .28f } },
            new ItemDef { Name = "Fizzy Soda", Icon = "soda-can", Cost = 3, Mods = new Mods { Energy = 35, EnergyGain = .15f } },
            new ItemDef { Name = "Coconut Shell", Icon = "coconut", Cost = 4, Mods = new Mods { Reduct = .18f } },
            new ItemDef { Name = "Lucky Cherries", Icon = "cherries", Cost = 4, Mods = new Mods { Crit = .3f } },
            // Keywords: each one either feeds a keyword or pays it off.
            new ItemDef { Name = "Wild Mushroom", Short = "Attacks add 1 Poison", Icon = "mushroom", Cost = 4, Mods = new Mods { PoisonHit = 1 }, Text = "Attacks add 1 Poison.", Feeds = new[] { Kw.Poison } },
            new ItemDef { Name = "Rotten Apple", Short = "+50% damage to Poisoned", Icon = "apple-half", Cost = 4, Mods = new Mods { VsPoisoned = .5f }, Text = "Attacks deal 50% more damage to Poisoned enemies.", Uses = new[] { Kw.Poison } },
            new ItemDef { Name = "Water Bottle", Short = "Every 3rd attack Soaks", Icon = "soda-bottle", Cost = 3, Mods = new Mods { SoakHit = 1f / 3 }, Text = "Every third attack Soaks for 4s.", Feeds = new[] { Kw.Soaked } },
            new ItemDef { Name = "Brain Freeze", Short = "Longer Freezes; Freezes the first Soaked", Icon = "ice-cream", Cost = 4, Mods = new Mods { FreezeLong = .5f }, Text = "Freezes the holder applies last 50% longer, and the first Soaked enemy it hits each fight Freezes.",
                Feeds = new[] { Kw.Frozen }, Uses = new[] { Kw.Soaked, Kw.Frozen } },
            new ItemDef { Name = "Hunter's Jerky", Short = "Heal and energy from Prey", Icon = "meat-cooked", Cost = 4, Mods = new Mods { PreyLeech = .3f }, Text = "Attacks on Prey heal for 30% of the damage, and killing Prey gives 25 energy.", Uses = new[] { Kw.Prey } },
            new ItemDef { Name = "Lullaby Tea", Short = "Crits Stunned and Frozen", Icon = "cup-tea", Cost = 4, Mods = new Mods { LullCrit = 1 }, Text = "Attacks on Stunned or Frozen enemies always crit.", Uses = new[] { Kw.Stun, Kw.Frozen, Kw.Sleep } },
            new ItemDef { Name = "Prickly Pineapple", Short = "Thorns that Poison", Icon = "pineapple", Cost = 3, Mods = new Mods { Thorns = .3f, Hp = .1f, ThornPoison = 1 }, Text = "+10% health. Reflects 30% of attack damage, and melee attackers gain 1 Poison.",
                Feeds = new[] { Kw.Poison }, Uses = new[] { Kw.Taunt } },
            new ItemDef { Name = "Phoenix Egg", Short = "Revive from an egg", Icon = "egg", Cost = 6, Mods = new Mods { Phoenix = .4f }, Text = "The first time the holder falls, it leaves an egg; if the egg survives 3s, the holder comes back with 40% health.",
                Feeds = new[] { Kw.Death } },
            new ItemDef { Name = "Nest Muffin", Short = "Stronger Summons", Icon = "muffin", Cost = 4, Mods = new Mods { Nest = .3f }, Text = "Summons the holder makes copy its items and get 30% more health and attack.", Uses = new[] { Kw.Summon } },
            new ItemDef { Name = "Blood Beet", Short = "20% lifesteal, x2 in Zones", Icon = "beet", Cost = 5, Mods = new Mods { Lifesteal = .2f, ZoneLeech = 1 }, Text = "20% lifesteal, doubled while standing in an allied Zone.", Uses = new[] { Kw.Zone } },
            new ItemDef { Name = "Splat Melon", Short = "Splash spreads debuffs", Icon = "watermelon", Cost = 5, Mods = new Mods { Splash = .4f, SplashCopy = 1 }, Text = "Attacks splash for 40% damage, and pass the target's debuffs on to the splashed enemies.",
                Uses = new[] { Kw.Poison, Kw.Soaked, Kw.Frozen, Kw.Stun, Kw.Sleep, Kw.Rooted, Kw.Burn } },
            new ItemDef { Name = "Party Donut", Short = "Ally falls: energy, attack", Icon = "donut-sprinkles", Cost = 4, Mods = new Mods { DeathFury = 20 }, Text = "Whenever an ally falls, gains 20 energy and 10% attack for the rest of the fight.", Uses = new[] { Kw.Death } },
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
