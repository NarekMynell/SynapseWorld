using SynapseWorld.Habitat;
using UnityEngine;

namespace SynapseWorld.Organisms.Fly
{
    // Firing that a taste puts into each class of gustatory receptor neuron, Hz.
    internal readonly struct FlyTaste
    {
        private FlyTaste(float sugar, float bitter, float water, float salt, float lowSalt)
        {
            Sugar = sugar;
            Bitter = bitter;
            Water = water;
            Salt = salt;
            LowSalt = lowSalt;
        }

        public float Sugar { get; }

        public float Bitter { get; }

        public float Water { get; }

        public float Salt { get; }

        public float LowSalt { get; }

        // Contact is the share of the receptors that touch; appetite the sensitivity of the sugar receptors.
        public static FlyTaste Of(ContactTaste taste, float contact, float appetite)
        {
            var highSalt = Mathf.Max(0f, taste.Salt - 150f) / (taste.Salt + 300f);
            return new FlyTaste(
                contact * appetite * 160f * taste.Sugar / (taste.Sugar + 50f),
                // Bitter cells also report salt above ~150 mM (Zhang, Ni & Montell 2013), which is what makes brine aversive.
                contact * Mathf.Min(160f, 160f * taste.Bitter / (taste.Bitter + 1f) + 150f * highSalt),
                contact * 120f * Mathf.Clamp01(taste.Water - (taste.Sugar + taste.Salt) / 600f),
                contact * 150f * highSalt,
                contact * 80f * Mathf.Min(taste.Salt, 150f) / (taste.Salt + 50f));
        }

        public static FlyTaste Stronger(FlyTaste a, FlyTaste b) => new FlyTaste(Mathf.Max(a.Sugar, b.Sugar), Mathf.Max(a.Bitter, b.Bitter),
            Mathf.Max(a.Water, b.Water), Mathf.Max(a.Salt, b.Salt), Mathf.Max(a.LowSalt, b.LowSalt));
    }
}
