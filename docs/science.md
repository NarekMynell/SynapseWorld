# Science notes

What is taken from data, what is modelled, with which parameters, and what was measured in the running simulator.
Units: millimetres, seconds, millivolts.

## Connectomes

| Species | Cells | Connections | Source |
|---|---|---|---|
| *Caenorhabditis elegans*, adult hermaphrodite | 302 neurons, 95 body-wall muscles | 4,562 chemical pairs, 1,179 gap-junction pairs | Cook et al. 2019 |
| *Caenorhabditis elegans*, adult male | 514 cells: the neurons he shares with her, 93 of his own, body-wall and tail muscles | 5,114 chemical pairs, 1,531 gap-junction pairs | Cook et al. 2019 |
| *Drosophila melanogaster*, adult female brain | 138,639 neurons | 15,091,983 signed pairs | FlyWire v783 (Dorkenwald et al. 2024) as used by Shiu et al. 2024 |
| *Ciona intestinalis*, swimming larva | 223 neurons (CNS and peripheral) | 3,526 pairs | Ryan, Lu & Meinertzhagen 2016 |
| *Platynereis dumerilii*, 3-day larva | 1,626 cells incl. muscles, ciliary bands, glands | 7,578 pairs, 18,409 synapses | Verasztó et al. 2025 |

No synaptic-resolution connectome of an ant brain has been released (the clonal raider ant has a confocal reference
brain, not a wiring diagram), so there is no ant.

**Signs.** *C. elegans*: per connection from Fenyves et al. 2020 (neurotransmitter and receptor expression), then
their transmitter-only prediction, then GABA inhibitory (1,538 connections fall back). One circuit departs from it: the
chemical synapses of the touch receptors ALM, AVM and PLM onto AVA, AVB, AVD, PVC, DVA and PVD are inhibitory (10
connections, 79 synapses). Expression data predicts them excitatory, which makes a touch at the head drive the forward
command; ablations put the anterior touch response through AVD and AVB (Chalfie et al. 1985), and the polarity search of
Wicks, Roehrig & Rankin (1996) calls the chemical synapses of these three cell classes inhibitory. That study fitted
polarities to behaviour, so this is a hypothesis adopted, not a measurement. In the male, connections between the cells
he shares with her take the same signs; his own neurons inhibit where they use GABA (Gendrel et al. 2016) and excite
otherwise.
*Drosophila*: Shiu et al. 2024 (acetylcholine excitatory; GABA and glutamate inhibitory, after Eckstein et al. 2024),
with two corrections from the curated annotations of Schlegel et al. 2024: cells whose transmitter is histamine
(10,591 photoreceptor-class cells; Hardie 1989) and antennal-lobe local neurons not curated as cholinergic or
octopaminergic (383 cells; Wilson & Laurent 2005) are inhibitory. 93,611 connections, 532,350 synapses, change sign.
Before the correction any odour drove about 9,000 cells into saturated firing that outlasted the stimulus.
*Ciona*: by cell type (PR-I glutamatergic, PR-II GABAergic, prRN GABAergic, ACIN glycinergic, MGIN and MN cholinergic;
Kourakis et al. 2019, Bostwick et al. 2020, Nishino et al. 2010); types without a published identity are treated as
excitatory and reported as unknown. *Platynereis*: excitatory (the published phenotypes are cholinergic, glutamatergic,
aminergic or peptidergic; no fast inhibitory transmitter is reported); transmitter phenotypes are kept for display.

