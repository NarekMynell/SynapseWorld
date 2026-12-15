using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using SynapseWorld.Core.Extensions;
using SynapseWorld.Core.Meshes;
using SynapseWorld.Habitat.Configs;
using UnityEngine;
using UnityEngine.Rendering;
using Random = System.Random;

namespace SynapseWorld.Habitat.Building
{
    // Generates the paludarium from the layout: glass tank, soil with its profile visible through the glass, a seawater
    // pool, stones, a fallen branch, a fern, flowering daisies, clover, sea lettuce, and instanced grass, moss, grains
    // and leaf litter. Everything is deterministic for the configured seed.
    internal sealed class TerrariumFactory : IHabitatBuilder, IDisposable
    {
        private const float TerrainStep = 1.25f;

        private readonly HabitatConfig _config;
        private readonly IHabitatLayout _layout;
        private readonly IHabitatMaterials _materials;
        private readonly IInstancedScatter _scatter;
        private readonly IHabitatItems _items;
        private readonly Transform _root;
        private readonly List<UnityEngine.Object> _owned = new List<UnityEngine.Object>();
        private readonly List<Vector3> _reserved = new List<Vector3>();
        private readonly int _layer;
        private readonly int _waterLayer;
        private readonly int _glassLayer;
        private Random _random;

        public TerrariumFactory(HabitatConfig config, IHabitatLayout layout, IHabitatMaterials materials, IInstancedScatter scatter,
            IHabitatItems items, Transform root)
        {
            _config = config;
            _layout = layout;
            _materials = materials;
            _scatter = scatter;
            _items = items;
            _root = root;
            _layer = LayerMask.NameToLayer(HabitatLayers.Habitat);
            _waterLayer = LayerMask.NameToLayer(HabitatLayers.Water);
            _glassLayer = LayerMask.NameToLayer(HabitatLayers.Glass);
        }

        public async UniTask BuildAsync(CancellationToken cancellationToken)
        {
            _random = new Random(_config.Seed);
            BuildTank();
            BuildTerrain();
            BuildPool();
            await UniTask.Yield(cancellationToken);
            BuildRocks();
            BuildBranch();
            BuildFern(new Vector2(-80f, 46f));
            BuildDaisies(new Vector2(14f, 44f));
            BuildClover(new Vector2(-28f, -46f));
            await UniTask.Yield(cancellationToken);
            PlaceFood();
            ScatterGrass();
            ScatterMoss();
            ScatterGround();
            ScatterLitter();
            Physics.SyncTransforms();
            BakeReflections();
        }

        public void Dispose()
        {
            foreach (var owned in _owned) owned.SafeDestroy();
            _owned.Clear();
        }

        private void BuildTank()
        {
            var size = _layout.Interior.size;
            var t = _config.GlassThickness;
            var half = size * 0.5f;
            var walls = new[]
            {
                (new Vector3(0f, half.y, half.z + t * 0.5f), new Vector3(size.x + 2f * t, size.y, t)),
                (new Vector3(0f, half.y, -half.z - t * 0.5f), new Vector3(size.x + 2f * t, size.y, t)),
                (new Vector3(half.x + t * 0.5f, half.y, 0f), new Vector3(t, size.y, size.z)),
                (new Vector3(-half.x - t * 0.5f, half.y, 0f), new Vector3(t, size.y, size.z)),
                (new Vector3(0f, size.y + t * 0.5f, 0f), new Vector3(size.x + 2f * t, t, size.z + 2f * t)),
            };
            foreach (var (centre, extent) in walls) Solid("Glass", MeshKit.Box(extent), _materials.Glass, centre, Quaternion.identity, extent, false).layer = _glassLayer;

            var frame = 7f;
            var rims = new[]
            {
                (new Vector3(0f, size.y + t + frame * 0.5f - 2f, half.z + t), new Vector3(size.x + 2f * t + 4f, frame, frame)),
                (new Vector3(0f, size.y + t + frame * 0.5f - 2f, -half.z - t), new Vector3(size.x + 2f * t + 4f, frame, frame)),
                (new Vector3(half.x + t, size.y + t + frame * 0.5f - 2f, 0f), new Vector3(frame, frame, size.z + 2f * t)),
                (new Vector3(-half.x - t, size.y + t + frame * 0.5f - 2f, 0f), new Vector3(frame, frame, size.z + 2f * t)),
                (new Vector3(0f, -3f, 0f), new Vector3(size.x + 2f * t + 6f, 6f, size.z + 2f * t + 6f)),
            };
            foreach (var (centre, extent) in rims) Solid("Frame", MeshKit.Box(extent), _materials.Frame, centre, Quaternion.identity, extent, true);

            var bench = new Vector3(900f, 30f, 520f);
            Solid("Bench", MeshKit.Box(bench), _materials.Surface(SurfaceKind.Bench), new Vector3(0f, -21f, 60f), Quaternion.identity, Vector3.zero, false);
        }

