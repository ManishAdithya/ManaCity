# Changelog
All finished versions of the game. Newest first. Dates are when the version was tagged.

## Unreleased: 1.2
Stability, frame rate and local detail on the same map. Work in progress; see [ROADMAP.md](ROADMAP.md).

## [1.1.0] - 2026-12-27: Mana City, 6 PM
The game got its present name with this version.

### Added
- Reversing: the motorcycle rolls back and the auto-rickshaw has a reverse gear (`B`), so a collision no longer needs a reset.
- A full map (`M`): pick a place or click a road to get a route, with turn guidance, street names and neighbourhood names.
- Stop lines, crossings and signal gantries at major junctions. Buses and autos stop for passengers.
- New motorcycle and auto cockpits, with hands that grip, brake and work the throttle.
- New bodies, paint and number plates for traffic, seated riders, and a city bus.
- Plot walls and gates, bus shelters, push carts, parked vehicles, cows and roadside clutter.
- Boards with the names of a few public places, such as Suchitra Bus Stop, on the nearest mapped building.
- An in-game film recorder and scripted tests, as command-line options.

### Changed
- Evening light and haze, a rebuilt road surface with smaller puddles, and trees built from scanned leaves.
- Shops on every street-facing wall, and long buildings split into differently painted fronts.
- The two mirrors show two different views.
- Wrong-side riding is judged by the carriageway you are on.
- Every tree, parked vehicle and prop picks its own detail level; fewer draw calls and shorter loading stalls.

### Fixed
- No rider visible in the cinematic view.
- False wrong-side warnings where a side road joins the highway.

## [1.0.0] - 2026-12-27: Hyderabad Rush, North Edition
First playable version, tag `v1`.

### Added
- First-person riding by motorcycle or auto-rickshaw on the OpenStreetMap streets of North Hyderabad, with eight starting places.
- Free Roam, and Rush Hour against the clock with points, combos and penalties.
- Streamed city built from mapped building footprints.
- Traffic that keeps left, follows, overtakes and obeys signals; pedestrians on the kerbs.
- Wet roads with reflections, working mirrors, a minimap, horn and engine sound.
- Replay of the last 60 seconds, a cinematic camera and three quality levels.

[1.1.0]: https://github.com/ManishAdithya/ManaCity/compare/v1...v1.1.0
[1.0.0]: https://github.com/ManishAdithya/ManaCity/tree/v1
