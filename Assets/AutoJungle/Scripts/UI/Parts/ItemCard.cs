using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AutoJungle
{
    /// <summary>An item for sale. Dragging it onto one of your animals, or onto an empty item slot in the inspector, buys it.</summary>
    public class ItemCard : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [SerializeField] Button button;
        [SerializeField] CanvasGroup group;
        [SerializeField] Image picture;
        [SerializeField] GameObject content;
        [Tooltip("Shown when the item shares a keyword with your team")] [SerializeField] GameObject synergyGlow;
        [SerializeField] TMP_Text itemName, effect, cost;
        [SerializeField] TooltipTrigger tip;

        GameController game; int index;

        public void Init(GameController g, int i) { game = g; index = i; button.onClick.AddListener(() => game.ClickItemOffer(index)); }

        public void OnBeginDrag(PointerEventData e) => game.DragItemOffer(index);
        public void OnDrag(PointerEventData e) { }
        public void OnEndDrag(PointerEventData e) => game.DropItemOffer(game.UI.Viewport(e), game.UI.OverShop(e), game.UI.SlotTarget(e));

        public void Set(ItemDef item, RunState run, AssetCatalog catalog)
        {
            bool sold = item == null; content.SetActive(!sold); button.interactable = !sold; tip.enabled = !sold;
            group.alpha = sold ? .25f : run.Gold < run.ItemCost(item) ? .62f : 1; if (sold) return;
            picture.sprite = catalog.Icon(item.Icon); itemName.text = item.Name; effect.text = item.CardText; cost.text = run.ItemCost(item).ToString();
            var shared = run.SharedKeywords(item.Feeds, item.Uses); if (synergyGlow) synergyGlow.SetActive(shared.Count > 0);
            tip.Set(item.Name, item.Description + AnimalCard.Synergy(shared) + (item.Glossary != "" ? "\n" + item.Glossary : "")
                + "\n<color=#9AA3AD>Drag it onto one of your animals, or onto an empty item slot, to buy it.</color>");
        }
    }
}
