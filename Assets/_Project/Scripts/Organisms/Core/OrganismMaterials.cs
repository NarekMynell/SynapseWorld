using System;
using System.Collections.Generic;
using SynapseWorld.Core.Extensions;
using SynapseWorld.Organisms.Configs;
using UnityEngine;

namespace SynapseWorld.Organisms.Core
{
    internal sealed class OrganismMaterials : IOrganismMaterials, IDisposable
    {
        private static readonly int PatternId = Shader.PropertyToID("_Pattern");
        private static readonly int BaseId = Shader.PropertyToID("_BaseColor");
        private static readonly int SecondId = Shader.PropertyToID("_SecondColor");
        private static readonly int ThirdId = Shader.PropertyToID("_ThirdColor");
        private static readonly int RimId = Shader.PropertyToID("_RimColor");
        private static readonly int OpacityId = Shader.PropertyToID("_Opacity");
        private static readonly int CullId = Shader.PropertyToID("_Cull");
        private static readonly int BandsId = Shader.PropertyToID("_BandFrequency");
        private static readonly int FacetsId = Shader.PropertyToID("_FacetDensity");
        private static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");

        private static readonly int DetailId = Shader.PropertyToID("_DetailMap");

        private readonly List<Material> _owned = new List<Material>();
        private readonly Texture2D _wingMap;

        public OrganismMaterials(OrganismsConfig config)
        {
            Worm = Translucent(config, "Nematode", 0, new Color(0.66f, 0.63f, 0.54f, 1f), new Color(0.30f, 0.21f, 0.13f, 1f), 0.5f);
            Larva = Translucent(config, "Larva", 1, new Color(0.80f, 0.80f, 0.66f, 1f), new Color(0.72f, 0.54f, 0.24f, 1f), 0.74f);
            Wing = Translucent(config, "Wing", 2, new Color(0.62f, 0.58f, 0.52f, 1f), new Color(0.23f, 0.15f, 0.08f, 1f), 0.1f);
            _wingMap = FlyWing.Map();
            Wing.SetTexture(DetailId, _wingMap);
            // A wing is a single sheet, seen from both sides.
            Wing.SetFloat(CullId, 0f);
            // Wild-type colours: honey-brown body, dark hind edges on the abdominal plates, brick-red eyes, pale legs.
            FlyThorax = Creature(config, "Cuticle", 0, new Color(0.56f, 0.36f, 0.15f), new Color(0.055f, 0.03f, 0.018f), 0f, 0.42f);
            FlyThorax.SetColor(ThirdId, new Color(0.78f, 0.62f, 0.36f));
            FlyLeg = Creature(config, "Leg", 0, new Color(0.62f, 0.43f, 0.20f), new Color(0.10f, 0.06f, 0.03f), 0f, 0.4f);
            FlyLeg.SetColor(ThirdId, new Color(0.80f, 0.64f, 0.38f));
            FlyEye = Creature(config, "Compound eye", 1, new Color(0.50f, 0.045f, 0.025f), new Color(0.05f, 0.006f, 0.006f), 0f, 0.6f);
            FlyEye.SetFloat(FacetsId, 34f);
            Pigment = Creature(config, "Pigment", 2, new Color(0.04f, 0.03f, 0.03f), new Color(0.02f, 0.02f, 0.02f), 0f, 0.3f);
            Lipid = Creature(config, "Lipid droplet", 2, new Color(0.95f, 0.72f, 0.25f), new Color(0.9f, 0.6f, 0.2f), 0f, 0.85f);
        }

        public Material Worm { get; }

        public Material Larva { get; }

        public Material Wing { get; }

        public Material FlyThorax { get; }

        public Material FlyLeg { get; }

        public Material FlyEye { get; }

        public Material Pigment { get; }

        public Material Lipid { get; }

        public void Dispose()
        {
            _wingMap.SafeDestroy();
            foreach (var m in _owned) m.SafeDestroy();
            _owned.Clear();
        }

        private Material Translucent(OrganismsConfig config, string name, int pattern, Color tissue, Color interior, float opacity)
        {
            var m = new Material(config.TranslucentShader) { name = name };
            m.SetFloat(PatternId, pattern);
            m.SetColor(BaseId, tissue);
            m.SetColor(SecondId, interior);
            m.SetColor(RimId, new Color(0.95f, 0.97f, 1f));
            m.SetFloat(OpacityId, opacity);
            _owned.Add(m);
            return m;
        }

        private Material Creature(OrganismsConfig config, string name, int pattern, Color a, Color b, float bands, float smoothness)
        {
            var m = new Material(config.CreatureShader) { name = name, enableInstancing = true };
            m.SetFloat(PatternId, pattern);
            m.SetColor(BaseId, a);
            m.SetColor(SecondId, b);
            m.SetColor(ThirdId, Color.Lerp(a, Color.white, 0.3f));
            m.SetFloat(BandsId, bands);
            m.SetFloat(SmoothnessId, smoothness);
            _owned.Add(m);
            return m;
        }
    }
}
