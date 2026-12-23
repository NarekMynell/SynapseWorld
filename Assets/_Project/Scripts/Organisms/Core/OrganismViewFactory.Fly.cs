using SynapseWorld.Organisms.Configs;
using SynapseWorld.Organisms.Fly;
using SynapseWorld.Organisms.Views;
using UnityEngine;

namespace SynapseWorld.Organisms.Core
{
    // Drosophila melanogaster, adult. The body of each sex is one skin made beforehand (tools/bodies/drosophila.py), with
    // its colours, bristles and hairs in it: a full one for the lens and a light one for a fly that is small in the picture.
    internal sealed partial class OrganismViewFactory
    {
        // The height of the fly in the picture, as a share of it, below which the light skin is drawn.
        private const float NearShare = 0.16f;
        private static readonly Vector3 WingHinge = new Vector3(0.405f, 0.165f, -0.075f);

        public IOrganismView CreateFly(IFlyPose pose) => Fly("D. melanogaster", pose, _config.FlyFemale);

        public IOrganismView CreateMaleFly(IFlyPose pose) => Fly("D. melanogaster male", pose, _config.FlyMale);

        private IOrganismView Fly(string name, IFlyPose pose, BodyMeshes meshes)
        {
            var go = Root(name);
            var body = go.transform;
            var skin = Part(body, "Skin", meshes.Skin("Body"), _materials.FlyCuticle, Vector3.zero, Quaternion.identity).GetComponent<Renderer>();
            var eyes = Part(body, "Eyes", meshes.Skin("Eyes"), _materials.FlyEye, Vector3.zero, Quaternion.identity).GetComponent<Renderer>();
            var farSkin = Part(body, "Skin, far", meshes.Skin("BodyFar"), _materials.FlyCuticle, Vector3.zero, Quaternion.identity).GetComponent<Renderer>();
            var farEyes = Part(body, "Eyes, far", meshes.Skin("EyesFar"), _materials.FlyEye, Vector3.zero, Quaternion.identity).GetComponent<Renderer>();
            var leftWing = Part(body, "Wing L", meshes.Skin("WingL"), _materials.Wing, Vector3.Scale(WingHinge, new Vector3(-1f, 1f, 1f)), Quaternion.identity, false);
            var rightWing = Part(body, "Wing R", meshes.Skin("WingR"), _materials.Wing, WingHinge, Quaternion.identity, false);

            var levels = go.AddComponent<LODGroup>();
            levels.SetLODs(new[] { new LOD(NearShare, new[] { skin, eyes }), new LOD(0f, new[] { farSkin, farEyes }) });
            levels.localReferencePoint = new Vector3(0f, -0.2f, -0.4f);
            levels.size = 3f;

            var hitbox = go.AddComponent<CapsuleCollider>();
            hitbox.radius = 0.6f;
            hitbox.height = 3f;
            hitbox.direction = 2;
            hitbox.center = new Vector3(0f, -0.05f, -0.4f);
            hitbox.isTrigger = true;
            var view = go.AddComponent<FlyView>();
            view.Bind(pose, new FlyPosture(meshes, new FlyAnatomy(1f)), new[] { skin, eyes, farSkin, farEyes },
                new[] { farSkin.GetComponent<MeshFilter>(), leftWing.GetComponent<MeshFilter>(), rightWing.GetComponent<MeshFilter>() }, leftWing, rightWing, hitbox);
            return view;
        }
    }
}
