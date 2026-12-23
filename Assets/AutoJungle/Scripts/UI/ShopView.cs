using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AutoJungle
{
    /// <summary>The shop bar along the bottom, which slides away during battle and doubles as the sell zone.
    /// Its history tab swaps the offers for the stats of past battles and grows the bar to fit them.</summary>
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
        [Header("Tabs")]
        [SerializeField] UiButton shopTab, historyTab;
        [Tooltip("Hidden while the history tab is open")] [SerializeField] GameObject[] shopParts;
        [SerializeField] HistoryView history;
        [Tooltip("Space around the history content inside the bar")] [SerializeField] float historyMargin = 28;
        GameController game; float shownY, shopHeight; bool away, showHistory;

        public RectTransform Panel => panel;

        public void Init(GameController g)
        {
            game = g; shownY = panel.anchoredPosition.y; shopHeight = panel.sizeDelta.y;
            shopTab.OnClick(() => ShowTab(false)); historyTab.OnClick(() => ShowTab(true)); history.Init(g); ShowTab(false);
            reroll.OnClick(g.Reroll); freeze.OnClick(g.ToggleFreeze); expand.OnClick(g.Expand); fight.OnClick(g.StartBattle);
            for (int i = 0; i < animals.Length; i++) { int n = i; animals[i].Init(g, n); }
            for (int i = 0; i < items.Length; i++) { int n = i; items[i].Init(g, n); }
            ShowSell(null, false);
        }

        void Update()
        {
            if (forced) sellZone.alpha = .8f + .15f * Mathf.Sin(Time.unscaledTime * 4);
            float k = 1 - Mathf.Exp(-12 * Time.unscaledDeltaTime);
            var p = panel.anchoredPosition; p.y = Mathf.Lerp(p.y, away ? shownY - slideDistance : shownY, k); panel.anchoredPosition = p;
            float h = showHistory ? Mathf.Max(shopHeight, LayoutUtility.GetPreferredHeight((RectTransform)history.transform) + historyMargin) : shopHeight;
            var s = panel.sizeDelta; s.y = Mathf.Lerp(s.y, h, k); panel.sizeDelta = s;
        }

        public void Refresh()
        {
            var run = game.Run; away = game.Phase != Phase.Shop;
            // Each new shop opens on the offers.
            if (away) { if (showHistory) ShowTab(false); return; }
            if (showHistory) history.Refresh();
            reroll.Text = run.FreeRerolls > 0 ? $"Free reroll x{run.FreeRerolls}" : $"Reroll ({RunState.RerollCost}g)";
            reroll.Alt = run.FreeRerolls == 0 && run.Gold < RunState.RerollCost;
            freeze.Text = run.Frozen ? "Unfreeze" : "Freeze";
            expand.Text = run.CapCost < 0 ? "Team at max" : $"Team slot ({run.CapCost}g)"; expand.Alt = run.CapCost < 0 || run.Gold < run.CapCost;
            teamCount.text = $"Team {run.TeamCount}/{run.Cap}"; teamCount.color = run.TeamCount < run.Cap ? teamShort : teamFull;
            fight.Alt = run.TeamCount == 0 || run.MustSell;
            if (run.MustSell) { teamCount.text = "Sell 1 animal"; teamCount.color = teamShort; }
            for (int i = 0; i < animals.Length; i++) animals[i].Set(run.Offers[i], run, game.Catalog);
            for (int i = 0; i < items.Length; i++) items[i].Set(run.ItemOffers[i], run, game.Catalog);
            RefreshInspected(); ShowSell(null, false);
        }

        void ShowTab(bool historyOpen)
        {
            showHistory = historyOpen; shopTab.Alt = historyOpen; historyTab.Alt = !historyOpen;
            foreach (var part in shopParts) part.SetActive(!historyOpen);
            history.gameObject.SetActive(historyOpen); if (historyOpen) history.Refresh();
        }

        public void RefreshInspected() { for (int i = 0; i < animals.Length; i++) animals[i].Inspected = i == game.InspectedIndex; }

        /// <summary>Shows the sell zone while an animal is dragged. It also stays up, pulsing, while the run needs a sale before it can go on.</summary>
        public void ShowSell(OwnedAnimal a, bool hover)
        {
            forced = a == null && game.Run != null && game.Run.MustSell && game.Phase == Phase.Shop;
            sellZone.gameObject.SetActive(a != null || forced);
            if (forced) sellText.text = "No room for everyone: drag an animal here, or select one and press Sell";
            else if (a != null) { sellText.text = $"Drop here to sell {a.Def.Name} for {game.Run.SellValue(a)} gold"; sellZone.alpha = hover ? 1 : .94f; }
        }
        bool forced;
    }
}
