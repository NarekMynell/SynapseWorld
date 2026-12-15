using SynapseWorld.Core.Meshes;
using SynapseWorld.Habitat.Building;
using SynapseWorld.Habitat.Configs;
using SynapseWorld.Habitat.Views;
using UnityEngine;

namespace SynapseWorld.Habitat.Items
{
    // Builds the visible and touchable form of a substance: drops and pastes as domes, crystals as faceted cubes,
    // fruit as slices with skin, bacterial lawns as a thin film on the substrate.
    internal sealed class HabitatItemFactory : IHabitatItemFactory
    {
        private readonly IHabitatMaterials _materials;
        private readonly Transform _root;
        private readonly int _layer;
        private readonly IRigidPropFactory _rigid;

        public HabitatItemFactory(IHabitatMaterials materials, Transform root, IRigidPropFactory rigid)
        {
            _rigid = rigid;
            _materials = materials;
            _root = root;
            _layer = LayerMask.NameToLayer(HabitatLayers.Habitat);
        }

        public IOwnedHabitatItem Create(int id, SubstanceDefinition substance, Vector3 position, Vector3 normal)
        {
            var item = new HabitatItem(id, substance, position, normal, CreateView(substance, position, normal));
            item.View.Bind(item);
            // Pieces of fruit and crystals have weight; a drop, a paste or a film of bacteria lies where it was put.
            if (substance.Shape == SubstanceShape.Slice || substance.Shape == SubstanceShape.Crystal) item.View.MakeRigid(_rigid);
            return item;
        }

        private IHabitatItemView CreateView(SubstanceDefinition substance, Vector3 position, Vector3 normal)
        {
            var go = new GameObject(substance.DisplayName) { layer = _layer };
            go.transform.SetParent(_root, false);
            go.transform.SetPositionAndRotation(position, Quaternion.FromToRotation(Vector3.up, normal) * Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            var view = go.AddComponent<HabitatItemView>();
            var r = substance.Radius;

            switch (substance.Shape)
            {
                case SubstanceShape.Slice:
                    var flesh = MeshKit.Tube(new[] { Vector3.zero, new Vector3(0f, r * 0.35f, 0f) }, new[] { r, r }, 40);
                    var skin = MeshKit.Tube(new[] { new Vector3(0f, -0.05f, 0f), new Vector3(0f, r * 0.35f - 0.1f, 0f) }, new[] { r * 1.06f, r * 1.06f }, 40, false);
                    AddPart(go, view, flesh, _materials.ForSubstance(substance, false));
                    AddPart(go, view, skin, _materials.ForSubstance(substance, true));
                    // The slice's own shape, so it lies flat when dropped instead of rolling like a ball.
                    var cylinder = go.AddComponent<MeshCollider>();
                    cylinder.sharedMesh = flesh;
                    cylinder.convex = true;
                    break;
                case SubstanceShape.Crystal:
                    var crystal = MeshKit.Rock(r, Random.Range(0, 999), 0.08f, 0, new Vector3(1f, 0.8f, 1f));
                    AddPart(go, view, crystal, _materials.ForSubstance(substance, false));
                    var facets = go.AddComponent<MeshCollider>();
                    facets.sharedMesh = crystal;
                    facets.convex = true;
                    break;
                case SubstanceShape.Lawn:
                    AddPart(go, view, MeshKit.Disc(r, 48, 0.25f), _materials.ForSubstance(substance, false));
                    var film = go.AddComponent<BoxCollider>();
                    film.size = new Vector3(r * 1.8f, 0.3f, r * 1.8f);
                    film.center = new Vector3(0f, 0.15f, 0f);
                    break;
                default:
                    var height = substance.Shape == SubstanceShape.Paste ? 0.55f : 0.4f;
                    var dome = MeshKit.Ellipsoid(new Vector3(r, r * height, r), 32, 16);
                    AddPart(go, view, dome, _materials.ForSubstance(substance, false));
                    var sphere = go.AddComponent<SphereCollider>();
                    sphere.radius = r * 0.8f;
                    break;
            }

            return view;
        }

        private static void AddPart(GameObject owner, HabitatItemView view, Mesh mesh, Material material)
        {
            var part = new GameObject(mesh.name) { layer = owner.layer };
            part.transform.SetParent(owner.transform, false);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            part.AddComponent<MeshRenderer>().sharedMaterial = material;
            view.Own(mesh);
        }
    }
}
