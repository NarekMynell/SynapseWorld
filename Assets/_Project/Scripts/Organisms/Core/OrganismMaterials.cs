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
        private static readonly int InPartsId = Shader.PropertyToID("_InParts");
        private static readonly int LaidId = Shader.PropertyToID("_Laid");
        private static readonly int RimId = Shader.PropertyToID("_RimColor");
        private static readonly int OpacityId = Shader.PropertyToID("_Opacity");
        private static readonly int CullId = Shader.PropertyToID("_Cull");
        private static readonly int BandsId = Shader.PropertyToID("_BandFrequency");
        private static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");

        private static readonly int DetailId = Shader.PropertyToID("_DetailMap");
        private static readonly int MaleId = Shader.PropertyToID("_Male");

        private readonly List<Material> _owned = new List<Material>();

        public OrganismMaterials(OrganismsConfig config)
        {
            Worm = Translucent(config, "Nematode", 0, new Color(0.82f, 0.81f, 0.74f, 1f), new Color(0.30f, 0.215f, 0.12f, 1f), 0.5f);
            WormMale = Translucent(config, "Nematode male", 0, new Color(0.82f, 0.81f, 0.74f, 1f), new Color(0.30f, 0.215f, 0.12f, 1f), 0.5f);
            WormMale.SetFloat(MaleId, 1f);
            Larva = Translucent(config, "Ascidian skin", 1, new Color(0.83f, 0.80f, 0.68f, 1f), new Color(0.74f, 0.62f, 0.40f, 1f), 0.4f);
            Tunic = Translucent(config, "Tunic", 1, new Color(0.86f, 0.90f, 0.92f, 1f), new Color(0.86f, 0.90f, 0.92f, 1f), 0.08f);
            Tunic.renderQueue = Larva.renderQueue + 1;
            Tunic.SetFloat(CullId, 2f);
            AnnelidSkin = Translucent(config, "Annelid skin", 1, new Color(0.74f, 0.72f, 0.48f, 1f), new Color(0.58f, 0.50f, 0.24f, 1f), 0.58f);
            Cilia = Translucent(config, "Cilia", 3, new Color(0.92f, 0.94f, 0.90f, 1f), new Color(0.92f, 0.94f, 0.90f, 1f), 0.62f);
            Cilia.SetFloat(CullId, 0f);
            Cilia.renderQueue = AnnelidSkin.renderQueue + 1;
            Wing = Translucent(config, "Wing", 2, new Color(0.66f, 0.62f, 0.55f, 1f), new Color(0.27f, 0.17f, 0.085f, 1f), 0.13f);
            Wing.SetTexture(DetailId, config.FlyWing);
            // A wing is a single sheet, seen from both sides.
            Wing.SetFloat(CullId, 0f);
            // Wild-type colours: honey-brown body, near-black bands and bristles, straw-coloured belly and legs, brick-red eyes.
            FlyCuticle = Creature(config, "Cuticle", 0, new Color(0.63f, 0.39f, 0.17f), new Color(0.085f, 0.055f, 0.036f), 0f, 0.56f);
            FlyCuticle.SetColor(ThirdId, new Color(0.87f, 0.75f, 0.50f));
            FlyCuticle.SetFloat(InPartsId, 1f);
            FlyEye = Creature(config, "Compound eye", 1, new Color(0.64f, 0.12f, 0.05f), new Color(0.22f, 0.03f, 0.02f), 0f, 0.6f);
            FlyEye.SetFloat(InPartsId, 1f);
            Pigment = Creature(config, "Pigment", 2, new Color(0.03f, 0.022f, 0.02f), Color.black, 0f, 0.35f);
            Lipid = Creature(config, "Oil droplet", 2, new Color(0.86f, 0.62f, 0.20f), Color.black, 0f, 0.86f);
            Yolk = Creature(config, "Yolk", 2, new Color(0.62f, 0.47f, 0.22f), Color.black, 0f, 0.25f);
            Notochord = Creature(config, "Notochord and muscle", 2, new Color(0.74f, 0.70f, 0.58f), Color.black, 0f, 0.5f);
            Eyecup = Creature(config, "Eye cup", 2, new Color(0.20f, 0.035f, 0.02f), Color.black, 0f, 0.5f);
            Chaeta = Creature(config, "Chaeta", 2, new Color(0.62f, 0.50f, 0.26f), Color.black, 0f, 0.75f);
            Egg = Creature(config, "Worm egg", 2, new Color(0.80f, 0.76f, 0.62f), Color.black, 0f, 0.8f);
            Egg.SetFloat(LaidId, 1f);
            FlyEgg = Creature(config, "Fly egg", 2, new Color(0.93f, 0.91f, 0.83f), Color.black, 0f, 0.7f);
            FlyEgg.SetFloat(LaidId, 1f);
        }

        public Material Worm { get; }

        public Material WormMale { get; }

        public Material Larva { get; }

        public Material Tunic { get; }

        public Material Notochord { get; }

        public Material AnnelidSkin { get; }

        public Material Cilia { get; }

        public Material Chaeta { get; }

        public Material Eyecup { get; }

        public Material Yolk { get; }

        public Material Wing { get; }

        public Material FlyCuticle { get; }

        public Material FlyEye { get; }

        public Material Pigment { get; }

        public Material Lipid { get; }

        public Material Egg { get; }

        public Material FlyEgg { get; }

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
