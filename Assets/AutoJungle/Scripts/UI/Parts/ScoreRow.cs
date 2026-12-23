using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AutoJungle
{
    /// <summary>What one animal did in the battle: a damage bar, then healing, shield and energy.</summary>
    public class ScoreRow : MonoBehaviour
    {
        [SerializeField] Image picture;
        [SerializeField] RectTransform fill;
        [SerializeField] TMP_Text damage, healed, shield, energy;
        [Tooltip("Opacity of a stat that stayed at zero")] [SerializeField] float zeroAlpha = .3f;

        /// <param name="best">The most damage done by anyone in the battle, which fills the bar.</param>
        public void Set(BattleReport.Line l, float best, Sprite icon)
        {
            picture.sprite = icon; fill.anchorMax = new Vector2(Mathf.Clamp01(l.Damage / best), 1);
            Stat(damage, l.Damage); Stat(healed, l.Healed); Stat(shield, l.Shield); Stat(energy, l.Energy);
        }

        void Stat(TMP_Text t, float v) { bool any = v >= .5f; t.text = any ? $"{v:0}" : "–"; t.alpha = any ? 1 : zeroAlpha; }
    }
}