**Weights.** *Ciona* contact depth (µm of 60 nm sections) is stored as section counts. Positions of *Ciona* neurons are
schematic (region and side from Ryan et al.); *Platynereis* somata come from the public CATMAID reconstruction (1,422 of
1,626 cells; the rest are placed with their cell class); *C. elegans* positions and neurite arbours from OpenWorm (the
male's own neurons, which have no published coordinates, stand where their ganglion is and are marked as schematic);
*Drosophila* from the FlyWire annotation release.

## Neural models

**Graded network (*C. elegans*)**, Kunert, Shlizerman & Kutz 2014: `C dV/dt = -Gc(V-Ec) - Σ ggap(V-Vj) - Σ gsyn s_j (V-Ej) + I`,
`ds/dt = ar φ(V)(1-s) - ad s`, `φ = 1/(1+exp(-β(V-Vth)))`; C = 1.5 pF, Gc = 10 pS, Ec = −35 mV, 100 pS per junction and
per synapse, Eexc = 0 mV, Einh = −48 mV, ar = 1, ad = 5, β = 0.125 mV⁻¹; Vth is each cell's equilibrium potential.
Gauss-Seidel exponential-Euler steps of 5 ms, exact for input that holds over a step. Ornstein-Uhlenbeck current noise
in every neuron, 2 pA, τ = 0.1 s: the source of spontaneous reversals. The body-wall muscle cells carry none: a muscle
cell is a thousand times the size of a neuron, and its channels average out. With these constants a synapse's activation
moves only between 0 (silent partner), 0.09 (rest) and 0.17 (saturated partner), and cells are tightly coupled by gap
junctions, so a saturated sensory neuron shifts the command neurons by a few per cent of their range. The currents
below are therefore nominal: they were set against what they do to the network, and say so.

**Spiking network (*Drosophila*, *Ciona*, *Platynereis*)**, Shiu et al. 2024: `dv/dt = (v0 - v + g)/τm`, `dg/dt = -g/τs`,
exact between steps; v0 = vreset = −52 mV, vth = −45 mV, τm = 20 ms, τs = 5 ms, refractory 2.2 ms (v and g held, input still
accumulates), delay 1.8 ms, 0.275 mV per synapse; a sensory Poisson event adds 68.75 mV so the receiving neuron fires at the
drive rate, as in the reference model. Receptor cells fire only from their receptors.
The fly runs on the GPU at 0.25 ms steps, one synaptic delay (7 steps) per dispatch. Two things are added to the
reference model, which was only run for a second from rest:

- *Background activity.* Every non-receptor neuron receives excitatory and inhibitory events of equal size at 250 Hz
  each, so the mean stays at rest. The size is 3.5 mV times an arousal level between 0.6 and 1 that follows hunger and
  daylight over 8 s. Below about 3 mV the brain is silent without stimuli; from about 3.3 mV it holds a low level of
  activity (2,800 to 4,000 active cells) from which walking, turning and standing come and go.
- *Spike-frequency adaptation.* Each spike adds 0.3 mV of after-hyperpolarisation that decays over 0.3 s. Without it
  an excited circuit could keep itself firing: see the measurements below.

*Ciona* and *Platynereis* run on the CPU at 1 ms, with background synaptic noise (6 and 4 Hz, 3 mV) and adaptation
(1.5 and 0.5 mV, 0.3 s).

## Senses

| Animal | Organ | Stimulus | Neurons driven |
|---|---|---|---|
| Worm | Amphid | NaCl rise / fall (log, adapting) | ASEL / ASER (Suzuki et al. 2008) |
| | | Diacetyl; isoamyl alcohol, benzaldehyde (removal); 2-nonanone | AWA; AWC (OFF cell); AWB |
| | | Hyperosmolarity, quinine, acid, nose contact; UV/blue light | ASH, ADL; ASJ, ASK, ASH, AWB (LITE-1) |
| | | Warming above Tc − 2 °C (Tc = 20 °C) | AFD |
| | | O₂ above 15 %, CO₂ rise | URX, AQR, PQR; BAG |
| | | Bacterial lawn: its texture, its chemistry | CEP, ADE, PDE (6 pA); ASI, ADF, ASG |
| | | Ascarosides (ascr#3) on the ground: their fall; crowd levels; in the male, their level and change | ASK (OFF cell); ADL; CEM |
| | Male tail | A body under the fan: the cue of its cuticle; pressure; a vulva | ray B neurons; ray A neurons; HOA, HOB, PCA–PCC |
| | Nose | Touch, running into something | ASH, FLP, OLQ, IL1 |
| | Body | Gentle touch front / back half, plate taps; harsh touch | ALM, AVM / PLM, PVM; PVD, FLP |
| | Body | Bend beside each motor neuron (Wen et al. 2012) | DB, VB crawling forward; DA, VA backward |
| Fly | Compound eyes | Looming: expansion of an approaching object | LPLC2, LC4, left and right |
| | Antennae | 14 odorants, glomerular tuning (DoOR 2.0), adapting | ORNs of 54 glomeruli, left and right antenna separately |
| | Tarsi, labellum | Sugar, bitter, water, low and high salt on contact | sugar, bitter, water, salt GRNs |
| | Labellum | Soft wet food being taken up | taste-peg mechanoreceptors |
| | Johnston's organ | Sound 150–300 Hz; wind | JO-A/B; JO-C/E left and right |
| | Bristles | Touch, another animal, a step into a seam | bristle mechanoreceptors |
| | Arista, sacculus | Heat above 25 °C, cold below 20 °C; dry and moist air | hot and cold cells; dry and moist cells |
| Ciona | Ocellus | Directional light; ciliary photoreceptors hyperpolarise, so dimming excites | PR-I, PR-II, PR-III |
| | Otolith | Gravity relative to the body | Ant1, Ant2 |
| | Papillae, epidermis | Touch, contact with solids, water vibration | papilla neurons, ATENs, DCENs |
| Platynereis | Eyes, eyespots | Directional light (rhabdomeric, depolarising) | PRC |
| | Collar receptors | Water vibration, contact | CR neurons |

**Worm mechanoreceptors.** A fully stimulated receptor carries 40 pA, which depolarises it by about 30 mV in this
network, the size of a saturating receptor potential (activity 0.86 to 1.0 from 30 pA up). Gentle touch saturates
early: half of the full answer at a tenth of the touch tool's force. Harsh receptors come in between 0.4 and 0.7 of
it. ASH answers the stronger of noxious chemistry and nose touch, FLP the stronger of nose and harsh touch. Touch
decays over 0.4 s.

**Worm stretch receptors.** The motor neurons that carry the wave get ±8 pA with the bend beside them. This swing moves
the command neurons by 0.0002 of their balance, that is, not at all. While the wave runs forward the B-type neurons also
carry a steady 0.4 pA, which through their gap junctions with AVB holds the forward command up by about 0.011 (0.028 per
pA). It is the one current chosen for its effect on behaviour: see "Worm" below. The male carries 1.2 pA: in his
reconstruction the B-type neurons move the command balance a third as much per pA, and the balance wavers two thirds as
far.

**Fly eyes.** Photoreceptors and most of the optic lobe signal with graded potentials, which a spiking model cannot
carry (Shiu et al. exclude them), so photoreceptors are not driven. Each eye is sampled as 96 facets by ray casts; a
facet's approach rate is closing speed over distance, counted only while it stays on the same object, because an edge
passing through the view when the fly turns is not expansion. Looming cells respond from 12 s⁻¹ and saturate at
60 s⁻¹; a quarter of an eye expanding fast drives LPLC2 and LC4 of that side at 180 Hz (Klapoetke et al. 2017; von
Reyn et al. 2017).

**Fly taste and hunger.** The front tarsi taste wherever they stand; the labellum tastes once the proboscis is out and
touches (the proboscis reaches down until it does, and the fly bows its body for food that lies lower). The taste hairs
of the tarsi weigh 0.6 of the labellum's. Sugar cells fire up to 160 Hz (half at 50 mM); bitter cells also answer salt
above 150 mM (Zhang, Ni & Montell 2013). Hunger rises over 15 minutes and falls while the fly feeds (45 s for a full
meal); it scales the sweet receptors themselves between 0.05 and 1 (Inagaki et al. 2012), which is what ends a meal.
Hunger and daylight also set the arousal level above.

## Bodies and motor programs

**Worm.** 32 joints, 1 mm, crawling on its side; which flank is down is drawn when the animal is set down. The
centreline cannot stretch: the unknowns are the place and heading of the head and the joint angles. Every 1/120 s the
drag on the whole body (resistive force theory: 40 times as much across the body as along it on wet ground, 1.5 times
in water) is balanced against the pull of each joint toward the bend its muscles ask for and against whatever presses
on the body, joint and contact stiffness taken implicitly. Force is counted in the drag across one millimetre of body
moving at 1 mm/s on wet ground. Given a travelling wave to follow, this body crawls at 0.66 – 0.77 of the wave's speed
where the theory for an endless sine wave gives 0.72 – 0.82, keeps its length to 10⁻⁴, and goes nowhere when drag is the
same all round (Edit Mode tests).
*Muscles.* The 95 body-wall muscle cells of the connectome lie in 24 rows from behind the lips to the anus (2 – 92 % of
the length; the tail spike has none and trails). A row asks its joints for a bend of up to 6 per body length, 0.7 of
that at the last row, in proportion to the difference in activity between its dorsal and ventral cells, in full at
0.025, with a time constant of 0.15 s. The difference is counted from its own average over the last 10 s, kept apart
for crawling forward and backward: with every synapse alike the two sides of the reconstruction are not in balance (11
VB against 7 DB, 13 VD against 6 DD), and what balances them in the animal is not known. A joint is held with a
stiffness of 5 × 10⁻⁴ mm⁴/s against the ground's drag in a body of 1 mm, which sets how fast a bend grows under load.
*Rhythm.* The undulation is not prescribed and there is no clock. The motor neurons of the head (RMD) are driven on
one side, 20 pA, until the bend of the neck (3 – 25 % of the body), felt with 0.046 s of its rate of change, passes 3.5
per body length, and then on the other: the relaxation oscillator of Ji et al. (2021), whose switch has two states
here because these model cells have no plateau of their own; a side that cannot reach its bend is given up after
2.5 s. The neck's SMD and the B-type neurons of the cord receive up to 8 pA from the bend of the 0.12 body lengths that
lie ahead of the muscles they end on (found from their neuromuscular junctions), excited by a bend to their own side
(Wen et al. 2012); the receptor gets used to a bend that lasts, down to 0.3 of its answer over 2 s, and where one side
has fewer cells each carries more of the current. Backward, the same holds from the tail forward for the A type, which
in the animal oscillates by itself (Gao et al. 2018). Frequency, wavelength and speed follow from the load and are
measured below.
*Command.* Direction is the *command balance*, the mean activity of AVB and PVC minus that of AVA, AVD and AVE, smoothed
over 0.3 s: the leading command lets its own motor neurons answer the stretch of the body (AVB the B type, Xu et al.
2018; AVA the A type), backward when the balance falls below 0 and forward again above 0.02 (a margin standing in for
the plateau of the backward command neurons). How strongly they answer follows the leading command; dopaminergic lawn
neurons take off up to 65 % (basal slowing, Sawin et al. 2000); muscle tempo has a Q10 of 2. A steady 0.45 pA in the
B-type neurons holds the forward command up through their gap junctions. Nothing scripts a reversal or a turn.
*What it meets.* The tank's walls, stones and stems press on the body where it touches them (each node sweeps for them
ten times a second), a rise of 0.3 mm within a body width stops the leading end, and the ground under a node is looked
for no more than 0.4 mm above it, so a worm stays under a leaf that hangs over it. Worms are moved together in one
step: bodies that touch push on each other with 30 units of force per millimetre of overlap, each giving way by half,
and do not pass through each other. An end of a body that pushes on another with more than 0.04, about half of what a
crawling worm held still pushes with, slips over it and lies across it from then on. The end that runs into something,
the nose crawling forward and the tail backing, feels it in proportion to the push.

**Male worm and mating.** The male is 0.85 mm long and slimmer, with a fan and rays at the tail, and runs on his own
connectome. Nothing tells him which worm is a hermaphrodite: he meets the smell she leaves on the ground and the touch of
her cuticle, and his nervous system does the rest.
*Ascarosides.* Hermaphrodites give off ascr#3, the most potent part of the ascaroside blend that attracts males
(Srinivasan et al. 2008), at 2.2 fmol an hour, the rate of a young adult (55 fmol from 25 worm-hours; Kaplan F et al.
2011). Where it leaves the body is not known, so it is let go along the whole body into the ground under it, where it
spreads as told under Habitat physics. Males give off mostly ascr#10 instead (Izrayelit et al. 2012), which is not
modelled. ASK, in both sexes, is an OFF cell: its calcium falls when ascarosides come and recovers
when they go (Macosko et al. 2009). It is driven by the fall of the log concentration against a level adapted over 5 s,
felt from 10 pM, in the hermaphrodite at 0.3 of the male's strength, since the high NPR-1 activity of the laboratory
strain damps it (Macosko et al. 2009). Males reverse more often on ground that holds ascr#3 evenly, from 1 pM up
(Srinivasan et al. 2008), which an answer that adapts away cannot do: the male's four CEMs carry a held current of
2.5 pA for each e-fold of ascr#3 above 1 pM, besides 25 pA per unit of log contrast against a level adapted over 5 s,
together at most 40 pA. In an intact male some CEMs answer by a fall instead, and which ones is not fixed by the cell;
but the answers grow when synapses are silenced, and a male left with a single CEM is drawn at every concentration
(Narayan et al. 2016). Here each CEM is drawn when the male is made: half answer in the direction given, a quarter in
the opposite one and a quarter not at all, as about half of the recorded cells depolarised and rises were about twice
as common as falls. ADL
answers only from 100 nM, the level of a crowd, and drives the hermaphrodite away; in the male it answers at 0.3
(Jang et al. 2012). The volatile sex pheromone that draws males from afar is made by females and by hermaphrodites that
have run out of their own sperm (Chasnov et al. 2007; Leighton et al. 2014; Wan & Sternberg 2024); the hermaphrodites
set down here are young and carry sperm, so they give off none until they have been aged (see Reproduction).
*Touch.* Each ray holds two neurons. The B type opens to the outside and carries the polycystins LOV-1 and PKD-2
(Barr et al. 2001), without which a male does not respond to a hermaphrodite (Barr & Sternberg 1999); it is driven by the
cue on the cuticle under the fan: 1 on an adult hermaphrodite, 0.1 on a male, as males retain other males only
marginally (Weng et al. 2023). The molecules of the cue are not known, so it is one number per sex. The A type is driven
by pressure: 0.1 while the fan brushes a body, 1 once the muscles that curl the tail ventrally (the diagonal and the
posterior ventral body-wall muscles) press it on, from their mean activity 0.035 until it falls below 0.025. So the
fan is held by the network's own motor output, and the firm wall of a living body keeps going what the cuticle started
(Weng et al. 2023). The hook (HOA, HOB) and the postcloacal sensilla (PCA, PCB, PCC) feel the lips of a vulva, which
only a hermaphrodite has; the spicule neurons feel the opening.
*Output.* The body reads four outputs. PVX and PVY, the interneurons that order him backward when the rays are
touched, add to the shared backward command (Sherlekar et al. 2013). The diagonal muscles and the ventral body-wall
muscles of the tail curl the last 28 % of the body, up to 13 radians per millimetre at three times the activity at which
they press the fan, toward the body it touches: the tail turns its belly, where the fan opens, to that body. The hook
and postcloacal neurons are the brake, from activity 0.2 to a stop at 0.4, without which a male backs past the vulva
(Liu & Sternberg 1995). The protractor muscles push the spicules out between activity 0.085 and 0.14.
*Mechanics.* The curled tail lies against her flank and slides along it as he backs; a pressed fan holds to her cuticle
with 0.5 units of force per millimetre of gap, and lets go under a pull that tows him sideways. Her vulva opens on her
belly at the middle of her body, and the hook feels it only from that side: a male backing along her back passes the
middle, and the curl carries his tail round her head or tail to the other side (Liu & Sternberg 1995; Susoy et al.
2021). Where he has stopped, the hook draws the cloaca onto the vulva; the spicules go in where there is an opening
and lock there (30 per millimetre), and then whoever crawls tows the other. Two times are taken from the literature,
not from the network: sperm reaches her 17 s after the spicules go in, and the pair parts at 90 s, when the spicules
come out (Schindelman et al. 2006); after a mating that delivered sperm he answers neither the smell nor the touch of a
mate for 12 minutes, coming back over that time (LeBoeuf et al. 2014). A male placed with *Add a mate* starts alongside
her, on the ground she stands on, his tail at her neck, as in a mating assay.

**Reproduction.** A hermaphrodite starts as a young adult with about 300 sperm of her own (Ward & Carrel 1979; brood of
327, Hodgkin & Barnes 1991) and uses one for each egg, a male's first once she has mated; a mating is taken to leave
700, with which a brood can reach about a thousand. An oocyte is fertilised every ten minutes while sperm lasts, so her
own is gone on the third day (Leighton et al. 2014). Fertilised eggs wait in the uterus, up to 15, and are drawn in the
body as they are. The vulval muscles are not in her reconstruction: their drive is the activity of HSN, VC4 and VC5 with
0.03 added for every egg beyond nine, since eggs that pile up bring on laying whatever the HSNs do (Collins et al.
2016), and 0.3 of that off food. When the drive passes 0.32 the vulva opens and an egg is laid, no sooner than 5 s
after the last; the neurons alone, by their noise, reach 0.24. Eggs lie where they were laid, 50 by 30 µm. They do not
hatch: hatching takes some ten hours, and no connectome of a whole larva exists to run what would come out. Two to
three days after her last egg was fertilised she gives off the volatile pheromone of hermaphrodites without sperm,
one unit a second into the air field, and stops when she is mated (Leighton et al. 2014); it reaches the male's AWA
through the receptor SRD-1, which she does not make (Wan et al. 2019), counted like diacetyl. Days are too long to wait
for: *A day later* in the inspector takes her life a day on, her sperm used as she would have used it, without the eggs
of that day.

**Fly.** The brain connectome stops at the neck, so the nerve cord is a model: a tripod gait with planted feet and
inverse-kinematic legs, driven only by descending and motor neurons read from the brain.

| Movement | Neurons | Read-out |
|---|---|---|
| Walking forward | DNp09 + DNg100 | starts at 14 Hz, stops at 9 Hz, full speed (24 mm/s) at 45 Hz |
| Turning | DNa02, DNa01, left minus right | 5 and 2 °/s per Hz against a 30 s baseline; pivots on the spot above 120 °/s |
| Walking backward | MDN | from 8 Hz |
| Take-off | giant fibre DNp01 | 40 Hz |
| Antennal grooming | aDN | on at 12 Hz, off at 5 Hz |
| Proboscis | motor neuron MN9 (the read-out validated by Shiu et al.) | out at 20 Hz, back at 8 Hz |

The role of DNg100 as a forward-walking cell follows Sapkal et al. 2024 and is provisional. Flies walk on any surface,
glass included; a footing that turns more than 100° within 2 mm of walking is thinner than the fly's stance, and the
fly walks along it (upward if it was heading across). The water film carries a fly at 0.3 of its traction. A flight is
a hop of 110 mm/s that sinks at 50 mm/s and ends on whatever the body meets. There is no flight steering.

A fly whose footing goes (the thing it stood on is carried away, or ends) falls: 9.81 m/s², no drag, carrying the velocity
it was walking with, righting itself with a time constant of 0.3 s, landing on whatever it meets. Nothing tells it to
take off; what it feels does. The antennae report the air relative to the fly, so its own fall (up to about 1 m/s
after a 50 mm drop) deflects both of them, and the same Johnston's-organ neurons carry gravity (Kamikouchi et al.
2009): a small tonic drive that grows as the body leans away from upright and vanishes in free fall. The giant fibre
opens the wings if it fires during the fall. In a test, a fly on a pebble that was carried away fell a few millimetres in 17 ms, was
startled by the sight of the moving pebble and flew off by its own giant fibre (0.05 s).

