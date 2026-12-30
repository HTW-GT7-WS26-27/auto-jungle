using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace AutoJungle
{
    /// <summary>An item in the bag. Press and drag it onto an animal, or click it and then click the animal.</summary>
    public class BagItem : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] Image frame, picture;
        [SerializeField] Sprite normal, armed;
        [SerializeField] TooltipTrigger tip;
        GameUI ui; ItemDef item;

        public void Set(GameUI owner, ItemDef i, Sprite icon)
        {
            ui = owner; item = i; picture.sprite = icon; ShowArmed(ui.HeldItem == i);
            tip.Set(i.Name, i.Description + (i.Glossary != "" ? "\n" + i.Glossary : "") + "\nDrag it onto an animal, or click it and then click one.");
        }
        public void ShowArmed(bool on) { frame.sprite = on ? armed : normal; transform.localScale = Vector3.one * (on ? 1.1f : 1); }
        public ItemDef Item => item;

        public void OnPointerDown(PointerEventData e) => ui.PressItem(item);
        public void OnPointerUp(PointerEventData e) => ui.ReleaseItem(e);
    }
}
