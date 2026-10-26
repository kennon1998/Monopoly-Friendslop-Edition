# Monopoly (US Standard Edition): Rules and Data Reference

Source of truth for game rules and numbers in this project. Machine readable copies of the board, deeds, cards and rule constants live in `Assets/Resources/GameData/`. If this file and the JSON ever disagree, fix the JSON to match this file.

Target edition: **2008 to 2024 US standard edition values**. The 40 space board, prices and rents are unchanged in every printing since 2008: Income Tax is a flat $200, Luxury Tax is $100, Free Parking does nothing, and auctions are mandatory. Card text is the part that changes between printings, so card decks are stored as swappable data.

## TL;DR

- **Economics are stable since 2008.** All 28 title deeds (prices, rents, house costs, mortgage values) are the same in 2008 to 2024 printings and the January 2025 refresh (Hasbro product G0009). The 2025 refresh renamed Oriental Avenue to **Rhode Island Avenue** with identical numbers.
- **Card decks have changed three times:**
  - 2008: standardized.
  - October 2021: Hasbro replaced all 16 Community Chest cards with fan voted "community" cards.
  - 2025 G0009 refresh: reportedly back to the pre 2021 text with small rewordings (for example "You adopted a puppy, pay $50" replaces "Doctor's fee"). This comes from one fan collector site and is not confirmed in the rulebook.
- **Older rules to keep only as optional toggles:**
  - Income Tax "$200 or 10% of total worth" and Luxury Tax $75 are pre 2008.
  - "Bidding may start at any price" is the 2004 to 2008 auction rule. Current rules start auctions at $10 with $1 minimum raises.
  - The 2007 rulebook said 2 to 8 players. Current boxes say 2 to 6, even though they ship 8 tokens.

---

## Edition and Version Matrix

| Item | Pre 2008 classic (Hasbro 2004/2007 "00009" rules) | 2008 to 2024 standard (C1009 era) | 2025 refresh (G0009) |
|---|---|---|---|
| Income Tax | Choose $200 or 10% of total worth, decided before counting | Flat $200 | Flat $200 (Wikipedia board layout, not checked in rulebook) |
| Luxury Tax | $75 | $100 | $100 (same source) |
| Starting bills | 2x500, 2x100, 2x50, 6x20, 5x10, 5x5, 5x1 | 2x500, 4x100, 1x50, 1x20, 2x10, 1x5, 5x1 | Unverified (sources conflict) |
| Auction start | Any price | Starts at $10, raise by $1 or more, no turn order | Not verified |
| Light blue street #1 | Oriental Avenue | Oriental Avenue | Rhode Island Avenue |
| Marvin Gardens base rent | $22 in some older printings | $24 | $24 |
| Community Chest | Classic text | Classic until Oct 2021, then the 2021 fan voted deck | Reportedly classic text with small edits |
| Player count on box | 2 to 8 (2007 rules) | 2 to 6 | 2 to 6 |

---

## 1. Board Layout

Movement is clockwise. Railroads and utilities have their own group IDs.

| Index | Name | Type | Group |
|---|---|---|---|
| 0 | GO | Corner | |
| 1 | Mediterranean Avenue | Property | Brown |
| 2 | Community Chest | CommunityChest | |
| 3 | Baltic Avenue | Property | Brown |
| 4 | Income Tax | Tax | |
| 5 | Reading Railroad | Railroad | Railroad |
| 6 | Oriental Avenue (Rhode Island Avenue in 2025) | Property | LightBlue |
| 7 | Chance | Chance | |
| 8 | Vermont Avenue | Property | LightBlue |
| 9 | Connecticut Avenue | Property | LightBlue |
| 10 | Jail / Just Visiting | Corner | |
| 11 | St. Charles Place | Property | Pink |
| 12 | Electric Company | Utility | Utility |
| 13 | States Avenue | Property | Pink |
| 14 | Virginia Avenue | Property | Pink |
| 15 | Pennsylvania Railroad | Railroad | Railroad |
| 16 | St. James Place | Property | Orange |
| 17 | Community Chest | CommunityChest | |
| 18 | Tennessee Avenue | Property | Orange |
| 19 | New York Avenue | Property | Orange |
| 20 | Free Parking | Corner | |
| 21 | Kentucky Avenue | Property | Red |
| 22 | Chance | Chance | |
| 23 | Indiana Avenue | Property | Red |
| 24 | Illinois Avenue | Property | Red |
| 25 | B&O Railroad | Railroad | Railroad |
| 26 | Atlantic Avenue | Property | Yellow |
| 27 | Ventnor Avenue | Property | Yellow |
| 28 | Water Works | Utility | Utility |
| 29 | Marvin Gardens | Property | Yellow |
| 30 | Go To Jail | Corner | |
| 31 | Pacific Avenue | Property | Green |
| 32 | North Carolina Avenue | Property | Green |
| 33 | Community Chest | CommunityChest | |
| 34 | Pennsylvania Avenue | Property | Green |
| 35 | Short Line | Railroad | Railroad |
| 36 | Chance | Chance | |
| 37 | Park Place | Property | DarkBlue |
| 38 | Luxury Tax | Tax | |
| 39 | Boardwalk | Property | DarkBlue |

