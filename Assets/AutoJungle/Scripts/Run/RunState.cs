using System;
using System.Collections.Generic;
using System.Linq;

namespace AutoJungle
{
    public class OwnedAnimal
    {
        public AnimalDef Def; public int Star = 1, Train;
        public readonly List<ItemDef> Items = new List<ItemDef>();
        /// <summary>Board cell, or <see cref="RunState.BenchBase"/> + bench index.</summary>
        public int Slot;
        public bool OnBoard => Slot < RunState.BenchBase;
        public UnitSpec ToSpec() => new UnitSpec { Def = Def, Star = Star, Train = Train, Cell = Slot, Items = Items, Owner = this };
    }

    /// <summary>One run: economy, shop, team and progress. Pure rules, no scene access.</summary>
    public class RunState
    {
        public const int BenchBase = 100, BenchSize = 7, ShopAnimals = 5, ShopItems = 2, RerollCost = 1;

        public int Gold = GameData.StartGold, Hearts = GameData.StartHearts, Battle = 1, CapLevel, Wins;
        public bool Frozen;
        public int FreeRerolls;
        public readonly List<OwnedAnimal> Animals = new List<OwnedAnimal>();
        public readonly List<ItemDef> Bag = new List<ItemDef>();
        public readonly List<RelicDef> Relics = new List<RelicDef>();
        public readonly AnimalDef[] Offers = new AnimalDef[ShopAnimals];
        public readonly ItemDef[] ItemOffers = new ItemDef[ShopItems];
        public List<UnitSpec> Enemies;
        /// <summary>Stats of every battle fought this run, oldest first.</summary>
        public readonly List<BattleReport> Reports = new List<BattleReport>();
        /// <summary>Raised with the merged animal whenever three copies combine.</summary>
        public event Action<OwnedAnimal> Merged;

        public readonly RunRandom Rng;
        /// <summary>The two collections this run's shop draws from.</summary>
        public readonly Tribe[] Collections;
        /// <summary>Animals the shop can offer.</summary>
        public readonly List<AnimalDef> Pool;
        /// <summary>Set when a Mythic joined with no room for it. Buying, rerolling, training and fighting wait until an animal is sold.</summary>
        public bool MustSell { get; private set; }
        /// <summary>A Mythic waiting to hatch in the next shop, if one was chosen in the draft.</summary>
        public AnimalDef Hatching { get; private set; }

        public RunState(int seed, params Tribe[] collections) : this(new RunRandom(seed), collections) { RollShop(); Enemies = EnemyGen.Make(Battle, Rng); }

        /// <summary>An empty run on a given generator, for <see cref="RunSave.Restore"/> to fill in.</summary>
        public RunState(RunRandom rng, Tribe[] collections)
        {
            Rng = rng;
            Collections = collections.Length > 0 ? collections.Distinct().ToArray() : new[] { Tribe.Homestead, Tribe.Woodland };
            Pool = GameData.Regular.Where(a => Collections.Contains(a.Tribe)).ToList();
        }

        /// <summary>Puts back the state a save holds that the rules otherwise only set themselves.</summary>
        public void RestoreFlags(bool mustSell, AnimalDef hatching) { MustSell = mustSell; Hatching = hatching; }

