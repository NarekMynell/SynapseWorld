using UnityEngine;
using UnityEngine.UIElements;

namespace SynapseWorld.UI.Elements
{
    // Line icons drawn with the vector API, crisp at any scale and coloured by the element's text colour.
    internal sealed class GlyphElement : VisualElement
    {
        private Glyph _glyph;

        public GlyphElement(Glyph glyph, bool large = false)
        {
            _glyph = glyph;
            AddToClassList(large ? "sw-glyph-large" : "sw-glyph");
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        public void Set(Glyph glyph)
        {
            _glyph = glyph;
            MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext context)
        {
            var p = context.painter2D;
            var r = contentRect;
            var s = Mathf.Min(r.width, r.height) / 24f;
            var o = new Vector2(r.x + (r.width - 24f * s) * 0.5f, r.y + (r.height - 24f * s) * 0.5f);
            Vector2 P(float x, float y) => o + new Vector2(x, y) * s;
            p.strokeColor = resolvedStyle.color;
            p.fillColor = resolvedStyle.color;
            p.lineWidth = 1.5f * s;
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;

            void Line(params Vector2[] points)
            {
                p.BeginPath();
                p.MoveTo(points[0]);
                for (var i = 1; i < points.Length; i++) p.LineTo(points[i]);
                p.Stroke();
            }

            void Circle(Vector2 c, float radius, bool fill = false)
            {
                p.BeginPath();
                p.Arc(c, radius * s, 0f, 360f);
                if (fill) p.Fill(); else p.Stroke();
            }

            void Wave(float y, float amplitude, float x0, float x1, float cycles)
            {
                p.BeginPath();
                for (var i = 0; i <= 24; i++)
                {
                    var t = i / 24f;
                    var point = P(Mathf.Lerp(x0, x1, t), y + Mathf.Sin(t * cycles * Mathf.PI * 2f) * amplitude);
                    if (i == 0) p.MoveTo(point); else p.LineTo(point);
                }

                p.Stroke();
            }

            switch (_glyph)
            {
                case Glyph.Logo:
                    Circle(P(5f, 12f), 2.4f);
                    Circle(P(19f, 6f), 2.4f);
                    Circle(P(19f, 18f), 2.4f);
                    Line(P(7.3f, 11.2f), P(16.7f, 6.8f));
                    Line(P(7.3f, 12.8f), P(16.7f, 17.2f));
                    break;
                case Glyph.Select:
                    Line(P(6f, 4f), P(6f, 19f), P(10f, 15f), P(13f, 21f), P(15f, 20f), P(12f, 14f), P(18f, 14f), P(6f, 4f));
                    break;
                case Glyph.Touch:
                    Line(P(5f, 19f), P(17f, 7f));
                    Circle(P(18.5f, 5.5f), 1.6f, true);
                    Line(P(4f, 20f), P(6f, 18f));
                    break;
                case Glyph.Pipette:
                    Line(P(14f, 4f), P(20f, 10f));
                    Line(P(17f, 7f), P(7f, 17f), P(5f, 21f), P(9f, 19f), P(19f, 9f));
                    Line(P(10f, 14f), P(13f, 17f));
                    break;
                case Glyph.Heat:
                    Line(P(10f, 15f), P(10f, 4.5f), P(12f, 3f), P(14f, 4.5f), P(14f, 15f));
                    Circle(P(12f, 17.5f), 3.2f);
                    Line(P(12f, 9f), P(12f, 15f));
                    break;
                case Glyph.Light:
                    Circle(P(12f, 12f), 3.5f);
                    for (var i = 0; i < 8; i++)
                    {
                        var a = i * Mathf.PI / 4f;
                        Line(P(12f + Mathf.Cos(a) * 6.5f, 12f + Mathf.Sin(a) * 6.5f), P(12f + Mathf.Cos(a) * 9f, 12f + Mathf.Sin(a) * 9f));
                    }

                    break;
                case Glyph.Tap:
                    Circle(P(12f, 16f), 2f, true);
                    p.BeginPath();
                    p.Arc(P(12f, 16f), 6f * s, 200f, 340f);
                    p.Stroke();
                    p.BeginPath();
                    p.Arc(P(12f, 16f), 10f * s, 210f, 330f);
                    p.Stroke();
                    break;
                case Glyph.Air:
                    Wave(8f, 1.2f, 3f, 17f, 1f);
                    Wave(13f, 1.2f, 5f, 21f, 1f);
                    Wave(18f, 1.2f, 3f, 15f, 1f);
                    break;
                case Glyph.Remove:
                    Line(P(6f, 6f), P(18f, 18f));
                    Line(P(18f, 6f), P(6f, 18f));
                    break;
                case Glyph.Mate:
                    Circle(P(9f, 12f), 5f);
                    Circle(P(15f, 12f), 5f);
                    break;
                case Glyph.Day:
                    Circle(P(12f, 12f), 7f);
                    Line(P(12f, 12f), P(12f, 7.5f));
                    Line(P(12f, 12f), P(15.5f, 13.5f));
                    break;
                case Glyph.Play:
                    p.BeginPath();
                    p.MoveTo(P(8f, 5f));
                    p.LineTo(P(19f, 12f));
                    p.LineTo(P(8f, 19f));
                    p.ClosePath();
                    p.Fill();
                    break;
                case Glyph.Pause:
                    Line(P(9f, 6f), P(9f, 18f));
                    Line(P(15f, 6f), P(15f, 18f));
                    break;
                case Glyph.Neural:
                    Circle(P(6f, 7f), 1.8f, true);
                    Circle(P(6f, 17f), 1.8f, true);
                    Circle(P(13f, 12f), 1.8f, true);
                    Circle(P(19f, 6f), 1.8f, true);
                    Circle(P(19f, 18f), 1.8f, true);
                    Line(P(6f, 7f), P(13f, 12f), P(19f, 6f));
                    Line(P(6f, 17f), P(13f, 12f), P(19f, 18f));
                    break;
                case Glyph.Sound:
                    Line(P(4f, 10f), P(8f, 10f), P(12f, 6f), P(12f, 18f), P(8f, 14f), P(4f, 14f), P(4f, 10f));
                    p.BeginPath();
                    p.Arc(P(12f, 12f), 5f * s, -45f, 45f);
                    p.Stroke();
                    p.BeginPath();
                    p.Arc(P(12f, 12f), 8.5f * s, -45f, 45f);
                    p.Stroke();
                    break;
                case Glyph.Overview:
                    Line(P(4f, 9f), P(4f, 4f), P(9f, 4f));
                    Line(P(15f, 4f), P(20f, 4f), P(20f, 9f));
                    Line(P(20f, 15f), P(20f, 20f), P(15f, 20f));
                    Line(P(9f, 20f), P(4f, 20f), P(4f, 15f));
                    break;
                case Glyph.Follow:
                    Circle(P(12f, 12f), 6f);
                    Line(P(12f, 2f), P(12f, 6f));
                    Line(P(12f, 18f), P(12f, 22f));
                    Line(P(2f, 12f), P(6f, 12f));
                    Line(P(18f, 12f), P(22f, 12f));
                    break;
                case Glyph.Help:
                    Circle(P(12f, 12f), 9f);
                    p.BeginPath();
                    p.Arc(P(12f, 9.5f), 3f * s, 180f, 400f);
                    p.Stroke();
                    Line(P(12f, 12.5f), P(12f, 14f));
                    Circle(P(12f, 17.2f), 0.7f, true);
                    break;
                case Glyph.Nematode:
                    Wave(12f, 3.2f, 2.5f, 21.5f, 1.4f);
                    Circle(P(21.5f, 12f + Mathf.Sin(1.4f * Mathf.PI * 2f) * 3.2f), 0.9f, true);
                    break;
                case Glyph.Fly:
                    Circle(P(12f, 6f), 2f);
                    p.BeginPath();
                    p.Arc(P(12f, 13f), 3f * s, 0f, 360f);
                    p.Stroke();
                    Line(P(12f, 16f), P(12f, 21f));
                    Line(P(9.5f, 11f), P(3f, 7f), P(4f, 13f), P(9.5f, 13f));
                    Line(P(14.5f, 11f), P(21f, 7f), P(20f, 13f), P(14.5f, 13f));
                    Line(P(9f, 15f), P(5f, 19f));
                    Line(P(15f, 15f), P(19f, 19f));
                    break;
                case Glyph.Ascidian:
                    Circle(P(7f, 12f), 4f);
                    Circle(P(7.5f, 11f), 0.9f, true);
                    Wave(12f, 2.2f, 11f, 22f, 1.1f);
                    break;
                case Glyph.Food:
                    // An apple.
                    p.BeginPath();
                    p.MoveTo(P(12f, 8f));
                    p.BezierCurveTo(P(8f, 5f), P(3.5f, 8f), P(4.5f, 13.5f));
                    p.BezierCurveTo(P(5.4f, 18.5f), P(9f, 21.5f), P(12f, 19.8f));
                    p.BezierCurveTo(P(15f, 21.5f), P(18.6f, 18.5f), P(19.5f, 13.5f));
                    p.BezierCurveTo(P(20.5f, 8f), P(16f, 5f), P(12f, 8f));
                    p.ClosePath();
                    p.Stroke();
                    Line(P(12f, 8f), P(12.6f, 4f));
                    Line(P(13f, 5.4f), P(16.4f, 3.4f));
                    break;
                case Glyph.Climate:
                    // The sun, and a thermometer beside it.
                    p.BeginPath();
                    p.Arc(P(8f, 9f), 3.4f * s, 0f, 360f);
                    p.Stroke();
                    for (var i = 0; i < 8; i++)
                    {
                        var a = i * Mathf.PI / 4f;
                        Line(P(8f + Mathf.Cos(a) * 5.4f, 9f + Mathf.Sin(a) * 5.4f), P(8f + Mathf.Cos(a) * 7.2f, 9f + Mathf.Sin(a) * 7.2f));
                    }

                    Line(P(17f, 15f), P(17f, 6.5f), P(18.5f, 5f), P(20f, 6.5f), P(20f, 15f));
                    Circle(P(18.5f, 17.8f), 3f);
                    break;
                case Glyph.Tank:
                    Line(P(3.5f, 6f), P(3.5f, 19f), P(20.5f, 19f), P(20.5f, 6f), P(3.5f, 6f));
                    Line(P(3.5f, 14.5f), P(8f, 13f), P(13f, 15f), P(20.5f, 13.5f));
                    Line(P(8.5f, 13f), P(7.5f, 9.5f));
                    Line(P(9f, 13f), P(11f, 9f));
                    break;
                case Glyph.Annelid:
                    Circle(P(12f, 12f), 6.5f);
                    Line(P(5.5f, 12f), P(18.5f, 12f));
                    Circle(P(10f, 8.5f), 0.8f, true);
                    Circle(P(14f, 8.5f), 0.8f, true);
                    Line(P(6f, 15f), P(2.5f, 17f));
                    Line(P(18f, 15f), P(21.5f, 17f));
                    Line(P(7f, 17f), P(4f, 20f));
                    Line(P(17f, 17f), P(20f, 20f));
                    break;
            }
        }
    }
}