        private void BuildTerrain()
        {
            var bounds = _layout.Interior;
            var nx = Mathf.CeilToInt(bounds.size.x / TerrainStep) + 1;
            var nz = Mathf.CeilToInt(bounds.size.z / TerrainStep) + 1;
            var vertices = new Vector3[nx * nz];
            var uvs = new Vector2[vertices.Length];
            for (var iz = 0; iz < nz; iz++)
            {
                for (var ix = 0; ix < nx; ix++)
                {
                    var x = Mathf.Min(bounds.min.x + ix * TerrainStep, bounds.max.x);
                    var z = Mathf.Min(bounds.min.z + iz * TerrainStep, bounds.max.z);
                    vertices[iz * nx + ix] = new Vector3(x, _layout.GroundHeight(x, z), z);
                    uvs[iz * nx + ix] = new Vector2(x, z) * 0.05f;
                }
            }

            var soil = new List<int>();
            var sand = new List<int>();
            for (var iz = 0; iz < nz - 1; iz++)
            {
                for (var ix = 0; ix < nx - 1; ix++)
                {
                    var i = iz * nx + ix;
                    var quad = new[] { i, i + nx, i + 1, i + 1, i + nx, i + nx + 1 };
                    var under = vertices[i].y < _layout.WaterLevel + 0.8f && vertices[i + nx + 1].y < _layout.WaterLevel + 0.8f;
                    (under ? sand : soil).AddRange(quad);
                }
            }

            var mesh = new Mesh { name = "Terrain", indexFormat = IndexFormat.UInt32, subMeshCount = 2 };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(soil, 0);
            mesh.SetTriangles(sand, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var go = Owned(new GameObject("Terrain") { layer = _layer });
            go.AddComponent<MeshFilter>().sharedMesh = Own(mesh);
            go.AddComponent<MeshRenderer>().sharedMaterials = new[] { _materials.Surface(SurfaceKind.Soil), _materials.Surface(SurfaceKind.Sand) };
            go.AddComponent<MeshCollider>().sharedMesh = mesh;

            BuildSoilProfile(nx, nz, vertices);
        }

        // The cut face of the substrate seen through the glass.
        private void BuildSoilProfile(int nx, int nz, Vector3[] top)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            void Edge(Func<int, int> index, int count, Vector3 outward)
            {
                var start = vertices.Count;
                for (var k = 0; k < count; k++)
                {
                    var p = top[index(k)];
                    vertices.Add(new Vector3(p.x, 0f, p.z) + outward * 0.05f);
                    vertices.Add(new Vector3(p.x, p.y, p.z) + outward * 0.05f);
                }

                for (var k = 0; k < count - 1; k++)
                {
                    var a = start + k * 2;
                    triangles.AddRange(outward.x + outward.z > 0f ? new[] { a, a + 1, a + 2, a + 2, a + 1, a + 3 } : new[] { a, a + 2, a + 1, a + 2, a + 3, a + 1 });
                }
            }

            Edge(k => k, nx, Vector3.back);
            Edge(k => (nz - 1) * nx + k, nx, Vector3.forward);
            Edge(k => k * nx, nz, Vector3.left);
            Edge(k => k * nx + nx - 1, nz, Vector3.right);
            var mesh = new Mesh { name = "Soil profile", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            var go = Owned(new GameObject("Soil profile") { layer = _layer });
            go.AddComponent<MeshFilter>().sharedMesh = Own(mesh);
            go.AddComponent<MeshRenderer>().sharedMaterial = _materials.Surface(SurfaceKind.SoilProfile);
        }

        private void BuildPool()
        {
            var centre = _layout.PoolCentre;
            var radii = _layout.PoolRadii * 1.3f;
            var disc = MeshKit.Disc(1f, 96);
            var go = Owned(new GameObject("Seawater") { layer = _waterLayer });
            go.transform.SetParent(_root, false);
            go.transform.position = new Vector3(centre.x, _layout.WaterLevel, centre.z);
            go.transform.localScale = new Vector3(radii.x, 1f, radii.y);
            go.AddComponent<MeshFilter>().sharedMesh = Own(disc);
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = _materials.Water;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            var surface = go.AddComponent<BoxCollider>();
            surface.size = new Vector3(2f, 0.2f, 2f);
            surface.isTrigger = true;

            for (var i = 0; i < 6; i++)
            {
                var p = PoolPoint(0.75f);
                var sheet = MeshKit.Leaf(18f + (float)_random.NextDouble() * 14f, 14f + (float)_random.NextDouble() * 8f, 10, 0.15f, 0.25f, 0.6f);
                var rotation = Quaternion.Euler(-12f + (float)_random.NextDouble() * 24f, (float)_random.NextDouble() * 360f, 0f);
                Visual("Sea lettuce", sheet, _materials.Surface(SurfaceKind.Algae), new Vector3(p.x, _layout.GroundHeight(p.x, p.y) + 0.4f, p.y), rotation, true);
            }
        }

        private void BuildRocks()
        {
            var placements = new List<(Vector2 Position, float Radius)>
            {
                (new Vector2(_layout.PoolCentre.x - _layout.PoolRadii.x * 0.95f, _layout.PoolCentre.z + 10f), 15f),
                (new Vector2(_layout.PoolCentre.x + 8f, _layout.PoolCentre.z + _layout.PoolRadii.y * 0.95f), 12f),
                (new Vector2(_layout.PoolCentre.x - 18f, _layout.PoolCentre.z - _layout.PoolRadii.y * 0.9f), 9f),
                (new Vector2(_layout.PoolCentre.x + _layout.PoolRadii.x * 0.6f, _layout.PoolCentre.z - 8f), 8f),
                (new Vector2(78f, 48f), 21f),
                (new Vector2(96f, 36f), 11f),
                (new Vector2(-48f, -12f), 10f),
                (new Vector2(-98f, -52f), 13f),
            };
            for (var i = 0; i < placements.Count; i++)
            {
                var (p, r) = placements[i];
                var mesh = MeshKit.Rock(r, _config.Seed + i * 17, 0.28f, 3);
                var y = _layout.GroundHeight(p.x, p.y) - r * 0.25f;
                var rotation = Quaternion.Euler(0f, (float)_random.NextDouble() * 360f, (float)_random.NextDouble() * 10f);
                var go = Visual("Stone", mesh, _materials.Surface(SurfaceKind.Rock), new Vector3(p.x, y, p.y), rotation, true);
                var collider = go.AddComponent<MeshCollider>();
                collider.sharedMesh = mesh;
                _reserved.Add(new Vector3(p.x, r, p.y));
            }
        }

        private void BuildBranch()
        {
            var start = Ground(-96f, 18f) + new Vector3(0f, 3f, 0f);
            var end = new Vector3(24f, 0f, 38f);
            end.y = _layout.GroundHeight(end.x, end.z) + 16f;
            var path = new List<Vector3>();
            var radii = new List<float>();
            for (var i = 0; i <= 16; i++)
            {
                var t = i / 16f;
                var p = Vector3.Lerp(start, end, t) + new Vector3(0f, Mathf.Sin(t * Mathf.PI) * 4f, Mathf.Sin(t * 5f) * 3f);
                path.Add(p);
                radii.Add(Mathf.Lerp(4.2f, 2.4f, t) * (1f + 0.08f * Mathf.Sin(t * 23f)));
            }

            var mesh = MeshKit.Tube(path, radii, 14);
            var go = Visual("Branch", mesh, _materials.Surface(SurfaceKind.Bark), Vector3.zero, Quaternion.identity, true);
            for (var i = 0; i < path.Count - 1; i += 4)
            {
                var a = path[i];
                var b = path[Mathf.Min(i + 4, path.Count - 1)];
                var child = new GameObject("Branch segment") { layer = _layer };
                child.transform.SetParent(go.transform, false);
                child.transform.SetPositionAndRotation((a + b) * 0.5f, Quaternion.FromToRotation(Vector3.right, (b - a).normalized));
                var segment = child.AddComponent<CapsuleCollider>();
                segment.radius = radii[i];
                segment.height = Vector3.Distance(a, b) + radii[i] * 2f;
                segment.direction = 0;
            }
        }

        private void BuildFern(Vector2 at)
        {
            var meshes = new List<Mesh>();
            var transforms = new List<Matrix4x4>();
            var pinna = MeshKit.Leaf(7f, 2.6f, 6, 0.12f, 0.25f);
            const int fronds = 8;
            for (var f = 0; f < fronds; f++)
            {
                var yaw = f * 360f / fronds + (float)_random.NextDouble() * 20f;
                var length = 58f + (float)_random.NextDouble() * 24f;
                var rachis = new List<Vector3>();
                var radii = new List<float>();
                for (var i = 0; i <= 12; i++)
                {
                    var t = i / 12f;
                    rachis.Add(new Vector3(0f, Mathf.Sin(t * 1.9f) * length * 0.55f, t * length * 0.8f));
                    radii.Add(Mathf.Lerp(0.8f, 0.25f, t));
                }

                var frame = Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0f, yaw, 0f), Vector3.one);
                meshes.Add(MeshKit.Tube(rachis, radii, 5));
                transforms.Add(frame);
                for (var i = 1; i < 12; i++)
                {
                    var t = i / 12f;
                    var size = Mathf.Lerp(1.2f, 0.35f, t) * (0.8f + 0.2f * Mathf.Sin(t * Mathf.PI));
                    var tangent = (rachis[i + 1] - rachis[i - 1]).normalized;
                    var basis = Quaternion.LookRotation(tangent, Vector3.up);
                    foreach (var side in new[] { -1f, 1f })
                    {
                        var r = basis * Quaternion.Euler(10f, 70f * side, side * 15f);
                        transforms.Add(frame * Matrix4x4.TRS(rachis[i], r, Vector3.one * size));
                        meshes.Add(pinna);
                    }
                }
            }

