using UnityEngine;
using UnityEngine.UI;

namespace AutoJungle
{
    /// <summary>An animal and its stars, on the end screen and in the run history.</summary>
    public class TeamPortrait : MonoBehaviour
    {
        [SerializeField] Image picture;
        [SerializeField] StarsView stars;
        public void Set(OwnedAnimal a, Sprite icon) => Set(a.Def, a.Star, icon);
        public void Set(AnimalDef def, int star, Sprite icon) { picture.sprite = icon; stars.Set(star); stars.SetMythic(def.Mythic); }
    }
}