**Ciona.** Left and right motor neurons drive the tail; a half-centre oscillator (22 Hz) represents the motor ganglion's
rhythm while its output is high; left-right imbalance steers; the larva rolls while swimming and sinks at rest.

**Platynereis.** Prototroch cells beat unless the network depolarises them (ciliary arrest); left-right differences in
beating steer the helical swimming path; chaetal muscles spread the bristles (startle).

**Contact between animals.** Bodies are chains of spheres (worm 0.04 mm, fly 0.5 mm, larvae 0.09 and 0.2 mm). Where two
meet, each feels a gentle touch (0.3 of the tool's force) at that place on its own body. Flies give way to each other;
worms crawl over one another.

## Habitat physics

Air field on a 7 mm grid: explicit diffusion (odorant diffusivities 5–22 mm²/s), transport by air flow, ventilation
(1.5 air changes per minute), relaxation to the climate set-points, evaporation over water and wet soil. It carries 14
odorants and the worms' volatile pheromone (6 mm²/s, assumed for a small volatile whose molecules are not known). A step
of 0.1 s is spread over the frames until the next: each field advances by the whole step when its turn comes, and an
odorant that is at its ambient level everywhere is passed over until something is let off into it. Light: lamp with
ray-cast shadows from solid objects (the tank glass transmits), 14 % diffuse sky, four bands (365, 450, 525, 630 nm), absorption by seawater. Dissolved substances in
moist substrate spread as Gaussian profiles around each item; standing in or on the pool tastes of its salinity.
Ascarosides left by worms spread by diffusion (5 × 10⁻⁴ mm²/s, a 0.3 kDa molecule in water) sideways over the ground and
down into its 1 mm of water. A fresh trail is as narrow as the worm, a footprint of 0.03 mm in a film of 0.01 mm: each
deposit is followed on its own, its concentration at the surface exact for an instantaneous source on the boundary of a
half-space (Crank 1975), and deposits of like place and age are pooled as they spread, by 0.05, 0.1 and then 0.25 mm.
At 10.6 minutes, when a deposit has spread through the wet layer (πDt = 1 mm²) and 0.8 mm sideways, a 0.5 mm grid with
zero-flux walls takes it over at that spread; the pool takes up what reaches it. Ascarosides are stable molecules;
living soil is taken to remove them over a day, an assumption. Taps
decay over 45 mm and 0.12 s; sound pressure is converted to particle velocity (v = p/ρc). Everything that looks solid
is solid for every animal; grains, sand and moss are a relief map of rounded bumps. Pebbles (260), leaves (110), twigs (12),
and slices of fruit and crystals are rigid bodies (convex hulls, density 2.4 mg/mm³, friction 0.7, bounce 0.05, gravity
9810 mm/s² as one unit is a millimetre). They lie parked where they are until picked up; carried they are out of the
world; let go they fall, land, roll and are parked again once at rest. Drops, pastes and films of bacteria stay where they
are put. Whatever an animal stands on is whatever is there when it looks, so a thing carried from under an animal leaves
it without footing. Moving things do not carry animals along: an animal stays where it was until its footing changes.

## Measured in the running simulator

**Worm.** Shift of the command balance by a saturated receptor class, without noise (measured before the body was
rebuilt): anterior touch −0.035, nose touch −0.034, harsh touch −0.029, ASH and ADL −0.024, posterior touch +0.031; O₂
sensors at 21 % +0.008, lawn texture +0.006, CO₂ −0.007. Crawling forward off food the balance now stands at 0.022 –
0.026 and wavers by 0.011 – 0.013 (standard deviation after the 0.3 s of smoothing); the stretch currents of the motor
circuit account for a third of that wavering. The steady current in the B-type neurons was set again, to 0.45 pA, so
that a touch on the front half still reverses the worm while noise alone does so now and then.

| | Simulator | Animal |
|---|---|---|
| Undulation off food | head swings at 0.30 – 0.38 Hz, wave 0.84 – 1.09 body lengths long, forward at 0.13 – 0.16 mm/s (six worms, 150 s) | 0.30 Hz and 0.65 body lengths on agar (Fang-Yen et al. 2010); about 0.15 – 0.25 mm/s |
| Undulation on the lawn | 0.16 – 0.35 Hz, 0.56 – 1.38 body lengths, forward at 0.07 – 0.16 mm/s (six worms, 150 s) | slower on food (Sawin et al. 2000); about 0.15 mm/s |
| Reversals on the lawn | 1.6 – 5.6 per minute, backward 6 – 25 % of the time (six worms, 150 s) | of the order of 1 – 3 per minute |
| Reversals off food | 5.6 – 7.6 per minute, backward 20 – 35 % (six worms, 150 s) | more than on food (local search, Gray et al. 2005) |
| Male, off food | 1.2 – 3.6 reversals per minute, backward 2 – 8 %, 0.38 – 0.42 Hz, 0.53 – 0.82 body lengths, forward at 0.12 – 0.13 mm/s (five of six males, 150 s; the sixth reversed 14 times a minute) | not compared |
| Gentle touch, front half | backs within 2.5 s in 13 of 16 on the lawn, 14 of 16 off food | most trials (Chalfie et al. 1985) |
| Gentle touch, nose | 8 of 16 on the lawn, 12 of 16 off food | most trials (Kaplan & Horvitz 1993) |
| Gentle touch, tail | backs in 0 of 16 on the lawn, 3 of 16 off food; speeds up in 7 and 8 | speeds up, does not back |
| No touch, same timing | backs in 5 of 16 on the lawn, 6 of 16 off food; speeds up in 5 and 4 | |

The wave comes out longer than the animal's, and the nose answers a touch on the lawn in half of the trials where
the animal answers in most. With the stretch felt over 0.06 body lengths ahead of muscle fields of 0.08, a bend asked
of 9 per body length and the head switching at 4.5, six worms off food crawled with the animal's wave (0.53 – 0.71
body lengths long, 5.7 – 6.2 per body length at mid-body, 0.34 – 0.47 Hz, forward at 0.13 – 0.18 mm/s) and answered
touch as before, but only 2 and 4 of six pairs then mated within 150 s, and a stronger curl of the male's tail did
not mend it: those values were not kept. Touch trials: four worms at a time, 0.3 of the tool's force, a touch only after 2 s of crawling forward; "speeds up" is
15 % above the speed at the touch. Without a touch the worms back and speed up about as often as after a touch on the
tail, so the tail touch's effect is not told apart from chance here. A plate tap excites front and back receptors alike;
their effects nearly cancel here (−0.035 and +0.031), where adult worms mostly back.

