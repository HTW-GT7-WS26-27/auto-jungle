using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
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
        [Tooltip("How to buy, shown for an animal in the shop")] [SerializeField] TMP_Text buyHint;
        GameController game;

        public void Init(GameController g) { game = g; train.OnClick(g.TrainSelected); sell.OnClick(g.SellSelected); }

        /// <summary>The selected animal of yours, if the pointer is over one of its empty item slots.</summary>
        public OwnedAnimal SlotTarget(PointerEventData e)
        {
            var own = game.Selected ? game.Selected.Owned : null; var hit = e.pointerCurrentRaycast.gameObject;
            if (own == null || !gameObject.activeInHierarchy || !hit || !hit.transform.IsChildOf(items)) return null;
            var slot = hit.GetComponentInParent<ItemSlot>(); return slot && slot.Empty ? own : null;
        }

        static string Gloss(string g) => string.IsNullOrEmpty(g) ? "" : "\n" + g;

        public void Refresh()
        {
            var v = game.Selected; var offer = game.InspectedOffer; bool on = offer != null || v && v.Spec != null; gameObject.SetActive(on); if (!on) return;
            var run = game.Run; var s = offer != null ? new UnitSpec { Def = offer } : v.Spec; var own = offer != null ? null : v.Owned; var d = s.Def;
            picture.sprite = game.Catalog.Icon(d.Model); animalName.text = s.Boss ? EnemyGen.BossName(run.Battle) : d.Name; stars.Set(s.Star); stars.SetMythic(d.Mythic);
            tribe.Set(GameData.TraitIndex(d.Tribe)); role.Set(GameData.TraitIndex(d.Role));

            // An animal on the bench or in the shop gets no perks or bonds.
            bool fielded = offer == null && (own == null || own.OnBoard);
            var counts = !fielded ? new int[GameData.CollectionCount] : own != null ? run.CollectionCounts : BattleSim.CountCollections(run.Enemies.Select(e => e.Def));
            var bonds = !fielded ? new List<Bond>() : (own != null ? run.TeamBonds : BattleSim.BondsOf(run.Enemies)).Where(b => b.Has(s.Cell)).ToList();
            var side = !fielded ? new List<UnitSpec> { s } : own != null ? run.Team.Select(a => a.ToSpec()).ToList() : run.Enemies;
            var m = BattleSim.TotalMods(s, counts, own != null || offer != null ? run.TeamMods : null, bonds, fielded ? BattleSim.Shared(side.FirstOrDefault(x => x.Cell == s.Cell) ?? s, side) : null);
            health.Value = $"{BattleSim.MaxHpOf(s, m):0}"; attack.Value = $"{BattleSim.AtkOf(s, m):0}";
            speed.Value = $"{(1 + m.Haste) / d.Interval:0.00}"; reach.Value = d.Melee ? "Melee" : "Ranged";
            training.gameObject.SetActive(s.Train > 0); training.Value = $"{s.Train} of {GameData.MaxTrain}";
            abilityName.text = d.Passive ? d.AbilityName + " <size=70%><color=#9AA3AD>(passive)</color></size>" : d.AbilityName;
            abilityText.text = d.FullText(s.Star) + string.Concat(bonds.Select(b => $"\n<size=88%><color=#2E9E8F><b>{b.Def.Name}:</b> {b.Def.Text}</color></size>"));

            buyHint.gameObject.SetActive(offer != null); items.gameObject.SetActive(offer == null);
            if (offer != null) buyHint.text = run.Gold < d.Tier ? $"Costs {d.Tier} gold. You have {run.Gold}." : $"Drag onto a circle to buy ({d.Tier}g)";
            var slots = Rows.Fill<ItemSlot>(items, own != null ? GameData.ItemSlots(d) : s.Items.Count);
            for (int i = 0; i < slots.Length; i++)
            {
                if (i < s.Items.Count) slots[i].Set(game.Catalog.Icon(s.Items[i].Icon), s.Items[i].Name, s.Items[i].Description + Gloss(s.Items[i].Glossary));
                else slots[i].Set(null, "Empty item slot", "Drag an item here from the shop or your bag to equip it.");
            }
            bool mine = own != null && game.Phase == Phase.Shop; train.gameObject.SetActive(mine); sell.gameObject.SetActive(mine); if (!mine) return;
            int cost = run.TrainCost(own); train.Text = cost < 0 ? "Fully trained" : $"Train +12% stats ({cost}g)"; train.Alt = cost < 0 || run.Gold < cost;
            sell.Text = $"Sell for {run.SellValue(own)}g";
        }
    }
}
