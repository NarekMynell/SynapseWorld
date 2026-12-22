using System.Collections.Generic;
using SynapseWorld.Core.Meshes;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace SynapseWorld.Interaction
{
    // Draws the line after all post-processing, so neither the lens blur nor the bloom touches it. It is added to the
    // frame only while something is picked out.
    internal sealed class OutlinePass : ScriptableRenderPass
    {
        private const int SelectedPass = 0;
        private const int HoveredPass = 1;
        private const int LinePass = 2;
        private static readonly int TailId = Shader.PropertyToID("_Tail");
        private static readonly int InPartsId = Shader.PropertyToID("_InParts");
        private static readonly int PartsId = Shader.PropertyToID("_Parts");

        private readonly Material _material;
        private readonly MaterialPropertyBlock _bend = new MaterialPropertyBlock();

        public OutlinePass(Material material)
        {
            _material = material;
            renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing;
            requiresIntermediateTexture = true;
        }

        public List<DrawnShape> Selected { get; } = new List<DrawnShape>();

        public List<DrawnShape> Hovered { get; } = new List<DrawnShape>();

        private sealed class MaskData
        {
            public List<DrawnShape> Selected;
            public List<DrawnShape> Hovered;
            public Material Material;
            public MaterialPropertyBlock Bend;
        }

        private sealed class LineData
        {
            public TextureHandle Mask;
            public Material Material;
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            var resources = frameData.Get<UniversalResourceData>();
            if (resources.isActiveTargetBackBuffer) return;
            var description = renderGraph.GetTextureDesc(resources.activeColorTexture);
            description.name = "_SelectionMask";
            description.format = GraphicsFormat.R8G8_UNorm;
            description.depthBufferBits = DepthBits.None;
            description.msaaSamples = MSAASamples.None;
            description.bindTextureMS = false;
            description.useMipMap = false;
            description.clearBuffer = true;
            description.clearColor = Color.clear;
            var mask = renderGraph.CreateTexture(description);

            using (var builder = renderGraph.AddRasterRenderPass<MaskData>("Selection mask", out var data))
            {
                data.Selected = Selected;
                data.Hovered = Hovered;
                data.Material = _material;
                data.Bend = _bend;
                builder.SetRenderAttachment(mask, 0);
                builder.AllowPassCulling(false);
                builder.SetRenderFunc(static (MaskData d, RasterGraphContext context) =>
                {
                    foreach (var shape in d.Selected) Draw(context.cmd, shape, d, SelectedPass);
                    foreach (var shape in d.Hovered) Draw(context.cmd, shape, d, HoveredPass);
                });
            }

            using (var builder = renderGraph.AddRasterRenderPass<LineData>("Selection outline", out var data))
            {
                data.Mask = mask;
                data.Material = _material;
                builder.UseTexture(mask);
                builder.SetRenderAttachment(resources.activeColorTexture, 0);
                builder.SetRenderFunc(static (LineData d, RasterGraphContext context) =>
                    Blitter.BlitTexture(context.cmd, d.Mask, new Vector4(1f, 1f, 0f, 0f), d.Material, LinePass));
            }
        }

        private static void Draw(RasterCommandBuffer commands, in DrawnShape shape, MaskData data, int pass)
        {
            data.Bend.SetVector(TailId, shape.Tail);
            data.Bend.SetFloat(InPartsId, shape.Parts != null ? 1f : 0f);
            if (shape.Parts != null) data.Bend.SetVectorArray(PartsId, shape.Parts);
            commands.DrawMesh(shape.Mesh, shape.Matrix, data.Material, 0, pass, data.Bend);
        }
    }
}
