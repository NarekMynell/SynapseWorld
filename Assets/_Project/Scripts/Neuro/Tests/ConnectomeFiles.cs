using System.Collections.Generic;
using System.IO;
using SynapseWorld.Neuro.Logic;

namespace SynapseWorld.Neuro.Tests
{
    internal static class ConnectomeFiles
    {
        public static IConnectome Load(string species) => new ConnectomeFactory().Create(Read(species));

        public static byte[][] Read(string species)
        {
            var pieces = new List<byte[]>();
            for (var file = PathOf(species); File.Exists(file); file = PathOf($"{species}.{pieces.Count}")) pieces.Add(File.ReadAllBytes(file));
            return pieces.ToArray();
        }

        private static string PathOf(string name) => Path.Combine("Assets", "StreamingAssets", "Connectomes", name + ".cnx");
    }
}
