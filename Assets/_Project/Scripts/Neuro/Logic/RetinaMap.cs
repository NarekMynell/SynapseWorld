using System;
using Newtonsoft.Json;

namespace SynapseWorld.Neuro.Logic
{
    // Visual-field coordinates (-1..1) of photoreceptor terminals, derived from the retinotopic terminal sheets.
    public sealed class RetinaMap
    {
        [JsonProperty("index")] public int[] Index { get; set; } = Array.Empty<int>();

        [JsonProperty("elevation")] public float[] Elevation { get; set; } = Array.Empty<float>();

        [JsonProperty("azimuth")] public float[] Azimuth { get; set; } = Array.Empty<float>();
    }
}
