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
        private static readonly int BandsId = Shader.PropertyToID("_BandFrequency");
        private static readonly int FacetsId = Shader.PropertyToID("_FacetDensity");
        private static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");

        private readonly List<Material> _owned = new List<Material>();

        public OrganismMaterials(OrganismsConfig config)
        {
            Worm = Translucent(config, "Nematode", 0, new Color(0.74f, 0.73f, 0.68f, 1f), new Color(0.34f, 0.25f, 0.17f, 1f), 0.38f);
            Larva = Translucent(config, "Larva", 1, new Color(0.86f, 0.88f, 0.84f, 1f), new Color(0.72f, 0.55f, 0.28f, 1f), 0.35f);
            Wing = Translucent(config, "Wing", 2, new Color(0.9f, 0.92f, 0.95f, 1f), new Color(0.28f, 0.22f, 0.16f, 1f), 0.12f);
            FlyThorax = Creature(config, "Thorax", 0, new Color(0.55f, 0.42f, 0.26f), new Color(0.22f, 0.15f, 0.09f), 0f, 0.5f);
            FlyAbdomen = Creature(config, "Abdomen", 0, new Color(0.78f, 0.62f, 0.34f), new Color(0.14f, 0.09f, 0.06f), 3.3f, 0.55f);
            FlyLeg = Creature(config, "Leg", 2, new Color(0.30f, 0.21f, 0.13f), new Color(0.2f, 0.14f, 0.08f), 0f, 0.4f);
            FlyEye = Creature(config, "Compound eye", 1, new Color(0.62f, 0.05f, 0.04f), new Color(0.08f, 0.01f, 0.01f), 0f, 0.6f);
            FlyEye.SetFloat(FacetsId, 30f);
            Pigment = Creature(config, "Pigment", 2, new Color(0.04f, 0.03f, 0.03f), new Color(0.02f, 0.02f, 0.02f), 0f, 0.3f);
            Lipid = Creature(config, "Lipid droplet", 2, new Color(0.95f, 0.72f, 0.25f), new Color(0.9f, 0.6f, 0.2f), 0f, 0.85f);
        }

        public Material Worm { get; }

        public Material Larva { get; }

        public Material Wing { get; }

        public Material FlyThorax { get; }

        public Material FlyAbdomen { get; }

        public Material FlyLeg { get; }

        public Material FlyEye { get; }

        public Material Pigment { get; }

        public Material Lipid { get; }

        public void Dispose()
        {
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
