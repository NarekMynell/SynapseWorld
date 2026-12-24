# Science notes

What is taken from data, what is modelled, with which parameters, and what was measured in the running simulator.
Units: millimetres, seconds, millivolts.

## Connectomes

| Species | Cells | Connections | Source |
|---|---|---|---|
| *Caenorhabditis elegans*, adult hermaphrodite | 302 neurons, 95 body-wall muscles | 4,562 chemical pairs, 1,179 gap-junction pairs | Cook et al. 2019 |
| *Caenorhabditis elegans*, adult male | 514 cells: the neurons he shares with her, 93 of his own, body-wall and tail muscles | 5,114 chemical pairs, 1,531 gap-junction pairs | Cook et al. 2019 |
| *Drosophila melanogaster*, adult female brain | 138,639 neurons | 15,091,983 signed pairs, down to a single synapse | FlyWire v783 (Dorkenwald et al. 2024) as used by Shiu et al. 2024 |
| *Drosophila melanogaster*, adult male brain | 142,087 neurons: the brain with its optic lobes, and of the nerve cord the 331 taste cells of the legs that answer a fly's cuticle and the 103 ascending neurons they reach | 4,063,971 signed pairs of 6 synapses or more | Male CNS v1.0 (Berg et al. 2026) |
| *Ciona intestinalis*, swimming larva | 223 neurons (CNS and peripheral) | 3,526 pairs | Ryan, Lu & Meinertzhagen 2016 |
| *Platynereis dumerilii*, 3-day larva | 1,626 cells incl. muscles, ciliary bands, glands | 7,578 pairs, 18,409 synapses | Verasztó et al. 2025 |

No synaptic-resolution connectome of an ant brain has been released (the clonal raider ant has a confocal reference
brain, not a wiring diagram), so there is no ant.

**Signs.** *C. elegans*: per connection from Fenyves et al. 2020 (neurotransmitter and receptor expression), then their
transmitter-only prediction, then GABA inhibitory (1,525 connections fall back). Five things depart from it. The
chemical synapses of the touch receptors ALM, AVM and PLM onto AVA, AVB, AVD, PVC, DVA and PVD are inhibitory (10
connections, 79 synapses). Expression data predicts them excitatory, which makes a touch at the head drive the forward
command; ablations put the anterior touch response through AVD and AVB (Chalfie et al. 1985), and the polarity search of
Wicks, Roehrig & Rankin (1996) calls the chemical synapses of these three cell classes inhibitory. That study fitted
polarities to behaviour, so this is a hypothesis adopted, not a measurement. ASEL, the neuron that answers a rise of
salt, excites AIY and AIA and inhibits AIB, which turns the sign of 4 connections (82 synapses): lit, it activates AIY
and AIA, inhibits AIB and sends worms up a gradient of sodium (Wang L et al. 2017), and its glutamate opens chloride
channels of AIB, where that of ASER, which answers a fall, excites it (Kuramochi & Doi 2019). Expression cannot tell the
two apart and predicts the opposite, with which worms turned back from every rise of salt. AWA has no transmitter in
their table; a reporter of the vesicular acetylcholine transporter is expressed in it (Wang C et al. 2024), so its
synapses take their sign by the same rule, from the receptors of the cell they end on: inhibitory onto AIZ, which
carries only acetylcholine-gated chloride channels, the ones through which AIY inhibits it (Li et al. 2014), and
excitatory onto AIY (4 connections gain a sign). Other glutamate onto AIA is inhibitory (24 connections, 346 synapses):
AIA carries glutamate receptors of both polarities, which leaves the prediction undecided, and glutamate hyperpolarises
it, its glutamatergic sensory inputs holding it down (Dobosiewicz, Liu & Bargmann 2019). Dopamine from one dopaminergic
cell onto another is inhibitory (9 connections, 28 synapses): all of them carry the D2-like receptor DOP-2 (Suo,
Sasagawa & Ishiura 2003), and as excitation a pair of them with little other input, the male's ADEs, kept itself active
for good and slowed him as food does. The eight dopaminergic cells (Sulston, Dew & Brenner 1975) are given their
transmitter, which the table, made for glutamate, acetylcholine and GABA, leaves out. In the male, connections between
the cells he shares with her take the same signs; his own neurons inhibit where they use GABA (Gendrel et al. 2016) and
excite otherwise.
*Drosophila*: Shiu et al. 2024 (acetylcholine excitatory; GABA and glutamate inhibitory, after Eckstein et al. 2024),
with two corrections from the curated annotations of Schlegel et al. 2024: cells whose transmitter is histamine
(10,591 photoreceptor-class cells; Hardie 1989) and antennal-lobe local neurons not curated as cholinergic or
octopaminergic (383 cells; Wilson & Laurent 2005) are inhibitory. 93,611 connections, 532,350 synapses, change sign.
Before the correction any odour drove about 9,000 cells into saturated firing that outlasted the stimulus.
The male's brain is taken from the male CNS connectome (Berg et al. 2026) and signed the same way: a cell's transmitter
is the consensus prediction for it, else that for its type, else what four fifths of its hemilineage use (Lacin et al.
2019), else acetylcholine; GABA, glutamate and histamine inhibit. That reconstruction counts more synapses for the same
connection than FlyWire does: 1.28 times as the median over 3,770 connections between cell types that have as many
cells in both (1.44 weighted by synapses). So a synapse of his is worth 0.275 / 1.28 = 0.215 mV. Only pairs of 6
synapses or more are in, 4.1 of the 21.6 million pairs between these cells, with two thirds of their synapses; the
female's table has every pair. With his weaker pairs in (tried from two synapses on) the neurons of walking were no more
active, and the file would be five times the size. The nerve cord is left out, as for the female, whose connectome ends
at the neck: with it, loops between descending and ascending neurons (DNg33 and serotonergic ascending cells;
interneurons and motor neurons of the abdomen) fired at 200 to 300 Hz for good once anything lit them. Kept of the cord
is the one path courtship cannot do without: the taste cells of the legs that answer the cuticle of a female (ppk25) or
of a male (ppk23), and the ascending neurons they reach, which are given nothing else. Further departures from the
table, each because with fast synapses of one size, which neither fail nor tire, a group of cells kept itself firing
without end:

- Antennal-lobe local neurons inhibit, as in the female (152 cells change sign). The cholinergic types (lLN1_bc,
  lLN2T_b, lLN2T_c, lLN2X03) excite the inhibitory local neurons through chemical synapses and the projection neurons
  through gap junctions, which the reconstruction does not show (Huang et al. 2010; Yaksi & Wilson 2010): only what
  they give other local neurons is kept (168,000 synapses left out). Each makes 2,900 synapses on its like here, 1,350
  in FlyWire, and as fast excitation of full size these kept the lobe firing at 370 Hz by itself.
- The 14 ascending vAB3 cells (AN09B017a–g) are predicted glutamatergic; stimulated, they excite P1 and mAL (Clowney et
  al. 2015). They and the taste cells of the legs excite what they reach (Kallman et al. 2015).
- No cell connects to itself (25 connections).
- Descending neurons meet again in the nerve cord, and the table does not say where a synapse lies. What one type of
  them gives another is kept up to what FlyWire counts between the same two types, times 1.28 (219,000 synapses left
  out): the pair DNg33 has 770 synapses each way here and 55 in FlyWire, and held itself at 170 Hz.
- The cells of a type that give one another more than 84 synapses a cell, more than the adaptation of the model takes
  away, are cut down to what FlyWire counts within the type, times 1.28 (45 types, 84,000 synapses): FR1 has 480 a cell
  here and 80 in FlyWire, and held itself and what it drives at 100 to 140 Hz.
- Two cells that each fire the other with a single spike, which takes 208 synapses, are both cut to half of that (3
  pairs): the two GNG117 cells, with 940 each way, held the motor neuron of the proboscis at 65 Hz for good.

*Ciona*: by cell type (PR-I glutamatergic, PR-II GABAergic, prRN GABAergic, ACIN glycinergic, MGIN and MN cholinergic;
Kourakis et al. 2019, Bostwick et al. 2020, Nishino et al. 2010); types without a published identity are treated as
excitatory and reported as unknown. *Platynereis*: excitatory (the published phenotypes are cholinergic, glutamatergic,
aminergic or peptidergic; no fast inhibitory transmitter is reported); transmitter phenotypes are kept for display.

