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
        /// <summary>The Blender models (Art/CityModels).</summary>
        CityModels library;
        /// <summary>The Blender model library, shared with the colosseum (<see cref="Arena"/>).</summary>
        public CityModels Library => library;
        /// <summary>Towers built so far; the n-th tower uses the model Towers/Tower_n, sized for it.</summary>
        int towerCount;
        /// <summary>Roof height of each downtown cell's building (0 for parks and trees), for the swinger's anchors.</summary>
        readonly float[,] roofs = new float[Cells, Cells];
        Material beacon, water, white;
        /// <summary>Photo textures from Resources/Art/City (null when missing; the plain colors stand in).</summary>
        Texture2D cobbleTex;
        /// <summary>Wall and roof textures for every building (generated ones are destroyed with the city).</summary>
        BuildingSkins skins;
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
            models = new PropertyModels(library);
            cobbleTex = BuildingSkins.City("cobblestone");

            beacon = kit.Lit(new Color(1f, 0.15f, 0.1f), 0f, 0.8f);
            water = library.Water;
            white = kit.Lit(new Color(0.97f, 0.97f, 0.95f), 0f, 0.4f);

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
            else
            {
                // The height and color draws are unused now but keep the seeded sequence (and towers.json) in step.
                Range(0.25f, 0.5f);
                Pick(Palette);
                Tower(center, width * 0.9f, false);
            }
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
                float width = pad * Range(0.62f, 0.8f);
                Pick(Palette); // unused, keeps the seeded sequence in step
                roofs[i, j] = Tower(center, width, height > 1.9f);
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
            if (deed.Kind == SpaceType.Railroad) top = Built(holder, () => Station(holder));
            else if (deed.Kind == SpaceType.Utility)
                top = Built(holder, () => { if (index == 12) PowerPlant(holder); else WaterTower(holder); });
            else
            {
                // The property's own themed building: taller with each house, a tall landmark with a hotel.
                top = models.Build(holder, index, level, mortgaged);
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

        /// <summary>Builds a tower and returns the height of its main shaft's roof.</summary>
        float Tower(Vector3 center, float width, bool withBeacon)
        {
            var holder = new GameObject("Tower").transform;
            holder.SetParent(root, false);
            holder.position = center + Vector3.up * (Base + 0.024f);
            // The models are built from the same seeded sizes (Tools~/Blender/towers.json), one per tower in build
            // order, and made taller for the skyline; the swinger anchors on the model's main shaft.
            var model = library.Spawn("Towers", $"Tower_{towerCount++:00}", holder);
            float top = CityModels.Top(model, holder);
            if (withBeacon) Beacon(holder, new Vector3(0f, top + 0.03f, 0f), 0.05f);
            skyline.Add((new Vector2(center.x, center.z), width / 2f, holder.position.y + top));
            return holder.position.y + CityModels.Top(model, holder, "Shaft");
        }

        /// <summary>The three-tier glass landmark in the center cell; returns the height of its second-tier roof edge.</summary>
        float Landmark(Vector3 center, float lot)
        {
            var holder = new GameObject("Landmark").transform;
            holder.SetParent(root, false);
            holder.position = center + Vector3.up * (Base + 0.024f);
            var model = library.Spawn("Specials", "Landmark", holder);
            float top = CityModels.Top(model, holder);
            Beacon(holder, new Vector3(0f, top + 0.03f, 0f), 0.06f);
            skyline.Add((new Vector2(center.x, center.z), lot * 0.45f, holder.position.y + top));
            return holder.position.y + CityModels.Top(model, holder, "Shaft");
        }

        void Station(Transform holder) => library.Spawn("Specials", "Station", holder);

        void PowerPlant(Transform holder) => library.Spawn("Specials", "PowerPlant", holder);

        void WaterTower(Transform holder) => library.Spawn("Specials", "WaterTower", holder);

        void FountainPark(Vector3 center, float size)
        {
            var park = new GameObject("Fountain").transform;
            park.SetParent(root, false);
            park.position = center + Vector3.up * (WalkTop + 0.002f);
            var fountainModel = library.Spawn("Specials", "Fountain", park);
            Spray(park, CityModels.Top(fountainModel, park, "Tiers") - 0.03f);
            // The corner trees still draw from the seeded sequence, so the rest of the layout stays the same.
            for (int n = 0; n < 4; n++)
                Trees(center + new Vector3((n % 2 - 0.5f) * size * 0.75f, 0f, (n / 2 - 0.5f) * size * 0.75f), size * 0.18f, 1);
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
                    library.Spawn("Vehicles", CarModels[cars.Count % CarModels.Length], car, accent: color);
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
