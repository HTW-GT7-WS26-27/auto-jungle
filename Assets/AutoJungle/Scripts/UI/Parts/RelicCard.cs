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

        public void Set(RelicDef r, Sprite icon, Action pick)
        {
            picture.sprite = icon; relicName.text = r.Name; description.text = r.Description;
            button.onClick.RemoveAllListeners(); button.onClick.AddListener(() => pick());
        }
    }
}
