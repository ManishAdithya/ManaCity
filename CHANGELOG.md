# Changelog
All finished versions of the game. Newest first. Dates are when the version was tagged.

## [3.0.1] - 2026-12-30: Steady hands
Vehicles drive straight, the well-known places of the area are on the map and on the street, and slower computers get a smoother and cleaner picture.

### Fixed
- **Vehicles no longer swing from side to side.** The drivers steered harder than they could straighten up again, so after a bend scooters, autos, cars and lorries weaved along the road, some of them by more than 60 degrees. They now start to turn a little before a bend and settle on their line. The traffic test measures this from now on; it was blind to it before.
- Drivers go back to the middle of their lane gently, and no longer twitch where the mapped road gets wider or narrower. A motorcycle squeezing past you no longer jerks from side to side.
- **White flashes on low quality.** Single broken pixels on overhead wires were blown up by the glow into large white spots.
- On low quality the mirrors were blank, or black on an Intel graphics chip. They now show the road.

### Added
- **Known places.** 174 well-known places, chosen by hand from OpenStreetMap: police stations, schools and colleges, hospitals, railway stations, theatres, malls and shops, markets, function halls, churches, lakes and parks. The small map shows a symbol for each of them and names the nearest, the big map and the search know them all.
- **Buildings that look like what they are.** 135 of these places now have a building of their kind with the right name on it: schools with open corridors, police stations with blue and red bands, hospitals, theatres, markets, function halls, and 8 railway stations with platforms. 41 have their gate on the road. Positions and names are real, the shapes are typical of their kind and not portraits.
- Alwal Lake, Ramaram Cheruvu and a third lake have their water. They were missing because the map stores them in another way than the rest.
- Boards of well-known shops and banks in their familiar colours and lettering. No official logo is used.
- The search finds "St Anns" as well as "St. Ann's".
- **The picture quality finds its level.** When the first ride is not smooth, the game lowers the picture quality by itself and says so. It never touches a quality that you have chosen.
- Launch options `-quality 0` to `2` and `-ease`, for testing.

## [3.0.0] - 2026-12-30: Free to ride
The final version. No clock, no points, no task: choose a place and ride. The ground has its real shape, every street has more of its own character, and there is morning, evening, sunset, night and monsoon.

### Added
- **Real ground.** Slopes and dips from an open height model, for roads, buildings, traffic, people and the rider alike.
- **Three storeys of road.** Flyovers you can ride over and under, underpasses that dip below the railway, railway bridges with steel girders, and road bridges with railings. The unfinished flyover at Kompally stays closed.
- **Four times of day**: a clear blue-sky morning, evening, sunset and night, and **monsoon** in any of them, with rain, wet roads, mirrored lamps and darker plaster. All optional, in the menu and in the settings.
- **Night.** Street lamps, lit shops, lit windows, headlamps and tail lamps of all vehicles.
- **Photo mode** (P): the ride stands still while you fly a free camera, change the field of view, hide the display and save pictures.
- **Colours, storeys and fronts of 1,216 real buildings**, read by eye from open street photos in all eight areas. Each has its photo noted in `fronts.txt`. All other fronts are estimates.
- House fronts for quiet streets: gates, compound walls, balconies with grilles, outside stairs, water tanks, tiled and grooved plaster, sheds and shutters, so that neighbours differ.
- **400 more fronts**, read from open photo drives of 2019 to 2026: Quthbullapur, the lanes between it and Suchitra, Gajularamaram Road, the lanes and shops south of Alwal, and Macha Bolarum. The wide road through Quthbullapur has a painted double line instead of a divider.
- **Green growth along the lanes**: weeds and low wild plants at the foot of walls, as in the photos.
- **The main street of Bowenpally** after an open photo drive: 62 buildings, the long cantonment wall with its old trees, and grey dividers.
- Asphalt in the neutral grey of the street photos instead of sandy beige.
- Cement lanes, dusty side roads without kerbs, and earthy edges between the asphalt and the shops on most main roads, as street photos show them.
- Boards and banners on the first floors of shopping streets.
- Women in sarees and salwar kameez, men in lungis, on the pavements.
- Riders put a foot down when they stop, lie into bends, look round and brace when braking.
- Local cattle: buffaloes and humped zebu cows with their real coats.
- Women in sarees riding pillion, sitting sideways, and families in the back of autos.
- Speed breakers before bigger roads and along colony streets, felt when you ride over them. The map knows only two, so their places are guesses.
- **Street sound**: birds and crows by day, crickets and dogs at night, passing vehicles, shutters near shops, distant trains near the railway, rain and thunder. Single sounds with silence between them, all made by the game itself.
- Wet roads: longer braking for you, more distance and lower speed in the traffic, fewer people outside.
- Slab-covered side drains along many lanes, with a slab missing here and there.
- Turn restrictions, water tanks and gates from OpenStreetMap.

### Changed
- **Rush hour is no longer a race.** It is only a level of traffic in the settings. Points, timers and penalties are gone.
- Routes keep to legal turns, avoid needless U-turns, begin and end in the middle of a road piece, and follow you when you leave them. The self-riding mode follows any route, also into small streets.
- Traffic looks further ahead: it brakes for queues, bends and speed breakers earlier, bikes filter to the stop line, buses and autos pull in to the kerb and leave again, and people cross in groups while vehicles wait. A driver claims a junction early, so the others brake in time instead of stopping dead at the line, and a wedged junction frees itself.
- More parked two-wheelers and more people in the lanes. Rain puddles are dark water with soft edges, and wet roads at night catch the headlamp.
- A headlamp beam that reaches down the road and has a flat upper edge, instead of a round spot before the wheel.
- Each wheel of your bike or auto answers a speed breaker by itself.
- Trees have one grown trunk instead of joined pieces.

