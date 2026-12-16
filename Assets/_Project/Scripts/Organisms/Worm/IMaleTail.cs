using System.Collections.Generic;
using UnityEngine;

namespace SynapseWorld.Organisms.Worm
{
    // What the tail adds to a male worm: senses for a mate, and what its muscles do about her.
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

        // Strength of her scent at his head and of the touch of her at his tail, 0..1.
        float Scent { get; }

        float Contact { get; }

        // How much of his crawling is held back, 0..1.
        float Stillness { get; }

        IReadOnlyList<int> Rays { get; }

        IReadOnlyList<int> Hook { get; }

        IReadOnlyList<int> Postcloacal { get; }

        IReadOnlyList<int> Protractor { get; }

        void Court(IMate nearest);

        void Sense(Vector3 head, Vector3 tail, float radius, float dt);

        void Act(float dt);

        // Keeps the tail on her while it is pressed to her.
        void Hold(Vector3[] nodes, float radius, float dt);

        // What he is doing with a mate, or the given words when he is not.
        string Describe(string otherwise);
    }
}
