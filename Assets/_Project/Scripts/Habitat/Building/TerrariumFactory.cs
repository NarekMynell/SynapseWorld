using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using SynapseWorld.Core.Extensions;
using SynapseWorld.Core.Meshes;
using SynapseWorld.Habitat.Configs;
using SynapseWorld.Habitat.Fields;
using SynapseWorld.Habitat.Items;
using UnityEngine;
using UnityEngine.Rendering;
using Random = System.Random;

namespace SynapseWorld.Habitat.Building
{
    // Generates the paludarium from the layout: glass tank, soil with its profile visible through the glass, a seawater
    // pool, stones, a fallen branch, a fern, flowering daisies, clover, mushrooms, sea lettuce, and scattered grass,
    // moss, grains, pebbles, twigs and leaf litter. Tall plants stand at the back and sides so the ground in front
    // stays in view. Everything drawn as solid is solid: its collider is its own visible surface, or it has a place in
    // the relief map. Loose things (pebbles, twigs, dead leaves, food) have weight, are strewn a little above the ground
    // and fall to where they lie before the tank is shown. Everything is deterministic for the configured seed.
    internal sealed class TerrariumFactory : IHabitatBuilder, IDisposable
    {
        private const float TerrainStep = 1.25f;
        private static readonly int PaneHalfSizeId = Shader.PropertyToID("_PaneHalfSize");

        private readonly HabitatConfig _config;
        private readonly IHabitatLayout _layout;
        private readonly IHabitatMaterials _materials;
        private readonly IInstancedScatter _scatter;
        private readonly IHabitatItems _items;
        private readonly IReliefMap _relief;
        private readonly IPropRegistry _props;
        private readonly ILooseBodyFactory _bodies;
        private readonly ISettling _settling;
        private readonly Transform _root;
        private readonly List<UnityEngine.Object> _owned = new List<UnityEngine.Object>();
        private readonly List<Vector3> _reserved = new List<Vector3>();
        private readonly int _layer;
        private readonly int _waterLayer;
        private readonly int _glassLayer;
        private readonly int _foliageLayer;
        private Random _random;

        public TerrariumFactory(HabitatConfig config, IHabitatLayout layout, IHabitatMaterials materials, IInstancedScatter scatter,
            IHabitatItems items, IReliefMap relief, IPropRegistry props, ILooseBodyFactory bodies, ISettling settling, Transform root)
        {
            _config = config;
            _layout = layout;
            _materials = materials;
            _scatter = scatter;
            _items = items;
            _relief = relief;
            _props = props;
            _bodies = bodies;
            _settling = settling;
            _root = root;
            _layer = LayerMask.NameToLayer(HabitatLayers.Habitat);
            _waterLayer = LayerMask.NameToLayer(HabitatLayers.Water);
            _glassLayer = LayerMask.NameToLayer(HabitatLayers.Glass);
            _foliageLayer = LayerMask.NameToLayer(HabitatLayers.Foliage);
        }

        public async UniTask BuildAsync(IProgress<float> progress, CancellationToken cancellationToken)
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
            BuildMushrooms(new Vector2(-62f, 30f));
            await UniTask.Yield(cancellationToken);
            ScatterGrass();
            ScatterMoss();
            Physics.SyncTransforms();
            PlaceFood();
            ScatterGround();
            ScatterLitter();
            ScatterTwigs();
            Physics.SyncTransforms();
            await _settling.SettleAsync(progress, cancellationToken);
            PlaceYeast();
            BakeReflections();
            progress?.Report(1f);
        }

