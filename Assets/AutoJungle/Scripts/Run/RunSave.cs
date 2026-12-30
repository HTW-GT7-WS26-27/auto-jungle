using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace AutoJungle
{
    /// <summary>A suspended run on disk. There is at most one; it is written as the run goes and removed when the run ends.</summary>
    [Serializable]
    public class RunSave
    {
        /// <summary>Where the run stood when it was saved.</summary>
        public enum Stage { Shop, Battle, Result }

        [Serializable] public class Animal { public string Id; public int Star, Train, Slot; public List<string> Items = new List<string>(); }
        [Serializable] public class Enemy { public string Id; public int Star, Train, Cell; public bool Boss; public List<string> Items = new List<string>(); public Mods Extra; }
        [Serializable] public class Line { public string Id; public int Star; public float Damage, Taken, Healed, Shield, Energy; }
        [Serializable] public class Report { public int Battle; public bool Won; public string Enemy; public List<Line> Team = new List<Line>(), Enemies = new List<Line>(); }

        public const int CurrentVersion = 1;
        public int Version = CurrentVersion;
        public string Date;
        public Stage At;
        /// <summary>The battle's seed when saved mid-battle: the fight replays exactly as it went.</summary>
        public int BattleSeed;
        /// <summary>The outcome when saved after a battle, before the next shop or draft.</summary>
        public bool LastWon;
        public int Speed = 1;
        public string LogId;
        public List<bool> History = new List<bool>();

        // ---- the run ----
        public long Rng;
        public List<int> Collections = new List<int>();
        public int Gold, Hearts, Battle, CapLevel, Wins, FreeRerolls;
        public bool Frozen, MustSell;
        public string Hatching;
        public List<Animal> Animals = new List<Animal>();
        public List<string> Bag = new List<string>(), Relics = new List<string>(), Offers = new List<string>(), ItemOffers = new List<string>();
        public List<Enemy> Enemies = new List<Enemy>();
        public List<Report> Reports = new List<Report>();

        // ---- file ----
        static string FilePath => Path.Combine(Application.persistentDataPath, "suspended-run.json");

        public static bool Exists => File.Exists(FilePath);

        /// <summary>The saved run, or null when there is none or it can no longer be read.</summary>
        public static RunSave Load()
        {
            try
            {
                if (!Exists) return null;
                var save = JsonUtility.FromJson<RunSave>(File.ReadAllText(FilePath));
                return save != null && save.Version == CurrentVersion ? save : null;
            }
            catch (Exception e) { Debug.LogWarning($"AutoJungle: could not read the suspended run ({e.Message})."); return null; }
        }

        public void Write()
        {
            try
            {
                Date = DateTime.UtcNow.ToString("o");
                // Write a copy first so a crash mid-write can't leave half a file.
                var temp = FilePath + ".tmp"; File.WriteAllText(temp, JsonUtility.ToJson(this));
                if (File.Exists(FilePath)) File.Delete(FilePath);
                File.Move(temp, FilePath);
            }
            catch (Exception e) { Debug.LogWarning($"AutoJungle: could not save the run ({e.Message})."); }
        }

        public static void Delete() { try { if (Exists) File.Delete(FilePath); } catch (Exception e) { Debug.LogWarning($"AutoJungle: could not remove the suspended run ({e.Message})."); } }

        /// <summary>A one-line description for the title screen.</summary>
        public string Summary
        {
            get
            {
                var names = string.Join(" + ", Collections.Where(c => c >= 0 && c < GameData.CollectionCount).Select(c => GameData.Collections[c].Name));
                return $"Battle {Battle}  ·  {Hearts} {(Hearts == 1 ? "heart" : "hearts")}  ·  {names}";
            }
        }

        // ---- conversion ----
        static List<string> Names(IEnumerable<ItemDef> items) => items.Select(i => i.Name).ToList();
        static Line ToLine(BattleReport.Line l) => new Line { Id = l.Def.Id, Star = l.Star, Damage = l.Damage, Taken = l.Taken, Healed = l.Healed, Shield = l.Shield, Energy = l.Energy };

        public static RunSave From(RunState run) => new RunSave
        {
            Rng = unchecked((long)run.Rng.State),
            Collections = run.Collections.Select(t => (int)t).ToList(),
            Gold = run.Gold, Hearts = run.Hearts, Battle = run.Battle, CapLevel = run.CapLevel, Wins = run.Wins, FreeRerolls = run.FreeRerolls,
            Frozen = run.Frozen, MustSell = run.MustSell, Hatching = run.Hatching?.Id,
            Animals = run.Animals.Select(a => new Animal { Id = a.Def.Id, Star = a.Star, Train = a.Train, Slot = a.Slot, Items = Names(a.Items) }).ToList(),
            Bag = Names(run.Bag), Relics = run.Relics.Select(r => r.Name).ToList(),
            Offers = run.Offers.Select(o => o?.Id ?? "").ToList(), ItemOffers = run.ItemOffers.Select(i => i?.Name ?? "").ToList(),
            Enemies = run.Enemies.Select(e => new Enemy { Id = e.Def.Id, Star = e.Star, Train = e.Train, Cell = e.Cell, Boss = e.Boss, Items = Names(e.Items), Extra = e.Extra }).ToList(),
            Reports = run.Reports.Select(r => new Report { Battle = r.Battle, Won = r.Won, Enemy = r.Enemy, Team = r.Team.Select(ToLine).ToList(), Enemies = r.Enemies.Select(ToLine).ToList() }).ToList(),
        };

        static AnimalDef AnimalOf(string id) => GameData.Animals.FirstOrDefault(a => a.Id == id) ?? throw new InvalidDataException($"unknown animal '{id}'");
        static ItemDef ItemOf(string name) => GameData.Items.FirstOrDefault(i => i.Name == name) ?? throw new InvalidDataException($"unknown item '{name}'");
        static BattleReport.Line FromLine(Line l) => new BattleReport.Line { Def = AnimalOf(l.Id), Star = l.Star, Damage = l.Damage, Taken = l.Taken, Healed = l.Healed, Shield = l.Shield, Energy = l.Energy };

        /// <summary>Rebuilds the run. Throws when the save names content the game no longer has.</summary>
        public RunState Restore()
        {
            var run = new RunState(new RunRandom(unchecked((ulong)Rng), true), Collections.Select(c => (Tribe)c).ToArray())
            {
                Gold = Gold, Hearts = Hearts, Battle = Battle, CapLevel = CapLevel, Wins = Wins, FreeRerolls = FreeRerolls, Frozen = Frozen,
            };
            run.RestoreFlags(MustSell, string.IsNullOrEmpty(Hatching) ? null : AnimalOf(Hatching));
            foreach (var a in Animals) { var o = new OwnedAnimal { Def = AnimalOf(a.Id), Star = a.Star, Train = a.Train, Slot = a.Slot }; o.Items.AddRange(a.Items.Select(ItemOf)); run.Animals.Add(o); }
            run.Bag.AddRange(Bag.Select(ItemOf));
            run.Relics.AddRange(Relics.Select(n => GameData.Relics.FirstOrDefault(r => r.Name == n) ?? throw new InvalidDataException($"unknown relic '{n}'")));
            for (int i = 0; i < run.Offers.Length && i < Offers.Count; i++) run.Offers[i] = Offers[i] == "" ? null : AnimalOf(Offers[i]);
            for (int i = 0; i < run.ItemOffers.Length && i < ItemOffers.Count; i++) run.ItemOffers[i] = ItemOffers[i] == "" ? null : ItemOf(ItemOffers[i]);
            run.Enemies = Enemies.Select(e => new UnitSpec { Def = AnimalOf(e.Id), Star = e.Star, Train = e.Train, Cell = e.Cell, Boss = e.Boss, Items = e.Items.Select(ItemOf).ToList(), Extra = e.Extra ?? new Mods() }).ToList();
            run.Reports.AddRange(Reports.Select(r => new BattleReport { Battle = r.Battle, Won = r.Won, Enemy = r.Enemy, Team = r.Team.Select(FromLine).ToList(), Enemies = r.Enemies.Select(FromLine).ToList() }));
            return run;
        }
    }
}
