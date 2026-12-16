using UnityEngine;
using UnityEngine.UI;

namespace AutoJungle
{
    /// <summary>An animal and its stars on the end screen.</summary>
    public class TeamPortrait : MonoBehaviour
    {
        [SerializeField] Image picture;
        [SerializeField] StarsView stars;
        public void Set(OwnedAnimal a, Sprite icon) { picture.sprite = icon; stars.Set(a.Star); }
    }
}
