using TMPro;
using UnityEngine;

namespace AutoJungle
{
    public class ResultScreen : ScreenView
    {
        [SerializeField] TMP_Text title, heartNote, total, breakdown;
        [SerializeField] BattleReportView report;
        [SerializeField] UiButton next;

        protected override void Setup() => next.OnClick(Game.AfterResult);

        public void Show(RunState.Payout pay, BattleReport r)
        {
            int hearts = Game.Run.Hearts; title.text = r.Won ? "Victory!" : "Defeated";
            heartNote.gameObject.SetActive(!r.Won); heartNote.text = hearts == 1 ? "You lost a heart. Only one left." : $"You lost a heart. {hearts} left.";
            report.Show(r, Game.Catalog);
            total.text = $"+{pay.Total} gold";
            breakdown.text = $"{pay.Base} income" + (pay.Win > 0 ? $", {pay.Win} for winning" : "") + (pay.Interest > 0 ? $", {pay.Interest} interest" : "") + (pay.Relics > 0 ? $", {pay.Relics} from relics" : "");
        }
    }
}