Constants:
- Chance indices: 7, 22, 36.
- Community Chest indices: 2, 17, 33.
- Railroad indices: 5, 15, 25, 35.
- Utility indices: 12, 28.
- Jail is index 10. "In jail" is a flag on the player, not a separate space.

---

## 2. Property Data

### Color properties (2008 to present values)

- Set rent is double the base rent and applies only to unimproved lots in a complete color set.
- Hotel cost equals house cost, paid on top of returning the 4 houses.
- Mortgage value is half the price.
- Unmortgage cost is mortgage value x 1.10, rounded up to whole dollars (matches printed 2008+ deeds).

| Idx | Property | Price | Base | Set | 1H | 2H | 3H | 4H | Hotel | House $ | Hotel $ | Mortgage | Unmortgage |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | Mediterranean | 60 | 2 | 4 | 10 | 30 | 90 | 160 | 250 | 50 | 50 | 30 | 33 |
| 3 | Baltic | 60 | 4 | 8 | 20 | 60 | 180 | 320 | 450 | 50 | 50 | 30 | 33 |
| 6 | Oriental / Rhode Island | 100 | 6 | 12 | 30 | 90 | 270 | 400 | 550 | 50 | 50 | 50 | 55 |
| 8 | Vermont | 100 | 6 | 12 | 30 | 90 | 270 | 400 | 550 | 50 | 50 | 50 | 55 |
| 9 | Connecticut | 120 | 8 | 16 | 40 | 100 | 300 | 450 | 600 | 50 | 50 | 60 | 66 |
| 11 | St. Charles | 140 | 10 | 20 | 50 | 150 | 450 | 625 | 750 | 100 | 100 | 70 | 77 |
| 13 | States | 140 | 10 | 20 | 50 | 150 | 450 | 625 | 750 | 100 | 100 | 70 | 77 |
| 14 | Virginia | 160 | 12 | 24 | 60 | 180 | 500 | 700 | 900 | 100 | 100 | 80 | 88 |
| 16 | St. James | 180 | 14 | 28 | 70 | 200 | 550 | 750 | 950 | 100 | 100 | 90 | 99 |
| 18 | Tennessee | 180 | 14 | 28 | 70 | 200 | 550 | 750 | 950 | 100 | 100 | 90 | 99 |
| 19 | New York | 200 | 16 | 32 | 80 | 220 | 600 | 800 | 1000 | 100 | 100 | 100 | 110 |
| 21 | Kentucky | 220 | 18 | 36 | 90 | 250 | 700 | 875 | 1050 | 150 | 150 | 110 | 121 |
| 23 | Indiana | 220 | 18 | 36 | 90 | 250 | 700 | 875 | 1050 | 150 | 150 | 110 | 121 |
| 24 | Illinois | 240 | 20 | 40 | 100 | 300 | 750 | 925 | 1100 | 150 | 150 | 120 | 132 |
| 26 | Atlantic | 260 | 22 | 44 | 110 | 330 | 800 | 975 | 1150 | 150 | 150 | 130 | 143 |
| 27 | Ventnor | 260 | 22 | 44 | 110 | 330 | 800 | 975 | 1150 | 150 | 150 | 130 | 143 |
| 29 | Marvin Gardens | 280 | 24 | 48 | 120 | 360 | 850 | 1025 | 1200 | 150 | 150 | 140 | 154 |
| 31 | Pacific | 300 | 26 | 52 | 130 | 390 | 900 | 1100 | 1275 | 200 | 200 | 150 | 165 |
| 32 | North Carolina | 300 | 26 | 52 | 130 | 390 | 900 | 1100 | 1275 | 200 | 200 | 150 | 165 |
| 34 | Pennsylvania Ave | 320 | 28 | 56 | 150 | 450 | 1000 | 1200 | 1400 | 200 | 200 | 160 | 176 |
| 37 | Park Place | 350 | 35 | 70 | 175 | 500 | 1100 | 1300 | 1500 | 200 | 200 | 175 | 193 |
| 39 | Boardwalk | 400 | 50 | 100 | 200 | 600 | 1400 | 1700 | 2000 | 200 | 200 | 200 | 220 |

