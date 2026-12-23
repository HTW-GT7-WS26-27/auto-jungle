using UnityEngine;
using UnityEngine.UI;

namespace AutoJungle
{
    /// <summary>A row of one to three stars.</summary>
    public class StarsView : MonoBehaviour
    {
        [SerializeField] GameObject[] stars;
        [Tooltip("Plain star shown in purple for Mythic animals")] [SerializeField] Sprite mythicStar;
        Sprite normal;
        public void Set(int count) { for (int i = 0; i < stars.Length; i++) stars[i].SetActive(i < count); }
        /// <summary>Colours the stars: Mythic animals get purple ones.</summary>
        public void Tint(Color c) { foreach (var s in stars) s.GetComponent<Image>().color = c; }

        /// <summary>Purple plain stars for a Mythic animal, or the usual ones.</summary>
        public void SetMythic(bool on)
        {
            var first = stars[0].GetComponent<Image>(); if (!normal) normal = first.sprite;
            foreach (var s in stars) { var i = s.GetComponent<Image>(); i.sprite = on && mythicStar ? mythicStar : normal; i.color = on ? Palette.Mythic : Color.white; }
        }
        /// <summary>Swaps the star picture and scales the row, so higher levels stand out.</summary>
        public void Look(Sprite sprite, float scale)
        {
            foreach (var s in stars) s.GetComponent<Image>().sprite = sprite;
            transform.localScale = Vector3.one * scale;
        }
    }
}
