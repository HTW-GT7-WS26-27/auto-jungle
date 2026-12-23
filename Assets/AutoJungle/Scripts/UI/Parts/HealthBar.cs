using TMPro;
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
        [Tooltip("Arrow and number of times trained, shown once the animal has been trained")] [SerializeField] GameObject training;
        [SerializeField] Image trainArrow; [SerializeField] TMP_Text trainCount;
        [Tooltip("Colour while more training is possible, and once fully trained")] [SerializeField] Color trained, fullyTrained;
        [Tooltip("Star picture for one, two and three stars")] [SerializeField] Sprite[] starSprites;
        [Tooltip("Size of the star row for one, two and three stars")] [SerializeField] float[] starScales = { 1, 1.3f, 1.6f };
        int shown = -1, shownTrain = -1; bool shownMythic;

        public void SetSide(bool isEnemy) => health.color = isEnemy ? enemy : friend;

        public void Show(int star, int train, Unit unit, bool mythic = false)
        {
            if (mythic != shownMythic) { shownMythic = mythic; stars.Tint(mythic ? Palette.Mythic : Color.white); shown = -1; }
            if (train != shownTrain)
            {
                shownTrain = train; training.SetActive(train > 0);
                var c = train >= GameData.MaxTrain ? fullyTrained : trained; trainArrow.color = c; trainCount.color = c; trainCount.text = train.ToString();
            }
            if (star != shown)
            {
                stars.Set(shown = star); int i = Mathf.Clamp(star, 1, 3) - 1;
                // Mythic stars use the plain picture so the purple shows true.
                if (starSprites.Length > i) stars.Look(starSprites[shownMythic ? 0 : i], starScales[i]);
            }
            if (frame.activeSelf != (unit != null)) frame.SetActive(unit != null);
            if (unit == null) return;
            float full = Mathf.Max(unit.MaxHp, unit.Hp + unit.Shield), hp = Mathf.Clamp01(unit.Hp / full);
            health.rectTransform.anchorMax = new Vector2(hp, 1);
            shield.anchorMin = new Vector2(hp, 0); shield.anchorMax = new Vector2(Mathf.Clamp01(hp + unit.Shield / full), 1);
            energy.anchorMax = new Vector2(Mathf.Clamp01(unit.Energy / unit.CastCost), 1);
        }
    }
}
