using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AutoJungle
{
    /// <summary>From the title screen: every finished run, newest first, with its outcome, final team, hearts and relics.</summary>
    public class RunHistoryScreen : ScreenView
    {
        [SerializeField] Transform list;
        [SerializeField] ScrollRect scroll;
        [SerializeField] TMP_Text summary;
        [SerializeField] GameObject empty;
        [SerializeField] UiButton back;

        protected override void Setup() => back.OnClick(Game.ToTitle);

        public void Show(List<RunRecord> runs)
        {
            empty.SetActive(runs.Count == 0); scroll.gameObject.SetActive(runs.Count > 0);
            int won = runs.Count(r => r.Won);
            summary.text = runs.Count == 0 ? "" : $"{runs.Count} {(runs.Count == 1 ? "run" : "runs")}  ·  {won} won  ·  furthest: battle {runs.Max(r => r.Battle)}";
            var rows = Rows.Fill<RunRow>(list, runs.Count);
            for (int i = 0; i < rows.Length; i++) rows[i].Set(runs[i], Game.Catalog);
            Canvas.ForceUpdateCanvases(); scroll.verticalNormalizedPosition = 1;
        }
    }
}