### Fixed
- The rider's hands stay on the grips when the bars turn, the wrists and elbows follow, and the fingers reach for the levers. The arms had been imported without their joints.
- The mirror glass ends inside its frame, and its picture is sharper.
- No roadside tree hides a statue any more, and the cinematic camera rises over autos and buses instead of passing through them.
- Road names are written the way a sign would write them ("Colony Main Road" instead of the map's "colony main rd").
- Walls of flyovers and underpasses stand the right way round and close at every corner.
- Four mapped roads that ran into the ramps of flyovers were moved aside by a few metres (`tools/nudge.mjs`).

## [2.0.0] - 2026-12-29: Chowrastha
A new name, and North Hyderabad made recognisable: rebuilt from street photos, on the same map, with a new interface.

### Added
- New screens in the Chowrastha design: opening logo, loading, main menu with a slow camera moving through the live city behind it, riding display, map, pause and settings.
- Map with search, clickable destinations, directions with distances, arrival time, zoom and scale. The small map shows the route and up to four landmarks near the rider, and turns with the bike or keeps north up. Where few are close, the nearest are pinned to its edge.
- New front for all auto-rickshaws after photos of autos in Hyderabad: narrower and taller cab, dark mask with two headlamps, caged indicators, number plate, valance and wide mudguard.
- A Controls button at the top of every screen, also on F1, that opens the list of keys and leads back to the ride.
- Sculpted figures for the statues of Indira Gandhi (with her island), Dr. Ambedkar, Mahatma Gandhi, Telangana Thalli and the golden figure at Kompally.
- Full-face and open-face helmets for all riders, modelled after photos of real ones, with visors, vents, painted stripes and straps.
- New cabs for all lorries: two-pane windscreen, wide grille, painted bumper and "Goods Carrier" board.
- Settings that are kept: picture quality, frame pace, window size, brightness, camera shake, riding display and its size, key hints, Telugu names, and four volumes.
- Every key except Esc can be changed, with a warning when a key is already in use.
- Areas people know come first in all names and directions. Telugu names for the main areas, which can be switched off.
- Suchitra Junction and its approaches, Kompally, Pet Basheerabad, the highway from Bowenpally, Suchitra Road with Loyola College, Old Alwal and Siddipet Road at Lothkunta, built by hand from street photos.
- 45,000 buildings from open building outlines, and measured heights around Suchitra.
- City buses, black-top autos, goods autos, a box truck, a water tanker, and more cars. Evening queues, kerb stops and people crossing.
- Engine sounds for both vehicles that follow throttle, gear and load, and separate sounds for wind, tyres, brakes, horn and knocks.
- Three new kinds of tree, stone walls, old concrete poles with cables, hedge dividers and lit shop interiors.

### Changed
- The game is called Chowrastha, and its program `Chowrastha.exe`. Settings of older versions are not carried over.
- A destination is also reached from the road beside it that runs the same way.
- Dry, dusty roads with small puddles instead of mirrors.
- Each main road has its own divider, walls and roadside.
- The graphics card needs less time per frame than in 1.2.

### Fixed
- Vehicles, cows and street furniture stood inside walls, poles and each other.
- Trees, palms, hedges and bushes changed shape or size as you came closer.
- Vehicles slid sideways while standing, and swerved back and forth beside the rider.
- Vehicles piled up behind a rider who stood still, also behind the main menu.
- The destination board of the city buses was cut off at the edge.
- A constant noise while riding.
- Map tiles crossed by a very long road could take up to 30 seconds to appear.
- Vehicles turned in front of others that were about to stop in their path.

## [1.2.0] - 2026-12-28: Mana City, 6 PM
Stability, frame rate and local detail on the same map.

### Added
- More than 30 real places around Suchitra, HT Road, Cine Planet Road and Kompally, built by hand from street photos: malls, hospitals, colleges, banks, showrooms, restaurants and shops, with their present names. Plain lettering, no logos.
- These places on the full map (`M`), replacing outdated mapped names.
- Real road dividers: planted walls with chevrons, tree-lined service strips, and the flyover works with deck, ramp, piers and launching girder.
- High-tension power lines, the railway, petrol bunks, temples, mosques and churches at their mapped positions.
- Boards with real mapped names across the map, new wall finishes, and new shop fronts.
- A Quit button.

### Changed
- Buildings and streets hidden behind other buildings are not drawn, and new streets are prepared off the main thread. The game now holds a steady 60 fps on the test laptop.
- The highway is one-way on each side throughout, lanes are smoother, and boards face the road.
- Streets are loaded before the ride starts.

### Fixed
- Every mapped road and turn is clear of buildings, walls and posts, including the house in the lane at Quthbullapur. Dead ends that should join are joined.
- Traffic no longer locks up at junctions: vehicles check for room beyond the junction, give way in turn, and back out of a standoff.
- Narrow lanes take one vehicle at a time.
- Scooter wheels wobbled, and the pickup's load bed stood to one side.
- Black patches in some puddle reflections.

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
