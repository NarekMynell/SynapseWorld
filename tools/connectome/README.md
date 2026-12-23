# Connectome pipeline

Turns published connectome datasets into the compact `.cnx` files the simulator loads from
`Assets/StreamingAssets/Connectomes/`.

```bash
npm install
npm run fetch    # downloads every source into .cache/ (about 720 MB, 570 MB of it the male fly)
npm run build    # writes the .cnx files and provenance.json
```

`node build-all.mjs celegans ciona` rebuilds selected species only.

## What each builder does

| Species | Wiring | Signs | Positions |
|---|---|---|---|
| *C. elegans* | Cook et al. 2019 edge list: 302 neurons, 95 body-wall muscles, chemical synapses and gap junctions | Fenyves et al. 2020 per-connection prediction (transmitter + receptor), then transmitter-only, then GABA inhibitory | OpenWorm c302 somata and CElegansNeuroML neurite morphology |
| *D. melanogaster* | FlyWire v783 as used by Shiu et al. 2024: 138,639 neurons, 15.1 M connections | Shiu et al. (excitatory or inhibitory by predicted presynaptic transmitter) | FlyWire annotation positions; photoreceptor retinotopy from terminal sheets |
| *D. melanogaster*, male | Male CNS v1.0 (Berg et al. 2026): the brain with its optic lobes, 142,087 neurons, 4.1 M connections of 6 synapses or more; of the nerve cord only the legs' taste cells for a fly's cuticle and the ascending neurons they reach | As for the female, by the transmitter predicted for the cell, its type or its hemilineage; the departures from the table are listed at the top of the builder | Cell bodies as annotated, turned into the body frame; sensory cells where their nerve enters |
| *C. intestinalis* | Ryan et al. 2016 matrix, contact depth converted to 60 nm section counts | Per cell type (Kourakis 2019, Bostwick 2020, Nishino 2010) | Schematic, from the regions and sides in Ryan et al. |
| *P. dumerilii* | Verasztó et al. whole-body matrix, effector cells included, fragments excluded | Excitatory; transmitter phenotypes kept for display | Soma and simplified arbours from the public CATMAID project |

## File format

Little-endian container described at the top of `lib/connectome.mjs`: metadata JSON, cell table, signed chemical
edges and symmetric gap junctions as delta-encoded rows, named cell groups used by sensors and motor readouts,
optional external IDs (FlyWire root IDs) and optional neurite morphology. All positions use one body frame:
millimetres, +Z anterior, +Y dorsal, +X right.

A container longer than 5 MB is cut between two rows into `name.cnx`, `name.1.cnx`, `name.2.cnx` and so on, and its
metadata says into how many. Joined, they are the container. A browser keeps no single file that would fill much of its
cache, so in one piece the fly's 46 MB were downloaded again with every visit.
