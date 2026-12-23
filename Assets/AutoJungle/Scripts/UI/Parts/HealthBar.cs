using UnityEngine;
using UnityEngine.UI;

namespace AutoJungle
{
    /// <summary>Stars, training, health, shield and energy above an animal.</summary>
    public class HealthBar : MonoBehaviour
    {
        [SerializeField] StarsView stars;
        [SerializeField] GameObject frame;
        [SerializeField] Image health;
        [SerializeField] RectTransform shield, energy;
        [SerializeField] Color friend, enemy;
        [Tooltip("One pip per training level, shown once the animal has been trained")] [SerializeField] GameObject training; [SerializeField] Image[] trainPips;
        [SerializeField] Color trained, untrained;
        [Tooltip("Star picture for one, two and three stars")] [SerializeField] Sprite[] starSprites;
        [Tooltip("Size of the star row for one, two and three stars")] [SerializeField] float[] starScales = { 1, 1.3f, 1.6f };
        int shown = -1, shownTrain = -1;

        public void SetSide(bool isEnemy) => health.color = isEnemy ? enemy : friend;

        public void Show(int star, int train, Unit unit)
        {
            if (train != shownTrain)
            {
                shownTrain = train; training.SetActive(train > 0);
                for (int i = 0; i < trainPips.Length; i++) trainPips[i].color = i < train ? trained : untrained;
            }
            if (star != shown)
            {
                stars.Set(shown = star); int i = Mathf.Clamp(star, 1, 3) - 1;
                if (starSprites.Length > i) stars.Look(starSprites[i], starScales[i]);
            }
            if (frame.activeSelf != (unit != null)) frame.SetActive(unit != null);
            if (unit == null) return;
            float full = Mathf.Max(unit.MaxHp, unit.Hp + unit.Shield), hp = Mathf.Clamp01(unit.Hp / full);
            health.rectTransform.anchorMax = new Vector2(hp, 1);
            shield.anchorMin = new Vector2(hp, 0); shield.anchorMax = new Vector2(Mathf.Clamp01(hp + unit.Shield / full), 1);
            energy.anchorMax = new Vector2(Mathf.Clamp01(unit.Energy / unit.Spec.Def.EnergyCost), 1);
        }
    }
}
