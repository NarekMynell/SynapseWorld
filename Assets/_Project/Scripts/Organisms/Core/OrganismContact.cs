using System.Collections.Generic;
using SynapseWorld.Habitat;
using SynapseWorld.Simulation;
using UnityEngine;

namespace SynapseWorld.Organisms.Core
{
    // Bodies that meet touch each other. Each animal feels the contact through its own mechanoreceptors, at the place
    // on its body where it happened; what it does about it is its nervous system's affair.
    internal sealed class OrganismContact : ISimulationStep
    {
        private const int MaxPoints = 16;
        // An accidental brush against another animal, on the scale of the touch tool.
        private const float BrushForce = 0.3f;
        // Speed at which something that hits an animal is as hard a blow as the touch tool can give, mm/s.
        private const float HardBlow = 400f;

        private readonly IOrganismPopulation _population;
        private readonly IMovingThings _things;
        private readonly List<Vector3[]> _outlines = new List<Vector3[]>();
        private readonly List<int> _counts = new List<int>();

        public OrganismContact(IOrganismPopulation population, IMovingThings things)
        {
            _population = population;
            _things = things;
        }

        public SimulationPhase Phase => SimulationPhase.Sensing;

        public void Advance(float seconds)
        {
            var members = _population.Members;
            while (_outlines.Count < members.Count)
            {
                _outlines.Add(new Vector3[MaxPoints]);
                _counts.Add(0);
            }

            for (var i = 0; i < members.Count; i++) _counts[i] = Mathf.Min(MaxPoints, members[i].Model.Outline(_outlines[i]));
            if (_things.Colliders.Count > 0) for (var i = 0; i < members.Count; i++) MeetThings(members[i].Model, _outlines[i], _counts[i]);

            for (var i = 0; i < members.Count; i++)
            {
                var a = members[i].Model;
                for (var j = i + 1; j < members.Count; j++)
                {
                    var b = members[j].Model;
                    var reach = a.Girth + b.Girth;
                    if (!Near(a.Bounds, b.Bounds, reach)) continue;
                    if (!Closest(_outlines[i], _counts[i], _outlines[j], _counts[j], out var onA, out var onB, out var distance)) continue;
                    if (distance > reach) continue;
                    a.Touch(onA, BrushForce);
                    b.Touch(onB, BrushForce);
                    if (distance < 1e-5f) continue;
                    // Two solid bodies do not share a place: each gives way by half of the overlap.
                    var apart = (onA - onB) / distance * ((reach - distance) * 0.5f);
                    a.GiveWay(apart);
                    b.GiveWay(-apart);
                }
            }
        }

        // A stone that falls on an animal or rolls into it is felt where it hits, and pushes the animal aside.
        private void MeetThings(IOrganismModel model, Vector3[] outline, int count)
        {
            var things = _things.Colliders;
            var bounds = model.Bounds;
            for (var t = 0; t < things.Count; t++)
            {
                var thing = things[t];
                if (thing == null || !Near(bounds, thing.bounds, model.Girth)) continue;
                for (var p = 0; p < count; p++)
                {
                    var nearest = thing.ClosestPoint(outline[p]);
                    var away = outline[p] - nearest;
                    var gap = away.magnitude;
                    if (gap > model.Girth) continue;
                    model.Touch(nearest, Mathf.Clamp01(BrushForce + _things.VelocityOf(thing).magnitude / HardBlow));
                    // From above there is no way out but to the side, away from the middle of the thing.
                    var aside = outline[p] - thing.bounds.center;
                    aside.y = 0f;
                    var way = gap > 1e-4f && away.y > -0.5f * gap ? away / gap : aside.sqrMagnitude > 1e-6f ? aside.normalized : Vector3.right;
                    model.GiveWay(way * (model.Girth - gap + 0.05f));
                    break;
                }
            }
        }

        private static bool Near(Bounds a, Bounds b, float reach)
        {
            var gap = a.center - b.center;
            var extent = a.extents + b.extents;
            return Mathf.Abs(gap.x) <= extent.x + reach && Mathf.Abs(gap.y) <= extent.y + reach && Mathf.Abs(gap.z) <= extent.z + reach;
        }

        private static bool Closest(Vector3[] a, int countA, Vector3[] b, int countB, out Vector3 onA, out Vector3 onB, out float distance)
        {
            onA = default;
            onB = default;
            var best = float.MaxValue;
            for (var i = 0; i < countA; i++)
            {
                for (var j = 0; j < countB; j++)
                {
                    var d = (a[i] - b[j]).sqrMagnitude;
                    if (d >= best) continue;
                    best = d;
                    onA = a[i];
                    onB = b[j];
                }
            }

            distance = Mathf.Sqrt(best);
            return best < float.MaxValue;
        }
    }
}
