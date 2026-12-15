# Science notes

What is taken from data, what is modelled, and with which parameters. Units: millimetres, seconds, millivolts.

## Connectomes

| Species | Cells | Connections | Source |
|---|---|---|---|
| *Caenorhabditis elegans*, adult hermaphrodite | 302 neurons, 95 body-wall muscles | 4,562 chemical pairs, 1,179 gap-junction pairs | Cook et al. 2019 |
| *Drosophila melanogaster*, adult female brain | 138,639 neurons | 15,091,983 signed pairs | FlyWire v783 (Dorkenwald et al. 2024) as used by Shiu et al. 2024 |
| *Ciona intestinalis*, swimming larva | 223 neurons (CNS and peripheral) | 3,526 pairs | Ryan, Lu & Meinertzhagen 2016 |
| *Platynereis dumerilii*, 3-day larva | 1,626 cells incl. muscles, ciliary bands, glands | 7,578 pairs, 18,409 synapses | Verasztó et al. 2025 |

**Signs.** *C. elegans*: per connection from Fenyves et al. 2020 (neurotransmitter and receptor expression), then
their transmitter-only prediction, then GABA inhibitory (1,538 connections fall back). *Drosophila*: Shiu et al. 2024
(acetylcholine excitatory; GABA and glutamate inhibitory, after Eckstein et al. 2024). *Ciona*: by cell type
(PR-I glutamatergic, PR-II GABAergic, prRN GABAergic, ACIN glycinergic, MGIN and MN cholinergic; Kourakis et al. 2019,
Bostwick et al. 2020, Nishino et al. 2010); types without a published identity are treated as excitatory and reported as
unknown. *Platynereis*: excitatory (the published phenotypes are cholinergic, glutamatergic, aminergic or peptidergic;
no fast inhibitory transmitter is reported); transmitter phenotypes are kept for display.

**Weights.** *Ciona* contact depth (µm of 60 nm sections) is stored as section counts. Positions of *Ciona* neurons are
schematic (region and side from Ryan et al.); *Platynereis* somata come from the public CATMAID reconstruction (1,422 of
1,626 cells; the rest are placed with their cell class); *C. elegans* positions and neurite arbours from OpenWorm;
*Drosophila* from the FlyWire annotation release.

## Neural models

**Graded network (*C. elegans*)**, Kunert, Shlizerman & Kutz 2014: `C dV/dt = -Gc(V-Ec) - Σ ggap(V-Vj) - Σ gsyn s_j (V-Ej) + I`,
`ds/dt = ar φ(V)(1-s) - ad s`, `φ = 1/(1+exp(-β(V-Vth)))`; C = 1.5 pF, Gc = 10 pS, Ec = −35 mV, 100 pS per junction and
per synapse, Eexc = 0 mV, Einh = −48 mV, ar = 1, ad = 5, β = 0.125 mV⁻¹; Vth is each cell's equilibrium potential.
Gauss-Seidel exponential-Euler steps of 2.5 ms; Ornstein-Uhlenbeck channel noise, 2 pA, τ = 0.1 s.

**Spiking network (*Drosophila*, *Ciona*, *Platynereis*)**, Shiu et al. 2024: `dv/dt = (v0 - v + g)/τm`, `dg/dt = -g/τs`,
exact between steps; v0 = vreset = −52 mV, vth = −45 mV, τm = 20 ms, τs = 5 ms, refractory 2.2 ms (v and g held, input still
accumulates), delay 1.8 ms, 0.275 mV per synapse; a sensory Poisson event adds 68.75 mV so the receiving neuron fires at the
drive rate, as in the reference model. The fly runs on the GPU at 0.25 ms steps; *Ciona* and *Platynereis* on the CPU at
1 ms, with background synaptic noise (6 and 4 Hz, 3 mV) and, for *Ciona*, spike-frequency adaptation (1.5 mV, 0.3 s).

## Senses

| Animal | Organ | Stimulus | Neurons driven |
|---|---|---|---|
| Worm | Amphid | NaCl rise / fall (log, adapting) | ASEL / ASER (Suzuki et al. 2008) |
| | | Diacetyl; isoamyl alcohol, benzaldehyde (removal); 2-nonanone | AWA; AWC (OFF cell); AWB |
| | | Hyperosmolarity, quinine, acid, nose contact; UV/blue light | ASH, ADL; ASJ, ASK, ASH, AWB (LITE-1) |
| | | Warming above Tc − 2 °C (Tc = 20 °C) | AFD |
| | | O₂ above 15 %, CO₂ rise | URX, AQR, PQR; BAG |
| | | Bacteria | CEP, ADE, PDE; ASI, ADF, ASG |
| | Body | Gentle anterior/posterior touch, plate taps, harsh touch | ALM, AVM / PLM, PVM; PVD, FLP |
| | Body | Bending ahead of each segment (Wen et al. 2012) | DB, VB |
| Fly | Compound eyes | 2 × 96 ommatidial directions, light-adapted log contrast | R1–R6, R7 (UV-weighted), R8, retinotopic |
| | Ocelli | Dorsal light | ocellar photoreceptors |
| | Antennae | 14 odorants, glomerular tuning (DoOR 2.0) | ORNs of 54 glomeruli, left and right |
| | Labellum, tarsi | Sugar, bitter, water, salt on contact | sugar, bitter, water, salt GRNs |
| | Johnston's organ | Sound 150–300 Hz; wind; gravity | JO-A/B; JO-C/E left and right |
| | Arista | Heat above 25 °C, cold below 20 °C; dry and moist air | TRN VP2, VP3; HRN VP4, VP1, VP5 |
| Ciona | Ocellus | Directional light; ciliary photoreceptors hyperpolarise, so dimming excites | PR-I, PR-II, PR-III |
| | Otolith | Gravity relative to the body | Ant1, Ant2 |
| | Papillae, epidermis | Touch, water vibration | papilla neurons, ATENs, DCENs |
| Platynereis | Eyes, eyespots | Directional light (rhabdomeric, depolarising) | PRC |
| | Collar receptors | Water vibration | CR neurons |

