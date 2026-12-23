using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AutoJungle
{
    /// <summary>One collection on the collection screen: its name, theme, perk and the ten animals in it. Click to pick it.</summary>
    public class CollectionCard : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] Image header;
        [SerializeField] TMP_Text title, theme, perk;
        [SerializeField] Transform animals;
        [Tooltip("Shown while the collection is picked")] [SerializeField] GameObject picked;
        [SerializeField] HoverMotion motion;
        CollectionDef def;

        public void Init(CollectionScreen screen, CollectionDef d)
        {
            def = d; button.onClick.AddListener(() => { GetComponentInParent<GameUI>(true).PlayClick(); screen.Toggle(d.Tribe); });
        }

        public void Set(bool chosen, AssetCatalog catalog)
        {
            header.color = Palette.Trait(GameData.TraitIndex(def.Tribe)); title.text = def.Name; theme.text = def.Theme;
            perk.text = $"<b>{def.PerkName}:</b> {def.PerkText}";
            picked.SetActive(chosen); motion.Raised = chosen;
            var members = GameData.Members(def.Tribe).OrderBy(a => a.Tier).ToList();
            var icons = Rows.Fill<Image>(animals, members.Count);
            for (int i = 0; i < icons.Length; i++)
            {
                var a = members[i]; icons[i].sprite = catalog.Icon(a.Model);
                icons[i].GetComponent<TooltipTrigger>().Set($"{a.Name} ({a.Role}, {a.Tier}g)", $"<b>{a.AbilityName}:</b> {a.AbilityText}");
            }
        }
    }
}