        // ---- derived values ----
        public int Cap => GameData.StartCap + CapLevel + Relics.Sum(r => r.Cap);
        public int CapCost => CapLevel < GameData.CapCosts.Length ? GameData.CapCosts[CapLevel] : -1;
        public IEnumerable<OwnedAnimal> Team => Animals.Where(a => a.OnBoard);
        public int TeamCount => Team.Count();
        public OwnedAnimal At(int slot) => Animals.FirstOrDefault(a => a.Slot == slot);
        public int ItemCost(ItemDef i) => Math.Max(1, i.Cost - Relics.Sum(r => r.ItemDiscount));
        public int TrainCost(OwnedAnimal a) => a.Train >= GameData.MaxTrain ? -1 : Math.Max(1, 2 + a.Train - Relics.Sum(r => r.TrainDiscount));
        public int SellValue(OwnedAnimal a) => Math.Max(1, a.Def.Tier * (a.Star == 1 ? 1 : a.Star == 2 ? 3 : 9) - (a.Star - 1)) + a.Train;
        public int Interest => Math.Min(3, Gold / 10);
        public Mods TeamMods => Relics.Aggregate(new Mods(), (m, r) => m.Add(r.Team));
        public int[] CollectionCounts => BattleSim.CountCollections(Team.Select(a => a.Def));
        public List<Bond> TeamBonds => BattleSim.BondsOf(Team.Select(a => a.ToSpec()));
        /// <summary>Why nothing can be bought right now, or null.</summary>
        public string Blocked => MustSell ? "No room for everyone: sell an animal first" : null;
        public bool IsBoss => EnemyGen.IsBoss(Battle);
        public int CopiesOf(AnimalDef d, int star) => Animals.Count(a => a.Def == d && a.Star == star);

        /// <summary>Keywords the animals on the green, and their items, create and pay off.</summary>
        public (HashSet<Kw> Feeds, HashSet<Kw> Uses) TeamKeywords()
        {
            var feeds = new HashSet<Kw>(); var uses = new HashSet<Kw>();
            foreach (var a in Team)
            {
                feeds.UnionWith(a.Def.Info.Feeds); uses.UnionWith(a.Def.Info.Uses);
                foreach (var i in a.Items) { feeds.UnionWith(i.Feeds); uses.UnionWith(i.Uses); }
            }
            return (feeds, uses);
        }

        /// <summary>The keywords something would share with the team: what it pays off that the team creates, and what it creates that the team pays off.</summary>
        public List<Kw> SharedKeywords(Kw[] feeds, Kw[] uses)
        {
            var (f, u) = TeamKeywords();
            return uses.Where(f.Contains).Concat(feeds.Where(u.Contains)).Distinct().ToList();
        }

        // ---- shop ----
        void RollShop()
        {
            for (int i = 0; i < Offers.Length; i++)
            {
                var pool = GameData.OfTier(GameData.RollTier(Battle, Rng), Pool);
                Offers[i] = pool[Rng.Next(pool.Count)];
            }
            for (int i = 0; i < ItemOffers.Length; i++) ItemOffers[i] = GameData.Items[Rng.Next(GameData.Items.Length)];
        }

        public bool Reroll()
        {
            if (MustSell) return false;
            if (FreeRerolls > 0) FreeRerolls--;
            else if (Gold >= RerollCost) Gold -= RerollCost;
            else return false;
            Frozen = false; RollShop(); return true;
        }

        /// <summary>Why an offer can't be bought, or null when it can.</summary>
        public string WhyNotBuy(int i)
        {
            var d = Offers[i];
            if (d == null) return "Sold out";
            if (MustSell) return Blocked;
            if (Gold < d.Tier) return "Not enough gold";
            if (FreeSlot(d) < 0 && CopiesOf(d, 1) < 2) return "No room: sell an animal first";
            return null;
        }

        public OwnedAnimal Buy(int i)
        {
            return WhyNotBuy(i) != null ? null : Add(i, FreeSlot(Offers[i]));
        }

        OwnedAnimal Add(int i, int slot)
        {
            var a = new OwnedAnimal { Def = Offers[i], Slot = slot };
            Gold -= a.Def.Tier; Offers[i] = null;
            Animals.Add(a);
            return TryMerge(a) ?? a;
        }

        /// <summary>Why an offer can't be bought straight into a slot, or null when it can.</summary>
        public string WhyNotBuyInto(int i, int slot)
        {
            var why = WhyNotBuy(i); if (why != null || CopiesOf(Offers[i], 1) >= 2) return why;
            if (slot >= BenchBase) return FreeBench(slot) < 0 ? "The bench is full" : null;
            return At(slot) == null && TeamCount >= Cap ? $"Your team is full ({Cap}). Use the bench, or drop it on an animal to swap" : null;
        }

