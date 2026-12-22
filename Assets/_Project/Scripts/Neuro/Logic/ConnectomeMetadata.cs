using System;
using Newtonsoft.Json;

namespace SynapseWorld.Neuro.Logic
{
    public sealed class ConnectomeMetadata
    {
        [JsonProperty("species")] public string Species { get; set; } = string.Empty;

        [JsonProperty("scientificName")] public string ScientificName { get; set; } = string.Empty;

        [JsonProperty("stage")] public string Stage { get; set; } = string.Empty;

        [JsonProperty("dataset")] public string Dataset { get; set; } = string.Empty;

        [JsonProperty("weightUnit")] public string WeightUnit { get; set; } = "synapses";

        [JsonProperty("positionsSchematic")] public bool PositionsSchematic { get; set; }

        [JsonProperty("credits")] public string[] Credits { get; set; } = Array.Empty<string>();

        [JsonProperty("positionFrame")] public PositionFrame Frame { get; set; }

        [JsonProperty("retina")] public RetinaMap Retina { get; set; }

        // How many pieces the file comes in.
        [JsonProperty("pieces")] public int Pieces { get; set; } = 1;
    }
}
