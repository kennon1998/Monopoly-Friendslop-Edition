using System.Collections.Generic;
using UnityEngine;

namespace Monopoly.Game
{
    /// <summary>
    /// The ground level of the city, built so every surface has exactly one owner (no layer shows through another):
    /// <list type="bullet">
    /// <item>The frontage band: a raised concrete sidewalk running the full length of each side between the board and
    /// the dice street, with a low stone balustrade along the board's edge and lamp posts between the lots.</item>
    /// <item>Property lots: a planted plinth with a stone coping that the building stands on; its garden (built with
    /// the building, <see cref="BuildYard"/>) grows tidier and grander with each house.</item>
    /// <item>Corner plazas in cobbles with a planter and a tree, shop forecourts with planters and benches.</item>
    /// <item>Downtown blocks: curbed sidewalks with street trees in tree pits, lamps, benches and kiosks; the open
    /// cells are pocket parks of four kinds (grove, garden square, playground, pond).</item>
    /// </list>
    /// Top surfaces use world-space texture coordinates, so the concrete, grass and cobbles run on without seams across
    /// neighbouring pieces. Everything static is baked into a few meshes (<see cref="Batcher"/>). The decoration has its
    /// own random sequence, so the seeded building layout (and the Blender tower models built from it) is unchanged.
    /// </summary>
    public sealed partial class CityView
    {
        /// <summary>Top of the raised sidewalks (frontage band and downtown blocks).</summary>
        const float WalkTop = Base + 0.018f;
        /// <summary>Top of a property lot's planted plinth, where its building stands.</summary>
        const float LotTop = WalkTop + 0.03f;
        /// <summary>World-space texture repeats: units per copy of the concrete paving and of the lawn.</summary>
        const float PaveTile = 0.29f, LawnTile = 1.2f;
        /// <summary>Width of the paved border round a park's lawn.</summary>
        const float ParkBorder = 0.05f;

        Batcher ground;
        MeshData paveTop, grassTop, cobbleTop, pathTop, mulchTop;
        System.Random decor;
        Material paveMat, grassMat, cobbleMat, pathMat, mulchMat, curbMat, plinthMat, copingMat;
        Material hedgeMat, shrubMat, shrub2Mat, darkGreenMat, woodMat, lampGlobeMat, hydrantMat, sandMat;
        Material[] flowerMats;
        /// <summary>Trees that sway in the breeze: (tree, phase, strength, its own turn about the vertical).</summary>
        readonly List<(Transform tree, float phase, float strength, Quaternion turn)> swaying = new List<(Transform, float, float, Quaternion)>();
        readonly List<Texture2D> extraTextures = new List<Texture2D>();
        /// <summary>
        /// The Blender street props (StreetProps.fbx, from Tools~/Blender/city_streetprops.py) by group: each part's
        /// mesh, submesh, material and placement in the prop, pulled once from a spawned copy so every placement only
        /// adds to the batcher. A group missing here falls back to the primitive version.
        /// </summary>
        readonly Dictionary<string, (Mesh mesh, int sub, Material mat, Matrix4x4 local)[]> props = new Dictionary<string, (Mesh, int, Material, Matrix4x4)[]>();
        static readonly string[] PropNames = { "Lamp", "Hydrant", "Bench", "Kiosk", "Bin", "Mailbox", "BusStop", "Planter0", "Planter1", "Planter2", "Shrub0", "Shrub1", "Shrub2" };
        /// <summary>The Blender park and ground pieces (Parks.fbx, from Tools~/Blender/city_parks.py), batched the same way.</summary>
        static readonly string[] ParkNames =
        {
            "Curb", "PlinthEdge", "Rim", "Balustrade", "Gazebo", "Playground", "SandPit", "Obelisk", "Stone", "Reeds",
            "LilyPad0", "LilyPad1", "JetBase", "PlazaPlanter", "Bloom0", "Bloom1", "Bloom2", "Bloom3", "Bloom4", "Bloom5",
        };
        /// <summary>How far the Curb strip reaches in from a block's edge.</summary>
        const float CurbW = 0.022f;

        void BeginGround()
        {
            decor = new System.Random(4242);
            ground = new Batcher();
            paveTop = new MeshData();
            grassTop = new MeshData();
            cobbleTop = new MeshData();
            pathTop = new MeshData();
            mulchTop = new MeshData();

            var concrete = ConcreteTexture();
            var turf = GrassTexture();
            extraTextures.Add(concrete);
            extraTextures.Add(turf);
            paveMat = kit.Lit(new Color(0.93f, 0.92f, 0.89f), 0f, 0.12f, concrete);
            grassMat = kit.Lit(Color.white, 0f, 0.08f, turf);
            cobbleMat = cobbleTex != null ? kit.Lit(new Color(1.05f, 1.02f, 0.98f), 0f, 0.15f, cobbleTex) : kit.Lit(new Color(0.72f, 0.68f, 0.62f), 0f, 0.15f);
            pathMat = kit.Lit(new Color(0.86f, 0.80f, 0.68f), 0f, 0.08f);
            mulchMat = kit.Lit(new Color(0.36f, 0.25f, 0.17f), 0f, 0.05f);
            var sand = SandTexture(false);
            extraTextures.Add(sand);
            sandMat = kit.Lit(Color.white, 0f, 0.05f, sand);
            curbMat = kit.Lit(new Color(0.80f, 0.79f, 0.76f), 0f, 0.2f);
            plinthMat = kit.Lit(new Color(0.74f, 0.69f, 0.62f), 0f, 0.15f);
            copingMat = kit.Lit(new Color(0.93f, 0.91f, 0.87f), 0f, 0.25f);
            hedgeMat = kit.Lit(new Color(0.17f, 0.42f, 0.19f), 0f, 0.15f);
            shrubMat = kit.Lit(new Color(0.26f, 0.56f, 0.24f), 0f, 0.15f);
            shrub2Mat = kit.Lit(new Color(0.42f, 0.64f, 0.22f), 0f, 0.15f);
            darkGreenMat = kit.Lit(new Color(0.12f, 0.22f, 0.17f), 0.5f, 0.45f);
            woodMat = kit.Lit(new Color(0.58f, 0.40f, 0.24f), 0f, 0.25f);
            lampGlobeMat = kit.Lit(new Color(1f, 0.97f, 0.86f), 0f, 0.9f);
            hydrantMat = kit.Lit(new Color(0.85f, 0.14f, 0.10f), 0.2f, 0.6f);
            flowerMats = new[]
            {
                kit.Lit(new Color(0.92f, 0.20f, 0.25f), 0f, 0.3f), kit.Lit(new Color(1f, 0.82f, 0.18f), 0f, 0.3f),
                kit.Lit(new Color(0.98f, 0.55f, 0.75f), 0f, 0.3f), kit.Lit(new Color(0.97f, 0.97f, 0.95f), 0f, 0.3f),
                kit.Lit(new Color(0.58f, 0.36f, 0.85f), 0f, 0.3f), kit.Lit(new Color(1f, 0.55f, 0.15f), 0f, 0.3f),
            };
            LoadProps();
        }