**Fly brain.** In the reference model, without background or adaptation: sugar receptors at 100 Hz give MN9 79 Hz,
silent again when they stop; sugar with bitter leaves MN9 silent; bristles at 100 Hz give the grooming neuron 24 Hz;
LPLC2 and LC4 at 100 Hz give the giant fibre 138 and 185 Hz. With background: food odour on both antennae (DM1, DM2,
DM4, VA2 at 80 Hz) raises the forward drive from 10 to 19 Hz.
After-discharge: sugar receptors lit for 2 s on six or seven flies, five times. Without adaptation MN9 went on firing
for more than 5 s in 5 of 30 trials and fired with no sugar underfoot 12.9 % of the time; with adaptation 1 of 35 and
0.2 %; mean forward drive 11.7 and 12.1 Hz.

**Fly behaviour.** A hungry fly released on a 900 mM candy extends its proboscis and fed for 14 s without a break (MN9
20 – 87 Hz, hunger 0.60 → 0.31). Before looming was tied to one object per facet, a fly put on the floor
took off within 1.2 s and flies spent 0 % of their time there; afterwards six flies spent 0 – 23 % of 2.5 minutes on
the floor, 49 – 90 % on walls and plants and up to 29 % under the lid, flew 0 – 1 % of the time, and two of them found
food and fed unaided. Two flies released on one spot both jump away; two worms released across each other both back
off.