**Weights.** *Ciona* contact depth (µm of 60 nm sections) is stored as section counts. Positions of *Ciona* neurons are
schematic (region and side from Ryan et al.); *Platynereis* somata come from the public CATMAID reconstruction (1,422 of
1,626 cells; the rest are placed with their cell class); *C. elegans* positions and neurite arbours from OpenWorm (the
male's own neurons, which have no published coordinates, stand where their ganglion is and are marked as schematic);
*Drosophila* from the FlyWire annotation release, the male's from the cell bodies of the male CNS annotations, turned
into the same frame by landmarks; his sensory cells, which have no cell body in the brain, stand where their nerve
enters, and other cells without one among their type.

## Neural models

**Graded network (*C. elegans*)**, Kunert, Shlizerman & Kutz 2014: `C dV/dt = -Gc(V-Ec) - Σ ggap(V-Vj) - Σ gsyn s_j
(V-Ej) + I`, `ds/dt = ar φ(V)(1-s) - ad s`, `φ = 1/(1+exp(-β(V-Vth)))`; C = 1.5 pF, Gc = 10 pS, Ec = −35 mV, 100 pS per
junction and per synapse, Eexc = 0 mV, Einh = −48 mV, ar = 1, ad = 5, β = 0.125 mV⁻¹; Vth is each cell's equilibrium
potential. Gauss-Seidel exponential-Euler steps of 5 ms, exact for input that holds over a step. Ornstein-Uhlenbeck
current noise in every neuron, τ = 0.1 s: the source of spontaneous reversals, and set by how often each sex reverses by
itself, 1 pA in the hermaphrodite and 0.7 pA in the male (at 0.5 pA he hardly ever does). The body-wall muscle cells
carry none: a muscle cell is a thousand times the size of a neuron, and its channels average out. With these constants a
synapse's activation moves only between 0 (silent partner), 0.09 (rest) and 0.17 (saturated partner), and cells are
tightly coupled by gap junctions, so a saturated sensory neuron shifts the command neurons by a few per cent of their
range. The currents below are therefore nominal: they were set against what they do to the network, and say so.

**Spiking network (*Drosophila*, *Ciona*, *Platynereis*)**, Shiu et al. 2024: `dv/dt = (v0 - v + g)/τm`, `dg/dt =
-g/τs`, exact between steps; v0 = vreset = −52 mV, vth = −45 mV, τm = 20 ms, τs = 5 ms, refractory 2.2 ms (v and g held,
input still accumulates), delay 1.8 ms, 0.275 mV per synapse; a sensory Poisson event adds 68.75 mV so the receiving
neuron fires at the drive rate, as in the reference model. Receptor cells fire only from their receptors. The fly runs
on the GPU at 0.25 ms steps, one synaptic delay (7 steps) per dispatch. Two things are added to the reference model,
which was only run for a second from rest:

- *Background activity.* Every non-receptor neuron receives excitatory and inhibitory events of equal size at 250 Hz
  each, so the mean stays at rest. The size is 3.5 mV times an arousal level between 0.6 and 1 that follows hunger and
  daylight over 8 s. Below about 3 mV the brain is silent without stimuli; from about 3.3 mV it holds a low level of
  activity (2,800 to 4,000 active cells) from which walking, turning and standing come and go.
- *Spike-frequency adaptation.* Each spike adds 0.3 mV of after-hyperpolarisation that decays over 0.3 s. Without it
  an excited circuit could keep itself firing: see the measurements below.

The male's brain is a network of its own with the same model, and all flies of a sex are one pass of the graphics card
over one copy of their connectome. His background events are 4.4 mV, and nine tenths of that at the lowest arousal
where hers go down to six tenths: at 3.5 to 3.8 mV his brain is silent without stimuli, at 4.2 mV it holds some 5,000
active cells, and at 4.5 mV loops lit by the background alone kept firing. Her forward neurons are driven by what she
smells and by the weight of her antennae (food odour at 40 Hz: 0 to 14 Hz); his are not, in his network, where the
same odour reaches the neurons of the lateral horn at a third of the rate it does in hers, with or without his weaker
connections (tried down to two synapses a pair). What keeps him walking is the background alone, so it is held in the
narrow band in which his brain works, and the nerve-cord model counts his DNg100 two and a half times: in a male
alone in the tank his forward neurons fire at a median of 2 to 4 Hz, a female's at 10. What his bristles and Johnston's organs feel reaches their receptor cells at
half the rate of hers. At the same rate his
bristle cells drive him harder than hers do her (at 100 Hz: his grooming neuron 63 Hz and his moonwalker neurons 29 Hz;
her grooming neuron 24 Hz in the reference model), and his hearing cells at 100 Hz bring his giant fibre to 35 Hz,
close under the rate of take-off: a male who touched the female he courted flew off. These numbers are set by what he
then does, not measured.

*Ciona* and *Platynereis* run on the CPU at 1 ms, with background synaptic noise (6 and 4 Hz, 3 mV) and adaptation
(1.5 and 0.5 mV, 0.3 s).

## Senses

| Animal | Organ | Stimulus | Neurons driven |
|---|---|---|---|
| Worm | Amphid | NaCl rise / fall (log, adapting) | ASEL / ASER (Suzuki et al. 2008) |
| | | Diacetyl; isoamyl alcohol, benzaldehyde (removal); 2-nonanone | AWA; AWC (OFF cell); AWB |
| | | NaCl above 200 mM, quinine, acid; nose contact; UV/blue light | ASH, ADL; ASH; ASJ, ASK, ASH, AWB (LITE-1) |
| | | Warming above Tc − 2 °C (Tc = 20 °C) | AFD |
| | | O₂ above 15 %, CO₂ rise | URX, AQR, PQR; BAG |
| | | Bacterial lawn: its texture, its chemistry | CEP, ADE, PDE (6 pA); ASI, ADF, ASG |
| | | Ascarosides (ascr#3) on the ground: their fall; crowd levels; in the male, their level and change | ASK (OFF cell); ADL; CEM |
| | | In the male, the volatile pheromone of a hermaphrodite without sperm: its rise; its fall | AWA; AWC (White et al. 2007) |
| | Male tail | A body under the fan: the cue of its cuticle; pressure; a vulva | ray B neurons; ray A neurons; HOA, HOB, PCA–PCC |
| | Nose | Touch, running into something | ASH, FLP, OLQ, IL1 |
| | Body | Gentle touch front / back half, plate taps; harsh touch | ALM, AVM / PLM, PVM; PVD, FLP |
| | Body | Bend a little ahead of the muscles of each motor neuron (Wen et al. 2012); backward, a little behind them | DB, VB; DA, VA |
| | | Bend of the neck; backward, of the tail | SMD, RMD; the rear DA, VA |
| Fly | Compound eyes | Looming: expansion of an approaching object | LPLC2, LC4, left and right |
| | Antennae | 14 odorants, glomerular tuning (DoOR 2.0, Münch & Galizia 2016; Hallem & Carlson 2006), adapting | ORNs of 54 glomeruli, left and right antenna separately |
| | Tarsi, labellum | Sugar, bitter, water, low and high salt on contact | sugar, bitter, water, salt GRNs |
| | Labellum | Soft wet food being taken up | taste-peg mechanoreceptors |
| | Johnston's organ | Sound 150–300 Hz, the song of a male among it; wind | JO-A/B; JO-C/E left and right |
| | Bristles | Touch, another animal, a step into a seam | bristle mechanoreceptors |
| | Arista, sacculus | Heat above 25 °C, cold below 20 °C; dry and moist air | hot and cold cells; dry and moist cells |
| | Eyes of the male | Another fly: how large it is to the eye, on which side, whether it moves | LC10a left and right; LC9 left and right for a fly ahead |
| | Forelegs of the male | The cuticle of a fly they touch: a female's, a male's | ppk25 cells and ppk23 cells of that leg |
| | Uterus of the female | Virgin or mated | SAG, the ascending neurons AN_SMP_2 |
| | Ovary of the female | An egg ready to be laid | oviEN (SMP550) |
| Ciona | Ocellus | Directional light; ciliary photoreceptors hyperpolarise, so dimming excites | PR-I, PR-II, PR-III |
| | Otolith | Gravity relative to the body | Ant1, Ant2 |
| | Papillae, epidermis | Touch, contact with solids, water vibration | papilla neurons, ATENs, DCENs |
| Platynereis | Eyes, eyespots | Directional light (rhabdomeric, depolarising) | PRC |
| | Collar receptors | Water vibration, contact | CR neurons |

**Worm mechanoreceptors.** A fully stimulated receptor carries 40 pA, which depolarises it by about 30 mV in this
network, the size of a saturating receptor potential (activity 0.86 to 1.0 from 30 pA up). Gentle touch saturates
early: half of the full answer at a tenth of the touch tool's force. Harsh receptors come in between 0.4 and 0.7 of
it. ASH answers the stronger of noxious chemistry and nose touch, FLP the stronger of nose and harsh touch. Touch
decays over 1 s.

**Worm stretch receptors.** The B-type neurons get up to 8 pA from the bend a little ahead of their muscles while the
wave runs forward, the A-type neurons up to 16 pA from the bend a little behind theirs while it runs backward; the neck
and, backward, the tail switch theirs between 20 pA on one side and on the other (see "Worm" under Bodies). Crawling
forward the B type also carries a steady current, which through its gap junctions with AVB holds the forward command up:
0.45 pA in the hermaphrodite (0.028 of the command balance per pA), 0.75 pA in the male, in whose reconstruction these
neurons move the balance a third as much per pA (0.010) and the balance wavers half as far. It is the one current chosen
for its effect on behaviour: with it a worm reverses by itself about as often as the animal, and a touch on the front
half still turns it back.

**Worm taste.** ASEL answers a rise and ASER a fall of the logarithm of the salt at the nose (counted from 1 mM) against
a level they get used to over 4 s, 30 pA for each e-fold. Worms climb a gradient of salt between 0.1 and 200 mM and
avoid more (Hukema et al. 2006): above 200 mM ASH and ADL come in, with the full 40 pA at the 600 mM of the pool's
seawater. Quinine (in full at 5 mM; ASH is the principal neuron, Hilliard et al. 2004) and acid reach the same two. What
stays is got used to over 40 s, as ASH does in the animal (Hilliard et al. 2005; how fast is set here): without that a
worm that has come to lie in the pool would back for ever.

**Worm light sense.** LITE-1 answers ultraviolet, and blue light with a seventh of the power. A tenth of the answer and
the whole of it lie fifteen-fold apart in strength (Edwards et al. 2008); here half of it comes at 50 W/m² of
ultraviolet, so that daylight is hardly felt and a lamp held on the worm is. It does not fade while the light stays on:
12 pA into ASJ, ASK, ASH and AWB. A cell that answers several things is given their currents together.

**Worm olfaction.** AWA and AWC are driven by the change of the logarithm of their odour against a level they get used
to over 20 s: turning stays held down for some 20 s after diacetyl rises (Larsch et al. 2015), and AWC stays active as
long after its odour is taken away (Chalasani et al. 2007). AWA answers a rise, AWC a fall, each with up to 25 pA, and
the current saturates at a change of 0.15 (86 % of it at twice that): AWA with AIA answers a small rise nearly as much
as a large one (Larsch et al. 2015), and the cells of this network do not amplify, so the receptor current is made to.
What is let off into the air goes to the eight cells of the air field around its source, each by its share, so that a
source that moves does not jump from cell to cell, and a thing gives off its odours over the whole of its surface, at
up to 32 places spread over its disc: the air over a lawn 28 mm across smells nearly the same from edge to edge.

**Fly eyes.** Photoreceptors and most of the optic lobe signal with graded potentials, which a spiking model cannot
carry (Shiu et al. exclude them), so photoreceptors are not driven. Each eye is sampled as 96 facets by ray casts; a
facet's approach rate is closing speed over distance, counted only while it stays on the same object, because an edge
passing through the view when the fly turns is not expansion. Looming cells respond from 12 s⁻¹ and saturate at
60 s⁻¹; a quarter of an eye expanding fast drives LPLC2 and LC4 of that side at 180 Hz (Klapoetke et al. 2017; von
Reyn et al. 2017). What closes in at less than 50 mm/s, as fast as two flies walk toward each other, is not looming:
without that a fly took off from every fly that walked up to it.

**Fly taste and hunger.** The front tarsi taste wherever they stand; the labellum tastes once the proboscis is out and
touches (the proboscis reaches down until it does, and the fly bows its body for food that lies lower). The taste hairs
of the tarsi weigh 0.6 of the labellum's. Sugar cells fire up to 160 Hz (half at 50 mM); bitter cells also answer salt
above 150 mM (Zhang, Ni & Montell 2013). Hunger rises over 15 minutes and falls while the fly feeds (45 s for a full
meal); it scales the sweet receptors themselves between 0.05 and 1 (Inagaki et al. 2012), which is what ends a meal. The
taste pegs are scaled the same way: at full strength they alone kept MN9 at 47 Hz and a fed fly feeding. Sugar taken up
stills hunger wherever it lies, on a thing or spread on the ground. Hunger and daylight also set the arousal level
above.

**Fly courtship: what is written into the brain.** A male sees another fly within 40 mm. How well: by the angle its body
covers, not at all under 2.5° and in full from 5.5° (the eye has a facet every 5° or so: a fly's length covers one at 30
mm and two at 15 mm), by as much of the way to it as lies in the plane he turns and walks in when it stands above or
below him, and by its movement across his eye, in full from 15° a second and for 1.5 s after, at 0.8 of that for a fly
that stands. Each eye has its own side up to 150° and 15° across the middle. That drives the small-object cells LC10a of
the eye at up to 200 Hz (Ribeiro et al. 2018), in full when he is aroused and at 0.4 of that when he is not, since
arousal raises the gain of these cells (Hindmarsh Sten et al. 2021; the share is set here), and, for a fly within 40 to 80° of straight ahead and not nearer than 1 to
2 mm, LC9 at up to 100 Hz: LC9 is the main visual input of DNp09, the descending neuron without which a male does not
pursue a female (Bidaye et al. 2020). What LC9 answers is not established; it is given the same as LC10a. He looks at
the abdomen of the other fly, 0.6 of the way from its middle to its tip. A foreleg touches a body that comes within 0.75
mm of the underside of his head, and the taste cells of that leg that answer a female's cuticle (ppk25) or a male's
(ppk23) fire at 100 Hz (Thistle et al. 2012; Kallman et al. 2015).

One link is not left to the network. In the animal tapping a female activates P1 and tapping a male does not (Clowney
et al. 2015; Kallman et al. 2015). P1 does not stay active by itself, but it sets off a persistent state in which what
the male senses of a female goes on arousing him (Hoopfer et al. 2015; Jung et al. 2020), and a male in that state
follows and courts what he only sees move (Kohatsu & Yamamoto 2015). In this network the taste path gives the
inhibitory mAL neurons 11,000 to 12,800 synapses and P1 1,070, and P1 stays silent. So both are kept outside the
network. Courtship arousal rises over 3 s while a foreleg tastes a female and falls in 0.5 s at the taste of a male;
the state it sets off fades over 90 s (set here), and while it lasts arousal follows, within 4 s, how well he sees a
fly. So he goes on courting a female who walks ahead of him, falls silent when she is out of sight, and takes it up
again if she comes back in time. Times his drive to mate (1; 0.6 of what it was after a copulation, back over two
days; Zhang et al. 2016) arousal is written into the 148 cells of P1 at up to 25 Hz. Song, turning to her and the rest
follow from P1 through the network.

A singing male moves the air at the antennae of the flies around him: the near field of a dipole, 0.3 mm/s within 2 mm
of him and falling with the cube of the distance (Bennet-Clark 1971), at 220 Hz in pulse song and 150 Hz in sine song
(Arthur et al. 2013; Clemens et al. 2018). It reaches the hearing cells of Johnston's organ like any sound. At ten
times that speed a female's giant fibre fired at 30 Hz and she took off from the singer.

The song is also written into the female's vpoEN, the auditory neurons that are tuned to the song of her species and
excite vpoDN (Wang K et al. 2021): pulse song at 80 Hz, in full from the loudness of a male who sings at the end of
her abdomen, 4 mm from her antennae, and not at all beyond 6 mm, and sine song at 0.4 of that (assumed: the tuning is
published as curves, not as rates). The second
link that is not left to the network: driven at 100 Hz, the hearing cells of her antennae leave vpoEN silent (its
strongest excitatory input fires at 1.5 Hz). What tunes vpoEN is not in a network of synapses of one size, nor are
the electrical synapses by which those hearing cells reach the brain.

In the female the SAG neurons fire at 40 Hz while she is a virgin and are silent for a week after she has been
inseminated (the sex peptide; Feng et al. 2014; Liu & Kubli 2003). An egg ready to be laid drives oviEN at 60 Hz (Wang
F et al. 2020a); what tells her brain of an egg is not known. Eggs become ready at a set pace: one every 20 minutes
once she is mated, the first ten minutes after, and one every 8 hours in a virgin.

## Bodies and motor programs

**Worm.** 32 joints, 1 mm long and 0.086 mm wide at its middle, crawling on its side; which flank is down is drawn when
the animal is set down. The head narrows over a quarter of the length to lips a third as wide as the body, and the
tail is drawn out to a spike (outline after light micrographs of the adult hermaphrodite). The
centreline cannot stretch: the unknowns are the place and heading of the head and the joint angles. Every 1/120 s the
drag on the whole body (resistive force theory: 40 times as much across the body as along it on wet ground, 1.5 times in
water; Berri et al. 2009; Boyle, Berri & Cohen 2012) is balanced against the pull of each joint toward the bend its
muscles ask for and against whatever presses on the body, joint and contact stiffness taken implicitly. Force is counted
in the drag across one millimetre of body moving at 1 mm/s on wet ground. Given a travelling wave to follow, this body
crawls at 0.66 – 0.77 of the wave's speed where the theory for an endless sine wave gives 0.72 – 0.82, keeps its length
to 10⁻⁴, and goes nowhere when drag is the same all round (Edit Mode tests).
*Muscles.* The 95 body-wall muscle cells of the connectome lie in 24 rows from behind the lips to the anus (2 – 92 % of
the length; the tail spike has none and trails). A row asks its joints for a bend of up to 10.5 per body length, 0.7 of
that at the last row, by where the difference in activity between its dorsal and ventral cells stands between the two
ends it has lately swung between (each end follows it outward in 0.5 s and back in 5 s, and half the way between them
counts as at least 0.004), with a time constant of 0.15 s. The ends are kept apart for crawling forward and backward:
with every synapse alike the two sides of the reconstruction are not in balance (11 VB against 7 DB, 13 VD against 6
DD), some rows get several times the input of others, and what evens this out in the animal is not known. A joint is
held with a stiffness of 4.5 × 10⁻⁴ mm⁴/s against the ground's drag in a body of 1 mm, which sets how fast a bend grows
under load.
*Rhythm.* The undulation is not prescribed and there is no clock. The motor neurons of the neck (SMD, RMD) are driven on
one side, 20 pA, until the bend of the neck (3 – 25 % of the body), felt with 0.046 s of its rate of change, passes 7
per body length, and then on the other: the relaxation oscillator of Ji et al. (2021), whose switch has two states here
because these model cells have no plateau of their own; a side that cannot reach its bend is given up after 2.5 s. The
B-type neurons of the cord receive up to 8 pA from the bend 0.08 body lengths ahead of the muscles they end on (found
from their neuromuscular junctions; the muscles of one cell are taken to reach 0.04 either way), in full from 1.8 per
body length, excited by a bend to their own side (Wen et al. 2012); the receptor gets used to a bend that lasts, down to
0.3 of its answer over 2 s, and where one side has fewer cells each carries more of the current. Backward the wave
starts at the tail, whose A-type neurons in the animal oscillate by themselves (Gao et al. 2018): those behind 0.6 of
the body are switched from side to side as the head is, by the bend of the tail (70 – 92 %) counted from its average
over 3 s, at 3 per body length or after 0.9 s, and those further forward answer the bend 0.12 body lengths behind their
muscles with up to 16 pA. The whole circuit runs 0.65 times as fast on the ground as in water: touch receptors hold the
rhythm back in the animal (Korta et al. 2007), but how much was set here, so that adults bend as often as the animals do
off food (Sawin, Ranganathan & Horvitz 2000) and on it (Mowrey, Bennett & Portman 2014); for the same reason the male's
runs 1.5 times as fast as hers. Muscle tempo has a Q10 of 2. The dopamine of the neurons that feel a lawn takes up to 35
% off (basal slowing: a well-fed worm bends about a third less often on food; Sawin et al. 2000). Frequency, wavelength
and speed follow from all of this and the load, and are measured below.
*Command.* Direction is the *command balance*, the mean activity of AVB and PVC minus that of AVA, AVD and AVE, smoothed
over 0.3 s: the leading command lets its own motor neurons answer the stretch of the body (AVB the B type, Xu et al.
2018; AVA the A type), backward when the balance falls below 0 and forward again above a margin that stands in for the
plateau of the backward command neurons: 0.02 when the worm begins to back, less by 0.004 every second, never under
0.004. The first interneurons of the amphid senses have a say in it: in the animal AIB brings reversals on and AIY and
AIA hold them down (Gray, Hill & Bargmann 2005; Larsch et al. 2015), but through the cells between them and the command
neurons nothing of it arrives in this network (a saturated AWC moves the command balance by 0.001). So the activity of
AIA and AIY less that of AIB, taken over 1 s and counted from its level in a worm crawling off food with nothing to
smell (−0.016; 0 in the male), leans on the balance where a reversal is to begin, with a weight of 0.25 (0.12 in the
male, in whose reconstruction these cells waver twice as far) and never by more than 0.01 either way, about as far as
her balance wavers by itself: a smell that rises or falls makes reversals rarer or more frequent, as worms prolong their
runs up a gradient and turn more often down it (Pierce-Shimomura, Morse & Lockery 1999). Of a lean toward running no
more than 0.005 holds a reversal back, so that a touch is answered on a lawn as well, and after a reversal the lean
comes back over 2 s. How long the worm then backs is left to the command neurons.
The same three classes say how much of a deep turn follows: in the animal a reversal is often followed by an omega turn,
the head going far to the belly, which RIV gives its side and SMD its depth, and AIB brings it on while AIY holds it
down (Gray et al. 2005). RIV and SMD do not answer the end of backing in this network, so the turn is given: when
backing ends the head's first swing goes to the belly and is held for up to 2.5 s instead of until the neck has bent,
for longer the longer the worm backed (none after less than 0.5 s, all of it from 2.5 s) and the further the three
classes lean toward reversing (0.8 of it with nothing to smell, all of it from a lean of 0.003, a tenth at the other
bound). They also set how far the head swings: AIY steers the gradual turns of the animal (Kocabas et al. 2012), with
which it bends its way toward salt (Iino & Yoshida 2009), so the bend that switches the head is up to 0.45 shallower
while they lean toward running more than they have over the last 20 s, and up to as much deeper while they lean toward
it less. Nothing scripts a reversal; the turn after one, and the say of AIA, AIY and AIB, are given by the model.
*What it meets.* The tank's walls, stones and stems press on the body where it touches them (each node sweeps for them
ten times a second), a rise of 0.3 mm within a body width stops the leading end, and the ground under a node is looked
for no more than 0.4 mm above it, so a worm stays under a leaf that hangs over it. Worms are moved together in one step:
bodies that touch push on each other with 30 units of force per millimetre of overlap, each giving way by half, and do
not pass through each other. An end of a body that pushes on another with more than 0.04 slips over it and lies across
it from then on. The end that runs into something, the nose crawling forward and the tail backing, feels it in
proportion to the push. Over the pool a worm sinks at 0.4 mm/s, as a slender rod of its girth and of 1.074 g/cm³ (Reina
et al. 2013) does in seawater of 1.025, and swims along the bottom. The drag on it, and the pace of its circuit, go from
those of wet ground to those of water by the share of its body that is under.

**Male worm and mating.** The male is 0.85 mm long and slimmer, with a fan and rays at the tail, and runs on his own
connectome. Nothing tells him which worm is a hermaphrodite: he meets the smell she leaves on the ground and the touch
of her cuticle, and his nervous system does the rest.
*Ascarosides.* Hermaphrodites give off ascr#3, the most potent part of the ascaroside blend that attracts males
(Srinivasan et al. 2008), at 2.2 fmol an hour, the rate of a young adult (55 fmol from 25 worm-hours; Kaplan F et al.
2011). Where it leaves the body is not known, so it is let go along the whole body into the ground under it, where it
spreads as told under Habitat physics. Males give off mostly ascr#10 instead (Izrayelit et al. 2012), which is not
modelled. ASK, in both sexes, is an OFF cell: its calcium falls when ascarosides come and recovers
when they go (Macosko et al. 2009). It is driven by the fall of the log concentration against a level adapted over 5 s,
felt from 10 pM, in the hermaphrodite at a tenth of the male's strength, since the high NPR-1 activity of the laboratory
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
*Touch.* Each ray holds two neurons. The B type opens to the outside and carries the polycystins LOV-1 and PKD-2 (Barr
et al. 2001), without which a male does not respond to a hermaphrodite (Barr & Sternberg 1999); it is driven by the cue
on the cuticle under the fan: 1 on an adult hermaphrodite, 0.1 on a male, as males retain other males only marginally
(Weng et al. 2023). The molecules of the cue are not known, so it is one number per sex. The A type is driven by
pressure: 0.1 while the fan brushes a body, 1 once the muscles that curl the tail ventrally (the diagonal and the
posterior ventral body-wall muscles) press it on, from their mean activity 0.035 until it falls below 0.025. So the fan
is held by the network's own motor output, and the firm wall of a living body keeps going what the cuticle started (Weng
et al. 2023). The hook (HOA, HOB) and the postcloacal sensilla (PCA, PCB, PCC) feel the lips of a vulva, which only a
hermaphrodite has; the spicule neurons feel the opening.
*Output.* The body reads four outputs. PVX and PVY, the interneurons that order him backward when the rays are
touched, add to the shared backward command (Sherlekar et al. 2013). The diagonal muscles and the ventral body-wall
muscles of the tail curl the last 28 % of the body, up to 13 radians per millimetre at three times the activity at which
they press the fan, toward the body it touches: the tail turns its belly, where the fan opens, to that body. The hook
and postcloacal neurons are the brake, from activity 0.2 to a stop at 0.4, without which a male backs past the vulva
(Liu & Sternberg 1995). The protractor muscles push the spicules out between activity 0.085 and 0.14.
*Mechanics.* The curled tail lies against her flank and slides along it as he backs; a pressed fan holds to her cuticle
with 1.5 units of force per millimetre of gap, and lets go under a pull that tows him sideways. Her vulva opens on her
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
2016), and 0.3 of that off food. When the drive passes 0.25 the vulva opens and an egg is laid, no sooner than 5 s after
the last. The neurons alone, by their noise, reach 0.14, and with a full uterus off food 0.2; the threshold is set so
that on a lawn she lays as often as she makes an egg. Eggs lie where they were laid, 50 by 30 µm, and hatch 13.2 hours
after they were fertilised at 20 °C, the time in the uterus included (from 150 minutes there and nine hours on the
ground at 22 °C; the pace of a worm's whole life follows the air temperature set for the tank by the Q10 of 2 that its
muscle has here). What hatches is a larva of the first stage, a quarter of the adult's length and a sixth of its girth,
where the egg lay: a hermaphrodite, or a male for one egg in five hundred of those her own sperm fathered and for half
of those a male's did (Hodgkin, Horvitz & Brenner 1979). It grows only where it feeds, as a larva that hatches without
food stays as it hatched (Baugh 2013): through four stages of 13.8, 9.2, 9.2 and 11.5 hours at 20 °C to its last moult,
250, 370, 500, 635 and 920 µm long at their ends, and to its full length 9.2 hours later, when her first oocyte comes
(stage times and lengths of the life cycle at 22 °C as drawn up in WormAtlas, after Byerly, Cassada & Russell 1976). No
connectome of a whole larva has been published, so a larva senses and crawls on the adult's nervous system, its muscles
asking for the same bends in a smaller body; it carries no cue on its cuticle, has no vulva, lays no ascarosides, and a
larval male has neither his CEMs nor his tail yet. At her last moult a hermaphrodite has her 300 sperm. The tank holds
at most 30 hermaphrodites and 10 males; an egg that is due while it is full waits. Two to three days after her last egg
was fertilised she gives off the volatile pheromone of hermaphrodites without sperm, one unit a second into the air
field, and stops when she is mated (Leighton et al. 2014); it reaches the male's AWA through the receptor SRD-1, which
she does not make (Wan et al. 2019), counted like diacetyl. Days are too long to wait for: *A day later* in the
inspector lets a day at 20 °C pass for one animal. A larva grows by it where it feeds. A hermaphrodite uses her sperm as
she would have, the eggs she had laid before grow a day older, and those she held and those of that day are put down
within 3 mm of where she is, each as old as it would be, so that those of its first eleven hours hatch at once; the nine
youngest stay in her.

