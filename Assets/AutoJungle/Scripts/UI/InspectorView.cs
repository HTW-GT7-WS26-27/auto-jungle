using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AutoJungle
{
    /// <summary>Details of the selected animal, with training and selling.</summary>
    public class InspectorView : MonoBehaviour
    {
        [SerializeField] Image picture;
        [SerializeField] TMP_Text animalName, abilityName, abilityText;
        [SerializeField] StarsView stars;
        [SerializeField] TraitChip tribe, role;
        [SerializeField] StatLine health, attack, speed, reach, training;
        [SerializeField] Transform items;
        [SerializeField] UiButton train, sell;
        GameController game;

        public void Init(GameController g) { game = g; train.OnClick(g.TrainSelected); sell.OnClick(g.SellSelected); }

        public void Refresh()
        {
            var v = game.Selected; bool on = v && v.Spec != null; gameObject.SetActive(on); if (!on) return;
            var run = game.Run; var s = v.Spec; var own = v.Owned; var d = s.Def;
            picture.sprite = game.Catalog.Icon(d.Model); animalName.text = s.Boss ? EnemyGen.BossName(run.Battle) : d.Name; stars.Set(s.Star);
            tribe.Set(GameData.TraitIndex(d.Tribe)); role.Set(GameData.TraitIndex(d.Role));

            // An animal on the bench gets no synergies.
            var counts = own != null ? run.TraitCounts : BattleSim.CountTraits(run.Enemies.Select(e => e.Def));
            var m = BattleSim.TotalMods(s, own != null && !own.OnBoard ? new int[counts.Length] : counts, own != null ? run.TeamMods : null);
            health.Value = $"{BattleSim.MaxHpOf(s, m):0}"; attack.Value = $"{BattleSim.AtkOf(s, m):0}";
            speed.Value = $"{(1 + m.Haste) / d.Interval:0.00}"; reach.Value = d.Melee ? "Melee" : "Ranged";
            training.gameObject.SetActive(s.Train > 0); training.Value = $"{s.Train} of {GameData.MaxTrain}";
            abilityName.text = d.AbilityName; abilityText.text = d.AbilityText;

            var slots = Rows.Fill<ItemSlot>(items, own != null ? GameData.MaxItems : s.Items.Count);
            for (int i = 0; i < slots.Length; i++)
            {
                if (i < s.Items.Count) slots[i].Set(game.Catalog.Icon(s.Items[i].Icon), s.Items[i].Name, s.Items[i].Mods.Describe());
                else slots[i].Set(null, "Empty item slot", "Drag an item here from your bag, onto the animal.");
            }
            bool mine = own != null && game.Phase == Phase.Shop; train.gameObject.SetActive(mine); sell.gameObject.SetActive(mine); if (!mine) return;
            int cost = run.TrainCost(own); train.Text = cost < 0 ? "Fully trained" : $"Train +12% stats ({cost}g)"; train.Alt = cost < 0 || run.Gold < cost;
            sell.Text = $"Sell for {run.SellValue(own)}g";
        }
    }
}
