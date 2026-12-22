# Architecture

SynapseWorld is one Unity scene whose `ModularLifetimeScope` (VContainer) runs one installer per domain. Every domain is
its own assembly; dependencies point one way: App → UI → Interaction, Audio → Organisms → Habitat, Neuro → Simulation →
Core. Logic that needs no engine (the connectome container and the CPU neural networks) lives in
`SynapseWorld.Neuro.Logic`, compiled with `noEngineReferences` and tested in Edit Mode.

## Frame

`SimulationClock` advances every `ISimulationStep` in phase order each frame:

1. **Environment**: climate, stimuli, air field (temperature, humidity, 14 odorants and the worms' volatile pheromone),
   light.
2. **Sensing**: each animal converts what its sense organs receive into drive for identified sensory neurons.
3. **Neural**: CPU networks integrate; the GPU brain cluster dispatches all fly brains together.
4. **Body**: motor programs read motor neurons or descending neurons and move the body.
5. **Mechanics**: bodies that touch settle against each other: all the worms are moved together in one step.
6. **Presentation**: views follow the bodies.

When the work exceeds the frame budget, or the GPU brains fall behind (`ISimulationLoad`), the clock slows simulated
time instead of skipping neural steps, and the interface shows the achieved real-time factor.

## The frame in the browser

The web player has one thread: the simulation, the commands that draw the picture and the interface share it. The
browser paces its frames (`requestAnimationFrame`). A frame rate asked of Unity would move the player's loop to a timer
that drifts against the display and drops frames, so on the web none is set.

Most of a frame there is not simulation but drawing: every draw call is several calls through the browser's WebGPU
layer, with a buffer write or three. Two settings follow the lens and keep them down without changing a pixel. Shadows
reach only as far as the lens can tell them apart (`ShadowReach`). Ambient occlusion reaches 0.3 mm and has the whole
scene drawn a second time for its depth and normals; where that reach covers less than two pixels the picture is the
same to the last bit with it and without, so it is asked for only from closer (`CameraLens`).

The player's C++ is compiled for speed with link-time optimisation; the editor keeps that choice outside the versioned
settings, so `WebBuildGuard` refuses a release build without it. Null and bounds checks stay in the player, so that a
fault is an error in the console and not a corrupted heap. The loops whose indices are fixed when their arrays are made
(the steps of the two networks, the worm's body, the grids of the air and of the ascarosides) carry `Il2CppSetOption`
and go without; the rows of a connectome are checked when they are read.

Measured in Chrome on one desktop (1920 x 945, the four starting animals, the whole tank in view): 9.8 ms of the main
thread a frame (95 % of frames under 11.0 ms, 99 % under 12.1) at the display's 60 frames a second, in 480 draw calls
and 1,135 buffer writes. Before these changes: 13.2 ms (95 % under 15.7, 99 % under 18.3), 785 draw calls and 1,744
writes, on a timer that gave 52 - 58 frames a second with a frame late every second. Following a worm at macro
distance, with occlusion and depth of field on: 9.6 ms.

The grains, sand, moss, pebbles and litter (19,158 instances in 52 lots) are drawn from buffers that stay on the
graphics card (`ScatterBatch`): what the shader needs of an instance, its matrices, tint and seed, is sent once, and
again only for one that is moved. The player's own instancing sent every lot anew with every frame, in each pass.

The fly's fifteen million connections are packed where they were read and handed to the graphics card
(`ISynapseHandover`); after that main memory holds none of them, 120 MB less, and 60 MB less at the peak, since no
second copy is made for the packing.

The ground the animals stand on is the mesh that is drawn, 39,424 triangles 1.25 mm across, and not a coarser one
for collisions: a worm is 0.08 mm thick and a hatchling 0.013, and a collider a quarter as fine would lie up to 0.3 mm
from the drawn ground (21 um on average). It costs 21 ms to cook, once, against 4 ms, and 0.2 us more for a ray.

## Capability map

| Domain | Capability | Interface | Implemented by | Used by |
|---|---|---|---|---|
| Simulation | Simulated time and its pace | `ISimulationClock` | `SimulationClock` | UI |
| Simulation | Pause and speed | `ISimulationControl` | `SimulationClock` | UI |
| Simulation | A system advanced every frame | `ISimulationStep` | habitat fields, organism phases, GPU brains | `SimulationClock` |
| Simulation | Work reporting that it lags | `ISimulationLoad` | `GpuBrainCluster` | `SimulationClock` |
| Simulation | How much simulated time a frame can pay for | `ISimulationPace` | `SimulationPace` | `SimulationClock` |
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
| Habitat | Bringing everything to rest before the start | `ISettling` | `HabitatPhysics` | terrarium builder |
| Habitat | How the loose things are known to come to rest | `IKnownRest` | `KnownRest` | habitat physics |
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
| Neuro | Reading a connectome a part at a time, while a browser goes on drawing | `IConnectomeReading` | `ConnectomeFactory` | `ConnectomeLibrary`, tests |
| Neuro | A connectome: cells, synapses, named groups | `IConnectome` | `Connectome` | networks, organisms, renderer |
| Neuro | A connectome that hands its connections to a brain on the graphics card | `ISynapseHandover` | `Connectome` | `GpuBrainCluster`, `NervousSystemRenderer` |
| Neuro | Cell names, classes, sides, transmitters, positions | `ICellTable` | `CellTable` | organisms, renderer, UI |
| Neuro | Synapses per presynaptic cell | `ISynapseMatrix` | `SynapseMatrix` | networks, GPU brain |
| Neuro | Making one animal's GPU brain handle | `IGpuBrainInstanceFactory` | `GpuBrainInstanceFactory` | `GpuBrainCluster` |
| Neuro | Loading connectomes once | `IConnectomeLibrary` | `ConnectomeLibrary` | `OrganismSpawner` |
| Neuro | Creating networks | `INeuralNetworkFactory` | `NeuralNetworkFactory` | `OrganismSpawner` |
| Neuro | The wiring and resting state that the networks of one connectome share | `IGradedWiring` | `GradedWiring` | `GradedNetwork`, `NeuralNetworkFactory` |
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
| Neuro | Where the cells and fibres of a connectome lie, on the graphics card for all its animals | `INerveAtlas` | `NervousSystemRenderer.Atlas` | `NervousSystemRenderer` |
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
| Organisms | Which way a worm goes, by its command neurons | `IWormCommand` | `WormCommand` | worm models |
| Organisms | Stretch receptors and body-wall muscles between a worm's neurons and its joints | `IWormMotor` | `WormMotor` | worm models |
| Organisms | The ground under a worm and what stands in its way | `IWormGround` | `WormGround` | worm models |
| Organisms | Building a worm of either sex | `IWormFactory` | `WormFactory` | `OrganismFactory` |
| Organisms | The ground as a place where eggs lie | `IEggGround` | `WormEggs` | `HermaphroditeModel` |
| Organisms | The eggs on the ground as what hatches from them | `IEggClutch` | `WormEggs` | `WormHatchery` |
| Organisms | A worm's way from the egg to its full length | `ILarvalLife` | `LarvalLife` | worm models |
| Organisms | A worm's body as it grows | `IWormGrowth` | `WormBody` | `LarvalLife` |
| Organisms | An animal whose life can be taken days on | `IAged` | worm models | `Ageing` |
| Organisms | Letting a day pass for an animal | `IAgeing` | `Ageing` | UI |
| Organisms | A hermaphrodite: a body with a vulva | `IMate` | `HermaphroditeModel` | `MaleTail` |
| Organisms | A male shown the worms around him | `ISuitor` | `MaleModel` | `WormMechanics` |
| Organisms | Senses and muscles of the male tail | `IMaleTail` | `MaleTail` | `MaleModel` |
| Organisms | A fly's feet: where they stand, how they step and what they hold on to | `IFlyFeet` | `FlyFeet` | `FlyModel` |
| Organisms | Visible body | `IOrganismView` | species views | `Organism` |
| Organisms | Poses for the views | `IWormPose`, `IMaleWormPose`, `IFlyPose`, `ICionaPose`, `IPlatynereisPose` | species models | species views |
| Organisms | Population for the phases | `IOrganismPopulation` | `OrganismSpawner` | organism phases |
| Organisms | Bringing an animal in as it leaves the egg | `IOrganismNursery` | `OrganismSpawner` | `WormHatchery` |
| Organisms | Building animals | `IOrganismFactory` | `OrganismFactory` | `OrganismSpawner` |
| Organisms | Building their views | `IOrganismViewFactory` | `OrganismViewFactory` | `OrganismFactory` |
| Organisms | Animal materials | `IOrganismMaterials` | `OrganismMaterials` | `OrganismViewFactory` |
| Interaction | Camera | `ICameraRig` | `CameraRig` | UI |
| Interaction | The part of the screen the camera draws into | `IViewport` | `CameraRig` | UI status bar |
| Interaction | Selection and hover | `ISelection` | `Selection` | UI, overlay |
| Interaction | Turning, moving and zooming the view | `ICameraMotion` | `CameraRig` | camera input |
| Interaction | Focus, depth of field, clipping and how far ambient occlusion is asked for | `ICameraLens` | `CameraLens` | camera rig |
| Interaction | How finely the picture is drawn | `IPictureResolution` | `PictureResolution` | `PictureFitting` |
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
| App | Making the pipelines of the picture while the tank is built | `IPipelineWarmup` | `PipelineWarmup` | `AppEntryPoint` |
| UI | Document root | `IUiRoot` | `UiRoot` | `UiLayout` |
| UI | Screen regions | `IUiLayout` | `UiLayout` | presenters |
| UI | Nervous-system view switch | `INeuralView` | `NeuralViewPresenter` | presenters |
| UI | Help screen | `IHelpView` | `HelpPresenter` | presenters |
| UI | The subject panel beside the dock: open or not, closing it | `IDockView` | `DockPresenter` | presenters |
| UI | A page of the dock: animals, food, stimuli, climate | `IDockPage` | `AnimalsPage`, `FoodPage`, `StimuliPage`, `ClimatePage` | `DockPresenter` |

## Data

`tools/connectome` turns the published datasets into `Assets/StreamingAssets/Connectomes/*.cnx`. The container format is
documented at the top of `tools/connectome/lib/connectome.mjs`; `provenance.json` records each source, its credit and
the SHA-256 of every generated container. The fly's comes in ten pieces of up to 5 MB, because a browser keeps no larger
file for the next visit.
