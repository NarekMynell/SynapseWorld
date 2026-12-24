using System;
using System.Collections.Generic;
using SynapseWorld.Core.Extensions;
using SynapseWorld.Habitat.Configs;
using UnityEngine;

namespace SynapseWorld.Habitat.Building
{
    // Creates and owns every runtime material of the habitat. Palettes follow field photographs of forest soil,
    // temperate mosses and grasses, coastal sand and Ulva.
    internal sealed class HabitatMaterials : IHabitatMaterials, IDisposable
    {
        private static readonly int PatternId = Shader.PropertyToID("_Pattern");
        private static readonly int BaseId = Shader.PropertyToID("_BaseColor");
        private static readonly int SecondId = Shader.PropertyToID("_SecondColor");
        private static readonly int ThirdId = Shader.PropertyToID("_ThirdColor");
        private static readonly int NoiseId = Shader.PropertyToID("_NoiseScale");
        private static readonly int GrainId = Shader.PropertyToID("_GrainScale");
        private static readonly int ContrastId = Shader.PropertyToID("_Contrast");
        private static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");
        private static readonly int BumpId = Shader.PropertyToID("_BumpStrength");
        private static readonly int MoistureId = Shader.PropertyToID("_MoistureResponse");
        private static readonly int TranslucencyId = Shader.PropertyToID("_Translucency");
        private static readonly int WindId = Shader.PropertyToID("_WindAmplitude");
        private static readonly int DecayId = Shader.PropertyToID("_Decay");
        private static readonly int CullId = Shader.PropertyToID("_Cull");
        private static readonly int ShoreId = Shader.PropertyToID("_Shore");
        private static readonly int OpacityId = Shader.PropertyToID("_Opacity");
        private static readonly int ShoreBaseId = Shader.PropertyToID("_ShoreBase");
        private static readonly int ShoreSecondId = Shader.PropertyToID("_ShoreSecond");

        private readonly HabitatConfig _config;
        private readonly Dictionary<SurfaceKind, Material> _surfaces = new Dictionary<SurfaceKind, Material>();
        private readonly Dictionary<(SubstanceDefinition, bool), Material> _substances = new Dictionary<(SubstanceDefinition, bool), Material>();
        private readonly List<Material> _owned = new List<Material>();

        public HabitatMaterials(HabitatConfig config)
        {
            _config = config;
            Water = Own(new Material(config.WaterShader) { name = "Seawater" });
            Glass = Own(new Material(config.GlassShader) { name = "Glass" });
            Frame = Nature("Frame", 0, Hex(0x1A1C1F), Hex(0x111214), Hex(0x2A2D31), 0.8f, 6f, 1f, 0.55f, 0.15f, 0f, 0f, 0f, 2);
        }

        public Material Water { get; }

        public Material Glass { get; }

        public Material Frame { get; }

