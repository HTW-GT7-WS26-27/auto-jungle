using TMPro;
using UnityEngine;

namespace AutoJungle
{
    /// <summary>Damage, healing and status text that rises and fades.</summary>
    public class FloatingNumber : MonoBehaviour
    {
        [SerializeField] TMP_Text text;
        [SerializeField] float life = .8f, rise = 70, spread = 28;
        float age = 1, drift; Vector3 at;
        public bool Free => age >= 1;

        public void Show(Vector3 worldPoint, string s, Color color, float size)
        {
            at = worldPoint; text.text = s; text.color = color; text.fontSize = size; age = 0; drift = Random.Range(-spread, spread);
            gameObject.SetActive(true); transform.SetAsLastSibling();
        }

        public void Tick(float dt, OverlayView overlay)
        {
            age += dt / life; if (age >= 1) { gameObject.SetActive(false); return; }
            float up = 1 - (1 - age) * (1 - age);
            ((RectTransform)transform).anchoredPosition = overlay.ToPanel(at) + new Vector2(drift * up, 10 + rise * up);
            text.alpha = Mathf.Clamp01((1 - age) * 3); transform.localScale = Vector3.one * (1 + .5f * Mathf.Clamp01(1 - age * 6));
        }
    }
}
