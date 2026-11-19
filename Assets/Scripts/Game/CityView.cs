using System;
using System.Collections;
using System.Collections.Generic;
using Monopoly.Core;
using UnityEngine;

namespace Monopoly.Game
{
    /// <summary>
    /// Monopoly Plus "living board" city filling the square inside the ring of tiles (see Docs/BoardEnvironmentSpec.md).
    /// The square is a 9 x 9 grid of cells, each one tile wide, so every city column lines up with a board tile column.
    /// The outer ring of cells is the property frontage: one building directly in front of each tile that grows with
    /// ownership and houses (a hotel becomes a grand 2 unit tower; railroads are stations, utilities a power plant /
    /// water tower). The inner 7 x 7 cells are downtown: towers rising toward a central landmark, parks and a fountain,
    /// with cars on the streets. The street between frontage and downtown stays clear for the dice.
    /// The layout is seeded, so the city looks the same every game.
    /// </summary>
    public sealed partial class CityView : MonoBehaviour
    {
        const float Base = 0.04f;
        /// <summary>Grid cells per side; each is one tile wide, so city columns line up with tile columns.</summary>
        const int Cells = 9;
        /// <summary>Sidewalk pad size as a fraction of a cell; the rest is street.</summary>
        const float Pad = 0.76f;
        /// <summary>Outer-ring pads span this depth band (in cells from the board edge), leaving a wider street behind them for the dice.</summary>
        const float RingPadFrom = 0.06f, RingPadTo = 0.8f;

        /// <summary>Distance in from the board's inner edge to the middle of the street where thrown dice land.</summary>
        public static float StreetDepth => BoardLayout.TileWidthWorld * (RingPadTo + 1f + (1f - Pad) / 2f) / 2f;

        static float Half => BoardLayout.InnerHalfWorld;
        static float TileW => BoardLayout.TileWidthWorld;

        static readonly Color[] Palette =
        {
            new Color(0.93f, 0.90f, 0.84f), new Color(0.86f, 0.80f, 0.68f), new Color(0.72f, 0.42f, 0.34f),
            new Color(0.62f, 0.66f, 0.72f), new Color(0.80f, 0.84f, 0.86f), new Color(0.95f, 0.88f, 0.76f),
        };

        sealed class Lot
        {
            public Vector3 Center;
            public Vector3 Along, Inward;
            public float Width;
            /// <summary>One of the two small lots sharing a corner cell.</summary>
            public bool Corner;
            public int Level = int.MinValue;
            public int Owner = -2;
            public bool Mortgaged;
            public GameObject Building;
        }

        sealed class Car
        {
            public Transform Body;
            public Vector3[] Path;
            public float[] Cumulative;
            public float Speed, Distance;
            /// <summary>The path segment the car was on last frame (where the next segment search starts).</summary>
            public int Segment;
            /// <summary>Taken off its loop by a roaming player (CityView.Roam): driven, or parked where they left it.</summary>
            public bool Driven;
        }

        ModelKit kit;
        GameData data;
        Transform root;
        System.Random rng;
        Texture2D facade;
        PropertyModels models;
        /// <summary>The Blender models (Art/CityModels); every builder below falls back to primitives without them.</summary>
        CityModels library;
        /// <summary>The Blender model library, shared with the colosseum (<see cref="Arena"/>).</summary>
        public CityModels Library => library;
        /// <summary>Towers built so far; the n-th tower uses the model Towers/Tower_n, sized for it.</summary>
        int towerCount;
        /// <summary>Roof height of each downtown cell's building (0 for parks and trees), for the swinger's anchors.</summary>
        readonly float[,] roofs = new float[Cells, Cells];
        Material roof, beacon, metal, water, white, wood;
        /// <summary>Photo textures from Resources/Art/City (null when missing; the plain colors stand in).</summary>
        Texture2D cobbleTex;
        /// <summary>Wall and roof textures for every building (generated ones are destroyed with the city).</summary>
        BuildingSkins skins;
        /// <summary>
        /// The wall finish of a tower: glass curtain wall (Facade005), office windows (glass_office), tiled cladding
        /// with window bands, brick with windows, or the plain window grid.
        /// </summary>
        enum Skin { GlassGrid, GlassOffice, Tiled, Brick, Windows }
        readonly Dictionary<int, Lot> deedLots = new Dictionary<int, Lot>();
        readonly List<Car> cars = new List<Car>();
        readonly List<(Renderer renderer, float phase)> beacons = new List<(Renderer, float)>();

        /// <summary>The board's animation speed (fast forward); build, sell and crumble animations follow it.</summary>
        Func<float> animationSpeed = () => 1f;
        float Step => Time.deltaTime * animationSpeed();

