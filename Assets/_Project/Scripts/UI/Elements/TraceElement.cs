using UnityEngine;
using UnityEngine.UIElements;

namespace SynapseWorld.UI.Elements
{
    // A rolling activity trace: the most recent samples scroll in from the right.
    internal sealed class TraceElement : VisualElement
    {
        private readonly float[] _samples;
        private int _head;
        private float _ceiling = 1e-3f;

        public TraceElement(int capacity)
        {
            _samples = new float[Mathf.Max(8, capacity)];
            AddToClassList("sw-trace");
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        public void Push(float value)
        {
            _samples[_head] = value;
            _head = (_head + 1) % _samples.Length;
            MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext context)
        {
            var r = contentRect;
            if (r.width < 2f) return;
            var max = 1e-3f;
            foreach (var v in _samples) max = Mathf.Max(max, Mathf.Abs(v));
            _ceiling = Mathf.Max(max, _ceiling * 0.98f);
            var p = context.painter2D;
            p.strokeColor = resolvedStyle.color;
            p.lineWidth = 1.2f;
            p.lineJoin = LineJoin.Round;
            p.BeginPath();
            var n = _samples.Length;
            for (var i = 0; i < n; i++)
            {
                var v = _samples[(_head + i) % n] / _ceiling;
                var point = new Vector2(r.x + r.width * i / (n - 1), r.yMax - 2f - Mathf.Clamp01(v) * (r.height - 4f));
                if (i == 0) p.MoveTo(point); else p.LineTo(point);
            }

            p.Stroke();
        }
    }
}
