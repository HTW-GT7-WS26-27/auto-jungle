using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

namespace AutoJungle
{
    /// <summary>Two tables side by side, your team and the enemies, with a row per animal. Used by the result screen and the shop's history tab.</summary>
    public class BattleReportView : MonoBehaviour
    {
        [Tooltip("Rows for your team and for the enemy team")] [SerializeField] Transform team, enemies;
        [SerializeField] TMP_Text enemyHeading;

        public void Show(BattleReport r, AssetCatalog catalog)
        {
            // One scale for both teams, so the bars compare across them.
            float best = Mathf.Max(1, r.Team.Concat(r.Enemies).Select(l => l.Damage).DefaultIfEmpty(0).Max());
            Fill(team, r.Team, best, catalog); Fill(enemies, r.Enemies, best, catalog);
            enemyHeading.text = r.Enemy;
        }

        static void Fill(Transform box, List<BattleReport.Line> lines, float best, AssetCatalog catalog)
        {
            var rows = Rows.Fill<ScoreRow>(box, lines.Count);
            for (int i = 0; i < lines.Count; i++) rows[i].Set(lines[i], best, catalog.Icon(lines[i].Def.Model));
        }
    }
}
