using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AutoJungle
{
    /// <summary>What one animal did in the battle: damage dealt and taken, then healing, shield and energy.</summary>
    public class ScoreRow : MonoBehaviour
    {
        [SerializeField] Image picture;
        [Tooltip("On the picture: names the animal")] [SerializeField] TooltipTrigger tip;
        [SerializeField] TMP_Text damage, taken, healed, shield, energy;
        [Tooltip("Opacity of a stat that stayed at zero")] [SerializeField] float zeroAlpha = .3f;

        public void Set(BattleReport.Line l, Sprite icon)
        {
            picture.sprite = icon; tip.Set(l.Def.Name, "");
            Stat(damage, l.Damage); Stat(taken, l.Taken); Stat(healed, l.Healed); Stat(shield, l.Shield); Stat(energy, l.Energy);
        }

        void Stat(TMP_Text t, float v) { bool any = v >= .5f; t.text = any ? $"{v:0}" : "–"; t.alpha = any ? 1 : zeroAlpha; }
    }
}
