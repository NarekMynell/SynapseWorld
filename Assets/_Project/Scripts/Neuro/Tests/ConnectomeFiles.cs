using System.IO;
using SynapseWorld.Neuro.Logic;

namespace SynapseWorld.Neuro.Tests
{
    internal static class ConnectomeFiles
    {
        public static Connectome Load(string species) =>
            new ConnectomeDecoder().Decode(File.ReadAllBytes(Path.Combine("Assets", "StreamingAssets", "Connectomes", species + ".cnx")));
    }
}
