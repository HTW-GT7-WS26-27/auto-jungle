using System.Collections.Generic;
using UnityEngine;

namespace AutoJungle
{
    public class DraftScreen : ScreenView
    {
        [SerializeField] Transform choices;
        protected override void Setup() { }

        public void Show(List<RelicDef> relics)
        {
            var cards = Rows.Fill<RelicCard>(choices, relics.Count);
            for (int i = 0; i < cards.Length; i++) { var r = relics[i]; cards[i].Set(r, Game.Catalog.Icon(r.Icon), () => Game.PickRelic(r)); }
        }
    }
}
