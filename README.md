# Chowrastha
A first-person riding game on the real street map of North Hyderabad: Suchitra, Kompally, Pet Basheerabad, Alwal, Bolarum, Bowenpally, Jeedimetla and Quthbullapur. This is version 2. Version 1 was called Hyderabad Rush, versions 1.1 and 1.2 Mana City, 6 PM. A chowrastha is a place where four roads meet.

![Suchitra Junction](docs/screenshots/v2-suchitra.jpg)

## Play
Download the game from [Releases](https://github.com/ManishAdithya/ManaCity/releases) and follow the [installation guide](docs/INSTALL.md). What changed in each version is in the [changelog](CHANGELOG.md).

Run `Chowrastha.exe` (Windows, DirectX 11). Choose a start, then **Free roam**, or **Rush hour**: reach the destination before the clock runs out, without crashing, jumping a red light or riding on the wrong side.

| Key | Action | Key | Action |
|---|---|---|---|
| W / Up | Throttle | M | Map: find a place and ride there |
| S / Down | Front brake | V | Switch motorcycle / auto-rickshaw |
| Space | Rear brake | C | Look back |
| B | Roll back / reverse gear | F9 | Replay the last 60 s |
| A D / Left Right | Steer | F10 | Cinematic camera |
| H | Horn | F8 | Show less, or hide the display |
| R | Reset to lane | F1 | All keys, also the **Controls** button at the top |
| Esc | Pause | | |

Every key except Esc can be changed in Settings > Controls.

| | |
|---|---|
| ![Main menu](docs/screenshots/v2-menu.jpg) | ![Riding display](docs/screenshots/v2-riding.jpg) |
| ![Map and route](docs/screenshots/v2-map.jpg) | ![Settings](docs/screenshots/v2-settings.jpg) |

## New in 2
- A new name and a new interface: menu, riding display, map with search and directions, pause, settings and keys you can change.
- Places are named the way people here say them, like "Suchitra, towards Kompally". The list is `Game/Assets/StreamingAssets/World/areas.txt` and can be edited.
- Suchitra, Kompally, Pet Basheerabad, the highway from Bowenpally and the roads to Alwal, rebuilt by hand from street photos.
- 45,000 more buildings from open building outlines.
- Hyderabad traffic: city buses, black-top autos, goods autos, evening queues and people crossing.
- Engine sounds that follow throttle, gear and load, and no background noise.
- Dry, dusty roads, trees that keep their shape, and nothing standing inside walls or poles.

| | |
|---|---|
| ![Kompally](docs/screenshots/v2-kompally.jpg) | ![Bowenpally highway](docs/screenshots/v2-bowenpally.jpg) |
| ![Old Alwal Road](docs/screenshots/v2-oldalwal.jpg) | ![Siddipet Road](docs/screenshots/v2-siddipet.jpg) |

The pictures were taken in the game with a fixed camera.

## Build
Needs Unity 6000.3.31f1; Blender 5.3 only to change models. The generated map and models are in the repository.

    bash tools/unity.sh setup    # materials, model import settings, scene
    bash tools/unity.sh build    # writes Builds/V2
    bash tools/unity.sh ui       # builds only the screens, then the game
    bash tools/unity.sh test     # EditMode tests
    bash tools/unity.sh probe    # quick pictures of every model, in Builds/probe
    bash tools/unity.sh audit    # drives a box down every mapped road and turn
    bash tools/traffic.sh name   # watches every vehicle for 3 minutes at 9 places
    bash tools/trace.sh name     # records every frame at all 8 starts
    bash tools/shots.sh name 24  # the game rides itself and saves screenshots
    bash tools/screens.sh name menu@2,map@6 -menu -press Return@4   # pictures of the screens
    bash tools/perf.sh "" props  # frame timing, optionally with one effect off
    node tools/fetch-assets.mjs  # source art, only for rebuilding models

Options of the game itself:

| Option | Effect |
|---|---|
| `-start "Alwal"`, `-vehicle auto`, `-rush` | choose the ride |
| `-destination Kompally` or `-destination "204,529"` | set a route to a place or to map metres |
| `-autoplay`, `-seconds 40` | the game rides itself, then quits |
| `-keys W4,WD1,S2` and `-press M@5,H@20+2` | scripted riding, and single key presses at a time, or held for some seconds |
| `-menuMove 4` | seconds each camera move behind the menu takes (19) |
| `-menu`, `-click 1200,500@4`, `-type "Alwal@6"` | stay in the menu, click there, write in the search field of the map |
| `-checks`, `-checkTraffic` | test reversing, scoring, mirrors and signals, results in the log |
| `-camera x,y,z,yaw,pitch` | a fixed camera, `x` must not be negative |
| `-record ride.mp4 -recordSeconds 45` | film the game in real time (needs ffmpeg and an NVIDIA GPU) |

The 45-second film is made with `-autoplay -rush -destination "204,529" -record ride.mp4`.

## How it works
- **Map.** `tools/fetch-osm.sh` caches OpenStreetMap; `tools/extract.mjs` turns it into a road graph and 256 m building tiles in metres around Suchitra Circle.
- **Streets.** `TileBuilder` extrudes each mapped footprint on worker threads and adds windows, shops, balconies, walls, gates, paving and wires. Military land is left empty.
- **Streaming.** Tiles load around the rider within about 2 ms per frame. Every tree, parked vehicle and prop picks its own detail level, and is drawn in groups.
- **Traffic.** Vehicles follow lanes on the left, keep a safe gap, obey signals, yield, overtake, and filter if they are two-wheelers.
- **Interface.** `UiPrefabs.cs` builds the screens as prefabs from the Chowrastha design kit; `HR.UI` binds them to the ride. Both maps are drawn from the same road graph that traffic and routes use. Telugu names are shaped by a browser engine beforehand (`art/ui/names.mjs`), because the text system of the engine cannot join Telugu letters.
- **Riding.** Throttle, two brakes, wet grip, lean and dive run at 50 Hz with a smoothed camera; collisions sweep a box and slide along obstacles.
- **Wet road.** A low-resolution mirrored camera feeds the puddles.

## What is real and what is estimated
Road layout, mapped footprints and the position of named public places come from OpenStreetMap, and further footprints from Microsoft. These parts are **not** surveyed:
- Heights of most buildings. Around Suchitra they are measured from open data, elsewhere estimated.
- All facades, walls, paint and most shop names. They are invented, not copies of real buildings.
- Which building carries a named board: it is the mapped building nearest to the place.
- The places built by hand are approximations made by eye from street photos: colours, boards and proportions, not measured copies. Positions are good to about 8 m. Depths, back sides and many heights are estimated.
- The photos are not all from one year. Kompally and the Bowenpally highway follow photos from June 2024, Siddipet Road from February 2020, and the flyover works a later state. Shops may have changed since.
- Boards that could not be read in a photo carry general wording, and poster and advertisement texts are invented.
- Bolarum, Jeedimetla, Quthbullapur and the lanes away from the main roads have few or no street photos behind them. They mostly follow the map and a local style.
  - Shop rows along main roads where OSM has no building. In code they are marked `estimated`, with ids starting `f`.
- Signals, poles, trees and street clutter.

## Known limits
- The look does not reach real footage. Facades up close, tree leaves and people still look like a game.
- The ground is flat. Bridges and underpasses are drawn at street level; only the unfinished flyover stands above the road, and it cannot be ridden.
- In crowded junctions some vehicles still brake sharply, and now and then one stops for a moment without a clear reason.
- The clock starts at 6 pm and runs with the ride, but the light stays that of early evening.
- Arrival times are estimates from the speed of each road, not from the traffic of the moment.
- Only the keyboard rides; the mouse works in the menus and on the map. There is no controller support.
- Pedestrians cannot be hit, and the figure in outside views does not move with the bars.
- Four of the 29 mapped petrol bunks have no room for a canopy and are left out.
- The railway crossings have no gates and no trains run.
- The self-riding mode stays on the highway and does not follow a route that turns off.

## Tests
- **Roads.** A box the size of a vehicle is driven down all mapped roads: 31,364 mapped road pieces and 118,717 turns checked, none blocked.
- **Traffic.** Every vehicle watched for 3 minutes at 9 places. No vehicle stood for over a minute, none crossed on red, and none overlapped; the longest wait away from a red light was 27 seconds. Behind a rider who stands still in the lane, checked at three places, it was 40 seconds. A vehicle that is stuck for 25 seconds out of your sight is replaced. Two of the places, Alwal and Quthbullapur, had no signal to test. Two 10-minute runs, at Suchitra and Bowenpally, also passed, with a longest wait of 47 seconds at Bowenpally.
- **Frame rate.** One computer: Intel Core i5-12500H, NVIDIA RTX 3050 Laptop GPU (4 GB), 16 GB memory, Windows 11. 1920x1080, high quality, 22 seconds of self-riding from each of the 8 starts, 29 December 2026. "Late" is the share of frames that missed their turn on the screen.

| | Average fps | Slowest 1% of frames | Late frames | Graphics card per frame | Worst frame, average of the starts |
|---|---|---|---|---|---|
| Version 1.2 | 59.8 | 48.4 | 1.2% | 13.2 ms | 32 ms |
| Version 2 | 60.0 | 60.0 | 0% | 10.3 ms | 17 ms |

Both versions are held at 60 fps on purpose (Settings > Frame pace can lift this). The table shows the run of the finished build. Single hitches still happen now and then: in four further runs at Suchitra Junction the same day, the worst frames were 125, 33, 83 and 25 ms. The game itself was not busy in those frames, so other programs may be the cause, but that is not proven.

## Releases
`bash tools/release.sh all v2.0.0` packs a finished build into a ZIP, unpacks it in a folder outside the repository, compares every file, lets the game ride itself there, and creates a GitHub release **draft** from `docs/releases/v2.0.0.md`. It never publishes. For a new version: tag it, add one line to the script and write its notes.

Licences and credits: [ATTRIBUTION.md](ATTRIBUTION.md). Plan: [ROADMAP.md](ROADMAP.md).
