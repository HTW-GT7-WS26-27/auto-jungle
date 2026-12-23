using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AutoJungle
{
    /// <summary>One past battle in the shop's history tab: its number on green for a win or red for a loss. Click it to see that battle's stats.</summary>
    public class HistoryChip : MonoBehaviour
    {
        [SerializeField] Image body;
        [SerializeField] TMP_Text label;
        [Tooltip("Shown on the battle whose stats are open")] [SerializeField] Behaviour selectedMark;
        [SerializeField] Color won, lost;

        public void Set(BattleReport r, bool selected, Action onClick)
        {
            body.color = r.Won ? won : lost; label.text = r.Battle.ToString(); selectedMark.enabled = selected;
            var b = GetComponent<Button>(); b.onClick.RemoveAllListeners(); b.onClick.AddListener(() => onClick());
            if (TryGetComponent<TooltipTrigger>(out var tip))
                tip.Set($"Battle {r.Battle}", (r.Won ? "Won" : "Lost") + (EnemyGen.IsBoss(r.Battle) ? $" against the boss {r.Enemy}" : "") + ". Click to see its stats.");
        }
    }
}
