using TMPro;
using UnityEngine;

namespace AutoJungle
{
    public class TitleScreen : ScreenView
    {
        [SerializeField] UiButton resume, start, help, history, quit;
        [SerializeField] TMP_Text resumeInfo;
        [SerializeField] TMP_Text best;

        protected override void Setup()
        {
            resume.OnClick(Game.ContinueRun); start.OnClick(Game.ChooseCollections); help.OnClick(() => Game.UI.ShowHelp(this)); history.OnClick(Game.UI.ShowRunHistory); quit.OnClick(Application.Quit); quit.gameObject.SetActive(!Application.isEditor);
        }
        public void Show(int record)
        {
            best.gameObject.SetActive(record > 0); best.text = $"Most battles won in a run: {record}";
            var save = RunSave.Load();
            // A save this version can't read is of no use: drop it rather than offer a button that fails.
            if (save == null && RunSave.Exists) RunSave.Delete();
            resume.gameObject.SetActive(save != null); resumeInfo.gameObject.SetActive(save != null);
            if (save != null) resumeInfo.text = save.Summary;
            start.Text = save != null ? "New run" : "Start run";
        }
    }
}
