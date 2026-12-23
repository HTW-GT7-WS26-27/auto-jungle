using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

namespace AutoJungle
{
    public class ResultScreen : ScreenView
    {
        [SerializeField] TMP_Text title, heartNote, total, breakdown;
        [Tooltip("Rows for your team and for the enemy team")] [SerializeField] Transform scores, enemyScores;
        [SerializeField] TMP_Text enemyHeading;
        [SerializeField] UiButton next;

        protected override void Setup() => next.OnClick(Game.AfterResult);

        public void Show(bool won, RunState.Payout pay, List<Unit> team, List<Unit> enemies)
        {
            int hearts = Game.Run.Hearts; title.text = won ? "Victory!" : "Defeated";
            heartNote.gameObject.SetActive(!won); heartNote.text = hearts == 1 ? "You lost a heart. Only one left." : $"You lost a heart. {hearts} left.";
            // One scale for both teams, so the bars compare across them.
            float best = Mathf.Max(1, team.Concat(enemies).Max(u => u.DamageDone));
            Fill(scores, team, best); Fill(enemyScores, enemies, best);
            enemyHeading.text = Game.Run.IsBoss ? EnemyGen.BossName(Game.Run.Battle) : "Enemies";
            total.text = $"+{pay.Total} gold";
            breakdown.text = $"{pay.Base} income" + (pay.Win > 0 ? $", {pay.Win} for winning" : "") + (pay.Interest > 0 ? $", {pay.Interest} interest" : "") + (pay.Relics > 0 ? $", {pay.Relics} from relics" : "");
        }

        void Fill(Transform box, List<Unit> units, float best)
        {
            var rows = Rows.Fill<ScoreRow>(box, units.Count); int i = 0;
            foreach (var u in units.OrderByDescending(u => u.DamageDone)) rows[i++].Set(u, best, Game.Catalog.Icon(u.Def.Model));
        }
    }
}