        public void Dispose()
        {
            foreach (var owned in _owned) owned.SafeDestroy();
            _owned.Clear();
            _relief.Clear();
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
            foreach (var (centre, extent) in walls)
            {
                var pane = Solid("Glass", MeshKit.Box(extent), _materials.Glass, centre, Quaternion.identity, extent, false);
                pane.layer = _glassLayer;
                var block = new MaterialPropertyBlock();
                block.SetVector(PaneHalfSizeId, extent * 0.5f);
                pane.GetComponent<MeshRenderer>().SetPropertyBlock(block);
            }

            // Silicone seams where the panes meet.
            const float bead = 1.6f;
            foreach (var x in new[] { -half.x + bead * 0.5f, half.x - bead * 0.5f })
            {
                foreach (var z in new[] { -half.z + bead * 0.5f, half.z - bead * 0.5f })
                {
                    var seam = new Vector3(bead, size.y, bead);
                    Solid("Seam", MeshKit.Box(seam), _materials.Surface(SurfaceKind.Silicone), new Vector3(x, half.y, z), Quaternion.identity, Vector3.zero, false);
                }
            }

            var frame = 7f;
            var rims = new[]
            {
                (new Vector3(0f, size.y + t + frame * 0.5f - 2f, half.z + t), new Vector3(size.x + 2f * t + 4f, frame, frame)),
                (new Vector3(0f, size.y + t + frame * 0.5f - 2f, -half.z - t), new Vector3(size.x + 2f * t + 4f, frame, frame)),
                (new Vector3(half.x + t, size.y + t + frame * 0.5f - 2f, 0f), new Vector3(frame, frame, size.z + 2f * t)),
                (new Vector3(-half.x - t, size.y + t + frame * 0.5f - 2f, 0f), new Vector3(frame, frame, size.z + 2f * t)),
                (new Vector3(0f, -3f, 0f), new Vector3(size.x + 2f * t + 6f, 6f, size.z + 2f * t + 6f)),
            };
            // The frame is solid to walk on but, like the glass, not in the way of the pointer or the camera.
            foreach (var (centre, extent) in rims) Solid("Frame", MeshKit.Box(extent), _materials.Frame, centre, Quaternion.identity, extent, true).layer = _glassLayer;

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
            var colours = new Color[vertices.Length];
            for (var iz = 0; iz < nz; iz++)
            {
                for (var ix = 0; ix < nx; ix++)
                {
                    var x = Mathf.Min(bounds.min.x + ix * TerrainStep, bounds.max.x);
                    var z = Mathf.Min(bounds.min.z + iz * TerrainStep, bounds.max.z);
                    vertices[iz * nx + ix] = new Vector3(x, _layout.GroundHeight(x, z), z);
                    uvs[iz * nx + ix] = new Vector2(x, z) * 0.05f;
                    colours[iz * nx + ix] = new Color(0f, Shore(x, z), 0f, 1f);
                }
            }

            var triangles = new int[(nx - 1) * (nz - 1) * 6];
            var t = 0;
            for (var iz = 0; iz < nz - 1; iz++)
            {
                for (var ix = 0; ix < nx - 1; ix++)
                {
                    var i = iz * nx + ix;
                    triangles[t++] = i;
                    triangles[t++] = i + nx;
                    triangles[t++] = i + 1;
                    triangles[t++] = i + 1;
                    triangles[t++] = i + nx;
                    triangles[t++] = i + nx + 1;
                }
            }

            var mesh = new Mesh { name = "Terrain", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(colours);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var go = Owned(new GameObject("Terrain") { layer = _layer });
            go.AddComponent<MeshFilter>().sharedMesh = Own(mesh);
            go.AddComponent<MeshRenderer>().sharedMaterial = _materials.Surface(SurfaceKind.Soil);
            go.AddComponent<MeshCollider>().sharedMesh = mesh;

            BuildSoilProfile(nx, nz, vertices);
        }

        // How far the ground here is beach: all of it under the pool, none of it a few millimetres up the bank.
        private float Shore(float x, float z)
        {
            var dx = (x - _layout.PoolCentre.x) / _layout.PoolRadii.x;
            var dz = (z - _layout.PoolCentre.z) / _layout.PoolRadii.y;
            var near = Mathf.InverseLerp(1.5f, 1.2f, Mathf.Sqrt(dx * dx + dz * dz));
            var low = Mathf.InverseLerp(3.2f, 0.4f, _layout.GroundHeight(x, z) - _layout.WaterLevel);
            return Mathf.Min(near, low);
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
            const int steps = 24;
            var path = new List<Vector3>();
            var radii = new List<float>();
            for (var i = 0; i <= steps; i++)
            {
                var t = (float)i / steps;
                var p = Vector3.Lerp(start, end, t) + new Vector3(0f, Mathf.Sin(t * Mathf.PI) * 4f, Mathf.Sin(t * 5f) * 3f);
                path.Add(p);
                radii.Add(Mathf.Lerp(4.2f, 2.4f, t) * (1f + 0.08f * Mathf.Sin(t * 23f)));
            }

            // The stubs of the twigs it has lost stand upward and to the side, leaning toward its thin end.
            var parts = new List<Mesh> { NatureShapes.Log(path, radii, 18, true, _config.Seed) };
            var places = new List<Matrix4x4> { Matrix4x4.identity };
            foreach (var (at, turn, length) in new[] { (At: 0.24f, Turn: 40f, Length: 11f), (At: 0.52f, Turn: -65f, Length: 15f), (At: 0.78f, Turn: 110f, Length: 8f) })
            {
                var i = Mathf.RoundToInt(at * steps);
                var along = (path[i + 1] - path[i - 1]).normalized;
                var away = Quaternion.AngleAxis(turn, along) * Vector3.ProjectOnPlane(Vector3.up, along).normalized;
                var direction = (away + along * 0.7f).normalized;
                var stub = new List<Vector3>();
                var girth = new List<float>();
                for (var k = 0; k <= 4; k++)
                {
                    var t = k / 4f;
                    stub.Add(path[i] + direction * (t * length) + away * (Mathf.Sin(t * 2.2f) * length * 0.06f));
                    girth.Add(radii[i] * 0.42f * Mathf.Lerp(1.25f, 0.7f, t));
                }

                parts.Add(NatureShapes.Log(stub, girth, 10, true, _config.Seed + i));
                places.Add(Matrix4x4.identity);
            }

            var mesh = MeshKit.Combine(parts, places, "Branch");
            foreach (var part in parts) part.SafeDestroy();
            var go = Visual("Branch", mesh, _materials.Surface(SurfaceKind.Bark), Vector3.zero, Quaternion.identity, true);
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        private void BuildFern(Vector2 at)
        {
            var leaves = new List<Mesh>();
            var leafTransforms = new List<Matrix4x4>();
            var stalks = new List<Mesh>();
            var stalkTransforms = new List<Matrix4x4>();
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
                stalks.Add(MeshKit.Tube(rachis, radii, 6));
                stalkTransforms.Add(frame);
                for (var i = 1; i < 12; i++)
                {
                    var t = i / 12f;
                    var size = Mathf.Lerp(1.2f, 0.35f, t) * (0.8f + 0.2f * Mathf.Sin(t * Mathf.PI));
                    var tangent = (rachis[i + 1] - rachis[i - 1]).normalized;
                    var basis = Quaternion.LookRotation(tangent, Vector3.up);
                    foreach (var side in new[] { -1f, 1f })
                    {
                        var r = basis * Quaternion.Euler(10f, 70f * side, side * 15f);
                        leafTransforms.Add(frame * Matrix4x4.TRS(rachis[i], r, Vector3.one * size));
                        leaves.Add(pinna);
                    }
                }
            }

            var fern = MeshKit.Combine(leaves, leafTransforms, "Fern");
            Tint(fern, 0.35f);
            CollideLeaf(Visual("Fern", fern, _materials.Surface(SurfaceKind.Fern), Ground(at.x, at.y), Quaternion.identity, true), fern);
            var stems = MeshKit.Combine(stalks, stalkTransforms, "Fern stalks");
            Tint(stems, 0.35f);
            CollideLeaf(Visual("Fern stalks", stems, _materials.Surface(SurfaceKind.Stem), Ground(at.x, at.y), Quaternion.identity, true), stems);
            foreach (var m in stalks) m.SafeDestroy();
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
            CollideLeaf(Visual("Daisy leaves", rosette, _materials.Surface(SurfaceKind.Clover), Ground(at.x, at.y), Quaternion.identity, true), rosette);

            var heights = new[] { 42f, 55f, 34f };
            for (var h = 0; h < heights.Length; h++)
            {
                var offset = new Vector3(Mathf.Cos(h * 2.1f) * 6f, 0f, Mathf.Sin(h * 2.1f) * 6f);
                var basePoint = Ground(at.x + offset.x, at.y + offset.z);
                var lean = new Vector3(offset.x, 0f, offset.z) * 0.35f;
                var head = basePoint + Vector3.up * heights[h] + lean;
                var stalk = new List<Vector3> { basePoint - Vector3.up * 0.5f, Vector3.Lerp(basePoint, head, 0.5f) + lean * 0.3f, head };
                var stem = MeshKit.Tube(stalk, new List<float> { 0.7f, 0.6f, 0.5f }, 8);
                Tint(stem, 0.2f);
                Collide(Visual("Daisy stalk", stem, _materials.Surface(SurfaceKind.Stem), Vector3.zero, Quaternion.identity, true), stem);

                var petals = new List<Mesh>();
                var placements = new List<Matrix4x4>();
                for (var p = 0; p < 22; p++)
                {
                    petals.Add(petal);
                    placements.Add(Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(-8f, p * 360f / 22f, 0f), Vector3.one));
                }

                var flower = MeshKit.Combine(petals, placements, "Daisy petals");
                CollideLeaf(Visual("Daisy flower", flower, _materials.Surface(SurfaceKind.Petal), head, Quaternion.Euler(0f, h * 40f, 0f), false), flower);
                var disc = MeshKit.Ellipsoid(new Vector3(2.4f, 1.2f, 2.4f), 20, 10);
                var discObject = Visual("Daisy disc", disc, _materials.Surface(SurfaceKind.FlowerDisc), head, Quaternion.identity, false);
                Collide(discObject, disc);
                if (_config.Nectar != null) _items.Place(_config.Nectar, head + Vector3.up * 1.1f, Vector3.up);
            }

            _reserved.Add(new Vector3(at.x, 20f, at.y));
            leaf.SafeDestroy();
            petal.SafeDestroy();
        }

