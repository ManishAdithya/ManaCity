# Source of the website

[chowrastha.vercel.app](https://chowrastha.vercel.app) is the folder `site`. Its page draws the city live in 3D with [three.js](https://threejs.org). The code for that is in `web/src`.

```
cd web
npm install
npm run build        # writes site/app.js
```

| File | What it does |
|---|---|
| `src/main.js` | Loads everything, moves the camera with the scroll position, draws each picture |
| `src/page.js` | Texts, search, photo mode, install guide, download button |
| `src/city.js` | Roads, highway and 120,800 buildings as simple boxes |
| `src/junction.js` | Suchitra Junction with the streets, buildings and boards of the game |
| `src/garage.js` | The motorcycle and the auto that put themselves together |
| `src/things.js`, `src/props.js` | Letters, hoardings, traffic, rider, trees, lamps |
| `src/sky.js`, `src/post.js` | Light from evening to night, glow, colours |

## Data
The files in `site/data` come from the game. Run these from the root of the repository; they need the game's files and write to `Builds/web3`:

| Script | Result |
|---|---|
| `node web/data/city.mjs`, then `node web/data/letters.mjs` | Buildings, roads and 3D letters |
| `node web/data/mats.mjs`, `node web/data/ybr.mjs`, Blender with `web/data/models.py`, then `node web/data/models.mjs` | Motorcycle, auto, rider and traffic |
| `bash tools/unity.sh web`, then `node web/data/junction.mjs` | Suchitra Junction |

`city.mjs` also reads the outlines of the 3D letters. They were made for the trailer and are not in this repository.

Phones and computers that cannot show the 3D page, or that ask for less movement, get `site/simple`.

Sources and licences of the models are in [ATTRIBUTION.md](../ATTRIBUTION.md).
