using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AutoJungle
{
    /// <summary>Hearts, gold, battle track, relics, synergies, bag and battle speed.</summary>
    public class HudView : MonoBehaviour
    {
        [SerializeField] Image[] hearts;
        [SerializeField] Color heartFull, heartLost;
        [SerializeField] TMP_Text gold, battle, boss;
        [SerializeField] TooltipTrigger goldTip;
        [SerializeField] BattlePip[] track;
        [SerializeField] Transform relics, traits;
        [SerializeField] GameObject bag; [SerializeField] Transform bagGrid;
        [SerializeField] GameObject battleBar; [SerializeField] UiButton[] speeds;
        [SerializeField] UiButton menu;
        GameController game; float goldPop;

        public void Init(GameController g)
        {
            game = g; menu.OnClick(g.TogglePause);
            for (int i = 0; i < speeds.Length; i++) { int s = 1 << i; speeds[i].OnClick(() => g.SetSpeed(s)); }
        }

        public void PopGold() => goldPop = 1;
        void Update() { goldPop = Mathf.MoveTowards(goldPop, 0, Time.unscaledDeltaTime * 5); gold.transform.localScale = Vector3.one * (1 + .4f * goldPop); }

        public void Refresh()
        {
            var run = game.Run; bool shopping = game.Phase == Phase.Shop;
            for (int i = 0; i < hearts.Length; i++)
            {
                hearts[i].gameObject.SetActive(i < Mathf.Max(GameData.StartHearts, run.Hearts)); hearts[i].color = i < run.Hearts ? heartFull : heartLost;
            }
            gold.text = run.Gold.ToString();
            goldTip.Set("Gold", $"After each battle you earn {run.PayoutFor(true).Base} gold, more for winning, and 1 for every 10 you have saved (up to 3).");
            battle.text = run.Battle <= GameData.FinalBattle ? $"Battle {run.Battle} of {GameData.FinalBattle}" : $"Endless battle {run.Battle}";
            boss.gameObject.SetActive(run.IsBoss); if (run.IsBoss) boss.text = "Boss: " + EnemyGen.BossName(run.Battle);
            for (int i = 0; i < track.Length; i++)
                track[i].Set(i < game.History.Count ? (game.History[i] ? BattlePip.State.Won : BattlePip.State.Lost) : i + 1 == run.Battle ? BattlePip.State.Now : BattlePip.State.Ahead);

            var slots = Rows.Fill<ItemSlot>(relics, run.Relics.Count);
            for (int i = 0; i < slots.Length; i++) { var r = run.Relics[i]; slots[i].Set(game.Catalog.Icon(r.Icon), r.Name, r.Description); }

            // The run's two collections, then each kind of bond the team has formed.
            var counts = run.CollectionCounts;
            var bonds = run.TeamBonds.GroupBy(b => b.Def).OrderBy(g => System.Array.IndexOf(GameData.Bonds, g.Key)).ToList();
            var rows = Rows.Fill<TraitRow>(traits, run.Collections.Length + bonds.Count);
            for (int i = 0; i < run.Collections.Length; i++) rows[i].SetCollection(GameData.Collection(run.Collections[i]), counts[(int)run.Collections[i]]);
            for (int i = 0; i < bonds.Count; i++) rows[run.Collections.Length + i].SetBond(bonds[i].Key, bonds[i].Count());

            bag.SetActive(shopping && run.Bag.Count > 0);
            var items = Rows.Fill<BagItem>(bagGrid, run.Bag.Count);
            for (int i = 0; i < items.Length; i++) items[i].Set(game.UI, run.Bag[i], game.Catalog.Icon(run.Bag[i].Icon));

            battleBar.SetActive(game.Phase == Phase.Battle);
            for (int i = 0; i < speeds.Length; i++) speeds[i].Alt = game.Speed == 1 << i;
        }

        public void ShowArmed(ItemDef item) { foreach (var b in bagGrid.GetComponentsInChildren<BagItem>()) b.ShowArmed(item != null && b.Item == item); }
    }
}
