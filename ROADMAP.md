# Hyderabad Rush | North Edition
- [ ] V1 Suchitra. Verify ride, collision, traffic, visuals and packaged desktop launch before tagging.
- [ ] V2 Connected districts. Verify route continuity, starts and streaming.
- [ ] V3 All local OSM footprints. Verify coverage, frame rate, replay and release.
## Architecture
Astra owns extraction, engine, vehicles, UI, testing and releases. Opus owns world.js and art/ exclusively. Three.js ES modules bundled with esbuild for desktop. Metres, Y up, X east, Z south. world.js exports buildWorld(scene, data) returning optional update(dt,playerPosition). data.roads entries {points:[[x,z]],width,name}, buildings {points:[[x,z]],height}, data.seed numeric. Astra creates roads, lighting and sky. Opus creates surroundings.
