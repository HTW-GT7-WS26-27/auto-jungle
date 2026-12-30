using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace AutoJungle
{
    /// <summary>One finished run as the run history keeps it: the outcome and the final team, not the battles.</summary>
    [Serializable]
    public class RunRecord
    {
        [Serializable]
        public class Animal { public string Id; public int Star, Train; public List<string> Items = new List<string>(); }

        public string Id, Date;
        /// <summary>True once the battle-12 boss was beaten, even if an endless run went on and was lost later.</summary>
        public bool Won;
        /// <summary>The last battle fought, and how many of all battles were won.</summary>
        public int Battle, Wins, Hearts;
        public List<int> Collections = new List<int>();
        public List<Animal> Team = new List<Animal>();
        public List<string> Relics = new List<string>();

        public DateTime When => DateTime.TryParse(Date, null, System.Globalization.DateTimeStyles.RoundtripKind, out var d) ? d.ToLocalTime() : DateTime.MinValue;
        public bool Endless => Battle > GameData.FinalBattle;
    }

    /// <summary>Keeps the latest finished runs in a JSON file next to the other save data.</summary>
    public static class RunLog
    {
        public const int Keep = 50;

        [Serializable] class Saved { public int Version = 1; public List<RunRecord> Runs = new List<RunRecord>(); }

        static string FilePath => Path.Combine(Application.persistentDataPath, "run-history.json");

        /// <summary>Finished runs, newest first. A missing or damaged file gives an empty list.</summary>
        public static List<RunRecord> Load()
        {
            try
            {
                if (!File.Exists(FilePath)) return new List<RunRecord>();
                return JsonUtility.FromJson<Saved>(File.ReadAllText(FilePath))?.Runs ?? new List<RunRecord>();
            }
            catch (Exception e) { Debug.LogWarning($"AutoJungle: could not read the run history ({e.Message})."); return new List<RunRecord>(); }
        }

        /// <summary>Writes the run as it stands. Passing the id of a run already saved replaces it, which is how an endless run updates its entry.</summary>
        public static RunRecord Save(RunState run, string id = null)
        {
            var record = new RunRecord
            {
                Id = id ?? Guid.NewGuid().ToString("N"),
                Date = DateTime.UtcNow.ToString("o"),
                Won = run.Reports.Any(r => r.Won && r.Battle == GameData.FinalBattle),
                Battle = run.Reports.Count > 0 ? run.Reports[run.Reports.Count - 1].Battle : run.Battle,
                Wins = run.Wins, Hearts = Mathf.Max(0, run.Hearts),
                Collections = run.Collections.Select(t => (int)t).ToList(),
                Team = run.Team.OrderBy(a => a.Slot).Select(a => new RunRecord.Animal { Id = a.Def.Id, Star = a.Star, Train = a.Train, Items = a.Items.Select(i => i.Name).ToList() }).ToList(),
                Relics = run.Relics.Select(r => r.Name).ToList(),
            };
            var runs = Load(); int at = runs.FindIndex(r => r.Id == record.Id);
            if (at >= 0) { record.Date = runs[at].Date; runs[at] = record; } else runs.Insert(0, record);
            if (runs.Count > Keep) runs.RemoveRange(Keep, runs.Count - Keep);
            try
            {
                // Write a copy first so a crash mid-write can't wipe the history.
                var temp = FilePath + ".tmp"; File.WriteAllText(temp, JsonUtility.ToJson(new Saved { Runs = runs }, true));
                if (File.Exists(FilePath)) File.Delete(FilePath);
                File.Move(temp, FilePath);
            }
            catch (Exception e) { Debug.LogWarning($"AutoJungle: could not save the run history ({e.Message})."); }
            return record;
        }
    }
}