With the gravity and air-relative antenna drive added (60 s of simulated time, four flies released on land): 22 – 53 %
of the time on the floor, 21 – 55 % on walls, 1 – 36 % under the lid, no flying and none on water, three fed unaided.
Short run: the shares carry a wide uncertainty and were not compared fly by fly with the figures above.

**Fly feet.** Over 75 s of a fly walking and standing on soil, stones and plants: walking 49 % of the time, standing 24
%, median walking speed 15 mm/s. A standing foot was on average 23 µm from the surface under it, 3.8 % of feet more than
0.25 mm off it, and 7 % of legs were drawn up for want of a foothold.

**Mating.** Six pairs placed with *Add a mate*, at double speed, four runs after the body was rebuilt: 6 of 6 mated
within 110 s (spicules in 4 – 108 s after the pair was set down), 6 of 6 within 150 s (3 – 82 s), 5 of 6 within
121 s (11 – 48 s; the sixth male stood at the vulva) and 5 of 6 within 150 s (4 – 34 s). Where the male starts on her back he does not stop at the middle
and comes round an end of her first, which is what spreads the times. Sperm reaches her 17 s after the spicules go in
and the pair parts 73 s after that, as set; none joined again. A male set down the same way beside another male (three
pairs, 80 s) had his tail on him for 3 – 7 s, did not back along him, and his spicules never came out; in the same run,
beside hermaphrodites, the tail lay on her and he backed along her for all of the 80 s, and one of the three had mated.