Cross check notes:
- Values match the Wikibooks Properties Reference and Official Rules pages, the Drexel CS course table, the Falstad table, and Monopoly Land's rent table.
- Only discrepancy between sources: Marvin Gardens base rent ($22 in older editions, $24 now).
- Park Place's exact unmortgage figure is 192.5; round up to 193.

### Railroads (indices 5, 15, 25, 35)

| Railroads owned | 1 | 2 | 3 | 4 |
|---|---|---|---|---|
| Rent | $25 | $50 | $100 | $200 |

- Price $200, mortgage value $100, unmortgage cost $110.
- Count every railroad the owner holds, including mortgaged ones (Hasbro FAQ insert: an owner of all four with one mortgaged still collects $200 on an unmortgaged one).

### Utilities (indices 12, 28)

- Price $150, mortgage value $75, unmortgage cost $83 (82.5 rounded up).
- Rent is **4x the dice total** if the owner has one utility, **10x the dice total** if they own both.
- Dice total is the roll that moved the player there.

---

## 3. Tax and Corner Spaces

| Space | Current rule (2008+) | Older / variant |
|---|---|---|
| GO (0) | Collect $200 each time you land on or pass GO, by dice or card, unless the card says otherwise. Once per lap. | $400 for landing exactly on GO is a house rule. |
| Income Tax (4) | Pay $200 to the Bank. | Pre 2008: choose $200 or 10% of total worth (cash + printed property prices, mortgaged or not + building cost), declared before adding it up. Short Game always uses flat $200. |
| Jail / Just Visiting (10) | Landing there by a normal move is Just Visiting, no penalty. | |
| Free Parking (20) | Nothing happens. No money, property or reward. | Jackpot variants are house rules. |
| Go To Jail (30) | Move straight to Jail. Do not pass GO, do not collect $200. Turn ends; any doubles bonus roll is cancelled. | |
| Luxury Tax (38) | Pay $100 to the Bank. | Pre 2008: $75. |

All taxes and fines go to the **Bank**, never to Free Parking (unless the Free Parking house rule is on).

---

## 4. Chance Cards (16)

Effects paraphrased. This is the 2008 to 2024 US deck. 2025 notes are from fan sources and unconfirmed.

| # | Effect | Amount / destination | Collect $200 if passing GO? | 2025 note |
|---|---|---|---|---|
| C1 | Advance to Boardwalk | Index 39 | No clause on card; cannot pass GO from any Chance space, so it never matters | Still no clause |
| C2 | Advance to GO | Index 0; collect $200 | Yes ($200 on arrival) | |
| C3 | Advance to Illinois Avenue | Index 24 | Yes, if passing GO (only from 36) | |
| C4 | Advance to St. Charles Place | Index 11 | Yes, if passing GO (from 22 or 36) | |
| C5 | Advance to nearest railroad ahead. Buy if unowned; if owned pay **twice** normal railroad rent. | 7 to 15, 22 to 25, 36 to 5 | Yes, if passing GO (from 36) | Reworded "next Railroad" |
| C6 | Duplicate of C5 (two copies in deck) | Same | Same | Same |
| C7 | Advance to nearest utility ahead. Buy if unowned; if owned **roll dice again** and pay 10x that roll regardless of utilities owned. | 7 to 12, 22 to 28, 36 to 12 | Yes, if passing GO (from 36) | Reworded "next Utility" |
| C8 | Bank pays you a dividend | +$50 | | One 2018 printing had a "MONEY GRAB" card instead |
| C9 | Get Out of Jail Free; keep until used, traded or sold | | | |
| C10 | Go back 3 spaces and resolve the new space | 7 to 4 (Income Tax), 22 to 19 (New York Ave), 36 to 33 (Community Chest) | No, moving backward | |
| C11 | Go directly to Jail | Index 10, jailed | No | |
| C12 | General repairs | Pay $25 per house, $100 per hotel you own | | |
| C13 | Speeding fine | Pay $15 | | |
| C14 | Advance to Reading Railroad | Index 5; normal railroad rent if owned | Yes (always passes GO from 7/22/36) | |
| C15 | Elected Chairman of the Board | Pay each other player $50 | | "Chairperson" in 2025 |
| C16 | Building loan matures | +$150 | | |

