using UnityEngine;
using UnityEngine.UIElements;

namespace SynapseWorld.UI.Elements
{
    // A thin ring with four ticks, like the mark a microscopist draws round a specimen. Coloured by the text colour.
    internal sealed class MarkerElement : VisualElement
    {
        public MarkerElement()
        {
            AddToClassList("sw-marker");
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        private void Draw(MeshGenerationContext context)
        {
            var p = context.painter2D;
            var r = contentRect;
            var centre = r.center;
            var radius = Mathf.Min(r.width, r.height) * 0.5f - 2.5f;
            p.strokeColor = resolvedStyle.color;
            p.lineWidth = 1.25f;
            p.BeginPath();
            p.Arc(centre, radius, 0f, 360f);
            p.Stroke();
            foreach (var d in new[] { Vector2.up, Vector2.down, Vector2.left, Vector2.right })
            {
                p.BeginPath();
                p.MoveTo(centre + d * radius);
                p.LineTo(centre + d * (radius + 2.5f));
                p.Stroke();
            }
        }
    }
}