        public void Build(ModelKit modelKit, GameData gameData, Transform parent, Func<float> speed)
        {
            animationSpeed = speed;
            kit = modelKit;
            data = gameData;
            rng = new System.Random(1935);
            root = new GameObject("City").transform;
            root.SetParent(parent, false);

            facade = MakeFacade();
            skins = new BuildingSkins(facade);
            library = new CityModels(kit, skins);
            models = new PropertyModels(kit, skins, library);
            cobbleTex = BuildingSkins.City("cobblestone");

            roof = kit.Lit(new Color(0.30f, 0.31f, 0.33f), 0f, 0.3f);
            beacon = kit.Lit(new Color(1f, 0.15f, 0.1f), 0f, 0.8f);
            metal = kit.Lit(new Color(0.65f, 0.67f, 0.70f), 0.7f, 0.5f);
            water = library.Water;
            white = kit.Lit(new Color(0.97f, 0.97f, 0.95f), 0f, 0.4f);
            wood = kit.Lit(new Color(0.55f, 0.40f, 0.26f), 0f, 0.2f);

            // Street level, flush with the tiles' inner edge; lots and sidewalks sit on top of it. The streets
            // between them get the road surface and markings (BuildStreets) when the road material is there.
            BuildStreets();
            // The base is only ever seen through gaps, so it is a plain dark fill rather than a second road texture
            // (it used to be a copy of the road at another scale, which showed beside the streets as a second pavement).
            Box(root, kit.Lit(new Color(0.2f, 0.2f, 0.21f), 0f, 0.1f), new Vector3(0f, Base / 2f - 0.001f, 0f), new Vector3(Half * 2f, Base - 0.002f, Half * 2f));
            BeginGround();
            BeginPeople();
            BuildFrontageBand();
            for (int side = 0; side < 4; side++)
                for (int k = 1; k <= 9; k++) BuildFrontage(side * 10 + k, k);
            BuildDowntown();
            FinishGround();
            BuildCars();
            BuildAirliner();
            BuildHelicopter();
            BuildSwinger();
            BuildWorld();
            BuildJail();
            // The world's promenade benches and planters go through the ground batcher after FinishGround baked it.
            ground.Bake(root, "World Furniture", extraMeshes);
        }

        // ---- layout ----

        /// <summary>Center of grid cell (i, j); cell 0 touches the board's left (x) or bottom (z) inner edge.</summary>
        static Vector3 Cell(int i, int j) => new Vector3(-Half + TileW * (i + 0.5f), 0f, -Half + TileW * (j + 0.5f));

        /// <summary>
        /// The outer-ring lot in front of board tile i: a property's growing building, a station, a utility, or a small
        /// shop. Each corner cell is shared by the two tiles beside the corner, so their buildings sit diagonally in it,
        /// each on the half nearest its own tile.
        /// </summary>
        void BuildFrontage(int index, int k)
        {
            var along = BoardLayout.TravelDirection(index);
            var inward = CameraDirector.Inward(along);
            var edge = BoardLayout.InnerEdgePoint(index);
            edge.y = 0f;
            float padMid = (RingPadFrom + RingPadTo) / 2f * TileW;
            bool corner = k == 1 || k == 9;
            float width = corner ? TileW * 0.34f : TileW * 0.52f;
            float alongShift = k == 1 ? 0.1f : k == 9 ? -0.1f : 0f;
            var center = edge + along * (alongShift * TileW) + inward * (corner ? 0.25f * TileW : padMid);
            LotGround(index, k, edge, along, inward, center, width);

            if (data.IsOwnable(index))
            {
                // A band in the property's color along the front of the plinth, like the tile's color bar.
                float front = corner ? 0.25f * TileW - width * 0.725f : 0.1f * TileW;
                var curb = edge + along * (alongShift * TileW) + inward * (front - 0.004f);
                Box(root, kit.Lit(DistrictColor(data.Deed(index)), 0f, 0.4f), curb + Vector3.up * ((WalkTop + LotTop) / 2f), Flat(along, corner ? width * 1.45f : Pad * TileW, 0.008f, LotTop - WalkTop - 0.004f));
                deedLots[index] = new Lot { Center = center, Along = along, Inward = inward, Width = width, Corner = corner };
            }
            else Tower(center, width * 0.9f, Range(0.25f, 0.5f), Pick(Palette), false, Skin.Tiled);
        }

