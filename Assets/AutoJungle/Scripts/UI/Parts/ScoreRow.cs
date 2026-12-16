using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AutoJungle
{
    /// <summary>What one animal did in the battle.</summary>
    public class ScoreRow : MonoBehaviour
    {
        [SerializeField] Image picture;
        [SerializeField] RectTransform fill;
        [SerializeField] TMP_Text text;

        public void Set(Unit u, float best, Sprite icon)
        {
            picture.sprite = icon; fill.anchorMax = new Vector2(Mathf.Clamp01(u.DamageDone / best), 1);
            text.text = $"{u.DamageDone:0} damage" + (u.HealingDone > 0 ? $", {u.HealingDone:0} healed" : "");
        }
    }
}
