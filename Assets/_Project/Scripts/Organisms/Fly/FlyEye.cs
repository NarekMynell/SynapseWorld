using SynapseWorld.Habitat;
using UnityEngine;

namespace SynapseWorld.Organisms.Fly
{
    // Both compound eyes as a coarse mosaic of facets, and the one feature the body needs from them: looming, the
    // expansion of something that comes closer, computed with the standard detector (Klapoetke et al. 2017; von Reyn
    // et al. 2017).
    internal sealed class FlyEye
    {
        private const int Columns = 12;
        private const int Rows = 8;
        private const float Range = 120f;
        // Approach rates (speed over distance, 1/s) at which looming cells begin to respond and saturate.
        private const float LoomOnset = 12f;
        private const float LoomFull = 60f;
        // What closes in no faster than two flies walk toward each other is another fly coming up, or the fly's own step
        // toward a stem: looming cells answer fast expansion (von Reyn et al. 2017), mm/s.
        private const float WalkingPace = 50f;
        private const float NeverSampled = -1f;
        // How often each facet is looked through, 1/s.
        private const float LookRate = 30f;

        private readonly Vector3[] _directions = new Vector3[2 * Columns * Rows];
        private readonly float[] _distance = new float[2 * Columns * Rows];
        private readonly Collider[] _object = new Collider[2 * Columns * Rows];
        private readonly float[] _approach = new float[2 * Columns * Rows];
        private readonly float[] _sampled = new float[2 * Columns * Rows];
        private readonly int _mask;
        private int _cursor;
        private float _due;

        public FlyEye()
        {
            _mask = LayerMask.GetMask(HabitatLayers.Habitat, HabitatLayers.Foliage, HabitatLayers.Organisms);
            for (var eye = 0; eye < 2; eye++)
            {
                var side = eye == 0 ? -1f : 1f;
                for (var r = 0; r < Rows; r++)
                {
                    for (var col = 0; col < Columns; col++)
                    {
                        var elevation = Mathf.Lerp(-55f, 70f, r / (Rows - 1f)) * Mathf.Deg2Rad;
                        var azimuth = Mathf.Lerp(-15f, 165f, col / (Columns - 1f)) * Mathf.Deg2Rad;
                        var index = (eye * Rows + r) * Columns + col;
                        _directions[index] = new Vector3(Mathf.Sin(azimuth) * side * Mathf.Cos(elevation), Mathf.Sin(elevation), Mathf.Cos(azimuth) * Mathf.Cos(elevation));
                        _distance[index] = Range;
                        _sampled[index] = NeverSampled;
                    }
                }
            }
        }

        // Looks through the facets in turn, as many as the time that has passed asks for but no more than half of them, and
        // gives the share of each eye that sees fast expansion, 0..1.
        public void Look(Vector3 position, Quaternion rotation, float time, float seconds, out float left, out float right)
        {
            var half = _directions.Length / 2;
            _due = Mathf.Min(_due + seconds * LookRate * _directions.Length, half);
            var looks = (int)_due;
            _due -= looks;
            for (var k = 0; k < looks; k++)
            {
                var i = _cursor;
                _cursor = (_cursor + 1) % _directions.Length;
                var direction = rotation * _directions[i];
                var met = Physics.Raycast(position + direction * 0.5f, direction, out var hit, Range, _mask, QueryTriggerInteraction.Collide);
                var distance = met ? hit.distance + 0.5f : Range;
                var seenObject = met ? hit.collider : null;
                var elapsed = time - _sampled[i];
                // The first look in a direction, or one after a jump in view, tells nothing about approach. Neither does
                // a facet whose line of sight has moved onto another object: that is an edge passing through the view, as
                // when the fly turns or walks past a stem, and looming cells answer expansion, not passing edges.
                var seen = ReferenceEquals(seenObject, _object[i]) && _sampled[i] > NeverSampled && elapsed > 1e-4f && elapsed < 0.2f;
                var closing = seen ? (_distance[i] - distance) / elapsed : 0f;
                _approach[i] = closing < WalkingPace ? 0f : closing / Mathf.Max(distance, 0.5f);
                _distance[i] = distance;
                _object[i] = seenObject;
                _sampled[i] = time;
            }

            left = 0f;
            right = 0f;
            for (var i = 0; i < half; i++)
            {
                left += Mathf.InverseLerp(LoomOnset, LoomFull, _approach[i]);
                right += Mathf.InverseLerp(LoomOnset, LoomFull, _approach[half + i]);
            }

            // Looming cells sum expansion over a wide field: a quarter of the eye expanding fast drives them fully.
            left = Mathf.Clamp01(left / (half * 0.25f));
            right = Mathf.Clamp01(right / (half * 0.25f));
        }

        // After the body is put somewhere else at once, the next look in each direction is a first look.
        public void Forget()
        {
            for (var i = 0; i < _sampled.Length; i++) _sampled[i] = NeverSampled;
        }
    }
}
