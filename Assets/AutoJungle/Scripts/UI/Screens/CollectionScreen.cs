using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

namespace AutoJungle
{
    /// <summary>Before a run: pick the two collections the shop will offer.</summary>
    public class CollectionScreen : ScreenView
    {
        [SerializeField] CollectionCard[] cards;
        [SerializeField] UiButton start, back;
        [SerializeField] TMP_Text hint;
        readonly List<Tribe> chosen = new List<Tribe>();

        protected override void Setup()
        {
            for (int i = 0; i < cards.Length; i++) { var t = (Tribe)i; cards[i].Init(this, GameData.Collections[i]); }
            start.OnClick(() => { if (chosen.Count == GameData.CollectionsPerRun) Game.StartRun(chosen.ToArray()); else Game.Sfx.Play("deny"); });
            back.OnClick(Game.ToTitle);
        }

        public void Show(IEnumerable<Tribe> last) { chosen.Clear(); chosen.AddRange(last.Take(GameData.CollectionsPerRun)); Refresh(); }

        /// <summary>Picks or drops a collection. Picking a third drops the one picked first.</summary>
        public void Toggle(Tribe t)
        {
            if (!chosen.Remove(t)) { chosen.Add(t); if (chosen.Count > GameData.CollectionsPerRun) chosen.RemoveAt(0); }
            Refresh();
        }

        void Refresh()
        {
            for (int i = 0; i < cards.Length; i++) cards[i].Set(chosen.Contains((Tribe)i), Game.Catalog);
            bool ready = chosen.Count == GameData.CollectionsPerRun; start.Alt = !ready;
            hint.text = ready ? $"Your shop will offer {string.Join(" and ", chosen.Select(t => GameData.Collection(t).Name))} animals."
                : $"Pick {GameData.CollectionsPerRun - chosen.Count} more.";
            if (RunSave.Exists) hint.text += "  <color=#FFB36B>Starting replaces your saved run.</color>";
        }
    }
}