**Eggs.** A hermaphrodite on the lawn given a full uterus of 15 eggs laid three in the first 30 s and a fourth within
a minute, and then held 11 for two minutes more, the drive of her vulval muscles peaking at 0.20 – 0.31 against the
0.32 at which the vulva opens; given 13 she laid one in two minutes. While the stretch still acted on the HSNs and the
vulva opened at 0.2, she had laid an egg every 5 s down to six held and then gone on laying by the neurons' noise
alone. Laying at the rate at which eggs are made, one in ten minutes, was not watched over hours.

**Volatile pheromone.** Light-gated current into AWA of eight males (15 pA, 20 s on and 20 s off, 160 s): 7.7
reversals a minute while on against 3.7 while off, the command balance at 0.0135 against 0.0171. With AWA's chemical
synapses silenced the same males reversed 0.3 and 0.5 times a minute: in this network AWA, through its 138 synapses
onto AIZ, drives reversals, where in the animal it suppresses turning. So a male that crawls up the pheromone reverses
more, not less. Four males set down 12 mm from a hermaphrodite aged by six days, which gave off the pheromone (0.0029
units at her and 0.0007 at 12 mm after two minutes), were 10 – 23 mm from her after two minutes, and four beside a young
one 6 – 24 mm: the males are not drawn to her.

