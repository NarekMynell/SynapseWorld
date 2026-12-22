using System.Collections.Generic;
using SynapseWorld.Core.Extensions;
using SynapseWorld.Core.Meshes;
using SynapseWorld.Habitat.Building;
using SynapseWorld.Habitat.Configs;
using SynapseWorld.Habitat.Views;
using UnityEngine;
using UnityEngine.Rendering;

namespace SynapseWorld.Habitat.Items
{
    // Builds the visible and touchable form of a substance. The solid shape is always the visible one: what looks like a
    // low dome is a low dome to an animal's feet.
    internal sealed class HabitatItemFactory : IHabitatItemFactory
    {
        private const float SliceHeight = 0.34f;
        private const float FilmThickness = 0.07f;

        private readonly IHabitatMaterials _materials;
        private readonly Transform _root;
        private readonly ILooseBodyFactory _bodies;
        private readonly IHabitatPhysics _physics;
        private readonly int _layer;
        private readonly int _groundMask;

        public HabitatItemFactory(IHabitatMaterials materials, Transform root, ILooseBodyFactory bodies, IHabitatPhysics physics)
        {
            _materials = materials;
            _root = root;
            _bodies = bodies;
            _physics = physics;
            _layer = LayerMask.NameToLayer(HabitatLayers.Habitat);
            _groundMask = LayerMask.GetMask(HabitatLayers.Habitat);
        }

        public IOwnedHabitatItem Create(int id, SubstanceDefinition substance, Vector3 position, Vector3 normal)
        {
            var go = new GameObject(substance.DisplayName) { layer = _layer };
            go.transform.SetParent(_root, false);
            go.transform.SetPositionAndRotation(position, Quaternion.FromToRotation(Vector3.up, normal) * Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            var view = go.AddComponent<HabitatItemView>();
            var r = substance.Radius;
            ILooseBody loose = null;
            switch (substance.Shape)
            {
                case SubstanceShape.Slice:
                    Slice(go, view, substance);
                    loose = _bodies.Create(go, 0.95f, Mathf.PI * r * r * r * SliceHeight);
                    break;
                case SubstanceShape.Crystal:
                    Crystal(go, view, substance);
                    loose = _bodies.Create(go, 2.16f, r * r * r * 1.4f);
                    break;
                case SubstanceShape.Sweet:
                    AddPart(view, MeshKit.Ellipsoid(new Vector3(r, r * 0.52f, r), 48, 28), _materials.ForSubstance(substance, false));
                    Solid(go, view, MeshKit.Ellipsoid(new Vector3(r, r * 0.52f, r), 16, 10));
                    loose = _bodies.Create(go, 1.5f, 4.19f * r * r * r * 0.52f);
                    break;
                case SubstanceShape.Lawn:
                    var film = Film(go.transform, r, normal);
                    // Thinner than a hair and clear, it would lay the ground right under it in the dark.
                    AddPart(view, film, _materials.ForSubstance(substance, false)).shadowCastingMode = ShadowCastingMode.Off;
                    go.AddComponent<MeshCollider>().sharedMesh = film;
                    break;
                case SubstanceShape.Paste:
                    AddPart(view, MeshKit.Rock(r, Random.Range(0, 999), 0.2f, 4, new Vector3(1f, 0.5f, 0.92f), 1.1f), _materials.ForSubstance(substance, false));
                    Solid(go, view, MeshKit.Ellipsoid(new Vector3(r, r * 0.5f, r * 0.92f), 14, 8));
                    break;
                default:
                    AddPart(view, MeshKit.Ellipsoid(new Vector3(r, r * 0.42f, r), 48, 24), _materials.ForSubstance(substance, false));
                    Solid(go, view, MeshKit.Ellipsoid(new Vector3(r, r * 0.42f, r), 16, 10));
                    break;
            }

            view.Bind();
            return new HabitatItem(id, substance, normal, view, loose, _physics);
        }

        private static Renderer AddPart(HabitatItemView view, Mesh mesh, Material material)
        {
            var part = new GameObject(mesh.name) { layer = view.gameObject.layer };
            part.transform.SetParent(view.Root, false);
            var filter = part.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            var renderer = part.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            view.AddPart(filter);
            return renderer;
        }

        private void Slice(GameObject go, HabitatItemView view, SubstanceDefinition substance)
        {
            var r = substance.Radius;
            var h = r * SliceHeight;
            // Apples have five seed chambers, bananas three.
            var lobes = substance.Hardness > 0.35f ? 5 : 3;
            AddPart(view, NatureShapes.SliceFlesh(r, h, lobes, Random.Range(0, 99)), _materials.ForSubstance(substance, false));
            AddPart(view, NatureShapes.SliceSkin(r, h, lobes), _materials.ForSubstance(substance, true));
            Solid(go, view, NatureShapes.SliceSolid(r, h, lobes));
        }

        private void Crystal(GameObject go, HabitatItemView view, SubstanceDefinition substance)
        {
            var r = substance.Radius;
            var meshes = new List<Mesh>();
            var places = new List<Matrix4x4>();
            for (var i = 0; i < 4; i++)
            {
                var edge = r * (i == 0 ? 1.15f : Random.Range(0.45f, 0.75f));
                var off = i == 0 ? Vector3.zero : new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(-0.25f, 0.45f), Random.Range(-0.6f, 0.6f)) * r;
                meshes.Add(MeshKit.Box(Vector3.one * edge));
                places.Add(Matrix4x4.TRS(off, Quaternion.Euler(0f, i == 0 ? 0f : Random.Range(-25f, 25f), i == 0 ? 0f : Random.Range(-12f, 12f)), Vector3.one));
            }

            var cluster = MeshKit.Combine(meshes, places, "Crystal");
            foreach (var m in meshes) m.SafeDestroy();
            AddPart(view, cluster, _materials.ForSubstance(substance, false));
            var solid = go.AddComponent<MeshCollider>();
            solid.sharedMesh = cluster;
            solid.convex = true;
        }

