using System;
using SynapseWorld.Organisms.Configs;
using UnityEngine;

namespace SynapseWorld.Organisms.Fly
{
    // The skeleton of the fly: from what the animal does to how each part of its skin has moved from the posture the skin
    // was modelled in. Every part keeps its measured length; a leg reaches its foot by bending, not by stretching.
    // All in the frame of the body at the size it was modelled.
    internal sealed class FlyPosture : IFlyPosture
    {
        public const int Parts = 48;

        private const int AntennaLeft = 0, Head = 2, Rostrum = 3, Haustellum = 4, LabellumLeft = 5, Thorax = 7, Abdomen = 8, HaltereLeft = 16, Leg = 18;
        private const int LegParts = 5;
        private const int Segments = 8;
        // How the bend of the abdomen is shared out over its joints: stiff at the waist.
        private static readonly float[] Bend = { 0.05f, 0.09f, 0.15f, 0.17f, 0.18f, 0.18f, 0.18f, 0f };
        // A standing fly lets its abdomen hang a little lower than in the posture of the skin, degrees at each joint.
        private static readonly float[] Carriage = { 3f, 3f, 0.5f, 0f, 0f, 0f, 0f, 0f };
        // How steeply the two parts of the foot come down to the ground, degrees.
        private const float ToeSlope = 13f;
        private const float TarsusSlope = 40f;

        private readonly IFlyLegs _legs;
        private readonly Matrix4x4[] _toPart = new Matrix4x4[Parts];
        private readonly Vector3[] _joints = new Vector3[Parts];
        private readonly Matrix4x4[] _moved = new Matrix4x4[Parts];

        // The legs are those of a fly of the size the skin was modelled in.
        public FlyPosture(BodyMeshes body, IFlyLegs legs)
        {
            _legs = legs;
            if (body.PartCount != Parts) throw new ArgumentException($"A fly has {Parts} parts, this body {body.PartCount}.", nameof(body));
            for (var i = 0; i < Parts; i++)
            {
                _toPart[i] = body.Frame(i).inverse;
                _joints[i] = body.Frame(i).GetPosition();
            }
        }

        // The three rows of the matrix of every part, as the shader wants them.
        public Vector4[] Rows { get; } = new Vector4[Parts * 3];

        public void Take(IFlyPose pose)
        {
            var bearing = pose.Bearing;
            _moved[Thorax] = Matrix4x4.identity;
            HoldHead(pose, bearing);
            HoldAbdomen(pose, bearing);
            var beat = pose.Flying ? Mathf.Sin(pose.Time * 160f) * 55f : 0f;
            Turn(HaltereLeft, Thorax, Quaternion.AngleAxis(beat, Vector3.forward));
            Turn(HaltereLeft + 1, Thorax, Quaternion.AngleAxis(-beat, Vector3.forward));

            var toBody = Quaternion.Inverse(pose.Rotation);
            var shrink = 1f / pose.Anatomy.Size;
            for (var leg = 0; leg < FlyAnatomy.Legs; leg++)
            {
                var foot = toBody * (pose.Feet[leg] - pose.Position) * shrink;
                if (pose.Grooming > 0.01f && leg % 3 == 0)
                {
                    // Front legs come up and rub along the antennae.
                    var side = leg < 3 ? -1f : 1f;
                    var rub = Mathf.Sin(pose.Time * 22f + (leg < 3 ? 0f : 1.6f)) * 0.09f;
                    foot = Vector3.Lerp(foot, new Vector3(0.12f * side + rub * side, 0.02f + rub, 1.14f), pose.Grooming);
                }

                HoldLeg(leg, foot, leg % 3 == 0 ? Mathf.Max(pose.Grooming, bearing.Reaching) : 0f);
            }

            for (var i = 0; i < Parts; i++)
            {
                Rows[i * 3] = _moved[i].GetRow(0);
                Rows[i * 3 + 1] = _moved[i].GetRow(1);
                Rows[i * 3 + 2] = _moved[i].GetRow(2);
            }
        }

        private void HoldHead(IFlyPose pose, FlyBearing bearing)
        {
            Turn(Head, Thorax, Quaternion.Euler(bearing.Head.y + 14f * pose.Grooming, bearing.Head.x, 0f));
            var fold = FlyAnatomy.ProboscisFold(pose.Proboscis);
            Turn(Rostrum, Head, Quaternion.AngleAxis(fold.Rostrum, Vector3.right), fold.Drawn);
            Turn(Haustellum, Rostrum, Quaternion.AngleAxis(fold.Haustellum, Vector3.right));
            for (var side = 0; side < 2; side++)
            {
                var way = side == 0 ? -1f : 1f;
                // The two lobes open on the food, and work as it is taken up.
                var open = 26f * Mathf.InverseLerp(0.5f, 0.95f, pose.Proboscis) * (1f + 0.25f * Mathf.Sin(pose.Time * 19f));
                Turn(LabellumLeft + side, Haustellum, Quaternion.AngleAxis(way * open, Vector3.up));
                // The antennae are never quite still.
                var sway = 2.5f * Mathf.Sin(pose.Time * 3.1f + side * 1.9f) + 1.5f * Mathf.Sin(pose.Time * 7.7f + side);
                Turn(AntennaLeft + side, Head, Quaternion.Euler(sway + (pose.Flying ? 14f : 0f), way * sway * 0.5f, 0f));
            }
        }

