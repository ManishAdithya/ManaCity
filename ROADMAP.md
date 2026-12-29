# Chowrastha

## Checklist
- [x] V1 Suchitra: ride, collisions, traffic, wet-road visuals, desktop build. Tagged `v1`; checked with scripted rides from all 8 starts.
- [x] V1.1 "Mana City, 6 PM": realism and gameplay polish, same map. Tagged `v1.1.0`, build in `Builds/V1.1`. `Builds/HyderabadRush` is V1 and must not change (checksums in `Builds/V1.sha256`). Results and limits are in the README. Waiting for review before V2.
- [x] V1.2 stability pass: clear roads, no traffic deadlocks, steady 60 fps, real places from street photos. Tag `v1.2.0`, build in `Builds/V1.2`. Results and limits are in the README. Waiting for review before V2.
- [x] V2: Suchitra, Kompally, Pet Basheerabad, the Bowenpally highway and the Alwal roads rebuilt from street photos; new traffic and sound; new name and interface from the Chowrastha design kit. Tag `v2.0.0`, build in `Builds/V2`. Waiting for review before V3.
- [x] V3, the final version: free exploration of North Hyderabad. Real ground heights, flyovers, underpasses and railway bridges; every mapped building with more character; morning, evening, sunset, night and monsoon; photo mode; better routes, traffic and movement; measured frame rate and long rides. Tag `v3.0.0`, build in `Builds/V3`. Release draft waits for review. `Builds/V2` must not change (checksums in `Builds/V2.sha256`). No fuel, fares, timers, scores, missions or penalties.

## Decisions
- Unity 6000.3.31f1, URP, project in `Game/`. Blender for vehicles and props. Target: RTX 3050 Laptop, 16 GB RAM, 1080p.
- Data: `tools/fetch-osm.sh` caches OSM; `tools/extract.mjs` writes `StreamingAssets/World` (road graph + 256 m building tiles). Origin Suchitra Circle, X east, Z north.
- Flat simulation, lifted drawing (V3): physics, traffic, people, routes and the map think on a flat plane. Only what is drawn or heard is raised onto the real ground, with `Relief.Lift` and `Relief.Tilt` (`Core/Relief.cs`). Flyovers and road bridges are one storey up in the flat world, at y = 60 (`RoadEdge.level`, given by `RoadMath`), so nothing on them meets what is below. Underpasses stay on the ground storey and are only drawn lower.
- `tools/relief.mjs` makes the ground heights from the Copernicus GLO-30 surface model, `tools/extras.mjs` the turn restrictions, water tanks and gates from OSM.
- DirectX 11 only: Unity's D3D12 runtime crashes on exit on the development laptop.
- Main roads get estimated shop rows where OSM has no building (`CityIndex.Frontage`).
- Nearly all building heights are estimates (`estimated: true`); OSM has them for under 100 buildings.
- No scene editing: `Bootstrap` starts every `IGameSystem`. Shared state goes through `Hub`.
- Names on screen: areas and landmarks people know first (`areas.txt`), road and colony names second, English everywhere, Telugu only for main areas and the logo.
- Screens are prefabs written by `UiPrefabs.cs`; change them there, not by hand.
- Quality target: low sun, wet asphalt, dense two-wheelers and autos, working mirrors, OSM minimap (from the reference recording).

## Ownership
| Path | Owner |
|---|---|
| `Assets/HR/Game` except `Vehicle.cs` and `ArmRig.cs` (physics, traffic, signals, pedestrians, camera, mirrors, navigation, audio, tests) | Astra |
| `Assets/HR/UI`, `Assets/ChowrasthaUI`, `Assets/HR/World`, `Assets/HR/Editor`, `Assets/HR/Game/Vehicle.cs`, `Assets/HR/Game/ArmRig.cs`, `Assets/Resources`, `art/` (roads, buildings, lighting, models, hand and lever animation) | Opus |
| `Assets/HR/Core`, `tools/`, this file | Opus; Astra proposes changes in its report |