            var fern = MeshKit.Combine(meshes, transforms, "Fern");
            Tint(fern, 0.35f);
            Visual("Fern", fern, _materials.Surface(SurfaceKind.Fern), Ground(at.x, at.y), Quaternion.identity, true);
            foreach (var m in meshes) if (m != pinna) m.SafeDestroy();
            pinna.SafeDestroy();
            _reserved.Add(new Vector3(at.x, 30f, at.y));
        }

        private void BuildDaisies(Vector2 at)
        {
            var leaf = MeshKit.Leaf(16f, 7f, 8, 0.1f, 0.2f, 0.8f);
            var petal = MeshKit.Leaf(5.5f, 1.6f, 5, 0.05f, 0.1f, 0.6f);
            var meshes = new List<Mesh>();
            var transforms = new List<Matrix4x4>();
            for (var i = 0; i < 9; i++) { meshes.Add(leaf); transforms.Add(Matrix4x4.TRS(Vector3.up * 0.5f, Quaternion.Euler(-12f, i * 40f, 0f), Vector3.one)); }
            var rosette = MeshKit.Combine(meshes, transforms, "Daisy leaves");
            Tint(rosette, 0.1f);
            Visual("Daisy leaves", rosette, _materials.Surface(SurfaceKind.Clover), Ground(at.x, at.y), Quaternion.identity, true);

            var heights = new[] { 42f, 55f, 34f };
            for (var h = 0; h < heights.Length; h++)
            {
                var offset = new Vector3(Mathf.Cos(h * 2.1f) * 6f, 0f, Mathf.Sin(h * 2.1f) * 6f);
                var basePoint = Ground(at.x + offset.x, at.y + offset.z);
                var lean = new Vector3(offset.x, 0f, offset.z) * 0.35f;
                var head = basePoint + Vector3.up * heights[h] + lean;
                var stalk = new List<Vector3> { basePoint, Vector3.Lerp(basePoint, head, 0.5f) + lean * 0.3f, head };
                var stem = MeshKit.Tube(stalk, new List<float> { 0.7f, 0.6f, 0.5f }, 6);
                Tint(stem, 0.2f);
                Visual("Daisy stalk", stem, _materials.Surface(SurfaceKind.Stem), Vector3.zero, Quaternion.identity, true);

                var petals = new List<Mesh>();
                var placements = new List<Matrix4x4>();
                for (var p = 0; p < 22; p++)
                {
                    petals.Add(petal);
                    placements.Add(Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(-8f, p * 360f / 22f, 0f), Vector3.one));
                }

                var flower = MeshKit.Combine(petals, placements, "Daisy petals");
                Visual("Daisy flower", flower, _materials.Surface(SurfaceKind.Petal), head, Quaternion.Euler(0f, h * 40f, 0f), false);
                var disc = MeshKit.Ellipsoid(new Vector3(2.4f, 1.2f, 2.4f), 20, 10);
                var discObject = Visual("Daisy disc", disc, _materials.Surface(SurfaceKind.FlowerDisc), head, Quaternion.identity, false);
                discObject.AddComponent<SphereCollider>().radius = 2.4f;
                if (_config.Nectar != null) _items.Place(_config.Nectar, head + Vector3.up * 1.1f, Vector3.up);
            }

