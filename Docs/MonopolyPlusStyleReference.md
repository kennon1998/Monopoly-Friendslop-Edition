# Monopoly Plus: Presentation and Play Style Reference

Target feel for this project's presentation layer. Rules still come from `MonopolyRulesReference.md`; this file only covers how the game looks, moves and paces.

Monopoly Plus: Ubisoft, developed by Asobo Studio, 2014 (Xbox One / PS4 / PC, later ported to Switch as "Monopoly for Nintendo Switch"). Ubisoft's 2024 "MONOPOLY" is a separate, newer game in the same style; notes on it are marked **(2024)**.

**Source quality:** written reviews and store pages only. They describe the presentation in general terms; none frame by frame. Exact per-token animations, the jail sequence and building animations are **not documented in text** and need checking against gameplay video before copying them closely.

## What it looks like

| Feature | What sources say | Confidence |
|---|---|---|
| 3D board and tokens | Board and pieces are 3D models; the board "seems both alive and physical". | High (several reviews) |
| Classic board | The plain board "floats in space". | Medium (one review) |
| Living board | Optional themed board whose center is a 3D miniature city ("rollercoasters, trees, and other buildings") that "lives and evolves as you play". Its inhabitants "react to your progress and celebrate your achievements". | High (official store text + reviews) |
| Property redevelopment | On the living board, properties are visibly "redeveloped right before your eyes" when bought and when houses and hotels are added. | High |
| Camera | On the classic board the camera "swings around to show the most relevant section of the action" (follows the moving token, cuts to cards and purchases). | Medium (one review) |
| Tokens | Animated tokens with personality. A Switch thread contrasts them with the port where "all the pieces just hop along lifelessly". Tokens move space by space toward their target. | Medium |
| Dice | Physical 3D dice thrown onto the board ("satisfying and tangible feel"). Dice can hit tokens and board props, which changes the result. On Switch you can shake the controller to roll. **(2024)** dice can knock tokens over. | High |
| Unowned property | Short "for sale" sign animation when you land on one (Switch port). | Medium |
| Cards | Original Chance / Community Chest card art; the camera cuts to the drawn card. **(2024)** the card camera "can get stuck for a few seconds". | Medium |
| Mr. Monopoly | Present as the mascot. **(2024)** hidden Mr. Monopoly figure to find. | Medium |
| Announcer | Voice announcer commenting on events. Reviewers found it repetitive after 10 to 15 minutes. | Medium |
| Photos | The game takes photos of players (Kinect / PS Camera) at key moments and shows them after the game. Reviewers called it pointless. | High |
| **(2024)** extras | Board flip animation after jail or a fine, day/night and weather in the city, explore mode to fly around, hidden tokens to unlock. | Medium |

## Modes and options

- Official rules, a Speed Die mode, and a "catalogue of the top 6 House Rules" (Free Parking cash, Snake Eyes bonus, a Wealth Rule where the first to 3000 wins, an auction-only variant, among others).
- House rules **cannot be combined**: you pick one preset. Reviewers asked for individual toggles. Our `rules.json` toggles already do this better.
- 2 to 6 players, local (one shared controller, or phones as controllers) and online. AI opponents at several difficulties, up to 5. One reviewer said there were no AI opponents; the official store text and other reviews contradict that.
- Three save slots; quitting saves the game.
- **(2024)** Fast Mode and alternative win conditions (first to N properties or to a cash target) for 20 to 45 minute games.

## What reviewers disliked (avoid these)

1. **Animations you can't skip.** Living board build animations and slow token walks drag out games, especially when AI turns replay the full animation. Skip did not noticeably shorten turns.
2. **Slow trade screen.** Adjusting cash offers is slow, with about a one-second delay per input.
3. **Unclear mortgage state.** It is hard to tell whether a property is mortgaged.
4. **Online:** no host migration (if the host quits, the game ends with no winner), and about 10 second delays before dice results register.
5. **Unresponsive inputs.** Roll and build buttons sometimes needed several presses.
6. **Dice hitting tokens** next to the camera ruined rolls, and frame rate dropped on the living boards.
7. **Exploitable AI trades** on Normal difficulty. AI accepted trades near a property's card value.

## What this means for our build

What we can match with the current assets (`Assets/Art/MonopolySet`, `Assets/Art/MonopolyGuy`):

