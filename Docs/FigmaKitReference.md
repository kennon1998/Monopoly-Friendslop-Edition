# Figma Monopoly Kit: Art Reference

Art source for the board, deeds, cards and icons. Game rules and numbers come from `Docs/MonopolyRulesReference.md` and `Assets/Resources/GameData/`, never from the Figma file (its deed values are placeholders).

## The file

- URL: https://www.figma.com/design/0nIX0Ua0yk4M9DdT87boL9/Monopoly-Kit--Community-
- File key: `0nIX0Ua0yk4M9DdT87boL9`
- Pages: Home `342:6977` (everything useful), Misc `420:21400` (ignore)
- Kit type: a "Customopoly" print template. Layout follows the exact 40 space US order and the card text matches the classic 2008 deck, but every property name is "NAME" and every deed value is a 10 placeholder.

## Section map (page Home)

| Section | Node | Use |
|---|---|---|
| Manual | `453:33215` | Kit instructions only |
| Board Tiles | `421:10563` | Tile components |
| Cards | `421:10575` | Card and deed components, Action Text |
| Graphics | `324:15763` | Icons, logos, backgrounds, buildings |
| Simple Template | `344:9870` | Assembled board: **Board `344:10800`** |
| Variable Template | `395:4279` | Variable driven board + print sheets (skip) |
| Variable Cards A4 | `565:76058` | A4 print sheets (skip) |
| Monopoly Man vector | `565:76975` | Mascot art |

## What matches the US reference

- All 40 spaces in correct index order with correct US purchase prices ($60 Mediterranean through $400 Boardwalk; stations $200; utilities $150). All four corners have full art.
- All 28 unique card effects present, covering all 32 Chance and Community Chest cards. Amounts verified (street repairs 40/115, general repairs 25/100, birthday 10 from each, chairman 50 to each).
- Deed templates for property, station, utility, plus a mortgaged back; card backs for both decks.

## Fixes needed for a US 1:1

| Item | Kit shows | US reference | Node |
|---|---|---|---|
| Income Tax (index 4) | Pay ₩150 | Pay $200 | `344:10840` |
| Luxury Tax (index 38) | ₩150 | Pay $100 | `344:10803` |
| Currency glyph | ₩ style Monopoly "M" | $ | Currency components `396:5567`, `412:11788`, `412:11429` |
| Index 12 utility | Figma logo | Electric Company (tile component `396:9610`) | `344:10831` |
| Property and station names | "NAME" | US names from rules reference | per tile, see index map |
| Deed rents, costs, mortgages | 10 everywhere | Rules reference property table | Property Card instances |
| Chance destinations | Station 1, Pink 1, Red 3, Dark Blue 2 | Reading Railroad, St. Charles Place, Illinois Avenue, Boardwalk | Action Text symbols below |

## Simple Template board: index to instance node

Board `344:10800`. Side frames: Bottom `344:10834`, Left `344:10823`, Top `344:10812`, Right `344:10801`, Center `344:10845`.

| Index | Node | Index | Node | Index | Node | Index | Node |
|---|---|---|---|---|---|---|---|
| 0 GO | `344:10844` | 10 Jail | `344:10833` | 20 Free Parking | `344:10822` | 30 Go To Jail | `344:10811` |
| 1 | `344:10843` | 11 | `344:10832` | 21 | `344:10821` | 31 | `344:10810` |
| 2 CC | `344:10842` | 12 Utility | `344:10831` | 22 Chance | `344:10820` | 32 | `344:10809` |
| 3 | `344:10841` | 13 | `344:10830` | 23 | `344:10819` | 33 CC | `344:10808` |
| 4 Income Tax | `344:10840` | 14 | `344:10829` | 24 | `344:10818` | 34 | `344:10807` |
| 5 Railroad | `344:10839` | 15 Railroad | `344:10828` | 25 Railroad | `344:10817` | 35 Railroad | `344:10806` |
| 6 | `344:10838` | 16 | `344:10827` | 26 | `344:10816` | 36 Chance | `344:10805` |
| 7 Chance | `344:10837` | 17 CC | `344:10826` | 27 | `344:10815` | 37 | `344:10804` |
| 8 | `344:10836` | 18 | `344:10825` | 28 Water Works | `344:10814` | 38 Luxury Tax | `344:10803` |
| 9 | `344:10835` | 19 | `344:10824` | 29 | `344:10813` | 39 | `344:10802` |

