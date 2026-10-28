# Backlog and asset hooks

Open work, deliberate skips, and the drop-in points for assets that are still being collected. Update this when an item is done or a new one comes up.

## Sounds (drop-in)

The five dice and token sounds (`dice_shake`, `dice_throw`, `dice_bounce`, `token_step`, `token_land`) exist already: synthesized by `Tools~/SfxGen` (`dotnet run -- <Sfx folder>` rebuilds them). Replace any of them with a real recording of the same name. Put the rest of the audio files in `Assets/Resources/Audio/Sfx/` with these exact names (any format Unity imports: `.wav`, `.ogg`, `.mp3`). A missing file is skipped silently, so add them one at a time. Everything follows the Effects volume setting (`Sfx.cs`).

| File name | Plays when | Notes |
|---|---|---|
| `dice_shake` | Holding to roll (loops until the throw or a cancel) | Short seamless loop of dice rattling in a hand or cup |
| `dice_throw` | Dice leave the hand | Whoosh / release |
| `dice_bounce` | Each of the 4 bounces (quieter each time, pitch varies) | One short clack; it is reused |
| `doubles` | Dice settle on doubles | Short jingle |
| `token_step` | Each space a token hops | Very short tick or tap; plays 2 to 12 times in a row |
| `token_land` | Token arrives on its space | Slightly heavier thud |
| `cash` | Money changes hands (bills fly between cards) | Cash register / coins |
| `card_draw` | Chance or Community Chest card drawn | Card flip |
| `buy` | Property bought | Stamp / positive chime |
| `build` / `sell` | House or hotel built / sold | Pop / hammer, reverse pop |
| `jail_cage` | The cage drops on a jailed token | Metal clang |
| `city_ambience` | Looping in the background while a board is up (half volume) | Light city: distant traffic, birds, people |
| `ui_click` | Defined, not wired yet | Button click, if wanted |

## Building textures (drop-in)

The city already uses the photo textures in `Assets/Resources/Art/City/` (asphalt, sidewalk, cobblestone, grass, brick, glass_office, tiled_facade); see `CityView.Surface` and `CityView.Facade`. A file with the same name replaces any of them. The themed property buildings (`PropertyModels`) and the power plant still use the window grid below.

`Assets/Resources/Art/Buildings/facade.png` (or .jpg), if present, replaces the generated window grid on every tower and property building. One tile of the texture should be **one window bay** (a window with its wall around it), since the walls tile it about every 0.09 units across and 0.11 up. White areas take the building's tint color, so a light gray or white wall with darker glass works best. Set it to Repeat wrap in the importer (the code also forces it).

## Environment

- The sky is `Assets/Resources/Environment/DayEnvironmentHDRI100_4K_HDR.exr` (ambientCG, CC0). `Assets/Editor/SkyboxSetup.cs` turns it into `Sky.mat` (Skybox/Panoramic) the first time the editor opens the project; `BoardView.SetUpCameraAndLight` uses it for the background, ambient light and token reflections, and falls back to the old dark room if the material is missing.
- To swap the HDRI: replace the `.exr`, update the file name constant in `SkyboxSetup.cs`, and delete `Sky.mat` so it is recreated.
- The HDRI is overcast with no hard sun, so the directional light is a soft high key light. If a sunnier HDRI goes in, rotate the light to match its sun.

## Check in the editor (not verifiable from code)

- First open: the console should log `Created Assets/Resources/Environment/Sky.mat`. Then Play: park sky around the table, no magenta. Build and run once to confirm the sky survives the build.
- Mr. Monopoly's presenter picture (card and debt dialogs) assumes the OBJ faces +Z; if he shows his back, change the `200f` yaw in `BoardView.BuildTokenIcons`.
- Dialogs: the board behind them dims (dark tint), and comes back while holding to roll.
- Web swinger: swings down the street between downtown rows 4 and 5, anchoring on the taller roof each block, turning at columns 2 and 6. Tune `SwingSeconds` / `SwingHandoff` in `CityView`.
- Dice: a low toss out of the hand, three bounces, then a short roll; timing constants are the `hops` table in `BoardView.ThrowDice`. Two players on one space: the dice should knock the other piece over and it should hop back up after they settle. If knocks happen too rarely or too often, tune `reach` in `BoardView.KnockTokens`.
- New pieces (Race Car, Scottie Dog, Battleship, Boot) are modeled from primitives in `TokenStudio`; check their proportions in the lobby picker and on the player cards.
- City textures: asphalt brightness (tint 2.1 in `CityView.Build`) and paving scale (0.6 units per copy in `CityView.Paving`) are guesses; adjust after a look in Play.

## Open work

Bigger items, roughly in order of value.

1. **Legality query in the engine (`WhyNot`).** Build / Mortgage / jail fine / trade-lock buttons re-derive part of the rules in `HotSeatGame` and the bot test, so buttons can look enabled and then toast an error. Split each `GameEngine` handler into validate and mutate and expose `string WhyNot(int pid, GameAction a)`; buttons use it for enabled state and tooltips, the bot uses it to pick actions.
2. **`PendingDecision` in the engine.** "Which decision is pending and whose" is worked out in `CanRoll`, `Buying`, `DrawDecision` and the simulation test separately. One property following `ProcessQueue`'s order would make the housing-shortage auction and the Income Tax 10% choice one-place additions.
3. **Payment reasons on events.** `BoardView` guesses whether a `PaidMoney` was rent or tax from where the token stands. Have the engine tag payments (Rent / Tax / Card / Fee plus the deed) and give money events explicit From / To.
4. **Static batching of the city.** Hundreds of separate primitives; combining the static downtown (`StaticBatchingUtility.Combine`) and enabling GPU instancing on `LitTemplate.mat` would cut draw calls. Needs profiling in the editor first.
5. **Rules not implemented yet:** housing-shortage auctions, Income Tax 10% choice, claim-rent mode, Short Game / Time Limit modes.
6. **Monopoly Plus touches still missing:** a Mr. Monopoly celebration on the winner screen, a deed card flying to the owner's player card on purchase, gamepad prompts.

## Done (recent)

- Dice knock over pieces they touch; the pieces stand back up when the dice settle.
- City surfaces and downtown towers use the Art/City photo textures.
- City build / sell / crumble animations follow fast forward.
- Event log capped at 60 lines with a running total for auto-scroll.
- Online updates no longer resend the event log, and the state is embedded as raw JSON instead of an escaped string.
