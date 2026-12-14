using Newtonsoft.Json;

namespace SynapseWorld.Neuro.Logic
{
    // C. elegans positions run along the body axis from HeadZ to TailZ, so cells can follow the bending centreline.
    public sealed class PositionFrame
    {
        [JsonProperty("headZ")] public float HeadZ { get; set; }

        [JsonProperty("tailZ")] public float TailZ { get; set; }
    }
}