**Fly.** The brain connectome stops at the neck, so the nerve cord is a model: a tripod gait with planted feet and
inverse-kinematic legs, driven only by descending and motor neurons read from the brain, in the manner of NeuroMechFly
(Lobato-Rios et al. 2022; Wang-Chen et al. 2024).

| Movement | Neurons | Read-out |
|---|---|---|
| Walking forward | DNp09 + DNg100 (in the male 2.5 times DNg100) | starts at 14 Hz, stops at 9 Hz, full speed (24 mm/s) at 45 Hz; with a mate on her 3.2 times those rates, and twice for a virgin at whose body a male sings |
| Turning | DNa02, DNa01, left minus right (Rayshubskiy et al. 2025) | 5 and 2 °/s per Hz against a 30 s baseline; pivots on the spot above 120 °/s |
| Walking backward | MDN (Bidaye et al. 2014) | from 8 Hz |
| Take-off | giant fibre DNp01 | 40 Hz |
| Antennal grooming | aDN (Hampel et al. 2015) | on at 12 Hz, off at 5 Hz |
| Proboscis | motor neuron MN9 (the read-out validated by Shiu et al.) | out at 20 Hz, back at 8 Hz |
| Song, male | pIP10; pMP2 (von Philipsborn et al. 2011; Shiozaki et al. 2024) | sings while pIP10 is above 30 Hz, and on down to 18 Hz; in pulses while pMP2 is above 10 Hz, else sine song; the wing of the side DNa02 turns him to is out |
| Licking, bending the abdomen under, reaching with the forelegs, male | aSP22 (McKellar et al. 2019) | from 3, 4.5 and 6 Hz taken over 1 s, at a fly within twice the reach of his forelegs |
| Opening the vaginal plates, female | vpoDN (Wang K et al. 2021) | open while above 18.5 Hz, taken over 40 s from a virgin's rate without song, since a female goes by the song of the last tens of seconds (Clemens et al. 2015): a virgin's fires at 14 Hz, and at up to 27 Hz with a male singing beside her |
| Pushing the ovipositor out, female | DNp13 (Wang F et al. 2020b; Mezzera et al. 2020) | from 10 Hz, which the song brings about in a virgin as in a mated female; it goes back in when she opens |
| Laying an egg, female | oviDN (Wang F et al. 2020a) | from 3 Hz, with an egg ready and soft sweet ground under the abdomen |

