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
3. **Neural**: CPU networks integrate; each GPU brain cluster dispatches all fly brains of its connectome together.
4. **Body**: motor programs read motor neurons or descending neurons and move the body.
5. **Mechanics**: bodies that touch settle against each other: all the worms are moved together in one step.
6. **Presentation**: views follow the bodies.

A crowded tank slows down instead of skipping neural steps, and the interface shows the real-time factor it reaches.
Simulated time has a price, the milliseconds of work that a second of it takes: `SimulationPace` keeps account of it and
lets each frame simulate as much as its budget pays for, less when the GPU brains report that they lag
(`ISimulationLoad`).

## The frame in the browser

The web player has one thread: the simulation, the commands that draw the picture and the interface share it. The
browser paces its frames (`requestAnimationFrame`), and no frame rate is asked of Unity there, whose own count would only
compete with that pace.

Most of a frame there is not simulation but drawing: every draw call is several calls through the browser's WebGPU
layer, with a buffer write or three. Two settings follow the lens and keep them down without changing a pixel. Shadows
reach only as far as the lens can tell them apart (`ShadowReach`). Ambient occlusion reaches 0.3 mm and has the whole
scene drawn a second time for its depth and normals; where that reach covers less than two pixels the picture is the
same to the last bit with it and without, so it is asked for only from closer (`CameraLens`).

A screen can have more pixels than its graphics card fills in time: one of high density asks for four times as many. The
browser does not say how long the card works on a frame; it shows in frames that come late although the player had time
to spare. `PictureResolution` then has fewer pixels drawn, down to half along each side, keeps that only if the frames
do come sooner, and tries a finer picture again less and less often while it proves too much. The interface always has
the screen's own resolution.