        void LoadProps()
        {
            props.Clear();
            LoadProps("StreetProps", PropNames);
            LoadProps("Parks", ParkNames);
        }

        void LoadProps(string file, string[] names)
        {
            foreach (var name in names)
            {
                var model = library.Spawn(file, name, root);
                if (model == null) continue;
                var toProp = model.transform.worldToLocalMatrix;
                var parts = new List<(Mesh, int, Material, Matrix4x4)>();
                foreach (var f in model.GetComponentsInChildren<MeshFilter>())
                {
                    var mats = f.GetComponent<Renderer>().sharedMaterials;
                    for (int s = 0; s < f.sharedMesh.subMeshCount && s < mats.Length; s++)
                        parts.Add((f.sharedMesh, s, mats[s], toProp * f.transform.localToWorldMatrix));
                }
                props[name] = parts.ToArray();
                Destroy(model);
            }
        }

        /// <summary>Adds Blender prop <paramref name="name"/> at <paramref name="p"/>, turned and scaled; false when it isn't loaded.</summary>
        bool Prop(string name, Vector3 p, float yaw = 0f, float scale = 1f, bool castShadows = false) =>
            Prop(name, Matrix4x4.TRS(p, Quaternion.Euler(0f, yaw, 0f), Vector3.one * scale), castShadows);

        /// <summary>Adds Blender prop <paramref name="name"/> placed by <paramref name="m"/>; false when it isn't loaded.</summary>
        bool Prop(string name, Matrix4x4 m, bool castShadows = false)
        {
            if (!props.TryGetValue(name, out var parts)) return false;
            foreach (var (mesh, sub, mat, local) in parts) ground.Add(mesh, mat, m * local, castShadows, sub);
            return true;
        }

        /// <summary>
        /// Lays edge strip <paramref name="name"/> (one unit long on X, outer face toward -Z, <paramref name="width"/>
        /// deep) round the rectangle x0..x1, z0..z1 at height <paramref name="y"/>, stretched to each edge; the south
        /// and north strips run <paramref name="overrun"/> past the corners, the west and east ones fit between them.
        /// <paramref name="edges"/>: 1 south, 2 north, 4 west, 8 east. False when the strip isn't loaded.
        /// </summary>
        bool EdgeStrips(string name, float x0, float x1, float z0, float z1, float y, float width, float overrun, int edges = 15, bool castShadows = false)
        {
            if (!props.ContainsKey(name)) return false;
            bool south = (edges & 1) != 0, north = (edges & 2) != 0;
            float cx = (x0 + x1) / 2f, lx = x1 - x0 + 2f * overrun;
            if (south) Prop(name, Matrix4x4.TRS(new Vector3(cx, y, z0), Quaternion.identity, new Vector3(lx, 1f, 1f)), castShadows);
            if (north) Prop(name, Matrix4x4.TRS(new Vector3(cx, y, z1), Quaternion.Euler(0f, 180f, 0f), new Vector3(lx, 1f, 1f)), castShadows);
            float za = south ? z0 + width : z0 - overrun, zb = north ? z1 - width : z1 + overrun;
            var side = new Vector3(zb - za, 1f, 1f);
            if ((edges & 4) != 0) Prop(name, Matrix4x4.TRS(new Vector3(x0, y, (za + zb) / 2f), Quaternion.Euler(0f, 90f, 0f), side), castShadows);
            if ((edges & 8) != 0) Prop(name, Matrix4x4.TRS(new Vector3(x1, y, (za + zb) / 2f), Quaternion.Euler(0f, -90f, 0f), side), castShadows);
            return true;
        }

        /// <summary>The chamfered curb round a raised block, its top just proud of the paving.</summary>
        void Curbs(float x0, float x1, float z0, float z1, int edges = 15) => EdgeStrips("Curb", x0, x1, z0, z1, Base, CurbW, 0.0008f, edges);

        /// <summary>The frontage band along each side, the board-edge balustrade and the lamps between lots.</summary>
        void BuildFrontageBand()
        {
            float depth = RingPadTo * TileW;
            // Top and bottom bands run corner to corner; the side bands fill in between them.
            Walk(-Half, Half, -Half, -Half + depth);
            Walk(-Half, Half, Half - depth, Half);
            // No curb across the joins with the top and bottom bands.
            Walk(-Half, -Half + depth, -Half + depth, Half - depth, edges: 12);
            Walk(Half - depth, Half, -Half + depth, Half - depth, edges: 12);

            for (int side = 0; side < 4; side++)
            {
                var first = BoardLayout.InnerEdgePoint(side * 10 + 1);
                var along = BoardLayout.TravelDirection(side * 10 + 1);
                var inward = CameraDirector.Inward(along);
                var start = first - along * (TileW * 0.5f);
                start.y = 0f;
                // A low balustrade on the board's edge: stone posts with a coping rail, broken at each lot's walk.
                for (int k = 0; k < 9; k++)
                {
                    var cellStart = start + along * (k * TileW) + inward * 0.03f;
                    // The Blender balustrade runs one lot along local X from cellStart.
                    if (!Prop("Balustrade", cellStart + Vector3.up * WalkTop, Mathf.Atan2(along.x, along.z) * Mathf.Rad2Deg - 90f))
                    {
                        for (int n = 0; n <= 8; n++)
                        {
                            if (n == 4) continue;
                            ground.Box(copingMat, cellStart + along * (TileW * (n + 0.5f) / 9f) + Vector3.up * (WalkTop + 0.016f), new Vector3(0.016f, 0.032f, 0.016f), castShadows: false);
                        }
                        foreach (var (a, b) in new[] { (0.06f, 0.42f), (0.58f, 0.94f) })
                        {
                            var mid = cellStart + along * (TileW * (a + b) / 2f);
                            ground.Box(copingMat, mid + Vector3.up * (WalkTop + 0.034f), Flat(along, TileW * (b - a), 0.022f, 0.007f), castShadows: false);
                        }
                    }
                    // Lamp posts between the lots, alternating with a fire hydrant or a bench.
                    if (k > 0)
                    {
                        var between = start + along * (k * TileW) + inward * (0.07f * TileW);
                        between.y = WalkTop;
                        Lamp(between);
                        if (k % 3 == 1) Hydrant(between + along * 0.1f);
                    }
                }
            }
        }

