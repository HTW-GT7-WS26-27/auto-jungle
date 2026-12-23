using System.Collections.Generic;
using UnityEngine;

namespace AutoJungle
{
    /// <summary>Choose a relic after an even-numbered win. After a boss, a Mythic Egg is offered too.</summary>
    public class DraftScreen : ScreenView
    {
        [SerializeField] Transform choices;
        [SerializeField] string eggIcon = "egg";
        protected override void Setup() { }

        public void Show(List<RelicDef> relics, bool egg)
        {
            var cards = Rows.Fill<RelicCard>(choices, relics.Count + (egg ? 1 : 0));
            for (int i = 0; i < relics.Count; i++) { var r = relics[i]; cards[i].Set(r, Game.Catalog.Icon(r.Icon), () => Game.PickRelic(r)); }
            if (egg)
                cards[relics.Count].Set("Mythic Egg", "Hatches into a random Mythic animal, far stronger than anything in the shop.",
                    Game.Catalog.Icon(eggIcon), Color.Lerp(Color.white, Palette.Mythic, .55f), Game.PickEgg);
        }
    }
}
