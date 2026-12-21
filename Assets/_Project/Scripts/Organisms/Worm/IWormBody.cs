namespace SynapseWorld.Organisms.Worm
{
    // What meets a worm finds of it: its body, and what its cuticle carries.
    internal interface IWormBody
    {
        IWormFrame Frame { get; }

        // How strongly the surface of the cuticle starts a male's contact response, 0..1. Adult hermaphrodites carry the
        // cue, males hardly; its molecules are not known (Weng et al. 2023).
        float CuticleCue { get; }

        // Which way the belly faces where the worm lies on its side: +1 to the left of the way to the tail, seen from
        // above, -1 to the right.
        float Belly { get; }

        // Whether this part of the body holds on to what it touches instead of slipping over it.
        bool Clings(int node);

        // Another body pressed on a node along a level direction, with this share of the push at which an end gives way.
        void Feel(int node, float nx, float nz, float share);
    }
}
