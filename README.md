# Mana City, 6 PM
A first-person riding game on the real street map of North Hyderabad: Suchitra, Kompally, Pet Basheerabad, Alwal, Bolarum, Bowenpally, Jeedimetla and Quthbullapur. This is version 1.2. Version 1 was called Hyderabad Rush.

![Riding north from Suchitra Circle](docs/screenshots/v1.2-suchitra.jpg)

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

## New in 1.2
- A steady 60 fps on the test laptop, with almost no stutter.
- Every mapped road and turn is clear of buildings and posts.
- Traffic no longer locks up at junctions.
- More than 30 real places around Suchitra, HT Road, Cine Planet Road and Kompally, built by hand from street photos and shown on the map.
- Real dividers, the flyover works, power lines, the railway, petrol bunks and places of worship.

| | |
|---|---|
| ![Vijetha](docs/screenshots/v1.2-vijetha.jpg) | ![Resonance on HT Road](docs/screenshots/v1.2-resonance.jpg) |
| ![Kompally](docs/screenshots/v1.2-royaloak.jpg) | ![Flyover works](docs/screenshots/v1.2-flyover.jpg) |

The pictures of single places were taken in the game with a fixed camera.

## Build
Needs Unity 6000.3.31f1; Blender 5.3 only to change models. The generated map and models are in the repository.

    bash tools/unity.sh setup    # materials, model import settings, scene
    bash tools/unity.sh build    # writes Builds/V1.2
    bash tools/unity.sh test     # EditMode tests
    bash tools/unity.sh probe    # quick pictures of every model, in Builds/probe
    bash tools/unity.sh audit    # drives a box down every mapped road and turn
    bash tools/traffic.sh name   # watches every vehicle for 3 minutes at 9 places
    bash tools/trace.sh name     # records every frame at all 8 starts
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
- The places built by hand are approximations made by eye from street photos: colours, boards and proportions, not measured copies. Some positions are estimated, such as the Royal Meadows gate, KIMS, Urban Casa and Solis, and so are the ends of the flyover deck.
- Shop rows along main roads where OSM has no building. In code they are marked `estimated`, with ids starting `f`.
- Signals, poles, trees and street clutter.

## Known limits
- The look does not reach real footage. Facades up close, tree leaves and people still look like a game.
- The ground is flat. Bridges and underpasses are drawn at street level; only the unfinished flyover stands above the road, and it cannot be ridden.
- Pedestrians cannot be hit, and the figure in outside views does not move with the bars.
- Four of the 29 mapped petrol bunks have no room for a canopy and are left out.
- At Bowenpally a long queue can form behind you if you stop in the lane.
- The railway crossings have no gates and no trains run.
- The self-riding mode stays on the highway and does not follow a route that turns off.

## Tests
- **Roads.** A box the size of a vehicle is driven down all 31,371 mapped road pieces and 118,731 turns: none is blocked.
- **Traffic.** Every vehicle is watched for 3 minutes at 9 places. No vehicle stood for over a minute except at a red light, none crossed on red, and none overlapped; the longest wait was 34 seconds. Two 10-minute runs, at Suchitra and Bowenpally, also passed, with a longest wait of 59 seconds at Bowenpally. A vehicle that is stuck for 25 seconds out of your sight is replaced.
- **Frame rate.** RTX 3050 Laptop, 1920x1080, high quality, 22 seconds of self-riding from each of the 8 starts, 28 December 2026. "Late" is the share of frames that missed their turn on the screen.

| | Average fps | Slowest 1% of frames | Late frames | Worst frame |
|---|---|---|---|---|
| Version 1.1 | 65.0 | 39.3 | 4.9% | 33 ms |
| Version 1.2 | 60.0 | 57.0 | 0.1% | 25 ms |

Version 1.2 is held at 60 fps on purpose (the pause menu can lift this), because an even pace looks smoother than a higher average with stutters. The version 1.1 used here also has the repaired map, so that both ride the same roads. A second set of rides on the release build gave 59.9 fps, 53.5 fps for the slowest 1%, and one single hitch of 242 ms at Suchitra that did not come back in three repeats.

## Releases
`bash tools/release.sh all v1.1.0` packs a finished build into a ZIP, unpacks it in a folder outside the repository, compares every file, lets the game ride itself there, and creates a GitHub release **draft** from `docs/releases/v1.1.0.md`. It never publishes. For a new version: tag it, add one line to the script and write its notes.

Licences and credits: [ATTRIBUTION.md](ATTRIBUTION.md). Plan: [ROADMAP.md](ROADMAP.md).
