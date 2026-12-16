using System.IO;
using System.Text;
using SynapseWorld.Organisms.Configs;
using UnityEditor.AssetImporters;
using UnityEngine;

namespace SynapseWorld.Organisms.Editor
{
    // Reads the body files written by the scripts in tools/bodies: 'SWBD', part count, then for each part its name,
    // vertex and triangle counts, positions, normals and triangles.
    [ScriptedImporter(1, "swbody")]
    public sealed class BodyMeshImporter : ScriptedImporter
    {
        public override void OnImportAsset(AssetImportContext context)
        {
            using var reader = new BinaryReader(File.OpenRead(context.assetPath), Encoding.UTF8);
            if (Encoding.ASCII.GetString(reader.ReadBytes(4)) != "SWBD") throw new InvalidDataException($"{context.assetPath} is not a body file.");
            var parts = new Mesh[reader.ReadUInt32()];
            for (var p = 0; p < parts.Length; p++)
            {
                var name = Encoding.UTF8.GetString(reader.ReadBytes(reader.ReadByte()));
                var vertices = new Vector3[reader.ReadUInt32()];
                var triangles = new int[reader.ReadUInt32() * 3];
                var normals = new Vector3[vertices.Length];
                for (var i = 0; i < vertices.Length; i++) vertices[i] = Read(reader);
                for (var i = 0; i < normals.Length; i++) normals[i] = Read(reader).normalized;
                for (var i = 0; i < triangles.Length; i++) triangles[i] = reader.ReadUInt16();
                // Readable: the parts are joined and given hairs when the animals are built.
                var mesh = new Mesh { name = name, vertices = vertices, normals = normals, triangles = triangles };
                mesh.RecalculateBounds();
                parts[p] = mesh;
                context.AddObjectToAsset(name, mesh);
            }

            var body = ScriptableObject.CreateInstance<BodyMeshes>();
            body.Configure(parts);
            context.AddObjectToAsset("body", body);
            context.SetMainObject(body);
        }

        private static Vector3 Read(BinaryReader reader) => new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
    }
}