        private void HoldAbdomen(IFlyPose pose, FlyBearing bearing)
        {
            // A fly breathes by pumping its abdomen.
            var breath = 0.5f * Mathf.Sin(pose.Time * 8f);
            for (var k = 0; k < Segments; k++)
            {
                var pitch = Bend[k] * bearing.Curl + Carriage[k] + (k is > 0 and < 5 ? breath : 0f);
                Turn(Abdomen + k, k == 0 ? Thorax : Abdomen + k - 1, Quaternion.Euler(-pitch, -Bend[k] * bearing.Sway, 0f));
            }

            var tip = Abdomen + Segments - 1;
            var along = (_joints[tip] - _joints[tip - 1]).normalized;
            _moved[tip] *= Matrix4x4.Translate(along * (0.1f * bearing.Tip));
        }

        // A part turned about its joint, going with the part it hangs from.
        private void Turn(int part, int parent, Quaternion turn, Vector3 shift = default)
        {
            var joint = _joints[part];
            _moved[part] = _moved[parent] * Matrix4x4.TRS(joint + shift - turn * joint, turn, Vector3.one);
        }

        private void HoldLeg(int leg, Vector3 foot, float lifted)
        {
            var first = Leg + leg * LegParts;
            var hip = _joints[first];
            var side = leg < 3 ? -1f : 1f;
            var coxa = Vector3.Distance(_joints[first + 1], hip);
            var femur = Vector3.Distance(_joints[first + 2], _joints[first + 1]);
            var tibia = Vector3.Distance(_joints[first + 3], _joints[first + 2]);
            var tarsus = Vector3.Distance(_joints[first + 4], _joints[first + 3]);
            var toes = _legs.Toes(leg);

            // The coxa hangs inward under the thorax as it was modelled, and swings after the foot when that is far off.
            var knuckle = _joints[first + 1];
            var stretch = Mathf.InverseLerp(0.68f, 0.95f, Vector3.Distance(knuckle, foot) / (femur + tibia + tarsus + toes));
            var after = Mathf.Max(0.12f, stretch * 0.75f);
            knuckle = hip + Vector3.Slerp((knuckle - hip).normalized, (foot - hip).normalized, after) * coxa;

            var along = new Vector3(foot.x - knuckle.x, 0f, foot.z - knuckle.z);
            var reach = along.sqrMagnitude > 1e-6f ? along.normalized : new Vector3(side, 0f, 0f);
            // Standing, the last segments lie along the ground and the first comes down to them at an angle. A lifted leg holds
            // its foot in line.
            var heel = foot + Slope(reach, Mathf.Lerp(ToeSlope, 34f, lifted)) * toes;
            var ankle = heel + Slope(reach, Mathf.Lerp(TarsusSlope, 38f, lifted)) * tarsus;
            var knee = SolveKnee(knuckle, ref ankle, femur, tibia, (Vector3.up * 1.6f + new Vector3(side * 0.5f, 0f, 0f)).normalized, out var fold);
            heel = ankle + (heel - ankle).normalized * tarsus;

            var down = (hip - knuckle).normalized;
            var front = (Vector3.forward - down * down.z).normalized;
            Place(first, hip, Vector3.Cross(down, front), down, front);
            PlaceAlong(first + 1, knuckle, knee, fold);
            PlaceAlong(first + 2, knee, ankle, fold);
            PlaceAlong(first + 3, ankle, heel, fold);
            PlaceAlong(first + 4, heel, foot, fold);
        }

        private static Vector3 Slope(Vector3 reach, float degrees) => Vector3.up * Mathf.Sin(degrees * Mathf.Deg2Rad) - reach * Mathf.Cos(degrees * Mathf.Deg2Rad);

        // Where the knee is, and the axis the leg folds about. An ankle out of reach is drawn in to where the leg ends.
        private static Vector3 SolveKnee(Vector3 from, ref Vector3 to, float upper, float lower, Vector3 bend, out Vector3 fold)
        {
            var span = to - from;
            var direction = span.sqrMagnitude > 1e-8f ? span.normalized : Vector3.down;
            var distance = Mathf.Clamp(span.magnitude, Mathf.Abs(upper - lower) + 1e-3f, upper + lower - 1e-3f);
            to = from + direction * distance;
            var angle = Mathf.Acos(Mathf.Clamp((upper * upper + distance * distance - lower * lower) / (2f * upper * distance), -1f, 1f));
            var side = bend - direction * Vector3.Dot(bend, direction);
            side = side.sqrMagnitude > 1e-8f ? side.normalized : Vector3.up;
            fold = Vector3.Cross(side, direction).normalized;
            return from + direction * (upper * Mathf.Cos(angle)) + side * (upper * Mathf.Sin(angle));
        }

        // A part of a leg hangs along its own -Y from its upper joint, with its X across the plane the leg folds in.
        private void PlaceAlong(int part, Vector3 from, Vector3 to, Vector3 fold)
        {
            var up = from - to;
            up = up.sqrMagnitude > 1e-10f ? up.normalized : Vector3.up;
            var across = (fold - up * Vector3.Dot(fold, up)).normalized;
            Place(part, from, across, up, Vector3.Cross(across, up));
        }

        private void Place(int part, Vector3 at, Vector3 x, Vector3 y, Vector3 z) => _moved[part] = new Matrix4x4(x, y, z, new Vector4(at.x, at.y, at.z, 1f)) * _toPart[part];
    }
}
