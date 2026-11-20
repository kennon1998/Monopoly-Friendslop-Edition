# Changelog

Every change to Monopoly: Friendslop Edition, newest first. Each entry is committed and pushed to `main` with the change itself.

## 2026-11-20: Code cleanup: dead fallbacks and duplicates removed

No change to how the game looks or plays.

### Removed
- **The primitive stand-ins for the city's Blender models** (about 1,700 lines). Every building, prop, vehicle, tree and the colosseum had box-and-cylinder code that only ran if its model file was missing, and every model is in the project, so none of it ever ran. That covers the 22 property buildings, towers, landmark, stations, utilities, fountains, the museum, the jail cell, towers and fences, the Ferris wheel, train, boats, palms, blimp, cars, sale signs, mortgage banners, scaffolds, crane, crates, garden pieces and the procedural tree and palm generator. A missing model now logs an error naming it instead of quietly drawing boxes.
- Materials, helpers and a few members that only those stand-ins used.

### Changed
- **The settings rows** (graphics, sound, gameplay) were written out twice, once for the main menu and once for the in-game menu; both screens now draw the same shared rows. The main menu's first heading now reads Graphics, like the in-game menu, and its rows are a couple of pixels tighter.

### Checked
- A headless Unity build of the board, city, arena, every lot at every level (for sale, houses, hotels, mortgaged) and the jail logs no errors, and gives the same scene as before (renderers, vertices, materials and objects all match).

## 2026-11-19: Jail cell key in Explore City

### Added
- **J in Explore City** drops the jail cell with its inmates, and J again lifts it.

## 2026-11-19: A fuller jail cell

### Changed
- **When the jail cell drops over someone going to jail, 7 to 10 inmates appear inside** (a new count each drop), all in orange jumpsuits (shirts and pants), with skin from pale to black. They talk, wave, pace and do jumping jacks along the walls, and vanish when the cell lifts.
## 2026-11-19: Roam the city once bankrupt, bigger fireworks, livelier building

### Added
- **Roam once bankrupt.** While your seat is bankrupt and the game goes on, the prompt bar shows **V Roam** and **C Drive**. V takes over the citizen nearest the camera: WASD walks, hold right mouse to look, scroll zooms, Shift runs, Space jumps. C puts you in the nearest downtown car: W accelerates, S brakes then reverses, A/D steer, Shift boosts, Space handbrakes. E gets into a car within reach or out of the one you drive. You can go anywhere: the city, the board and the world around it (soft limit 80 units out). V or Esc goes back to the game; the citizen and cars return to their routes. A ticker shows whose turn it is and the latest events while you roam, and the game keeps running underneath. In hot seat it is offered when any seat is bankrupt.

### Changed
- **Hotel fireworks are much bigger:** about 6 seconds of shells on sparkling trails bursting high over the city, about 2.5 times wider than before, in four styles (peony, ring, gold willow, crackle), opening and closing in the owner's color, with a volley and a big closing shell. Bursts briefly light the rooftops. When many hotels finish at once, only the first few get the full show.
- **Building up:** scaffolding springs up with builders in hard hats hammering on it and climbing as it grows. The crane climbs in, unfolds its jib and swings each load over the roof. Each new floor dips, stretches up, overshoots and lands with a squash, dust and welding sparks. When it's finished, confetti in the owner's color pops off the roof, then the scaffold and crane come down. A house takes about 2.6 seconds and a hotel 3.5, and a lot that changes again mid-build is cleaned up at once.

## 2026-11-19: Build the city one house at a time in Explore City

### Added
- **B in Explore City** builds one house at a time, every 0.4 seconds, always on the least built lot, so the whole city goes up evenly from owned lots to hotels with the usual build animations. B again pauses; the number keys and U still set every lot at once. Starting from for sale, every lot is bought first.

## 2026-11-16: Trees, parks, rail yard and a textured check of every model

Every new model falls back to the old one if its file is missing.

### Changed
- **Trees** are Blender models: rounder broadleaves with branches and lumpy canopies, tiered firs and spruces, and a palm with a ringed trunk. Same sizes and colors as before.
- **Parks and ground:** curbs along every sidewalk and park block, a stone plinth edge, a stone balustrade along the board edge, a domed gazebo, a playground with a slide and swings, a timber sand pit, an obelisk, faceted stepping stones, reeds, lily pads, fountain jet bases, a plaza planter and flower clumps.
- **The world around the board:** a station hall and platform with a canopy, a locomotive and coaches, three kinds of goods wagon, girder bridge spans and piers, pier railings, kiosks and beach umbrellas, a lighthouse, a footbridge, a bandstand, the ring road lamps, the skyline rooftops and the blimp. A signal now stands beside the main line.
- **The property purchase crate** is a planked crate with a strap in the owner's color and a gold $ badge, and it bursts into loose boards.
- The downtown towers use about 18% fewer triangles.

### Fixed
- Every model was checked with the game's real textures for the first time. Flickering faces were fixed on the diner, capitol, gardens, glass tower, Chance and Community Chest buildings and on many fronts and shop doors. Floating parts were fixed on the music hall, art deco tower, racing garage, capitol, church, townhouse, White House, barn, Chance building, colosseum statues and more. Windows squeezed into slits on turrets, the landmark, the museum dome and an office crown are now plain stone or the right facade.
- The Chance building's side windows faced into the building and its front bay buried the door.
- The jail's razor wire was inside out and showed as a hollow ribbon.
- Stepping-stone paths ran under the steps of Kentucky, Connecticut and Boardwalk and stopped short of most other buildings; they now end at each building's steps.
- The FOR SALE sign cut into the Boardwalk casino's canopy, and the mortgage banner cut into the St. Charles pagoda and Pacific Avenue.

## 2026-11-16: The whole city remodeled

The layout is unchanged: every building keeps its spot, footprint and roughly its height. Owned, for sale and mortgaged buildings still tint the same way. Every new model falls back to the old one if its file is missing.