        /// <summary>A raised concrete sidewalk slab over x0..x1, z0..z1 with a curb on its <paramref name="edges"/> (see <see cref="EdgeStrips"/>).</summary>
        void Walk(float x0, float x1, float z0, float z1, int edges = 15)
        {
            ground.Box(curbMat, new Vector3((x0 + x1) / 2f, (Base + WalkTop) / 2f - 0.0005f, (z0 + z1) / 2f), new Vector3(x1 - x0, WalkTop - Base - 0.001f, z1 - z0), castShadows: false);
            paveTop.WorldQuad(x0, x1, z0, z1, WalkTop, PaveTile);
            Curbs(x0, x1, z0, z1, edges);
        }

        /// <summary>The curbed base of a square downtown cell <paramref name="size"/> across, up to sidewalk height.</summary>
        void CurbBlock(Vector3 center, float size)
        {
            ground.Box(curbMat, new Vector3(center.x, (Base + WalkTop) / 2f, center.z), new Vector3(size, WalkTop - Base - 0.001f, size), castShadows: false);
            Curbs(center.x - size / 2f, center.x + size / 2f, center.z - size / 2f, center.z + size / 2f);
        }

        /// <summary>
        /// A square lawn <paramref name="size"/> across at sidewalk height with a paved border round it (four strips
        /// that don't overlap); returns the lawn's half-width.
        /// </summary>
        float BorderedLawn(Vector3 center, float size)
        {
            float h = size / 2f, g = h - ParkBorder;
            paveTop.WorldQuad(center.x - h, center.x + h, center.z - h, center.z - g, WalkTop, PaveTile);
            paveTop.WorldQuad(center.x - h, center.x + h, center.z + g, center.z + h, WalkTop, PaveTile);
            paveTop.WorldQuad(center.x - h, center.x - g, center.z - g, center.z + g, WalkTop, PaveTile);
            paveTop.WorldQuad(center.x + g, center.x + h, center.z - g, center.z + g, WalkTop, PaveTile);
            grassTop.WorldQuad(center.x - g, center.x + g, center.z - g, center.z + g, WalkTop, LawnTile);
            return g;
        }

        /// <summary>
        /// A paved plaza hx by hz (half sizes) with a soft, irregular lawn on it instead of a square inset: a rounded
        /// superellipse whose edge wanders in and out, leaving paving in the corners. Returns the lawn's typical
        /// half-width (what the park contents are laid out in).
        /// </summary>
        float OrganicLawn(Vector3 center, float hx, float hz, int seed)
        {
            paveTop.WorldQuad(center.x - hx, center.x + hx, center.z - hz, center.z + hz, WalkTop, PaveTile);
            float ax = hx - 0.02f, az = hz - 0.02f;
            const int segments = 40;
            var rim = new List<Vector3>(segments);
            for (int n = 0; n < segments; n++)
            {
                float a = n * Mathf.PI * 2f / segments;
                float c = Mathf.Cos(a), s = Mathf.Sin(a);
                // Superellipse (squarish but round-cornered), then a gentle wobble that differs park to park.
                float r = 1f / Mathf.Pow(Mathf.Pow(Mathf.Abs(c), 2.6f) + Mathf.Pow(Mathf.Abs(s), 2.6f), 1f / 2.6f);
                r *= 0.9f + 0.06f * Mathf.Sin(a * 3f + seed) + 0.04f * Mathf.Sin(a * 5f + seed * 1.7f);
                rim.Add(new Vector3(center.x + c * ax * r, WalkTop + 0.0006f, center.z + s * az * r));
            }
            grassTop.Fan(new Vector3(center.x, WalkTop + 0.0006f, center.z), rim, LawnTile);
            return Mathf.Min(hx, hz) - ParkBorder;
        }

        /// <summary>
        /// Lays out the downtown pocket parks: two side by side, across a street no traffic or web-swinger uses,
        /// become one long park over it; the rest are single parks.
        /// </summary>
        void BuildParks(List<(int i, int j)> cells, float pad)
        {
            var open = new HashSet<(int, int)>(cells);
            var done = new HashSet<(int, int)>();
            foreach (var (i, j) in cells)
            {
                if (done.Contains((i, j))) continue;
                if (open.Contains((i + 1, j)) && !done.Contains((i + 1, j)) && StreetQuiet(i + 1, j))
                {
                    MergedPark(Cell(i, j), Cell(i + 1, j), pad, i * 7 + j);
                    done.Add((i + 1, j));
                }
                else if (open.Contains((i, j + 1)) && !done.Contains((i, j + 1)) && StreetQuiet(j + 1, i))
                {
                    MergedPark(Cell(i, j), Cell(i, j + 1), pad, i * 7 + j);
                    done.Add((i, j + 1));
                }
                else PocketPark(i, j, Cell(i, j), pad);
                done.Add((i, j));
            }
        }

        /// <summary>
        /// The block of the street on grid line <paramref name="line"/> beside cell <paramref name="cell"/> carries no
        /// cars (loops on lines 2 / 7 over cells 2 to 6, and 3 / 6 over cells 3 to 5) and no web-swinger (lines 3 to 6).
        /// </summary>
        static bool StreetQuiet(int line, int cell)
        {
            bool outer = (line == 2 || line == 7) && cell >= 2 && cell < 7;
            bool inner = (line >= LoopFrom && line <= LoopTo) && cell >= LoopFrom && cell < LoopTo;
            return !outer && !inner;
        }