        private static void Solid(GameObject go, HabitatItemView view, Mesh shape)
        {
            view.Own(shape);
            var collider = go.AddComponent<MeshCollider>();
            collider.sharedMesh = shape;
            collider.convex = true;
        }

        // A thin film laid over whatever is there: each of its points comes down onto the surface below it, and its edge
        // runs out unevenly, as a colony grows.
        private Mesh Film(Transform at, float radius, Vector3 normal)
        {
            const int sides = 72;
            const int rings = 14;
            var seed = Random.Range(0f, 50f);
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            for (var k = 0; k <= rings; k++)
            {
                var t = (float)k / rings;
                for (var s = 0; s <= sides; s++)
                {
                    var a = (float)(s % sides) / sides * Mathf.PI * 2f;
                    var edge = 0.78f + 0.3f * MeshKit.Noise(new Vector3(Mathf.Cos(a) * 1.4f + seed, Mathf.Sin(a) * 1.4f, seed));
                    var flat = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (radius * edge * t);
                    var above = at.TransformPoint(flat) + normal * 4f;
                    var height = Physics.Raycast(above, -normal, out var hit, 9f, _groundMask, QueryTriggerInteraction.Ignore) ? 4f - hit.distance : 0f;
                    var thickness = FilmThickness * (1f - t * t * t) - 0.01f * t;
                    vertices.Add(flat + Vector3.up * (height + thickness));
                    uvs.Add(new Vector2(t, (float)s / sides));
                }
            }

            for (var k = 0; k < rings; k++)
            {
                for (var s = 0; s < sides; s++)
                {
                    var i = k * (sides + 1) + s;
                    var o = i + sides + 1;
                    triangles.AddRange(new[] { i, o + 1, o, i, i + 1, o + 1 });
                }
            }

            var mesh = new Mesh { name = "Film" };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
