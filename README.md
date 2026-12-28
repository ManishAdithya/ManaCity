# Mana City, 6 PM
A first-person riding game on the real street map of North Hyderabad: Suchitra, Kompally, Pet Basheerabad, Alwal, Bolarum, Bowenpally, Jeedimetla and Quthbullapur. This is version 1.1. Version 1 was called Hyderabad Rush.

![Riding north from Suchitra Circle](docs/screenshots/v1.1-highway.jpg)

## Play
Download the game from [Releases](https://github.com/ManishAdithya/ManaCity/releases) and follow the [installation guide](docs/INSTALL.md). What changed in each version is in the [changelog](CHANGELOG.md).

Run `ManaCity6PM.exe` (Windows, DirectX 11). Choose a start, then **Free Roam** or **Rush Hour**: reach the destination before the clock runs out, without crashing, jumping a red light or riding on the wrong side.

| Key | Action | Key | Action |
|---|---|---|---|
| W / Up | Throttle | M | Map: pick a place or click a road |
| S / Down | Front brake | V | Switch motorcycle / auto-rickshaw |
| Space | Rear brake | C | Look back |
| B | Roll back / reverse gear | R | Reset to lane |
| A D / Left Right | Steer | F9 | Replay the last 60 s |
| H | Horn | F10 | Cinematic camera |
| Esc | Pause and graphics quality | | |

## New in 1.1
- New motorcycle and auto cockpits, with hands that grip, brake and work the throttle.
- New traffic bodies, riders and a city bus.
- Signals, stop lines and crossings at major junctions, obeyed by traffic.
- Both vehicles can back out of a collision without a reset.
- Evening light, haze, a rebuilt road surface with small puddles, new trees, plot walls and gates, shops on every street front, bus shelters, carts, parked vehicles and people.
- A full map with routes, and a clearer dashboard.

| Version 1 | Version 1.1 |
|---|---|
| ![](docs/screenshots/before-1.jpg) | ![](docs/screenshots/after-1.jpg) |
| ![](docs/screenshots/before-2.jpg) | ![](docs/screenshots/after-2.jpg) |

## Build
Needs Unity 6000.3.31f1; Blender 5.3 only to change models. The generated map and models are in the repository.

    bash tools/unity.sh setup    # materials, model import settings, scene
    bash tools/unity.sh build    # writes Builds/V1.1
    bash tools/unity.sh test     # EditMode tests
    bash tools/unity.sh probe    # quick pictures of every model, in Builds/probe
    bash tools/shots.sh name 24  # the game rides itself and saves screenshots
    bash tools/perf.sh "" props  # frame timing, optionally with one effect off
    node tools/fetch-assets.mjs  # source art, only for rebuilding models

Options of the game itself:

| Option | Effect |
|---|---|
| `-start "Alwal"`, `-vehicle auto`, `-rush` | choose the ride |
| `-destination Kompally` or `-destination "204,529"` | set a route to a place or to map metres |
| `-autoplay`, `-seconds 40` | the game rides itself, then quits |
| `-keys W4,WD1,S2` and `-press M@5,F9@20` | scripted riding, and single key presses at a time |
| `-checks`, `-checkTraffic` | test reversing, scoring, mirrors and signals, results in the log |
| `-camera x,y,z,yaw,pitch` | a fixed camera, `x` must not be negative |
| `-record ride.mp4 -recordSeconds 45` | film the game in real time (needs ffmpeg and an NVIDIA GPU) |

The 45-second film is made with `-autoplay -rush -destination "204,529" -record ride.mp4`.

## How it works
- **Map.** `tools/fetch-osm.sh` caches OpenStreetMap; `tools/extract.mjs` turns it into a road graph and 256 m building tiles in metres around Suchitra Circle.
- **Streets.** `TileBuilder` extrudes each mapped footprint on worker threads and adds windows, shops, balconies, walls, gates, paving and wires. Military land is left empty.
- **Streaming.** Tiles load around the rider within about 2 ms per frame. Every tree, parked vehicle and prop picks its own detail level, and is drawn in groups.
- **Traffic.** Vehicles follow lanes on the left, keep a safe gap, obey signals, yield, overtake, and filter if they are two-wheelers.
- **Riding.** Throttle, two brakes, wet grip, lean and dive run at 50 Hz with a smoothed camera; collisions sweep a box and slide along obstacles.
- **Wet road.** A low-resolution mirrored camera feeds the puddles.

## What is real and what is estimated
Road layout, mapped footprints and the position of named public places come from OpenStreetMap. These parts are **not** surveyed:
- Heights of nearly all buildings (OSM has them for under 100).
- All facades, walls, paint and most shop names. They are invented, not copies of real buildings.
- Which building carries a named board: it is the mapped building nearest to the place.
- Shop rows along main roads where OSM has no building. In code they are marked `estimated`, with ids starting `f`.
- Signals, poles, trees and street clutter.

## Known limits
- The look does not reach real footage. Facades up close, tree leaves and people still look like a game.
- The ground is flat, and flyovers and underpasses are drawn at street level.
- Some mapped roads run too close to mapped buildings. At the Quthbullapur start a house corner stands in the lane and stops the self-riding mode; a player has to steer around it.
- Pedestrians cannot be hit, and the figure in outside views does not move with the bars.
- In one of five long traffic tests, one vehicle stood still for over a minute before it was replaced.
- Two public places can compete for one building, so a board can sit next door to the right plot.
- The self-riding mode stays on the highway and does not follow a route that turns off.

## Frame rate
RTX 3050 Laptop, 1920x1080, high quality, the same 38-second highway ride, runs of both versions alternated on 27 December 2026:

| | Average fps | Slowest 1% of frames |
|---|---|---|
| Version 1 | 64.5, 64.8 | 42.8, 45.2 |
| Version 1.1 | 61.5, 59.6 | 47.6, 48.2 |

The laptop's GPU reaches about 87 °C and slows down. Cooler runs of 1.1 gave 62 to 64 fps; a 110-second ride gave 55 fps, and 53 fps at the lowest. Other starts, 14 seconds each: Alwal 73, Kompally 76, Bowenpally 65, Quthbullapur 65 (standing still for part of it).

## Releases
`bash tools/release.sh all v1.1.0` packs a finished build into a ZIP, unpacks it in a folder outside the repository, compares every file, lets the game ride itself there, and creates a GitHub release **draft** from `docs/releases/v1.1.0.md`. It never publishes. For a new version: tag it, add one line to the script and write its notes.

Licences and credits: [ATTRIBUTION.md](ATTRIBUTION.md). Plan: [ROADMAP.md](ROADMAP.md).
