using TMPro;
using UnityEngine;

namespace AutoJungle
{
    public class TitleScreen : ScreenView
    {
        [SerializeField] UiButton start, help, quit;
        [SerializeField] TMP_Text best;

        protected override void Setup()
        {
            start.OnClick(Game.ChooseCollections); help.OnClick(() => Game.UI.ShowHelp(this)); quit.OnClick(Application.Quit); quit.gameObject.SetActive(!Application.isEditor);
        }
        public void Show(int record) { best.gameObject.SetActive(record > 0); best.text = $"Most battles won in a run: {record}"; }
    }
}