        /// <summary>
        /// Two neighbouring park cells joined over the street between them: one long lawn with a winding path from
        /// end to end, a pond at one end, a domed gazebo where the street was, trees in loose groups and benches.
        /// </summary>
        void MergedPark(Vector3 a, Vector3 b, float pad, int seed)
        {
            var center = (a + b) / 2f;
            bool alongX = Mathf.Abs(b.x - a.x) > Mathf.Abs(b.z - a.z);
            float halfLong = Vector3.Distance(a, b) / 2f + pad / 2f, halfShort = pad / 2f;
            float hx = alongX ? halfLong : halfShort, hz = alongX ? halfShort : halfLong;
            ground.Box(curbMat, new Vector3(center.x, (Base + WalkTop) / 2f, center.z), new Vector3(hx * 2f, WalkTop - Base - 0.001f, hz * 2f), castShadows: false);
            Curbs(center.x - hx, center.x + hx, center.z - hz, center.z + hz);
            OrganicLawn(center, hx, hz, seed);
            var top = center + Vector3.up * WalkTop;
            var along = alongX ? Vector3.right : Vector3.forward;
            var across = alongX ? Vector3.forward : Vector3.right;
            float L = halfLong - 0.06f, S = halfShort - 0.06f;

            // A path winding the length of the park.
            var path = new List<Vector3>();
            for (int n = 0; n <= 24; n++)
            {
                float t = n / 24f;
                path.Add(top + along * Mathf.Lerp(-halfLong, halfLong, t) + across * (Mathf.Sin(t * Mathf.PI * 2.2f + 0.4f) * S * 0.45f) + Vector3.up * 0.0009f);
            }
            pathTop.Strip(path, 0.075f);

            // The gazebo in the middle: a round floor, six slim columns and a green dome with a gold finial.
            var g = top + across * (S * 0.2f);
            pathTop.Disc(g + Vector3.up * 0.001f, 0.12f, 0.12f, 20);
            Gazebo(g, 1f);

            // A pond at one end with stepping stones and reeds; flower beds at the other.
            var pond = top + along * (-L * 0.62f) - across * (S * 0.25f) + Vector3.up * 0.0012f;
            mulchTop.Disc(pond, 0.2f, 0.14f, 24, alongX ? 15f : 105f);
            var water = new MeshData();
            water.Disc(pond + Vector3.up * 0.001f, 0.17f, 0.115f, 24, alongX ? 15f : 105f);
            Mesh(water, "Pond", library.Water);
            if (!Prop("Reeds", pond + across * 0.1f + along * 0.004f, alongX ? 0f : 90f, 0.8f))
                for (int n = 0; n < 5; n++)
                    ground.Box(shrub2Mat, pond + across * 0.1f + along * (n * 0.012f - 0.02f) + Vector3.up * 0.02f, new Vector3(0.004f, 0.04f, 0.004f), n * 17f, false);
            var beds = top + along * (L * 0.6f) + across * (S * 0.3f);
            mulchTop.Disc(beds + Vector3.up * 0.001f, 0.1f, 0.07f, 16);
            FlowerRing(beds, 0.06f, 9);
            FlowerRing(beds, 0.03f, 5);

            // Trees in loose groups along both long edges, avoiding the path and the gazebo.
            for (int n = 0; n < 14; n++)
            {
                float t = Mathf.Lerp(-0.92f, 0.92f, n / 13f) + Range2(-0.04f, 0.04f);
                float side = n % 2 == 0 ? 1f : -1f;
                var p = top + along * (t * L) + across * (side * S * Range2(0.62f, 0.9f));
                if (Vector3.Distance(p, g) < 0.2f || Vector3.Distance(p, pond) < 0.24f) continue;
                Tree(p, Range2(0.16f, 0.24f), 1f);
            }
            Shrubs(top + along * (L * 0.2f) - across * (S * 0.7f), 0.08f, 5);
            Shrubs(top - along * (L * 0.15f) + across * (S * 0.75f), 0.08f, 4);
            for (int n = -1; n <= 1; n += 2)
                Bench(top + along * (n * L * 0.35f) + across * (Mathf.Sin((n * 0.35f + 1f) / 2f * Mathf.PI * 2.2f + 0.4f) * S * 0.45f - 0.07f), along);
        }

        /// <summary>Offset to corner <paramref name="c"/> (0 to 3) of a square, <paramref name="d"/> out from its center along X and Z.</summary>
        static Vector3 CornerOffset(int c, float d, float y = 0f) => new Vector3((c % 2 == 0 ? -1f : 1f) * d, y, (c / 2 == 0 ? -1f : 1f) * d);

        /// <summary>A property's plinth: stone sides, a pale coping and a lawn on top for its garden and building.</summary>
        void Plinth(Vector3 center, Vector3 along, float width, float depth)
        {
            var size = Flat(along, width, depth, 1f);
            float x0 = center.x - size.x / 2f, x1 = center.x + size.x / 2f, z0 = center.z - size.z / 2f, z1 = center.z + size.z / 2f;
            ground.Box(plinthMat, new Vector3(center.x, (WalkTop + LotTop) / 2f - 0.0005f, center.z), new Vector3(size.x, LotTop - WalkTop - 0.001f, size.z));
            // Coping: a thin pale rim standing just proud of the lawn.
            const float c = 0.018f;
            grassTop.WorldQuad(x0 + c, x1 - c, z0 + c, z1 - c, LotTop, LawnTile);
            // Blender sides: base course, stone face and a bullnosed coping, 0.018 deep like the boxes below.
            if (EdgeStrips("PlinthEdge", x0, x1, z0, z1, WalkTop, c, 0.003f, castShadows: true)) return;
            ground.Box(copingMat, new Vector3(center.x, LotTop + 0.002f, z0 + c / 2f), new Vector3(size.x + 0.006f, 0.008f, c), castShadows: false);
            ground.Box(copingMat, new Vector3(center.x, LotTop + 0.002f, z1 - c / 2f), new Vector3(size.x + 0.006f, 0.008f, c), castShadows: false);
            ground.Box(copingMat, new Vector3(x0 + c / 2f, LotTop + 0.002f, center.z), new Vector3(c, 0.008f, size.z - 2f * c), castShadows: false);
            ground.Box(copingMat, new Vector3(x1 - c / 2f, LotTop + 0.002f, center.z), new Vector3(c, 0.008f, size.z - 2f * c), castShadows: false);
        }

        /// <summary>
        /// The lot in front of board tile <paramref name="index"/>: a plinth for an ownable lot, a forecourt for a shop,
        /// and the corner cells' cobbled plazas.
        /// </summary>
        void LotGround(int index, int k, Vector3 edge, Vector3 along, Vector3 inward, Vector3 center, float width)
        {
            bool corner = k == 1 || k == 9;
            if (corner)
            {
                if (k == 1) CornerPlaza(edge - along * (TileW * 0.5f), along, inward);
                if (data.IsOwnable(index)) Plinth(center, along, width * 1.45f, width * 1.45f);
                return;
            }
            if (data.IsOwnable(index))
            {
                Plinth(edge + inward * (0.44f * TileW), along, Pad * TileW, 0.68f * TileW);
                return;
            }
            // A shop's forecourt: planters either side of the door and a bench.
            foreach (float s in new[] { -1f, 1f })
                Planter(edge + inward * (0.16f * TileW) + along * (s * 0.36f * TileW) + Vector3.up * WalkTop, decor.Next(3));
            Bench(edge + inward * (0.12f * TileW) + along * (0.2f * TileW) + Vector3.up * WalkTop, along);
        }