The role of DNg100 as a forward-walking cell follows Sapkal et al. 2024 and is provisional. Flies walk on any surface,
glass included; a footing that turns more than 100° within 2 mm of walking is thinner than the fly's stance, and the
fly walks along it (upward if it was heading across). The water film carries a fly at 0.3 of its traction. A flight is
a hop of 110 mm/s that sinks at 50 mm/s and ends on whatever the body meets. There is no flight steering.

The edge of a blade or the rim of a leaf that passes up to 0.6 mm beside the middle of the body is still held by the
feet. A foot comes down at its own place or, where that lies past the edge, at the nearest hold further in, so on a
blade narrower than its stance a fly clasps the blade: its feet draw the body over the middle of what they hold (time
constant 0.15 s) and, while it stands, turn it lengthwise (0.3 s). A foot of a standing fly that its body has left 0.45
mm behind makes a step of 80 ms, three feet at a time at most. At the tip of a blade the fly goes on round it, onto the
other side. These are the mechanics of its legs, with times set by hand; whether it walks and where it turns stays with
the brain.

A fly whose footing goes (the thing it stood on is carried away, or ends) falls: 9.81 m/s², no drag, carrying the
velocity it was walking with, righting itself with a time constant of 0.3 s, landing on whatever it meets. Nothing tells
it to take off; what it feels does. The antennae report the air relative to the fly, so its own fall (up to about 1 m/s
after a 50 mm drop) deflects both of them, and the same Johnston's-organ neurons carry gravity (Kamikouchi et al. 2009):
a small tonic drive that grows as the body leans away from upright and vanishes in free fall. The giant fibre opens the
wings if it fires during the fall. In a test, a fly on a pebble that was carried away fell a few millimetres in 17 ms,
was startled by the sight of the moving pebble and flew off by its own giant fibre (0.05 s).

