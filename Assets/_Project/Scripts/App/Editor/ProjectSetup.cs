using System.IO;
using SynapseWorld.Audio;
using SynapseWorld.Audio.Configs;
using SynapseWorld.Core.DI;
using SynapseWorld.Habitat;
using SynapseWorld.Habitat.Configs;
using SynapseWorld.Habitat.Views;
using SynapseWorld.Interaction;
using SynapseWorld.Interaction.Configs;
using SynapseWorld.Neuro;
using SynapseWorld.Neuro.Configs;
using SynapseWorld.Organisms;
using SynapseWorld.Organisms.Configs;
using SynapseWorld.Simulation;
using SynapseWorld.Simulation.Configs;
using SynapseWorld.UI;
using SynapseWorld.UI.Configs;
using SynapseWorld.UI.Views;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace SynapseWorld.App.Editor
{
    // Creates every config asset with its documented defaults, the render and player settings for the web build, and the
    // single scene with its composition root. Safe to run again: assets are updated in place.
    public static class ProjectSetup
    {
        private const string Root = "Assets/_Project";
        private const string Configs = Root + "/Configs";
        private const string ScenePath = "Assets/Scenes/Main.unity";

        [MenuItem("SynapseWorld/Rebuild Project Setup")]
        public static void Run()
        {
            // Opening a scene unloads assets that nothing references yet, so it comes before any config is loaded.
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            EnsureLayers();
            var habitat = HabitatAssets();
            var species = SpeciesAssets();
            var organisms = Asset<OrganismsConfig>(Configs + "/Organisms/OrganismsConfig.asset");
            Set(organisms, "_species", species);
            Set(organisms, "_creatureShader", Shader("Creature"));
            Set(organisms, "_translucentShader", Shader("Translucent"));
            Set(organisms, "_overlayShader", Shader("Overlay"));
            Set(organisms, "_flyFemale", AssetDatabase.LoadAssetAtPath<BodyMeshes>(Root + "/Models/DrosophilaFemale.swbody"));
            Set(organisms, "_flyMale", AssetDatabase.LoadAssetAtPath<BodyMeshes>(Root + "/Models/DrosophilaMale.swbody"));
            Set(organisms, "_flyWing", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Models/DrosophilaWing.png"));

            var neuro = Asset<NeuroConfig>(Configs + "/Neuro/NeuroConfig.asset");
            Set(neuro, "_spikingBrain", AssetDatabase.LoadAssetAtPath<ComputeShader>(Root + "/Shaders/Compute/SpikingBrain.compute"));
            Set(neuro, "_cellsShader", Shader("NeuralCells"));
            Set(neuro, "_neuritesShader", Shader("NeuralNeurites"));

            var simulation = Asset<SimulationConfig>(Configs + "/Simulation/SimulationConfig.asset");
            var interaction = Asset<InteractionConfig>(Configs + "/Interaction/InteractionConfig.asset");
            Set(interaction, "_overlayShader", Shader("Overlay"));
            Set(interaction, "_outlineShader", Shader("Outline"));
            Set(interaction, "_minDistance", 1.5f);
            Set(interaction, "_zoomPerNotch", 0.2f);
            var ui = Asset<UiConfig>(Configs + "/UI/UiConfig.asset");
            Set(ui, "_styles", AssetDatabase.LoadAssetAtPath<StyleSheet>(Root + "/UI/Styles/SynapseWorld.uss"));

            var audio = Asset<AudioConfig>(Configs + "/Audio/AudioConfig.asset");
            var app = Asset<AppConfig>(Configs + "/App/AppConfig.asset");
            app.Configure(new[]
            {
                new StarterGroup(species[0], new Vector3(-78f, 0f, -26f), 10f, 1),
                new StarterGroup(species[2], new Vector3(60f, 14f, -18f), 16f, 1),
                new StarterGroup(species[3], new Vector3(60f, 14f, -18f), 20f, 1),
                new StarterGroup(species[1], new Vector3(-40f, 0f, 10f), 30f, 1),
            });
            Set(app, "_pipelines", AssetDatabase.LoadAssetAtPath<GraphicsStateCollection>(Root + "/Rendering/Pipelines.graphicsstate"));
            EditorUtility.SetDirty(app);

            var profile = PostProcessing();
            ConfigurePipeline();
            ConfigurePlayer();
            BuildScene(scene, simulation, habitat, neuro, organisms, interaction, ui, audio, app, profile);
            AssetDatabase.SaveAssets();
            Debug.Log("SynapseWorld project setup complete.");
        }

        private static HabitatConfig HabitatAssets()
        {
            var s = Configs + "/Habitat/Substances/";
            var sucrose = Substance(s + "Sucrose.asset", "Sugar water", "Sucrose, 200 mM. A hungry fly that steps in it puts out its proboscis and drinks.", SubstanceShape.Drop, 2.5f,
                new Color(0.86f, 0.9f, 0.95f, 0.6f), Color.white, 200f, 0f, 0f, 1f, 0f, 0f, 0f, 3f, new OdorEmission[0], 0f, 1f);
            var salt = Substance(s + "Salt.asset", "Salt crystal", "Sodium chloride. It dissolves into the moist soil around it: worms climb a weak gradient and turn back where it is strong.", SubstanceShape.Crystal, 1.2f,
                new Color(0.95f, 0.95f, 0.97f, 1f), Color.white, 0f, 1000f, 0f, 0f, 0f, 0f, 0.9f, 12f, new OdorEmission[0], 0f, 0f);
            var quinine = Substance(s + "Quinine.asset", "Bitter drop", "Quinine, 10 mM. Flies and worms draw back from it.", SubstanceShape.Drop, 2.5f,
                new Color(0.9f, 0.93f, 0.86f, 0.6f), Color.white, 0f, 0f, 10f, 1f, 0f, 0f, 0f, 3f, new OdorEmission[0], 0f, 0f);
            var vinegar = Substance(s + "Vinegar.asset", "Vinegar", "Cider vinegar: acetic acid, ethyl acetate and alcohol, the smell of fermenting fruit.", SubstanceShape.Drop, 3f,
                new Color(0.86f, 0.62f, 0.25f, 0.7f), Color.white, 5f, 0f, 0f, 0.9f, 50f, 0f, 0f, 4f,
                new[] { new OdorEmission(Odorant.AceticAcid, 400f), new OdorEmission(Odorant.EthylAcetate, 120f), new OdorEmission(Odorant.Ethanol, 60f) }, 0f, 0f);
            var banana = Substance(s + "Banana.asset", "Banana slice", "Ripe fruit: sweet to the touch, and it smells of esters, alcohol and acetic acid.", SubstanceShape.Slice, 11f,
                new Color(0.96f, 0.90f, 0.68f, 1f), new Color(0.93f, 0.78f, 0.22f, 1f), 400f, 0f, 0f, 0.7f, 2f, 0.1f, 0.3f, 6f,
                new[] { new OdorEmission(Odorant.IsoamylAcetate, 300f), new OdorEmission(Odorant.Ethanol, 120f), new OdorEmission(Odorant.EthylAcetate, 80f), new OdorEmission(Odorant.AceticAcid, 30f), new OdorEmission(Odorant.EthylButyrate, 40f) }, 0f, 1f);
            var apple = Substance(s + "Apple.asset", "Apple slice", "Sweet and juicy, with fruit esters and a green-leaf scent.", SubstanceShape.Slice, 9f,
                new Color(0.97f, 0.94f, 0.80f, 1f), new Color(0.62f, 0.09f, 0.07f, 1f), 300f, 0f, 0f, 0.8f, 5f, 0f, 0.4f, 5f,
                new[] { new OdorEmission(Odorant.EthylButyrate, 160f), new OdorEmission(Odorant.Hexenal, 30f), new OdorEmission(Odorant.Ethanol, 40f) }, 0f, 1f);
            var yeast = Substance(s + "Yeast.asset", "Yeast", "Baker's yeast paste, the main food of fruit flies. It gives off alcohol, carbon dioxide and esters.", SubstanceShape.Paste, 3.5f,
                new Color(0.93f, 0.86f, 0.68f, 1f), new Color(0.82f, 0.72f, 0.52f, 1f), 20f, 0f, 0f, 0.6f, 3f, 0f, 0.15f, 4f,
                new[] { new OdorEmission(Odorant.Ethanol, 300f), new OdorEmission(Odorant.CarbonDioxide, 5000f), new OdorEmission(Odorant.EthylAcetate, 150f), new OdorEmission(Odorant.AceticAcid, 60f), new OdorEmission(Odorant.Diacetyl, 10f) }, 0f, 1f);
            var bacteria = Substance(s + "Bacteria.asset", "Bacteria", "A lawn of E. coli OP50, the food of laboratory worms. Worms slow down on it.", SubstanceShape.Lawn, 14f,
                new Color(0.58f, 0.54f, 0.42f, 1f), new Color(0.50f, 0.47f, 0.37f, 1f), 0f, 0f, 0f, 0.9f, 0f, 1f, 0.05f, 2f,
                new[] { new OdorEmission(Odorant.Diacetyl, 6f), new OdorEmission(Odorant.Ammonia, 10f), new OdorEmission(Odorant.IsoamylAlcohol, 8f), new OdorEmission(Odorant.CarbonDioxide, 600f) }, 0f, 1f);
            var water = Substance(s + "Water.asset", "Water", "Pure water.", SubstanceShape.Drop, 2.5f,
                new Color(0.84f, 0.9f, 0.96f, 0.5f), Color.white, 0f, 0f, 0f, 1f, 0f, 0f, 0f, 3f, new OdorEmission[0], 0f, 0f);
            var ethanol = Substance(s + "Ethanol.asset", "Alcohol", "Ethanol, 10 %, as fermenting fruit gives off.", SubstanceShape.Drop, 2.5f,
                new Color(0.9f, 0.92f, 0.95f, 0.5f), Color.white, 0f, 0f, 0f, 0.9f, 0f, 0f, 0f, 3f, new[] { new OdorEmission(Odorant.Ethanol, 600f) }, 0f, 0f);
            var diacetyl = Substance(s + "Diacetyl.asset", "Butter scent", "Diacetyl. Bacteria give it off, and worms are drawn to it.", SubstanceShape.Drop, 1.5f,
                new Color(0.98f, 0.92f, 0.55f, 0.7f), Color.white, 0f, 0f, 0f, 0.2f, 0f, 0f, 0f, 2f, new[] { new OdorEmission(Odorant.Diacetyl, 200f) }, 0f, 0f);
            var nonanone = Substance(s + "Nonanone.asset", "2-Nonanone", "A scent worms turn away from.", SubstanceShape.Drop, 1.5f,
                new Color(0.82f, 0.88f, 0.98f, 0.7f), Color.white, 0f, 0f, 0f, 0.2f, 0f, 0f, 0f, 2f, new[] { new OdorEmission(Odorant.Nonanone, 150f) }, 0f, 0f);
            var benzaldehyde = Substance(s + "Benzaldehyde.asset", "Almond scent", "Benzaldehyde, the smell of bitter almonds.", SubstanceShape.Drop, 1.5f,
                new Color(0.95f, 0.9f, 0.8f, 0.7f), Color.white, 0f, 0f, 0f, 0.2f, 0f, 0f, 0f, 2f, new[] { new OdorEmission(Odorant.Benzaldehyde, 150f) }, 0f, 0f);
            var mould = Substance(s + "Mould.asset", "Mould", "A patch that gives off geosmin, the smell of damp earth. Flies avoid food that has it.", SubstanceShape.Lawn, 6f,
                new Color(0.55f, 0.6f, 0.55f, 1f), new Color(0.35f, 0.4f, 0.36f, 1f), 0f, 0f, 2f, 0.3f, 0f, 0.3f, 0.1f, 2f, new[] { new OdorEmission(Odorant.Geosmin, 120f) }, 0f, 0f);
            var nectar = Substance(s + "Nectar.asset", "Nectar", "Flower sugar with a floral scent.", SubstanceShape.Drop, 0.8f,
                new Color(0.98f, 0.92f, 0.6f, 0.7f), Color.white, 600f, 0f, 0f, 0.6f, 0f, 0f, 0f, 1f, new[] { new OdorEmission(Odorant.Phenylacetaldehyde, 25f) }, 0f, 1f);

            var candy = Substance(s + "Candy.asset", "Candy", "A boiled sweet: hard sugar with a trace of fruit scent. Flies taste it with their feet.", SubstanceShape.Sweet, 3f,
                new Color(0.86f, 0.16f, 0.2f, 0.9f), new Color(1f, 0.55f, 0.5f, 1f), 900f, 0f, 0f, 0.05f, 2f, 0f, 0.85f, 1.5f,
                new[] { new OdorEmission(Odorant.EthylButyrate, 25f), new OdorEmission(Odorant.IsoamylAcetate, 15f) }, 0f, 1f);
            var syrup = Substance(s + "Syrup.asset", "Syrup", "Thick sugar syrup, about 1.5 M sucrose.", SubstanceShape.Drop, 2.2f,
                new Color(0.86f, 0.62f, 0.2f, 0.8f), Color.white, 1500f, 0f, 0f, 0.55f, 0f, 0f, 0f, 2.5f, new OdorEmission[0], 0f, 1f);

            var config = Asset<HabitatConfig>(Configs + "/Habitat/HabitatConfig.asset");
            Set(config, "_restingPlaces", Asset<RestingPlaces>(Configs + "/Habitat/RestingPlaces.asset"));
            Set(config, "_natureShader", Shader("Nature"));
            Set(config, "_waterShader", Shader("Water"));
            Set(config, "_glassShader", Shader("Glass"));
            Set(config, "_overlayShader", Shader("Overlay"));
            Set(config, "_translucentShader", Shader("Translucent"));
            Set(config, "_catalog", new[] { sucrose, syrup, candy, salt, quinine, vinegar, yeast, bacteria, water, ethanol, diacetyl, nonanone, benzaldehyde, mould, banana, apple });
            Set(config, "_banana", banana);
            Set(config, "_apple", apple);
            Set(config, "_yeast", yeast);
            Set(config, "_bacteria", bacteria);
            Set(config, "_nectar", nectar);
            Set(config, "_candy", candy);
            return config;
        }

        private static SpeciesDefinition[] SpeciesAssets()
        {
            var p = Configs + "/Organisms/Species/";
            var worm = Asset<SpeciesDefinition>(p + "Celegans.asset");
            worm.Configure(SpeciesKind.Nematode, "Nematode", "Caenorhabditis elegans", "adult hermaphrodite",
                "A 1 mm soil roundworm whose complete wiring diagram of 302 neurons and 95 body-wall muscles was mapped by electron microscopy.",
                "celegans", "Cook et al. 2019", HabitatNeed.Land, 1.0f, 30, new Color(0.62f, 0.86f, 0.55f), 1f, 0.275f, 0f, 1f);
            var male = Asset<SpeciesDefinition>(p + "CelegansMale.asset");
            male.Configure(SpeciesKind.NematodeMale, "Nematode male", "Caenorhabditis elegans", "adult male",
                "The rarer sex of the worm, with 93 neurons of his own in the tail and head. Put next to a hermaphrodite he feels her with his tail, backs along her to the vulva and mates.",
                "celegans-male", "Cook et al. 2019", HabitatNeed.Land, 0.85f, 10, new Color(0.45f, 0.78f, 0.62f), 0.7f, 0.275f, 0f, 1f);
            var fly = Asset<SpeciesDefinition>(p + "Drosophila.asset");
            fly.Configure(SpeciesKind.Fly, "Fruit fly", "Drosophila melanogaster", "adult female",
                "The whole adult brain, 138,639 neurons and 15 million connections from FlyWire, simulated as a spiking network on the GPU. A virgin lets a male who courts her mate; afterwards she lays her eggs by the fruit.",
                "drosophila", "FlyWire v783 · Shiu et al. 2024", HabitatNeed.Land, 2.5f, 8, new Color(1f, 0.6f, 0.3f), 3.5f, 0.275f, 0.3f, 1f);
            // The male's reconstruction counts 1.28 synapses where FlyWire counts one: his are that much smaller. His brain
            // works in a narrow band of background, 4 to 4.4 mV, and is kept within it whatever his arousal; his neuron of
            // walking straight ahead counts two and a half times in the nerve-cord model.
            var flyMale = Asset<SpeciesDefinition>(p + "DrosophilaMale.asset");
            flyMale.Configure(SpeciesKind.FlyMale, "Fruit fly male", "Drosophila melanogaster", "adult male",
                "His whole brain from the male nervous system connectome, 142,087 neurons and 4.1 million connections. Put next to a virgin female he follows her, taps her, sings with one wing out and mates if she opens to him.",
                "drosophila-male", "Male CNS v1.0 · Berg et al. 2026", HabitatNeed.Land, 2.2f, 8, new Color(0.96f, 0.72f, 0.36f), 4.4f, 0.215f, 0.3f, 0.5f, 0.9f, 2.5f);
            var ciona = Asset<SpeciesDefinition>(p + "Ciona.asset");
            ciona.Configure(SpeciesKind.Ascidian, "Sea squirt larva", "Ciona intestinalis", "swimming tadpole larva",
                "A chordate larva with the smallest known chordate CNS: 177 neurons plus peripheral sensory cells, all mapped.",
                "ciona", "Ryan, Lu & Meinertzhagen 2016", HabitatNeed.Seawater, 1.1f, 20, new Color(0.55f, 0.78f, 1f), 6f, 0.06f, 1.5f, 1f);
            var larva = Asset<SpeciesDefinition>(p + "Platynereis.asset");
            larva.Configure(SpeciesKind.Annelid, "Ragworm larva", "Platynereis dumerilii", "3-day nectochaete larva",
                "A marine annelid larva whose whole-body connectome includes muscles, ciliary bands and glands.",
                "platynereis", "Verasztó et al. 2025", HabitatNeed.Seawater, 0.19f, 30, new Color(0.95f, 0.78f, 0.45f), 4f, 2.5f, 0.5f, 1f);
            worm.PairWith(male);
            male.PairWith(worm);
            fly.PairWith(flyMale);
            flyMale.PairWith(fly);
            foreach (var s in new Object[] { worm, fly, ciona, larva, male, flyMale }) EditorUtility.SetDirty(s);
            return new[] { worm, fly, ciona, larva, male, flyMale };
        }

        private static SubstanceDefinition Substance(string path, string name, string description, SubstanceShape shape, float radius, Color colour, Color secondary,
            float sugar, float salt, float bitter, float water, float acid, float bacteria, float hardness, float spread, OdorEmission[] odors, float temperature, float nutrition)
        {
            var asset = Asset<SubstanceDefinition>(path);
            asset.Configure(name, description, shape, radius, colour, secondary, sugar, salt, bitter, water, acid, bacteria, hardness, spread, odors, temperature, nutrition);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static VolumeProfile PostProcessing()
        {
            var profile = Asset<VolumeProfile>(Root + "/Rendering/PostProcessing.asset");
            T Get<T>() where T : VolumeComponent
            {
                if (!profile.TryGet(out T component))
                {
                    component = profile.Add<T>(true);
                    component.name = typeof(T).Name;
                    AssetDatabase.AddObjectToAsset(component, profile);
                }

                return component;
            }

            var tone = Get<Tonemapping>();
            tone.mode.Override(TonemappingMode.ACES);
            var bloom = Get<Bloom>();
            bloom.threshold.Override(1.05f);
            bloom.intensity.Override(0.35f);
            bloom.scatter.Override(0.62f);
            var colour = Get<ColorAdjustments>();
            colour.postExposure.Override(0.35f);
            colour.contrast.Override(10f);
            colour.saturation.Override(6f);
            var vignette = Get<Vignette>();
            vignette.intensity.Override(0.24f);
            vignette.smoothness.Override(0.5f);
            var dof = Get<DepthOfField>();
            dof.mode.Override(DepthOfFieldMode.Bokeh);
            dof.focusDistance.Override(50f);
            dof.focalLength.Override(200f);
            dof.aperture.Override(2.8f);
            dof.active = false;
            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static void ConfigurePipeline()
        {
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
            pipeline.supportsCameraOpaqueTexture = true;
            pipeline.supportsCameraDepthTexture = true;
            pipeline.supportsHDR = true;
            pipeline.msaaSampleCount = 4;
            pipeline.shadowDistance = 700f;
            pipeline.shadowCascadeCount = 4;
            pipeline.cascade4Split = new Vector3(0.012f, 0.05f, 0.2f);
            pipeline.shadowDepthBias = 0.6f;
            pipeline.shadowNormalBias = 0.4f;
            SmoothWhenEnlarged(pipeline);
            EditorUtility.SetDirty(pipeline);
            GraphicsSettings.defaultRenderPipeline = pipeline;
            var graphics = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]);
            graphics.FindProperty("m_InstancingStripping").intValue = 2;
            graphics.ApplyModifiedPropertiesWithoutUndo();
            for (var level = 0; level < QualitySettings.names.Length; level++)
            {
                QualitySettings.SetQualityLevel(level, false);
                QualitySettings.renderPipeline = pipeline;
            }

            var quality = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0];
            var serialized = new SerializedObject(quality);
            var perPlatform = serialized.FindProperty("m_PerPlatformDefaultQuality");
            var pc = System.Array.IndexOf(QualitySettings.names, "PC");
            for (var i = 0; i < perPlatform.arraySize; i++)
            {
                var entry = perPlatform.GetArrayElementAtIndex(i);
                if (entry.FindPropertyRelative("first").stringValue == "WebGL") entry.FindPropertyRelative("second").intValue = Mathf.Max(0, pc);
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            QualitySettings.SetQualityLevel(Mathf.Max(0, pc), false);
        }

        // The automatic choice enlarges a picture of half the pixels without smoothing it. The pipeline keeps its upscalers
        // in a list that only its serialized form gives access to.
        private static void SmoothWhenEnlarged(UniversalRenderPipelineAsset pipeline)
        {
            var serialized = new SerializedObject(pipeline);
            serialized.FindProperty("m_ScalingMode").enumValueIndex = 1;
            var upscalers = serialized.FindProperty("m_UpscalerPriority");
            upscalers.arraySize = 1;
            upscalers.GetArrayElementAtIndex(0).FindPropertyRelative("upscalerId").stringValue = "unity.bilinear";
            upscalers.GetArrayElementAtIndex(0).FindPropertyRelative("upscalerName").stringValue = "Bilinear";
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConfigurePlayer()
        {
            PlayerSettings.productName = "SynapseWorld";
            PlayerSettings.companyName = "SynapseWorld";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.runInBackground = true;
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.WebGL, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.WebGL, new[] { GraphicsDeviceType.WebGPU });
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            PlayerSettings.WebGL.decompressionFallback = true;
            // Named by their content, the files of one build never meet those of another in a browser that keeps them. The
            // player keeps none itself: it would wait for the browser's storage before it starts.
            PlayerSettings.WebGL.nameFilesAsHashes = true;
            PlayerSettings.WebGL.dataCaching = false;
            // Null and bounds checks stay in the player, so a fault is an error in the console and not a corrupted heap;
            // the loops that are proven carry Il2CppSetOption instead.
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.FullWithoutStacktrace;
            WebBuildGuard.CompileForSpeed();
            PlayerSettings.WebGL.initialMemorySize = 512;
            PlayerSettings.WebGL.maximumMemorySize = 4096;
            PlayerSettings.WebGL.memoryGrowthMode = WebGLMemoryGrowthMode.Geometric;
            PlayerSettings.WebGL.template = "PROJECT:SynapseWorld";
            PlayerSettings.SetManagedStrippingLevel(UnityEditor.Build.NamedBuildTarget.WebGL, ManagedStrippingLevel.Minimal);
        }

        private static void EnsureLayers()
        {
            var tags = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tags.FindProperty("layers");
            layers.GetArrayElementAtIndex(8).stringValue = HabitatLayers.Habitat;
            layers.GetArrayElementAtIndex(9).stringValue = HabitatLayers.Glass;
            layers.GetArrayElementAtIndex(10).stringValue = HabitatLayers.Organisms;
            layers.GetArrayElementAtIndex(11).stringValue = HabitatLayers.Foliage;
            tags.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildScene(UnityEngine.SceneManagement.Scene scene, SimulationConfig simulation, HabitatConfig habitat, NeuroConfig neuro, OrganismsConfig organisms,
            InteractionConfig interaction, UiConfig ui, AudioConfig audio, AppConfig app, VolumeProfile profile)
        {
            foreach (var go in scene.GetRootGameObjects()) Object.DestroyImmediate(go);

            var cameraObject = new GameObject("Camera") { tag = "MainCamera" };
            var camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.035f, 0.038f, 0.045f);
            camera.fieldOfView = 36f;
            camera.allowHDR = true;
            camera.allowMSAA = true;
            cameraObject.AddComponent<AudioListener>();
            var cameraData = cameraObject.AddComponent<UniversalAdditionalCameraData>();
            cameraData.renderPostProcessing = true;
            cameraData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            cameraData.antialiasingQuality = AntialiasingQuality.High;

            var lampObject = new GameObject("Lamp");
            var lamp = lampObject.AddComponent<Light>();
            lamp.type = LightType.Directional;
            lamp.shadows = LightShadows.Soft;
            lamp.shadowStrength = 0.86f;
            lamp.color = new Color(1f, 0.96f, 0.9f);
            lamp.intensity = 2.6f;
            var rig = lampObject.AddComponent<LightRigView>();
            Set(rig, "_lamp", lamp);

            var volumeObject = new GameObject("Post Processing");
            var volume = volumeObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;

            var terrarium = new GameObject("Terrarium").transform;
            var items = new GameObject("Items").transform;
            var animals = new GameObject("Organisms").transform;
            var sounds = new GameObject("Sound").transform;

            var interfaceObject = new GameObject("Interface");
            var document = interfaceObject.AddComponent<UIDocument>();
            document.panelSettings = PanelSettingsAsset();
            var uiRoot = interfaceObject.AddComponent<UiRoot>();
            Set(uiRoot, "_document", document);

            var composition = new GameObject("Composition");
            var scope = composition.AddComponent<ModularLifetimeScope>();
            var installers = new GameObject("Installers").transform;
            installers.SetParent(composition.transform);
            var appInstaller = Installer<AppInstaller>(installers, ("_config", app));
            var simulationInstaller = Installer<SimulationInstaller>(installers, ("_config", simulation));
            var habitatInstaller = Installer<HabitatInstaller>(installers, ("_config", habitat), ("_lightRig", rig), ("_camera", camera), ("_terrariumRoot", terrarium), ("_itemRoot", items));
            var neuroInstaller = Installer<NeuroInstaller>(installers, ("_config", neuro), ("_camera", camera));
            var organismsInstaller = Installer<OrganismsInstaller>(installers, ("_config", organisms), ("_organismRoot", animals));
            var interactionInstaller = Installer<InteractionInstaller>(installers, ("_config", interaction), ("_camera", camera), ("_volume", volume));
            var audioInstaller = Installer<AudioInstaller>(installers, ("_config", audio), ("_root", sounds), ("_listener", camera));
            var uiInstaller = Installer<UiInstaller>(installers, ("_config", ui), ("_root", uiRoot));
            Set(scope, "_installers", new ScopeInstaller[] { appInstaller, simulationInstaller, habitatInstaller, neuroInstaller, organismsInstaller, interactionInstaller, audioInstaller, uiInstaller });

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        private static PanelSettings PanelSettingsAsset()
        {
            var themePath = Root + "/UI/Styles/Runtime.tss";
            if (!File.Exists(themePath))
            {
                File.WriteAllText(themePath, "@import url(\"unity-theme://default\");\n");
                AssetDatabase.ImportAsset(themePath);
            }

            var settings = Asset<PanelSettings>(Root + "/UI/PanelSettings.asset");
            settings.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(themePath);
            settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            settings.referenceResolution = new Vector2Int(1680, 945);
            settings.match = 0.5f;
            settings.clearColor = false;
            EditorUtility.SetDirty(settings);
            return settings;
        }

        private static T Installer<T>(Transform parent, params (string Field, Object Value)[] fields) where T : ScopeInstaller
        {
            var go = new GameObject(typeof(T).Name);
            go.transform.SetParent(parent);
            var installer = go.AddComponent<T>();
            foreach (var (field, value) in fields) Set(installer, field, value);
            return installer;
        }

        private static Shader Shader(string name) => AssetDatabase.LoadAssetAtPath<Shader>($"{Root}/Shaders/{name}.shader");

        private static T Asset<T>(string path) where T : ScriptableObject
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static void Set(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(field) ?? throw new System.ArgumentException($"{target.GetType().Name} has no field {field}");
            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Set(Object target, string field, float value)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(field) ?? throw new System.ArgumentException($"{target.GetType().Name} has no field {field}");
            property.floatValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Set<T>(Object target, string field, T[] values) where T : Object
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(field) ?? throw new System.ArgumentException($"{target.GetType().Name} has no field {field}");
            property.arraySize = values.Length;
            for (var i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