        /// <summary>A corner cell: cobbles out to the dice streets, a round planter with a tree on the inner corner.</summary>
        void CornerPlaza(Vector3 cornerPoint, Vector3 along, Vector3 inward)
        {
            float d = RingPadTo * TileW;
            var far = cornerPoint + (along + inward) * d;
            float x0 = Mathf.Min(cornerPoint.x, far.x), x1 = Mathf.Max(cornerPoint.x, far.x);
            float z0 = Mathf.Min(cornerPoint.z, far.z), z1 = Mathf.Max(cornerPoint.z, far.z);
            cobbleTop.WorldQuad(x0, x1, z0, z1, WalkTop + 0.0008f, 0.5f);
            var p = cornerPoint + (along + inward) * (d * 0.8f);
            p.y = WalkTop;
            var soil = p + Vector3.up * 0.0355f;
            // The Blender planter brings its own soil and flowers.
            bool modeled = Prop("PlazaPlanter", p, 0f, 1f, true);
            if (!modeled)
            {
                ground.Cylinder(copingMat, p, 0.2f, 0.035f);
                mulchTop.Disc(soil, 0.085f, 0.085f, 14);
            }
            Tree(soil, 0.2f, 1f);
            if (modeled) return;
            for (int n = 0; n < 6; n++)
            {
                float a = n * Mathf.PI / 3f;
                ground.Ball(flowerMats[(n + 1) % flowerMats.Length], soil + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.065f, Vector3.one * 0.02f, false);
            }
        }

        /// <summary>A downtown block's sidewalk with its street furniture; the building goes on top.</summary>
        void BlockGround(int i, int j, Vector3 center, float pad, bool trees)
        {
            float h = pad / 2f;
            Walk(center.x - h, center.x + h, center.z - h, center.z + h);
            if (!trees) return;
            // Street trees in square pits at two corners (picked per block), lamps at the others.
            int pick = (i * 7 + j * 3) % 4;
            for (int c = 0; c < 4; c++)
            {
                var corner = center + CornerOffset(c, h - 0.06f, WalkTop);
                if (c == pick || c == (pick + 2) % 4)
                {
                    mulchTop.WorldQuad(corner.x - 0.035f, corner.x + 0.035f, corner.z - 0.035f, corner.z + 0.035f, WalkTop + 0.0012f, 0.3f);
                    Tree(corner, Range2(0.15f, 0.2f), 0.8f);
                }
                else Lamp(corner);
            }
            // Now and then a bench or a news kiosk on the sidewalk.
            int extra = (i * 13 + j * 5) % 5;
            var side = new Vector3(0f, WalkTop, -h + 0.04f) + center;
            // Blender-only extras (no primitive fallback): a litter bin by the bench or kiosk, a bus shelter facing
            // the street, a mailbox.
            if (extra == 0) { Bench(side + Vector3.right * 0.12f, Vector3.right); Prop("Bin", side + Vector3.right * 0.175f); }
            else if (extra == 1) { Kiosk(side - Vector3.right * 0.15f); Prop("Bin", side - Vector3.right * 0.085f); }
            else if (extra == 2) Prop("BusStop", side, 0f, 1f, true);
            else if (extra == 3) Prop("Mailbox", side + Vector3.right * 0.1f);
        }

        /// <summary>A pocket park in an open downtown cell: one of a grove, a garden square, a playground or a pond.</summary>
        void PocketPark(int i, int j, Vector3 center, float pad)
        {
            // A curb around a paved plaza with a soft, irregular lawn on it.
            CurbBlock(center, pad);
            float g = OrganicLawn(center, pad / 2f, pad / 2f, i * 7 + j);
            var top = center + Vector3.up * WalkTop;
            int kind = (i * 3 + j * 5) % 4;
            switch (kind)
            {
                case 0:
                {
                    // Grove: a winding path corner to corner through a stand of trees.
                    var path = new List<Vector3>();
                    for (int n = 0; n <= 12; n++)
                    {
                        float t = n / 12f;
                        var p = Vector3.Lerp(new Vector3(-g, 0f, -g), new Vector3(g, 0f, g), t);
                        p += new Vector3(1f, 0f, -1f).normalized * (Mathf.Sin(t * Mathf.PI * 2f) * g * 0.35f);
                        path.Add(top + p + Vector3.up * 0.0008f);
                    }
                    pathTop.Strip(path, 0.07f);
                    foreach (var o in new[] { new Vector2(-0.6f, 0.45f), new Vector2(-0.25f, 0.7f), new Vector2(0.55f, -0.55f), new Vector2(0.75f, -0.1f), new Vector2(0.2f, -0.75f), new Vector2(-0.7f, -0.05f) })
                        Tree(top + new Vector3(o.x * g, 0f, o.y * g), Range2(0.17f, 0.24f), 1f);
                    Bench(top + new Vector3(-0.2f * g, 0f, -0.45f * g), Vector3.right);
                    Shrubs(top + new Vector3(0.45f * g, 0f, 0.55f * g), 0.1f, 5);
                    break;
                }
                case 1:
                {
                    // Garden square: crossing paths, a round flower bed with an obelisk, trees on the corners.
                    pathTop.WorldQuad(top.x - 0.04f, top.x + 0.04f, top.z - g, top.z + g, top.y + 0.0008f, 0.5f);
                    pathTop.WorldQuad(top.x - g, top.x - 0.12f, top.z - 0.04f, top.z + 0.04f, top.y + 0.0008f, 0.5f);
                    pathTop.WorldQuad(top.x + 0.12f, top.x + g, top.z - 0.04f, top.z + 0.04f, top.y + 0.0008f, 0.5f);
                    pathTop.Ring(top + Vector3.up * 0.0009f, 0.12f, 0.17f, 24);
                    mulchTop.Disc(top + Vector3.up * 0.001f, 0.12f, 0.12f, 20);
                    FlowerRing(top, 0.09f, 12);
                    if (!Prop("Obelisk", top, 45f, 1f, true))
                    {
                        ground.Box(copingMat, top + Vector3.up * 0.015f, new Vector3(0.05f, 0.03f, 0.05f));
                        ground.Box(copingMat, top + Vector3.up * 0.07f, new Vector3(0.025f, 0.08f, 0.025f), 45f);
                    }
                    for (int c = 0; c < 4; c++)
                        Tree(top + CornerOffset(c, g * 0.62f), Range2(0.16f, 0.21f), 1f);
                    break;
                }
                case 2:
                {
                    // Playground: a sandpit with a slide, swings and a climbing frame, trees behind, benches in front.
                    SandPit(top + new Vector3(-0.08f, 0f, 0.05f), 0.22f, 0.18f);
                    // The Blender playground keeps the same spots: slide tower, swings, climbing frame.
                    if (!Prop("Playground", top, 0f, 1f, true))
                    {
                        var red = kit.Lit(new Color(0.9f, 0.22f, 0.18f), 0f, 0.5f);
                        var blue = kit.Lit(new Color(0.2f, 0.45f, 0.9f), 0f, 0.5f);
                        var yellow = kit.Lit(new Color(1f, 0.8f, 0.15f), 0f, 0.5f);
                        var slide = top + new Vector3(-0.16f, 0f, 0.1f);
                        ground.Box(blue, slide + new Vector3(0f, 0.035f, 0f), new Vector3(0.035f, 0.07f, 0.035f));
                        ground.Box(yellow, slide + new Vector3(0.055f, 0.035f, 0f), new Vector3(0.11f, 0.008f, 0.03f), Quaternion.Euler(0f, 0f, -32f));
                        var swing = top + new Vector3(0.0f, 0f, -0.02f);
                        foreach (float s in new[] { -0.06f, 0.06f })
                            ground.Box(red, swing + new Vector3(s, 0.04f, 0f), new Vector3(0.008f, 0.08f, 0.008f));
                        ground.Box(red, swing + new Vector3(0f, 0.08f, 0f), new Vector3(0.13f, 0.008f, 0.008f));
                        ground.Box(woodMat, swing + new Vector3(0f, 0.025f, 0f), new Vector3(0.03f, 0.004f, 0.015f));
                        var frame = top + new Vector3(0.06f, 0f, 0.12f);
                        ground.Box(yellow, frame + Vector3.up * 0.03f, new Vector3(0.07f, 0.06f, 0.07f));
                        ground.Box(red, frame + Vector3.up * 0.065f, new Vector3(0.08f, 0.008f, 0.08f));
                    }
                    Tree(top + new Vector3(0.6f * g, 0f, 0.65f * g), 0.2f, 1f);
                    Tree(top + new Vector3(-0.7f * g, 0f, 0.7f * g), 0.17f, 1f);
                    Tree(top + new Vector3(0.7f * g, 0f, -0.2f * g), 0.19f, 1f);
                    Bench(top + new Vector3(-0.1f, 0f, -0.7f * g), Vector3.right);
                    Bench(top + new Vector3(0.15f, 0f, -0.7f * g), Vector3.right);
                    break;
                }
                default:
                {
                    // Pond park: an irregular pond with stepping stones, reeds, a willow-like tree and benches.
                    var pond = top + new Vector3(0.04f * g, 0.0015f, 0.05f * g);
                    mulchTop.Disc(pond, 0.27f, 0.2f, 24, 20f);
                    var water = new MeshData();
                    water.Disc(pond + Vector3.up * 0.001f, 0.24f, 0.17f, 24, 20f);
                    Mesh(water, "Pond", library.Water);
                    for (int n = 0; n < 9; n++)
                    {
                        float a = n * 0.7f + 0.3f;
                        var stone = pond + new Vector3(Mathf.Cos(a) * 0.26f, 0.004f, Mathf.Sin(a) * 0.19f);
                        SteppingStone(stone, new Vector3(0.035f, 0.014f, 0.03f), a * Mathf.Rad2Deg);
                    }
                    if (!Prop("Reeds", pond + new Vector3(-0.164f, 0f, 0.125f)))
                        for (int n = 0; n < 7; n++)
                            ground.Box(shrub2Mat, pond + new Vector3(-0.2f + n * 0.012f, 0.02f, 0.12f + (n % 2) * 0.01f), new Vector3(0.004f, 0.04f, 0.004f), n * 13f, false);
                    Tree(top + new Vector3(-0.72f * g, 0f, -0.6f * g), 0.22f, 1.2f);
                    Tree(top + new Vector3(0.72f * g, 0f, 0.68f * g), 0.18f, 1f);
                    Bench(top + new Vector3(0.1f, 0f, -0.72f * g), Vector3.right);
                    Shrubs(top + new Vector3(0.6f * g, 0f, -0.6f * g), 0.08f, 4);
                    break;
                }
            }
        }