Center: Monopoly logo `344:10847`, card piles (Action Area) `407:7554` and `407:7821`.

## Component library

**Board tiles (112 x 182)**

| Component | Node |
|---|---|
| Location Brown | `321:5107` |
| Location Light Blue | `321:5125` |
| Location Pink | `321:5143` |
| Location Orange | `321:5152` |
| Location Red | `321:5161` |
| Location Yellow | `321:5170` |
| Location Green | `321:5179` |
| Location Dark Blue | `321:5188` |
| Station (train) | `321:5305` |
| Action Community Chest | `7:324` |
| Action Chance | `7:326` |
| Action Income Tax | `7:635` |
| Action Luxury Tax | `7:838` |
| Utility Electric Company | `396:9610` |
| Utility Waterworks | `396:9625` |

**Corners (182 x 182):** Go `10:548`, In Jail `11:632`, Free Parking `21:2418`, Go To Jail `21:2428`.

**Card pile areas (272 x 185):** Chance `407:6751`, Community Chest `407:6750`.

**Cards**

| Component | Node | Size |
|---|---|---|
| Chance back | `406:5852` | 244 x 157 |
| Chance front | `413:13152` | 244 x 157 |
| Community Chest back | `407:6704` | 244 x 157 |
| Community Chest front | `413:13144` | 244 x 157 |
| Deed: Property | `414:7180` | 157 x 244 |
| Deed: Station | `414:7177` | 157 x 244 |
| Deed: Utility | `414:7178` | 157 x 244 |
| Deed: Mortgaged back | `420:12822` | 157 x 244 |
| Blank card fill / stroke | `420:22488` / `420:22486` | 157 x 244 |

**Graphics**

| Component | Node |
|---|---|
| Icon Luxury Tax (ring) | `322:9464` |
| Icon Go To Jail | `322:9472` |
| Icon In Jail | `322:9649` |
| Icon Free Parking | `322:9471` |
| Icon Community Chest | `322:9467` |
| Question mark White / Orange / Pink / Blue / Red | `324:15774` / `324:15770` / `324:15772` / `324:15768` / `322:9359` |
| Station icon Train | `322:9463` |
| Utility icon Electric Company / Waterworks | `322:9470` / `322:9469` |
| Logo 1985 red / 2008 red / 1985 blue / 2008 blue | `340:2444` / `392:3812` / `340:2499` / `392:4000` |
| Card background (flat) Chance / CC / Mortgage | `403:7301` / `403:7302` / `412:12089` |
| Card background (gradient) Chance / CC / Mortgage | `412:12085` / `412:12087` / `412:11748` |
| Deed building icons 1H, 2H, 3H, 4H, Hotel (11 x 10) | `412:11524`, `412:11522`, `412:11521`, `412:11520`, `412:11523` |

Skip: Glasgow Subway (`328:17207`, `328:17197`), Figma / Irn Bru / Alcohol / Servers utilities, all print sheets, Misc page.

## Card component mapping (Action Text frame `413:12749`)

| Kit Action Text component | Node | Card ID |
|---|---|---|
| Advance to DarkBlue2 | `413:12743` | C1 |
| Advance to Go | `413:12731` | C2, CC1 |
| Advance to Red3 | `413:12727` | C3 |
| Advance to Pink1 | `413:12738` | C4 |
| Advance to Nearest Station | `413:12734` | C5, C6 |
| Advance to Nearest Utility | `413:12725` | C7 |
| Collect Dividend (50) | `413:12723` | C8 |
| Get Out of Jail Free | `413:12732` | C9, CC5 |
| Go Back Three Spaces | `413:12748` | C10 |
| Go to Jail | `413:12744` | C11, CC6 |
| Pay General Repairs | `413:12745` | C12 |
| Pay Speeding (15) | `413:12742` | C13 |
| Advance to Station1 | `413:12737` | C14 |
| Pay Everyone (50) | `413:12735` | C15 |
| Collect Building Loan (150) | `413:12739` | C16 |
| Collect Bank Error (200) | `413:12722` | CC2 |
| Pay Doctor (50) | `413:12724` | CC3 |
| Collect Stock (50) | `413:12728` | CC4 |
| Collect Holiday Fund (100) | `413:12721` | CC7 |
| Collect Tax Refund (20) | `413:12746` | CC8 |
| Collect Birthday Money (10) | `413:12730` | CC9 |
| Collect Life Insurance (100) | `413:12729` | CC10 |
| Pay Hospital (100) | `413:12740` | CC11 |
| Pay School (50) | `413:12726` | CC12 |
| Collect Consultancy Fee (25) | `413:12747` | CC13 |
| Pay Street Repairs | `413:12733` | CC14 |
| Collect Beauty Contest Prize (10) | `413:12736` | CC15 |
| Collect Inheritance (100) | `413:12741` | CC16 |

