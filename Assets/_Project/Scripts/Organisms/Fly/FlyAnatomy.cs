using UnityEngine;

namespace SynapseWorld.Organisms.Fly
{
    // Body plan of an adult Drosophila in millimetres, thorax centre at the origin, +Z anterior, +Y dorsal, +X right.
    // Joints and segment lengths are those of the female that the model of flybody was made from (Vaxenburg et al. 2025);
    // another fly has the same proportions at its own size.
    // Legs: 0..2 left front to hind, 3..5 right.
    internal sealed class FlyAnatomy : IFlyAnatomy, IFlyLegs
    {
        public const int Legs = 6;

        // The proboscis folds at two joints: how its two pieces are turned when it is folded away and when it is out,
        // degrees, positive with the front end down. Folded, it is also drawn up into the head.
        private const float RostrumIn = 11f;
        private const float RostrumOut = -86f;
        private const float HaustellumIn = -14f;
        private const float HaustellumOut = 135f;
        private static readonly Vector3 DrawnIn = new Vector3(0f, 0.052f, 0.065f);

        private static readonly float[] Coxae = { 0.436f, 0.282f, 0.162f };
        private static readonly float[] Femurs = { 0.698f, 0.840f, 0.770f };
        private static readonly float[] Tibiae = { 0.515f, 0.665f, 0.721f };
        private static readonly float[] Tarsi = { 0.230f, 0.334f, 0.331f };
        // The last four tarsal segments, down to the claws.
        private static readonly float[] Toe = { 0.395f, 0.449f, 0.482f };

        private static readonly Vector3 RostrumJoint = new Vector3(0f, -0.287f, 0.865f);
        private static readonly Vector3 HaustellumJoint = new Vector3(0f, -0.340f, 0.492f);
        // The oral face of the labellum with the proboscis as it was modelled.
        private static readonly Vector3 LabellumFace = new Vector3(0f, -0.533f, 0.793f);

        private static readonly Vector3 FemaleTail = new Vector3(0f, -0.47f, -1.86f);
        private static readonly Vector3 MaleTail = new Vector3(0f, -0.40f, -1.66f);
        private readonly bool _male;

        // Size is the length of head and thorax as a share of that female's; a male's abdomen is shorter besides.
        public FlyAnatomy(float size, bool male = false)
        {
            Size = size;
            _male = male;
        }

        public float Size { get; }

        // Half the width of thorax and abdomen.
        public float BodyGirth => 0.5f * Size;

        // Thorax centre above the substrate in the standing posture.
        public float StandHeight => 0.92f * Size;

        // The middle of the brain, between the eyes.
        public Vector3 BrainOffset => new Vector3(0f, 0.03f, 0.75f) * Size;

        // The end of the abdomen.
        public Vector3 Tail => (_male ? MaleTail : FemaleTail) * Size;

        // Antennae, at the front of the head.
        public Vector3 Antenna(float side) => new Vector3(0.1f * side, 0f, 1.04f) * Size;

        // How the two pieces of the proboscis are turned at an extension from 0, folded under the head, to 1, and how far the
        // whole of it is drawn into the head of a fly of the measured size.
        public static (float Rostrum, float Haustellum, Vector3 Drawn) ProboscisFold(float extension)
        {
            var e = Mathf.SmoothStep(0f, 1f, extension);
            return (Mathf.Lerp(RostrumIn, RostrumOut, e), Mathf.Lerp(HaustellumIn, HaustellumOut, e), DrawnIn * ((1f - e) * (1f - e)));
        }

        // Tip of the proboscis at an extension.
        public Vector3 Labellum(float extension)
        {
            var fold = ProboscisFold(extension);
            var rostrum = Quaternion.AngleAxis(fold.Rostrum, Vector3.right);
            var haustellum = rostrum * Quaternion.AngleAxis(fold.Haustellum, Vector3.right);
            return (RostrumJoint + fold.Drawn + rostrum * (HaustellumJoint - RostrumJoint) + haustellum * (LabellumFace - HaustellumJoint)) * Size;
        }

        public float Coxa(int leg) => Coxae[leg % 3] * Size;

        public float Femur(int leg) => Femurs[leg % 3] * Size;

        public float Tibia(int leg) => Tibiae[leg % 3] * Size;

        public float Tarsus(int leg) => Tarsi[leg % 3] * Size;

        public float Toes(int leg) => Toe[leg % 3] * Size;

        // How far from its hip a foot can stand without the leg being stretched straight.
        public float Reach(int leg) => Coxa(leg) + 0.9f * (Femur(leg) + Tibia(leg)) + 0.6f * (Tarsus(leg) + Toes(leg));

        // Where a leg joins the thorax.
        public Vector3 Hip(int leg)
        {
            var side = leg < 3 ? -Size : Size;
            return (leg % 3) switch
            {
                0 => new Vector3(0.208f * side, -0.211f * Size, 0.317f * Size),
                1 => new Vector3(0.240f * side, -0.363f * Size, -0.145f * Size),
                _ => new Vector3(0.116f * side, -0.410f * Size, -0.395f * Size),
            };
        }

        // The lower end of the coxa in a standing fly: the coxae hang inward under the thorax, and the leg goes out from there.
        public Vector3 Knuckle(int leg)
        {
            var side = leg < 3 ? -Size : Size;
            return (leg % 3) switch
            {
                0 => new Vector3(0.117f * side, -0.582f * Size, 0.106f * Size),
                1 => new Vector3(0.046f * side, -0.551f * Size, -0.225f * Size),
                _ => new Vector3(0.104f * side, -0.540f * Size, -0.490f * Size),
            };
        }

        // Resting foot placement relative to the thorax, on the substrate plane.
        public Vector3 FootRest(int leg)
        {
            var side = leg < 3 ? -Size : Size;
            return (leg % 3) switch
            {
                0 => new Vector3(0.82f * side, -StandHeight, 1.22f * Size),
                1 => new Vector3(1.36f * side, -StandHeight, 0.02f * Size),
                _ => new Vector3(1.02f * side, -StandHeight, -1.36f * Size),
            };
        }

        // Tripod gait: front and hind legs of one side swing with the middle leg of the other.
        public static float GaitOffset(int leg) => (leg == 0 || leg == 2 || leg == 4) ? 0f : 0.5f;
    }
}
