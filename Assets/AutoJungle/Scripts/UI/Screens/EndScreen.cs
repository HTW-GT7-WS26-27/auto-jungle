using System.Linq;
using TMPro;
using UnityEngine;

namespace AutoJungle
{
    public class EndScreen : ScreenView
    {
        [SerializeField] TMP_Text title, summary;
        [SerializeField] Transform team;
        [SerializeField] UiButton endless, newRun, toTitle;

        protected override void Setup() { endless.OnClick(Game.ContinueEndless); newRun.OnClick(Game.StartRun); toTitle.OnClick(Game.ToTitle); }

        public void Show(bool victory, int wins, int best)
        {
            title.text = victory ? "You rule the jungle!" : "Run over"; summary.text = $"Battles won: {wins}. Best run: {best}."; endless.gameObject.SetActive(victory);
            var animals = Game.Run.Team.ToList(); var rows = Rows.Fill<TeamPortrait>(team, animals.Count);
            for (int i = 0; i < rows.Length; i++) rows[i].Set(animals[i], Game.Catalog.Icon(animals[i].Def.Model));
        }
    }
}