## Bodies and motor programs

**Worm.** 24 segments, 1 mm, crawling on its side. Each step solves resistive force theory for the force-free rigid motion
of the deforming centreline; drag anisotropy Cn/Ct = 40 on wet substrate, 1.5 in water. The ventral cord's rhythm is a
travelling curvature wave whose frequency and wavelength move between crawling (0.45 Hz, 0.62 body lengths) and swimming
(1.9 Hz, 1.5 body lengths) with drag (Fang-Yen et al. 2010). Its direction and vigour are decoded from the command
interneurons (AVB, PVC against AVA, AVD, AVE), head steering from SMD and RMD; long reversals end in omega turns.

**Fly.** The brain connectome stops at the neck, so the nerve cord is modelled after NeuroMechFly v2: a tripod gait whose
speed follows forward descending drive (DNp09, DNg100) and an intrinsic arousal process, steering from left-right DNa01,
DNa02, DNg13 differences, backward walking from MDN, escape take-off from the giant fibre DNp01 and looming DNs, antennal
grooming from aDN, proboscis extension from MN9 (the readout validated by Shiu et al. 2024). Flies walk on any surface,
including glass, and fly with a simple altitude and obstacle controller.

**Ciona.** Left and right motor neurons drive the tail; a half-centre oscillator (22 Hz) represents the motor ganglion's
rhythm while its output is high; left-right imbalance steers; the larva rolls while swimming and sinks at rest.

**Platynereis.** Prototroch cells beat unless the network depolarises them (ciliary arrest); left-right differences in
beating steer the helical swimming path; chaetal muscles spread the bristles (startle).

## Habitat physics

Air field on a 7 mm grid: explicit diffusion (odorant diffusivities 5–22 mm²/s), transport by air flow, ventilation
(1.5 air changes per minute), relaxation to the climate set-points, evaporation over water and wet soil. Light: lamp with
ray-cast shadows from solid objects (the tank glass transmits), 14 % diffuse sky, four bands (365, 450, 525, 630 nm), absorption by seawater. Dissolved substances in
moist substrate spread as Gaussian profiles around each item. Taps decay over 45 mm and 0.12 s; sound pressure is converted
to particle velocity (v = p/ρc).

## Limits

Neural parameters are uniform across cells (as in the source models); neuromodulation, plasticity and gap junctions in
the fly are not modelled; the fly's nerve cord, the worm's ventral-cord rhythm generator and the larval effector
mechanics are documented models rather than connectome; body mechanics are reduced (resistive force theory, kinematic legs,
low-Reynolds swimmers); animals do not collide with one another, each body meets only the habitat. The simulator shows what these wiring diagrams do under these assumptions; it does not replace
experiments.

## References

Bezares-Calderón LA et al. (2018) eLife 7:e36262 · Bidaye SS et al. (2014) Science 344:97 · Bostwick M et al. (2020)
Curr Biol 30:600 · Cook SJ et al. (2019) Nature 571:63 · Dorkenwald S et al. (2024) Nature 634:124 · Eckstein N et al.
(2024) Cell 187:2574 · Fang-Yen C et al. (2010) PNAS 107:20323 · Fenyves BG et al. (2020) PLoS Comput Biol 16:e1007974 ·
Hallem EA & Carlson JR (2006) Cell 125:143 · Hampel S et al. (2015) eLife 4:e08758 · Kourakis MJ et al. (2019) eLife
8:e44753 · Kunert J, Shlizerman E, Kutz JN (2014) Phys Rev E 89:052805 · Lobato-Rios V et al. (2022) Nat Methods 19:620 ·
Münch D & Galizia CG (2016) Sci Rep 6:21841 · Nishino A et al. (2010) BMC Neurosci 11:6 · Rayshubskiy A et al. (2020)
bioRxiv 2020.04.04.024703 · Ryan K, Lu Z, Meinertzhagen IA (2016) eLife 5:e16962 · Schlegel P et al. (2024) Nature 634:139 ·
Shiu PK et al. (2024) Nature 634:210 · Suzuki H et al. (2008) Nature 454:114 · Verasztó C et al. (2017) eLife 6:e26000 ·
Verasztó C et al. (2025) eLife · Wang-Chen S et al. (2024) Nat Methods 21:2353 · Wen Q et al. (2012) Neuron 76:750.
