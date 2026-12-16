using UnityEngine;
using UnityEngine.UI;

namespace AutoJungle
{
    public class PauseScreen : ScreenView
    {
        [SerializeField] Slider music, sounds;
        [SerializeField] UiButton resume, help, restart, quit, buyByDragging, buyByClicking;

        protected override void Setup()
        {
            music.SetValueWithoutNotify(Game.Sfx.MusicVolume); sounds.SetValueWithoutNotify(Game.Sfx.SfxVolume);
            music.onValueChanged.AddListener(v => Game.Sfx.MusicVolume = v);
            sounds.onValueChanged.AddListener(v => { Game.Sfx.SfxVolume = v; Game.Sfx.Play("click"); });
            buyByDragging.OnClick(() => SetClickToBuy(false)); buyByClicking.OnClick(() => SetClickToBuy(true)); ShowClickToBuy();
            resume.OnClick(Game.TogglePause); help.OnClick(() => Game.UI.ShowHelp(this)); restart.OnClick(Game.StartRun); quit.OnClick(Game.ToTitle);
        }

        void SetClickToBuy(bool on) { Game.ClickToBuy = on; ShowClickToBuy(); }
        void ShowClickToBuy() { buyByDragging.Alt = !Game.ClickToBuy; buyByClicking.Alt = Game.ClickToBuy; }
    }
}
