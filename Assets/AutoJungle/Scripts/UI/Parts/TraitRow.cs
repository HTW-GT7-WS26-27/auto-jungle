using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AutoJungle
{
    /// <summary>One line of the synergy list: a collection and its perk, or a kind of bond and how many the team has.</summary>
    public class TraitRow : MonoBehaviour
    {
        [SerializeField] Image badge;
        [SerializeField] TMP_Text count, label, steps;
        [SerializeField] CanvasGroup group;
        [SerializeField] TooltipTrigger tip;
        [SerializeField] Color idleBadge;

        public void SetCollection(CollectionDef c, int owned)
        {
            bool on = owned >= GameData.PerkNeeds;
            count.text = owned.ToString(); label.text = c.Name; badge.color = on ? Palette.Trait(GameData.TraitIndex(c.Tribe)) : idleBadge; group.alpha = on ? 1 : .72f;
            steps.text = on ? $"<color=#FFCC00>{c.PerkName}</color>" : $"{owned} / {GameData.PerkNeeds}";
            tip.Set($"{c.Name}: {c.PerkName}", $"{(on ? "<color=#FFCC00>" : "<color=#DCD8F2>")}{c.PerkText}</color>\n\n{string.Join(", ", GameData.Members(c.Tribe).Select(a => a.Name))}");
        }

        public void SetBond(BondDef b, int formed)
        {
            count.text = formed.ToString(); label.text = b.Name; badge.color = Palette.Bond; group.alpha = 1; steps.text = "";
            tip.Set($"{b.Name}: {b.A} + {b.B}", $"<color=#FFCC00>{b.Text}</color>\n\nA {b.A} and a {b.B} side by side on the green form this bond. Each animal can have {GameData.MaxBonds} bonds.");
        }
    }
}