        /// <summary>The inner 7 x 7 cells: towers taller toward the middle, the landmark in the center cell, parks.</summary>
        void BuildDowntown()
        {
            float pad = TileW * Pad, mid = (Cells - 1) / 2f;
            var parks = new List<(int i, int j)>();
            for (int i = 1; i < Cells - 1; i++)
            for (int j = 1; j < Cells - 1; j++)
            {
                var center = Cell(i, j);
                bool landmark = i == 4 && j == 4;
                if (landmark) { LandmarkGround(center, pad); roofs[i, j] = Landmark(center, pad); continue; }
                if ((i == 2 && j == 6) || (i == 6 && j == 2)) { FountainGround(center, pad); FountainPark(center, pad); continue; }
                bool claimed = InGrandPark(i, j) || InMuseum(i, j);
                if (rng.NextDouble() < 0.12)
                {
                    // The seeded sequence still draws the three trees this cell used to get, so the layout stays put.
                    for (int n = 0; n < 9; n++) rng.NextDouble();
                    if (!claimed) parks.Add((i, j));
                    continue;
                }
                if (claimed)
                {
                    SkipTower();
                    continue;
                }
                BlockGround(i, j, center, pad, true);
                // Ring distance from the center cell: 1 next to the landmark, 3 at the dice street.
                float ring = Mathf.Max(Mathf.Abs(i - mid), Mathf.Abs(j - mid));
                float height = Mathf.Lerp(2.6f, 0.7f, (ring - 1f) / 2f) * Range(0.75f, 1.2f);
                // Skyscrapers alternate the two glass facades; shorter blocks rotate office glass, tiled cladding and
                // brick. Picked from the cell rather than the random sequence, so the seeded layout stays the same.
                var skin = height > 1.3f
                    ? (i + j) % 2 == 0 ? Skin.GlassGrid : Skin.GlassOffice
                    : (i * 2 + j) % 3 == 0 ? Skin.GlassOffice : (i * 2 + j) % 3 == 1 ? Skin.Tiled : Skin.Brick;
                roofs[i, j] = Tower(center, pad * Range(0.62f, 0.8f), height, Pick(Palette), height > 1.9f, skin);
            }
            BuildParks(parks, pad);
            GrandPark(pad);
            Museum(pad);
        }

        // ---- property lots ----

        /// <summary>How many lot transitions (crate drop, construction...) are still playing.</summary>
        public int Transitions { get; private set; }

        /// <summary>The middle of a deed's city lot at ground level, or null if the space has no lot.</summary>
        public Vector3? LotCenter(int index) => deedLots.TryGetValue(index, out var lot) ? lot.Center : (Vector3?)null;

        IEnumerator Tracked(IEnumerator transition)
        {
            Transitions++;
            try { yield return transition; }
            finally { Transitions--; }
        }

        /// <summary>Grows or shrinks each property's building to match ownership and development.</summary>
        public void Refresh(GameState state, bool animate)
        {
            foreach (var pair in deedLots)
            {
                var d = state.Deed(pair.Key);
                var lot = pair.Value;
                int level = d.Owner < 0 ? -1 : d.Buildings;
                if (lot.Level == level && lot.Owner == d.Owner && lot.Mortgaged == d.Mortgaged) continue;

                var change = Classify(lot, level, d.Owner, d.Mortgaged);
                var old = lot.Building;
                float oldTop = old != null ? Height(old) : 0f;
                lot.Building = DeedBuilding(pair.Key, lot, level, d.Owner, d.Mortgaged);
                lot.Level = level;
                lot.Owner = d.Owner;
                lot.Mortgaged = d.Mortgaged;

                if (animate) StartCoroutine(Tracked(Transition(change, old, lot, oldTop)));
                else if (old != null) Destroy(old);
            }
        }

        GameObject DeedBuilding(int index, Lot lot, int level, int owner, bool mortgaged)
        {
            var deed = data.Deed(index);
            var holder = new GameObject(deed.Name).transform;
            holder.SetParent(root, false);
            holder.position = lot.Center + Vector3.up * LotTop;
            // Fronts (awning, sign, columns, track) are modeled on local -Z, which this turns toward the tile.
            holder.rotation = Quaternion.LookRotation(lot.Inward, Vector3.up);
            float w = lot.Width;

            float top;
            if (deed.Kind == SpaceType.Railroad) top = Built(holder, () => Station(holder, TileW * 0.75f));
            else if (deed.Kind == SpaceType.Utility)
                top = Built(holder, () => { if (index == 12) PowerPlant(holder, TileW * 0.7f); else WaterTower(holder, TileW * 0.6f); });
            else
            {
                // The property's own themed building: taller with each house, a tall landmark with a hotel.
                top = models.Build(holder, index, w, level, mortgaged);
                if (level == 5 && !mortgaged) Beacon(holder, new Vector3(0f, top + 0.04f, 0f), 0.05f);
            }
            // For sale: a sign swinging on its arm. Mortgaged: a red banner across the front with a padlock.
            if (deed.Kind == SpaceType.Property && level < 0) Sign(holder, w);
            if (mortgaged) MortgageBanner(holder, deed.Kind == SpaceType.Property ? w : TileW * 0.6f, top);
            // The garden grows with the property; the plaque on the plinth's front says whose it is.
            BuildYard(holder, index, lot, deed.Kind == SpaceType.Property ? level : Mathf.Min(level, 0), owner, mortgaged, deed.Kind == SpaceType.Property);
            if (owner >= 0) OwnerPlaque(holder, lot, owner);
            return holder.gameObject;
        }