In a 6 player game C15 costs $250.

---

## 5. Community Chest Cards (16)

Implementation needs a config enum `CommunityChestDeck` with values Classic2008, FanVoted2021, Refresh2025.

### A) Classic 2008 to Sept 2021 deck (default for a classic build; 2025 reportedly returns to it)

| # | Effect | Amount | 2025 note (unconfirmed) |
|---|---|---|---|
| CC1 | Advance to GO | +$200 | |
| CC2 | Bank error in your favor | +$200 | |
| CC3 | Doctor's fee | -$50 | "You adopted a puppy", -$50 |
| CC4 | Sale of stock | +$50 | |
| CC5 | Get Out of Jail Free | Keep until used, traded or sold | |
| CC6 | Go directly to Jail, no GO salary | | |
| CC7 | Holiday fund matures | +$100 | |
| CC8 | Income tax refund | +$20 | |
| CC9 | Birthday | Collect $10 from each other player (+$50 in 6 player game) | |
| CC10 | Life insurance matures | +$100 | |
| CC11 | Hospital fees | -$100 | |
| CC12 | School fees | -$50 | |
| CC13 | Consultancy fee | +$25 | |
| CC14 | Street repairs | Pay $40 per house, $115 per hotel | |
| CC15 | Second prize in a beauty contest | +$10 | Possibly reworded |
| CC16 | Inheritance | +$100 | "Mysterious inheritance", +$100 |

Older pre 2008 variants included Grand Opera Night (collect $50 from every player), school tax $150, and hospital $100 vs $50.

### B) October 2021 fan voted deck (Hasbro newsroom announced it; texts from Monopoly Land and the Monopoly Wiki)

| # | Effect (paraphrased) | Amount |
|---|---|---|
| F1 | Spending time with an elderly neighbor | +$100 |
| F2 | Cleaning up town paths | +$50 |
| F3 | Volunteering at a blood drive | +$10 |
| F4 | Buying bake sale cookies | -$50 |
| F5 | Rescuing a puppy: Get Out of Jail Free | Keep |
| F6 | Block / street party | Collect $10 from each player |
| F7 | Loud music at night: go directly to Jail | No GO salary |
| F8 | Helping a neighbor with groceries | +$20 |
| F9 | Building a school playground | +$100 |
| F10 | Playing games at a children's hospital | +$100 |
| F11 | Car wash fundraiser with your windows down | -$100 |
| F12 | Finishing a charity foot race: advance to GO | +$200 |
| F13 | Storm clean up for neighbors | +$200 |
| F14 | Donation to an animal shelter | -$50 |
| F15 | Missed home improvement project: repairs | Pay $40 per house, $115 per hotel |
| F16 | Organizing a bake sale | +$25 |

The 2021 deck keeps exactly the same set of amounts as the classic deck. Only flavor text changed, so one numeric definition works for both.

---

## 6. Bank and Components

| Item | Value | Source / version |
|---|---|---|
| Starting cash | $1,500 per player | All editions |
| Starting bills, 2008 to 2024 | 2x$500, 4x$100, 1x$50, 1x$20, 2x$10, 1x$5, 5x$1 | Monopoly Land; Wikibooks |
| Starting bills, pre 2008 | 2x$500, 2x$100, 2x$50, 6x$20, 5x$10, 5x$5, 5x$1 | Hasbro 2005 and 2007 rulebooks |
| Denominations | $1, $5, $10, $20, $50, $100, $500 | |
| Total money | $15,140 in older US sets (secondary sources; varies) | Unverified for 2025 |
| Bank runs out? | **Never.** Banker writes IOUs as needed. | Hasbro 2005 and 2007 rules |
| Houses / hotels | **32 / 12, hard limit** | All editions |
| Title deeds | 28 (22 streets, 4 railroads, 2 utilities) | |
| Chance / Community Chest | 16 / 16 | |
| Dice | 2 (2007 box adds Speed Die as a variant) | |
| Tokens | 8 in current boxes | G0009: Scottie Dog, Hazel the Cat, Racecar, Top Hat, Thimble, Rubber Ducky, Penguin, Sack of Money |
| Player count | Current boxes 2 to 6; 2007 rules 2 to 8 | |
| 6 player note | Official rules only say the Banker may act purely as Banker and Auctioneer when more than five play. Online the server is the Bank, so this does not apply. | |

