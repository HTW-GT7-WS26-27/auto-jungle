using UnityEngine;
using UnityEngine.UI;

namespace AutoJungle
{
    /// <summary>A row of one to three stars.</summary>
    public class StarsView : MonoBehaviour
    {
        [SerializeField] GameObject[] stars;
        public void Set(int count) { for (int i = 0; i < stars.Length; i++) stars[i].SetActive(i < count); }
        /// <summary>Swaps the star picture and scales the row, so higher levels stand out.</summary>
        public void Look(Sprite sprite, float scale)
        {
            foreach (var s in stars) s.GetComponent<Image>().sprite = sprite;
            transform.localScale = Vector3.one * scale;
        }
    }
}