        Color DistrictColor(DeedData deed)
        {
            if (Gui.TryGroupColor(data, deed, out var c)) return c;
            return deed.Kind == SpaceType.Railroad ? new Color(0.15f, 0.15f, 0.15f) : new Color(0.85f, 0.85f, 0.85f);
        }

        // ---- buildings ----

        /// <summary>Builds a tower and returns the height of its outer roof edge (the setback on tall ones).</summary>
        float Tower(Vector3 center, float width, float height, Color color, bool withBeacon, Skin skin)
        {
            var holder = new GameObject("Tower").transform;
            holder.SetParent(root, false);
            holder.position = center + Vector3.up * (Base + 0.024f);
            // The models are built from the same seeded sizes (Tools~/Blender/towers.json), one per tower in build
            // order, and made taller for the skyline; the swinger anchors on the model's main shaft.
            var model = library.Spawn("Towers", $"Tower_{towerCount++:00}", holder);
            if (model != null)
            {
                float top = CityModels.Top(model, holder);
                if (withBeacon) Beacon(holder, new Vector3(0f, top + 0.03f, 0f), 0.05f);
                skyline.Add((new Vector2(center.x, center.z), width / 2f, holder.position.y + top));
                return holder.position.y + CityModels.Top(model, holder, "Shaft");
            }
            skyline.Add((new Vector2(center.x, center.z), width / 2f, holder.position.y + height + 0.4f));
            TowerParts(holder, width, height, color, withBeacon, skin);
            return holder.position.y + (height > 1.3f ? height * 0.7f : height);
        }

        /// <summary>A building with setbacks: tall ones get a narrower upper tier and a spire.</summary>
        void TowerParts(Transform holder, float width, float height, Color color, bool withBeacon, Skin skin)
        {
            bool tall = height > 1.3f;
            float baseHeight = tall ? height * 0.7f : height;
            Box(holder, Facade(color, width, baseHeight, skin), new Vector3(0f, baseHeight / 2f, 0f), new Vector3(width, baseHeight, width));
            float y = baseHeight, top = width;
            if (tall)
            {
                // The setback around the upper tier is roof, not wall.
                Box(holder, FlatRoof(width, width), new Vector3(0f, baseHeight + 0.004f, 0f), new Vector3(width + 0.004f, 0.008f, width + 0.004f));
                top = width * 0.72f;
                float upper = height - baseHeight;
                Box(holder, Facade(color, top, upper, skin), new Vector3(0f, y + upper / 2f, 0f), new Vector3(top, upper, top));
                y += upper;
            }
            Box(holder, FlatRoof(top * 1.05f, top * 1.05f), new Vector3(0f, y + 0.01f, 0f), new Vector3(top * 1.05f, 0.02f, top * 1.05f));
            Box(holder, kit.Facade(new Color(0.78f, 0.79f, 0.80f), top * 0.3f, 0.05f, skins.Wall(WallStyle.Metal, false)), new Vector3(top * 0.2f, y + 0.045f, -top * 0.15f), new Vector3(top * 0.3f, 0.05f, top * 0.25f));
            if (height > 1.8f)
            {
                kit.Cylinder(holder, metal, new Vector3(0f, y, 0f), 0.025f, 0.36f);
                y += 0.36f;
            }
            if (withBeacon) Beacon(holder, new Vector3(0f, y + 0.03f, 0f), 0.05f);
        }

        /// <summary>The three-tier glass landmark in the center cell; returns the height of its second-tier roof edge.</summary>
        float Landmark(Vector3 center, float lot)
        {
            var holder = new GameObject("Landmark").transform;
            holder.SetParent(root, false);
            holder.position = center + Vector3.up * (Base + 0.024f);
            var model = library.Spawn("Specials", "Landmark", holder);
            if (model != null)
            {
                float top = CityModels.Top(model, holder);
                Beacon(holder, new Vector3(0f, top + 0.03f, 0f), 0.06f);
                skyline.Add((new Vector2(center.x, center.z), lot * 0.45f, holder.position.y + top));
                return holder.position.y + CityModels.Top(model, holder, "Shaft");
            }
            skyline.Add((new Vector2(center.x, center.z), lot * 0.45f, holder.position.y + 3.6f));
            var glass = new Color(0.55f, 0.72f, 0.90f);
            float w = lot * 0.9f, y = 0f;
            foreach (var (fraction, height) in new[] { (1f, 1.3f), (0.78f, 0.9f), (0.55f, 0.6f) })
            {
                float tw = w * fraction;
                Box(holder, Facade(glass, tw, height, Skin.GlassGrid), new Vector3(0f, y + height / 2f, 0f), new Vector3(tw, height, tw));
                y += height;
                Box(holder, FlatRoof(tw * 1.03f, tw * 1.03f), new Vector3(0f, y + 0.01f, 0f), new Vector3(tw * 1.03f, 0.02f, tw * 1.03f));
            }
            kit.Cylinder(holder, metal, new Vector3(0f, y, 0f), 0.035f, 0.7f);
            Beacon(holder, new Vector3(0f, y + 0.73f, 0f), 0.06f);
            return holder.position.y + 1.3f + 0.9f;
        }

