using System.Collections.Generic;

namespace SynapseWorld.Organisms.Worm
{
    // What the tail adds to a male worm: the sense organs that know a mate by touch, and what its muscles do about her.
    internal interface IMaleTail
    {
        // How far the spicules are out, 0..1.
        float Protraction { get; }

        // The mate he is joined to, or null.
        IMate Partner { get; }

        // Whether the fan is pressed to a body or the spicules are in one.
        bool Holds { get; }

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

        void Sense(IWormFrame own, float dt);

        void Act(float dt);

        // Adds the curl of the tail to the bends asked of his joints.
        void Bend(float[] rest, float spacing);

        // Puts on his body and on the one he holds what keeps them together.
        void Couple(IWormFrame own);

        // What he is doing with another worm, or the given words when he is not.
        string Describe(string otherwise);
    }
}