        /// <summary>Buys an offer into a slot. On the green it takes the place of whoever is there, who moves to a free one.
        /// On the bench it takes the nearest free place.</summary>
        public OwnedAnimal BuyInto(int i, int slot)
        {
            if (WhyNotBuyInto(i, slot) != null) return null;
            if (CopiesOf(Offers[i], 1) >= 2)
            {
                // The third copy merges at once. It only needs a place of its own when one is free.
                bool free = At(slot) == null && (slot >= BenchBase || TeamCount < Cap); return Add(i, free ? slot : -1);
            }
            if (slot >= BenchBase) slot = FreeBench(slot);
            else { var other = At(slot); if (other != null) other.Slot = FreeSlot(other.Def); }
            return Add(i, slot);
        }

        /// <summary>Why shop item i cannot be bought now, or null. Pass an animal to check it has room too.</summary>
        public string WhyNotBuyItem(int i, OwnedAnimal onto = null)
        {
            var item = ItemOffers[i];
            if (item == null) return "Sold out";
            if (MustSell) return Blocked;
            if (Gold < ItemCost(item)) return "Not enough gold";
            if (onto != null && onto.Items.Count >= GameData.ItemSlots(onto.Def)) return "That animal has no free item slot";
            return null;
        }

        /// <summary>Buys shop item i straight onto an animal.</summary>
        public bool BuyItem(int i, OwnedAnimal onto)
        {
            if (onto == null || !Animals.Contains(onto) || WhyNotBuyItem(i, onto) != null) return false;
            var item = ItemOffers[i]; Gold -= ItemCost(item); onto.Items.Add(item); ItemOffers[i] = null; return true;
        }

        public bool ExpandCap()
        {
            if (MustSell || CapCost < 0 || Gold < CapCost) return false;
            Gold -= CapCost; CapLevel++; return true;
        }

        public bool Train(OwnedAnimal a)
        {
            int c = TrainCost(a);
            if (MustSell || c < 0 || Gold < c) return false;
            Gold -= c; a.Train++; return true;
        }

        public void Sell(OwnedAnimal a)
        {
            if (!Animals.Remove(a)) return;
            Gold += SellValue(a); Bag.AddRange(a.Items);
            if (!MustSell) return;
            // The sale made room: anyone over the team limit moves to the free bench place.
            MustSell = false;
            foreach (var extra in Team.Reverse().Take(Math.Max(0, TeamCount - Cap)).ToList()) extra.Slot = FreeBench(BenchBase);
        }

        public bool Equip(ItemDef item, OwnedAnimal a)
        {
            if (a.Items.Count >= GameData.ItemSlots(a.Def) || !Bag.Remove(item)) return false;
            a.Items.Add(item); return true;
        }

        // ---- team ----
        int FreeSlot(AnimalDef d)
        {
            if (TeamCount < Cap)
            {
                // Sturdy animals start in front, ranged ones at the back, filling from the middle.
                int row = d.Role == Role.Guardian ? 0 : d.Role == Role.Striker ? 1 : 2;
                foreach (int r in new[] { row, 1, 2, 0 })
                    foreach (int c in new[] { 2, 3, 1, 4, 0, 5 })
                        if (At(r * BattleSim.Cols + c) == null) return r * BattleSim.Cols + c;
            }
            for (int b = 0; b < BenchSize; b++) if (At(BenchBase + b) == null) return BenchBase + b;
            return -1;
        }

        /// <summary>The free bench place nearest to a slot, or -1.</summary>
        int FreeBench(int near) => Enumerable.Range(BenchBase, BenchSize).Where(b => At(b) == null).OrderBy(b => Math.Abs(b - near)).DefaultIfEmpty(-1).First();

        /// <summary>Moves an animal, swapping with whoever is there. False when the team is full.</summary>
        public bool Move(OwnedAnimal a, int slot)
        {
            var other = At(slot);
            if (other == a) return true;
            if (slot < BenchBase && !a.OnBoard && other == null && TeamCount >= Cap) return false;
            if (other != null) other.Slot = a.Slot;
            a.Slot = slot; return true;
        }