        void Station(Transform holder, float w)
        {
            if (library.Spawn("Specials", "Station", holder) != null) return;
            // Brick depot with windows under a slate roof, and a plain brick clock tower.
            Box(holder, kit.Facade(Color.white, w, 0.26f, skins.Wall(WallStyle.Brick)), new Vector3(0f, 0.13f, 0f), new Vector3(w, 0.26f, w * 0.45f));
            Box(holder, Roofing(RoofStyle.Slate, new Color(0.62f, 0.66f, 0.72f), w * 1.06f, w * 0.52f), new Vector3(0f, 0.28f, 0f), new Vector3(w * 1.06f, 0.04f, w * 0.52f));
            Box(holder, Bricks(w * 0.16f, 0.72f), new Vector3(w * 0.3f, 0.36f, 0f), new Vector3(w * 0.16f, 0.72f, w * 0.16f));
            Box(holder, Roofing(RoofStyle.Slate, new Color(0.62f, 0.66f, 0.72f), w * 0.19f, w * 0.19f), new Vector3(w * 0.3f, 0.73f, 0f), new Vector3(w * 0.19f, 0.03f, w * 0.19f));
            var clock = kit.Primitive(PrimitiveType.Cylinder, white, holder);
            clock.transform.localScale = new Vector3(w * 0.11f, 0.004f, w * 0.11f);
            clock.transform.localPosition = new Vector3(w * 0.3f, 0.6f, -w * 0.082f);
            clock.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            // A stretch of track along the front.
            Box(holder, metal, new Vector3(0f, 0.008f, -w * 0.38f), new Vector3(w * 1.2f, 0.008f, 0.012f));
            Box(holder, metal, new Vector3(0f, 0.008f, -w * 0.44f), new Vector3(w * 1.2f, 0.008f, 0.012f));
            // A little train waiting on the track: locomotive with boiler and stack, then a coach.
            float track = -w * 0.41f;
            var black = kit.Lit(new Color(0.12f, 0.12f, 0.13f), 0.4f, 0.5f);
            Box(holder, black, new Vector3(-w * 0.28f, 0.045f, track), new Vector3(w * 0.3f, 0.06f, 0.075f));
            Box(holder, black, new Vector3(-w * 0.17f, 0.09f, track), new Vector3(w * 0.09f, 0.05f, 0.07f));
            kit.Cylinder(holder, black, new Vector3(-w * 0.37f, 0.075f, track), 0.025f, 0.05f);
            Box(holder, kit.Lit(new Color(0.55f, 0.12f, 0.12f), 0.2f, 0.5f), new Vector3(w * 0.12f, 0.05f, track), new Vector3(w * 0.38f, 0.07f, 0.075f));
            Box(holder, roof, new Vector3(w * 0.12f, 0.088f, track), new Vector3(w * 0.4f, 0.01f, 0.08f));
        }

        void PowerPlant(Transform holder, float w)
        {
            if (library.Spawn("Specials", "PowerPlant", holder) != null) return;
            // Corrugated metal turbine hall with a ribbon window and a gravel roof.
            Box(holder, kit.Facade(new Color(0.80f, 0.80f, 0.78f), w, 0.32f, skins.Wall(WallStyle.Metal)), new Vector3(0f, 0.16f, 0f), new Vector3(w, 0.32f, w * 0.55f));
            Box(holder, FlatRoof(w, w * 0.55f), new Vector3(0f, 0.324f, 0f), new Vector3(w + 0.004f, 0.008f, w * 0.55f + 0.004f));
            for (int n = 0; n < 2; n++)
            {
                kit.Cylinder(holder, white, new Vector3((n - 0.5f) * w * 0.5f, 0.3f, w * 0.12f), 0.08f, 0.8f);
                kit.Cylinder(holder, beacon, new Vector3((n - 0.5f) * w * 0.5f, 0.975f, w * 0.12f), 0.082f, 0.05f);
            }
        }

        void WaterTower(Transform holder, float w)
        {
            if (library.Spawn("Specials", "WaterTower", holder) != null) return;
            for (int n = 0; n < 4; n++)
                kit.Cylinder(holder, metal, new Vector3((n % 2 - 0.5f) * w * 0.45f, 0f, (n / 2 - 0.5f) * w * 0.45f), 0.018f, 0.5f);
            kit.Cylinder(holder, water, new Vector3(0f, 0.5f, 0f), w * 0.7f, 0.28f);
            kit.Ball(holder, water, new Vector3(0f, 0.78f, 0f), new Vector3(w * 0.7f, 0.14f, w * 0.7f));
        }