**Ciona.** Left and right motor neurons drive the tail; a half-centre oscillator (22 Hz) represents the motor ganglion's
rhythm while its output is high; left-right imbalance steers; the larva rolls while swimming and sinks at rest.

**Platynereis.** Prototroch cells beat unless the network depolarises them (ciliary arrest); left-right differences in
beating steer the helical swimming path; chaetal muscles spread the bristles (startle; Bezares-Calderón et al. 2018).

**Fly courtship and mating.** Both bodies are built from the anatomical model of flybody (Vaxenburg et al. 2025), which
was made from a female; the male's abdomen, genital arch and sex combs are added, and he is 0.9 of her length, give or
take 3 %. Following, turning and tapping are his walk, driven by DNp09 and steered by DNa02 as ever. A virgin pauses
for a male who courts her: one of the two parts of her receptivity, the other being the opening of the plates, and the
work of neurons of the abdominal ganglion, which his song alone does not set off (Bussell et al. 2014). That ganglion
is not simulated: here a virgin needs twice the drive to step while a male sings with his head within 1.6 mm of her
body, and still walks off at times. He mounts when his
abdomen is bent under, his head is within 1.2 mm of the end of her abdomen and behind her middle, and her vaginal
plates are open; he is on her in a quarter of a second. Mounted, the pair is a posture, not a motor programme: he sits
on her back behind her wings with his head 46° up and his abdomen bent 112° under to hers, front and middle feet on her
abdomen and hind feet on the ground; she holds her wings apart, does not take to the air, and stands. Copulation is a
state of not walking, in which a pair stays where it joined, and a female whose walking neurons are activated walks
with the male still on her (Bidaye et al. 2020). What holds a pair still is not known: here a fly with a mate on it
needs 3.2 times the drive to step, to back or to turn on the spot, which is the drive of full speed.
His eyes and his song are off until he lets go. Copulation lasts 23 minutes, a tenth more or less (Crickmore &
Vosshall 2013); sperm has gone over after 7 (Thornquist et al. 2020), and a pair that parts sooner, because she lost
her footing or one of them was taken away, leaves her a virgin. Her eggs are 0.51 by 0.18 mm with two filaments at the
head end. She lays where the ground under the end of her abdomen is soft and sweet, fruit and the soil its juice has
soaked, and stands for the 6 s it takes to bend her abdomen, push the ovipositor in and leave the egg (Cury & Axel
2023: burrowing takes up to 9 s); it sticks in the ground at 35° with two fifths of its length under the surface. A
fertilised egg is an empty shell after 22 hours at 25 °C, twice as fast for every 10 °C more; the maggot has a nervous
system and a body of its own and is not in the simulator.