            _reserved.Add(new Vector3(at.x, 20f, at.y));
            leaf.SafeDestroy();
            petal.SafeDestroy();
        }

        private void BuildClover(Vector2 at)
        {
            var leaflet = MeshKit.Leaf(6f, 6.5f, 6, 0.08f, 0.15f, 0.45f);
            var meshes = new List<Mesh>();
            var transforms = new List<Matrix4x4>();
            for (var i = 0; i < 16; i++)
            {
                var a = (float)_random.NextDouble() * Mathf.PI * 2f;
                var d = (float)_random.NextDouble() * 14f;
                var p = new Vector3(Mathf.Cos(a) * d, 0f, Mathf.Sin(a) * d);
                p.y = _layout.GroundHeight(at.x + p.x, at.y + p.z) - _layout.GroundHeight(at.x, at.y);
                var height = 6f + (float)_random.NextDouble() * 8f;
                meshes.Add(MeshKit.Tube(new[] { p, p + Vector3.up * height }, new[] { 0.35f, 0.3f }, 5, false));
                transforms.Add(Matrix4x4.identity);
                var yaw = (float)_random.NextDouble() * 360f;
                for (var l = 0; l < 3; l++)
                {
                    meshes.Add(leaflet);
                    transforms.Add(Matrix4x4.TRS(p + Vector3.up * height, Quaternion.Euler(-20f, yaw + l * 120f, 0f), Vector3.one));
                }
            }

            var clover = MeshKit.Combine(meshes, transforms, "Clover");
            Tint(clover, 0.15f);
            Visual("Clover", clover, _materials.Surface(SurfaceKind.Clover), Ground(at.x, at.y), Quaternion.identity, true);
            foreach (var m in meshes) if (m != leaflet) m.SafeDestroy();
            leaflet.SafeDestroy();
            _reserved.Add(new Vector3(at.x, 16f, at.y));
        }

        private void PlaceFood()
        {
            var banana = Ground(-50f, 24f);
            if (_config.Banana != null) _items.Place(_config.Banana, banana, Vector3.up);
            if (_config.Yeast != null) _items.Place(_config.Yeast, banana + new Vector3(3f, _config.Banana != null ? _config.Banana.Radius * 0.35f : 0f, 2f), Vector3.up);
            if (_config.Apple != null) _items.Place(_config.Apple, Ground(-12f, -36f), Vector3.up);
            if (_config.Bacteria != null) _items.Place(_config.Bacteria, Ground(-80f, -26f) + Vector3.up * 0.05f, Vector3.up);
            _reserved.Add(new Vector3(-50f, 16f, 24f));
            _reserved.Add(new Vector3(-12f, 14f, -36f));
            _reserved.Add(new Vector3(-80f, 18f, -26f));
        }

        private void ScatterGrass()
        {
            var blades = new[] { MeshKit.Blade(2.2f, 46f, 7, 0.32f), MeshKit.Blade(1.8f, 64f, 8, 0.45f, 0.5f), MeshKit.Blade(2.6f, 32f, 6, 0.2f, 0.1f) };
            foreach (var blade in blades) Own(blade);
            var sets = new[] { NewSet(), NewSet(), NewSet() };
            for (var tuft = 0; tuft < 34; tuft++)
            {
                if (!LandPoint(out var centre, 8f)) continue;
                var count = 14 + _random.Next(20);
                for (var b = 0; b < count; b++)
                {
                    var a = (float)_random.NextDouble() * Mathf.PI * 2f;
                    var r = (float)Math.Sqrt(_random.NextDouble()) * 7f;
                    var x = centre.x + Mathf.Cos(a) * r;
                    var z = centre.y + Mathf.Sin(a) * r;
                    if (_layout.IsInPool(x, z)) continue;
                    var p = new Vector3(x, _layout.GroundHeight(x, z) - 0.5f, z);
                    var rotation = Quaternion.Euler((float)_random.NextDouble() * 16f - 8f, (float)_random.NextDouble() * 360f, (float)_random.NextDouble() * 16f - 8f);
                    var scale = 0.45f + (float)_random.NextDouble() * 0.65f;
                    var dry = _random.NextDouble() < 0.12;
                    var tint = dry ? new Vector4(1.35f, 1.15f, 0.55f, 1f) : new Vector4(0.85f + (float)_random.NextDouble() * 0.3f, 0.9f + (float)_random.NextDouble() * 0.2f, 0.8f, 1f);
                    var set = sets[_random.Next(3)];
                    set.Matrices.Add(Matrix4x4.TRS(p, rotation, Vector3.one * scale));
                    set.Colours.Add(tint);
                    set.Parameters.Add(new Vector4((float)_random.NextDouble(), 0f, 0f, 0f));
                }
            }

            for (var i = 0; i < blades.Length; i++) _scatter.Add(blades[i], _materials.Surface(SurfaceKind.Grass), sets[i].Matrices, sets[i].Colours, sets[i].Parameters, ShadowCastingMode.On);
        }

        private void ScatterMoss()
        {
            var tuftMeshes = new List<Mesh>();
            var transforms = new List<Matrix4x4>();
            var blade = MeshKit.Blade(0.5f, 2.4f, 3, 0.4f);
            for (var i = 0; i < 7; i++) { tuftMeshes.Add(blade); transforms.Add(Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(25f, i * 51f, 0f), Vector3.one)); }
            var tuft = Own(MeshKit.Combine(tuftMeshes, transforms, "Moss tuft"));
            blade.SafeDestroy();

            var set = NewSet();
            var patches = new List<Vector2> { new Vector2(_layout.PoolCentre.x - 46f, _layout.PoolCentre.z + 22f), new Vector2(-70f, 40f), new Vector2(90f, 55f), new Vector2(-95f, -40f), new Vector2(30f, -55f) };
            foreach (var patch in patches)
            {
                for (var i = 0; i < 650; i++)
                {
                    var a = (float)_random.NextDouble() * Mathf.PI * 2f;
                    var r = (float)Math.Sqrt(_random.NextDouble()) * 18f;
                    var x = patch.x + Mathf.Cos(a) * r;
                    var z = patch.y + Mathf.Sin(a) * r * 0.8f;
                    if (_layout.IsInPool(x, z) || !Inside(x, z, 2f)) continue;
                    set.Matrices.Add(Matrix4x4.TRS(new Vector3(x, _layout.GroundHeight(x, z) - 0.2f, z), Quaternion.Euler(0f, (float)_random.NextDouble() * 360f, 0f), Vector3.one * (0.7f + (float)_random.NextDouble() * 0.8f)));
                    set.Colours.Add(new Vector4(0.8f + (float)_random.NextDouble() * 0.4f, 0.9f + (float)_random.NextDouble() * 0.2f, 0.7f + (float)_random.NextDouble() * 0.3f, 1f));
                    set.Parameters.Add(new Vector4((float)_random.NextDouble(), 0f, 0f, 0f));
                }
            }

            _scatter.Add(tuft, _materials.Surface(SurfaceKind.Moss), set.Matrices, set.Colours, set.Parameters, ShadowCastingMode.Off);
        }

        private void ScatterGround()
        {
            var grain = Own(MeshKit.Rock(1f, 3, 0.45f, 0));
            var pebble = Own(MeshKit.Rock(1f, 11, 0.3f, 1));
            var grains = NewSet();
            var sand = NewSet();
            var pebbles = NewSet();
            var bounds = _layout.Interior;
            for (var i = 0; i < 16000; i++)
            {
                var x = Mathf.Lerp(bounds.min.x + 1f, bounds.max.x - 1f, (float)_random.NextDouble());
                var z = Mathf.Lerp(bounds.min.z + 1f, bounds.max.z - 1f, (float)_random.NextDouble());
                var submerged = _layout.IsInPool(x, z);
                var size = submerged ? 0.15f + (float)_random.NextDouble() * 0.35f : 0.2f + (float)Math.Pow(_random.NextDouble(), 2.5) * 1.6f;
                var p = new Vector3(x, _layout.GroundHeight(x, z) - size * 0.35f, z);
                var set = submerged ? sand : grains;
                set.Matrices.Add(Matrix4x4.TRS(p, UnityEngine.Random.rotationUniform, new Vector3(size, size * 0.8f, size)));
                var shade = 0.75f + (float)_random.NextDouble() * 0.5f;
                set.Colours.Add(new Vector4(shade, shade * (0.95f + (float)_random.NextDouble() * 0.1f), shade * 0.95f, 1f));
                set.Parameters.Add(new Vector4((float)_random.NextDouble(), 0f, 0f, 0f));
            }

            for (var i = 0; i < 420; i++)
            {
                var x = Mathf.Lerp(bounds.min.x + 2f, bounds.max.x - 2f, (float)_random.NextDouble());
                var z = Mathf.Lerp(bounds.min.z + 2f, bounds.max.z - 2f, (float)_random.NextDouble());
                var size = 1.6f + (float)_random.NextDouble() * 4f;
                var p = new Vector3(x, _layout.GroundHeight(x, z) - size * 0.3f, z);
                pebbles.Matrices.Add(Matrix4x4.TRS(p, UnityEngine.Random.rotationUniform, new Vector3(size, size * 0.65f, size * 0.9f)));
                var submerged = _layout.IsInPool(x, z);
                pebbles.Colours.Add(submerged ? new Vector4(1.1f, 1.08f, 1f, 1f) : new Vector4(0.8f + (float)_random.NextDouble() * 0.3f, 0.8f, 0.78f, 1f));
                pebbles.Parameters.Add(new Vector4((float)_random.NextDouble(), 0f, 0f, 0f));
            }

            _scatter.Add(grain, _materials.Surface(SurfaceKind.Grain), grains.Matrices, grains.Colours, grains.Parameters, ShadowCastingMode.Off);
            _scatter.Add(grain, _materials.Surface(SurfaceKind.Sand), sand.Matrices, sand.Colours, sand.Parameters, ShadowCastingMode.Off);
            _scatter.Add(pebble, _materials.Surface(SurfaceKind.Pebble), pebbles.Matrices, pebbles.Colours, pebbles.Parameters, ShadowCastingMode.On);
        }

        private void ScatterLitter()
        {
            var leaf = Own(MeshKit.Leaf(14f, 7f, 8, 0.18f, 0.35f, 0.9f));
            var set = NewSet();
            for (var i = 0; i < 140; i++)
            {
                if (!LandPoint(out var p, 4f)) continue;
                var scale = 0.6f + (float)_random.NextDouble() * 0.8f;
                var rotation = Quaternion.Euler((float)_random.NextDouble() * 30f - 15f, (float)_random.NextDouble() * 360f, (float)_random.NextDouble() * 30f - 15f);
                set.Matrices.Add(Matrix4x4.TRS(new Vector3(p.x, _layout.GroundHeight(p.x, p.y) + 0.2f, p.y), rotation, Vector3.one * scale));
                var hue = (float)_random.NextDouble();
                set.Colours.Add(new Vector4(0.8f + hue * 0.5f, 0.75f + hue * 0.3f, 0.7f, 1f));
                set.Parameters.Add(new Vector4((float)_random.NextDouble(), 0f, 0f, 0f));
            }

            _scatter.Add(leaf, _materials.Surface(SurfaceKind.Litter), set.Matrices, set.Colours, set.Parameters, ShadowCastingMode.On);
        }

        private void BakeReflections()
        {
            var go = Owned(new GameObject("Reflections"));
            go.transform.position = new Vector3(0f, _layout.Interior.center.y, 0f);
            var probe = go.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            probe.size = new Vector3(1500f, 900f, 1500f);
            probe.resolution = 128;
            probe.nearClipPlane = 1f;
            probe.farClipPlane = 3000f;
            probe.RenderProbe();
        }

        private bool LandPoint(out Vector2 point, float clearance)
        {
            var bounds = _layout.Interior;
            for (var attempt = 0; attempt < 24; attempt++)
            {
                var x = Mathf.Lerp(bounds.min.x + clearance, bounds.max.x - clearance, (float)_random.NextDouble());
                var z = Mathf.Lerp(bounds.min.z + clearance, bounds.max.z - clearance, (float)_random.NextDouble());
                if (_layout.IsInPool(x, z) || Near(x, z, clearance)) continue;
                point = new Vector2(x, z);
                return true;
            }

            point = default;
            return false;
        }

        private bool Near(float x, float z, float clearance)
        {
            foreach (var r in _reserved)
            {
                var dx = x - r.x;
                var dz = z - r.z;
                if (dx * dx + dz * dz < (r.y + clearance) * (r.y + clearance)) return true;
            }

            if (Mathf.Abs(x - _layout.PoolCentre.x) / (_layout.PoolRadii.x * 1.15f) < 1f && Mathf.Abs(z - _layout.PoolCentre.z) / (_layout.PoolRadii.y * 1.15f) < 1f) return true;
            return false;
        }

        private bool Inside(float x, float z, float margin)
        {
            var b = _layout.Interior;
            return x > b.min.x + margin && x < b.max.x - margin && z > b.min.z + margin && z < b.max.z - margin;
        }

        private Vector2 PoolPoint(float fraction)
        {
            var a = (float)_random.NextDouble() * Mathf.PI * 2f;
            var r = (float)Math.Sqrt(_random.NextDouble()) * fraction;
            return new Vector2(_layout.PoolCentre.x + Mathf.Cos(a) * r * _layout.PoolRadii.x, _layout.PoolCentre.z + Mathf.Sin(a) * r * _layout.PoolRadii.y);
        }

        private Vector3 Ground(float x, float z) => new Vector3(x, _layout.GroundHeight(x, z), z);

        private static void Tint(Mesh mesh, float stiffBase)
        {
            var colours = mesh.colors;
            if (colours.Length == 0) return;
            for (var i = 0; i < colours.Length; i++) colours[i].r = Mathf.Clamp01((colours[i].r - stiffBase) / (1f - stiffBase));
            mesh.colors = colours;
        }

        private GameObject Visual(string name, Mesh mesh, Material material, Vector3 position, Quaternion rotation, bool shadows)
        {
            var go = Owned(new GameObject(name) { layer = _layer });
            go.transform.SetPositionAndRotation(position, rotation);
            go.AddComponent<MeshFilter>().sharedMesh = Own(mesh);
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }

        private GameObject Solid(string name, Mesh mesh, Material material, Vector3 centre, Quaternion rotation, Vector3 colliderSize, bool shadows)
        {
            var go = Visual(name, mesh, material, centre, rotation, shadows);
            if (colliderSize != Vector3.zero) go.AddComponent<BoxCollider>().size = colliderSize;
            return go;
        }

        private GameObject Owned(GameObject go)
        {
            go.transform.SetParent(_root, true);
            _owned.Add(go);
            return go;
        }

        private T Own<T>(T asset) where T : UnityEngine.Object
        {
            _owned.Add(asset);
            return asset;
        }

        private static ScatterSet NewSet() => new ScatterSet();

        private sealed class ScatterSet
        {
            public List<Matrix4x4> Matrices { get; } = new List<Matrix4x4>();

            public List<Vector4> Colours { get; } = new List<Vector4>();

            public List<Vector4> Parameters { get; } = new List<Vector4>();
        }
    }
}
