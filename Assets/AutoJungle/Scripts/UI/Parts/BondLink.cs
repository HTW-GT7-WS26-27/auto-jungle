using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AutoJungle
{
    /// <summary>A line between two bonded animals on the board, with the bond's name in the middle. Hover the name to read the bond.</summary>
    public class BondLink : MonoBehaviour
    {
        [SerializeField] RectTransform line, chip;
        [SerializeField] Image lineImage, chipImage;
        [SerializeField] TMP_Text label;
        [SerializeField] TooltipTrigger tip;
        [SerializeField] Color friend, enemy;
        BondDef shown; bool shownEnemy;

        /// <param name="a">One end in the overlay's units, from its bottom left corner.</param>
        public void Set(Vector2 a, Vector2 b, BondDef def, bool isEnemy)
        {
            var d = b - a; ((RectTransform)transform).anchoredPosition = (a + b) * .5f;
            line.sizeDelta = new Vector2(d.magnitude, line.sizeDelta.y); line.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            if (def == shown && isEnemy == shownEnemy) return;
            shown = def; shownEnemy = isEnemy; var c = isEnemy ? enemy : friend;
            lineImage.color = new Color(c.r, c.g, c.b, lineImage.color.a); chipImage.color = c; label.text = def.Name;
            tip.Set($"{def.Name}: {def.A} + {def.B}", def.Text + (isEnemy ? "\n<color=#FFB3B3>An enemy bond.</color>" : ""));
        }
    }
}
