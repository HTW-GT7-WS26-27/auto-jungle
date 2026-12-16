using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

namespace AutoJungle
{
    public class ResultScreen : ScreenView
    {
        [SerializeField] TMP_Text title, heartNote, total, breakdown;
        [SerializeField] Transform scores;
        [SerializeField] UiButton next;

        protected override void Setup() => next.OnClick(Game.AfterResult);

        public void Show(bool won, RunState.Payout pay, List<Unit> team)
        {
            int hearts = Game.Run.Hearts; title.text = won ? "Victory!" : "Defeated";
            heartNote.gameObject.SetActive(!won); heartNote.text = hearts == 1 ? "You lost a heart. Only one left." : $"You lost a heart. {hearts} left.";
            float best = Mathf.Max(1, team.Max(u => u.DamageDone)); var rows = Rows.Fill<ScoreRow>(scores, team.Count); int i = 0;
            foreach (var u in team.OrderByDescending(u => u.DamageDone)) rows[i++].Set(u, best, Game.Catalog.Icon(u.Def.Model));
            total.text = $"+{pay.Total} gold";
            breakdown.text = $"{pay.Base} income" + (pay.Win > 0 ? $", {pay.Win} for winning" : "") + (pay.Interest > 0 ? $", {pay.Interest} interest" : "") + (pay.Relics > 0 ? $", {pay.Relics} from relics" : "");
        }
    }
}
