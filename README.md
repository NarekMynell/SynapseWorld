# SynapseWorld

**Behaviour from wiring.** A 3D simulator that runs in the browser, in which four model organisms live in a small
paludarium and behave according to their published synaptic wiring diagrams.

**Open it:** [synapseworld.netlify.app](https://synapseworld.netlify.app) — needs a browser with WebGPU (current Chrome or
Edge, Safari 26, Firefox 141+ on Windows). To run it locally, serve the `site/` folder with any static web server.

![SynapseWorld](docs/screenshot.jpg)

## The animals

| | Wiring diagram | Brain in the simulator |
|---|---|---|
| *Caenorhabditis elegans* — nematode | 302 neurons, 95 muscles (Cook et al. 2019) | graded-potential network with gap junctions |
| *Drosophila melanogaster* — fruit fly | 138,639 neurons, 15.1 million connections (FlyWire v783) | whole-brain spiking network on the GPU (Shiu et al. 2024) |
| *Ciona intestinalis* — sea squirt larva | 177 CNS and peripheral neurons (Ryan et al. 2016) | spiking network |
| *Platynereis dumerilii* — ragworm larva | whole body, 1,626 cells incl. muscles and cilia (Verasztó et al. 2025) | spiking network |

Each animal's sense organs turn the habitat — light and its spectrum, 14 odorants, tastes, temperature, humidity, sound,
vibration, air flow, gravity — into the activity of identified sensory neurons. Bodies read the identified motor neurons,
effector cells or descending neurons. [docs/science.md](docs/science.md) lists every model assumption and its source.

## What you can do

- **Add animals**: drag a species card into the habitat, or click it and then the spot. Larvae live in the seawater pool.
- **Experiment**: touch an animal, place sugar, salt, quinine, vinegar, yeast, bacteria or odours, hold a heat probe or a
  light beam, tap the glass, puff air, play a tone.
- **Change the environment**: air and water temperature, humidity, soil moisture, air flow, lamp intensity and spectrum
  (UV, blue, green, red), day–night cycle, salinity.
- **Look inside**: the inspector shows behaviour, sense readings and live activity of neural populations; *Stim*
  activates a population optogenetically; the nervous-system view lights up every cell and neurite.
- **Listen**: flies' wing beats, the water, taps; the bio-acoustic monitor makes the animals' substrate vibrations audible.

## Controls

| | |
|---|---|
| Drag · middle or Shift + right drag · wheel | orbit · pan · zoom to the pointer |
| W A S D · Q E | move · down, up |
| Double-click an animal · F · Home | follow · follow selection · whole habitat |
| V T P H L K G X | select, touch, pipette, heat, light, tap, air, remove |
| Space · 1–5 · N · M · ? | pause · speed · nervous system · bio-acoustics · help |
| Delete · Esc | remove the selected animal · cancel placing |

## Building

Unity 6000.7 (URP, WebGPU). Open the project, then the scene `Assets/Scenes/Main.unity`.

- `SynapseWorld › Rebuild Project Setup` regenerates configs, render settings and the scene.
- Build for **Web**; the build in `site/` is what is published.
- Connectome data: `cd tools/connectome && npm install && npm run fetch && npm run build` (see its README).

## Credits

Connectomes: Cook et al. 2019 (*Nature*); Dorkenwald et al. 2024, Schlegel et al. 2024, Matsliah et al. 2024 (*Nature*,
FlyWire); Shiu et al. 2024 (*Nature*, brain model, MIT); Ryan, Lu & Meinertzhagen 2016 (*eLife*, CC BY); Verasztó et
al. 2025 (*eLife*, CC BY; data repository GPL-3.0); OpenWorm c302 and CElegansNeuroML (MIT); Fenyves et al. 2020 (*PLoS
Comput Biol*). Typeface: IBM Plex (SIL Open Font License).