### Changed
- **All 22 property buildings are remodeled at all six levels**, with more detail and props that grow with each house: a chrome diner with a streamline motel tower, row houses with bay windows and a corner shop, a pagoda with upturned eaves and a torii gate, a gambrel barn with a silo and tractor, a colonial with a fanlight and widow's walk, a French Quarter townhouse with iron galleries and hanging ferns, a capitol with a gilded dome and lantern, a Georgian manor, a church with pinnacles and gravestones, a music hall with a guitar and spotlights, an Art Deco tower with a sunburst crown, a stable with horses, a racing garage, a stepped Willis-style tower, a lighthouse with a keeper's cottage, a beach cottage, a tiered palm house, a neon surf motel, a mill with a corbelled smokestack, the White House with a fountain and iron fence, a luxury tower with a roof garden, and a casino-hotel on a gilded podium.
- **The downtown skyline:** each Art Deco tower has its own crown (an Empire State mast, gold ziggurats, a glowing lantern, copper pyramids with lit tops). The Chrysler arches now glow, gothic towers have pinnacles and dormers, office towers have rooftop plant, water tanks, helipad lights or lit crowns, lofts have cast-iron shopfronts and billboards, and red aircraft lamps sit on the tallest tops.
- **The landmark, stations, utilities and fountain:** the station has arched windows, a belfry and a gabled platform canopy. The steam train is rebuilt with two coaches. The power plant has buttresses and a braced pylon, the water tower has splayed legs and a ladder, and the fountain has bronze fish and thin streams.
- **The museum** has a working pediment, statues and a ribbed dome. The T-Rex looks the same with about a fifth of the triangles.
- **Traffic:** all seven cars have rounded bodies, wheel arches, glowing lights and their own details (taxi sign, police light bar, bus window band, sports car wing).
- **The colosseum** has three storeys of 72 arches with statues, rebuilt seating, an attic and a proper entrance. The far version matches its outline. The arena floor and the dice area are unchanged.
- **People** have shaped bodies, heads, three hair styles, shoes and hands, and are much cheaper to draw (about 600 triangles each, down from about 3,100).

### Added
- **Street furniture** modeled in Blender: cast-iron lamps, hydrants, slatted benches, newsstands, planters and shrubs, plus new bins, mailboxes and bus shelters on downtown sidewalks.
- **The jail:** a heavy barred cell with a riveted top, a gate and a brass padlock, stone guard towers with octagonal cabins, chain-link fences with razor wire, and real searchlights.
- **The world around the board:** sailboats, a tugboat, a yacht and a ferry, a Ferris wheel with gondolas, rail buffer stops, palms, and cornices, shopfronts and rooftop gear on the midtown blocks.
- **Lot animations and gardens:** a FOR SALE sign on chains, mortgage chains and padlock, modular scaffolding, a lattice tower crane, and modeled hedges, picket fences, topiary, flowers, lamps, stepping-stone paths and a brass plaque frame.

### Fixed
- The promenade benches and planters around the board never appeared: they were added after the street furniture had already been built.
- Pediments, gable ends and cornices in the shared model helpers were built at ground level, sideways or with a gap, which left open gable ends and stray triangles on many buildings. Bevelled pieces showed the wrong color.
- The colosseum's entrance pediment was buried in the seats, its podium steps were flat, and its rings flickered where boxes overlapped. The helicopter's skid struts leaned the wrong way, the station clocks were solid black, and the water tower's sign floated in front of the tank.

## 2026-10-31: All pieces are metal

### Changed
- **Billy, The Doorman, Viscous and the Cat are now cast in pewter like the classic pieces.** Every token on the board, in the player cards and in the lobby picker now has the same metal finish instead of painted colors.
## 2026-10-29: Rejoin fixes

### Fixed
- **Rejoining right after a crash or dropped connection now gets you your own seat back.** The host takes up to 30 seconds to notice a lost connection. Until then it still counted your seat as taken, so a fast rejoin either got turned away or was put in the seat of someone else who was offline. Then you played as the wrong person and screens disagreed about who everyone was waiting for. Now your private rejoin key always wins: the host lets the old, dead connection go and puts you back in your seat.
- **Rejoining during the very first turn no longer restarts the turn order rolls on your screen.** Before, you were sent back to the colosseum to "roll for turn order" while everyone else was already playing, waiting on whoever's throw came next.
- When the old connection finally timed out after a rejoin, the host could free the session slot the rejoined player was now using. That no longer happens.
- A repeated start message can no longer open a second copy of the game on one screen.

## 2026-10-28: Better Doorman colors, and a Cat piece

### Changed
- **The Doorman is repainted to match his Gray World figure.** A deeper crimson bellhop jacket and cap, a gold band round the cap, ginger hair at the back and sides, his face in skin tone, white gloves on both hands, dark brown trousers, black shoes and his ring of brass keys on the hip in gold. Before, his face was mostly red, a white patch sat on his elbow, and his shoes were the same brown as his trousers.
- **His feet are clean.** The rubble plinth he runs on used to be cut off after the model was simplified, which left spiky shards round his standing foot and broke his ankle apart. It's now removed from the full-detail model first, and the openings are closed, so the shoe and ankle come through whole. He's also more detailed now: 30,000 faces, up from 20,000.

### Added
- **A Cat piece:** a low-poly orange tabby with a white chest and paws, green eyes and a striped tail, made from the LowPolyCat model. Pick it on the Test setup screen or with the arrows in the online lobby. There are 12 pieces now.

## 2026-10-28: Pick the rules in the online lobby

### Added
- **The online lobby now has a Rules box.** The host picks **Official rules** (the standard US rulebook) or **House rules**, which shows the same eight toggles as the Test setup screen: Free Parking jackpot, double salary on GO, no auctions, no buying on lap one, no rent while in jail, build unevenly, Luxury Tax $75 and auctions starting at $1. Before, online games always used the official rules.
- Everyone else in the lobby sees the host's choices live, greyed out. The game starts with exactly those rules.
- The host's last choice is remembered for the next lobby they open.

## 2026-10-28: Truly random dice

### Changed
- **Every dice roll (turn order and every turn) and every card shuffle now comes from the operating system's cryptographic random generator** instead of a generator seeded from the clock. Rolls are evenly spread across 1 to 6 and can't be predicted or repeated by starting a game at the same moment. Tests still use a fixed seed (`SystemRandom(seed)`) so they stay repeatable.

