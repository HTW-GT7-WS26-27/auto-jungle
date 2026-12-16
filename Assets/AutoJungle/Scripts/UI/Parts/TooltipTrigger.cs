using UnityEngine;
using UnityEngine.EventSystems;

namespace AutoJungle
{
    /// <summary>Shows a tooltip while hovered. Text typed here is used as it is; scripts can replace it with <see cref="Set"/>.</summary>
    public class TooltipTrigger : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] string title;
        [SerializeField, TextArea] string body;

        public void Set(string newTitle, string newBody) { title = newTitle; body = newBody; }

        GameUI UI => GetComponentInParent<GameUI>(true);
        Tooltip Tip => UI?.Tooltip;
        public void OnPointerEnter(PointerEventData e) { if (!UI.Carrying) Tip.Show((RectTransform)transform, title, body); }
        public void OnPointerExit(PointerEventData e) => Tip.Hide(transform);
        void OnDisable() { var t = Tip; if (t) t.Hide(transform); }
    }
}
