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
        public void Set(Unit u, float best, Sprite icon)
        {
            picture.sprite = icon; fill.anchorMax = new Vector2(Mathf.Clamp01(u.DamageDone / best), 1);
            Stat(damage, u.DamageDone); Stat(healed, u.HealingDone); Stat(shield, u.ShieldDone); Stat(energy, u.EnergyGained);
        }

        void Stat(TMP_Text t, float v) { bool any = v >= .5f; t.text = any ? $"{v:0}" : "–"; t.alpha = any ? 1 : zeroAlpha; }
    }
}
