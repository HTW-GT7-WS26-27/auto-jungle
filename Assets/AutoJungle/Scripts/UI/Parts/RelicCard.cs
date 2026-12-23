using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AutoJungle
{
    /// <summary>One choice on the relic screen.</summary>
    public class RelicCard : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] Image picture;
        [SerializeField] TMP_Text relicName, description;

        public void Set(RelicDef r, Sprite icon, Action pick) => Set(r.Name, r.Description, icon, Color.white, pick);

        public void Set(string title, string text, Sprite icon, Color tint, Action pick)
        {
            picture.sprite = icon; picture.color = tint; relicName.text = title; description.text = text;
            button.onClick.RemoveAllListeners(); button.onClick.AddListener(() => pick());
        }
    }
}