**Smell of a mate.** The ascaroside field against the exact solution for 1000 amol let go at one point: at 10 s, 1 and
5 minutes the surface concentration at its centre was 1 – 2 % under it, and 0.3 and 1 mm off within 10 %; after the
grid takes it over at 10.6 minutes, within 9 % (4.5 % at 20 minutes). Light-gated current into the four CEMs of males
(15 pA, 20 s on and 20 s off, 207 s, two males): 14.7 reversals a minute while on against 6.8 while off, forward 63 %
against 91 % of the time; the same into ASK 12.0 against 13.8, into ADL 10.5 against 12.4, sham 10.2 against 11.0. In
a spot retention assay after Srinivasan et al. (2008), 20 fmol of ascr#3 in a drop spread over 2.5 mm, males set down at
its middle and scored within 2.5 mm, five each for 271 s, with each CEM answering in its own direction: 42 s on ascr#3
(30 – 52 s), 31 s on an empty spot (25 – 37 s). With every CEM excited, as in an earlier version, it had been 197 s
against 45 s; Srinivasan et al. found males 6.6 times longer on ascr#3 than on the control region. The figures in the
rest of this paragraph were measured with every CEM excited and before the body was rebuilt, and were not repeated.
Males set down 3 mm from hermaphrodites that had crawled off food for 5 minutes, ten each, for 10 minutes: with
ascarosides none touched her, and they spent on average 20 s within 1 mm of her (two of them 55 and 145 s); with the
ground wiped every frame one touched her, at 349 s, and they spent 4 s. Most males never met her smell: a trail is as
wide as the worm and spreads by a quarter of a millimetre in a minute. Set down 1 mm from her side and heading at her,
after she had crawled a minute, ten each: with ascarosides the head of 2 reached her and no tail touched her (at the
nose up to 583 pM, 10 reversals a minute); wiped, the head of one, whose tail touched her (6.4 reversals a minute).
On the bacterial lawn, five hermaphrodites with a male 3 mm from each, followed for 10 minutes: with ascarosides two
males touched a hermaphrodite and mated, at 134 and 323 s; wiped, three, at 51, 376 and 503 s.

**Loose things.** A 4.4 mm and a 1.2 mm pebble released 30 mm above the soil landed and settled. A fly standing on a
pebble that was carried away fell about 3 mm, landed, and took off 0.05 s later by its giant fibre. Carried and put down
at 252 places over the tank: none ended overlapping another thing, outside the tank or under the soil, none was thrown,
and the hand cost 0.18 ms a frame.

**Solid ground.** Over 4 minutes with 17 animals (8 flies, 4 worms, 5 larvae), checked every frame: no body centre
below the soil or the pool floor (lowest 0.01 mm above it, a worm), none outside the tank, no fly under water.

## Limits

- Neural parameters are uniform across cells, as in the source models; neuromodulation and plasticity are not
  modelled, nor gap junctions in the fly.
- The fly's nerve cord, the direction margin of the worm and the larval effector mechanics are models, not connectome.
  The worm's undulation comes of stretch receptors, muscles and load, but the two-state switch of the head, the
  running average that balances the two sides of its muscles and the gain from muscle cell to bend are set, not
  measured. Body mechanics are reduced (resistive force theory in the plane of the ground, kinematic legs,
  low-Reynolds swimmers); swimming worms have not been measured since the body was rebuilt.
- Smell reaches each antenna separately and raises the fly's drive to walk, but turning toward the stronger side did
  not come out of the brain model: odour on either antenna biased turning the same way (−73 and −49 °/s; one trial
  each). Flies find food by walking onto it and tasting it, not by tracking its smell.
- A fly standing on seawater tastes its salt on its feet and does not leave. Flies see nothing but looming. Gravity
  reaches the brain only through the Johnston's-organ neurons, as a small drive whose effect on where flies walk was not
  measured separately.
- Worms are drawn to no smell here: lighting AWA makes them reverse more, the opposite of the animal, so neither
  diacetyl nor the volatile pheromone of a hermaphrodite without sperm brings them nearer (see above). The signs of a
  third of the chemical synapses are not known, AWA's among them.
- Eggs do not hatch, and a day let pass for a hermaphrodite leaves none of its eggs in the tank. Hermaphrodites with
  sperm do not flee males more than those without.
- Males find hermaphrodites by running into them. Ascarosides hold a male where they are (4.4 times longer on a spot of
  ascr#3) and near her (5 times longer off food), but over 10 minutes they did not make a touch more likely (0 of 10
  against 1 of 10 off food, 2 of 5 against 3 of 5 on the lawn): a trail is as narrow as the worm, and young
  hermaphrodites give off no volatile pheromone. Males are drawn to every concentration, not to a preferred range
  (Narayan et al. 2016), nor kept away by the levels of a crowd. Worm chemotaxis to other odours has not been measured.
