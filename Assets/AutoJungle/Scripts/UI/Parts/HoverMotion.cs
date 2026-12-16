using UnityEngine;
using UnityEngine.EventSystems;

namespace AutoJungle
{
    /// <summary>Grows, lifts or dips an element as the pointer hovers over it and presses it.</summary>
    public class HoverMotion : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler
    {
        [Tooltip("What moves. Use a child when a layout group controls this object's position.")]
        [SerializeField] RectTransform target;
        [SerializeField] float hoverScale = 1.04f, pressScale = .97f, hoverLift;
        bool over, down, selected; Vector2 rest; float lift;

        /// <summary>Keeps the element lifted, to mark it as the chosen one.</summary>
        public bool Raised { get; set; }

        void Awake() => rest = target.anchoredPosition;
        void OnDisable() { over = down = selected = false; lift = 0; target.localScale = Vector3.one; if (hoverLift != 0) target.anchoredPosition = rest; }

        public void OnPointerEnter(PointerEventData e) => over = true;
        public void OnPointerExit(PointerEventData e) => over = false;
        public void OnPointerDown(PointerEventData e) => down = true;
        public void OnPointerUp(PointerEventData e) => down = false;
        public void OnSelect(BaseEventData e) => selected = true;
        public void OnDeselect(BaseEventData e) => selected = false;

        void Update()
        {
            float k = 1 - Mathf.Exp(-25 * Time.unscaledDeltaTime), scale = down ? pressScale : over || selected ? hoverScale : 1;
            target.localScale = Vector3.one * Mathf.Lerp(target.localScale.x, scale, k);
            if (hoverLift == 0) return;
            lift = Mathf.Lerp(lift, over || Raised ? hoverLift : 0, k); target.anchoredPosition = rest + Vector2.up * lift;
        }
    }
}
