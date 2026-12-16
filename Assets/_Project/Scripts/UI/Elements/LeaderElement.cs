using UnityEngine;
using UnityEngine.UIElements;

namespace SynapseWorld.UI.Elements
{
    // The thin line of an annotation: from a point on the thing, at an angle, then level to its label.
    internal sealed class LeaderElement : VisualElement
    {
        private Vector2 _from, _to;

        public LeaderElement()
        {
            AddToClassList("sw-leader");
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        public void Set(Vector2 from, Vector2 to)
        {
            if ((from - _from).sqrMagnitude < 0.04f && (to - _to).sqrMagnitude < 0.04f) return;
            _from = from;
            _to = to;
            MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext context)
        {
            var p = context.painter2D;
            p.strokeColor = resolvedStyle.color;
            p.fillColor = resolvedStyle.color;
            p.lineWidth = 1f;
            p.lineJoin = LineJoin.Round;
            var rise = Mathf.Abs(_to.y - _from.y);
            var elbow = new Vector2(_from.x + Mathf.Sign(_to.x - _from.x) * Mathf.Min(rise, Mathf.Abs(_to.x - _from.x)), _to.y);
            p.BeginPath();
            p.MoveTo(_from);
            p.LineTo(elbow);
            p.LineTo(_to);
            p.Stroke();
            p.BeginPath();
            p.Arc(_from, 1.8f, 0f, 360f);
            p.Fill();
        }
    }
}
