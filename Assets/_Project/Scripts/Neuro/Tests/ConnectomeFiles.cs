using System.IO;
using SynapseWorld.Neuro.Logic;

namespace SynapseWorld.Neuro.Tests
{
    internal static class ConnectomeFiles
    {
        public static IConnectome Load(string species) => new ConnectomeFactory().Create(Read(species));

        public static byte[] Read(string species) => File.ReadAllBytes(Path.Combine("Assets", "StreamingAssets", "Connectomes", species + ".cnx"));
    }
}