        private void BuildClover(Vector2 at)
        {
            var leaflet = MeshKit.Leaf(6f, 6.5f, 6, 0.08f, 0.15f, 0.45f);
            var leaves = new List<Mesh>();
            var leafTransforms = new List<Matrix4x4>();
            var stalks = new List<Mesh>();
            var stalkTransforms = new List<Matrix4x4>();
            for (var i = 0; i < 16; i++)
            {
                var a = (float)_random.NextDouble() * Mathf.PI * 2f;
                var d = (float)_random.NextDouble() * 14f;
                var p = new Vector3(Mathf.Cos(a) * d, 0f, Mathf.Sin(a) * d);
                p.y = _layout.GroundHeight(at.x + p.x, at.y + p.z) - _layout.GroundHeight(at.x, at.y);
                var height = 6f + (float)_random.NextDouble() * 8f;
                stalks.Add(MeshKit.Tube(new[] { p - Vector3.up * 0.4f, p + Vector3.up * height }, new[] { 0.35f, 0.3f }, 6));
                stalkTransforms.Add(Matrix4x4.identity);
                var yaw = (float)_random.NextDouble() * 360f;
                for (var l = 0; l < 3; l++)
                {
                    leaves.Add(leaflet);
                    leafTransforms.Add(Matrix4x4.TRS(p + Vector3.up * height, Quaternion.Euler(-20f, yaw + l * 120f, 0f), Vector3.one));
                }
            }

            var clover = MeshKit.Combine(leaves, leafTransforms, "Clover");
            Tint(clover, 0.15f);
            CollideLeaf(Visual("Clover", clover, _materials.Surface(SurfaceKind.Clover), Ground(at.x, at.y), Quaternion.identity, true), clover);
            var stems = MeshKit.Combine(stalks, stalkTransforms, "Clover stalks");
            Tint(stems, 0.15f);
            CollideLeaf(Visual("Clover stalks", stems, _materials.Surface(SurfaceKind.Stem), Ground(at.x, at.y), Quaternion.identity, true), stems);
            foreach (var m in stalks) m.SafeDestroy();
            leaflet.SafeDestroy();
            _reserved.Add(new Vector3(at.x, 16f, at.y));
        }

