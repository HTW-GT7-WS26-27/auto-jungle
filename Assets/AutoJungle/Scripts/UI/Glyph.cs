using UnityEngine;
using UnityEngine.UIElements;

namespace AutoJungle
{
    /// <summary>Small icons. Stars and coins are UI pack images set in Game.uss; the pack has no heart, so that one is drawn here.</summary>
    public class Glyph : VisualElement
    {
        public enum Kind { Star, Heart, Coin }
        readonly Color color;

        public Glyph(Kind k, Color c, float size)
        {
            color = c; style.width = size; style.height = size; style.flexShrink = 0; pickingMode = PickingMode.Ignore;
            if (k == Kind.Heart) { generateVisualContent += Draw; return; }
            AddToClassList(k == Kind.Star ? "glyph--star" : "glyph--coin"); if (k == Kind.Star) style.height = size * 120 / 128;
        }

        void Draw(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D; float w = contentRect.width, r = w / 2;
            p.fillColor = color; p.strokeColor = Palette.Ink; p.lineWidth = Mathf.Max(1.5f, w * .07f); p.lineJoin = LineJoin.Round;
            p.BeginPath();
            p.MoveTo(new Vector2(r, w * .9f));
            p.BezierCurveTo(new Vector2(-w * .18f, w * .5f), new Vector2(w * .15f, -w * .08f), new Vector2(r, w * .3f));
            p.BezierCurveTo(new Vector2(w * .85f, -w * .08f), new Vector2(w * 1.18f, w * .5f), new Vector2(r, w * .9f));
            p.ClosePath(); p.Fill(); p.Stroke();
        }
    }
}