        public Material Surface(SurfaceKind kind)
        {
            if (_surfaces.TryGetValue(kind, out var material)) return material;
            material = kind switch
            {
                SurfaceKind.Soil => Shore(Nature("Soil", 0, Hex(0x4F3A2A), Hex(0x302218), Hex(0x7A6550), 0.22f, 1.6f, 1.4f, 0.12f, 0.75f, 1f, 0f, 0f, 2)),
                SurfaceKind.SoilProfile => Nature("Soil profile", 0, Hex(0x3B2A1E), Hex(0x1E1510), Hex(0x6E5A45), 0.18f, 1.8f, 2.0f, 0.08f, 1.0f, 0.6f, 0f, 0f, 0),
                SurfaceKind.Sand => Nature("Sand", 0, Hex(0xB9A483), Hex(0x9A8565), Hex(0xD8CCB2), 0.4f, 3.0f, 1.0f, 0.2f, 0.5f, 0.4f, 0f, 0f, 2),
                SurfaceKind.Rock => Nature("Rock", 5, Hex(0x7E7A72), Hex(0x5C5852), Hex(0xBDB8AC), 0.09f, 2.6f, 1.5f, 0.2f, 0.8f, 0.6f, 0f, 0.8f, 2),
                SurfaceKind.Pebble => Nature("Pebble", 5, Hex(0x8F867B), Hex(0x625A52), Hex(0xC6BDAE), 0.42f, 3.2f, 1.4f, 0.26f, 0.6f, 0.6f, 0f, 0.8f, 2),
                SurfaceKind.Grain => Nature("Grain", 0, Hex(0x5C4634), Hex(0x3A2B1F), Hex(0x8A7358), 1.2f, 4f, 1.3f, 0.15f, 0.35f, 1f, 0f, 0f, 2),
                SurfaceKind.Litter => Leaf("Leaf litter", Hex(0x5C412A), Hex(0x3E2C1C), Hex(0x7A6147), 0.25f, 0.35f, 0f, 0.85f),
                SurfaceKind.Moss => Leaf("Moss", Hex(0x21431A), Hex(0x4F7A2B), Hex(0x6F9440), 0.15f, 0.7f, 0.35f, 0f, 0f),
                SurfaceKind.Grass => Leaf("Grass", Hex(0x2F6424), Hex(0x6F9E38), Hex(0x9CC062), 0.3f, 0.8f, 1.2f, 0f, 0f),
                SurfaceKind.Fern => Leaf("Fern", Hex(0x255A22), Hex(0x4E8C2E), Hex(0x7DB24F), 0.4f, 0.9f, 1.6f, 0f),
                SurfaceKind.Clover => Leaf("Clover", Hex(0x2C5E24), Hex(0x3F7A2E), Hex(0xA9C98A), 0.45f, 0.7f, 0.8f, 0f),
                SurfaceKind.Petal => Leaf("Petal", Hex(0xF3F1EA), Hex(0xFFFFFF), Hex(0xE9C7D6), 0.3f, 1.1f, 0.6f, 0f),
                SurfaceKind.FlowerDisc => Nature("Flower disc", 0, Hex(0xE8B21C), Hex(0xC98A0E), Hex(0xF6D65A), 3f, 14f, 1.4f, 0.25f, 1.2f, 0f, 0.3f, 0.6f, 2),
                SurfaceKind.Stem => Stalk("Stem", Hex(0x3B6B2A), Hex(0x5A8A3A), Hex(0x6E9A4A)),
                SurfaceKind.Bark => Nature("Bark", 2, Hex(0x6A5847), Hex(0x4A3B2E), Hex(0x271E17), 0.5f, 1.15f, 1f, 0.1f, 1f, 0.7f, 0f, 1f, 2),
                SurfaceKind.Algae => Leaf("Sea lettuce", Hex(0x2F6B2A), Hex(0x4C8F3C), Hex(0x6AA857), 0.5f, 1.2f, 0f, 0f, 0.15f),
                SurfaceKind.MushroomCap => Nature("Mushroom cap", 6, Hex(0x9B6B3F), Hex(0x5C3A20), Hex(0xD9C6A2), 1f, 1f, 1f, 0.42f, 0.6f, 0.5f, 0.3f, 0f, 2),
                SurfaceKind.MushroomStem => Nature("Mushroom stem", 2, Hex(0xE0D5C0), Hex(0xCBBDA4), Hex(0x9C8C74), 0.5f, 2.6f, 1f, 0.25f, 0.5f, 0.3f, 0.35f, 0f, 2),
                SurfaceKind.Silicone => Nature("Silicone", 0, Hex(0x1B1D20), Hex(0x141618), Hex(0x26292D), 0.05f, 0.4f, 0.6f, 0.6f, 0.05f, 0f, 0f, 0f, 2),
                SurfaceKind.Bench => Nature("Bench", 0, Hex(0x1E1915), Hex(0x15110E), Hex(0x2A231D), 0.012f, 0.02f, 0.8f, 0.3f, 0.05f, 0f, 0f, 0f, 2),
                _ => throw new ArgumentOutOfRangeException(nameof(kind)),
            };
            _surfaces[kind] = material;
            return material;
        }

