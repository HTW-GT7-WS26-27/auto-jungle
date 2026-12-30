using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AutoJungle
{
    /// <summary>One past run in the run history.</summary>
    public class RunRow : MonoBehaviour
    {
        [SerializeField] Image badge;
        [SerializeField] TMP_Text result, reached, date, collections, noRelics;
        [SerializeField] Transform hearts, team, relics;
        [SerializeField] Color wonColor, lostColor, heartFull, heartLost;

        public void Set(RunRecord r, AssetCatalog catalog)
        {
            badge.color = r.Won ? wonColor : lostColor;
            result.text = r.Won ? "Victory" : "Defeat";
            reached.text = r.Endless ? $"Endless: battle {r.Battle}" : r.Won ? $"All {GameData.FinalBattle} battles" : $"Battle {r.Battle} of {GameData.FinalBattle}";
            var when = r.When; var wins = $"{r.Wins} {(r.Wins == 1 ? "battle" : "battles")} won";
            date.text = when == System.DateTime.MinValue ? wins : $"{when:d MMM yyyy, HH:mm}  ·  {wins}";
            collections.text = string.Join(" + ", r.Collections.Where(c => c >= 0 && c < GameData.CollectionCount).Select(c => GameData.Collections[c].Name));

            var heartRow = Rows.Fill<Image>(hearts, Mathf.Max(GameData.StartHearts, r.Hearts));
            for (int i = 0; i < heartRow.Length; i++) heartRow[i].color = i < r.Hearts ? heartFull : heartLost;

            // Content can change between versions: anything no longer in the game is left out.
            var animals = r.Team.Select(a => (Rec: a, Def: GameData.Animals.FirstOrDefault(d => d.Id == a.Id))).Where(a => a.Def != null).ToList();
            var portraits = Rows.Fill<TeamPortrait>(team, animals.Count);
            for (int i = 0; i < portraits.Length; i++)
            {
                var (rec, def) = animals[i]; portraits[i].Set(def, rec.Star, catalog.Icon(def.Model));
                var lines = new System.Collections.Generic.List<string> { def.Mythic ? "Mythic" : GameData.Collection(def.Tribe).Name + " " + def.Role, $"{rec.Star}-star" + (rec.Train > 0 ? $", trained {rec.Train}x" : "") };
                if (rec.Items.Count > 0) lines.Add("Items: " + string.Join(", ", rec.Items));
                portraits[i].GetComponent<TooltipTrigger>()?.Set(def.Name, string.Join("\n", lines));
            }

            var owned = r.Relics.Select(n => GameData.Relics.FirstOrDefault(x => x.Name == n)).Where(x => x != null).ToList();
            noRelics.gameObject.SetActive(owned.Count == 0);
            var icons = Rows.Fill<Image>(relics, owned.Count);
            for (int i = 0; i < icons.Length; i++) { icons[i].sprite = catalog.Icon(owned[i].Icon); icons[i].GetComponent<TooltipTrigger>().Set(owned[i].Name, owned[i].Description); }
        }
    }
}
