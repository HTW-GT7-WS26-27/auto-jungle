using UnityEngine;
using UnityEngine.UI;

namespace AutoJungle
{
    /// <summary>One battle on the progress track.</summary>
    public class BattlePip : MonoBehaviour
    {
        public enum State { Ahead, Now, Won, Lost }
        [SerializeField] Image image;
        [SerializeField] Sprite ahead, now, won, lost;

        public void Set(State s)
        {
            image.sprite = s == State.Now ? now : s == State.Won ? won : s == State.Lost ? lost : ahead;
            image.color = new Color(1, 1, 1, s == State.Ahead ? .75f : 1); image.transform.localScale = Vector3.one * (s == State.Now ? 1.3f : 1);
        }
    }
}
