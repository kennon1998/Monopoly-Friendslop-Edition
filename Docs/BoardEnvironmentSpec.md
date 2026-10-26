# Board Environment Visual Spec

Reference: Monopoly Plus (Ubisoft / Asobo Studio, 2014) "Living Board" mode.

This document describes the look and feel of the 3D environment surrounding and inside the board. Claude Code should read this alongside FigmaKitReference.md when building the board scene.

## Concept

The board sits on a table or platform. The empty space inside the board (the center square) and the area around the outside of the board are filled with a miniature 3D city that grows and changes as players buy properties, build houses and build hotels. The city is not flat art. It is geometry: low poly buildings, trees, roads, tiny vehicles, streetlights and decorative props rendered in the scene behind and around the board tiles.

## Center of the board (the 1008x1008 Figma unit square)

The Figma kit puts the Monopoly logo and card piles here. In the 3D scene, replace that flat center with a diorama city built from simple geometry:

- **Terrain base:** a slightly raised platform with a subtle grass or pavement texture, sitting flush with the inner edges of the board tiles.
- **Buildings:** low poly block buildings, 2 to 5 stories. Each color group gets a neighborhood zone inside the center, loosely mapped to that group's side of the board (Brown and LightBlue near the bottom edge, Pink and Orange near the left, Red and Yellow near the top, Green and DarkBlue near the right). Buildings start as empty lots (flat ground, maybe a fence or sign). When a player buys a property, a small building appears in that zone. Each house upgrade adds a floor or a wing. A hotel replaces the building with a taller, fancier structure.
- **Roads:** thin roads or paths winding between the neighborhoods. No traffic simulation needed, but a couple of parked low poly cars or trucks add life.
- **Trees and greenery:** small clusters of low poly trees, bushes, park benches, lampposts scattered between buildings. A tiny park or fountain in the center.
- **Utilities:** a small power plant model (smokestacks, wires) for Electric Company and a water tower for Water Works, placed at fixed positions.
- **Railroads:** four small train station models or track segments, one per railroad, placed near the edges.

## Outside the board (the area between the board edge and the camera frame)

The board does not float in a void. The area outside the board tiles, filling the rest of the camera view, should have:

- **A table or surface:** the board sits on a wooden table, a desk, or a dark felt surface. Monopoly Plus uses a warm wooden table with soft lighting.
- **Ambient city backdrop:** beyond the table edges, a blurred or low detail city skyline or room environment. This can be a simple skybox, a panoramic texture, or a ring of tall silhouette buildings around the edges of the view. Keep it dim and out of focus so the board stays the visual center.
- **Lighting:** warm overhead light centered on the board, like a pendant lamp over a game table. Soft shadows from the board edges and from the center city buildings. A subtle ambient occlusion pass to ground the board on the table.

## What grows and when

| Game event | Visual change in the center city |
|---|---|
| Player buys a property | A small building or structure pops up (scale from 0 to 1 over ~0.5 seconds) in that property's neighborhood zone. Tinted with the property's color group. |
| House 1 added | Building gains a second floor or extension. A small construction scaffold appears briefly then disappears. |
| House 2 | Third floor or wing added. |
| House 3 | Building is now a mid rise. |
| House 4 | Building is tall, detailed, has lit windows. |
| Hotel | Building replaced by a grand structure: columns, awning, signage. A brief sparkle or confetti particle burst. |
| Property mortgaged | Building goes grey and dim. A "for sale" sign or boarded windows. |
| Property unmortgaged | Color and lights return. |
| Player goes bankrupt | Their buildings crumble or fade out over ~1 second. The lots return to empty. |
| Ownership transfer via trade | Buildings briefly flash white then settle into the new owner's color tint. |

## Style notes

- **Poly count:** keep it low. The board game itself is the gameplay surface. The city is decoration. Use Unity's URP with simple unlit or toon shaded materials.
- **Color palette:** match the Figma kit property colors for building tints. Use warm neutrals (tan, cream, brick red, slate) for the base buildings so the color group tint reads clearly as an overlay or accent.
- **Scale:** buildings in the center should be roughly 0.5 to 2 Unity units tall. The board itself is about 13.72 units across (1372 Figma units / 100). A 5 story hotel at 2 units tall looks right next to a board that big.
- **Camera:** the default camera angle is an isometric or 3/4 overhead view looking down at the board at about 45 to 60 degrees. The camera swings to follow the active player's token on each turn, framing the relevant side of the board. On dice rolls, the camera pulls in closer. On board overview, the camera pulls back to show the full board and city.

## What this is NOT

- This is not a street level walk through. The player never goes inside the city.
- The buildings do not need interiors.
- There is no weather, day/night cycle or pedestrian simulation. (Those are Monopoly 2024 features, not in scope.)
- The Chance and Community Chest card piles can sit on a small decorative table or stand inside the center city, or float above it as UI elements.

## Implementation priority

1. Get the board tiles, tokens and basic gameplay working on a flat surface first.
2. Add the table and ambient lighting second.
3. Add the center city as a stretch goal. Start with static placeholder buildings and then add the grow/shrink animations tied to game events.
4. The outside backdrop (skybox, blurred skyline) is the lowest priority and can be a solid dark color until everything else works.