## 2026-10-28: Police siren when you're sent to jail

### Added
- **A police siren wails when a player is sent to jail,** whether they landed on Go To Jail, drew a Go to Jail card or rolled three doubles in a row. While it plays, the red and blue lights on the guard towers flash about three times faster.
- **The jail cell lands with a heavy metal clang.** The game already tried to play this sound, but the file was missing, so it used to be silent.
- Both sounds are made by `Tools~/SfxGen` (`jail_siren.wav`, `jail_cage.wav`), like the dice and token sounds.

## 2026-10-28: One big jail cell, with inmates

### Changed
- **No more cage inside a cage.** Going to jail no longer drops a small cage over your piece. Only the big barred cell comes down over the In Jail square, and it lifts away when the last player leaves.

### Added
- **Inmates in the jail cell.** Six small people in orange shirts, with skin tones from tan to black, are inside the cell whenever it's down. They stand along its walls, clear of the pieces: two talking, one on his own, one waving, one pacing up and down and one doing jumping jacks.

## 2026-10-28: Esc menu with your own settings

### Changed
- **Esc now opens your own menu instead of pausing the whole game.** The game keeps going for everyone else while you're in it. The bottom bar's "Esc Pause" is now "Esc Menu".
- **The menu has "Pause for everyone".** It freezes the game for all players, the same as the old pause. Everyone then sees the menu with who paused, and anyone can press "Resume for everyone" or Esc.
- **All the sound and graphics settings are in the menu,** so each player can change them during a game: resolution, fullscreen, VSync, frame rate cap, graphics quality, master / music / effects volume and animation speed. They're saved on each player's own computer.

## 2026-10-28: Jail-free card on the last try, counter-offers

### Fixed
- **A Get Out of Jail Free card now saves you the $50 on your third turn in jail.** Before, if you missed doubles on your last try, the game took the fine even when you held a card. Now the card is used instead, and you move by your roll. The jail dialog tells you this on your last try ("Last try: miss and your card is used").

### Added
- **Counter-offers.** A trade offered to you now has Accept, Counter and Reject. Counter opens the trade screen with the offer already filled in from your side. Change what you like and press "Send counter": your offer replaces theirs. The proposer's button is now called Withdraw.

### Changed
- **Clearer trade offers.** Each offer card shows both players' pieces, then what each side gives as a list: the cash in gold, each property with its color chip (and "mortgaged" if it is), and any jail-free card. The buttons are colored: green Accept, gold Counter, red Reject. Players who can't act on an offer see "Waiting for ...".

## 2026-10-28: Deadlock pieces in their real colors

### Changed
- **Billy, The Doorman and Viscous are repainted to match the reference images** in the desktop `models` folder:
  - Billy: a brown goat head with curled horns and a pale face, a charcoal leather jacket over a yellow top, dark brown trousers, cream socks, brown lace-up boots, a reddish wooden bat and an orange SMG.
  - The Doorman: a maroon jacket and cap, ginger hair, white gloves, dark brown trousers and shoes.
  - Viscous: glossy green goo all over, with a black collar, black gloves and boots, and a silver goo gun.