- Only the worm mates. The fly brain is the female FlyWire connectome: a male fly would need the male central nervous
  system (its reconstruction is public, but its synapse counts run about 1.6 times the female's for the same cell
  types, so it cannot share her weights) and the senses of courtship (pheromone taste on the legs, the song, the
  tracking of a moving female), which are not in this model. The two larvae are far from maturity. In the worm the two
  times of a mating and the male's pause after it are taken from measurements, not produced by the network, and the
  male's tail muscles are reduced to four read-outs (backing, brake, spicules, pressing the fan). The cue on the cuticle
  is one number per sex because its molecules are unknown. Of the ascarosides only ascr#3 is modelled: not ascr#2,
  ascr#4 and ascr#8 and the synergy of the blend, nor the male's ascr#10 and the hermaphrodite's answer to it.
  How long ascarosides last in soil has not been measured anywhere we found; a day is assumed. Males do not leave
  food to search when no mate is near.
- Worm cells are fitted inside the simulated body: the reconstruction is wider than the body drawn, so cross-body
  positions are scaled to the local radius (82 %).
- On phones the page draws at 0.7 of the resolution and without multisampling, and the interface is enlarged. It has not
  been tried on a real device.
- A third of the worm's chemical connections have no predicted sign and default to excitatory; the touch circuit's
  polarity is adopted from a model fit; the worm's tap response is ambiguous, and its speeding up after a touch on the
  tail is not told apart from chance.
- Background activity, adaptation and the worm's noise and steady stretch current are set against behaviour, as
  stated above; none of them is measured in the animals in these units.

The simulator shows what these wiring diagrams do under these assumptions; it does not replace experiments.

## References

Barr MM & Garcia LR (2006) WormBook · Barr MM & Sternberg PW (1999) Nature 401:386 · Barr MM et al. (2001) Curr Biol
11:1341 · Bezares-Calderón LA et al. (2018) eLife 7:e36262 · Bidaye SS et al. (2014) Science 344:97 · Bostwick M et al.
(2020) Curr Biol 30:600 · Boyle JH, Berri S, Cohen N (2012) Front Comput Neurosci 6:10 · Chalfie M et al. (1985) J Neurosci 5:956 · Chasnov JR
et al. (2007) PNAS 104:6730 · Collins KM et al. (2016) eLife 5:e21126 · Cook SJ et
al. (2019) Nature 571:63 · Crank J (1975) The Mathematics of Diffusion, 2nd edn, Oxford University Press · Dorkenwald S et al. (2024) Nature 634:124 · Eckstein N et al. (2024) Cell 187:2574 · Fang-Yen
C et al. (2010) PNAS 107:20323 · Fenyves BG et al. (2020) PLoS Comput Biol 16:e1007974 · Gendrel M, Atlas EG, Hobert O
(2016) eLife 5:e17686 · Gao S et al. (2018) eLife 7:e29915 · Gray JM, Hill JJ, Bargmann CI (2005) PNAS 102:3184 · Hallem
EA & Carlson JR (2006) Cell 125:143
· Hampel S et al. (2015) eLife 4:e08758 · Hardie RC (1989) Nature 339:704 · Hodgkin J & Barnes TM (1991) Proc R Soc B
246:19 · Inagaki HK et al. (2012) Cell 148:583 · Ji H et al. (2021) eLife 10:e69905 ·
Izrayelit Y et al. (2012) ACS Chem Biol 7:1321 · Jang H et al. (2012) Neuron 75:585 · Kaplan F et al. (2011) PLoS One
6:e17804 · Kaplan JM & Horvitz HR (1993) PNAS 90:2227 · Klapoetke NC et al. (2017) Nature 551:237 · Kourakis MJ et al.
(2019) eLife 8:e44753 · Kunert J, Shlizerman E, Kutz JN (2014) Phys Rev E 89:052805 · LeBoeuf B et al. (2014) eLife
3:e02938 · Leighton DHW et al. (2014) PNAS 111:17905 · Liu KS & Sternberg PW (1995) Neuron 14:79 · Lobato-Rios V et al. (2022) Nat Methods 19:620 · Macosko EZ et
al. (2009) Nature 458:1171 · Münch D & Galizia CG (2016) Sci Rep 6:21841 · Narayan A et al. (2016) PNAS 113:E1392 ·
Nishino A et al. (2010) BMC Neurosci 11:6 · Rayshubskiy A et al. (2020) bioRxiv 2020.04.04.024703 · Ryan K, Lu Z,
Meinertzhagen IA (2016) eLife 5:e16962 · Sapkal N et al. (2024) Nature 634:191 · Sawin ER, Ranganathan R, Horvitz HR
(2000) Neuron 26:619 · Schindelman G et al. (2006) BMC Biol 4:26 · Schlegel P et al. (2024) Nature 634:139 · Sherlekar
AL et al. (2013) PLoS One 8:e60597 · Shiu PK et al. (2024) Nature 634:210 · Srinivasan J et al. (2008) Nature 454:1115 ·
Susoy V et al. (2021) Cell 184:5122 · Suzuki H et al. (2008) Nature 454:114 · Verasztó C et al. (2017) eLife 6:e26000 · Verasztó C et al. (2025) eLife · von
Reyn CR et al. (2017) Neuron 94:1190 · Wan X et al. (2019) EMBO Rep 20:e46288 · Wan X & Sternberg PW (2024) J Vis Exp 210:e67115 · Wang-Chen S et al. (2024) Nat Methods 21:2353 · Wen Q et al. (2012) Neuron 76:750
· Ward S & Carrel JS (1979) Dev Biol 73:304 · Weng JW et al. (2023) Curr Biol 33:3585 · Wicks SR, Roehrig CJ, Rankin CH (1996) J Neurosci 16:4017 · Wilson RI &
Laurent G (2005) J Neurosci 25:9069 · Xu T et al. (2018) PNAS 115:E4493 · Zhang YV, Ni J, Montell C (2013) Science
340:1334.
