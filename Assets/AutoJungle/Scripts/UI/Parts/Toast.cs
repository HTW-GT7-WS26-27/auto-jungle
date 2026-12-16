using TMPro;
using UnityEngine;

namespace AutoJungle
{
    /// <summary>A short message that fades out by itself.</summary>
    public class Toast : MonoBehaviour
    {
        [SerializeField] CanvasGroup group;
        [SerializeField] TMP_Text text;
        [SerializeField] float stay = 1.9f;
        float left;

        public void Show(string s) { text.text = s; left = stay; }
        void Update() { left -= Time.unscaledDeltaTime; group.alpha = Mathf.MoveTowards(group.alpha, left > 0 ? 1 : 0, Time.unscaledDeltaTime * 5); }
    }
}