Model money as an integer with no bill tracking. Physical bills only matter for making change.

---

## 7. Complete Official Rules

**Turn order.** Everyone rolls; highest total goes first. Re roll ties (implementation choice). Play passes left (clockwise). Several tokens can share a space.

**Rolling and moving.** Roll 2d6, move clockwise by the total, resolve the space.

**Doubles.**
- After resolving the space, roll again.
- On a **third consecutive doubles**, go straight to Jail. Do not move by that roll; turn ends.
- Being sent to Jail during a doubles turn cancels the bonus roll.

**Jail.**
- Sent there by: landing on Go To Jail, a Go to Jail card, or three doubles. Never collect $200 on the way.
- Ways out:
  1. Pay $50 before rolling on your 1st or 2nd jailed turn.
  2. Use or buy a Get Out of Jail Free card.
  3. Roll doubles on any of your next 3 turns.
- Rolling doubles out of jail: move by that roll and **do not roll again**.
- If the 3rd attempt also fails, you **must pay $50** and move by that third roll.
- After paying or using a card, roll and move normally. A double rolled after paying is ordinary and grants another roll (Wikibooks, citing 2007 rules).
- In Jail you can still collect rent, buy and sell property, build and sell buildings, trade, mortgage, and bid in auctions (Hasbro consumer care FAQ).

**Buying property.** Landing on an unowned property, by dice or card, lets you buy it at the printed price.

**Auctions.**
- If the player declines, the Banker **must** auction it.
- Every player may bid, **including the one who declined**.
- Current rules: start at $10, raise by $1 or more, no turn order, highest bidder pays the Bank. No bids: it stays with the Bank.
- 2004 to 2008 rules: bidding may start at any price.

**Rent.**
- Owner collects the deed rent. Mortgaged properties collect nothing.
- Physical rules deadline: owner must ask before the next player rolls (2007 rulebook: before the second player following throws the dice).

**Monopoly double rent.** Unimproved lots in a full color set charge double, even if another lot in the set is mortgaged.

**Building.**
- Need the whole color set and **no mortgaged lot in that group**.
- Build at any time (2005 rules said during your turn; current rules say you need not wait). Pick one setting for online play.
- **Build evenly:** house counts within a group differ by at most 1. Max 4 houses per lot.
- **Sell evenly** the same way.

**Hotels.**
- Require 4 houses on **every** lot in the group.
- Pay the hotel price and return 4 houses to the Bank. One hotel per lot.

**Housing shortage.**
- No houses in the Bank means nobody builds until houses return.
- When 2+ players want more buildings than remain, the Bank auctions them one at a time (current rules start at $10).
- No substitute pieces.
- Selling a hotel back requires the Bank to have 4 houses to replace it; otherwise you must sell the whole group down.

**Selling buildings.**
- Back to the Bank only, at half price, at any time.
- Hotels sell all at once, or break down one house at a time (a hotel counts as 5 houses).

**Mortgages.**
- First sell **all buildings in the whole color group**. Then take the mortgage value; deed turns face down.
- Unmortgage costs mortgage value plus 10%.
- No building in a group that has a mortgaged lot.
- Nobody else can lift your mortgage.

**Transferring a mortgaged property** (trade, sale or bankruptcy): the new owner must **immediately** either:
- Pay mortgage plus 10% to lift it, or
- Pay just the 10% and keep it mortgaged. Lifting later costs the principal **plus another 10%**.

**Trading.**
- Allowed: properties (unimproved groups only), cash, Get Out of Jail Free cards, any agreed price, any time.
- Not allowed: buildings, loans between players, rent immunity deals. Only the Bank lends, and only via mortgages.

**Owing more than you can pay.** Raise money by selling buildings and mortgaging. Still short: bankrupt.