        // A troop of small brown mushrooms in the damp shade behind the branch.
        private void BuildMushrooms(Vector2 at)
        {
            for (var i = 0; i < 7; i++)
            {
                var a = i * 2.4f;
                var d = 2f + i * 1.7f;
                var basePoint = Ground(at.x + Mathf.Cos(a) * d, at.y + Mathf.Sin(a) * d);
                var height = 5f + (float)_random.NextDouble() * 8f;
                var cap = 2.2f + (float)_random.NextDouble() * 2.4f;
                var lean = new Vector3((float)_random.NextDouble() - 0.5f, 0f, (float)_random.NextDouble() - 0.5f) * 2.5f;
                var top = basePoint + Vector3.up * height + lean;
                // The stem bends from the ground up into the middle of the cap.
                var foot = basePoint - Vector3.up * 0.5f;
                var knee = Vector3.Lerp(basePoint, top, 0.5f) + lean * 0.2f;
                var stalk = new List<Vector3>();
                var girth = new List<float>();
                for (var k = 0; k <= 6; k++)
                {
                    var t = k / 6f;
                    stalk.Add(Vector3.Lerp(Vector3.Lerp(foot, knee, t), Vector3.Lerp(knee, top, t), t));
                    girth.Add(Mathf.Lerp(0.75f, 0.5f, t));
                }

                var stem = NatureShapes.Log(stalk, girth, 10, false, i);
                Collide(Visual("Mushroom stem", stem, _materials.Surface(SurfaceKind.MushroomStem), Vector3.zero, Quaternion.identity, true), stem);
                var tall = cap * 0.62f;
                var dome = NatureShapes.MushroomCap(cap, tall, 28);
                var tilt = Quaternion.FromToRotation(Vector3.up, (top - knee).normalized);
                Collide(Visual("Mushroom cap", dome, _materials.Surface(SurfaceKind.MushroomCap), top - tilt * Vector3.up * (tall * 0.36f), tilt, true), dome);
            }

            _reserved.Add(new Vector3(at.x, 12f, at.y));
        }

