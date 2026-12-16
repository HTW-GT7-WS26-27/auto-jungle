using UnityEngine;

namespace AutoJungle
{
    /// <summary>A row of one to three stars.</summary>
    public class StarsView : MonoBehaviour
    {
        [SerializeField] GameObject[] stars;
        public void Set(int count) { for (int i = 0; i < stars.Length; i++) stars[i].SetActive(i < count); }
    }
}