        /// <summary>The fountain parks: a lawn with a ring path, four paths in from the corners, flower beds and benches.</summary>
        void FountainGround(Vector3 center, float size)
        {
            CurbBlock(center, size);
            float g = BorderedLawn(center, size);
            var top = center + Vector3.up * (WalkTop + 0.0008f);
            pathTop.Ring(top, size * 0.24f, size * 0.33f, 32);
            for (int c = 0; c < 4; c++)
            {
                var dir = new Vector3(c % 2 == 0 ? -1f : 1f, 0f, c / 2 == 0 ? -1f : 1f).normalized;
                pathTop.Strip(new List<Vector3> { top + dir * (size * 0.3f), top + dir * (g * 1.4f) }, 0.05f);
                // Flower beds in the quarters between the paths.
                var bed = top + Quaternion.Euler(0f, 45f, 0f) * dir * (g * 0.85f) + Vector3.up * 0.0004f;
                mulchTop.Disc(bed, 0.08f, 0.05f, 14, 45f + c * 90f);
                FlowerRing(bed, 0.04f, 6);
            }
            Bench(top + new Vector3(0f, 0f, -size * 0.38f), Vector3.right);
            Bench(top + new Vector3(0f, 0f, size * 0.38f), Vector3.right);
        }

        /// <summary>The landmark's cobbled square: round planters and flagpoles around the tower.</summary>
        void LandmarkGround(Vector3 center, float pad)
        {
            float h = pad / 2f;
            CurbBlock(center, pad);
            cobbleTop.WorldQuad(center.x - h, center.x + h, center.z - h, center.z + h, WalkTop, 0.5f);
            for (int c = 0; c < 4; c++) Planter(center + CornerOffset(c, h - 0.07f, WalkTop), c % 3);
        }

        /// <summary>Bakes all the ground built so far.</summary>
        void FinishGround()
        {
            Mesh(paveTop, "Sidewalks", paveMat).GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Mesh(grassTop, "Lawns", grassMat);
            Mesh(cobbleTop, "Cobbles", cobbleMat);
            Mesh(pathTop, "Paths", pathMat);
            Mesh(mulchTop, "Beds", mulchMat);
            ground.Bake(root, "Street Furniture", extraMeshes);
        }

        // ---- furniture and planting ----

        void Lamp(Vector3 p)
        {
            if (Prop("Lamp", p)) return;
            ground.Cylinder(darkGreenMat, p, 0.012f, 0.13f, false);
            ground.Box(darkGreenMat, p + Vector3.up * 0.13f, new Vector3(0.02f, 0.006f, 0.02f), castShadows: false);
            ground.Ball(lampGlobeMat, p + Vector3.up * 0.143f, Vector3.one * 0.024f, false);
        }

        void Hydrant(Vector3 p)
        {
            if (Prop("Hydrant", p)) return;
            ground.Cylinder(hydrantMat, p, 0.016f, 0.026f, false);
            ground.Ball(hydrantMat, p + Vector3.up * 0.027f, Vector3.one * 0.016f, false);
        }

