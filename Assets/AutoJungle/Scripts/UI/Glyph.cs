using UnityEngine;
using UnityEngine.UIElements;

namespace AutoJungle
{
    /// <summary>Small vector icons, since the UI pack folder ships only preview sheets.</summary>
    public class Glyph : VisualElement
    {
        public enum Kind { Star, Heart, Coin }
        readonly Kind kind; Color color;

        public Glyph(Kind k, Color c, float size)
        {
            kind = k; color = c; style.width = size; style.height = size; style.flexShrink = 0; pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        void Draw(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D; float w = contentRect.width, r = w / 2; var c = new Vector2(r, r);
            p.fillColor = color; p.strokeColor = Palette.Ink; p.lineWidth = Mathf.Max(1.5f, w * .07f); p.lineJoin = LineJoin.Round;
            p.BeginPath();
            if (kind == Kind.Coin) p.Arc(c, r * .84f, 0, 360);
            else if (kind == Kind.Star)
            {
                for (int i = 0; i < 10; i++)
                {
                    float a = (i * 36 - 90) * Mathf.Deg2Rad, d = i % 2 == 0 ? r * .92f : r * .48f;
                    var v = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d;
                    if (i == 0) p.MoveTo(v); else p.LineTo(v);
                }
            }
            else
            {
                p.MoveTo(new Vector2(r, w * .9f));
                p.BezierCurveTo(new Vector2(-w * .18f, w * .5f), new Vector2(w * .15f, -w * .08f), new Vector2(r, w * .3f));
                p.BezierCurveTo(new Vector2(w * .85f, -w * .08f), new Vector2(w * 1.18f, w * .5f), new Vector2(r, w * .9f));
            }
            p.ClosePath(); p.Fill(); p.Stroke();
            if (kind != Kind.Coin) return;
            p.BeginPath(); p.Arc(c, r * .5f, 0, 360); p.strokeColor = Palette.Hex(0xD99A1C); p.Stroke();
        }
    }
}
