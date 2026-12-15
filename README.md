# SynapseWorld

**Behaviour from wiring.** A 3D simulator that runs in the browser, in which four model organisms live in a small
paludarium and behave according to their published synaptic wiring diagrams.

**Open it:** [synapseworld.netlify.app](https://synapseworld.netlify.app) — needs a browser with WebGPU (current Chrome or
Edge, Safari 26, Firefox 141+ on Windows). To run it locally, serve the `site/` folder with any static web server.

![SynapseWorld](docs/screenshot.png)

## The animals

| | Wiring diagram | Brain in the simulator |
|---|---|---|
| *Caenorhabditis elegans* — nematode | 302 neurons, 95 muscles (Cook et al. 2019) | graded-potential network with gap junctions |
| *Drosophila melanogaster* — fruit fly | 138,639 neurons, 15.1 million connections (FlyWire v783) | whole-brain spiking network on the GPU (Shiu et al. 2024) |
| *Ciona intestinalis* — sea squirt larva | 223 neurons, CNS and peripheral (Ryan et al. 2016) | spiking network |
| *Platynereis dumerilii* — ragworm larva | whole body, 1,626 cells incl. muscles and cilia (Verasztó et al. 2025) | spiking network |

Each animal's sense organs turn what is at the place where they are (odours, tastes, touch, looming shapes, light,
temperature, humidity, sound, vibration, air flow) into the activity of identified sensory neurons. Bodies read the
identified motor neurons, effector cells or descending neurons. Nothing tells an animal what to do with a stone or a
drop of syrup: the thing has properties, the animal has receptors, and the nervous system does the rest.
[docs/science.md](docs/science.md) lists every model assumption with its source, what was measured in the running
simulator, and what does not work.

## What you can do

- **Add animals**: drag a species from the list on the left into the tank, or press + and click the spot. Larvae live in
  the seawater pool. Every animal in the tank has a row in that list: click it to select the animal, and use the
  buttons on the row to pin the camera to it or remove it. A ring marks the animal for a few seconds when you pick it
  from the list.
- **Move things**: pick up a pebble, a twig, a leaf, a candy or a piece of fruit and put it down in front of an animal. They
  are real bodies: let go, they fall under gravity and land. An animal that stood on one falls when you take it away.
- **Experiment**: touch an animal, place sugar, syrup, salt, quinine, vinegar, yeast, bacteria or odours, hold a heat
  probe or a light beam, tap the glass, puff air, play a tone.
- **Change the environment**: air and water temperature, humidity, soil moisture, air flow, lamp intensity and spectrum
  (UV, blue, green, red), day–night cycle, salinity.
- **Look inside**: the inspector shows behaviour, sense readings and live activity of neural populations; *Stim*
  activates a population optogenetically. Animals look as they do in life until you switch from *Natural* to *Nervous
  system*, which shows the cell bodies and the nerve fibres of every animal, both lit by their own activity; two buttons
  in its legend show either layer alone.
- **Listen**: flies' wing beats, the water, taps; the bio-acoustic monitor makes the animals' substrate vibrations audible.

## Controls

| | |
|---|---|
| Drag · right drag · wheel | turn the view about the point under the pointer · move it · zoom toward the pointer (the spot stays under it) |
| Two fingers | pinch to zoom about the midpoint, drag to move the view; one finger turns it |
| W A S D · Q E | glide · down, up |
| Click · double-click | select an animal · pin the camera to it, or fly to a spot |
| Drag a thing | move a pebble, twig, leaf or food |
| F · Home · Esc | pin the selection · whole tank · release the pinned animal, cancel |
| V T P H L K G X | select, touch, pipette, heat, light, tap, air, remove |
| Space · 1–5 · N · M · Tab · ? | pause · speed · natural or nervous-system view · bio-acoustics · side panels · help |
| Delete | remove the selected animal |

## Building

Unity 6000.7 (URP, WebGPU). Open the project, then the scene `Assets/Scenes/Main.unity`.

- `SynapseWorld › Rebuild Project Setup` regenerates configs, render settings and the scene.
- Build for **Web**; the build in `site/` is what is published.
- Connectome data: `cd tools/connectome && npm install && npm run fetch && npm run build` (see its README).

## Credits

Connectomes: Cook et al. 2019 (*Nature*); Dorkenwald et al. 2024, Schlegel et al. 2024, Matsliah et al. 2024 (*Nature*,
FlyWire); Shiu et al. 2024 (*Nature*, brain model, MIT); Ryan, Lu & Meinertzhagen 2016 (*eLife*, CC BY); Verasztó et
al. 2025 (*eLife*, CC BY; data repository GPL-3.0); OpenWorm c302 and CElegansNeuroML (MIT); Fenyves et al. 2020 (*PLoS
Comput Biol*); Wicks, Roehrig & Rankin 1996 and Chalfie et al. 1985 (*J Neurosci*, touch circuit). Typeface: IBM Plex
(SIL Open Font License).
