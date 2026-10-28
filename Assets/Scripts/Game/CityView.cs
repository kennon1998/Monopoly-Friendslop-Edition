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
    public sealed class CityView : MonoBehaviour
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
        }

        ModelKit kit;
        GameData data;
        Transform root;
        System.Random rng;
        Texture2D facade;
        PropertyModels models;
        /// <summary>The Blender models (Art/CityModels); every builder below falls back to primitives without them.</summary>
        CityModels library;
        /// <summary>Towers built so far; the n-th tower uses the model Towers/Tower_n, sized for it.</summary>
        int towerCount;
        Transform plane;
        Renderer[] planeLights;
        float planeAngle;
        Transform swinger, web;
        /// <summary>Roof height of each downtown cell's building (0 for parks and trees), for the swinger's anchors.</summary>
        readonly float[,] roofs = new float[Cells, Cells];
        /// <summary>The swing in progress: from the street beside cell <see cref="swingCell"/> toward the next one.</summary>
        int swingCell = SwingFirst, swingDir = 1;
        float swingT;
        Material asphalt, trunk, leaves, roof, beacon, metal, water, white, wood;
        /// <summary>Photo textures from Resources/Art/City (null when missing; the plain colors stand in).</summary>
        Texture2D asphaltTex, sidewalkTex, cobbleTex, grassTex;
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
            asphaltTex = BuildingSkins.City("asphalt");
            sidewalkTex = BuildingSkins.City("sidewalk");
            cobbleTex = BuildingSkins.City("cobblestone");
            grassTex = BuildingSkins.City("grass");
            // The asphalt photo is nearly black, so its tint goes above 1 to lift it to road gray.
            asphalt = Surface(asphaltTex, new Color(2.1f, 2.1f, 2.2f), new Color(0.22f, 0.23f, 0.25f), Half * 2f, Half * 2f, 1.1f, 0.2f);
            trunk = kit.Lit(new Color(0.40f, 0.27f, 0.16f), 0f, 0.1f);
            leaves = kit.Lit(new Color(0.24f, 0.56f, 0.25f), 0f, 0.2f);
            roof = kit.Lit(new Color(0.30f, 0.31f, 0.33f), 0f, 0.3f);
            beacon = kit.Lit(new Color(1f, 0.15f, 0.1f), 0f, 0.8f);
            metal = kit.Lit(new Color(0.65f, 0.67f, 0.70f), 0.7f, 0.5f);
            water = kit.Lit(new Color(0.35f, 0.62f, 0.85f), 0.2f, 0.7f);
            white = kit.Lit(new Color(0.97f, 0.97f, 0.95f), 0f, 0.4f);
            wood = kit.Lit(new Color(0.55f, 0.40f, 0.26f), 0f, 0.2f);

            // Street level, flush with the tiles' inner edge; lots and sidewalks sit on top of it.
            Box(root, asphalt, new Vector3(0f, Base / 2f, 0f), new Vector3(Half * 2f, Base, Half * 2f));
            for (int side = 0; side < 4; side++)
                for (int k = 1; k <= 9; k++) BuildFrontage(side * 10 + k, k);
            BuildDowntown();
            BuildCars();
            BuildPlane();
            BuildSwinger();
        }

        /// <summary>The swinger works the street between downtown rows 4 and 5, past the landmark, from column 2 to 6 and back.</summary>
        const int SwingRowA = 4, SwingRowB = 5, SwingFirst = 2, SwingLast = 6;
        const float SwingSeconds = 0.95f;
        /// <summary>Height of the hand where one swing hands over to the next (between buildings).</summary>
        const float SwingHandoff = 0.85f;

        /// <summary>
        /// A tiny red and blue stick figure (about 0.16 units tall) swinging down a street between the towers, a new web
        /// on the taller roof beside each block. The figure's origin is the hand holding the web; the body hangs down local -Y.
        /// </summary>
        void BuildSwinger()
        {
            var red = kit.Lit(new Color(0.85f, 0.10f, 0.10f), 0f, 0.4f);
            var blue = kit.Lit(new Color(0.12f, 0.25f, 0.70f), 0f, 0.4f);
            swinger = new GameObject("Web Swinger").transform;
            swinger.SetParent(root, false);
            void Limb(Material m, Vector3 center, float length, float thickness, Vector3 euler)
            {
                var limb = kit.Primitive(PrimitiveType.Cylinder, m, swinger);
                limb.transform.localPosition = center;
                limb.transform.localRotation = Quaternion.Euler(euler);
                limb.transform.localScale = new Vector3(thickness, length / 2f, thickness);
            }
            Limb(red, new Vector3(0f, -0.02f, 0f), 0.04f, 0.008f, Vector3.zero);
            kit.Ball(swinger, red, new Vector3(0f, -0.052f, 0.01f), Vector3.one * 0.03f);
            Limb(red, new Vector3(0f, -0.09f, 0f), 0.05f, 0.022f, Vector3.zero);
            Limb(red, new Vector3(0.022f, -0.08f, 0.005f), 0.04f, 0.008f, new Vector3(0f, 0f, 55f));
            Limb(blue, new Vector3(-0.009f, -0.135f, -0.012f), 0.05f, 0.009f, new Vector3(-25f, 0f, 0f));
            Limb(blue, new Vector3(0.009f, -0.13f, 0.006f), 0.05f, 0.009f, new Vector3(15f, 0f, 0f));

            web = kit.Primitive(PrimitiveType.Cylinder, kit.Lit(new Color(0.95f, 0.95f, 0.95f), 0f, 0.6f), root).transform;
            web.name = "Web";
        }

        /// <summary>
        /// One swing passes one block: it starts and ends over the cross streets on either side of the block at the
        /// handoff height, hanging from the roof edge of the taller building beside the street, and dips lowest
        /// alongside it like a pendulum. At the end of the route he turns and swings back.
        /// </summary>
        void Swing()
        {
            swingT += Time.deltaTime / SwingSeconds;
            if (swingT >= 1f)
            {
                swingT -= 1f;
                if (swingCell + swingDir < SwingFirst || swingCell + swingDir > SwingLast) swingDir = -swingDir;
                else swingCell += swingDir;
            }

            float streetZ = Cell(0, SwingRowA).z + TileW / 2f;
            bool rowBTaller = roofs[swingCell, SwingRowB] > roofs[swingCell, SwingRowA];
            int row = rowBTaller ? SwingRowB : SwingRowA;
            // The web sticks to the roof's edge on the street side.
            var anchor = Cell(swingCell, row);
            anchor.z += (rowBTaller ? -1f : 1f) * TileW * Pad * 0.3f;
            anchor.y = Mathf.Max(roofs[swingCell, row], SwingHandoff + 0.5f);

            // Across the block like a pendulum: slow at the ends, fastest at the bottom of the arc.
            float half = TileW / 2f;
            float dx = -Mathf.Cos(swingT * Mathf.PI) * half * swingDir;
            float dz = streetZ - anchor.z;
            float drop = anchor.y - SwingHandoff;
            float radius2 = half * half + dz * dz + drop * drop;
            float below = Mathf.Sqrt(Mathf.Max(0.01f, radius2 - dx * dx - dz * dz));
            var hand = new Vector3(anchor.x + dx, anchor.y - below, streetZ);

            var up = (anchor - hand).normalized;
            var travel = new Vector3(swingDir, 0f, 0f);
            swinger.SetPositionAndRotation(hand, Quaternion.LookRotation(Vector3.ProjectOnPlane(travel, up), up));
            web.position = (anchor + hand) / 2f;
            web.rotation = Quaternion.FromToRotation(Vector3.up, up);
            web.localScale = new Vector3(0.006f, Vector3.Distance(anchor, hand) / 2f, 0.006f);
        }

        /// <summary>
        /// A small airliner circling over the city at about twice the height of the tallest tower, about a quarter
        /// as long as those towers are tall, with blinking red and green wingtip lights.
        /// </summary>
        void BuildPlane()
        {
            plane = new GameObject("Plane").transform;
            plane.SetParent(root, false);
            var body = kit.Lit(new Color(0.95f, 0.95f, 0.97f), 0.3f, 0.6f);
            var stripe = kit.Lit(new Color(0.15f, 0.35f, 0.75f), 0.2f, 0.5f);
            var fuselage = kit.Primitive(PrimitiveType.Cylinder, body, plane);
            fuselage.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            fuselage.transform.localScale = new Vector3(0.065f, 0.25f, 0.065f);
            kit.Ball(plane, body, new Vector3(0f, 0f, 0.25f), new Vector3(0.065f, 0.065f, 0.09f));
            Box(plane, stripe, new Vector3(0f, 0.012f, 0.02f), new Vector3(0.067f, 0.012f, 0.42f));
            Box(plane, body, new Vector3(0f, 0f, 0.02f), new Vector3(0.52f, 0.012f, 0.09f));
            Box(plane, body, new Vector3(0f, 0.01f, -0.22f), new Vector3(0.18f, 0.01f, 0.05f));
            Box(plane, stripe, new Vector3(0f, 0.055f, -0.22f), new Vector3(0.012f, 0.09f, 0.06f));
            foreach (float x in new[] { -0.12f, 0.12f })
            {
                var engine = kit.Primitive(PrimitiveType.Cylinder, stripe, plane);
                engine.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                engine.transform.localPosition = new Vector3(x, -0.025f, 0.04f);
                engine.transform.localScale = new Vector3(0.03f, 0.035f, 0.03f);
            }
            planeLights = new[]
            {
                kit.Primitive(PrimitiveType.Sphere, kit.Lit(new Color(1f, 0.15f, 0.1f), 0f, 0.8f), plane).GetComponent<Renderer>(),
                kit.Primitive(PrimitiveType.Sphere, kit.Lit(new Color(0.15f, 1f, 0.3f), 0f, 0.8f), plane).GetComponent<Renderer>(),
            };
            planeLights[0].transform.localPosition = new Vector3(-0.26f, 0f, 0.02f);
            planeLights[1].transform.localPosition = new Vector3(0.26f, 0f, 0.02f);
            foreach (var l in planeLights) l.transform.localScale = Vector3.one * 0.02f;
        }

        void FlyPlane()
        {
            const float radius = 6f, altitude = 4.6f, speed = 0.09f;
            planeAngle += speed * Time.deltaTime;
            var position = new Vector3(Mathf.Cos(planeAngle) * radius, altitude, Mathf.Sin(planeAngle) * radius);
            var forward = new Vector3(-Mathf.Sin(planeAngle), 0f, Mathf.Cos(planeAngle));
            // Banked into the turn.
            plane.SetPositionAndRotation(position, Quaternion.LookRotation(forward) * Quaternion.Euler(0f, 0f, 14f));
            bool on = Mathf.Repeat(Time.time, 1.2f) < 0.15f;
            foreach (var l in planeLights) l.enabled = on;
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
            float padDepth = (RingPadTo - RingPadFrom) * TileW, padMid = (RingPadFrom + RingPadTo) / 2f * TileW;
            bool corner = k == 1 || k == 9;

            if (!corner) Paving(sidewalkTex, edge + inward * padMid + Vector3.up * (Base + 0.008f), Flat(along, Pad * TileW, padDepth, 0.016f));
            else if (k == 1)
            {
                // The corner cells are cobbled plazas.
                var cornerPoint = edge - along * (TileW * 0.5f);
                Paving(cobbleTex, cornerPoint + (along + inward) * padMid + Vector3.up * (Base + 0.008f), new Vector3(padDepth, 0.016f, padDepth));
            }

            float width = corner ? TileW * 0.34f : TileW * 0.52f;
            float alongShift = k == 1 ? 0.1f : k == 9 ? -0.1f : 0f;
            var center = edge + along * (alongShift * TileW) + inward * (corner ? 0.25f * TileW : padMid);

            if (data.IsOwnable(index))
            {
                // Curb strip in the property's color on the lot's edge facing the tile, like the tile's color bar.
                var curb = edge + along * (alongShift * TileW) + inward * (RingPadFrom * TileW + 0.03f);
                Box(root, kit.Lit(DistrictColor(data.Deed(index)), 0f, 0.4f), curb + Vector3.up * (Base + 0.022f), Flat(along, corner ? width * 1.1f : Pad * TileW, 0.05f, 0.012f));
                deedLots[index] = new Lot { Center = center, Along = along, Inward = inward, Width = width };
            }
            else Tower(center, width * 0.9f, Range(0.25f, 0.5f), Pick(Palette), false, Skin.Tiled);
        }

        /// <summary>The inner 7 x 7 cells: towers taller toward the middle, the landmark in the center cell, parks.</summary>
        void BuildDowntown()
        {
            float pad = TileW * Pad, mid = (Cells - 1) / 2f;
            for (int i = 1; i < Cells - 1; i++)
            for (int j = 1; j < Cells - 1; j++)
            {
                var center = Cell(i, j);
                bool landmark = i == 4 && j == 4;
                Paving(landmark ? cobbleTex : sidewalkTex, center + Vector3.up * (Base + 0.008f), new Vector3(pad, 0.016f, pad));
                if (landmark) { roofs[i, j] = Landmark(center, pad); continue; }
                if ((i == 2 && j == 6) || (i == 6 && j == 2)) { FountainPark(center, pad); continue; }
                if (rng.NextDouble() < 0.12) { Trees(center, pad, 3); continue; }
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
        }

        // ---- property lots ----

        /// <summary>Grows or shrinks each property's building to match ownership and development.</summary>
        public void Refresh(GameState state, bool animate)
        {
            foreach (var pair in deedLots)
            {
                var d = state.Deed(pair.Key);
                var lot = pair.Value;
                int level = d.Owner < 0 ? -1 : d.Buildings;
                if (lot.Level == level && lot.Owner == d.Owner && lot.Mortgaged == d.Mortgaged) continue;

                bool grew = level > lot.Level;
                // Owned and now back with the Bank: the owner went bankrupt, so the building falls apart.
                bool crumble = lot.Owner >= 0 && d.Owner < 0;
                var old = lot.Building;
                lot.Building = DeedBuilding(pair.Key, lot, level, d.Owner, d.Mortgaged);
                lot.Level = level;
                lot.Owner = d.Owner;
                lot.Mortgaged = d.Mortgaged;

                if (animate)
                {
                    if (old != null) StartCoroutine(crumble ? Crumble(old) : Sink(old));
                    StartCoroutine(Rise(lot.Building.transform, old == null ? 0f : crumble ? 1.0f : 0.25f, grew));
                }
                else if (old != null) Destroy(old);
            }
        }

        GameObject DeedBuilding(int index, Lot lot, int level, int owner, bool mortgaged)
        {
            var deed = data.Deed(index);
            var holder = new GameObject(deed.Name).transform;
            holder.SetParent(root, false);
            holder.position = lot.Center + Vector3.up * (Base + 0.012f);
            // Fronts (awning, sign, columns, track) are modeled on local -Z, which this turns toward the tile.
            holder.rotation = Quaternion.LookRotation(lot.Inward, Vector3.up);
            float w = lot.Width;

            if (owner >= 0) Box(holder, kit.Lit(BoardView.PlayerColors[owner], 0f, 0.4f), new Vector3(0f, 0.01f, 0f), new Vector3(w * 1.1f, 0.02f, w * 1.1f));

            if (deed.Kind == SpaceType.Railroad) Station(holder, TileW * 0.75f);
            else if (deed.Kind == SpaceType.Utility)
            {
                if (index == 12) PowerPlant(holder, TileW * 0.7f);
                else WaterTower(holder, TileW * 0.6f);
            }
            else
            {
                // The property's own themed building: taller with each house, a tall landmark with a hotel.
                float top = models.Build(holder, index, w, level, mortgaged);
                if (level == 5 && !mortgaged) Beacon(holder, new Vector3(0f, top + 0.04f, 0f), 0.05f);
            }
            if (deed.Kind == SpaceType.Property && (level < 0 || mortgaged)) Sign(holder, w);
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
                if (withBeacon) Beacon(holder, new Vector3(0f, CityModels.Top(model, holder) + 0.03f, 0f), 0.05f);
                return holder.position.y + CityModels.Top(model, holder, "Shaft");
            }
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

        /// <summary>A FOR SALE sign on a post at the front left of the lot, clear of porches and columns.</summary>
        void Sign(Transform holder, float w)
        {
            float x = -w * 0.4f, z = -w * 0.52f;
            Box(holder, wood, new Vector3(x, 0.08f, z), new Vector3(0.012f, 0.16f, 0.012f));
            Box(holder, white, new Vector3(x, 0.17f, z - 0.01f), new Vector3(0.16f, 0.09f, 0.01f));
            Box(holder, beacon, new Vector3(x, 0.17f, z - 0.016f), new Vector3(0.13f, 0.028f, 0.002f));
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
                Beacon(holder, new Vector3(0f, CityModels.Top(model, holder) + 0.03f, 0f), 0.06f);
                return holder.position.y + CityModels.Top(model, holder, "Shaft");
            }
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
            Box(root, Surface(grassTex, Color.white, new Color(0.38f, 0.64f, 0.32f), size, size, 0.5f, 0.1f), center + Vector3.up * (Base + 0.02f), new Vector3(size, 0.02f, size));
            var park = new GameObject("Fountain").transform;
            park.SetParent(root, false);
            park.position = center + Vector3.up * (Base + 0.03f);
            if (library.Spawn("Specials", "Fountain", park) != null)
            {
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
                var p = center + new Vector3(Range(-0.35f, 0.35f) * area, Base + 0.03f, Range(-0.35f, 0.35f) * area);
                float size = Range(0.14f, 0.22f);
                // Tree models are 0.2 units tall; which one and its turn come from the position, not the seeded sequence.
                int kind = Mathf.Abs(Mathf.RoundToInt(p.x * 37f + p.z * 53f)) % 3;
                var tree = new GameObject("Tree").transform;
                tree.SetParent(root, false);
                tree.position = p;
                tree.rotation = Quaternion.Euler(0f, (p.x * 131f + p.z * 71f) % 360f, 0f);
                tree.localScale = Vector3.one * (size / 0.2f);
                if (library.Spawn("Specials", "Tree" + kind, tree) != null) continue;
                Destroy(tree.gameObject);
                var t = kit.Primitive(PrimitiveType.Cylinder, trunk, root);
                t.transform.localScale = new Vector3(0.025f, size * 0.4f, 0.025f);
                t.transform.position = p + Vector3.up * size * 0.4f;
                var crown = kit.Primitive(PrimitiveType.Sphere, leaves, root);
                crown.transform.localScale = Vector3.one * size;
                crown.transform.position = p + Vector3.up * size * 1.1f;
            }
        }

        void Beacon(Transform holder, Vector3 localPosition, float size)
        {
            var light = kit.Ball(holder, beacon, localPosition, Vector3.one * size);
            beacons.Add((light.GetComponent<Renderer>(), (float)rng.NextDouble()));
        }

        // ---- life ----

        void BuildCars()
        {
            var carColors = new[] { new Color(0.9f, 0.15f, 0.15f), new Color(0.95f, 0.8f, 0.1f), new Color(0.2f, 0.45f, 0.9f), Color.white, new Color(0.15f, 0.6f, 0.3f) };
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
                    var color = carColors[rng.Next(carColors.Length)];
                    if (library.Spawn("Specials", "Car" + (cars.Count % 3), car, accent: color) == null)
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
            foreach (var car in cars)
            {
                float total = car.Cumulative[car.Path.Length];
                car.Distance = (car.Distance + car.Speed * Time.deltaTime) % total;
                int seg = 0;
                while (seg < car.Path.Length - 1 && car.Cumulative[seg + 1] < car.Distance) seg++;
                var from = car.Path[seg];
                var to = car.Path[(seg + 1) % car.Path.Length];
                float t = Mathf.InverseLerp(car.Cumulative[seg], car.Cumulative[seg + 1], car.Distance);
                car.Body.position = Vector3.Lerp(from, to, t) + Vector3.up * (Base + 0.014f);
                car.Body.rotation = Quaternion.LookRotation(to - from);
            }
            // Beacons on rebuilt or crumbled buildings are gone; drop them as they turn up.
            for (int n = beacons.Count - 1; n >= 0; n--)
            {
                var (renderer, phase) = beacons[n];
                if (renderer == null) beacons.RemoveAt(n);
                else renderer.enabled = Mathf.Repeat(Time.time * 0.8f + phase, 1f) < 0.5f;
            }
            if (plane != null) FlyPlane();
            if (swinger != null) Swing();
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

        void OnDestroy() => skins?.Dispose();

        /// <summary>
        /// A material from one of the Art/City photos, tiled so one copy covers <paramref name="tileSize"/> units of a
        /// box face <paramref name="width"/> by <paramref name="depth"/> (rounded to quarters so lots of nearly the same
        /// size share a material); <paramref name="plain"/> stands in when the photo is missing.
        /// </summary>
        Material Surface(Texture2D texture, Color tint, Color plain, float width, float depth, float tileSize, float smoothness)
        {
            if (texture == null) return kit.Lit(plain, 0f, smoothness);
            var tiling = new Vector2(Mathf.Max(0.25f, Mathf.Round(width / tileSize * 4f) / 4f), Mathf.Max(0.25f, Mathf.Round(depth / tileSize * 4f) / 4f));
            return kit.Lit(tint, 0f, smoothness, texture, tiling);
        }

        /// <summary>A paved lot (sidewalk pavers or cobbles) of the given box size.</summary>
        void Paving(Texture2D paving, Vector3 center, Vector3 size) =>
            Box(root, Surface(paving, new Color(1.15f, 1.15f, 1.12f), new Color(0.70f, 0.70f, 0.68f), size.x, size.z, 0.6f, 0.15f), center, size);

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