        void Bench(Vector3 p, Vector3 along)
        {
            float yaw = Mathf.Atan2(along.x, along.z) * Mathf.Rad2Deg + 90f;
            var r = Quaternion.Euler(0f, yaw, 0f);
            // The backrest is on local +Z, so a sitter faces the other way.
            benches.Add((p + Vector3.up * 0.0005f, yaw + 180f));
            if (Prop("Bench", p, yaw)) return;
            ground.Box(woodMat, p + Vector3.up * 0.016f, new Vector3(0.07f, 0.005f, 0.022f), r, false);
            ground.Box(woodMat, p + r * new Vector3(0f, 0.03f, 0.011f), new Vector3(0.07f, 0.02f, 0.004f), r, false);
            foreach (float s in new[] { -0.03f, 0.03f })
                ground.Box(darkGreenMat, p + r * new Vector3(s, 0.008f, 0f), new Vector3(0.004f, 0.016f, 0.02f), r, false);
        }

        void Kiosk(Vector3 p)
        {
            if (Prop("Kiosk", p, 0f, 1f, true)) return;
            ground.Box(darkGreenMat, p + Vector3.up * 0.03f, new Vector3(0.06f, 0.06f, 0.045f));
            ground.Box(kit.Lit(new Color(0.85f, 0.15f, 0.12f)), p + Vector3.up * 0.066f, new Vector3(0.075f, 0.012f, 0.06f));
        }

        /// <summary>A stone planter box with a shrub, a flowering bush or a little topiary ball.</summary>
        void Planter(Vector3 p, int kind)
        {
            // Turned a quarter at a time by position, so neighbours don't look stamped out.
            if (Prop("Planter" + Mathf.Clamp(kind, 0, 2), p, (((int)(p.x * 10f) + (int)(p.z * 10f)) & 3) * 90f, 1f, true)) return;
            ground.Box(copingMat, p + Vector3.up * 0.017f, new Vector3(0.07f, 0.034f, 0.07f));
            var soil = p + Vector3.up * 0.034f;
            switch (kind)
            {
                case 0: ground.Ball(shrubMat, soil + Vector3.up * 0.02f, new Vector3(0.065f, 0.05f, 0.065f)); break;
                case 1:
                    ground.Ball(shrub2Mat, soil + Vector3.up * 0.018f, new Vector3(0.06f, 0.04f, 0.06f));
                    for (int n = 0; n < 5; n++)
                        ground.Ball(flowerMats[(n + (int)(p.x * 10f)) & 3], soil + new Vector3(Mathf.Cos(n * 1.3f) * 0.022f, 0.035f, Mathf.Sin(n * 1.3f) * 0.022f), Vector3.one * 0.014f, false);
                    break;
                default:
                    ground.Cylinder(woodMat, soil, 0.006f, 0.04f, false);
                    ground.Ball(hedgeMat, soil + Vector3.up * 0.055f, Vector3.one * 0.045f);
                    break;
            }
        }

        /// <summary>A cluster of round shrubs of two greens around a point.</summary>
        void Shrubs(Vector3 p, float radius, int count)
        {
            for (int n = 0; n < count; n++)
            {
                float a = (float)decor.NextDouble() * Mathf.PI * 2f, d = (float)decor.NextDouble() * radius;
                float s = 0.03f + (float)decor.NextDouble() * 0.03f;
                // Same random draws either way, so the rest of the decoration stays put.
                if (Prop(n % 2 == 1 ? "Shrub1" : n % 4 == 0 ? "Shrub0" : "Shrub2", p + new Vector3(Mathf.Cos(a) * d, 0f, Mathf.Sin(a) * d), a * Mathf.Rad2Deg, s, true)) continue;
                ground.Ball(n % 2 == 0 ? shrubMat : shrub2Mat, p + new Vector3(Mathf.Cos(a) * d, s * 0.35f, Mathf.Sin(a) * d), new Vector3(s, s * 0.8f, s));
            }
        }

        /// <summary>A faceted Blender stepping stone (or a squashed ball) the size of the ball <paramref name="size"/>.</summary>
        void SteppingStone(Vector3 p, Vector3 size, float yaw)
        {
            if (!Prop("Stone", Matrix4x4.TRS(p, Quaternion.Euler(0f, yaw, 0f), size)))
                ground.Ball(copingMat, p, size, false);
        }

        void FlowerRing(Vector3 center, float radius, int count)
        {
            int color = decor.Next(flowerMats.Length);
            for (int n = 0; n < count; n++)
            {
                float a = n * Mathf.PI * 2f / count;
                int kind = (color + n % 2) % flowerMats.Length;
                if (Prop("Bloom" + kind, center + new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius), n * 47f)) continue;
                ground.Ball(flowerMats[(color + n % 2) % flowerMats.Length], center + new Vector3(Mathf.Cos(a) * radius, 0.008f, Mathf.Sin(a) * radius), Vector3.one * 0.022f, false);
            }
        }

        void SandPit(Vector3 center, float w, float d)
        {
            // The Blender timber frame is modeled for 0.22 x 0.18 and stretched to fit.
            if (!Prop("SandPit", Matrix4x4.TRS(center, Quaternion.identity, new Vector3(w / 0.22f, 1f, d / 0.18f))))
                ground.Box(woodMat, center + Vector3.up * 0.004f, new Vector3(w + 0.012f, 0.008f, d + 0.012f), castShadows: false);
            var sand = new MeshData();
            sand.WorldQuad(center.x - w / 2f, center.x + w / 2f, center.z - d / 2f, center.z + d / 2f, center.y + 0.0085f, 0.5f);
            Mesh(sand, "Sandpit", sandMat);
        }

        /// <summary>One of the <see cref="TreeKit"/> trees (picked and turned by its position), swaying gently.</summary>
        void Tree(Vector3 p, float size, float sway)
        {
            int kind = TreeKind(p);
            var tree = new GameObject("Tree").transform;
            tree.SetParent(root, false);
            tree.position = p;
            var turn = Quaternion.Euler(0f, (p.x * 131f + p.z * 71f) % 360f, 0f);
            tree.rotation = turn;
            tree.localScale = Vector3.one * (size / 0.2f);
            tree.gameObject.AddComponent<MeshFilter>().sharedMesh = TreeKit.Get(kind);
            tree.gameObject.AddComponent<MeshRenderer>().sharedMaterials = TreeMaterials(kind);
            swaying.Add((tree, Phase(p), sway, turn));
        }

        /// <summary>Mostly broadleaves, about one in five a conifer, chosen from the position so the city looks the same each game.</summary>
        static int TreeKind(Vector3 p)
        {
            int h = Mathf.Abs(Mathf.RoundToInt(p.x * 37f + p.z * 53f)) % 10;
            return h < 8 ? h % 4 : 4 + h % 2;
        }

