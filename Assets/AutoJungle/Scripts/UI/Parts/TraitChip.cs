using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AutoJungle
{
    /// <summary>A coloured label naming a collection or role.</summary>
    public class TraitChip : MonoBehaviour
    {
        [SerializeField] Image back;
        [SerializeField] TMP_Text label;
        public void Set(int trait) { back.color = Palette.Trait(trait); label.text = GameData.TraitName(trait); }
    }
}