        private void PlaceFood()
        {
            // Solid food is set down just above the ground and finds its own rest.
            var above = Vector3.up * 1.5f;
            if (_config.Banana != null) _items.Place(_config.Banana, Ground(-50f, 24f) + above, Vector3.up);
            if (_config.Apple != null) _items.Place(_config.Apple, Ground(-12f, -36f) + above, Vector3.up);
            if (_config.Bacteria != null) _items.Place(_config.Bacteria, Ground(-80f, -26f), Vector3.up);
            if (_config.Candy != null) _items.Place(_config.Candy, Ground(-4f, -50f) + above, Vector3.up);
            _reserved.Add(new Vector3(-50f, 16f, 24f));
            _reserved.Add(new Vector3(-12f, 14f, -36f));
            _reserved.Add(new Vector3(-80f, 18f, -26f));
            _reserved.Add(new Vector3(-4f, 6f, -50f));
        }

        // The yeast goes on the banana once the banana lies still.
        private void PlaceYeast()
        {
            if (_config.Yeast == null) return;
            var over = Ground(-47f, 26f) + Vector3.up * 30f;
            var found = Physics.Raycast(over, Vector3.down, out var hit, 60f, LayerMask.GetMask(HabitatLayers.Habitat), QueryTriggerInteraction.Ignore);
            _items.Place(_config.Yeast, found ? hit.point : Ground(-47f, 26f), found ? hit.normal : Vector3.up);
        }

        // Tall grass grows at the back and along the sides, shorter sedge in the middle ground, nothing in front, so
        // the animals on the ground stay in view from the usual side of the tank. Every blade is solid.
        private void ScatterGrass()
        {
            var tall = new[] { (Width: 2.2f, Height: 44f, Curl: 0.32f, Twist: 0.3f), (Width: 1.8f, Height: 58f, Curl: 0.45f, Twist: 0.5f), (Width: 2.6f, Height: 30f, Curl: 0.2f, Twist: 0.1f) };
            var sedge = new[] { (Width: 1.5f, Height: 17f, Curl: 0.35f, Twist: 0.4f), (Width: 1.3f, Height: 12f, Curl: 0.5f, Twist: 0.2f) };
            var colliders = Owned(new GameObject("Grass blades") { layer = _foliageLayer });
            ScatterTufts(tall, 15, 9, 8, colliders.transform, (x, z) =>
            {
                var back = Mathf.InverseLerp(18f, 50f, z);
                var side = Mathf.InverseLerp(62f, 88f, Mathf.Abs(x)) * Mathf.InverseLerp(-25f, 5f, z);
                return Mathf.Max(back, side);
            });
            ScatterTufts(sedge, 9, 7, 6, colliders.transform, (x, z) => Mathf.InverseLerp(-30f, -8f, z) * Mathf.InverseLerp(45f, 20f, z));
        }

