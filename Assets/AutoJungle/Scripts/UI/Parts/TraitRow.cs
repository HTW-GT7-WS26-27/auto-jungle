using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AutoJungle
{
    /// <summary>One line of the synergy list.</summary>
    public class TraitRow : MonoBehaviour
    {
        [SerializeField] Image badge;
        [SerializeField] TMP_Text count, label, steps;
        [SerializeField] CanvasGroup group;
        [SerializeField] TooltipTrigger tip;
        [SerializeField] Color idleBadge;

        public void Set(int trait, int owned)
        {
            var def = GameData.Traits[trait]; int level = def.LevelFor(owned); bool on = level >= 0;
            count.text = owned.ToString(); label.text = def.Name; badge.color = on ? Palette.Trait(trait) : idleBadge; group.alpha = on ? 1 : .72f;
            steps.text = string.Join(" / ", def.Steps.Select((s, i) => i == level ? $"<color=#FFCC00>{s}</color>" : s.ToString()));
            tip.Set(def.Name, Describe(trait, level));
        }

        static string Describe(int trait, int level)
        {
            var def = GameData.Traits[trait];
            var lines = def.Steps.Select((s, i) => (i == level ? "<color=#FFCC00>" : "<color=#DCD8F2>") + $"{s} different: {def.Bonus[i].Describe()}</color>");
            var members = GameData.Animals.Where(a => GameData.TraitIndex(a.Tribe) == trait || GameData.TraitIndex(a.Role) == trait).Select(a => a.Name);
            return $"{(def.TeamWide ? "Whole team" : def.Name + " animals")}\n{string.Join("\n", lines)}\n\n{string.Join(", ", members)}";
        }
    }
}
