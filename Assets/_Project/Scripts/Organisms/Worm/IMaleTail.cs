using System.Collections.Generic;
using UnityEngine;

namespace SynapseWorld.Organisms.Worm
{
    // What the tail adds to a male worm: the sense organs that know a mate by touch, and what its muscles do about her.
    internal interface IMaleTail
    {
        // How far the spicules are out, 0..1.
        float Protraction { get; }

        // The mate he is joined to, or null.
        IMate Partner { get; }

        // How readily he answers a mate, 0..1.
        float Readiness { get; }

        string Condition { get; }

        // Order to crawl backward, to be weighed with the shared command cells.
        float Backing { get; }

        // Touch of a body at the fan, and how much of the cue of a hermaphrodite's cuticle it carries, 0..1.
        float Contact { get; }

        float Cue { get; }

        // How much of his crawling is held back, 0..1.
        float Stillness { get; }

        IReadOnlyList<int> Rays { get; }

        IReadOnlyList<int> Hook { get; }

        IReadOnlyList<int> Postcloacal { get; }

        IReadOnlyList<int> Protractor { get; }

        // The worms in the tank, his own body among them.
        void Meet(IReadOnlyList<IWormBody> worms, IWormBody self);

        void Sense(Vector3 tail, float radius, float dt);

        void Act(float dt);

        // Keeps the tail on the body it is pressed to.
        void Hold(Vector3[] nodes, float radius, float dt);

        // What he is doing with another worm, or the given words when he is not.
        string Describe(string otherwise);
    }
}
