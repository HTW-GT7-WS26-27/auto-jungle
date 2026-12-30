using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace AutoJungle
{
    /// <summary>Every timed state a fighter can be in. Debuffs come first, up to <see cref="Statuses.LastDebuff"/>.</summary>
    public enum St
    {
        Poison, Burn, Soaked, Frozen, Stun, Sleep, Slow, Prey, Confused, Rooted, Taunt, Weak,
        Haste, Might, Hidden, Invulnerable, Pollen, Bank, Duel
    }

    /// <summary>One status on one fighter. Inactive while <see cref="T"/> is not above zero.</summary>
    public struct Status
    {
        /// <summary>Seconds left.</summary>
        public float T;
        public int Stacks;
        /// <summary>Strength: damage per second, a fraction of speed or attack, a crit multiplier, depending on the status.</summary>
        public float Amt;
        public Unit Src;
        public bool On => T > 0;
    }

    /// <summary>The words abilities and items share. Each has a colour and a one-line explanation for tooltips.</summary>
    public enum Kw { Poison, Soaked, Frozen, Prey, Sleep, Confused, Rooted, Hidden, Summon, Death, Shield, Stun, Zone, Burn, Taunt, Items }

    public static class Statuses
    {
        public const St LastDebuff = St.Weak;
        public const int Count = (int)St.Duel + 1;
        public static bool IsDebuff(St s) => s <= LastDebuff;
        public static readonly St[] Debuffs = Enumerable.Range(0, (int)LastDebuff + 1).Select(i => (St)i).ToArray();
        /// <summary>Buffs that can be stolen or copied.</summary>
        public static readonly St[] Buffs = { St.Haste, St.Might, St.Pollen };

        /// <summary>Short label and colour shown above a fighter while the status is on. Null for statuses that show no label.</summary>
        public static (string Label, string Hex) Look(St s) => s switch
        {
            St.Poison => ("Poison", "8BD34A"), St.Burn => ("Burn", "FF7A3D"), St.Soaked => ("Soaked", "4FB8FF"), St.Frozen => ("Frozen", "BDEBFF"),
            St.Stun => ("Stun", "FFD54A"), St.Sleep => ("Asleep", "B9A6FF"), St.Slow => ("Slow", "9FB4C8"), St.Prey => ("Prey", "FF5A5A"),
            St.Confused => ("Confused", "FF8AD8"), St.Rooted => ("Rooted", "C49A6C"), St.Taunt => ("Taunted", "FFB070"), St.Weak => ("Weak", "A0A0A0"),
            St.Haste => ("Haste", "FFE08A"), St.Might => ("Might", "FFB347"), St.Hidden => ("Hidden", "D0D0D0"), St.Invulnerable => ("Immune", "FFFFFF"),
            St.Pollen => ("Pollen", "F5D142"), _ => (null, null)
        };

        static readonly Dictionary<Kw, (string Word, string Pattern, string Hex, string Text)> words = new Dictionary<Kw, (string, string, string, string)>
        {
            [Kw.Poison] = ("Poison", "Poison(s|ed)?", "8BD34A", "Stacks. Each stack deals damage every second for 4s; new stacks refresh the time."),
            [Kw.Soaked] = ("Soaked", "Soak(s|ed|ing)?", "4FB8FF", "Moves and attacks 20% slower, and Freezes on it last 50% longer."),
            [Kw.Frozen] = ("Freeze", "(Freez(e|es|ing)|Frozen)", "9ADCF5", "Cannot act. Counts as stunned."),
            [Kw.Prey] = ("Prey", "Prey", "FF5A5A", "Takes 10% more damage. Killing Prey sets off hunting effects."),
            [Kw.Sleep] = ("Sleep", "(Sleep(s|ing)?|Asleep)", "B9A6FF", "Cannot act until hit. The hit that wakes it crits."),
            [Kw.Confused] = ("Confuse", "Confus(e|es|ed)", "FF8AD8", "Attacks its own allies and cannot use its ability."),
            [Kw.Rooted] = ("Root", "Root(s|ed)?", "C49A6C", "Cannot move or leap, but can still attack what is in reach."),
            [Kw.Hidden] = ("Hidden", "(Hidden|Hides?)", "C8C8C8", "Cannot be targeted or hit."),
            [Kw.Summon] = ("Summon", "Summon(s|ed)?", "F2C14E", "A helper made during the fight. It leaves when the fight ends."),
            [Kw.Death] = ("Death", "Death", "D9D9D9", "Some animals grow stronger whenever a fighter falls."),
            [Kw.Shield] = ("Shield", "Shield(s|ed)?", "7EC8FF", "Absorbs damage before health does."),
            [Kw.Stun] = ("Stun", "Stun(s|ned)?", "FFD54A", "Cannot act. Bosses shrug off half of every Stun, Freeze and Sleep."),
            [Kw.Zone] = ("Zone", "Zone", "9CCB6B", "An area on the ground that affects whoever stands in it."),
            [Kw.Burn] = ("Burn", "Burn(s|ing)?", "FF7A3D", "Deals damage every second for 4s and spreads to nearby enemies when its victim falls."),
            [Kw.Taunt] = ("Taunt", "Taunt(s|ed)?", "FFB070", "Forces enemies to attack the taunter."),
            [Kw.Items] = ("Items", "Items", "8FD3FF", "Works with the items its owner or its neighbours hold."),
        };

        public static string Word(Kw k) => words[k].Word;
        public static string Hex(Kw k) => words[k].Hex;

        /// <summary>Colours every keyword in a text. Keywords are written with a capital letter.</summary>
        public static string Highlight(string text)
        {
            foreach (var w in words.Values) text = Regex.Replace(text, $@"\b({w.Pattern})\b", $"<color=#{w.Hex}>$1</color>");
            return text;
        }

        /// <summary>One line per keyword the text mentions, for tooltips.</summary>
        public static string Glossary(string text)
        {
            var found = words.Values.Where(w => Regex.IsMatch(text, $@"\b({w.Pattern})\b"))
                .Select(w => $"<size=85%><color=#{w.Hex}><b>{w.Word}</b></color>: {w.Text}</size>").ToList();
            return string.Join("\n", found);
        }
    }
}
