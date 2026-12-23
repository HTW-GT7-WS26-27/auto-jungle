using UnityEngine;
using UnityEngine.UI;

namespace AutoJungle
{
    /// <summary>A framed picture with a tooltip: a relic, or an item slot on the selected animal.</summary>
    public class ItemSlot : MonoBehaviour
    {
        [SerializeField] Image picture;
        [SerializeField] TooltipTrigger tip;

        /// <summary>Holds no picture, so an item can be dropped here.</summary>
        public bool Empty { get; private set; }

        public void Set(Sprite icon, string title, string body) { Empty = !icon; picture.enabled = icon; picture.sprite = icon; tip.Set(title, body); }
    }
}
