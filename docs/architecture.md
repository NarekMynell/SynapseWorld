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
5. **Mechanics**: bodies that touch settle against each other: all the worms are moved together in one step.
6. **Presentation**: views follow the bodies.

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
| Habitat | The solid world a body meets: colliders, small relief, the water surface | `ISurface` | `Surface` | organisms |
| Habitat | Small solid relief drawn without colliders | `IReliefMap` | `ReliefMap` | `Surface`, terrarium builder |
| Habitat | Physical sampling at a point | `IEnvironmentProbe` | `EnvironmentProbe` | organism sensors |
| Habitat | Climate state | `IClimateReadout` | `ClimateController` | UI, fields |
| Habitat | Changing the climate | `IClimateControl` | `ClimateController` | UI |
| Habitat | Experimenter's stimuli | `IStimulusControl` | `StimulusField` | interaction, UI |
| Habitat | Stimulus state | `IStimulusReadout` | `StimulusField` | air field, probe, audio, overlay |
| Habitat | Stimulus physics | `IStimulusPhysics` | `StimulusField` | probe, light model |
| Habitat | Odour releases | `IOdorReleaseQueue` | `StimulusField` | `AirField` |
| Habitat | Air field | `IAirField` | `AirField` | `EnvironmentProbe` |
| Habitat | Leaving ascarosides on the ground | `IPheromoneRelease` | `PheromoneField` | worm models |
| Habitat | Ascarosides in the water of the ground | `IPheromoneField` | `PheromoneField` | `EnvironmentProbe` |
| Habitat | Letting a volatile off into the air | `IOdorRelease` | `AirField` | worm models |
| Habitat | Irradiance with occlusion | `ILightModel` | `LightModel` | `EnvironmentProbe` |
| Habitat | Scene lamp and ambient | `ILightRig` | `LightRigView` | `ClimateController` |
| Habitat | Substances in the habitat | `IHabitatItems` | `HabitatItems` | organisms, interaction, UI, fields |
| Habitat | A loose thing: what it is, where, and the shape it is drawn with | `IHabitatProp` | `HabitatItem`, `BodyProp` | interaction, UI |
| Habitat | Finding the loose thing behind a collider, or listing them | `IHabitatProps` | `HabitatProps` | interaction |
| Habitat | Registering loose things | `IPropRegistry` | `HabitatProps` | items, terrarium builder |
| Habitat | Carrying a loose thing with the pointer, through free space only | `IPropHand` | `PropHand` | interaction, UI |
| Habitat | What the hand needs of the thing it holds | `IHeldProp` | `HabitatItem`, `BodyProp` | `PropHand` |
| Habitat | The rigid body of a loose thing and its solid shape | `ILooseBody` | `LooseBody` | physics, hand, props |
| Habitat | Giving a loose thing a rigid body | `ILooseBodyFactory` | `LooseBodyFactory` | terrarium builder, item factory |
| Habitat | Gravity and buoyancy for the bodies that are awake | `IHabitatPhysics` | `HabitatPhysics` | hand, items |
| Habitat | Letting everything come to rest before the start | `ISettling` | `HabitatPhysics` | terrarium builder |
| Habitat | Which things are in motion, and how fast | `IMovingThings` | `HabitatPhysics` | organism contact |
| Habitat | Moving one instance of a scattered draw | `IScatterInstances` | `ScatterBatch` | `BodyProp` |
| Habitat | One placed substance | `IHabitatItem` | `HabitatItem` | organisms, fields |
| Habitat | An item its registry owns and releases | `IOwnedHabitatItem` | `HabitatItem` | `HabitatItems` |
| Habitat | Visible form of an item | `IHabitatItemView` | `HabitatItemView` | `HabitatItems` |
| Habitat | Building item visuals | `IHabitatItemFactory` | `HabitatItemFactory` | `HabitatItems` |
| Habitat | Generating the paludarium | `IHabitatBuilder` | `TerrariumFactory` | App |
| Habitat | Runtime materials | `IHabitatMaterials` | `HabitatMaterials` | factories |
| Habitat | Instanced vegetation and grains | `IInstancedScatter` | `ScatterRenderer` | `TerrariumFactory` |
| Neuro | Making a connectome from its file | `IConnectomeFactory` | `ConnectomeFactory` | `ConnectomeLibrary`, tests |
| Neuro | A connectome: cells, synapses, named groups | `IConnectome` | `Connectome` | networks, organisms, renderer |
| Neuro | Cell names, classes, sides, transmitters, positions | `ICellTable` | `CellTable` | organisms, renderer, UI |
| Neuro | Synapses per presynaptic cell | `ISynapseMatrix` | `SynapseMatrix` | networks, GPU brain |
| Neuro | Making one animal's GPU brain handle | `IGpuBrainInstanceFactory` | `GpuBrainInstanceFactory` | `GpuBrainCluster` |
| Neuro | Loading connectomes once | `IConnectomeLibrary` | `ConnectomeLibrary` | `OrganismSpawner` |
| Neuro | Creating networks | `INeuralNetworkFactory` | `NeuralNetworkFactory` | `OrganismSpawner` |
| Neuro | A nervous system | `INeuralNetwork` | `GradedNetwork`, `SpikingNetwork`, `GpuBrainInstance` | organisms, UI |
| Neuro | Integration in time | `INeuralDynamics` | the networks | organism neural phase |
| Neuro | Sensory drive | `ISensoryInput` | the networks | organism sensors |
| Neuro | Activity readout | `INeuralReadout` | the networks | motor programs, UI, renderer |
| Neuro | Optogenetic stimulation | `IOptogeneticInput` | the networks | UI |
| Neuro | Level of background synaptic activity, for arousal-like states | `IBackgroundActivity` | the networks | organism models |
| Neuro | GPU state for display | `IGpuActivity` | `GpuBrainInstance` | `NervousSystemRenderer` |
| Neuro | GPU brain pool | `IGpuBrainCluster` | `GpuBrainCluster` | `NeuralNetworkFactory` |
| Neuro | One animal on the GPU brain | `IGpuBrainInstance` | `GpuBrainInstance` | `GpuBrainCluster` |
| Neuro | GPU brain services for an animal | `IGpuBrainHost` | `GpuBrainCluster` | `GpuBrainInstance` |
| Neuro | Drawing the cell bodies and nerve fibres of a nervous system | `INervousSystemRenderer` | `NervousSystemRenderer` | UI |
| Neuro | Something whose nervous system can be drawn | `INeuralDisplaySubject` | `Organism` | `NervousSystemRenderer` |
| Organisms | An animal | `IOrganism` | `Organism` | interaction, UI, audio |
| Organisms | An animal with its brain, body and view | `ILivingOrganism` | `Organism` | spawner, organism phases |
| Organisms | Being touched | `ITouchable` | `Organism` | interaction |
| Organisms | Neural populations of an animal | `INeuralSubject` | `Organism` | UI |
| Organisms | Sense readings | `ISensorReport` | `Organism` | UI |
| Organisms | Sound and vibration made | `IAcousticSource` | `Organism` | audio |
| Organisms | All animals | `IOrganismRegistry` | `OrganismSpawner` | interaction, UI, audio |
| Organisms | Adding and removing animals | `IOrganismSpawner` | `OrganismSpawner` | interaction, UI, App |
| Organisms | Bringing an animal a mate | `IMatchmaker` | `Matchmaker` | interaction |
| Organisms | Body, senses and motor program | `IOrganismModel` | `HermaphroditeModel`, `MaleModel`, `FlyModel`, `CionaModel`, `PlatynereisModel` | organism phases |
| Organisms | Where a mate is set down beside an animal | `IPairable` | `HermaphroditeModel`, `MaleModel` | `Matchmaker` |
| Organisms | A worm as whatever meets it finds it: its body, the cue on its cuticle, the flank its belly is on | `IWormBody` | `HermaphroditeModel`, `MaleModel` | `MaleTail`, `WormMechanics`, `WormGround` |
| Organisms | A worm in the step that moves all worms together | `IWormMechanic` | `HermaphroditeModel`, `MaleModel` | `WormMechanics` |
| Organisms | A worm's body as what touches it finds it: where it lies, and that it pushes back | `IWormFrame` | `WormBody` | worm models, `WormMechanics`, `MaleTail`, `WormGround` |
| Organisms | The body as its muscles bend it and its stretch receptors feel it | `IWormPosture` | `WormBody` | worm models, `WormMotor`, `WormGround` |
| Organisms | The body as the mechanics step moves it and lays it down | `IWormMotion` | `WormBody` | worm models |
| Organisms | Stretch receptors and body-wall muscles between a worm's neurons and its joints | `IWormMotor` | `WormMotor` | worm models |
| Organisms | The ground under a worm and what stands in its way | `IWormGround` | `WormGround` | worm models |
| Organisms | Building a worm of either sex | `IWormFactory` | `WormFactory` | `OrganismFactory` |
| Organisms | The ground as a place where eggs lie | `IEggGround` | `WormEggs` | `HermaphroditeModel` |
| Organisms | An animal whose life can be taken days on | `IAged` | `HermaphroditeModel` | `Ageing` |
| Organisms | Letting a day pass for an animal | `IAgeing` | `Ageing` | UI |
| Organisms | A hermaphrodite: a body with a vulva | `IMate` | `HermaphroditeModel` | `MaleTail` |
| Organisms | A male shown the worms around him | `ISuitor` | `MaleModel` | `WormMechanics` |
| Organisms | Senses and muscles of the male tail | `IMaleTail` | `MaleTail` | `MaleModel` |
| Organisms | Visible body | `IOrganismView` | species views | `Organism` |
| Organisms | Poses for the views | `IWormPose`, `IMaleWormPose`, `IFlyPose`, `ICionaPose`, `IPlatynereisPose` | species models | species views |
| Organisms | Population for the phases | `IOrganismPopulation` | `OrganismSpawner` | organism phases |
| Organisms | Building animals | `IOrganismFactory` | `OrganismFactory` | `OrganismSpawner` |
| Organisms | Building their views | `IOrganismViewFactory` | `OrganismViewFactory` | `OrganismFactory` |
| Organisms | Animal materials | `IOrganismMaterials` | `OrganismMaterials` | `OrganismViewFactory` |
| Interaction | Camera | `ICameraRig` | `CameraRig` | UI |
| Interaction | The part of the screen the camera draws into | `IViewport` | `CameraRig` | UI status bar |
| Interaction | Selection and hover | `ISelection` | `Selection` | UI, overlay |
| Interaction | Turning, moving and zooming the view | `ICameraMotion` | `CameraRig` | camera input |
| Interaction | Focus, depth of field and clipping | `ICameraLens` | `CameraLens` | camera rig |
| Interaction | Whether a press belongs to a thing, a tool or the view | `IPointerClaim` | `PointerController` | camera input |
| Interaction | What is under the pointer | `IScenePicker` | `ScenePicker` | pointer controller |
| Interaction | Using the armed tool on it | `IToolUse` | `ToolUse` | pointer controller |
| Interaction | Putting the armed animal down | `IPlacementUse` | `PlacementUse` | pointer controller |
| Interaction | Bringing a mate with one click | `IPairing` | `PlacementUse` | UI |
| Interaction | Taking an animal or a substance out | `IRemoval` | `ToolUse` | UI |
| Interaction | Tools and their settings | `IToolbox` | `Toolbox` | UI, pointer |
| Interaction | Placing animals | `IPlacement` | `Placement` | UI, camera, overlay, pointer |
| Interaction | Placement preview | `IPlacementPreview` | `Placement` | `PointerController` |
| Interaction | Pointer over the interface | `IPointerBlocker` | `UiRoot` | camera, pointer |
| Audio | Sound settings | `ISoundscape` | `Soundscape` | UI |
| Audio | Audio sources | `IAudioSourceFactory` | `AudioSourceFactory` | `Soundscape` |
| UI | Document root | `IUiRoot` | `UiRoot` | `UiLayout` |
| UI | Screen regions | `IUiLayout` | `UiLayout` | presenters |
| UI | Nervous-system view switch | `INeuralView` | `NeuralViewPresenter` | presenters |
| UI | Help screen | `IHelpView` | `HelpPresenter` | presenters |
| UI | The subject panel beside the dock: open or not, closing it | `IDockView` | `DockPresenter` | presenters |
| UI | A page of the dock: animals, food, stimuli, climate | `IDockPage` | `AnimalsPage`, `FoodPage`, `StimuliPage`, `ClimatePage` | `DockPresenter` |

## Data

`tools/connectome` turns the published datasets into `Assets/StreamingAssets/Connectomes/*.cnx`. The container format is
documented at the top of `tools/connectome/lib/connectome.mjs`; `provenance.json` records each source, its credit and
the SHA-256 of every generated file.