        void FountainPark(Vector3 center, float size)
        {
            var park = new GameObject("Fountain").transform;
            park.SetParent(root, false);
            park.position = center + Vector3.up * (WalkTop + 0.002f);
            var fountainModel = library.Spawn("Specials", "Fountain", park);
            if (fountainModel != null)
            {
                Spray(park, CityModels.Top(fountainModel, park, "Tiers") - 0.03f);
                // The corner trees still draw from the seeded sequence, so the rest of the layout stays the same.
                for (int n = 0; n < 4; n++)
                    Trees(center + new Vector3((n % 2 - 0.5f) * size * 0.75f, 0f, (n / 2 - 0.5f) * size * 0.75f), size * 0.18f, 1);
                return;
            }
            Destroy(park.gameObject);
            var basin = kit.Primitive(PrimitiveType.Cylinder, white, root);
            basin.transform.localScale = new Vector3(size * 0.42f, 0.04f, size * 0.42f);
            basin.transform.position = center + Vector3.up * (Base + 0.07f);
            var pool = kit.Primitive(PrimitiveType.Cylinder, water, root);
            pool.transform.localScale = new Vector3(size * 0.37f, 0.042f, size * 0.37f);
            pool.transform.position = center + Vector3.up * (Base + 0.072f);
            var column = kit.Primitive(PrimitiveType.Cylinder, white, root);
            column.transform.localScale = new Vector3(0.06f, 0.12f, 0.06f);
            column.transform.position = center + Vector3.up * (Base + 0.2f);
            var top = kit.Primitive(PrimitiveType.Sphere, water, root);
            top.transform.localScale = new Vector3(0.16f, 0.08f, 0.16f);
            top.transform.position = center + Vector3.up * (Base + 0.34f);
            for (int n = 0; n < 4; n++)
            {
                var corner = center + new Vector3((n % 2 - 0.5f) * size * 0.75f, 0f, (n / 2 - 0.5f) * size * 0.75f);
                Trees(corner, size * 0.18f, 1);
            }
        }

        void Trees(Vector3 center, float area, int count)
        {
            for (int n = 0; n < count; n++)
            {
                var p = center + new Vector3(Range(-0.35f, 0.35f) * area, WalkTop, Range(-0.35f, 0.35f) * area);
                // Tree models are 0.2 units tall; which one and its turn come from the position, not the seeded sequence.
                Tree(p, Range(0.14f, 0.22f), 1f);
            }
        }

        void Beacon(Transform holder, Vector3 localPosition, float size)
        {
            var light = kit.Ball(holder, beacon, localPosition, Vector3.one * size);
            beacons.Add((light.GetComponent<Renderer>(), (float)rng.NextDouble()));
        }

        // ---- life ----

        /// <summary>The traffic, in order along both loops: sedans, a taxi, vans, a sports car, a pickup, a bus and a police car.</summary>
        static readonly string[] CarModels = { "Car0", "Car1", "Car2", "Car3", "Car4", "Car5", "Car1", "Police", "Car0", "Car3" };

        /// <summary>Paint for the downtown cars: red, yellow, blue, white and green.</summary>
        static readonly Color[] CarColors = { new Color(0.9f, 0.15f, 0.15f), new Color(0.95f, 0.8f, 0.1f), new Color(0.2f, 0.45f, 0.9f), Color.white, new Color(0.15f, 0.6f, 0.3f) };

        void BuildCars()
        {
            // Two loops on the downtown streets: around the inner 5 x 5 cells and around the middle 3 x 3.
            float outerLoop = Half - TileW * 2f, innerLoop = Half - TileW * 3f;
            foreach (var (lane, count, clockwise) in new[] { (outerLoop + 0.06f, 6, true), (innerLoop - 0.06f, 4, false) })
            {
                var path = new[] { new Vector3(-lane, 0f, -lane), new Vector3(lane, 0f, -lane), new Vector3(lane, 0f, lane), new Vector3(-lane, 0f, lane) };
                if (!clockwise) Array.Reverse(path);
                var cumulative = new float[path.Length + 1];
                for (int n = 0; n < path.Length; n++) cumulative[n + 1] = cumulative[n] + Vector3.Distance(path[n], path[(n + 1) % path.Length]);
                for (int c = 0; c < count; c++)
                {
                    var car = new GameObject("Car").transform;
                    car.SetParent(root, false);
                    var color = CarColors[rng.Next(CarColors.Length)];
                    if (library.Spawn("Vehicles", CarModels[cars.Count % CarModels.Length], car, accent: color) == null)
                    {
                        var paint = kit.Lit(color, 0.3f, 0.7f);
                        Box(car, paint, new Vector3(0f, 0.02f, 0f), new Vector3(0.08f, 0.035f, 0.16f));
                        Box(car, paint, new Vector3(0f, 0.05f, -0.01f), new Vector3(0.07f, 0.03f, 0.08f));
                    }
                    cars.Add(new Car { Body = car, Path = path, Cumulative = cumulative, Speed = Range(0.35f, 0.55f), Distance = cumulative[path.Length] * (c + Range(0f, 0.5f)) / count });
                }
            }
        }

