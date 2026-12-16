using System.Collections.Generic;
using System.Linq;

namespace AutoJungle
{
    /// <summary>One game sound: the pack clips it picks from at random, and how it is played.</summary>
    public class Cue
    {
        public readonly string[] Clips; public readonly float Volume, Vary; public readonly bool Jingle;
        public Cue(float volume, float vary, bool jingle, params string[] clips) { Clips = clips; Volume = volume; Vary = vary; Jingle = jingle; }
    }

    /// <summary>Which Kenney clips the game uses, by file name. After a change here run AutoJungle > Rebuild Catalog.</summary>
    public static class Sounds
    {
        static Cue One(float volume, params string[] clips) => new Cue(volume, .06f, false, clips);
        static Cue Jingle(string clip, float volume = .7f) => new Cue(volume, 0, true, clip);
        /// <summary>The impact pack has five takes of every sound.</summary>
        static Cue Impact(float volume, string name) => new Cue(volume, .08f, false, Enumerable.Range(0, 5).Select(i => $"{name}_00{i}").ToArray());

        public static readonly Dictionary<string, Cue> All = new Dictionary<string, Cue>
        {
            // interface
            { "click", One(.5f, "select_002") }, { "deny", One(.55f, "error_006") }, { "buy", One(.5f, "confirmation_001") }, { "sell", One(.45f, "minimize_009") },
            { "reroll", One(.5f, "scratch_004") }, { "freeze", Impact(.55f, "impactGlass_light") }, { "pick", One(.45f, "select_007") }, { "place", Impact(.5f, "impactSoft_medium") },
            { "train", One(.5f, "maximize_009") }, { "equip", Impact(.5f, "impactMetal_light") }, { "pause", One(.8f, "open_003") }, { "resume", One(.8f, "close_003") },
            // battle
            { "hit", Impact(.4f, "impactPunch_medium") }, { "crit", Impact(.65f, "impactPunch_heavy") }, { "shoot", Impact(.3f, "impactWood_light") }, { "step", Impact(.35f, "footstep_grass") },
            { "cast", One(.35f, "maximize_007") }, { "area", Impact(.6f, "impactSoft_heavy") }, { "leap", One(.4f, "pluck_002") }, { "dodge", One(.6f, "scratch_003") },
            { "heal", One(.45f, "glass_001") }, { "shield", Impact(.3f, "impactPlate_light") }, { "buff", One(.35f, "question_004") }, { "stun", Impact(.5f, "impactBell_heavy") },
            { "death", One(.55f, "minimize_006") }, { "revive", One(.5f, "confirmation_004") },
            // jingles: rising ones for good news, falling ones for bad
            { "start", Jingle("jingles_PIZZI08") }, { "fight", Jingle("jingles_PIZZI16") }, { "boss", Jingle("jingles_STEEL03") }, { "merge", Jingle("jingles_PIZZI15") },
            { "relic", Jingle("jingles_STEEL16") }, { "win", Jingle("jingles_STEEL10") }, { "lose", Jingle("jingles_STEEL07") }, { "gameover", Jingle("jingles_STEEL14") }, { "champion", Jingle("jingles_STEEL02") },
        };
    }
}
