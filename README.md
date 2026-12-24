# SynapseWorld

**Behaviour from wiring.** A 3D simulator that runs in the browser, in which four model organisms live in a small
paludarium and behave according to their published synaptic wiring diagrams.

**Open it:** [synapseworld.netlify.app](https://synapseworld.netlify.app) — needs a browser with WebGPU (current Chrome
or Edge, Safari 26, Firefox 141+ on Windows). To run it locally, serve the `site/` folder with any static web server.

![The tank, with the list of animals open](docs/screenshot.png)

![A fruit fly followed while she feeds on a slice of apple, with what she senses](docs/fly.png)

## The animals

| | Wiring diagram | Brain in the simulator |
|---|---|---|
| *Caenorhabditis elegans* — nematode | 302 neurons, 95 muscles (Cook et al. 2019) | graded-potential network with gap junctions |
| *Caenorhabditis elegans* — nematode, male | 514 cells incl. 93 male-specific neurons and the tail muscles (Cook et al. 2019) | graded-potential network with gap junctions |
| *Drosophila melanogaster* — fruit fly | 138,639 neurons, 15.1 million connections (FlyWire v783) | whole-brain spiking network on the GPU (Shiu et al. 2024) |
| *Drosophila melanogaster* — fruit fly, male | 142,087 neurons, 4.1 million connections (male CNS v1.0, Berg et al. 2026) | whole-brain spiking network on the GPU |
| *Ciona intestinalis* — sea squirt larva | 223 neurons, CNS and peripheral (Ryan et al. 2016) | spiking network |
| *Platynereis dumerilii* — ragworm larva | whole body, 1,626 cells incl. muscles and cilia (Verasztó et al. 2025) | spiking network |

Each animal's sense organs turn what is at the place where they are (odours, tastes, touch, looming shapes, light,
temperature, humidity, sound, vibration, air flow) into the activity of identified sensory neurons. Bodies read the
identified motor neurons, effector cells or descending neurons. Nothing tells an animal what to do with a stone or a
drop of syrup: the thing has properties, the animal has receptors, and the nervous system does the rest.
[docs/science.md](docs/science.md) lists every model assumption with its source, what was measured in the running
simulator, and what does not work.

## What you can do

- **Add animals**: open *Animals* on the left, click a card and then a spot in the tank, or drag the card there. Larvae
  live in the seawater pool. Every animal in the tank has a row above the cards: click it to go to the animal and follow
  it.
  The animal you select is outlined and named in a short label; the panel on the right shows what it senses and what
  its neurons do.
- **Mate worms**: put a male in the tank, or select a hermaphrodite and press *Add a mate* to set one beside her.
  Nothing tells him who she is: the ascarosides she leaves along her trail keep him where she has been, he knows her by
  the touch of her cuticle, presses his curled tail to her, backs along her, comes round her head or tail to the side
  her vulva is on and mates, driven by his own wiring diagram. Another male he mostly passes by. Worms are bodies to
  each other: they push one another aside or crawl across, and do not pass through.
- **Mate flies**: put a male fruit fly beside a female, or select her and press *Add a mate*. He turns to a fly he sees,
  taps it with a foreleg, and if it tastes of a female follows her with one wing out and sings, in pulses or a hum that
  you hear when the view is close. A virgin opens to him when he has sung to her for a while; she is mounted, and the
  two stand joined for 23 minutes. Afterwards she lets no male in, and lays her eggs in fruit and in the ground its
  juice has soaked. Both go by their own wiring diagrams; the two steps that are given, from the taste of a female to
  his arousal and from his song to her song neurons, are in the science notes.
- **Follow a life**: a hermaphrodite holds her fertilised eggs, which show through her body, and lays them when her
  egg-laying neurons open the vulva. At 20 °C an egg hatches thirteen hours after it was fertilised; the larva is a
  quarter of her length, grows only where it feeds, on the bacteria, and is adult two days later. *A day later* in an
  animal's panel lets a day pass for it, so that you need not wait: a hermaphrodite lays that day's eggs around her,
  those she laid before hatch, a larva grows, and on the third day of an adult her own sperm is gone.