**Contact between animals.** Bodies are chains of spheres (worm 0.04 mm, fly 0.5 mm, larvae 0.09 and 0.2 mm). Where two
meet, each feels a gentle touch (0.3 of the tool's force) at that place on its own body. Flies give way to each other;
worms push each other aside, or one end slips across the other's body (see "Worm").

## Habitat physics

Air field on a 7 mm grid: explicit diffusion (odorant diffusivities 5–22 mm²/s), transport by air flow, ventilation (1.5
air changes per minute), relaxation to the climate set-points, evaporation over water and wet soil. It carries 14
odorants and the worms' volatile pheromone (6 mm²/s, assumed for a small volatile whose molecules are not known). A step
of 0.1 s is spread over the frames until the next: each field advances by the whole step when its turn comes, and an
odorant that is at its ambient level everywhere is passed over until something is let off into it. Light: lamp with
ray-cast shadows from solid objects (the tank glass transmits), 14 % diffuse sky, four bands (365, 450, 525, 630 nm),
absorption by seawater. The experimenter's light beam is a cool white diode beside the lamp, its rays parallel to the
lamp's: 28 mm across with a soft edge, 10–1,500 W/m² (1 % ultraviolet, 37 % blue, 36 % green, 26 % red), stopped by the
same objects. Dissolved substances in moist substrate spread as Gaussian profiles around each item; standing
in or on the pool tastes of its salinity. Ascarosides left by worms spread by diffusion (5 × 10⁻⁴ mm²/s, a 0.3 kDa
molecule in water) sideways over the ground and down into its 1 mm of water. A fresh trail is as narrow as the worm, a
footprint of 0.03 mm in a film of 0.01 mm: each deposit is followed on its own, its concentration at the surface exact
for an instantaneous source on the boundary of a half-space (Crank 1975), and deposits of like place and age are pooled
as they spread, by 0.05, 0.1 and then 0.25 mm. At 10.6 minutes, when a deposit has spread through the wet layer (πDt = 1
mm²) and 0.8 mm sideways, a 0.5 mm grid with zero-flux walls takes it over at that spread; the pool takes up what
reaches it. Nothing breaks them down here: no measurement of how long they last in soil was found (plants take them up
and convert them, Manohar et al. 2020). Taps decay over 45 mm and 0.12 s; sound pressure is converted to particle
velocity (v = p/ρc). Everything that looks solid is solid for every animal; grains, sand and moss are a relief map of
rounded bumps. Pebbles (260), leaves (110), twigs (12), and slices of fruit and crystals are rigid bodies (convex hulls,
density 2.4 mg/mm³, friction 0.7, bounce 0.05, gravity 9810 mm/s² as one unit is a millimetre). They lie parked where
they are until picked up; carried they are out of the world; let go they fall, land, roll and are parked again once at
rest. Drops, pastes and films of bacteria stay where they are put. Whatever an animal stands on is whatever is there
when it looks, so a thing carried from under an animal leaves it without footing. Moving things do not carry animals
along: an animal stays where it was until its footing changes.

## Measured in the running simulator

**Worms.** Where nothing else is said, the figures come from a bench: the simulator's own code for the worms and their
nervous systems on level ground without the tank, 32 animals of a sex that do not meet (64 pairs for mating), each with
its own random numbers. The main ones were then checked in the tank. ± is the standard error over the animals.

| | Hermaphrodite | Male | Animal |
|---|---|---|---|
| Off food | 0.22 mm/s, 0.55 Hz, wave 0.66 body lengths long; bends of 6.5, 5.3 and 5.2 per mm at the front, the middle and the rear | 0.24 mm/s, 0.66 Hz, 0.55 body lengths; 8.2, 6.6 and 5.1 per mm | hermaphrodite 0.54 Hz (Sawin et al. 2000) |
| On the lawn | 0.17 mm/s, 0.40 Hz, 0.76 body lengths; 6.3, 4.5 and 4.3 per mm | 0.18 mm/s, 0.50 Hz, 0.61 body lengths; 8.1, 5.9 and 4.4 per mm | hermaphrodite 0.15 mm/s, 0.37 Hz, 0.56 body lengths, 8.6 per mm; male 0.17 mm/s, 0.45 Hz, 0.62 body lengths, 11 per mm (Mowrey et al. 2014) |
| Swimming | 0.16 mm/s, 1.45 Hz, 0.57 body lengths | 0.27 mm/s, 1.68 Hz, 0.69 body lengths | hermaphrodite 1.76 Hz, 1.54 body lengths (Fang-Yen et al. 2010) |
| Reversals off food | 1.9 a minute, of 1.4 s | 0.6 a minute, of 3.0 s | many for some minutes after leaving food, few half an hour later (Gray et al. 2005) |
| Reversals on the lawn | 0.3 a minute, of 0.9 s | 4.6 a minute, of 4.0 s | |

Over the soil of the tank nine hermaphrodites went at 0.20 mm/s and 0.59 Hz with a wave of 0.59 body lengths, nine males
at 0.23 mm/s, 0.75 Hz and 0.44 body lengths, six hermaphrodites on the lawn at 0.17 mm/s, 0.47 Hz and 0.64 body lengths.

*Touch.* A touch of 0.3 of the tool's force after at least 3 s of crawling forward; the share of trials in which the
worm backs within 2 s, in 86 – 96 trials each (44 – 47 for males on the lawn). It then backs for 4 s off food, 2 s on
the lawn, a male for 4 – 5 s on both.

| | Hermaphrodite off food, on the lawn | Male off food, on the lawn | Animal |
|---|---|---|---|
| Front half | 100 %, 94 % | 100 %, 100 % | most trials (Chalfie et al. 1985) |
| Nose | 98 %, 81 % | 100 %, 100 % | most trials (Kaplan & Horvitz 1993) |
| Tail | 0 %, 0 % | 0 %, 11 % | speeds up, does not back |
| None | 8 %, 2 % | 1 %, 9 % | |

Touched on the tail a hermaphrodite off food went on more than 15 % faster in 56 % of the trials, against 39 % without a
touch; on the lawn (37 and 36 %) and in males (43 and 39 %, 45 and 48 %) the touch made no difference.

*What each sense does.* The command balance of a worm crawling forward off food stands at 0.021 in the hermaphrodite and
0.015 in the male and wavers by 0.008 and 0.004 (standard deviation in time). What a saturated class of receptors adds
to it, without noise, and what it adds to the activity of AIA and AIY less that of AIB, which leans on the balance as
told under Bodies:

| | Balance, hermaphrodite | Balance, male | AIA and AIY less AIB, hermaphrodite | The same, male |
|---|---|---|---|---|
| Anterior touch | −0.059 | −0.146 | −0.02 | 0.00 |
| Nose touch | −0.059 | −0.049 | −0.15 | −0.09 |
| Harsh touch | −0.048 | 0.000 | −0.03 | +0.01 |
| Posterior touch | +0.080 | +0.008 | −0.02 | −0.01 |
| ASH and ADL | −0.024 | −0.001 | −0.19 | −0.17 |
| ASEL; ASER | −0.002; 0.000 | +0.001; −0.001 | +0.08; −0.16 | +0.05; −0.05 |
| AWA; AWC | −0.004; −0.001 | +0.002; −0.001 | +0.09; −0.11 | +0.73; −0.12 |
| O₂ at 21 %; CO₂ | +0.008; −0.007 | +0.008; 0.000 | −0.01; −0.01 | −0.01; +0.02 |
| Lawn: texture; chemistry | +0.005; −0.003 | 0.000; −0.003 | −0.01; +0.08 | +0.03; −0.06 |

Light into the cells (15 pA, 20 s on and 20 s off, ten animals of a sex for 220 s, in the tank) says the same: into AWA
of hermaphrodites 2.8 reversals a minute while on against 4.8 while off, into AWC 13.3 against 8.0, into AWA of males
2.5 against 5.7.

**Worms finding things.** Worms set down in a ring round a source and followed for 300 s, 400 s for salt. The index is
the part of the way that was made good toward the source, from −1 to 1. The smells stand as a drop of diacetyl does in
the still tank, 0.26 units over it and 0.05 at 15 mm; the pheromone at a hundredth of that, as a hermaphrodite gives it
off; the salt as a crystal wets the ground round it, 28 mm off.

| Source | Animals | Index | Distance before and after | Reversals a minute going up, across, down |
|---|---|---|---|---|
| Nothing | hermaphrodites | −0.09 ± 0.02 | 15 → 18.9 mm | 1.8, 2.0, 1.8 |
| Diacetyl | hermaphrodites | +0.14 ± 0.02 | 15 → 6.9 mm | 0.8, 1.6, 2.5 |
| Isoamyl alcohol | hermaphrodites | +0.20 ± 0.02 | 15 → 5.2 mm | 4.0, 5.0, 12.8 |
| Nothing | hermaphrodites | −0.06 ± 0.02 | 28 → 31.4 mm | 1.8, 2.1, 1.9 |
| Crystal of salt | hermaphrodites | +0.18 ± 0.01 | 28 → 17.6 mm | 4.8, 6.1, 11.0 |
| Nothing | males | −0.09 ± 0.03 | 15 → 18.4 mm | 0.7, 0.5, 0.6 |
| Pheromone of a hermaphrodite without sperm | males | +0.22 ± 0.01 | 15 → 3.8 mm | 0.7, 1.5, 8.7 |
| Nothing | males | −0.03 ± 0.03 | 28 → 29.2 mm | 0.6, 0.4, 0.5 |
| Crystal of salt | males | +0.18 ± 0.01 | 28 → 18.0 mm | 3.3, 3.4, 6.0 |

In the tank, 220 s: sixteen hermaphrodites round a drop of diacetyl came from 15 to 5.8 mm of it, with nothing there
they went to 19.8 mm; round a crystal of salt from 28 to 22.6 mm; ten males round a point that gave off the pheromone as
a hermaphrodite does from 15 to 7.3 mm, with nothing there to 16.9 mm.

*What they keep away from.* A worm set down inside a ring 4 mm in radius beyond which the ground is salty or bitter, in
the manner of Culotti & Russell (1978). At salt of 600 mM hermaphrodites turned back within 2 s at 95 % of 170 meetings,
and 20 of 32 were still inside after five minutes; at quinine at 89 % of 279, and 20 of 32. Males at 74 % (93 % within 4
s) of 192 meetings, and 17 of 32; at quinine at 64 % (85 %) of 230, and 22 of 32. Where the line was only drawn, 6 % and
none turned back, and after five minutes nobody was inside. Those that get out do so because they get used to what they
meet.

*In the pool.* Six worms let go half a millimetre under the surface sank to the floor and swam there. In its salt they
back at first until they are used to it: over the first five minutes 39 % of the time for hermaphrodites and 41 % for
males, and between that they swim forward at 1.50 and 1.71 Hz.

*Ascarosides.* The field against the exact solution for 1000 amol let go at one point: at 10 s, 1 and 5 minutes the
concentration at its centre was within 2 % of it, and 0.3 and 1 mm off within 11 %; when the grid takes it over at 10.6
minutes it falls 7 % short, at 20 minutes 2.3 %. On a spot of 1 nM ascr#3 2.5 mm in radius males stayed 109 s of the 271
of the assay of Srinivasan et al. (2008), against 40 s on clean ground, hermaphrodites 45 against 36 s; Srinivasan et
al. found males 6.6 times longer on ascr#3 than on the control region. On ground that holds 1 nM evenly males reverse
2.5 times a minute against 0.6 without it, hermaphrodites 1.8 against 1.9. A trail holds a male and does not lead him to
her: of 96 set down on the trail of a hermaphrodite off food, where she had been 20 or 60 s before, 10 came upon her
within five minutes, against 26 with the trail wiped away; on the lawn 5 and 9 of 64. The cue of the animal is described
in the same way, as one that makes males reverse and stay (Simon & Sternberg 2002).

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

**Fly feet.** Eight flies for 200 s each, looked at every frame: 66 % of the time on walls, stems and blades, 9 % under
something, the rest on the ground and the things on it; walking 37 % of the time, turning on the spot 13 %, standing 38
%, feeding 12 %. Of 418,000 feet that were down, 16 had nothing within 0.25 mm of them. One fly fell. Over 75 s of an
earlier run on soil, stones and plants the median walking speed was 15 mm/s and a standing foot was on average 23 µm
from the surface under it.

**Fly courtship.** In a copy of the brain step outside the simulator, the one that gives the reference figures above,
at 3.5 to 3.8 mV of background: the male's P1 at 20 Hz gives pIP10 65 to 100 Hz and pMP2 18 to 35 Hz; LC10a of one eye
gives DNa02 of that side 16 to 30 Hz, more with P1 active; aSP22 follows P1 at 6 to 9 Hz; the taste of a female on the
forelegs reaches vAB3 and mAL, and P1 stays silent; sugar, looming (giant fibre 317 Hz), bristles, song and odour are
answered, and each time his brain is back at rest within 1.5 s. In the female, SAG at 40 Hz gives pC1 10 to 24 Hz and
vpoDN 12 to 30 Hz, and both fall silent with SAG; oviEN at 40 to 80 Hz gives oviDN 4 to 7 Hz. With 3.0 mV of background
and the drive of a fly that walks: the hearing cells at 100 Hz leave a virgin's vpoEN silent and her vpoDN at 16.7 Hz
against 14.7 without; vpoEN driven at 20, 40, 80 and 150 Hz gives her vpoDN 17.6, 20.6, 26.6 and 36.4 Hz and DNp13 3,
11, 24 and 45 Hz, and at 80 Hz a mated female's vpoDN 10.4 Hz and DNp13 26 Hz; her forward neurons stay at 11 to 14 Hz
throughout. In the male at 4.2 mV, with P1 at 25 Hz: LC9 of both eyes at 100 Hz gives DNp09 22 Hz and DNg100 18 to 24
Hz, where P1 alone leaves them at 2.5 Hz together; LC10a of one eye at 160, 200 and 240 Hz gives DNa02 of that side 31
to 38, 41 and 55 to 59 Hz and none of the other. Food odour on both antennae at 80 Hz gives a female's DNg100 14 Hz from
none, and a male's 6 Hz where it fires at 6 Hz without; in her it reaches the neurons of the lateral horn at 8 to 12 Hz
(four classes), in him at 2 to 9 Hz, the projection neurons firing at 134 to 140 Hz in both.

In the simulator a virgin's vpoDN, taken over 40 s, stays at 14 Hz without song (13.5 to 16.3 Hz at the start of 22
trials) and rose to between 18.3 and 22.9 Hz while a male sang at her; a mated female's stayed under 1 Hz, with a male
singing at her as without. A male set down 3 mm behind a virgin, eight times, for up to 180 s each: he taps her
within a second or two and sings, her ovipositor comes out at him and goes back in as she opens, and seven pairs
copulated, after 35, 37, 42, 43, 44, 46 and 49 s, in which he tried to copulate 58 to 74 % of the time and sang the
rest of it, pulse and sine song about alike. In the eighth one of the two flew off and he lost her. A pair that
copulated stood where it was for the 60 s it was followed, her forward read-out between 2 and 28 Hz. After a
copulation, cut short in the test to its last seconds past the seventh minute, she was mated and his drive to mate 60
%; he tapped her, sang and tried again, she pushed her ovipositor out at him and did not open, walked off, and he
followed for 40 s and gave up when she was 40 mm away.

