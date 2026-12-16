using UnityEngine;
using UnityEngine.EventSystems;

namespace AutoJungle
{
    /// <summary>Invisible full-screen layer behind the UI. Passes presses and drags on the scene to the game.</summary>
    public class WorldInput : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler, IInitializePotentialDragHandler
    {
        [SerializeField] GameUI ui;
        [SerializeField] GameController game;

        public void OnInitializePotentialDrag(PointerEventData e) => e.useDragThreshold = false;
        public void OnPointerDown(PointerEventData e) => game.WorldDown(ui.Viewport(e));
        public void OnDrag(PointerEventData e) => game.WorldMove(ui.Viewport(e), ui.OverShop(e));
        public void OnPointerUp(PointerEventData e) => game.WorldUp(ui.Viewport(e), ui.OverShop(e));
    }
}
