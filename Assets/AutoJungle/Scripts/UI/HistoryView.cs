using TMPro;
using UnityEngine;

namespace AutoJungle
{
    /// <summary>The shop's history tab: the stats of every battle fought this run. Opens on the latest battle.</summary>
    public class HistoryView : MonoBehaviour
    {
        [SerializeField] Transform chips;
        [SerializeField] TMP_Text title;
        [SerializeField] Color wonColor, lostColor;
        [SerializeField] GameObject content, empty;
        [SerializeField] BattleReportView report;
        GameController game; RunState run; int selected, seen;

        public void Init(GameController g) => game = g;

        public void Refresh()
        {
            var list = game.Run.Reports;
            // A new battle or a new run jumps to the latest battle; otherwise the choice stays.
            if (game.Run != run || list.Count != seen) { run = game.Run; seen = list.Count; selected = list.Count - 1; }
            content.SetActive(list.Count > 0); empty.SetActive(list.Count == 0); if (list.Count == 0) return;

            var row = Rows.Fill<HistoryChip>(chips, list.Count);
            for (int i = 0; i < list.Count; i++) { int n = i; row[i].Set(list[i], i == selected, () => Select(n)); }
            var r = list[selected];
            title.text = $"Battle {r.Battle}: <color=#{ColorUtility.ToHtmlStringRGB(r.Won ? wonColor : lostColor)}>{(r.Won ? "Victory" : "Defeat")}</color>";
            report.Show(r, game.Catalog);
        }

        void Select(int i) { game.UI.PlayClick(); selected = i; Refresh(); }
    }
}
