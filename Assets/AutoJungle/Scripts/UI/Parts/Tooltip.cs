using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AutoJungle
{
    /// <summary>The one tooltip box. Sits above the hovered element, or below it when there is no room.</summary>
    public class Tooltip : MonoBehaviour
    {
        [SerializeField] TMP_Text title, body;
        [SerializeField] LayoutElement size;
        [SerializeField] float maxWidth = 380, padding = 36, gap = 10;
        Transform owner;

        public void Show(RectTransform over, string titleText, string bodyText)
        {
            owner = over; gameObject.SetActive(true);
            title.text = titleText; body.text = bodyText; body.gameObject.SetActive(!string.IsNullOrEmpty(bodyText));
            size.preferredWidth = Mathf.Min(maxWidth, Mathf.Max(title.GetPreferredValues(titleText, 9999, 0).x, body.GetPreferredValues(bodyText, 9999, 0).x) + padding);
            var me = (RectTransform)transform; LayoutRebuilder.ForceRebuildLayoutImmediate(me);

            var area = ((RectTransform)me.parent).rect; var corners = new Vector3[4]; over.GetWorldCorners(corners);
            Vector2 min = me.parent.InverseTransformPoint(corners[0]), max = me.parent.InverseTransformPoint(corners[2]), s = me.rect.size;
            float x = Mathf.Clamp((min.x + max.x - s.x) / 2, area.xMin + gap, area.xMax - s.x - gap), y = max.y + gap;
            if (y + s.y > area.yMax - gap) y = min.y - gap - s.y;
            me.localPosition = new Vector3(x, y, 0);
        }

        /// <summary>Hides the box, unless another element has taken it over.</summary>
        public void Hide(Transform from) { if (from == owner) Hide(); }
        public void Hide() { owner = null; gameObject.SetActive(false); }
    }
}