        public Material ForSubstance(SubstanceDefinition substance, bool secondary)
        {
            if (_substances.TryGetValue((substance, secondary), out var material)) return material;
            var a = secondary ? substance.SecondaryColor : substance.Color;
            var b = secondary ? substance.Color : substance.SecondaryColor;
            material = substance.Shape switch
            {
                SubstanceShape.Slice => secondary
                    ? Nature(substance.DisplayName + " skin", 5, a, a * 0.74f, Color.Lerp(a, b, 0.5f), 0.5f, 0.8f, 1.6f, 0.6f, 0.25f, 0f, 0f, 0f, 2)
                    // Cut flesh is cream, not white: lit by the lamp it must still show its grain.
                    : Nature(substance.DisplayName, 3, a * 0.7f, a * 0.82f, Hex(0x9A6A3A), 0.6f, 3.2f, substance.Hardness > 0.35f ? 5f : 3f, 0.38f, 0.5f, 0f, 0.15f, 0.6f, 2),
                SubstanceShape.Crystal => Nature(substance.DisplayName, 0, a, Color.Lerp(a, Color.white, 0.6f), Color.white, 2f, 6f, 0.6f, 0.85f, 0.2f, 0f, 0.4f, 0f, 2),
                SubstanceShape.Lawn => Clear(substance.DisplayName, 5, a, 0.55f),
                SubstanceShape.Drop => Clear(substance.DisplayName, 4, a, Mathf.Clamp(a.a, 0.35f, 0.8f)),
                SubstanceShape.Sweet => Clear(substance.DisplayName, 4, a, 0.92f),
                SubstanceShape.Paste => Nature(substance.DisplayName, 4, a, b, a, 1.4f, 2f, 1f, 0.45f, 0.5f, 0f, 0.35f, 0f, 2),
                _ => Nature(substance.DisplayName, 4, a, Color.Lerp(a, Color.white, 0.2f), a, 0.4f, 2f, 0.5f, 0.92f, 0.05f, 0f, 0.6f, 0f, 2),
            };
            _substances[(substance, secondary)] = material;
            return material;
        }

        public void Dispose()
        {
            foreach (var material in _owned) material.SafeDestroy();
            _owned.Clear();
        }

        // The soil's own colours, and the sand it turns into at the pool.
        private static Material Shore(Material soil)
        {
            soil.SetFloat(ShoreId, 1f);
            soil.SetColor(ShoreBaseId, Hex(0xB9A483));
            soil.SetColor(ShoreSecondId, Hex(0x94805F));
            return soil;
        }

        // Stems are closed tubes, so only their outside is drawn; a leaf is a sheet and shows both sides.
        private Material Stalk(string name, Color baseColour, Color tip, Color veins)
        {
            var material = Nature(name, 1, baseColour, tip, veins, 0.4f, 2f, 0f, 0.3f, 0.6f, 0.3f, 0.5f, 0f, 2);
            material.SetFloat(WindId, 0.8f);
            return material;
        }

        private Material Leaf(string name, Color baseColour, Color tip, Color veins, float smoothness, float translucency, float wind, float decay, float pinnate = 1f)
        {
            var material = Nature(name, 1, baseColour, tip, veins, 0.4f, 2f, pinnate, smoothness, 0.6f, 0.3f, translucency, decay, 0);
            material.SetFloat(WindId, wind);
            return material;
        }

        private Material Nature(string name, int pattern, Color a, Color b, Color c, float noise, float grain, float contrast, float smoothness,
            float bump, float moisture, float translucency, float decay, int cull)
        {
            var material = new Material(_config.NatureShader) { name = name, enableInstancing = true };
            material.SetFloat(PatternId, pattern);
            material.SetColor(BaseId, a);
            material.SetColor(SecondId, b);
            material.SetColor(ThirdId, c);
            material.SetFloat(NoiseId, noise);
            material.SetFloat(GrainId, grain);
            material.SetFloat(ContrastId, contrast);
            material.SetFloat(SmoothnessId, smoothness);
            material.SetFloat(BumpId, bump);
            material.SetFloat(MoistureId, moisture);
            material.SetFloat(TranslucencyId, translucency);
            material.SetFloat(DecayId, decay);
            material.SetFloat(CullId, cull);
            return Own(material);
        }

        // Something one can see through.
        private Material Clear(string name, int pattern, Color colour, float opacity)
        {
            var material = new Material(_config.TranslucentShader) { name = name };
            material.SetFloat(PatternId, pattern);
            material.SetColor(BaseId, colour);
            material.SetColor(SecondId, colour);
            material.SetFloat(OpacityId, opacity);
            return Own(material);
        }

        private Material Own(Material material)
        {
            _owned.Add(material);
            return material;
        }

        private static Color Hex(int rgb) => new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);
    }
}
