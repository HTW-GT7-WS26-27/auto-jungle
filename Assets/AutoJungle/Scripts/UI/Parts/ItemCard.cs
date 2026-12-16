using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AutoJungle
{
    /// <summary>An item for sale.</summary>
    public class ItemCard : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] CanvasGroup group;
        [SerializeField] Image picture;
        [SerializeField] GameObject content;
        [SerializeField] TMP_Text itemName, effect, cost;
        [SerializeField] TooltipTrigger tip;

        public void Init(Action buy) => button.onClick.AddListener(() => buy());

        public void Set(ItemDef item, RunState run, AssetCatalog catalog)
        {
            bool sold = item == null; content.SetActive(!sold); button.interactable = !sold; tip.enabled = !sold;
            group.alpha = sold ? .25f : run.Gold < run.ItemCost(item) ? .62f : 1; if (sold) return;
            picture.sprite = catalog.Icon(item.Icon); itemName.text = item.Name; effect.text = item.Mods.Describe(); cost.text = run.ItemCost(item).ToString();
            tip.Set(item.Name, "Goes into your bag. Give it to any animal.");
        }
    }
}
