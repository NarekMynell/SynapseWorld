using System;
using System.Collections.Generic;
using SynapseWorld.Core.Extensions;
using SynapseWorld.Core.Meshes;
using SynapseWorld.Habitat;
using SynapseWorld.Interaction.Configs;
using SynapseWorld.Organisms;
using UnityEngine;
using VContainer.Unity;

namespace SynapseWorld.Interaction
{
    // Thin, unlit marks drawn over the scene: the selected and hovered animals, where a new animal would land, the
    // heat probe and the light beam while they are held.
    internal sealed class InteractionOverlay : ILateTickable, IDisposable
    {
        private static readonly int ColourId = Shader.PropertyToID("_Color");
        private static readonly int RimId = Shader.PropertyToID("_Rim");
        private static readonly Color Selected = new Color(0.95f, 0.64f, 0.24f, 0.85f);
        private static readonly Color Hovered = new Color(0.92f, 0.94f, 0.96f, 0.45f);
        private static readonly Color Valid = new Color(0.45f, 0.95f, 0.62f, 0.55f);
        private static readonly Color Invalid = new Color(1f, 0.3f, 0.3f, 0.5f);

        private readonly ISelection _selection;
        private readonly IPlacement _placement;
        private readonly IStimulusReadout _stimuli;
        private readonly IPropGrab _grab;
        private readonly ICameraRig _rig;
        private readonly Material _material;
        private readonly Mesh _ring;
        private readonly Mesh _sphere;
        private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        private readonly List<UnityEngine.Object> _owned = new List<UnityEngine.Object>();

        public InteractionOverlay(InteractionConfig config, ISelection selection, IPlacement placement, IStimulusReadout stimuli, IPropGrab grab, ICameraRig rig)
        {
            _grab = grab;
            _rig = rig;
            _selection = selection;
            _placement = placement;
            _stimuli = stimuli;
            _material = Own(new Material(config.OverlayShader) { name = "Overlay" });
            _material.SetFloat("_ZTest", (float)UnityEngine.Rendering.CompareFunction.Always);
            _ring = Own(Ring(1f, 0.96f, 96));
            _sphere = Own(MeshKit.Ellipsoid(Vector3.one, 24, 16));
        }

        public void LateTick()
        {
            // The pinned animal fills the view; a ring round it would only get in the way.
            var pinned = _rig.Followed;
            if (_selection.Selected != null && _selection.Selected != pinned) DrawRing(_selection.Selected, Selected);
            if (_selection.Hovered != null && _selection.Hovered != _selection.Selected && _selection.Hovered != pinned) DrawRing(_selection.Hovered, Hovered);
            var loose = _grab.Held ?? _grab.Hovered;
            if (loose != null)
            {
                var size = Mathf.Max(1f, loose.Radius * 1.25f);
                Draw(_ring, Matrix4x4.TRS(loose.Position, Quaternion.identity, Vector3.one * size), _grab.Held != null ? Selected : Hovered, 0f);
            }

            if (_placement.Armed != null && _placement.HasPreview)
            {
                var size = Mathf.Max(1f, _placement.Armed.BodyLength * 1.6f);
                Draw(_ring, Matrix4x4.TRS(_placement.PreviewPoint + Vector3.up * 0.05f, Quaternion.identity, Vector3.one * size), _placement.PreviewValid ? Valid : Invalid, 0f);
                Draw(_sphere, Matrix4x4.TRS(_placement.PreviewPoint + Vector3.up * size * 0.3f, Quaternion.identity, Vector3.one * size * 0.25f), _placement.PreviewValid ? Valid : Invalid, 0.6f);
            }

            if (_stimuli.HeatProbeActive)
            {
                var hot = Color.Lerp(new Color(0.3f, 0.6f, 1f, 0.7f), new Color(1f, 0.35f, 0.1f, 0.75f), Mathf.InverseLerp(5f, 45f, _stimuli.HeatProbeTemperature));
                Draw(_sphere, Matrix4x4.TRS(_stimuli.HeatProbePosition, Quaternion.identity, Vector3.one * 1.2f), hot, 0.4f);
                Draw(_sphere, Matrix4x4.TRS(_stimuli.HeatProbePosition, Quaternion.identity, Vector3.one * 4.5f), hot * new Color(1f, 1f, 1f, 0.25f), 1f);
            }
        }

        public void Dispose()
        {
            foreach (var owned in _owned) owned.SafeDestroy();
            _owned.Clear();
        }

        // A ring round the animal, lying in the plane it stands or swims in.
        private void DrawRing(IOrganism organism, Color colour)
        {
            var size = Mathf.Max(0.12f, organism.Species.BodyLength * 0.85f);
            Draw(_ring, Matrix4x4.TRS(organism.Position, organism.Rotation, Vector3.one * size), colour, 0f);
        }

        private void Draw(Mesh mesh, Matrix4x4 matrix, Color colour, float rim)
        {
            _block.SetColor(ColourId, colour);
            _block.SetFloat(RimId, rim);
            var parameters = new RenderParams(_material) { matProps = _block, worldBounds = new Bounds(matrix.GetColumn(3), Vector3.one * 1000f) };
            Graphics.RenderMesh(parameters, mesh, 0, matrix);
        }

        private T Own<T>(T asset) where T : UnityEngine.Object
        {
            _owned.Add(asset);
            return asset;
        }

        private static Mesh Ring(float outer, float inner, int segments)
        {
            var vertices = new Vector3[(segments + 1) * 2];
            var triangles = new int[segments * 6];
            for (var s = 0; s <= segments; s++)
            {
                var a = (float)s / segments * Mathf.PI * 2f;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                vertices[s * 2] = d * inner;
                vertices[s * 2 + 1] = d * outer;
                if (s == segments) break;
                var i = s * 6;
                triangles[i] = s * 2;
                triangles[i + 1] = s * 2 + 1;
                triangles[i + 2] = s * 2 + 2;
                triangles[i + 3] = s * 2 + 1;
                triangles[i + 4] = s * 2 + 3;
                triangles[i + 5] = s * 2 + 2;
            }

            var mesh = new Mesh { name = "Ring", vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals();
            return mesh;
        }
    }
}