The player's C++ is compiled for speed with link-time optimisation; the editor keeps that choice outside the versioned
settings, so `WebBuildGuard` refuses a release build without it. Null and bounds checks stay in the player, so that a
fault is an error in the console and not a corrupted heap. The loops whose indices are fixed when their arrays are made
(the steps of the two networks, the worm's body, the grids of the air and of the ascarosides) carry `Il2CppSetOption`
and go without; the rows of a connectome are checked when they are read.

Measured in Chrome on one desktop (1920 x 945, the four starting animals, the whole tank in view, an editor open beside
it), the build of this text against the one before these changes:

| | Before | Now |
|---|---|---|
| Main thread, a frame | 11.7 ms (95 % under 13.3, 99 % under 15.1) | 5.1 ms (6.6, 7.5) |
| Indexed draws and buffer writes in it | 452 and 1,135 | 250 and 539 |
| The processor slowed down to a half | 30.0 ms, 32 frames a second | 15.2 ms, 56 |
| To a quarter | 67.9 ms, 14 frames a second | 40.7 ms, 24 |
| A tank of 97 animals | 27 - 31 ms, 31 - 36 frames a second, 0.05 of real time | 23 ms, 42 - 45, 0.7 |
| Memory of the page's process | 1,244 MB | 794 MB |

On a screen of 3840 x 2160 the picture follows the graphics card: 51 - 57 frames a second, where all the pixels gave 40.
The nervous view of a full tank took the old page to 2.4 GB, and switched off and on three times to 4.4 GB, the most a
page may have; with 68 animals the new one stays at 0.8 GB, and did not grow in ten minutes. Weak laptops and phones were
not measured, only a slowed processor.

A second kind of whole brain is paid for by the graphics card, not by the frame. With a male fly set beside the female
(the same desktop on a day with more running beside the browser, when the build before and the new one both took 10.3
ms a frame with the four starting animals): 10.6 ms and 60 frames a second, 99 % of the frames under 24 ms where they
were under 16; the graphics card fully busy where it was half busy; the page's process 844 MB where it was 785, the
graphics process 996 MB where it was 701. A graphics card that cannot keep up slows the world down, as any load does.

The grains, sand, moss, pebbles and litter (19,158 instances in 52 lots) are drawn from buffers that stay on the
graphics card (`ScatterBatch`): what the shader needs of an instance, its matrices, tint and seed, is sent once, and
again only for one that is moved. The player's own instancing sent every lot anew with every frame, in each pass.

An animal is few draws: a fly's six legs are one mesh whose segments the vertex shader places (`SWParts.hlsl`), the
squirt's tail is bent there too, and the outline of a selected animal goes by the same shape. Animals of one kind share
the wiring and the resting state of their networks (`IGradedWiring`) and, in the nervous view, the places of their cells
and fibres on the graphics card (`INerveAtlas`).

The nervous view shows the brightest point along each line of sight, as a microscope's stack is projected. Added up
instead, a brain of 138,000 cells is a white blot in which no cell can be told from its neighbours.

The ground the animals stand on is the mesh that is drawn, 39,424 triangles 1.25 mm across, and not a coarser one
for collisions: a worm is 0.08 mm thick and a hatchling 0.013, and a collider a quarter as fine would lie up to 0.3 mm
from the drawn ground (21 um on average). It costs 21 ms to cook, once, against 4 ms, and 0.2 us more for a ray.

## The start

A browser makes a graphics pipeline the first time something is drawn with it, and shows no frame until it is made:
1.8 s at the first close look at an animal, 0.4 - 0.7 s at the first eggs. The pipelines the picture needs are written
down in `Assets/_Project/Rendering/Pipelines.graphicsstate`, and `PipelineWarmup` has them made while the tank is
built: the browser does that in a process of its own. How long one takes goes by the length of the shader after
compilation. The noise of the surfaces is therefore written as a loop over folded coordinates (`SWCommon.hlsl`): a
quarter of the text, made three times as fast and no slower to draw. And what is the same in every view, the softest
shadows and the occlusion, is compiled in; as keywords they would have the shader of the ground, the longest, made
twice over.

The rest of the start goes on at the same time, behind the panel. Nothing is drawn until the pipelines are made
(`IViewport.Shown`).

- The connectomes are asked for at once and read for a few milliseconds in a frame (`IConnectomeReading`): on a slow line
  the fly's, 46 MB, arrives after the tank is shown, and the picture does not stand still for it. It comes in ten pieces,
  three at a time, because a browser keeps no file that would fill an eighth of its cache: in one piece it was downloaded
  again with every visit. Its fifteen million connections are packed as they are read, straight from the download, and
  handed to the graphics card (`ISynapseHandover`). Main memory never holds them twice, and afterwards not at all. It is
  the peak that counts, because the memory of a web page grows and never shrinks: the 512 MB it starts with are enough
  now, where it grew to 866.
- The loose things, 187 pebbles, twigs and leaves, lie on the ground and on each other. To let them fall took four to
  seven seconds of every visit, so where they come to rest is written down (`RestingPlaces.asset`, `IKnownRest`), and
  they are laid there. In a tank that has changed they fall again, and the Editor writes their places anew the first time
  it plays.
- The animals come in as soon as the ground stands.

With the files on the same machine the tank is seen 6 - 7 s after a first visit begins (before: 15 - 17 s) and 2 - 2.5 s
after a later one (before: 12 s). On a line of 40 Mbit/s it is seen after 8.5 s, and the fly has its wiring after 12 s.

The page keeps nothing between visits. Unity would open the browser's storage for a player's saves before it starts, and
wait without end where the browser does not answer; the template (`Assets/WebGLTemplates`) gives it an empty folder
instead.

The template also sets the measure of the wheel. The player takes for one notch whatever size a third of the turns it has
seen stay below, which with the many small ones of a trackpad is a few pixels: one swipe took the view from the whole
tank into a blade of grass. The player looks at the first five hundred turns only, so the page sends it as many of 100
pixels before the first of the hand.

What the engine leaves unsaid the page says: that the browser has no graphics card for WebGPU, that it lost the card (a
driver that starts anew; the engine ran on without a picture), that the program has halted. After the last two it offers
to start again. And two things are kept from the engine (6000.7.0f1), because it answers them with a frame drawn at once,
from where it may not wait for the graphics card, and an error window came up over the page: the keys for copying and
cutting, which the page stops, and the care for a phone's keyboard, which `DeviceProfile` turns off and for which every
touch counted.

The build's files are named by their content, so a browser may keep them for good and never mixes those of two builds;
`index.html` names them and is asked for anew at each visit. A connectome keeps its name, so the player asks each time
whether it is still the same. The files are packed with Brotli. `netlify.toml` tells the browser so, and it unpacks them
itself; from a host that does not say it, Unity's loader unpacks them in JavaScript, which takes 1.5 s and 200 MB more.

The list of pipelines goes by the shaders, their keywords, the render states and the vertex layouts. When one of them
changes, write it anew; a pipeline that is missing from it costs one pause, when it is first needed.

1. Build a development player for the web: `unity command build run --target WebGL --output-path Build/WebDev
   --options '["Development"]' --confirm true`.
2. Open it in Chrome and look at everything once: every animal, near and far, on land and in the pool, natural and
   nervous view, selected and followed; every substance and every tool; a pair, their eggs and what hatches; the lamp at
   night; a screen of high density.
3. Press F9. The browser saves `Pipelines.graphicsstate`; put it in the place of the old one.

## Capability map

| Domain | Capability | Interface | Implemented by | Used by |
|---|---|---|---|---|
| Simulation | Simulated time and its pace | `ISimulationClock` | `SimulationClock` | UI |
| Simulation | Pause and speed | `ISimulationControl` | `SimulationClock` | UI |
| Simulation | A system advanced every frame | `ISimulationStep` | habitat fields, organism phases, GPU brains | `SimulationClock` |
| Simulation | Work reporting that it lags | `ISimulationLoad` | `GpuBrains` | `SimulationClock` |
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
| Neuro | The whole brains on the graphics card, whatever connectome each is of | `IGpuBrains` | `GpuBrains` | `NeuralNetworkFactory` |
| Neuro | Every whole-brain network of one connectome on the graphics card | `IGpuBrainCluster` | `GpuBrainCluster` | `GpuBrains` |
| Neuro | Making the cluster of a connectome | `IGpuBrainClusterFactory` | `GpuBrainClusterFactory` | `GpuBrains` |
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
| Organisms | Where a mate is set down beside an animal | `IPairable` | `HermaphroditeModel`, `MaleModel`, `FlyModel` | `Matchmaker` |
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
| Organisms | The body of a fly of a given size: how high it stands, where its brain, antennae, mouth and tail are | `IFlyAnatomy` | `FlyAnatomy` | `FlyModel`, `FlyView` |
| Organisms | The legs of a fly of a given size: their hips, their reach, where the feet rest | `IFlyLegs` | `FlyAnatomy` | `FlyFeet`, `FlyPosture` |
| Organisms | The skeleton of a fly, posed: how each part of the skin has moved | `IFlyPosture` | `FlyPosture` | `FlyView` |
| Organisms | A fly as another fly meets it: what it sees, touches and hears of it | `IFlyBody` | `FlyModel` | `MaleCourtship`, `FemaleMating`, `FlyCompany`, `OrganismContact` |
| Organisms | A female fly as the male that courts her meets her | `IFlyMate` | `FemaleMating` | `MaleCourtship` |
| Organisms | The flies of the tank, for one another | `IFlyCompany` | `FlyCompany` | `MaleCourtship`, `FemaleMating` |
| Organisms | The courtship songs being sung | `IFlySongs` | `FlyCompany` | audio |
| Organisms | The half of a fly that belongs to its sex: what it senses of other flies and does toward them | `IFlyCourtship` | `MaleCourtship`, `FemaleMating` | `FlyModel` |
| Organisms | The food as a place where flies' eggs are laid and lie | `IFlyEggGround` | `FlyEggs` | `FemaleMating` |
| Organisms | Building a fly of either sex | `IFlyFactory` | `FlyFactory` | `OrganismFactory` |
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
