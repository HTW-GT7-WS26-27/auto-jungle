using UnityEngine;

namespace AutoJungle
{
    /// <summary>A full-screen page that fades in and out. Only one is open at a time.</summary>
    public abstract class ScreenView : MonoBehaviour
    {
        [SerializeField] CanvasGroup group;
        protected GameController Game { get; private set; }
        bool open;

        public void Init(GameController g) { Game = g; Setup(); open = false; group.alpha = 0; gameObject.SetActive(false); }
        /// <summary>Connects the buttons. Runs once.</summary>
        protected abstract void Setup();

        public void Open() { open = true; group.interactable = group.blocksRaycasts = true; gameObject.SetActive(true); }
        public void Close() { open = false; group.interactable = group.blocksRaycasts = false; }

        void Update()
        {
            group.alpha = Mathf.MoveTowards(group.alpha, open ? 1 : 0, Time.unscaledDeltaTime / .3f);
            if (!open && group.alpha <= 0) gameObject.SetActive(false);
        }
    }
}