        void Update()
        {
            float dt = Time.deltaTime, time = Time.time;
            UpdateRoam();
            for (int n = 0; n < cars.Count; n++)
            {
                var car = cars[n];
                if (car.Driven) continue;
                float total = car.Cumulative[car.Path.Length];
                car.Distance = (car.Distance + car.Speed * dt) % total;
                int seg = car.Segment = PathSegment(car.Cumulative, car.Path.Length - 1, car.Distance, car.Segment);
                var from = car.Path[seg];
                var to = car.Path[(seg + 1) % car.Path.Length];
                float t = Mathf.InverseLerp(car.Cumulative[seg], car.Cumulative[seg + 1], car.Distance);
                car.Body.position = Vector3.Lerp(from, to, t) + Vector3.up * (Base + 0.004f);
                car.Body.rotation = Quaternion.LookRotation(to - from);
            }
            // Beacons on rebuilt or crumbled buildings are gone; drop them as they turn up.
            for (int n = beacons.Count - 1; n >= 0; n--)
            {
                var (renderer, phase) = beacons[n];
                if (renderer == null) beacons.RemoveAt(n);
                else renderer.enabled = Mathf.Repeat(time * 0.8f + phase, 1f) < 0.5f;
            }
            library.AnimateWater(time);
            SwayTrees();
            AnimateWorld();
            DrawPeople();
            AnimateJail();
            FlyAirliner();
            FlyHelicopter();
            Swing();
            AnimateEffects();
        }

        /// <summary>
        /// The segment of a path (cumulative lengths <paramref name="cumulative"/>, segments 0 to <paramref name="last"/>)
        /// that <paramref name="distance"/> falls on: the first one whose end is not before it. The search resumes from
        /// last frame's segment <paramref name="from"/> (things only move forward) and starts over from 0 once the
        /// distance has wrapped round, so it finds the same segment as a search from the start, without the walk.
        /// </summary>
        static int PathSegment(float[] cumulative, int last, float distance, int from)
        {
            int seg = from > 0 && from <= last && cumulative[from] < distance ? from : 0;
            while (seg < last && cumulative[seg + 1] < distance) seg++;
            return seg;
        }

        // ---- animation ----

        IEnumerator Rise(Transform t, float delay, bool overshoot)
        {
            t.localScale = new Vector3(1f, 0.001f, 1f);
            for (float d = 0f; d < delay; d += Step) yield return null;
            for (float k = 0f; k < 1f; k += Step / 0.6f)
            {
                if (t == null) yield break;
                // Ease out with a little overshoot, like the building popping up.
                float s = overshoot ? Ease.OutBack(k) : Mathf.SmoothStep(0f, 1f, k);
                t.localScale = new Vector3(1f, Mathf.Max(0.001f, s), 1f);
                yield return null;
            }
            if (t != null) t.localScale = Vector3.one;
        }

        /// <summary>Every piece tumbles outward and shrinks away over about a second.</summary>
        IEnumerator Crumble(GameObject g)
        {
            var pieces = new List<(Transform t, Vector3 velocity, Vector3 spin, Vector3 scale)>();
            foreach (var r in g.GetComponentsInChildren<Renderer>())
            {
                var t = r.transform;
                var outward = t.position - g.transform.position;
                outward.y = 0f;
                var velocity = outward.normalized * Range(0.3f, 0.8f) + Vector3.up * Range(0.2f, 0.8f);
                pieces.Add((t, velocity, UnityEngine.Random.onUnitSphere * Range(90f, 360f), t.localScale));
            }
            for (float k = 0f; k < 1f && g != null; k += Step)
            {
                foreach (var (t, velocity, spin, scale) in pieces)
                {
                    if (t == null) continue;
                    var v = velocity + Vector3.down * (3f * k);
                    t.position += v * Step;
                    t.Rotate(spin * Step, Space.World);
                    t.localScale = scale * (1f - k * k);
                }
                yield return null;
            }
            if (g != null) Destroy(g);
        }

        IEnumerator Sink(GameObject g)
        {
            for (float k = 0f; k < 1f && g != null; k += Step / 0.3f)
            {
                g.transform.localScale = new Vector3(1f, Mathf.Max(0.001f, 1f - k), 1f);
                yield return null;
            }
            if (g != null) Destroy(g);
        }

        // ---- helpers ----

        GameObject Box(Transform parent, Material material, Vector3 localPosition, Vector3 size) => kit.Box(parent, material, localPosition, size);

