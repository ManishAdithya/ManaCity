# Hyderabad Rush | North Edition

## Checklist
- [x] V1 Suchitra: ride, collisions, traffic, wet-road visuals, desktop build. Tagged `v1`; checked with scripted rides from all 8 starts.
- [ ] V2 Connected districts: streaming, navigation, start selector, minimap. Tag `v2`.
- [ ] V3 Every mapped footprint, landmarks, replay route, measured frame rate, README. Tag `v3`.

## Decisions
- Unity 6000.3.31f1, URP, project in `Game/`. Blender for vehicles and props. Target: RTX 3050 Laptop, 16 GB RAM, 1080p.
- Data: `tools/fetch-osm.sh` caches OSM; `tools/extract.mjs` writes `StreamingAssets/World` (road graph + 256 m building tiles). Origin Suchitra Junction, X east, Z north, flat ground.
- DirectX 11 only: Unity's D3D12 runtime crashes on exit on the development laptop.
- Main roads get estimated shop rows where OSM has no building (`CityIndex.Frontage`).
- Nearly all building heights are estimates (`estimated: true`); OSM has them for under 100 buildings.
- No scene editing: `Bootstrap` starts every `IGameSystem`. Shared state goes through `Hub`.
- Quality target: low sun, wet asphalt, dense two-wheelers and autos, working mirrors, OSM minimap (from the reference recording).

## Ownership
| Path | Owner |
|---|---|
| `Assets/HR/Game` (vehicles, traffic, pedestrian movement, signals, camera, HUD, audio) | Astra |
| `Assets/HR/World`, `Assets/HR/Editor`, `Assets/Resources`, `art/` (roads, buildings, lighting, models) | Opus |
| `Assets/HR/Core`, `tools/`, this file | Opus; Astra proposes changes in its report |
