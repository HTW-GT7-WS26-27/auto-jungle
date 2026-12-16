using UnityEngine;
using UnityEngine.UI;

namespace AutoJungle
{
    public class PauseScreen : ScreenView
    {
        [SerializeField] Slider music, sounds;
        [SerializeField] UiButton resume, help, restart, quit;

        protected override void Setup()
        {
            music.SetValueWithoutNotify(Game.Sfx.MusicVolume); sounds.SetValueWithoutNotify(Game.Sfx.SfxVolume);
            music.onValueChanged.AddListener(v => Game.Sfx.MusicVolume = v);
            sounds.onValueChanged.AddListener(v => { Game.Sfx.SfxVolume = v; Game.Sfx.Play("click"); });
            resume.OnClick(Game.TogglePause); help.OnClick(() => Game.UI.ShowHelp(this)); restart.OnClick(Game.StartRun); quit.OnClick(Game.ToTitle);
        }
    }
}
