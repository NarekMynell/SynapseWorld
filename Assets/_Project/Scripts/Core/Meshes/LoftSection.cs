namespace SynapseWorld.Core.Meshes
{
    // One cross-section of a lofted body: where it is along the body, how wide it is, how far it rises above and
    // falls below its centre line, and how high that centre line sits.
    public readonly struct LoftSection
    {
        public LoftSection(float along, float halfWidth, float above, float below, float lift = 0f)
        {
            Along = along;
            HalfWidth = halfWidth;
            Above = above;
            Below = below;
            Lift = lift;
        }

        public float Along { get; }

        public float HalfWidth { get; }

        public float Above { get; }

        public float Below { get; }

        public float Lift { get; }
    }
}