- The painting script can now paint a region only where it faces a given direction (such as Billy's own front) and only up to a given depth. This stops the gun color spreading onto Billy's legs.

## 2026-10-28: Deadlock playing pieces

### Added
- **Three new pieces: Billy, The Doorman and Viscous**, made from the STL figures in the desktop `models` folder. You can pick them alongside the 8 pewter tokens.
  - Unlike the pewter tokens, they are painted, as a first guess at their in-game colors:
    - Billy: pink mohawk, black leather jacket, jeans, white high-tops, a wooden spiked bat and a gunmetal SMG.
    - The Doorman: red bellhop jacket and cap, white gloves, dark trousers and black shoes.
    - Viscous: green goo head, tan suit, brown gloves, knee pads and boots, and a metal goo gun.
  - The Doorman's display base was removed, so he balances on his toe. His separate keyring and pistol part isn't used.
  - The models were made by `Tools~/Blender/tokens_deadlock.py`, run in Blender: each figure is decimated to token size and colored region by region.
- **Pick any piece in Test mode:** on the setup screen, click a player's piece name to cycle to the next free one.

## 2026-10-28: App icon

### Added
- **The game has its own icon:** Mr. Monopoly with the MONOPOLY / FRIENDSLOP EDITION logo (`Assets/Art/Icon/AppIcon.png`). It shows on the Windows exe, the taskbar and desktop shortcuts. `Editor/AppIconSetup.cs` sets it as the default icon through PlayerSettings when the editor loads.

## 2026-10-28: Watch your purchase get built

### Changed
- **Buying a property now shows it being delivered and built.** As soon as you press Buy, the buy card goes away and the camera closes in on the lot. You watch the crate in your color drop and burst open, and the building rises out of it. The big "Purchased!" deed pop-up no longer covers this. A small banner at the top confirms the purchase once the building is up.

## 2026-10-28: A museum-grade T. rex, smooth black roads

### Changed
- **The T. rex is mounted like a real museum skeleton (after the T. rex 'Gus'):**
  - Its back is level with the long tail held straight out behind, and the head sits high on an S-curved neck.
  - The skull is big and detailed: dark eye sockets and skull openings, brow horns, cheek flares, a knobbly nasal ridge, nostrils, curved teeth graded along both jaws, and the lower jaw open in a roar.
  - It has a deep ribcage with belly ribs, a pelvis with the pubic "boot", chevron bones under the tail, and tiny two-fingered arms.
  - The bone is fossil brown, standing on black steel posts over a black platform.
- **Roads are smooth, near-black asphalt.** A generated fine-grain surface replaces the cracked brown photo, and the bump map is turned right down, so the white and yellow markings stand out.
- The museum is a touch smaller and set back, so the T. rex has the forecourt to itself.

## 2026-10-28: Jail cell on demand, the Grand Park, a dinosaur museum, a new station square

### Added
- **The Grand Park** fills the whole top row of downtown (seven cells and the quiet cross streets between them):
  - A long canal down the middle, lined with fountain jets and benches.
  - A fountain plaza on the landmark's axis, and avenues of trees down both sides.
  - A lily pond with an island gazebo at the west end, and flower parterres round a bandstand at the east end.
  - People strolling the walks.
- **A natural history museum** replaces two look-alike towers by the west dice street (Blender, `Resources/Art/CityModels/Landmarks.fbx` from `Tools~/Blender/city_landmarks.py`):
  - A limestone hall with arched windows, pilasters and a balustrade, and end pavilions hung with red and blue banners.
  - A six-column portico with a pediment over broad steps, and a ribbed copper dome with a lantern.
  - A T. rex skeleton roars on its plinth on the forecourt, with visitors gathered round.
- Explore City has Station, Museum and Grand Park viewpoints.

### Changed
- **The jail's big barred cell only comes down while someone is in jail.** It drops onto the In Jail square with a bounce and lifts away when the last prisoner leaves.
- **The rail yard is now one cohesive station square:**
  - A paved square edged with hedges, with a brick station hall (arched windows, slate roof, clock gable), a canopied platform with benches, and a siding with freight wagons and buffer stops.
  - A single main line leaves it, curves away across the grass and crosses the river on a girder bridge into the distance.
  - The train runs out along it, pauses, and comes back into the platform.
- The other towers keep their models: the park and museum cells still use up their seeded tower slots.

## 2026-10-28: The Community Chest chest and the Chance palace, rebuilt

### Changed
- **The Community Chest chest is a real open box.** It has walls round a dark lining, filled nearly to the rim with gold coins. Bundles of bills with paper bands lie on top and lean against the back wall, with coin stacks and a few jewels. The lid stands open with a dark inside and a thin gold rim. Before, a gold dome and loose bills floated above a solid block.
- **The Chance building, redesigned from scratch as one building:**
  - An orange stucco hall on a purple plinth, with three arched windows and striped awnings down each side and a scalloped cornice.
  - A red big-top roof with yellow ridges and a gold finial.
  - The magenta front bay is part of the hall and rises to an arched crown lined with bulbs, holding the round ? sign. The arched door sits under a marquee on gold posts, with steps and a red carpet.
  - Round turrets are built into the front corners with striped onion domes, and the giant lit ? stands on the bay's crown.

## 2026-10-28: The Community Chest chest, a new Chance building, merged parks, an oval skyscraper, a finer clock

### Changed
- **The Community Chest is the card's chest.** On the bank's roof is a blue chest with gold bands, corner caps, studs and a lock plate. Its domed lid is open over a heap of gold coins and green bills, and it stands on a dark blue plinth.
- **The Chance building is a carnival fortune palace:**
  - The front is a tall magenta showfront arched in bulbs, framing a round gold-ringed sign with a glowing ?.
  - The arched entrance has a two-row bulb marquee, a red carpet and a glowing crystal ball.
  - Striped awnings hang over the side windows, and two turrets carry red and yellow onion domes.
  - On the roof is a giant glossy orange ? lined with lights, on a star-studded gold drum.
- **The second clock tower is now an oval skyscraper:** an elliptical glass shaft wrapped in white bands, with fins up its long faces, a stepped elliptical crown with a glowing ring and a leaning mast.
- **The clock on the tall campanile is ornate.**
  - The surround is gold-edged stone with a little pediment and scrolls.
  - The ivory dial has a gold bezel and a beaded ring, gold hour plaques, minute ticks, a chapter ring, and black hands with a gold boss.
  - Each face shows a slightly different time.
- **Parks are less square.** Each pocket park is a paved plaza with a soft, irregular lawn instead of a square inset. Two parks side by side across a street that no cars or web-swinger use become one long park over it, with a winding path, a pond, a domed gazebo, flower beds and loose groups of trees.

## 2026-10-28: A rigged web-swinger

### Changed
- **The web-swinger is one smooth, rigged body** instead of seven rigid limb pieces:
  - It is modeled in Blender (`Tools~/Blender/city_swinger.py`, rig in `Tools~/Blender/swinger.blend`, export `Resources/Art/CityModels/Swinger.fbx`, about 10.5k triangles).
  - It has a sculpted heroic build and a red and blue suit: red chest panel, blue sides, legs and inner arms, red gloves and boots.
  - Black emblems on the chest and back, and white eye lenses in black rims.
- **The skin bends at the shoulders, elbows, hips and knees** as he swings, tucks and flips. Each vertex is weighted to its two nearest bones in Blender. The game builds the skin around the swing animation's own joints, so the animation is unchanged.
- The old jointed figure is the fallback if the model is missing.

## 2026-10-28: Roll for turn order in a colosseum; city code refactor

### Added
- **The colosseum.** Turn order is rolled in a white marble Greek colosseum in the park north of the board (Monopoly Plus does it in a rooftop arena). It has a stepped podium, two storeys of columned arcades, three tiers of seats packed with cheering, waving citizens, flags in the players' colors, burning braziers, a lawn floor with a gold $ inlay, and a columned entrance facing the city down an avenue of cypresses. Each player's piece stands on a fluted pedestal and the dice are thrown into the middle of the floor.
- **From the colosseum to GO.** Once the order is settled, the camera rises over the colosseum wall, sweeps south over the river and park, past the skyline and down to the pieces on GO. Space, Enter or a click still skips it.
- Explore City has a Colosseum viewpoint, and shows the detailed colosseum.
- **The colosseum is a Blender model** (`Resources/Art/CityModels/Colosseum.fbx`, built by `Tools~/Blender/city_colosseum.py`):
  - It has a stepped stone podium, a sand floor with a marble kerb, and three tiers of seats with stairways.
  - Two storeys of round arches stand between engaged columns, with a shadowed corridor behind them.
  - Above them are an attic with windows and pilasters, a terracotta frieze, a stepped cornice, gold statues along the top, and a four-column temple front with fluted columns and a pediment over the entrance steps.
  - A low-poly version (about 3k triangles against 56k) replaces it on the skyline once the game starts.
- **3D text hides behind walls.** The colosseum's $ and the numbers on the landing cards use a new depth-tested text shader (`Resources/Materials/WorldText`). Unity's built-in text material drew on top of everything.

### Changed
- **The colosseum steps aside once the game starts.** The detailed colosseum is swapped for a low-detail stand-in on the skyline and its crowd goes home (74 fewer renderers and 62 fewer people to draw). A game rejoined mid-way starts that way.
- **City code refactor (no visual change).** Moving cars and people remember which part of their path they are on instead of searching every frame. The citizens' fixed body-part offsets are precomputed. Swaying trees from rebuilt gardens are dropped from the list instead of piling up. All per-frame city code is allocation-free. Repeated curb, lawn and corner code became shared helpers, and dead code was removed.

## 2026-10-28: Ride-along cameras, citizens, a souped-up jail, a real coastline, new trees, faster

### Added
- **Ride-along cameras (K).** Between turns, K steps through: behind the web-swinger as he swings through downtown, behind the helicopter, chasing a car round the downtown loop, and down from the blimp, then back to the board. A pill at the top names the camera. The game's own camera moves wait meanwhile and pick up when you leave. K works in Explore City too.
- **Citizens.** Little low-poly people (legs, body, swinging arms, head, often hair) all over the city and world. They walk, jog and walk dogs; stand in groups chatting and gesturing; wave; sit on benches; sunbathe on towels; swim in the shallows; and jump about by the water. A crowd mills round the landmark in the center. They are drawn with GPU instancing (a handful of draw calls for all of them) and skipped far from the camera.
- **The jail, souped up.** A tall barred cell over the In Jail square, a brick guard tower on the corner with a sweeping searchlight beam and flashing red and blue lights, two smaller towers, and chain-link fences with barbed wire.
- **Crate drop on purchase (Monopoly Plus style).** A crate banded in the buyer's color, stamped with a gold $, falls onto the lot, lands in a puff of dust and bursts apart as the building rises out of it.
- **Hotel searchlights.** Every hotel gets two premiere-night searchlights sweeping the sky.

### Changed
- **The coastline curves.** The beach winds with a sandy point and a cove, with darker wet sand at the edge, broken lines of surf washing in and out, and turquoise shallows deepening to blue sea.
- **New trees.** Stylized broadleaves with lumpy multi-blob canopies in several shapes and greens, plus conifers, are used everywhere, including the distant woods. Each tree is one shared mesh. Palms are one mesh each too.
- **Richer grass and sand.** The lawn texture has patchy greens, sunnier swathes, clover and tiny white and yellow flowers. Sand has wind ripples and grains.
- **Landing cards show for everyone.** Online, other players see the roller's landing card as the dice land.
- Street furniture on the frontage sits on the sidewalk instead of floating above it.

### Performance
- About 770 fewer renderers: palms and the Ferris wheel are single meshes, and distant trees are baked into the world mesh.
- Shadows reach 30 units in 2 cascades (was 50 units in 4), so they are sharper on the board with far fewer shadow draws.
- The background blur starts past the board's far corner, so the board and tile text are never softened.
- In-game frame time went from 8.3 ms to 7.6 ms in the editor with all the new content added.

## 2026-10-28: The city in its own world: ground level, surroundings, flyover, landing cards, Explore City

### Added
- **A world around the board.** The wooden table and the photo of a park are gone. The board now sits in its own miniature city: a paved promenade with palms, lamps, benches and strollers right around its edge, then a ring boulevard with traffic both ways. Each side has its own setting:
  - South: an Atlantic City boardwalk with kiosks, a beach with umbrellas, the sea out to the horizon with boats crossing, and a pier with a turning Ferris wheel and a lighthouse on the breakwater.
  - West: a rail yard with parked wagons, overhead gantries and a passenger train running through, and warehouses behind it.
  - North: a riverside park with a winding river, two footbridges, a bandstand, a pond and woods.
  - East: a palm avenue with traffic and midtown blocks.

  Beyond them is a hazy skyline ring, hills and islands, and a yellow blimp circles above.
- **A clear sky.** The day sky is the Poly Haven "sunflowers_puresky" HDRI (no ground or buildings in it), with a warmer afternoon sun and an aerial haze that the distant city fades into.
- **City flyover.** Once turn order is rolled, the camera flies over the city for about 11 seconds: down past GO onto the boardwalk, low along the board under the skyline, round over the rail yard and up over the park for the whole city, then back to the pieces on GO for the Turn Order list. Space, Enter or a click skips it.
- **Landing cards (Monopoly Plus style).** While you hold to roll, numbered cards 2 to 12 rise on the tiles ahead of your piece in your color. A card on a tile another player owns has a band in their color. When the dice land, only the card for your move stays, lifted and bobbing over a turning ring of gold beads, until your piece arrives.
- **Owner plaques.** Every owned lot has a plaque on the front of its plinth in the owner's color with their token on it.
- **Gardens grow with the property.** A lot for sale or mortgaged has long grass and a straggly bush. Once owned it gets clipped shrubs and a back hedge. Each house adds more: flower borders, then two trees, then lamps by the door and topiary, then tall hedges. A hotel gets a red carpet, gold lamps and two flags in the owner's color.
- **Explore City** on the main menu shows the board, the city and the world with no game running:
  - Free look: hold the right mouse button and use WASD, Q / E and Shift; scroll sets the speed.
  - Viewpoints: Left / Right step through 12 set views (overview, each side of the board, downtown street level, skyline, waterfront, rail yard, park, boulevard, horizon); O orbits; F switches between free look and viewpoints.
  - Number keys show every lot at a development level (U for sale, 0 owned, 1 to 4 houses, 5 hotels), M mortgages them all and C changes the owner, with the usual build animations. H hides the help and Esc goes back.
- **Depth of field.** The background softens with distance behind whatever the camera looks at, for the miniature tilt-shift look; the board stays sharp.

### Changed
- **Ground level rebuilt.** The frontage between the board and the dice street is one raised concrete sidewalk (generated slabs, seamless across pieces) with a low stone balustrade on the board's edge and lamps and hydrants between the lots. Property lots stand on planted plinths with a pale stone coping and a band in the color group's color. Shops have forecourts with planters and a bench. The corner cells are cobbled plazas with a tree in a round planter.
- **Downtown blocks** have street trees in tree pits, lamps, benches and news kiosks. The open cells are pocket parks of four kinds: a grove with a winding path, a garden square with an obelisk, a playground, and a pond park. The fountain parks have a ring path, flower beds and benches.
- **Trees and palms sway** in the breeze.
- **More life around the city.** People walk the downtown sidewalks and the waterâ€™s edge, the beach has more umbrellas and towels, and the riverside park has groves of trees along both banks. The Ferris wheel faces the board.
- The main menu's "Test (hot seat)" and the new "Explore City" share one row.

### Fixed
- **Two pavements on the ground.** A box under the whole city carried a second copy of the road texture at a different scale and direction, 2 mm under the streets. It showed between the frontage lots and around the pads as a competing pavement. It is now a plain dark fill that is never seen, and every visible surface has exactly one owner.

## 2026-10-28: Living city: lot animations, water, roads, traffic, airliner, helicopter, web-swinger

### Added
- **Lot animations.** For sale: a FOR SALE board sways from a post arm. Bought or traded: the sign flies off and the building pops up in confetti in the owner's color. Houses and hotels: scaffolding and a tower crane go up, the building grows floor by floor in puffs of dust, then they come down (a hotel ends in fireworks). Selling a house lowers the building in dust. Mortgaged: the building goes gray and a red MORTGAGED banner unrolls with crossed chains and a swinging padlock. Lifting the mortgage: gold sparkles and a bounce.
- **Animated water** on every water surface (fountains, pools): drifting ripple caustics with a moving normal map (`Resources/Materials/Water`). Fountains spray droplets into their basins.
- **Roads use Road014C** (`road.jpg` + normal map, `Resources/Materials/Road`) laid along each street, with dashed white center lines, zebra crosswalks at every intersection and a double yellow line on the dice street.
- **Detailed traffic:** sedans, a taxi, vans, a sports car, a pickup, a city bus and a police car (Blender, `Vehicles.fbx`).
- **One detailed airliner** with cabin windows, engines, livery, steady red and green wingtip lights, strobes, a beacon and contrails, on a long banking loop above the skyline.
- **A helicopter** that parks on the rooftop helipads, spins up, lifts off, flies to another pad above the towers and lands, on its own route inside the city.
- **A detailed web-swinger:** a jointed figure that swings block by block around the streets ringing the center towers, shooting a web to the taller building beside each block, alternating hands, tucking and kicking, and flipping at each corner.

## 2026-10-28: The city remodeled in Blender, a New York skyline downtown

### Added
- **Every city building is a real model built in Blender** (`Resources/Art/CityModels`, made by `Tools~/Blender/build_city.py`) with cornices, parapets, real pitched and hipped roofs with eaves, porches, columns, stoops, awnings, chimneys and rooftop gear, instead of stacked boxes. The game's wall and roof textures still cover them, so unowned buildings still fade and mortgaged ones still go gray.
- **Downtown is a New York skyline.** The skyscrapers are about 45% taller and the tallest have signature forms: a tapering glass tower with a long spire, a stainless arched crown with a needle, Art Deco "wedding cake" towers with gold crowns or green copper pyramids, a gothic tower with turrets and a copper roof, a pencil-thin tower, a limestone slab with an observation deck, a slanted-roof tower on stilts and a marble clock campanile. Lower blocks are prewar buildings with shop awnings and wooden water tanks, brick lofts with fire escapes, and stone-based office towers with helipads.
- **The center landmark is an Empire State style tower** with setbacks, a mooring mast and an antenna.
- **The lots in front of the other tiles match their tile:** a columned bank with the treasure chest on its roof (Community Chest), an orange fortune parlor with a lit marquee and a giant question mark (Chance), a gray federal tax office with a seal and a flag (Income Tax), and a black and gold jeweler with a diamond ring on its roof (Luxury Tax).
- **Every property building is remodeled at all six levels** in its own theme: the chrome diner with a ribbon window and pole sign, the row houses with stoops and bay windows, the pagoda with flared tile roofs on every tier, the barn with a braced door, cupola and silo, the colonial with dormers and a portico, the French Quarter townhouse with iron lace balconies and a mansard roof, the capitol with a colonnaded drum and copper dome, the Georgian manor with quoins and a hipped roof, the church with buttresses and a belfry, the music hall with its bulb marquee, the Art Deco tower, the stable with a paddock and horse, the racing garage with a race car, the black bundled-tube tower with twin antennas, the lighthouse with a gallery and lantern, the beach cottage with its porch and umbrella, the Victorian glasshouse and gazebo, the surf motel with walkways, palms and a pool, the textile mill with a glazed sawtooth roof and smokestack, the white mansion with a balustrade, the luxury tower with balconies and a roof garden, and the domed casino on its boardwalk.
- **Stations, utilities and street life:** a brick station with arched windows, a clock tower, a platform canopy and a steam train on real track; the Electric Company with striped smokestacks, a transformer yard and a pylon; Water Works as a riveted water tower with a catwalk and a pump house; a three-tier fountain with paths, benches and lamps; three kinds of trees; sedans, taxis and vans.

### Changed
- The web-swinger anchors on each model's main roof, so his webs reach the taller skyline.
- If a model file is missing, the city falls back to the previous building code.

## 2026-10-28: Every building wall and roof textured

### Added
- **Each property building has its own wall and roof.** Walls have windows built in: red brick (Baltic row houses, Virginia manor, Tennessee music hall, North Carolina mill), white clapboard with shutters (Connecticut, the Atlantic keeper's cottage, Ventnor), stucco (Mediterranean diner, Oriental pagoda, St. Charles, Pacific motel, Boardwalk casino), cut stone (States capitol, St. James church, New York Art Deco tower, Pennsylvania), planks (Vermont barn, Kentucky stable) and corrugated metal (Indiana garage). Roofs: slate (Connecticut, Virginia, St. James), standing-seam metal (Vermont barn, Marvin Gardens greenhouse, the mill's sawtooth roof, the capitol dome), shingles (Kentucky, Atlantic), cedar shakes (Ventnor), green glazed tiles (Oriental pagoda), and tar and gravel on every flat roof.
- **Pitched roofs are real roof planes** with overhanging eaves over a gable in the wall color, instead of a solid block.
- **Skyscrapers** share the glass facades: the new `skyscraper_a` (ambientCG Facade005 glass panels) and `glass_office` (Facade006), on the downtown towers, the center landmark, the Illinois towers and the Park Place tower. Marvin Gardens' greenhouse is office glass.
- **New photo texture** `brick_red` (ambientCG Bricks086) for plain brick: chimneys, the mill smokestack, the station clock tower. Both new photos are downscaled to 1024 px.
- **Generated textures** (`BuildingSkins`): wall bays (brick, clapboard, stucco, stone, planks, corrugated metal) and roof coverings (gravel, shingles, clay tiles, slate, standing seam, shakes), tinted per building.

### Changed
- **No more windows on rooftops.** Every block has a flat roof cap, and tower setbacks and tops are gravel. Shorter downtown blocks rotate office glass, tiled cladding and brick. Stations are brick with windows under a slate roof; the power plant is corrugated metal with a ribbon window.
- Owned, unowned (faded) and mortgaged (gray) buildings still tint the same way.

## 2026-10-28: City textures, real pieces, winner screen, bankruptcy anytime, undo a house

### Added
- **City textures.** The city uses the photo textures in `Resources/Art/City`: asphalt streets, sidewalk pavers on every lot, cobbled plazas in the corners and around the center landmark, grass in the fountain parks, brick railroad stations, and downtown towers in a glass curtain wall (every tall tower) or tiled cladding with window bands (alternating by block, and the small shops beside the corners). The layout and building heights are unchanged.
- **Classic Monopoly pieces.** Mr. Monopoly and the colored pawn are no longer pieces. The 8 tokens are Top Hat, Thimble, Iron, Wheelbarrow, Race Car, Scottie Dog, Battleship and Boot, all in pewter. Mr. Monopoly still presents cards and bills.
- **Winner screen.** When one player is left, confetti falls over a "WINNER!" panel with their piece large on spinning gold rays, their name and the turn count, then the final standings. On the board the camera goes to the winner's piece, which hops and spins on its space.
- **Dice knock pieces over.** A thrown die that touches a piece tips it over the way the die was moving. Once the dice settle, the pieces hop back up onto the spots they stood on. The toss now drops low out of the hand, so pieces sharing the thrower's space get hit.
- **Undo a house.** A house or hotel built this turn can be taken back for its full price (the red button says "Undo house" / "Undo hotel") until the turn ends. After that, selling pays the usual half.
- **Declare bankruptcy at any time.** The debt dialog's Bankrupt button works even when you could still raise the money, and the Properties panel has a "Declare bankruptcy" button. Both ask "Are you sure?" first, and No is the default (Enter or Esc backs out). While you owe someone, everything goes to them; otherwise it goes to the Bank, which auctions your properties.

### Changed
- **Properties cycles through color sets.** Q / E step to the previous or next color set (railroads and utilities are sets too). Tabs under the set name, or Left / Right, pick the lot within the set.
- **Bigger jail cage** (0.38 to 0.44 units wide, 0.58 to 0.7 tall). The jail spots are spread to fit.
- **Credits:** "Created by Kennon LeJeune" and "Brought to you by The LeJeune Brothers".

## 2026-10-26: Roll for turn order, token pictures in the lobby, auction fix

### Added
- **Roll for turn order at the start of a match.** Before the Turn Order list, each player in turn gets a "Roll for turn order" dialog and holds Space (or the strip) to throw. The dice land on the rolls the engine made for the order, and ties roll again ("Tie! Roll again"). A "Roll for Turn Order" panel shows everyone's result as they roll and highlights who is up. Enter skips to the results.
  - Online, each player throws their own dice; other players' throws play by themselves on every screen.
- **Token pictures in the lobby.** Each player row shows a picture of their piece, and yours pops in with a bounce as you step through the tokens with < and >.

### Changed
- Token models and their pictures are built by the new `TokenStudio`, shared by the board and the lobby.

### Fixed
- **The auction's Pass button stuck out of its row.** The bid buttons and Pass now share the row's width evenly, and the auction dialog is a little wider.

## 2026-10-26: Dice and token sounds

### Added
- **Dice sounds:** a rattle that loops while you hold to roll, a soft whoosh on release, and a wooden clack on each bounce. The clacks get quieter bounce by bounce and vary in pitch.
- **Token sounds (subtle):** a quiet tap for each space a piece hops, and a soft low thud when it stops.
- All five are synthesized WAVs in `Resources/Audio/Sfx/`, made by `Tools~/SfxGen` (`dotnet run -- <Sfx folder>` rebuilds them). A real recording with the same name can replace any of them.

## 2026-10-26: Property popup on player cards

### Added
- **Hovering a player card's property grid opens a bigger panel above the card** with a mini title deed for each property that player owns. The deeds are grouped in color-set columns in board order. Each one shows the name in its color bar, its houses or hotel, a MORTGAGED stamp when mortgaged, and the rent it charges right now (dice multiplier for utilities). Complete color sets get a gold border.
- Hovering the rest of the card still shows the player's money as bills.

## 2026-10-26: Broken text styles fixed

### Fixed
- **Tiny gray text stuck in the top-left of buttons and labels** (main menu and in game). The UI font was loaded from Windows (Segoe UI), but Unity 6's text system can't use fonts loaded that way ("Unable to load font face"). Each label that used it lost its whole style: size, alignment and color. The game uses Unity's built-in font again. The previous entry's font change didn't fix this; the gradient part of it stays.

## 2026-10-26: Text looked right only on the first Play

### Fixed
- **Small, blurry text and plain panels from the second Play onward.** The project enters Play mode without a domain reload, so the game kept its UI font (Segoe UI) and gradient textures in static fields between Play sessions, but Unity destroys runtime objects when Play stops. From the second Play on, the text fell back to Unity's small default font. The font is now kept alive across sessions (HideAndDontSave) and both it and the gradient textures are remade if they were destroyed.

## 2026-10-26: Bigger money animation

### Changed
- Flying bills are about twice as big (roughly 115 to 160 px wide, largest mid-flight), arc higher and spread wider. Each flight takes 1 second instead of 0.8.
- ~~The +/- amount pop-ups use a larger font~~: reverted. The pop-up text is back to its earlier size and placement, which read better.

## 2026-10-26: Dialog background fix

### Fixed
- **Blue sky covering the screen behind dialogs, making text unreadable.** The blurred backdrop rendered only the sky instead of the board. The blur is removed. Instead the board stays visible behind dialogs with a dark tint that fades in, so the panels and their white text stand out.

## 2026-10-26: Monopoly money

### Added
- **Real Monopoly bills on screen.** The game now uses the bill art in `Resources/Art/MonopolySet` ($1 to $500, fronts and backs). The money display and animation code lives in a new partial file, `HotSeatGame.Money.cs`.
- **Payments fly as the actual bills.** A $250 rent flies two $100s and a $50 (the fewest bills, up to 8). The bills arc between player cards and the Bank at the top of the screen, turning and flipping to show their backs.
- **Amount pop-ups:** "+$200" rises in green off the card that got paid as the bills arrive, and "-$50" in red off the card that paid.
- **Hover a player card to see their money as a hand of bills:** one pile per denomination, with the count under it. Smaller bills are filled first, as in the official starting hand, so $1500 shows exactly 2 x $500, 2 x $100, 2 x $50, 6 x $20, 5 x $10, 5 x $5 and 5 x $1.
- A small fanned bill stack on every player card's cash row.
- The "You owe" dialog fans out the bills owed under the amount.

## 2026-10-26: Day sky, Monopoly Plus UI, dice, sounds

### Added
- **Day sky.** The board now sits on its table in a sunlit park: the ambientCG DayEnvironmentHDRI100 (4K) is the skybox, ambient light and token reflections, with a light haze at the table's edge. `Editor/SkyboxSetup.cs` builds `Resources/Environment/Sky.mat` on first open; without it the old dark room is used.
- **Blurred background behind dialogs**, as in Monopoly Plus. It clears while you hold to roll.
- **Bottom prompt bar** with key prompts: P Properties, T Trade, Tab Board Map, L Log, Esc Pause (P and T are new hotkeys). Replaces the top-left toolbar; Menu is in the Pause menu.
- **Enter presses a dialog's first button**; buttons show key prompts (Enter, Space, R, F).
- **Mr. Monopoly presents** Chance / Community Chest cards and "You owe" screens.
- **Sound hooks** (`Sfx`): dice shake / throw / bounce, doubles, token steps and landing, cash, card draw, buy, build, sell, jail cage, and a looping city ambience. Files go in `Resources/Audio/Sfx/` by name (see `Docs/Backlog.md`); missing ones are skipped.
- **Building texture hook:** `Resources/Art/Buildings/facade` replaces the generated window grid if present.
- `Docs/Backlog.md`: sound file names, asset hooks, things to check in the editor, and open work.

### Changed
- **UI restyled after the Monopoly Plus screenshots:**
  - Panels have a frosted white rim, soft shadow, shaded green body with light streaks and a darker header.
  - Player cards have a colored header with token and name, a darker cash row in gold and a dark property grid; the active player's card is taller with the dice on top.
  - The turn-order intro has colored map pins, a crown over first place and name tags under each token.
  - The tip banner, action buttons, log panel, toast, trade and menu buttons and the dice use gradients.
  - Text uses Segoe UI.
- **Dice throw** is now a flight out of the hand, three shrinking bounces and a short roll onto the rolled faces (the engine still decides the result).
- **Web-swinger** swings block to block down the street between the downtown towers, anchoring on the taller roof each time, instead of circling the landmark.
- City build / sell / crumble animations follow fast forward.
- The event log keeps the last 60 lines.
- Online updates no longer resend the whole event log, and the state is sent as raw JSON instead of an escaped string.

## 2026-10-26: Clean-up pass

### Changed
- New shared IMGUI kit `Gui` (scaling, shapes, rotate/scale helpers, palette, group colors, cached style variants) used by the menu and the game; roughly 65 per-frame `GUIStyle` allocations removed.
- `ModelKit` caches materials (shared by look and tiling), destroys them on teardown, and provides `Box` / `Cylinder` / `Ball` / `Facade`. City, board and property models use them instead of their own copies.
- The UI asks the rules engine for set ownership, rent row, sell refund and building values instead of re-deriving them (`GameEngine` exposes `OwnsWholeGroup`, `CountOwnedInGroup`, `BuildingSaleValue`, `SellRefund`).
- Settings are cached in memory instead of read from PlayerPrefs every frame; deed card rows and group names are built once.
- Duplicates merged: game and board start-up, leaving and rejoining, Host and Join, panel frames, dice pips, the pop-in ease, NetSession message handlers and seat-key sends.

### Removed
- Unused code: a jail-state array, a toggle style, unused parameters.

## 2026-10-26: Build fixes

### Fixed
- **Everything rendered magenta in builds.** Runtime materials were copied from a primitive's material, which in a player is the built-in Standard shader that URP can't draw. They now come from `Resources/Materials/LitTemplate.mat` (URP Lit), which also makes the shader ship in builds.
- **Colored diamonds drawn in the wrong places** (house-icon roofs, turn-order pin tails, flying bills, card die) at full-screen resolution. `GUIUtility.RotateAroundPivot` / `ScaleAroundPivot` ignore the UI scale; replaced with helpers that rotate and scale within it.

## Before 2026-10-26: Up to the first full playable

Built across earlier sessions before this changelog existed (summary, not a full history):

- Rules engine (`Monopoly.Core`): official US rules from the docs and JSON data, debts, auctions, mortgages, trades, jail, bankruptcy, house rules as toggles, and 43 NUnit tests including a 200-game bot simulation.
- 3D board with walking tokens, thrown dice, buildings, a jail cage, and a Monopoly Plus style follow camera.
- Living-board city in the board's center: themed buildings per property that grow with houses and hotels, downtown towers, parks, cars, an airliner.
- Hot-seat and online play (Unity Relay / Lobby) with rejoin after a drop and a shared pause.
- Main menu with Settings and Credits, background music, a turn-order intro, auction countdown, money animations and a results screen.
