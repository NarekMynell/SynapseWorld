using UnityEngine;

namespace SynapseWorld.Organisms
{
    public interface IAcousticSource
    {
        Vector3 Position { get; }

        // Wing beat, Hz; zero when not flying.
        float WingbeatFrequency { get; }

        // Substrate-borne vibration of walking, crawling or swimming, 0..1.
        float Footfall { get; }
    }
}
