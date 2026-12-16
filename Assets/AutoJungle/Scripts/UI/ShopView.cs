using TMPro;
using UnityEngine;

namespace AutoJungle
{
    /// <summary>The shop bar along the bottom, which slides away during battle and doubles as the sell zone.</summary>
    public class ShopView : MonoBehaviour
    {
        [SerializeField] RectTransform panel;
        [SerializeField] UiButton reroll, freeze, expand, fight;
        [SerializeField] TMP_Text teamCount;
        [SerializeField] Color teamFull, teamShort;
        [SerializeField] AnimalCard[] animals;
        [SerializeField] ItemCard[] items;
        [SerializeField] CanvasGroup sellZone; [SerializeField] TMP_Text sellText;
        [SerializeField] float slideDistance = 340;
        GameController game; float shownY; bool away;

        public RectTransform Panel => panel;

        public void Init(GameController g)
        {
            game = g; shownY = panel.anchoredPosition.y;
            reroll.OnClick(g.Reroll); freeze.OnClick(g.ToggleFreeze); expand.OnClick(g.Expand); fight.OnClick(g.StartBattle);
            for (int i = 0; i < animals.Length; i++) { int n = i; animals[i].Init(g, n); }
            for (int i = 0; i < items.Length; i++) { int n = i; items[i].Init(() => g.BuyItem(n)); }
            ShowSell(null, false);
        }

        void Update()
        {
            var p = panel.anchoredPosition; p.y = Mathf.Lerp(p.y, away ? shownY - slideDistance : shownY, 1 - Mathf.Exp(-12 * Time.unscaledDeltaTime)); panel.anchoredPosition = p;
        }

        public void Refresh()
        {
            var run = game.Run; away = game.Phase != Phase.Shop; if (away) return;
            reroll.Text = run.FreeRerolls > 0 ? $"Free reroll x{run.FreeRerolls}" : $"Reroll ({RunState.RerollCost}g)";
            reroll.Alt = run.FreeRerolls == 0 && run.Gold < RunState.RerollCost;
            freeze.Text = run.Frozen ? "Unfreeze" : "Freeze";
            expand.Text = run.CapCost < 0 ? "Team at max" : $"Team slot ({run.CapCost}g)"; expand.Alt = run.CapCost < 0 || run.Gold < run.CapCost;
            teamCount.text = $"Team {run.TeamCount}/{run.Cap}"; teamCount.color = run.TeamCount < run.Cap ? teamShort : teamFull;
            fight.Alt = run.TeamCount == 0;
            for (int i = 0; i < animals.Length; i++) animals[i].Set(run.Offers[i], run, game.Catalog);
            for (int i = 0; i < items.Length; i++) items[i].Set(run.ItemOffers[i], run, game.Catalog);
            RefreshInspected(); ShowSell(null, false);
        }

        public void RefreshInspected() { for (int i = 0; i < animals.Length; i++) animals[i].Inspected = i == game.InspectedIndex; }

        public void ShowSell(OwnedAnimal a, bool hover)
        {
            sellZone.gameObject.SetActive(a != null); if (a == null) return;
            sellText.text = $"Drop here to sell {a.Def.Name} for {game.Run.SellValue(a)} gold"; sellZone.alpha = hover ? 1 : .94f;
        }
    }
}
