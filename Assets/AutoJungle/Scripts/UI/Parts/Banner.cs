using TMPro;
using UnityEngine;

namespace AutoJungle
{
    /// <summary>Big centred announcement that pops in and out.</summary>
    public class Banner : MonoBehaviour
    {
        [SerializeField] CanvasGroup group;
        [SerializeField] TMP_Text title, subtitle;
        [SerializeField] AnimationCurve pop = AnimationCurve.EaseInOut(0, 0, 1, 1);
        float left, shown;

        public void Show(string titleText, string sub, float seconds) { title.text = titleText; subtitle.text = sub; left = seconds; }
        public void Hide() => left = 0;

        void Update()
        {
            left -= Time.unscaledDeltaTime; shown = Mathf.MoveTowards(shown, left > 0 ? 1 : 0, Time.unscaledDeltaTime / .3f);
            group.alpha = Mathf.Clamp01(shown * 2); transform.localScale = Vector3.one * pop.Evaluate(shown);
        }
    }
}
