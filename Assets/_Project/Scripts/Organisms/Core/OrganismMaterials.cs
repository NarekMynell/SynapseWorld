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

        private readonly List<Material> _owned = new List<Material>();

        public OrganismMaterials(OrganismsConfig config)
        {
            Worm = Translucent(config, "Nematode", 0, new Color(0.66f, 0.63f, 0.54f, 1f), new Color(0.30f, 0.21f, 0.13f, 1f), 0.5f);
            Larva = Translucent(config, "Larva", 1, new Color(0.80f, 0.80f, 0.66f, 1f), new Color(0.72f, 0.54f, 0.24f, 1f), 0.74f);
            Wing = Translucent(config, "Wing", 2, new Color(0.9f, 0.92f, 0.95f, 1f), new Color(0.28f, 0.22f, 0.16f, 1f), 0.22f);
            // A wing is a single sheet, seen from both sides.
            Wing.SetFloat(CullId, 0f);
            // Wild-type colours: yellow-brown body, dark hind edges on the abdominal tergites, brick-red eyes.
            FlyThorax = Creature(config, "Thorax", 0, new Color(0.60f, 0.43f, 0.22f), new Color(0.27f, 0.17f, 0.09f), 0f, 0.5f);
            FlyAbdomen = Creature(config, "Abdomen", 0, new Color(0.80f, 0.63f, 0.33f), new Color(0.13f, 0.08f, 0.05f), 4.3f, 0.6f);
            FlyLeg = Creature(config, "Leg", 2, new Color(0.66f, 0.50f, 0.28f), new Color(0.36f, 0.25f, 0.13f), 0f, 0.45f);
            FlyEye = Creature(config, "Compound eye", 1, new Color(0.60f, 0.07f, 0.04f), new Color(0.07f, 0.01f, 0.01f), 0f, 0.6f);
            FlyEye.SetFloat(FacetsId, 34f);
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
