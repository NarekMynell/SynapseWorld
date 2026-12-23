using System;
using System.IO;
using System.Text;
using SynapseWorld.Organisms.Configs;
using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.Rendering;

namespace SynapseWorld.Organisms.Editor
{
    // Reads the body files written by the scripts in tools/bodies: 'SWB2', then for each part its name, its joint and its
    // three axes; then for each skin its name, vertex and triangle counts, positions, normals, colours, texture
    // coordinates and triangles.
    [ScriptedImporter(3, "swbody")]
    public sealed class BodyMeshImporter : ScriptedImporter
    {
        private static VertexAttributeDescriptor[] Layout => new[]
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
            new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm16, 4),
            new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float16, 2),
        };

        public override void OnImportAsset(AssetImportContext context)
        {
            using var reader = new BinaryReader(File.OpenRead(context.assetPath), Encoding.UTF8);
            if (Encoding.ASCII.GetString(reader.ReadBytes(4)) != "SWB2") throw new InvalidDataException($"{context.assetPath} is not a body file.");
            var parts = new string[reader.ReadUInt32()];
            var frames = new Matrix4x4[parts.Length];
            for (var p = 0; p < parts.Length; p++)
            {
                parts[p] = Name(reader);
                var joint = Vector(reader);
                frames[p] = new Matrix4x4(Vector(reader), Vector(reader), Vector(reader), new Vector4(joint.x, joint.y, joint.z, 1f));
            }

            var skins = new Mesh[reader.ReadUInt32()];
            for (var s = 0; s < skins.Length; s++)
            {
                skins[s] = Skin(reader);
                context.AddObjectToAsset(skins[s].name, skins[s]);
            }

            var body = ScriptableObject.CreateInstance<BodyMeshes>();
            body.Configure(skins, parts, frames);
            context.AddObjectToAsset("body", body);
            context.SetMainObject(body);
        }

        private static Mesh Skin(BinaryReader reader)
        {
            var mesh = new Mesh { name = Name(reader) };
            var vertices = (int)reader.ReadUInt32();
            var corners = (int)reader.ReadUInt32() * 3;
            const int stride = 28;
            var packed = new byte[vertices * stride];
            var bounds = new Bounds();
            for (var i = 0; i < vertices; i++)
            {
                var p = Vector(reader);
                if (i == 0) bounds = new Bounds(p, Vector3.zero);
                else bounds.Encapsulate(p);
                Put(packed, i * stride, p.x);
                Put(packed, i * stride + 4, p.y);
                Put(packed, i * stride + 8, p.z);
            }

            for (var i = 0; i < vertices; i++) reader.Read(packed, i * stride + 12, 6);
            for (var i = 0; i < vertices; i++) reader.Read(packed, i * stride + 20, 4);
            for (var i = 0; i < vertices; i++)
            {
                BitConverter.GetBytes(Mathf.FloatToHalf(reader.ReadSingle())).CopyTo(packed, i * stride + 24);
                BitConverter.GetBytes(Mathf.FloatToHalf(reader.ReadSingle())).CopyTo(packed, i * stride + 26);
            }

            var indices = new int[corners];
            for (var i = 0; i < corners; i++) indices[i] = (int)reader.ReadUInt32();
            mesh.indexFormat = vertices > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertexBufferParams(vertices, Layout);
            mesh.SetVertexBufferData(packed, 0, 0, packed.Length);
            mesh.SetIndices(indices, MeshTopology.Triangles, 0, false);
            // However the animal holds its legs, they are within reach of its middle.
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * (2f * Mathf.Max(bounds.extents.magnitude, 2.8f)));
            mesh.UploadMeshData(true);
            return mesh;
        }

        private static string Name(BinaryReader reader) => Encoding.UTF8.GetString(reader.ReadBytes(reader.ReadByte()));

        private static Vector3 Vector(BinaryReader reader) => new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());

        private static void Put(byte[] into, int at, float value) => BitConverter.GetBytes(value).CopyTo(into, at);
    }
}
