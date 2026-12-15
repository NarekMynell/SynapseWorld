namespace SynapseWorld.UI.Messages
{
    public readonly struct StartupProgressed
    {
        public StartupProgressed(float progress, string stage)
        {
            Progress = progress;
            Stage = stage;
        }

        public float Progress { get; }

        public string Stage { get; }
    }
}