**Bankruptcy to a player.**
- Buildings go back to the Bank at half price; that cash goes to the creditor.
- Creditor gets all cash, properties and Get Out of Jail Free cards.
- Mortgaged properties transfer with the immediate 10% fee.

**Bankruptcy to the Bank** (taxes or card penalties):
- All assets go to the Bank, mortgages cancelled, Get Out of Jail Free cards return to the bottom of their decks.
- Bank **immediately auctions every property**, without buildings.

**End of game.** Last player left wins.

**Short Game (60 to 90 min, Hasbro 2005 rulebook):**
1. Deal 3 random title deeds free to each player.
2. A hotel needs only 3 houses per lot. Hotel rent unchanged; sell back value counts one fewer house.
3. Jail: must leave on your next turn. May roll for doubles and, if failing, pay $50 the same turn.
4. Income Tax flat $200.
5. Game ends at the **first bankruptcy**. Score remaining players by cash + printed price of unmortgaged properties + half printed price of mortgaged properties + houses at purchase price + hotels at purchase price plus 3 houses. Highest total wins.

(Monopoly Wiki records an older short game version ending at the second bankruptcy.)

**Time Limit Game:**
1. Agree an end time.
2. Deal 2 title deeds to each player, who pay the Bank for them.
3. At the deadline, total assets; richest player wins.

---

## 8. Rule Ambiguities for a Digital Build

| Edge case | Official answer / recommendation |
|---|---|
| Rent must be requested before next roll | Physical rule only. Charge rent automatically by default; offer a "must claim" toggle with a timer. |
| Sent to Jail: $200 for passing GO? | No. But if you passed GO first, then landed on Chance/Community Chest and drew Go to Jail, you keep the $200 (Hasbro FAQ insert). |
| Landing on GO vs passing | $200 either way. Passing GO by dice then drawing Advance to GO pays $200 twice. |
| Rent when owner is in Jail | Owed in full. |
| Mortgaged lot inside a monopoly | That lot charges no rent. Unmortgaged lots in the group still charge double. Mortgaged railroads and utilities still count toward owner's total. |
| Utility via Chance: new roll? | Yes. Fresh roll, pay 10x regardless of utilities owned. |
| Railroad via Chance | Twice normal rent for owner's railroad count (max $400). |
| Card moves you onto a property | Order: (1) pay GO salary if card allows and you pass GO; (2) resolve new space fully (buy/auction, rent, or tax/card on Go Back 3). |
| Go Back 3 from index 36 lands on Community Chest | Draw the Community Chest card (chained draws). |
| Doubles bonus roll after card movement | Still counts. Card movement does not cancel doubles unless it sends you to Jail. |
| Doubles while leaving Jail | Move by that roll; no extra roll. |
| Paying $50 on 3rd failed jail turn without the cash | Raise money as normal; otherwise bankruptcy to the Bank. |
| Get Out of Jail Free on 3rd failed roll | Wikibooks: the $50 is charged and the card cannot be used then. Allow the card **before** rolling. |
| Repairs cards | Count only your own buildings. A hotel counts only as a hotel, not also as houses. |
| "Collect from each player" when a payer cannot pay | That payer enters raise money / bankruptcy flow with you as creditor. |
| Chairman card in 6 player game | Pay $250 (less with fewer opponents). Rules do not say how to split bankruptcy among several creditors. Recommended: treat as bankruptcy to the Bank. |
| Building any time vs on your turn | Allow in any phase except mid auction. Lock during dice resolution to avoid race conditions. |
| Housing shortage auctions | Trigger when several players request more houses than remain. Applies to hotels too. |
| Auction with no bids | Property stays with the Bank. |
| Get Out of Jail Free cards drawn | Remove from deck while held; return to bottom of own deck when used. |
| Deck handling | Shuffle once. Drawn card goes to the bottom: a queue, not a random draw. |
| Unmortgage rounding | Use printed deed values (round up). |
| Bank money | Unlimited; houses and hotels limited. |

---

## 9. Common House Rules (UNOFFICIAL, optional toggles)