- **Classic board in 3D**, floating over a dark backdrop with soft lighting and shadows. The FBX board with `Monopoly Board.fw.png`.
- **Tokens walk space by space** with a small per-token flourish (hop, slide, tilt). Speed scales with distance. Hold-to-fast-forward and a global animation speed setting.
- **Physics dice** with the FBX dice model. **The engine decides the result, never the physics**: animate the dice to land on the value the host rolled, and keep dice clear of tokens.
- **Follow camera** that tracks the moving token and then settles on a top-down overview. A cut to the card or deed for card draws and purchases. Every camera shot is skippable.
- **Houses and hotels** pop or drop onto the tile with a small bounce and puff, not a long build sequence.
- **Mr. Monopoly** as a presenter: GO salary, jail, bankruptcy, the win screen.
- **Mortgaged deeds** clearly marked on the board, with a gray or flipped deed and a tile tint.
- **Fast trade UI:** typed or stepped cash amounts with large increments, and both sides' assets shown at once.

Needs new assets (later, optional): a living city center, an announcer voice, a board flip.

### Mapping to engine events

The presentation layer plays animations from `GameEvent`s returned by `GameEngine.Apply`. The state is already final when an animation starts, so animations are cosmetic and can always be skipped.

| Event | Animation |
|---|---|
| `DiceRolled` | Throw dice, land on `Dice` values |
| `Moved` (Amount > 0) | Token walks `Amount` spaces; Amount < 0 walks backward |
| `PassedGo` | Coin burst at GO, cash counter ticks up |
| `CardDrawn` | Card lifts from pile, flips, shows text, returns |
| `BoughtDeed` / `AuctionWon` | Deed card flies to the owner's panel, tile gets an owner color strip |
| `AuctionStarted` | Auction panel with timer |
| `BuildingBuilt` / `BuildingSold` | House or hotel drops in or lifts off |
| `Mortgaged` / `Unmortgaged` | Deed flips to the mortgaged back, tile tint |
| `PaidMoney` / `ReceivedMoney` | Bills fly between player panels |
| `SentToJail` | Token jumps to the In Jail cell, bars drop |
| `LeftJail` | Bars lift, token steps out |
| `Bankrupt` | Player panel grays out, deeds fly to the creditor or the Bank |
| `GameOver` | Mr. Monopoly celebration, photo-style final scores |

## Reference screenshots

The user's gameplay screenshots are in `Desktop/assets for all games/monopoly camera examples/` (7 images, outside the repo). What they show:

- **Scale:** the camera sits low over the board (roughly 20 to 35 degrees above the surface) and close, so a tile fills a good part of the screen and tokens look large. The whole board is rarely in view during play.
- **Setting:** the board lies on a wooden table in a sunlit room (window, potted plants), with a 3D city in the middle on the living board.
- **Dialogs:** a centered green panel with the player's name in a darker green header, an icon or card image in the middle, and one confirm button strip at the bottom ("Time to Play!", "Draw Card", the card text with Mr. Monopoly, "You owe M50 / Pay M50"). The background is blurred while it is open.
- **Player cards:** bottom center, one card per player in their color: token icon and name, cash (Monopoly Plus uses an M glyph; this project shows $), and a small grid of the properties they own. The active player's card is raised and larger.
- **Turn order:** at the start, a "Turn Order" list with numbered colored rows, and numbered pins above each token lined up on the board edge.
- **Board details:** houses are bright green, chunky, and lined up along the color bar; property names are readable at the low camera angle.

## Sources

- PureXbox review (Xbox One): https://www.purexbox.com/reviews/xbox-one/monopoly_plus
- Destructoid, Monopoly for Nintendo Switch review (port of Plus): https://www.destructoid.com/reviews/review-monopoly-for-nintendo-switch/
- Xbox Store listing (official description): https://www.xbox.com/en-US/games/store/monopoly-plus/c0cb2cvzvsnr
- PlayStation listing: https://playstation.com/en-us/games/monopoly-plus-ps4/
- Giant Bomb entry: https://www.giantbomb.com/monopoly-plus/3030-55408/
- Midlife Gamer Geek review: https://midlifegamergeek.com/2021/02/04/review-monopoly-plus/
- 1 Broke Gamer Girl review (PS4): https://1brokegamergirl.wordpress.com/tag/monopoly-plus/
- GameFAQs Switch thread (port comparison): https://gamefaqs.gamespot.com/boards/208604-monopoly-for-nintendo-switch/75942565
- (2024) Yahoo review of Ubisoft's new MONOPOLY: https://tech.yahoo.com/general/articles/monopoly-review-ubisoft-video-game-160000443.html
- (2024) Hasbro / Ubisoft press release: https://newsroom.hasbro.com/static-files/964a7846-ce65-406b-b649-ed17fdbdf288
