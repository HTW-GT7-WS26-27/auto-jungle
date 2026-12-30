using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AutoJungle
{
    /// <summary>An animal for sale. What a click does, and whether it can be dragged out, depends on <see cref="GameController.ClickToBuy"/>.</summary>
    public class AnimalCard : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [SerializeField] Button button;
        [SerializeField] CanvasGroup group;
        [SerializeField] Image frame, picture;
        [SerializeField] GameObject content, ownedGlow;
        [Tooltip("Shown when the animal shares a keyword with your team")] [SerializeField] GameObject synergyGlow;
        [SerializeField] TMP_Text animalName, ability, cost;
        [SerializeField] TraitChip tribe, role;
        [SerializeField] StarsView copies;
        [SerializeField] TooltipTrigger tip;
        [SerializeField] HoverMotion motion;
        [Tooltip("Frame for tiers 1 to 4")] [SerializeField] Sprite[] tierFrames;

        GameController game; int index;

        public void Init(GameController g, int i) { game = g; index = i; button.onClick.AddListener(() => game.ClickOffer(index)); }

        public bool Inspected { set => motion.Raised = value; }

        public void OnBeginDrag(PointerEventData e) => game.DragOffer(index);
        public void OnDrag(PointerEventData e) => game.MoveOffer(game.UI.Viewport(e), game.UI.OverShop(e));
        public void OnEndDrag(PointerEventData e) => game.DropOffer(game.UI.Viewport(e), game.UI.OverShop(e));

        /// <summary>A line naming the keywords something shares with the team, or nothing.</summary>
        public static string Synergy(System.Collections.Generic.List<Kw> shared) =>
            shared.Count == 0 ? "" : "\n<color=#7FE0C3>Works with your team: " + string.Join(", ", shared.Select(Statuses.Word)) + "</color>";

        public void Set(AnimalDef d, RunState run, AssetCatalog catalog)
        {
            bool sold = d == null; content.SetActive(!sold); button.interactable = !sold; tip.enabled = !sold;
            group.alpha = sold ? .25f : run.Gold < d.Tier ? .62f : 1; if (sold) return;
            int copiesOwned = run.CopiesOf(d, 1); bool owned = run.Animals.Any(a => a.Def == d);
            frame.sprite = tierFrames[d.Tier - 1]; picture.sprite = catalog.Icon(d.Model); ownedGlow.SetActive(owned);
            animalName.text = d.Name; ability.text = d.AbilityName; cost.text = d.Tier.ToString();
            tribe.Set(GameData.TraitIndex(d.Tribe)); role.Set(GameData.TraitIndex(d.Role)); copies.gameObject.SetActive(copiesOwned > 0); copies.Set(Mathf.Min(copiesOwned, 2));
            var shared = run.SharedKeywords(d.Info.Feeds, d.Info.Uses);
            if (synergyGlow) synergyGlow.SetActive(shared.Count > 0 && !owned);
            tip.Set($"{d.Name}: {d.AbilityName}{(d.Passive ? " (passive)" : "")}", d.FullText() + (copiesOwned == 2 ? "\n<color=#FFCC00>Buying this completes a star upgrade.</color>"
                : owned ? "\n<color=#FFCC00>You own this one. Three copies merge into a stronger animal.</color>" : "")
                + Synergy(shared) + (d.Glossary != "" ? "\n" + d.Glossary : ""));
        }
    }
}