What each of the given parts does, by leaving it out or having it otherwise: with the plates opening by vpoDN over 2 s
and no song written into vpoEN a virgin was open half of the time whatever the male did, and five of eight pairs
copulated, after 19 to 78 s. With the song written in but no pausing, two of six pairs copulated: she walked on ahead of
him, out of hearing. With arousal fading over 30 s whatever he saw, he gave up a female who walked 15 mm ahead; with
arousal lasting 90 s whatever he saw, he went on singing for a minute after she had flown off. With LC10a at 160 Hz and
a fly seen in full only from 8 degrees he stood singing with his side to a female who walked away to his right (DNa02
of that side at 17 to 20 Hz, under what turns a standing fly). With LC10a driven in full in a male who is not aroused,
four males sang to each other 8 % of the time; at 0.4 of it, not at all.

Flies alone, followed frame by frame for 80 to 90 s. Four females: walking 53 % of the time, standing 31 %, turning on
the spot 8 %, feeding 6 %; forward read-out with a median of 10 Hz and a ninth decile of 21 Hz. One male, twice:
walking 49 and 60 %, standing 30 and 32 %, feeding 12 and 0 %; his forward neurons with a median of 3.2 and 4.2 Hz and a
ninth decile of 11.5 and 13.1 Hz before the gain of the nerve-cord model. Four males together: walking 59 %, standing
12 %, feeding 11 %, turning on the spot 8 %, on the water 6 %. With his background at 4.2 mV, six tenths of it at the
lowest arousal as hers, and no gain, four males walked 7 % of the time (median 0.7 Hz); with the background held in
its band and no gain, one male alone walked 10 and 18 % of it.

**Mating.** Pairs set down as *Add a mate* does it, on the bench: off food 51 of 64 had mated within 150 s, on the lawn
38, and 49 within 300 s; the spicules were in after 13 s (off food) and 4 s (on the lawn) at the median, and sperm
followed 17 s later, as set. What decides is the side he starts on: of the males that began at her belly all but one
mated, of those at her back 19 of 31 off food and 18 of 33 on the lawn, because they have to come round an end of her
first, which moves away under them. The animals are not sure of it either: hermaphrodites move away from males, and many
matings fail (Garcia, LeBoeuf & Koo 2007). In the tank 24 of 30 pairs mated within 150 s, in five runs of six; the four
that had parted by the end of the last run did so 73 s after the sperm, as set, and had not joined again. Three males
set down in the same way beside other males had their tails on them for 0 – 2 s of two minutes, did not back along them
and never put out their spicules; of the three beside hermaphrodites in the same run one had mated and the others backed
along her for the whole of it.

**Eggs and larvae.** Sixteen hermaphrodites on the lawn of the bench for two hours, with 12 eggs held at first: they
made 6.9 eggs an hour (one in ten minutes at 20 °C, by the Q10 of 2 at the 22 °C of the tank), laid 6.5 an hour, half of
them within 503 s of the last and 3 % within a minute, and held 12.1 at the end. Off food with 15 held none laid one in
an hour. In the tank five eggs put down about to hatch did, four hermaphrodites of 250 µm and a male of 213 µm, and a
younger one beside them did not. A hermaphrodite that hatched there grew by 68.9 s in a minute, as the pace of 22 °C
asks. With one day after another let pass for her she was a larva of the third stage, 515 µm long, after the first, an
adult with 300 sperm after the second, had laid 106 eggs and held nine after the third and had laid 250 after the
fourth, when the first of them were hatching.

**Loose things.** A 4.4 mm and a 1.2 mm pebble released 30 mm above the soil landed and settled. A fly standing on a
pebble that was carried away fell about 3 mm, landed, and took off 0.05 s later by its giant fibre. Carried and put down
at 252 places over the tank: none ended overlapping another thing, outside the tank or under the soil, none was thrown,
and the hand cost 0.18 ms a frame.

**Solid ground.** Over 4 minutes with 17 animals (8 flies, 4 worms, 5 larvae), checked every frame: no body centre
below the soil or the pool floor (lowest 0.01 mm above it, a worm), none outside the tank, no fly under water.

## Limits

- Neural parameters are uniform across cells, as in the source models; neuromodulation and plasticity are not modelled,
  nor gap junctions in the fly.
- The fly's nerve cord, the direction margin of the worm and the larval effector mechanics are models, not connectome.
  The worm's undulation comes of stretch receptors, muscles and load, but the two-state switch of the head, the running
  average that balances the two sides of its muscles and the gain from muscle cell to bend are set, not measured. Body
  mechanics are reduced (resistive force theory in the plane of the ground, kinematic legs, low-Reynolds swimmers).
- Worms bend about three quarters as deep on the lawn as the animals do (6.3 per mm against 8.6, males 8.1 against 11):
  with deeper bends males lost their mates. They swim at nearly the animal's pace but in waves as short as those of
  crawling (0.6 – 0.7 body lengths against 1.5), which carry a hermaphrodite no faster than on land. A male reverses 4.6
  times a minute on the lawn and 0.6 times off it, which was not compared with the animal.
- Smell reaches each antenna separately and raises the fly's drive to walk, but turning toward the stronger side did not
  come out of the brain model: odour on either antenna biased turning the same way (−73 and −49 °/s; one trial each).
  Flies find food by walking onto it and tasting it, not by tracking its smell.
- A fly standing on seawater tastes its salt on its feet and does not leave. Flies see nothing but looming, and males
  other flies. Gravity reaches the brain only through the Johnston's-organ neurons, as a small drive whose effect on
  where flies walk was not measured separately.
- The male fly's brain differs from the female's in how it is made and run: pairs under 6 synapses are left out, the
  background is stronger and held nearly steady, and touch and sound are felt at half strength, all set by what he then
  does. His forward neurons answer neither smell nor the weight of his antennae, as hers do: what keeps him walking is
  the background, and how much it counts in the nerve-cord model is set so that he walks as much as she does. How
  active his brain should be by itself is not known.
- Two links of courtship are kept outside the network: the male's arousal and what the female hears of his song (see
  "Fly courtship: what is written into the brain"). aSP22 fires with
  P1 wherever the female is, so licking, bending and reaching are allowed only at a fly within reach. What LC9 answers
  is assumed. cVA, the pheromone a male leaves on a female, is smelt but does not hold a male back as in the animal: in
  this network the cells that answer it (DA1) excite the song neurons and DNp13.
- The song moves a female only by what is written into vpoEN, and her pausing for a courting male is a rule of the
  nerve-cord model. The song does not slow her walk, as it does the animal's over tens of seconds (Clemens et al.
  2015). A male sees a fly within 40 mm and loses one that flies off.
- Between two males the taste of the other ends arousal; they do not fight. A mated female lets no male in but is
  courted like a virgin.
- Mounting and copulation are postures, not motor programmes, and that a pair stands still is a rule of the nerve-cord
  model, not something her brain does. A fly's egg is an empty shell after 22 hours: the maggot has a nervous system
  and a body of its own, which are not in the simulator. The pace at which eggs become ready is set; her brain only
  decides where and when one is laid.
- What brings a worm to a smell or to salt is in part given: the say of AIA, AIY and AIB in when it reverses, how deep a
  turn follows and how far the head swings is part of the model, since nothing of their activity reaches the command
  neurons through the synapses of this network. Which sense leans which way, and how far, is left to the connectome.
  Worms come nearer by when they reverse and turn; they do not steer by comparing the two sides of a swing of the head,
  as the animal does as well (Iino & Yoshida 2009): the way to the source was turned to by less than 1° a second.
- Harsh touch, ASH and ADL do not move the male's command balance in his reconstruction. He answers what is noxious only
  through the same three classes, later and less often than she does.
- Hermaphrodites with sperm do not flee males more than those without. Eggs are laid one by one as they are made, where
  the circuit of the animal switches between an active and an inactive state (Collins et al. 2016). A larva has the
  adult's nervous system; one that finds no food neither grows nor dies, and no larva becomes a dauer.
- Seawater drives a worm back until it is used to it, but does not harm it: the animal shrinks on ground of high salt
  and lives as long as without it only up to 200 mM (Lamitina et al. 2004).
- A young hermaphrodite with sperm gives off no volatile pheromone, so a male finds her by running into her; her trail
  keeps him where she has been and does not lead him on. A spot of ascr#3 holds a male less than it does in the animal
  (2.7 times longer than clean ground against 6.6). Males are drawn to every concentration, not to a preferred range
  (Narayan et al. 2016), nor kept away by the levels of a crowd.