| Toggle | Description |
|---|---|
| FreeParkingPot | Taxes and fines go into a pot; landing on Free Parking takes it. Variants: seed $500, or only tax money. Hasbro's 2025 Free Parking Jackpot Expansion makes a spinner version official, but only as an expansion. |
| DoubleGo | Landing exactly on GO pays $400. |
| NoAuctions | Declined property stays unowned. Makes games much longer. |
| FirstLapNoBuy | Cannot buy until you have passed GO once. |
| NoRentInJail | Jailed owners cannot collect rent. |
| EvenBuildingOff | Houses can stack on a single lot. |
| PlayerLoans / RentImmunity | Allow loans between players and rent free deals. |
| AutoRent vs ClaimRent | Rent charged automatically or must be claimed. |
| IncomeTaxChoice | Pre 2008: $200 or 10% of total worth. |
| LuxuryTax75 | Pre 2008 amount. |
| AuctionStartAny | 2004 to 2008 rule. |
| SpeedDie | Hasbro official 2007 variant: +$1,000 starting cash, third die from first time passing GO. |
| JailRentFree / ExtraJail | Other variants. |

All unofficial except where noted; Hasbro's rules sheet advises against house rules.

---

## Caveats

- **2025 G0009 cards.** The G0009 rulebook PDF could not be opened. The claim that 2025 went back to classic decks (puppy, inheritance, chairperson rewordings) comes from worldofmonopoly.com snippets. Treat exact 2025 card text and amounts as unconfirmed.
- **Starting bills.** Wikipedia gives a split labeled "US editions (1935 to 2008, 2026 onward)" suggesting the newest printing returned to pre 2008 bills, but cites no source. The $1,500 total is not in dispute.
- **Expansion rule sheets.** Some 2025 expansion sheets show Income Tax as "pay $25 per property you own"; appears tied to expansions. Base 2025 board reportedly still says $200.
- **Total bank money.** $15,140 is from secondary sources about older sets.
- **Rule wording drift.** Where 2005/2007 Hasbro rules and the current folded sheet differ (rent deadline, building during your turn vs any time), this file gives the current rule and notes the older one.

---

## Sources

- https://en.wikipedia.org/wiki/Chance_and_Community_Chest_cards
- https://www.worldofmonopoly.com/northamerica/usa/country/classic/2025.php
- https://www.worldofmonopoly.com/northamerica/usa/gamehistory/candcc-2008.php
- https://www.worldofmonopoly.com/northamerica/usa/country/classic/2017.php
- http://worldofmonopoly.com/northamerica/usa/gamehistory/candcc-2021.php
- https://www.monopolyland.com/list-monopoly-chance-community-chest-cards/
- https://www.monopolyland.com/monopoly-luxury-tax/
- https://www.monopolyland.com/monopoly-income-tax-rules/
- https://www.monopolyland.com/monopoly-rent-rules/
- https://www.zpag.net/Jeux/list_of_all_monopoly_Chance_Community_Chest.html
- https://www.cbsnews.com/amp/boston/news/monopoly-community-chest-changes-hasbro
- https://monopoly-game.io/en/blog/monopoly-chance-cards
- https://officialgamerules.org/game-rules/monopoly/
- https://instructions.hasbro.com/en-us/instruction/monopoly-board-game-classic-game-with-storage-tray-and-larger-tokens-family-games-8
- https://instructions.hasbro.com/en-us/instruction/monopoly-board-game-for-ages-8-for-2-6-players-includes-8-tokens-tokens-may-vary
- https://instructions.hasbro.com/api/download/C1009_en-ca_monopoly-game.pdf
- https://instructions.hasbro.com/api/download/C1009_en-gb_monopoly-game.pdf
- https://www.hasbro.com/common/instruct/Monopoly_Vintage.pdf
- https://www.hasbro.com/common/instruct/00009.pdf
- https://hasbro-new.custhelp.com/app/answers/detail/a_id/14/
- https://www.falstad.com/monopoly.html
- https://www.cs.drexel.edu/~popyack/Courses/CSP/Wi18/assignments/HW5/MonopolyBoard_prices.html
- https://en.wikibooks.org/wiki/Monopoly/Official_Rules
- https://en.wikibooks.org/wiki/Monopoly/Properties_reference
- http://richard_wilding.tripod.com/faq.htm
- https://monopoly.fandom.com/wiki/Community_Chest
- https://monopoly.fandom.com/wiki/Official_Rules
- https://monopoly.fandom.com/wiki/90th_Anniversary_Edition
- https://monopoly.fandom.com/wiki/Monopoly_Expansion
- https://board.games.narkive.com/AuebJ8jw/monopoly-game-how-much-money-allowed-at-beginning
- https://www.scribd.com/document/293893734/Monopoly-Rules