        OwnedAnimal TryMerge(OwnedAnimal a)
        {
            if (a.Star >= 3) return null;
            var same = Animals.Where(o => o.Def == a.Def && o.Star == a.Star).OrderByDescending(o => o.OnBoard && o.Slot >= 0).ThenByDescending(o => o.Train).ToList();
            if (same.Count < 3) return null;
            var keep = same[0]; keep.Star++;
            foreach (var o in same.Skip(1).Take(2))
            {
                Animals.Remove(o); keep.Train = Math.Max(keep.Train, o.Train);
                foreach (var it in o.Items) { if (keep.Items.Count < GameData.ItemSlots(keep.Def)) keep.Items.Add(it); else Bag.Add(it); }
            }
            var further = TryMerge(keep);
            if (further == null) Merged?.Invoke(keep);
            return further ?? keep;
        }

        // ---- battles ----
        public BattleSim StartBattle() => StartBattle(Rng.Next());
        /// <summary>Starts the battle with a given seed: the same team, enemies and seed always fight the same way.</summary>
        public BattleSim StartBattle(int seed) => new BattleSim(Team.Select(a => a.ToSpec()).ToList(), Enemies, TeamMods, seed, Gold);

        public struct Payout { public int Base, Win, Interest, Relics; public int Total => Base + Win + Interest + Relics; }

        public Payout PayoutFor(bool won) => new Payout
        { Base = 5 + Math.Min(4, Battle / 2), Win = won ? (IsBoss ? 4 : 2) : 0, Interest = Interest, Relics = Relics.Sum(r => r.Income) };

        /// <summary>Applies the result and pays out. Does not open the next shop.</summary>
        public void FinishBattle(bool won)
        {
            Gold += PayoutFor(won).Total;
            if (won) Wins++; else Hearts--;
        }

        public bool DraftDue(bool won) => won && Battle % 2 == 0;
        /// <summary>Beating a boss adds a Mythic Egg to the draft, while there are Mythic animals left to find.</summary>
        public bool EggDue(bool won) => won && IsBoss && Hatching == null && MythicsLeft.Any();
        IEnumerable<AnimalDef> MythicsLeft => GameData.Mythics.Where(m => Animals.All(a => a.Def != m));

        /// <summary>Takes the egg: a random Mythic you don't own hatches when the next shop opens.</summary>
        public void TakeEgg() { var left = MythicsLeft.ToList(); if (left.Count > 0) Hatching = left[Rng.Next(left.Count)]; }

        /// <summary>Hatches the waiting Mythic onto the team, the bench, or, with both full, any free cell of the green;
        /// in that last case an animal must be sold before the next purchase or battle.</summary>
        public OwnedAnimal Hatch()
        {
            if (Hatching == null) return null;
            var d = Hatching; Hatching = null; int slot = FreeSlot(d);
            if (slot < 0) { slot = Enumerable.Range(0, BattleSim.Cells).First(c => At(c) == null); MustSell = true; }
            var a = new OwnedAnimal { Def = d, Slot = slot }; Animals.Add(a); return a;
        }

        public List<RelicDef> DraftChoices() =>
            GameData.Relics.Where(r => !Relics.Contains(r)).OrderBy(_ => Rng.Next()).Take(3).ToList();

        public void TakeRelic(RelicDef r) { Relics.Add(r); Hearts += r.Hearts; }

        /// <summary>The next battle is always harder, even after a loss; only the final boss has to be beaten to move on.</summary>
        public void NextShop(bool won)
        {
            if (won || Battle != GameData.FinalBattle) Battle++;
            Enemies = EnemyGen.Make(Battle, Rng);
            FreeRerolls = Relics.Sum(r => r.FreeRerolls);
            if (!Frozen) RollShop();
            else { var cheap = GameData.OfTier(1, Pool); for (int i = 0; i < Offers.Length; i++) Offers[i] ??= cheap[Rng.Next(cheap.Count)]; }
            Frozen = false;
        }
    }
}