## Not in the kit

Player tokens (6 needed, 8 standard), dice, houses and hotels as board pieces (kit only has 11px deed icons), money and bank UI, 6 player panels, ownership markers.

## Specs

**Colors (Figma variables)**

| Variable | Hex |
|---|---|
| Colours/Property/Brown | #955235 |
| Colours/Property/Blue Light | #AAE0FA |
| Colours/Property/Pink | #D93A96 |
| Colours/Property/Orange | #F7941D |
| Colours/Property/Red | #F11C26 |
| Colours/Property/Yellow | #FEF200 |
| Colours/Property/Green | #1FB25A |
| Colours/Property/Blue Dark | #0072BB |
| Colours/General/Background (board) | #D9E8D6 |
| Colours/General/Black | #000000 |
| Colours/General/White | #FFFFFF |
| Colours/General/Black 20 | #00000033 |

**Typography:** ITC Kabel Std Medium (weight 500).

| Style | Size | Line height | Letter spacing |
|---|---|---|---|
| Board/Large | 20 | 22 | 2 |
| Board/Medium | 16 | 18 | 1 |
| Board/Small | 13 | 15 | 3 |

Kabel is a commercial typeface. A TextMeshPro font asset needs the .otf/.ttf; use the font download linked in the kit manual or substitute a similar geometric sans.

## Geometry (Figma units, board origin top left, y down)

- Board 1372 x 1372 = 9 tiles x 112 + 2 corners x 182. Center square 1008 (182 to 1190).
- Regular tile 112 x 182 (long side points inward). Corner 182 x 182.
- Print area 1400 x 1400 = 500 mm square (14 unit margin).
- GO is the bottom right corner; movement runs right to left along the bottom (clockwise on screen).

Tile rectangles by index i (k = i mod 10, 1 to 9 for non corners):

| Side | Indices | x range | y range |
|---|---|---|---|
| GO corner | 0 | 1190 to 1372 | 1190 to 1372 |
| Bottom | 1 to 9 | 1190 - k*112 to 1190 - (k-1)*112 | 1190 to 1372 |
| Jail corner | 10 | 0 to 182 | 1190 to 1372 |
| Left | 11 to 19 | 0 to 182 | 1190 - k*112 to 1190 - (k-1)*112 |
| Free Parking | 20 | 0 to 182 | 0 to 182 |
| Top | 21 to 29 | 182 + (k-1)*112 to 182 + k*112 | 0 to 182 |
| Go To Jail | 30 | 1190 to 1372 | 0 to 182 |
| Right | 31 to 39 | 1190 to 1372 | 182 + (k-1)*112 to 182 + k*112 |

Tile center = midpoint of its x and y range. To map to Unity world space, divide by a fixed scale (for example 100 units per world unit gives a 13.72 board) and flip y.

Jail corner: the In Jail cell is the inner square of the corner; Just Visiting is the outer L shaped strip along the left and bottom edges. Measure exact cell bounds from component `11:632`.

## Export plan for Unity

1. **Board face:** apply the fixes above in a copy of the file, then export Board `344:10800` as PNG at 3x and import with Max Size 4096. One baked texture is the simplest faithful board.
2. **Overlays:** ownership tints, mortgage markers, houses and hotels are separate sprites placed with the tile math above. Never bake them into the board.
3. **Cards and deeds:** export only the art pieces (card backs, frames, deed headers, mortgage background, station and utility icons) as PNG at 4x. Build each deed and card as a prefab whose text comes from `Assets/Resources/GameData/`.
4. **Icons:** PNG at 4x (SVG import needs an extra Unity package).
5. **Skip:** print sheets, Glasgow Subway, custom utilities, Misc page.
