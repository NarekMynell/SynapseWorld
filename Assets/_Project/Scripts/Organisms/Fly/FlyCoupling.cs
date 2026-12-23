using UnityEngine;

namespace SynapseWorld.Organisms.Fly
{
    // How two flies fit together in copulation (Bastock & Manning 1955): the male on the female's back behind her
    // wings, his head up, his forelegs on her abdomen, the end of his abdomen bent down and forward to the end of hers.
    // All in the frame of the female and at her size, but for what is his own.
    internal static class FlyCoupling
    {
        // How far the male's head is tilted up from the female's line, and how far his abdomen is bent under, degrees.
        public const float Tilt = 46f;
        public const float Curl = 112f;
        // How far each wing of the female is pushed out by the male between them, as a share of straight out.
        public const float WingsApart = 0.42f;
        // How far from her tail the male's head may be, mm for a female of the measured size, for him to climb on.
        private const float Reach = 1.2f;

        private static readonly Vector3 Seat = new Vector3(0f, 0.45f, -1.86f);
        private static readonly Vector3 ForeHold = new Vector3(0.44f, 0.12f, -0.92f);
        private static readonly Vector3 MiddleHold = new Vector3(0.52f, -0.18f, -1.42f);
        private static readonly Vector3 HindStand = new Vector3(0.72f, 0f, -2.55f);

        // Whether a male stands at the hind end of a female, his head at her tail, so that he can climb on: from behind or
        // from either side of her abdomen, not from in front of her wings.
        public static bool InReach(IFlyBody male, IFlyBody female)
        {
            var tail = female.Position + female.Rotation * female.Anatomy.Tail;
            var head = male.Position + male.Rotation * (Vector3.forward * (0.9f * male.Anatomy.Size));
            var behind = Vector3.Dot(male.Position - female.Position, female.Rotation * Vector3.forward) < -0.5f * female.Anatomy.Size;
            return behind && (tail - head).sqrMagnitude < Reach * Reach * female.Anatomy.Size * female.Anatomy.Size
                   && Vector3.Dot(tail - male.Position, male.Rotation * Vector3.forward) > 0f;
        }

        // The body of the male on her, and where his feet hold: front and middle ones on her abdomen, hind ones on the
        // ground behind her.
        public static Pose Mounted(IFlyBody female, IFlyAnatomy male, Vector3[] feet)
        {
            var size = female.Anatomy.Size;
            var seat = Seat * size + new Vector3(0f, 0.25f, -0.35f) * (male.Size - size);
            for (var leg = 0; leg < FlyAnatomy.Legs; leg++)
            {
                var hold = (leg % 3) switch { 0 => ForeHold, 1 => MiddleHold, _ => HindStand };
                if (leg % 3 == 2) hold.y = -female.Anatomy.StandHeight / size;
                if (leg < 3) hold.x = -hold.x;
                feet[leg] = female.Position + female.Rotation * (hold * size);
            }

            return new Pose(female.Position + female.Rotation * seat, female.Rotation * Quaternion.Euler(-Tilt, 0f, 0f));
        }
    }
}
