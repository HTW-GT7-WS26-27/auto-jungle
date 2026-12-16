using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AutoJungle
{
    /// <summary>A UI pack button with a label. The alternate look is used for "can't afford" and "selected".</summary>
    [RequireComponent(typeof(Button))]
    public class UiButton : MonoBehaviour
    {
        [SerializeField] Image image;
        [SerializeField] TMP_Text label;
        [SerializeField] Sprite normal, pressed, altNormal, altPressed;
        [SerializeField] Color textColor = Color.white, altTextColor = Color.white;

        public string Text { set => label.text = value; }

        public bool Alt
        {
            set
            {
                image.sprite = value ? altNormal : normal; label.color = value ? altTextColor : textColor;
                GetComponent<Button>().spriteState = new SpriteState { pressedSprite = value ? altPressed : pressed };
            }
        }

        public void OnClick(Action action) => GetComponent<Button>().onClick.AddListener(() => { GetComponentInParent<GameUI>(true).PlayClick(); action(); });
    }
}