        /// <summary>Bark and leaf materials per tree kind (from the kit's cache), made the first time each kind is used.</summary>
        readonly Material[][] treeMats = new Material[TreeKit.Kinds][];

        /// <summary>The bark and leaf materials for a tree kind (shared: renderers copy the array, nothing else may change it).</summary>
        Material[] TreeMaterials(int kind) => treeMats[kind] ??= new[] { kit.Lit(TreeKit.Bark, 0f, 0.1f), kit.Lit(TreeKit.Leaves[kind], 0f, 0.15f) };

        /// <summary>A size from the decoration's own random sequence.</summary>
        float Range2(float min, float max) => min + (float)decor.NextDouble() * (max - min);

        /// <summary>Leaves sway in the breeze: each tree leans a degree or two, out of step with its neighbours.</summary>
        void SwayTrees()
        {
            float t = Time.time;
            for (int n = swaying.Count - 1; n >= 0; n--)
            {
                var (tree, phase, strength, turn) = swaying[n];
                // Garden trees go with their building when it is rebuilt; drop them as they turn up.
                if (tree == null) { swaying.RemoveAt(n); continue; }
                float lean = (Mathf.Sin(t * 1.3f + phase) * 1.2f + Mathf.Sin(t * 2.9f + phase * 2f) * 0.4f) * strength;
                // Lean in world space (the breeze comes from one side), then the tree's own turn.
                tree.rotation = Quaternion.Euler(lean, 0f, lean * 0.6f) * turn;
            }
        }

        // ---- generated ground textures ----

        /// <summary>Pale concrete slabs, 2 x 2 per copy, each a slightly different tone, with soft joints.</summary>
        static Texture2D ConcreteTexture()
        {
            const int N = 128;
            var t = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, anisoLevel = 8, name = "Concrete" };
            var px = new Color[N * N];
            var tones = new[] { 1f, 0.955f, 0.975f, 0.94f };
            for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                int slab = (x / (N / 2)) + 2 * (y / (N / 2));
                float v = tones[slab] * (0.94f + 0.06f * Mathf.PerlinNoise(x * 0.11f, y * 0.11f)) * (0.97f + 0.03f * Mathf.PerlinNoise(x * 0.7f + 50f, y * 0.7f));
                int lx = x % (N / 2), ly = y % (N / 2);
                if (lx < 1 || ly < 1) v *= 0.78f;
                else if (lx < 2 || ly < 2) v *= 0.9f;
                px[y * N + x] = new Color(v, v, v * 0.985f);
            }
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }

        /// <summary>
        /// Stylized lawn, 512 px and seamless: three greens in drifting patches, sunnier yellow-green swathes, darker
        /// clover clumps, fine blade grain, faint mowing stripes and a scatter of tiny white and yellow flowers.
        /// </summary>
        static Texture2D GrassTexture()
        {
            const int N = 512;
            var t = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, anisoLevel = 8, name = "Lawn" };
            var px = new Color[N * N];
            var deep = new Color(0.25f, 0.52f, 0.20f);
            var mid = new Color(0.36f, 0.64f, 0.25f);
            var sunny = new Color(0.55f, 0.74f, 0.27f);
            var clover = new Color(0.20f, 0.45f, 0.20f);
            var rnd = new System.Random(5);
            for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float u = x / (float)N, v = y / (float)N;
                float broad = Tile(u, v, 3f), patch = Tile(u, v, 9f), fine = Tile(u, v, 48f), grain = Tile(u, v, 160f);
                var c = Color.Lerp(deep, mid, Mathf.SmoothStep(0.25f, 0.75f, broad));
                c = Color.Lerp(c, sunny, Mathf.SmoothStep(0.62f, 0.85f, patch) * 0.7f);
                if (Tile(u + 0.31f, v + 0.17f, 22f) > 0.68f) c = Color.Lerp(c, clover, 0.55f);
                c *= 0.9f + 0.12f * fine + 0.06f * (grain - 0.5f);
                c *= 0.985f + 0.015f * Mathf.Sign(Mathf.Sin(u * Mathf.PI * 8f));
                px[y * N + x] = c;
            }
            // Tiny flowers: 3 px dots, white daisies and yellow buttercups.
            for (int n = 0; n < 260; n++)
            {
                int cx = rnd.Next(N), cy = rnd.Next(N);
                var petal = n % 3 == 0 ? new Color(1f, 0.86f, 0.25f) : new Color(0.97f, 0.97f, 0.93f);
                for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                    if (dx == 0 || dy == 0) px[((cy + dy + N) % N) * N + (cx + dx + N) % N] = dx == 0 && dy == 0 ? new Color(1f, 0.8f, 0.2f) : petal;
            }
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }

        /// <summary>
        /// Seamless beach sand: warm grains with soft wind ripples and darker and lighter specks; the wet sand by the
        /// water is darker and smoother.
        /// </summary>
        static Texture2D SandTexture(bool wet)
        {
            const int N = 256;
            var t = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, anisoLevel = 8, name = wet ? "Wet Sand" : "Sand" };
            var px = new Color[N * N];
            var dry = new Color(0.95f, 0.86f, 0.64f);
            var damp = new Color(0.74f, 0.64f, 0.47f);
            var rnd = new System.Random(wet ? 13 : 12);
            for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float u = x / (float)N, v = y / (float)N;
                float warp = Tile(u, v, 4f) * 2f;
                float ripple = Mathf.Sin((v * 6f + warp) * Mathf.PI * 2f) * 0.5f + 0.5f;
                var c = wet ? damp : dry;
                c *= (wet ? 0.97f : 0.93f) + (wet ? 0.03f : 0.07f) * ripple;
                c *= 0.94f + 0.08f * Tile(u, v, 24f);
                float speck = (float)rnd.NextDouble();
                if (speck > 0.985f) c *= 0.8f;
                else if (speck < 0.012f) c = Color.Lerp(c, Color.white, 0.4f);
                px[y * N + x] = c;
            }
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }

        /// <summary>Perlin noise that wraps at the edges of the unit square (<paramref name="scale"/> cells across).</summary>
        static float Tile(float u, float v, float scale)
        {
            float x = u * scale, y = v * scale;
            float n00 = Mathf.PerlinNoise(x, y), n10 = Mathf.PerlinNoise(x - scale, y);
            float n01 = Mathf.PerlinNoise(x, y - scale), n11 = Mathf.PerlinNoise(x - scale, y - scale);
            return Mathf.Lerp(Mathf.Lerp(n00, n10, u), Mathf.Lerp(n01, n11, u), v);
        }
    }
}