- The two larvae are far from maturity and do not mate. In the worm the two times of a mating and the male's pause
  after it are taken from measurements, not produced by the network, and the male's tail
  muscles are reduced to four read-outs (backing, brake, spicules, pressing the fan). The cue on the cuticle is one
  number per sex because its molecules are unknown. Of the ascarosides only ascr#3 is modelled: not ascr#2, ascr#4 and
  ascr#8 and the synergy of the blend, nor the male's ascr#10 and the hermaphrodite's answer to it. How long ascarosides
  last in soil has not been measured anywhere we found; here they go only by spreading. Males do not leave food to
  search when no mate is near.
- Worm cells are fitted inside the simulated body: the reconstruction is wider than the body drawn, so cross-body
  positions are scaled to the local radius (82 %).
- On phones the page draws at 0.7 of the resolution and without multisampling, and the interface is enlarged. It has not
  been tried on a real device.
- A third of the worm's chemical connections have no predicted sign and default to excitatory; the touch circuit's
  polarity is adopted from a model fit; a plate tap excites the receptors of both ends of a worm at once, and in the
  hermaphrodite those of the tail weigh more (+0.080 against −0.059), so that she should run on where adult animals
  mostly back.
- Background activity, adaptation, and in the worm the noise, the steady stretch current, the pace of the circuit on the
  ground, the drive that opens the vulva and the time in which a repellent is got used to are set against behaviour, as
  stated above; none of them is measured in the animals in these units.

The simulator shows what these wiring diagrams do under these assumptions; it does not replace experiments.

## References

Arthur BJ et al. (2013) BMC Biol 11:11 · Barr MM & Sternberg PW (1999) Nature 401:386 · Barr MM et al. (2001) Curr Biol
11:1341 · Baugh LR (2013) Genetics 194:539 · Bennet-Clark HC (1971) Nature 234:255 · Berg S et al. (2026) Cell
189:5504 · Berri S et al. (2009) HFSP J 3:186 · Bezares-Calderón LA et al. (2018) eLife 7:e36262 · Bidaye SS et al.
(2014) Science 344:97 · Bidaye SS et al. (2020) Neuron 108:469 · Bostwick M et al. (2020) Curr Biol 30:600 · Boyle JH,
Berri S, Cohen N (2012) Front Comput Neurosci 6:10 · Bussell JJ et al. (2014) Curr Biol 24:1584 · Byerly L, Cassada RC, Russell RL (1976) Dev Biol 51:23 · Chalasani
SH et al. (2007) Nature 450:63 · Chalfie M et al. (1985) J Neurosci 5:956 · Chasnov JR et al. (2007) PNAS 104:6730 ·
Clemens J et al. (2015) Neuron 87:1332 · Clemens J et al. (2018) Curr Biol 28:2400 · Clowney EJ et al. (2015) Neuron 87:1036 · Collins KM et al. (2016) eLife
5:e21126 · Cook SJ et al. (2019) Nature 571:63 · Crank J (1975) The Mathematics of Diffusion, 2nd edn, Oxford University
Press · Crickmore MA & Vosshall LB (2013) Cell 155:881 · Culotti JG & Russell RL (1978) Genetics 90:243 · Cury KM & Axel
R (2023) Nat Neurosci 26:1054 · Dobosiewicz M, Liu Q, Bargmann CI (2019) eLife 8:e50566 · Dorkenwald S et al. (2024)
Nature 634:124 · Eckstein N et al. (2024) Cell 187:2574 · Edwards SL et al. (2008) PLoS Biol 6:e198 · Fang-Yen C et al.
(2010) PNAS 107:20323 · Feng K et al. (2014) Neuron 83:135 · Fenyves BG et al. (2020) PLoS Comput Biol 16:e1007974 · Gao
S et al. (2018) eLife 7:e29915 · Garcia LR, LeBoeuf B, Koo P (2007) Genetics 175:1761 · Gendrel M, Atlas EG, Hobert O
(2016) eLife 5:e17686 · Gray JM, Hill JJ, Bargmann CI (2005) PNAS 102:3184 · Hallem EA & Carlson JR (2006) Cell
125:143 · Hampel S et al. (2015) eLife 4:e08758 · Hardie RC (1989) Nature 339:704 · Hilliard MA et al. (2004) EMBO J
23:1101 · Hilliard MA et al. (2005) EMBO J 24:63 · Hindmarsh Sten T et al. (2021) Nature 595:549 · Hodgkin J & Barnes TM (1991) Proc R Soc B 246:19 · Hodgkin J, Horvitz
HR, Brenner S (1979) Genetics 91:67 · Hoopfer ED et al. (2015) eLife 4:e11346 · Huang J et al. (2010) Neuron 67:1021 ·
Hukema RK et al. (2006) EMBO J 25:312 · Iino Y & Yoshida K (2009) J Neurosci 29:5370 · Inagaki HK et al. (2012) Cell
148:583 · Izrayelit Y et al. (2012) ACS Chem Biol 7:1321 · Jang H et al. (2012) Neuron 75:585 · Ji H et al. (2021) eLife
10:e69905 · Jung Y et al. (2020) Neuron 105:322 · Kallman BR, Kim H, Scott K (2015) eLife 4:e11188 · Kaplan F et al.
(2011) PLoS One 6:e17804 · Kaplan JM & Horvitz HR (1993) PNAS 90:2227 · Klapoetke NC et al. (2017) Nature 551:237 · Kohatsu S & Yamamoto D (2015) Nat Commun 6:6457 ·
Kocabas A et al. (2012) Nature 490:273 · Korta J et al. (2007) J Exp Biol 210:2383 · Kourakis MJ et al. (2019) eLife
8:e44753 · Kunert J, Shlizerman E, Kutz JN (2014) Phys Rev E 89:052805 · Kuramochi M & Doi M (2019) Front Mol Neurosci
11:484 · Lacin H et al. (2019) eLife 8:e43701 · Lamitina ST et al. (2004) Am J Physiol Cell Physiol 286:C785 · Larsch J
et al. (2015) Cell Rep 12:1748 · LeBoeuf B et al. (2014) eLife 3:e02938 · Leighton DHW et al. (2014) PNAS 111:17905 · Li
Z, Liu J, Zheng M, Xu XZS (2014) Cell 159:751 · Liu H & Kubli E (2003) PNAS 100:9929 · Liu KS & Sternberg PW (1995)
Neuron 14:79 · Lobato-Rios V et al. (2022) Nat Methods 19:620 · Macosko EZ et al. (2009) Nature 458:1171 · Manohar M et
al. (2020) Nat Commun 11:208 · McKellar CE et al. (2019) Curr Biol 29:426 · Mezzera C et al. (2020) Curr Biol 30:3736 · Mowrey WR, Bennett JR, Portman DS (2014) J
Neurosci 34:1579 · Münch D & Galizia CG (2016) Sci Rep 6:21841 · Narayan A et al. (2016) PNAS 113:E1392 · Nishino A et
al. (2010) BMC Neurosci 11:6 · Pierce-Shimomura JT, Morse TM, Lockery SR (1999) J Neurosci 19:9557 · Rayshubskiy A et
al. (2025) eLife 13:RP102230 · Reina A et al. (2013) PLoS One 8:e69651 · Ribeiro IMA et al. (2018) Cell 174:607 · Ryan
K, Lu Z, Meinertzhagen IA (2016) eLife 5:e16962 · Sapkal N et al. (2024) Nature 634:191 · Sawin ER, Ranganathan R,
Horvitz HR (2000) Neuron 26:619 · Schindelman G et al. (2006) BMC Biol 4:26 · Schlegel P et al. (2024) Nature 634:139 ·
Sherlekar AL et al. (2013) PLoS One 8:e60597 · Shiozaki HM et al. (2024) Nat Neurosci 27:1954 · Shiu PK et al. (2024)
Nature 634:210 · Simon JM & Sternberg PW (2002) PNAS 99:1598 · Srinivasan J et al. (2008) Nature 454:1115 · Sulston J,
Dew M, Brenner S (1975) J Comp Neurol 163:215 · Suo S, Sasagawa N, Ishiura S (2003) J Neurochem 86:869 · Susoy V et al.
(2021) Cell 184:5122 · Suzuki H et al. (2008) Nature 454:114 · Thistle R et al. (2012) Cell 149:1140 · Thornquist SC et
al. (2020) Neuron 105:334 · Vaxenburg R et al. (2025) Nature 643:1312 · Verasztó C et al. (2017) eLife 6:e26000 ·
Verasztó C et al. (2025) eLife 13:RP97964 · von Philipsborn AC et al. (2011) Neuron 69:509 · von Reyn CR et al. (2017)
Neuron 94:1190 · Wan X & Sternberg PW (2024) J Vis Exp 210:e67115 · Wan X et al. (2019) EMBO Rep 20:e46288 · Wang C et
al. (2024) eLife 13:RP95402 · Wang F et al. (2020a) Nature 579:101 · Wang F et al. (2020b) Curr Biol 30:3749 · Wang K et
al. (2021) Nature 589:577 · Wang L et al. (2017) J Neurosci 37:2097 · Wang-Chen S et al. (2024) Nat Methods 21:2353 ·
Ward S & Carrel JS (1979) Dev Biol 73:304 · Wen Q et al. (2012) Neuron 76:750 · Weng JW et al. (2023) Curr Biol
33:3585 · White JQ et al. (2007) Curr Biol 17:1847 · Wicks SR, Roehrig CJ, Rankin CH (1996) J Neurosci 16:4017 · Wilson
RI & Laurent G (2005) J Neurosci 25:9069 · Xu T et al. (2018) PNAS 115:E4493 · Yaksi E & Wilson RI (2010) Neuron
67:1034 · Zhang SX, Rogulja D, Crickmore MA (2016) Neuron 91:168 · Zhang YV, Ni J, Montell C (2013) Science 340:1334.
