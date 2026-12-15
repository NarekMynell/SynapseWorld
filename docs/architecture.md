# Architecture

SynapseWorld is one Unity scene whose `ModularLifetimeScope` (VContainer) runs one installer per domain. Every domain is
its own assembly; dependencies point one way: App → UI → Interaction, Audio → Organisms → Habitat, Neuro → Simulation → Core.
Logic that needs no engine (the connectome container and the CPU neural networks) lives in `SynapseWorld.Neuro.Logic`,
compiled with `noEngineReferences` and tested in Edit Mode.

## Frame

`SimulationClock` advances every `ISimulationStep` in phase order each frame:

1. **Environment**: climate, stimuli, air field (temperature, humidity, 14 odorants), light.
2. **Sensing**: each animal converts what its sense organs receive into drive for identified sensory neurons.
3. **Neural**: CPU networks integrate; the GPU brain cluster dispatches all fly brains together.
4. **Body**: motor programs read motor neurons or descending neurons and move the body.
5. **Presentation**: views follow the bodies.

When the work exceeds the frame budget, or the GPU brains fall behind (`ISimulationLoad`), the clock slows simulated
time instead of skipping neural steps, and the interface shows the achieved real-time factor.

## Capability map

| Domain | Capability | Interface | Implemented by | Used by |
|---|---|---|---|---|
| Simulation | Simulated time and its pace | `ISimulationClock` | `SimulationClock` | UI |
| Simulation | Pause and speed | `ISimulationControl` | `SimulationClock` | UI |
| Simulation | A system advanced every frame | `ISimulationStep` | habitat fields, organism phases, GPU brains | `SimulationClock` |
| Simulation | Work reporting that it lags | `ISimulationLoad` | `GpuBrainCluster` | `SimulationClock` |
| Habitat | Tank geometry, ground and pool | `IHabitatLayout` | `HabitatLayout` | organisms, interaction, audio, fields |
| Habitat | Physical sampling at a point | `IEnvironmentProbe` | `EnvironmentProbe` | organism sensors |
| Habitat | Climate state | `IClimateReadout` | `ClimateController` | UI, fields |
| Habitat | Changing the climate | `IClimateControl` | `ClimateController` | UI |
| Habitat | Experimenter's stimuli | `IStimulusControl` | `StimulusField` | interaction, UI |
| Habitat | Stimulus state | `IStimulusReadout` | `StimulusField` | air field, probe, audio, overlay |
| Habitat | Stimulus physics | `IStimulusPhysics` | `StimulusField` | probe, light model |
| Habitat | Odour releases | `IOdorReleaseQueue` | `StimulusField` | `AirField` |
| Habitat | Air field | `IAirField` | `AirField` | `EnvironmentProbe` |
| Habitat | Irradiance with occlusion | `ILightModel` | `LightModel` | `EnvironmentProbe` |
| Habitat | Scene lamp and ambient | `ILightRig` | `LightRigView` | `ClimateController` |
| Habitat | Substances in the habitat | `IHabitatItems` | `HabitatItems` | organisms, interaction, UI, fields |
| Habitat | One placed substance | `IHabitatItem` | `HabitatItem` | organisms, fields |
| Habitat | Visible form of an item | `IHabitatItemView` | `HabitatItemView` | `HabitatItems` |
| Habitat | Building item visuals | `IHabitatItemFactory` | `HabitatItemFactory` | `HabitatItems` |
| Habitat | Generating the paludarium | `IHabitatBuilder` | `TerrariumFactory` | App |
| Habitat | Runtime materials | `IHabitatMaterials` | `HabitatMaterials` | factories |
| Habitat | Instanced vegetation and grains | `IInstancedScatter` | `ScatterRenderer` | `TerrariumFactory` |
| Neuro | Decoding a connectome file | `IConnectomeDecoder` | `ConnectomeDecoder` | `ConnectomeLibrary`, tests |
| Neuro | Loading connectomes once | `IConnectomeLibrary` | `ConnectomeLibrary` | `OrganismSpawner` |
| Neuro | Creating networks | `INeuralNetworkFactory` | `NeuralNetworkFactory` | `OrganismSpawner` |
| Neuro | A nervous system | `INeuralNetwork` | `GradedNetwork`, `SpikingNetwork`, `GpuBrainInstance` | organisms, UI |
| Neuro | Integration in time | `INeuralDynamics` | the networks | organism neural phase |
| Neuro | Sensory drive | `ISensoryInput` | the networks | organism sensors |
| Neuro | Activity readout | `INeuralReadout` | the networks | motor programs, UI, renderer |
| Neuro | Optogenetic stimulation | `IOptogeneticInput` | the networks | UI |
| Neuro | GPU state for display | `IGpuActivity` | `GpuBrainInstance` | `NervousSystemRenderer` |
| Neuro | GPU brain pool | `IGpuBrainCluster` | `GpuBrainCluster` | `NeuralNetworkFactory` |
| Neuro | GPU brain services for an animal | `IGpuBrainHost` | `GpuBrainCluster` | `GpuBrainInstance` |
| Neuro | Drawing a nervous system | `INervousSystemRenderer` | `NervousSystemRenderer` | UI |
| Neuro | Something whose nervous system can be drawn | `INeuralDisplaySubject` | `Organism` | `NervousSystemRenderer` |
| Organisms | An animal | `IOrganism` | `Organism` | interaction, UI, audio |
| Organisms | Being touched | `ITouchable` | `Organism` | interaction |
| Organisms | Neural populations of an animal | `INeuralSubject` | `Organism` | UI |
| Organisms | Sense readings | `ISensorReport` | `Organism` | UI |
| Organisms | Sound and vibration made | `IAcousticSource` | `Organism` | audio |
| Organisms | All animals | `IOrganismRegistry` | `OrganismSpawner` | interaction, UI, audio |
| Organisms | Adding and removing animals | `IOrganismSpawner` | `OrganismSpawner` | interaction, UI, App |
| Organisms | Body, senses and motor program | `IOrganismModel` | `WormModel`, `FlyModel`, `CionaModel`, `PlatynereisModel` | organism phases |
| Organisms | Visible body | `IOrganismView` | species views | `Organism` |
| Organisms | Poses for the views | `IWormPose`, `IFlyPose`, `ICionaPose`, `IPlatynereisPose` | species models | species views |
| Organisms | Population for the phases | `IOrganismPopulation` | `OrganismSpawner` | organism phases |
| Organisms | Building animals | `IOrganismFactory` | `OrganismFactory` | `OrganismSpawner` |
| Organisms | Building their views | `IOrganismViewFactory` | `OrganismViewFactory` | `OrganismFactory` |
| Organisms | Animal materials | `IOrganismMaterials` | `OrganismMaterials` | `OrganismViewFactory` |
| Interaction | Camera | `ICameraRig` | `CameraRig` | UI |
| Interaction | Selection and hover | `ISelection` | `Selection` | UI, overlay |
| Interaction | Tools and their settings | `IToolbox` | `Toolbox` | UI, pointer |
| Interaction | Placing animals | `IPlacement` | `PointerController` | UI, overlay |
| Interaction | Pointer over the interface | `IPointerBlocker` | `UiRoot` | camera, pointer |
| Audio | Sound settings | `ISoundscape` | `Soundscape` | UI |
| Audio | Audio sources | `IAudioSourceFactory` | `AudioSourceFactory` | `Soundscape` |
| UI | Document root | `IUiRoot` | `UiRoot` | `UiLayout` |
| UI | Screen regions | `IUiLayout` | `UiLayout` | presenters |
| UI | Nervous-system view switch | `INeuralView` | `NeuralViewPresenter` | presenters |
| UI | Help screen | `IHelpView` | `HelpPresenter` | presenters |
| UI | Environment controls | `IEnvironmentPanel` | `EnvironmentPanel` | `InspectorPresenter` |

## Data

`tools/connectome` turns the published datasets into `Assets/StreamingAssets/Connectomes/*.cnx`. The container format is
documented at the top of `tools/connectome/lib/connectome.mjs`; `provenance.json` records each source, its credit and
the SHA-256 of every generated file.