        private void ScatterTufts((float Width, float Height, float Curl, float Twist)[] kinds, int tufts, int bladesAtLeast, int bladesMore,
            Transform colliders, Func<float, float, float> suitability)
        {
            var meshes = new Mesh[kinds.Length];
            var solids = new Mesh[kinds.Length];
            var sets = new ScatterSet[kinds.Length];
            for (var k = 0; k < kinds.Length; k++)
            {
                meshes[k] = Own(MeshKit.Blade(kinds[k].Width, kinds[k].Height, 8, kinds[k].Curl, kinds[k].Twist));
                solids[k] = Own(NatureShapes.TwoSided(meshes[k]));
                sets[k] = NewSet();
            }

            var placed = 0;
            for (var attempt = 0; attempt < tufts * 40 && placed < tufts; attempt++)
            {
                if (!LandPoint(out var centre, 7f)) continue;
                if (_random.NextDouble() > suitability(centre.x, centre.y)) continue;
                placed++;
                _reserved.Add(new Vector3(centre.x, 3f, centre.y));
                var count = bladesAtLeast + _random.Next(bladesMore);
                for (var b = 0; b < count; b++)
                {
                    var a = (float)_random.NextDouble() * Mathf.PI * 2f;
                    var r = (float)Math.Sqrt(_random.NextDouble()) * 5f;
                    var x = centre.x + Mathf.Cos(a) * r;
                    var z = centre.y + Mathf.Sin(a) * r;
                    if (_layout.IsInPool(x, z) || !Inside(x, z, 2f)) continue;
                    var p = new Vector3(x, _layout.GroundHeight(x, z) - 0.5f, z);
                    var rotation = Quaternion.Euler((float)_random.NextDouble() * 16f - 8f, (float)_random.NextDouble() * 360f, (float)_random.NextDouble() * 16f - 8f);
                    var scale = 0.55f + (float)_random.NextDouble() * 0.55f;
                    var dry = _random.NextDouble() < 0.12;
                    var tint = dry ? new Vector4(1.35f, 1.15f, 0.55f, 1f) : new Vector4(0.85f + (float)_random.NextDouble() * 0.3f, 0.9f + (float)_random.NextDouble() * 0.2f, 0.8f, 1f);
                    var k = _random.Next(kinds.Length);
                    var matrix = Matrix4x4.TRS(p, rotation, Vector3.one * scale);
                    sets[k].Matrices.Add(matrix);
                    sets[k].Colours.Add(tint);
                    sets[k].Parameters.Add(new Vector4((float)_random.NextDouble(), 0f, 0f, 0f));
                    var blade = new GameObject("Blade") { layer = _foliageLayer };
                    blade.transform.SetParent(colliders, false);
                    blade.transform.SetPositionAndRotation(p, rotation);
                    blade.transform.localScale = Vector3.one * scale;
                    blade.AddComponent<MeshCollider>().sharedMesh = solids[k];
                }
            }

            for (var k = 0; k < kinds.Length; k++) _scatter.Add(meshes[k], _materials.Surface(SurfaceKind.Grass), sets[k].Matrices, sets[k].Colours, sets[k].Parameters, ShadowCastingMode.On);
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
                    var ground = _layout.GroundHeight(x, z);
                    var scale = 0.7f + (float)_random.NextDouble() * 0.8f;
                    set.Matrices.Add(Matrix4x4.TRS(new Vector3(x, ground - 0.2f, z), Quaternion.Euler(0f, (float)_random.NextDouble() * 360f, 0f), Vector3.one * scale));
                    set.Colours.Add(new Vector4(0.8f + (float)_random.NextDouble() * 0.4f, 0.9f + (float)_random.NextDouble() * 0.2f, 0.7f + (float)_random.NextDouble() * 0.3f, 1f));
                    set.Parameters.Add(new Vector4((float)_random.NextDouble(), 0f, 0f, 0f));
                    // A moss cushion carries small animals on its top.
                    _relief.Add(new Vector3(x, ground + 0.3f * scale, z), 1.5f * scale, 1.2f * scale);
                }
            }

            _scatter.Add(tuft, _materials.Surface(SurfaceKind.Moss), set.Matrices, set.Colours, set.Parameters, ShadowCastingMode.Off);
        }

        // Soil grains and sand lie in the relief map; pebbles are loose stones with colliders.
        private void ScatterGround()
        {
            var grain = Own(NatureShapes.Grain(3, 0));
            var nearGrain = Own(NatureShapes.Grain(3, 2));
            var grains = NewSet();
            var sand = NewSet();
            var turns = new Random(_config.Seed + 1);
            var bounds = _layout.Interior;
            for (var i = 0; i < 16000; i++)
            {
                var x = Mathf.Lerp(bounds.min.x + 1f, bounds.max.x - 1f, (float)_random.NextDouble());
                var z = Mathf.Lerp(bounds.min.z + 1f, bounds.max.z - 1f, (float)_random.NextDouble());
                var submerged = _layout.IsInPool(x, z);
                var size = submerged ? 0.15f + (float)_random.NextDouble() * 0.3f : 0.15f + (float)Math.Pow(_random.NextDouble(), 2.5) * 0.9f;
                var p = new Vector3(x, _layout.GroundHeight(x, z) - size * 0.35f, z);
                var set = submerged ? sand : grains;
                set.Matrices.Add(Matrix4x4.TRS(p, AnyWayUp(turns), new Vector3(size, size * 0.8f, size)));
                var shade = 0.75f + (float)_random.NextDouble() * 0.5f;
                set.Colours.Add(new Vector4(shade, shade * (0.95f + (float)_random.NextDouble() * 0.1f), shade * 0.95f, 1f));
                set.Parameters.Add(new Vector4((float)_random.NextDouble(), 0f, 0f, 0f));
                _relief.Add(p, size, size * 0.85f);
            }

            ScatterPebbles(bounds);

            _scatter.Add(grain, _materials.Surface(SurfaceKind.Grain), grains.Matrices, grains.Colours, grains.Parameters, ShadowCastingMode.Off, null, nearGrain);
            _scatter.Add(grain, _materials.Surface(SurfaceKind.Sand), sand.Matrices, sand.Colours, sand.Parameters, ShadowCastingMode.Off, null, nearGrain);
        }

        private void ScatterPebbles(Bounds bounds)
        {
            var parent = Owned(new GameObject("Pebbles") { layer = _layer }).transform;
            const int kinds = 4;
            for (var kind = 0; kind < kinds; kind++)
            {
                var pebble = Own(NatureShapes.Pebble(11 + kind * 7, 2));
                var solid = new[] { Own(NatureShapes.Pebble(11 + kind * 7, 1)) };
                var set = NewSet();
                for (var i = 0; i < 190 / kinds; i++)
                {
                    var x = Mathf.Lerp(bounds.min.x + 5f, bounds.max.x - 5f, (float)_random.NextDouble());
                    var z = Mathf.Lerp(bounds.min.z + 5f, bounds.max.z - 5f, (float)_random.NextDouble());
                    if (Near(x, z, 0f) && !_layout.IsInPool(x, z)) continue;
                    var size = 1.1f + (float)Math.Pow(_random.NextDouble(), 1.8) * 3.4f;
                    var tilt = Quaternion.Euler((float)_random.NextDouble() * 30f - 15f, (float)_random.NextDouble() * 360f, (float)_random.NextDouble() * 30f - 15f);
                    set.Matrices.Add(Matrix4x4.TRS(new Vector3(x, _layout.GroundHeight(x, z) + size * 0.75f, z), tilt, Vector3.one * size));
                    // Mostly greys and browns, a few pale quartz ones and a few rust-red.
                    var pick = (float)_random.NextDouble();
                    var shade = 0.7f + (float)_random.NextDouble() * 0.45f;
                    set.Colours.Add(pick < 0.12f ? new Vector4(1.55f, 1.5f, 1.4f, 1f) : pick < 0.25f ? new Vector4(1.15f * shade, 0.82f * shade, 0.66f * shade, 1f)
                        : new Vector4(shade, shade * 0.97f, shade * 0.93f, 1f));
                    // The grain of a stone is as fine in a small pebble as in a large one: the second number is its size.
                    set.Parameters.Add(new Vector4((float)_random.NextDouble(), size, 0f, 0f));
                }

                var slots = _scatter.Add(pebble, _materials.Surface(SurfaceKind.Pebble), set.Matrices, set.Colours, set.Parameters, ShadowCastingMode.On, Roaming());
                for (var i = 0; i < slots.Length; i++)
                {
                    var size = set.Matrices[i].lossyScale.x;
                    Strew("Pebble", parent, pebble, solid, set.Matrices[i], size, 2.6f, 2.1f * size * size * size, slots[i]);
                }
            }
        }

        // Every orientation is as likely as every other (Shoemake 1992).
        private static Quaternion AnyWayUp(Random random)
        {
            var share = (float)random.NextDouble();
            var first = 2f * Mathf.PI * (float)random.NextDouble();
            var second = 2f * Mathf.PI * (float)random.NextDouble();
            var (a, b) = (Mathf.Sqrt(1f - share), Mathf.Sqrt(share));
            return new Quaternion(a * Mathf.Sin(first), a * Mathf.Cos(first), b * Mathf.Sin(second), b * Mathf.Cos(second));
        }

        private void ScatterLitter()
        {
            var parent = Owned(new GameObject("Leaf litter") { layer = _layer }).transform;
            const int along = 12;
            const int across = 6;
            // Three kinds of small leaf in different stages of drying: broad, pointed and narrow.
            var kinds = new[]
            {
                (Length: 13f, Width: 8.5f, Widest: 0.48f, Roll: 0.9f, Cup: 0.55f), (Length: 15f, Width: 7.5f, Widest: 0.36f, Roll: -0.7f, Cup: 0.8f),
                (Length: 16f, Width: 4.2f, Widest: 0.45f, Roll: 1.5f, Cup: 0.5f), (Length: 11f, Width: 8f, Widest: 0.5f, Roll: 0.4f, Cup: -0.45f),
            };
            for (var kind = 0; kind < kinds.Length; kind++)
            {
                var k = kinds[kind];
                var leaf = Own(NatureShapes.DeadLeaf(k.Length, k.Width, k.Widest, k.Roll, k.Cup, 5 + kind * 3, along, across));
                var pieces = NatureShapes.LeafPieces(leaf, along, across, 3);
                foreach (var piece in pieces) Own(piece);
                var set = NewSet();
                for (var i = 0; i < 17; i++)
                {
                    if (!LandPoint(out var p, 7f)) continue;
                    var scale = 0.65f + (float)_random.NextDouble() * 0.55f;
                    var rotation = Quaternion.Euler((float)_random.NextDouble() * 24f - 12f, (float)_random.NextDouble() * 360f, (float)_random.NextDouble() * 24f - 12f + (_random.NextDouble() < 0.4 ? 180f : 0f));
                    set.Matrices.Add(Matrix4x4.TRS(new Vector3(p.x, _layout.GroundHeight(p.x, p.y) + 1.6f, p.y), rotation, Vector3.one * scale));
                    set.Colours.Add(LitterTint());
                    set.Parameters.Add(new Vector4((float)_random.NextDouble(), 0f, 0f, 0f));
                }

                var slots = _scatter.Add(leaf, _materials.Surface(SurfaceKind.Litter), set.Matrices, set.Colours, set.Parameters, ShadowCastingMode.On, Roaming());
                for (var i = 0; i < slots.Length; i++)
                {
                    var scale = set.Matrices[i].lossyScale.x;
                    Strew("Dead leaf", parent, leaf, pieces, set.Matrices[i], k.Length * 0.5f * scale, 0.5f, k.Length * k.Width * 0.2f * scale * scale, slots[i]);
                }
            }
        }

        // Dead leaves go from yellow through brown to grey.
        private Vector4 LitterTint()
        {
            var pick = (float)_random.NextDouble();
            var shade = 0.85f + (float)_random.NextDouble() * 0.35f;
            if (pick < 0.22f) return new Vector4(1.75f, 1.45f, 0.8f, 1f) * shade + new Vector4(0f, 0f, 0f, 1f - shade);
            if (pick < 0.45f) return new Vector4(1.35f * shade, 0.82f * shade, 0.62f * shade, 1f);
            if (pick < 0.62f) return new Vector4(0.82f * shade, 0.86f * shade, 0.92f * shade, 1f);
            return new Vector4(shade, 0.92f * shade, 0.85f * shade, 1f);
        }

        // Short pieces of dead wood lying on the ground.
        private void ScatterTwigs()
        {
            var twigs = Owned(new GameObject("Twigs") { layer = _layer });
            for (var i = 0; i < 12; i++)
            {
                if (!LandPoint(out var p, 5f)) continue;
                var length = 12f + (float)_random.NextDouble() * 22f;
                var radius = 0.6f + (float)_random.NextDouble() * 0.8f;
                var bend = ((float)_random.NextDouble() - 0.5f) * length * 0.18f;
                // A twig is never quite straight: it bends as a whole and kinks a little where its leaves stood.
                var kinks = new Random(_config.Seed + 311 * (i + 1));
                var path = new List<Vector3>();
                var radii = new List<float>();
                for (var k = 0; k <= 8; k++)
                {
                    var t = k / 8f;
                    var kink = ((float)kinks.NextDouble() - 0.5f) * length * 0.035f;
                    path.Add(new Vector3((t - 0.5f) * length, 0f, Mathf.Sin(t * Mathf.PI) * bend + kink));
                    radii.Add(radius * Mathf.Lerp(1f, 0.62f, t) * (1f + 0.06f * Mathf.Sin(t * 19f)));
                }

                var mesh = Own(NatureShapes.Log(path, radii, 12, true, i));
                var go = new GameObject("Twig") { layer = _layer };
                go.transform.SetParent(twigs.transform, false);
                go.transform.SetPositionAndRotation(new Vector3(p.x, _layout.GroundHeight(p.x, p.y) + radius + 1.5f, p.y), Quaternion.Euler(0f, (float)_random.NextDouble() * 360f, 0f));
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = _materials.Surface(SurfaceKind.Bark);
                foreach (var piece in NatureShapes.StickPieces(path, radii, 8, 2))
                {
                    var collider = go.AddComponent<MeshCollider>();
                    collider.sharedMesh = Own(piece);
                    collider.convex = true;
                }

                var loose = _bodies.Create(go, 0.6f, length * radius * radius * 2.4f);
                _props.Register(loose.Shape, new BodyProp("Twig", length * 0.5f, mesh, loose));
            }
        }

        // The solid body of one scattered instance, which carries the instance with it wherever it goes.
        private void Strew(string label, Transform parent, Mesh mesh, Mesh[] pieces, Matrix4x4 matrix, float radius, float density, float volume, ScatterSlot slot)
        {
            var go = new GameObject(label) { layer = _layer };
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(matrix.GetColumn(3), matrix.rotation);
            go.transform.localScale = matrix.lossyScale;
            foreach (var piece in pieces)
            {
                var collider = go.AddComponent<MeshCollider>();
                collider.sharedMesh = piece;
                collider.convex = true;
            }

            var place = go.transform;
            var loose = _bodies.Create(go, density, volume, () => slot.Batch.SetMatrix(slot.Index, place.localToWorldMatrix));
            _props.Register(loose.Shape, new BodyProp(label, radius, mesh, loose));
        }

        // Loose things may be carried anywhere in the tank, so their batches are never culled by position.
        private Bounds Roaming()
        {
            var bounds = _layout.Interior;
            bounds.Expand(20f);
            return bounds;
        }

        private static void Collide(GameObject go, Mesh mesh) => go.AddComponent<MeshCollider>().sharedMesh = mesh;

        // A living leaf holds up an animal on either side, and gives way to everything else.
        private void CollideLeaf(GameObject go, Mesh mesh)
        {
            var solid = new GameObject(go.name + " solid") { layer = _foliageLayer };
            solid.transform.SetParent(go.transform, false);
            solid.AddComponent<MeshCollider>().sharedMesh = Own(NatureShapes.TwoSided(mesh));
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
