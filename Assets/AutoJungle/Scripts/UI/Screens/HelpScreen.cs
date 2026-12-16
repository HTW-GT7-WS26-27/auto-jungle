using UnityEngine;

namespace AutoJungle
{
    public class HelpScreen : ScreenView
    {
        [SerializeField] UiButton back;
        /// <summary>The screen to return to.</summary>
        public ScreenView From { get; set; }
        protected override void Setup() => back.OnClick(() => Game.UI.Show(From));
    }
}
