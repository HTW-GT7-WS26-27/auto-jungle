using UnityEngine;
using UnityEngine.UI;

namespace AutoJungle
{
    /// <summary>Stars, health, shield and energy above an animal.</summary>
    public class HealthBar : MonoBehaviour
    {
        [SerializeField] StarsView stars;
        [SerializeField] GameObject frame;
        [SerializeField] Image health;
        [SerializeField] RectTransform shield, energy;
        [SerializeField] Color friend, enemy;
        int shown = -1;

        public void SetSide(bool isEnemy) => health.color = isEnemy ? enemy : friend;

        public void Show(int star, Unit unit)
        {
            if (star != shown) stars.Set(shown = star);
            if (frame.activeSelf != (unit != null)) frame.SetActive(unit != null);
            if (unit == null) return;
            float full = Mathf.Max(unit.MaxHp, unit.Hp + unit.Shield), hp = Mathf.Clamp01(unit.Hp / full);
            health.rectTransform.anchorMax = new Vector2(hp, 1);
            shield.anchorMin = new Vector2(hp, 0); shield.anchorMax = new Vector2(Mathf.Clamp01(hp + unit.Shield / full), 1);
            energy.anchorMax = new Vector2(Mathf.Clamp01(unit.Energy / unit.Spec.Def.EnergyCost), 1);
        }
    }
}
