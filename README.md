# Hyderabad Rush | North Edition
A first-person riding game on the real street map of North Hyderabad: Suchitra, Kompally, Pet Basheerabad, Alwal, Bolarum, Bowenpally, Jeedimetla and Quthbullapur.

![Suchitra Junction after rain](docs/screenshots/suchitra-wet-road.jpg)

## Play
Run `Builds/HyderabadRush/HyderabadRush.exe` (Windows, DirectX 11). Choose a start, then **Free Roam** or **Rush Hour**.

| Key | Action | Key | Action |
|---|---|---|---|
| W / Up | Throttle | V | Switch motorcycle / auto-rickshaw |
| S / Down | Front brake | C | Look back |
| Space | Rear brake | R | Reset to lane |
| A D / Left Right | Steer | F9 | Replay the last 60 s |
| H | Horn | F10 | Cinematic camera |
| Esc | Menu and graphics quality | | |

## Build
Needs Unity 6000.3.31f1; Blender 5.3 only to change models. The generated map and models are in the repository.

    bash tools/unity.sh setup    # materials, model import settings, scene
    bash tools/unity.sh build    # writes Builds/HyderabadRush
    bash tools/unity.sh test     # EditMode tests
    bash tools/unity.sh probe    # quick pictures of every model, in Builds/probe
    bash tools/shots.sh name 24  # the game rides itself and saves screenshots
    bash tools/perf.sh "" props  # frame timing, optionally with one effect off

`-start "Alwal"`, `-vehicle auto`, `-rush` and `-keys W4,WD1,S2` (scripted keys and seconds) also work on the game itself.

## How it works
- **Map.** `tools/fetch-osm.sh` caches OpenStreetMap; `tools/extract.mjs` turns it into a road graph and 256 m building tiles in metres around Suchitra Junction.
- **Buildings.** `TileBuilder` extrudes each mapped footprint on worker threads and adds windows, balconies, sunshades, shopfronts, water tanks, wires and compound walls. Military land is left empty.
- **Streaming.** Tiles load around the rider and are uploaded within about 2 ms per frame. Trees, parked bikes and street clutter are instanced with detail levels by distance.
- **Traffic.** Vehicles follow lanes on the left, keep a safe gap, obey signals, yield, overtake, and filter if they are two-wheelers. Most are kept on the rider's own road.
- **Riding.** Throttle, two brakes, wet grip, lean and dive run at 50 Hz with a smoothed camera; collisions sweep a box and slide along obstacles.
- **Wet road.** A half-height mirrored camera feeds puddles and damp asphalt.

## What is real and what is estimated
Road layout and mapped building footprints come from OpenStreetMap. These parts are **not** surveyed:
- Heights of nearly all buildings (OSM has them for under 100).
- All facades, paint and shop names. They are invented, not copies of real shops.
- Shop rows along main roads where OSM has no building. In code they are marked `estimated`, with ids starting `f`.
- Signals, poles, trees and street clutter.

## Known limits
- The ground is flat, and flyovers and underpasses are drawn at street level.
- No named landmarks yet. Pedestrians cannot be hit.
- Smaller colonies have bare ground between houses and sparse detail.
- Loading new tiles can still cause a short frame drop.

Measured on an RTX 3050 Laptop, 1600x900, high quality: about 70 fps average, 42 fps for the slowest 1% of frames.

Licences and credits: [ATTRIBUTION.md](ATTRIBUTION.md). Plan: [ROADMAP.md](ROADMAP.md).
