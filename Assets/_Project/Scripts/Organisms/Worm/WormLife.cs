using UnityEngine;

namespace SynapseWorld.Organisms.Worm
{
    // A worm's life before it is adult, at 20 C: how long an egg takes to hatch, how long each of the four larval stages
    // lasts and how long the animal is at each moult. The times are those of the life cycle at 22 C (150 minutes in the
    // uterus and nine hours on the ground before hatching; larval stages of 12, 8, 8 and 10 hours, and 8 more to the
    // first eggs; after Byerly, Cassada & Russell 1976, as drawn up in WormAtlas), slowed to 20 C by the Q10 of 2 that the
    // rest of the animal's life is given here.
    internal static class WormLife
    {
        // An animal set down full-grown has no larval hours.
        public const float Grown = -1f;
        private const float At20 = 1.1487f;
        // From fertilisation to hatching, hours.
        public const float HatchHours = 11.5f * At20;
        // Hours after hatching at which each larval stage ends, and at which the adult has its full length.
        private static readonly float[] Ends = { 12f * At20, 20f * At20, 28f * At20, 38f * At20, 46f * At20 };
        // Length at hatching and at each of those times, as a share of the full length: 250, 370, 500, 635 and 920 um in
        // an animal of 1 mm.
        private static readonly float[] Lengths = { 0.25f, 0.37f, 0.5f, 0.635f, 0.92f, 1f };

        // The last moult.
        public static float AdultHours => Ends[3];

        public static float FullHours => Ends[4];

        // 1 to 4 for the larval stages, 5 for the adult.
        public static int Stage(float hours)
        {
            for (var stage = 0; stage < 4; stage++)
                if (hours < Ends[stage]) return stage + 1;
            return 5;
        }

        public static float Length(float hours)
        {
            if (hours < 0f) return 1f;
            var from = 0f;
            for (var i = 0; i < Ends.Length; i++)
            {
                if (hours < Ends[i]) return Mathf.Lerp(Lengths[i], Lengths[i + 1], (hours - from) / (Ends[i] - from));
                from = Ends[i];
            }

            return 1f;
        }

        // A hatchling is some twenty times as long as it is wide, an adult twelve times: girth as a share of the adult's.
        public static float Girth(float length) => Mathf.Pow(length, 1.34f);
    }
}