        /// <summary>Size of a flat strip lying along the given board direction.</summary>
        static Vector3 Flat(Vector3 along, float length, float depth, float height) =>
            Mathf.Abs(along.x) > 0.5f ? new Vector3(length, height, depth) : new Vector3(depth, height, length);

        Material Facade(Color color, float width, float height, Skin skin = Skin.Windows)
        {
            if (skin == Skin.GlassGrid && skins.GlassGrid != null)
            {
                // Facade005: 32 x 24 glass panels per copy, one copy about 1.3 units across.
                var panels = new Vector2(Quarter(width / 1.3f), Quarter(height / 1.3f));
                return kit.Lit(Color.Lerp(color, Color.white, 0.5f), 0.2f, 0.7f, skins.GlassGrid, panels);
            }
            if (skin == Skin.GlassOffice && skins.GlassOffice != null)
            {
                // glass_office is 14 x 8 window bays; a bay stays about 0.09 x 0.11 units like the window grid's.
                var bays = new Vector2(Mathf.Max(1f, Mathf.Round(width / 0.09f)) / 14f, Mathf.Max(1f, Mathf.Round(height / 0.11f)) / 8f);
                return kit.Lit(color, 0.1f, 0.55f, skins.GlassOffice, bays);
            }
            if (skin == Skin.Tiled && skins.TiledBands != null)
            {
                // tiled_facade has 7 floors (dark window bands) per copy; it is already brown, so the tint is kept light.
                var floors = new Vector2(Quarter(width / 0.77f), Mathf.Max(1f, Mathf.Round(height / 0.11f)) / 7f);
                return kit.Lit(Color.Lerp(color, Color.white, 0.55f), 0f, 0.25f, skins.TiledBands, floors);
            }
            // Brick with windows keeps the brick's own color, only warmed or cooled a little by the palette.
            if (skin == Skin.Brick) return kit.Facade(Color.Lerp(color, Color.white, 0.7f), width, height, skins.Wall(WallStyle.Brick));
            return kit.Facade(color, width, height, facade);
        }

        static float Quarter(float v) => Mathf.Max(0.25f, Mathf.Round(v * 4f) / 4f);

        /// <summary>A roof covering over a face <paramref name="width"/> by <paramref name="depth"/>.</summary>
        Material Roofing(RoofStyle style, Color tint, float width, float depth) =>
            kit.Lit(tint, 0f, 0.2f, skins.Roof(style), new Vector2(Quarter(width / BuildingSkins.RoofTile), Quarter(depth / BuildingSkins.RoofTile)));

        /// <summary>Tar and gravel for a flat roof.</summary>
        Material FlatRoof(float width, float depth) => Roofing(RoofStyle.Gravel, new Color(0.55f, 0.55f, 0.57f), width, depth);

        void OnDestroy()
        {
            skins?.Dispose();
            library?.Dispose();
            if (road != null) Destroy(road);
            foreach (var m in extraMaterials) Destroy(m);
            foreach (var m in extraMeshes) Destroy(m);
            foreach (var t in extraTextures) Destroy(t);
        }

        /// <summary>Materials and meshes this city made outside the kit's cache, destroyed with it.</summary>
        readonly List<Material> extraMaterials = new List<Material>();
        readonly List<Mesh> extraMeshes = new List<Mesh>();

        /// <summary>A plain brick wall (the Bricks086 photo, about 0.7 x 0.35 units per copy) for a face <paramref name="width"/> by <paramref name="height"/>.</summary>
        Material Bricks(float width, float height) =>
            skins.BrickPhoto != null
                ? kit.Lit(Color.white, 0f, 0.2f, skins.BrickPhoto, new Vector2(Quarter(width / 0.7f), Quarter(height / 0.35f)))
                : kit.Facade(Color.white, width, height, skins.Wall(WallStyle.Brick, false));

        /// <summary>
        /// The window texture for every facade: Resources/Art/Buildings/facade if present (one window bay per tile,
        /// repeating), otherwise a generated window grid.
        /// </summary>
        static Texture2D MakeFacade()
        {
            var custom = Resources.Load<Texture2D>("Art/Buildings/facade");
            if (custom != null)
            {
                custom.wrapMode = TextureWrapMode.Repeat;
                return custom;
            }
            const int N = 16;
            var t = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 8, name = "Facade" };
            var px = new Color[N * N];
            for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                bool window = x >= 3 && x <= 12 && y >= 4 && y <= 13;
                px[y * N + x] = window ? Color.Lerp(new Color(0.16f, 0.22f, 0.30f), new Color(0.55f, 0.66f, 0.78f), (y - 4) / 9f) : Color.white;
            }
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }

        float Range(float min, float max) => min + (float)rng.NextDouble() * (max - min);
        Color Pick(Color[] colors) => colors[rng.Next(colors.Length)];
    }
}
