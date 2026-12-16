using TMPro;
using UnityEngine;

namespace AutoJungle
{
    /// <summary>A label and its value.</summary>
    public class StatLine : MonoBehaviour
    {
        [SerializeField] TMP_Text value;
        public string Value { set => this.value.text = value; }
    }
}