- **Lead worms by the nose**: put *Butter scent* (diacetyl, which bacteria give off) in the tank and worms nearby work
  their way to it over some minutes, reversing less while the smell rises and more while it falls. A crystal of salt
  draws them in the same way through the ground, up to the strength at which they turn back from it. A hermaphrodite
  without sperm gives off a pheromone into the air that males answer like a smell.
- **Move things**: pick up a pebble, a twig, a leaf, a candy or a piece of fruit and put it down in front of an animal.
  They are real bodies: let go, they fall under gravity and land. An animal that stood on one falls when you take it
  away.
- **Experiment**: touch an animal, place sugar, syrup, salt, quinine, vinegar, yeast, bacteria or odours, hold a heat
  probe or a light beam, tap the glass, puff air, play a tone.
- **Change the environment**: air and water temperature, humidity, soil moisture, air flow, lamp intensity and spectrum
  (UV, blue, green, red), day–night cycle, salinity.
- **Look inside**: the inspector shows behaviour, sense readings and live activity of neural populations; *Excite*
  switches a population on with light, as optogenetics does. Animals look as they do in life until you switch from
  *Natural* to *Nervous system*, which shows the cell bodies and the nerve fibres of every animal, both lit by their own
  activity; two buttons in its legend show either layer alone.
- **Listen**: flies' wing beats and courtship song, the water, taps; the bio-acoustic monitor makes the animals' substrate vibrations
  audible.

## Controls

| | |
|---|---|
| Drag · right drag | turn the view (round a followed animal, all the way round) · move it |
| Wheel, trackpad swipe or pinch | go to the point under the pointer and back: fast from afar, slowing as it nears a followed animal |
| Click · double-click | see what something is · follow an animal, or fly to a spot |
| Drag a thing | move a pebble, twig, leaf or food; the wheel turns it while it is held |
| One finger · two fingers | turn the view · pinch to zoom, drag to move |
| Esc · Delete | put down, let go, deselect · remove what is selected |

The mouse alone does everything. Keys are a shortcut: W A S D Q E glide, the arrows turn, + and − zoom, F follows the
selected animal, Home shows the whole tank, Space pauses, N shows the nervous system, M turns on the bio-acoustic
monitor, ? opens the help.

## Building

Unity 6000.7 (URP, WebGPU). Open the project, then the scene `Assets/Scenes/Main.unity`.

- `SynapseWorld › Rebuild Project Setup` regenerates configs, render settings and the scene.
- Build for **Web**; the build in `site/` is what is published. Its files are named by their content: a new build
  replaces the folder `site/Build` as a whole. The setup has the web player compiled for runtime speed with link-time
  optimisation, which the editor keeps outside the versioned settings; a release build refuses to start without it.
- Connectome data: `cd tools/connectome && npm install && npm run fetch && npm run build` (see its README).

## Credits

Connectomes: Cook et al. 2019 (*Nature*, hermaphrodite and male); Dorkenwald et al. 2024, Schlegel et al. 2024, Matsliah
et al. 2024 (*Nature*, FlyWire); Shiu et al. 2024 (*Nature*, brain model, MIT); Ryan, Lu & Meinertzhagen 2016 (*eLife*,
CC BY); Verasztó et al. 2025 (*eLife*, CC BY; data repository GPL-3.0); Berg et al. 2026 (*Cell*, male CNS connectome
v1.0, CC BY); OpenWorm c302 and CElegansNeuroML (MIT); Fenyves
et al. 2020 (*PLoS Comput Biol*); Wicks, Roehrig & Rankin 1996 and Chalfie et al. 1985 (*J Neurosci*, touch circuit).
Fly bodies: the anatomical model of flybody (Vaxenburg et al. 2025, *Nature*; TuragaLab/flybody, Apache-2.0), rebuilt
for both sexes by `tools/bodies/drosophila.py`; what else is in the project that others made is listed in
[docs/third-party-assets.md](docs/third-party-assets.md). Typeface: IBM Plex (SIL Open Font License).