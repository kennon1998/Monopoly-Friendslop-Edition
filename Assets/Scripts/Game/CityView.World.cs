using System.Collections.Generic;
using UnityEngine;

namespace Monopoly.Game
{
    /// <summary>
    /// The world around the board, so it reads as the centerpiece of a miniature city rather than a model on a table:
    /// <list type="bullet">
    /// <item>Foreground: a paved promenade around the board's edge (palms, lamps, benches, strollers), then a ring
    /// boulevard with traffic both ways.</item>
    /// <item>Middle ground, one setting per side: an Atlantic City boardwalk, beach and sea with a pier and a Ferris
    /// wheel (south, behind GO); a rail yard with parked wagons and trains coming through (west); a riverside park with
    /// bridges and a bandstand (north); a palm avenue and midtown blocks (east).</item>
    /// <item>Background: a ring of hazy towers, hills behind them, the open sea to the south, under the sky.</item>
    /// </list>
    /// Static scenery is baked with <see cref="Batcher"/>; only the things that move are separate objects. Everything
    /// is cosmetic and seeded, so it looks the same every game.
    /// </summary>
    public sealed partial class CityView
    {
        // Rings out from the board's edge (the board is BoardLayout.BoardSize across, its top at y = 0).
        const float PromenadeFrom = 7.06f, PromenadeTo = 7.8f, RoadTo = 8.75f, OuterWalkTo = 9.1f;
        const float PromenadeY = -0.025f, RoadY = -0.045f, LandY = -0.03f, SeaY = -0.07f;
        /// <summary>Where the beach meets the water (south).</summary>
        const float Shore = 12.6f;

        Batcher world;
        MeshData worldPave, worldGrass, worldRoad, worldSand, worldDeck, worldSea, worldGravel, worldWater;
        Material roofDarkMat, windowMat, brickWorldMat;
        Material[] shirtMats, wagonMats;
        Texture2D worldFacade;
        static readonly (Color tint, float metallic, float smoothness)[] TowerTones =
        {
            (new Color(0.86f, 0.88f, 0.92f), 0f, 0.4f), (new Color(0.78f, 0.84f, 0.92f), 0.1f, 0.6f),
            (new Color(0.92f, 0.86f, 0.78f), 0f, 0.3f), (new Color(0.80f, 0.70f, 0.66f), 0f, 0.3f),
        };
        System.Random scenery;

        sealed class Mover
        {
            public Transform T;
            public Vector3[] Path;
            public float[] Cumulative;
            public float Speed, Distance;
            public bool Loop = true;
            public float Bob;
            /// <summary>Length of the whole path (back to the start for a loop) and its last segment's index.</summary>
            public float Total;
            public int Last;
            /// <summary>The segment it was on last frame (where the next segment search starts).</summary>
            public int Segment;
            /// <summary>Where it is and which way it faces this frame (citizens read these; they have no transform).</summary>
            public Vector3 Position, Heading = Vector3.forward;
            /// <summary>Above zero: runs to the end and back again (a shuttle train), pausing this long at each end.</summary>
            public float ShuttlePause, Wait;
            public int Direction = 1;
        }
        readonly List<Mover> movers = new List<Mover>();
        readonly List<(Transform t, float speed)> spinners = new List<(Transform, float)>();
        /// <summary>Ferris wheel cabins: (cabin, wheel hub) — they hang level as the wheel turns.</summary>
        readonly List<Transform> cabins = new List<Transform>();
        Transform blimp;
        /// <summary>The sea's own copies of the water material (deep, mid, shallows), drifted with it.</summary>
        Material seaMat, midWaterMat, shallowMat, foamMat;
        Texture2D wetSandTexture;
        readonly List<(Transform surf, float phase)> surfs = new List<(Transform, float)>();

        void BuildWorld()
        {
            scenery = new System.Random(808);
            world = new Batcher();
            worldPave = new MeshData();
            worldGrass = new MeshData();
            worldRoad = new MeshData();
            worldSand = new MeshData();
            worldDeck = new MeshData();
            worldSea = new MeshData();
            worldGravel = new MeshData();
            worldWater = new MeshData();
            roofDarkMat = kit.Lit(new Color(0.36f, 0.37f, 0.40f), 0f, 0.2f);
            seaMat = WaterTint(new Color(0.42f, 0.62f, 0.95f));
            midWaterMat = WaterTint(new Color(0.55f, 0.85f, 1f));
            shallowMat = WaterTint(new Color(0.72f, 1.05f, 1.02f));
            foamMat = kit.Lit(new Color(0.86f, 0.94f, 0.97f), 0f, 0.6f);
            wetSandTexture = SandTexture(true);
            extraTextures.Add(wetSandTexture);
            brickWorldMat = skins.BrickPhoto != null ? kit.Lit(Color.white, 0f, 0.2f, skins.BrickPhoto) : kit.Lit(new Color(0.66f, 0.36f, 0.28f));
            windowMat = kit.Lit(new Color(0.55f, 0.66f, 0.78f), 0.1f, 0.7f);
            shirtMats = new[]
            {
                kit.Lit(new Color(0.85f, 0.2f, 0.2f)), kit.Lit(new Color(0.2f, 0.45f, 0.85f)), kit.Lit(new Color(0.95f, 0.85f, 0.25f)),
                kit.Lit(new Color(0.95f, 0.95f, 0.95f)), kit.Lit(new Color(0.3f, 0.7f, 0.4f)), kit.Lit(new Color(0.85f, 0.45f, 0.7f)),
                kit.Lit(new Color(0.55f, 0.35f, 0.8f)), kit.Lit(new Color(0.95f, 0.55f, 0.2f)),
            };
            wagonMats = new[]
            {
                kit.Lit(new Color(0.55f, 0.18f, 0.12f), 0.2f, 0.3f), kit.Lit(new Color(0.2f, 0.32f, 0.5f), 0.2f, 0.3f),
                kit.Lit(new Color(0.75f, 0.55f, 0.2f), 0.2f, 0.3f), kit.Lit(new Color(0.3f, 0.45f, 0.3f), 0.2f, 0.3f),
            };
            worldFacade = WorldFacade();
            extraTextures.Add(worldFacade);

            BuildRing();
            BuildWaterfront();
            BuildRailYard();
            BuildPark();
            BuildMidtown();
            BuildHorizon();
            BuildBlimp();
            DowntownWalkers();
            PopulateCity();

            Mesh(worldPave, "World Paving", paveMat);
            // The lawn texture, a shade deeper so the open ground doesn't outshine the lots.
            Mesh(worldGrass, "World Grass", kit.Lit(new Color(0.84f, 0.9f, 0.82f), 0f, 0.05f, grassMat.mainTexture));
            Mesh(worldRoad, "World Roads", road != null ? road : kit.Lit(new Color(0.3f, 0.3f, 0.32f)));
            Mesh(worldSand, "Beach", sandMat);
            Mesh(worldDeck, "Boardwalk", kit.Lit(new Color(0.62f, 0.45f, 0.30f), 0f, 0.2f));
            Mesh(worldGravel, "Ballast", kit.Lit(new Color(0.52f, 0.48f, 0.44f), 0f, 0.1f));
            Mesh(worldWater, "River", library.Water);
            Mesh(worldSea, "Sea", seaMat);
            world.Bake(root, "World", extraMeshes);
        }

        // ---- foreground: promenade and ring boulevard ----

        void BuildRing()
        {
            // Square rings: four strips each, the north and south ones running corner to corner.
            Ring(worldPave, PromenadeFrom, PromenadeTo, PromenadeY, PaveTile);
            Ring(worldRoad, PromenadeTo, RoadTo, RoadY, 0f);
            Ring(worldPave, RoadTo, OuterWalkTo, PromenadeY, PaveTile);
            // Curbs: the promenade and outer sidewalk stand a little proud of the road.
            foreach (float r in new[] { PromenadeTo, RoadTo })
                for (int s = 0; s < 4; s++)
                {
                    var dir = Side(s);
                    var along = SideAlong(s);
                    world.Box(curbMat, dir * r + Vector3.up * ((PromenadeY + RoadY) / 2f), Flat(along, r * 2f + 0.02f, 0.03f, PromenadeY - RoadY), castShadows: false);
                }
            // Lane markings: a dashed white line down the middle of the boulevard.
            float mid = (PromenadeTo + RoadTo) / 2f;
            var paint = kit.Lit(new Color(0.95f, 0.95f, 0.92f), 0f, 0.35f);
            for (int s = 0; s < 4; s++)
            {
                var dir = Side(s);
                var along = SideAlong(s);
                for (float t = -mid + 0.3f; t < mid - 0.3f; t += 0.3f)
                    world.Box(paint, dir * mid + along * t + Vector3.up * (RoadY + 0.002f), Flat(along, 0.15f, 0.018f, 0.002f), castShadows: false);
            }

            // Promenade dressing: palms and lamps alternating, benches facing the board, planters on the corners.
            for (int s = 0; s < 4; s++)
            {
                var dir = Side(s);
                var along = SideAlong(s);
                float edge = PromenadeTo - 0.12f;
                for (float t = -6.6f; t <= 6.61f; t += 0.95f)
                {
                    var p = dir * edge + along * t + Vector3.up * PromenadeY;
                    if (Mathf.RoundToInt((t + 6.6f) / 0.95f) % 2 == 0) Palm(p, 0.55f + (float)scenery.NextDouble() * 0.15f);
                    else WorldLamp(p);
                }
                for (float t = -5.7f; t <= 5.71f; t += 1.9f)
                    Bench(dir * (PromenadeFrom + 0.18f) + along * t + Vector3.up * PromenadeY, along);
                Planter(dir * (PromenadeTo - 0.2f) + along * (PromenadeTo - 0.2f) + Vector3.up * PromenadeY, s % 3);
            }

            // Traffic both ways round the boulevard.
            float inner = PromenadeTo + 0.24f, outer = RoadTo - 0.24f;
            AddLoopTraffic(inner, 9, true, 0.75f);
            AddLoopTraffic(outer, 9, false, 0.7f);
            // People strolling the promenade, both ways.
            AddWalkers((PromenadeFrom + PromenadeTo) / 2f - 0.12f, 26, true);
            AddWalkers((PromenadeFrom + PromenadeTo) / 2f + 0.12f, 22, false);
        }

        /// <summary>Unit vector out from the board's center to side s (0 south, 1 west, 2 north, 3 east).</summary>
        static Vector3 Side(int s) => s == 0 ? Vector3.back : s == 1 ? Vector3.left : s == 2 ? Vector3.forward : Vector3.right;

        /// <summary>Unit vector along side s, a quarter turn from <see cref="Side"/> (the way that side's strips run).</summary>
        static Vector3 SideAlong(int s) => Vector3.Cross(Vector3.up, Side(s));

        /// <summary>A square ring between half-widths r0 and r1, as four non-overlapping strips.</summary>
        static void Ring(MeshData m, float r0, float r1, float y, float tile)
        {
            if (tile > 0f)
            {
                m.WorldQuad(-r1, r1, -r1, -r0, y, tile);
                m.WorldQuad(-r1, r1, r0, r1, y, tile);
                m.WorldQuad(-r1, -r0, -r0, r0, y, tile);
                m.WorldQuad(r0, r1, -r0, r0, y, tile);
                return;
            }
            // Roads: texture running along each strip (one copy across its width).
            float w = r1 - r0;
            m.Quad(-r1, r1, -r1, -r0, y, false, w);
            m.Quad(-r1, r1, r0, r1, y, false, w);
            m.Quad(-r1, -r0, -r0, r0, y, true, w);
            m.Quad(r0, r1, -r0, r0, y, true, w);
        }

        /// <summary>Paint for the boulevard traffic: the downtown colors and a black car.</summary>
        static readonly Color[] BoulevardColors = { new Color(0.9f, 0.15f, 0.15f), new Color(0.95f, 0.8f, 0.1f), new Color(0.2f, 0.45f, 0.9f), Color.white, new Color(0.15f, 0.6f, 0.3f), new Color(0.15f, 0.15f, 0.17f) };

        void AddLoopTraffic(float lane, int count, bool clockwise, float speed)
        {
            var path = new[] { new Vector3(-lane, 0f, -lane), new Vector3(-lane, 0f, lane), new Vector3(lane, 0f, lane), new Vector3(lane, 0f, -lane) };
            if (!clockwise) System.Array.Reverse(path);
            var y = Vector3.up * (RoadY + 0.003f);
            for (int n = 0; n < path.Length; n++) path[n] += y;
            for (int c = 0; c < count; c++)
            {
                var car = new GameObject("Car").transform;
                car.SetParent(root, false);
                var color = BoulevardColors[scenery.Next(BoulevardColors.Length)];
                if (library.Spawn("Vehicles", CarModels[(c + (clockwise ? 0 : 3)) % CarModels.Length], car, accent: color) == null)
                    kit.Box(car, kit.Lit(color, 0.3f, 0.7f), new Vector3(0f, 0.03f, 0f), new Vector3(0.08f, 0.05f, 0.16f));
                AddMover(car, path, speed * (0.85f + 0.3f * (float)scenery.NextDouble()), (c + (float)scenery.NextDouble() * 0.4f) / count);
            }
        }

        Mover AddMover(Transform t, Vector3[] path, float speed, float startFraction, bool loop = true)
        {
            var cumulative = new float[path.Length + 1];
            int segments = loop ? path.Length : path.Length - 1;
            for (int n = 0; n < segments; n++) cumulative[n + 1] = cumulative[n] + Vector3.Distance(path[n], path[(n + 1) % path.Length]);
            if (!loop) cumulative[path.Length] = cumulative[path.Length - 1];
            var m = new Mover
            {
                T = t, Path = path, Cumulative = cumulative, Speed = speed, Loop = loop,
                Total = cumulative[loop ? path.Length : path.Length - 1], Last = loop ? path.Length - 1 : path.Length - 2,
            };
            m.Distance = m.Total * startFraction;
            movers.Add(m);
            return m;
        }

        /// <summary>Tiny strollers: a body in a shirt color and a head, bobbing as they walk the loop.</summary>
        void AddWalkers(float lane, int count, bool clockwise)
        {
            var path = new[] { new Vector3(-lane, PromenadeY, -lane), new Vector3(-lane, PromenadeY, lane), new Vector3(lane, PromenadeY, lane), new Vector3(lane, PromenadeY, -lane) };
            if (!clockwise) System.Array.Reverse(path);
            for (int c = 0; c < count; c++)
            {
                Walker(path, 0.12f + 0.06f * (float)scenery.NextDouble(), (c + (float)scenery.NextDouble() * 0.6f) / count);
            }
        }

        /// <summary>A few people walking round the sidewalks of downtown blocks, so the city's own streets are busy too.</summary>
        void DowntownWalkers()
        {
            float h = TileW * Pad / 2f - 0.035f;
            for (int i = 1; i < Cells - 1; i++)
            for (int j = 1; j < Cells - 1; j++)
            {
                if ((i * 5 + j * 3) % 3 != 0 || (i == 4 && j == 4) || InGrandPark(i, j) || InMuseum(i, j)) continue;
                var c = Cell(i, j);
                var path = new[] { new Vector3(c.x - h, WalkTop, c.z - h), new Vector3(c.x - h, WalkTop, c.z + h), new Vector3(c.x + h, WalkTop, c.z + h), new Vector3(c.x + h, WalkTop, c.z - h) };
                if ((i + j) % 2 == 0) System.Array.Reverse(path);
                for (int n = 0; n < 2; n++)
                {
                    Walker(path, 0.06f + 0.03f * (float)scenery.NextDouble(), n * 0.5f + (float)scenery.NextDouble() * 0.2f);
                }
            }
        }

        // ---- south: boardwalk, beach, sea, pier ----

        void BuildWaterfront()
        {
            const float deckTo = 10.3f, x = 32f;
            worldDeck.WorldQuad(-x, x, -deckTo, -OuterWalkTo, PromenadeY + 0.004f, 0.4f);
            // The boardwalk's railing on the beach side, with a lamp every few posts.
            if (!RailingModel(new Vector3(-x, PromenadeY, -deckTo + 0.02f), new Vector3(x, PromenadeY, -deckTo + 0.02f), 64))
            {
                for (float t = -x; t < x; t += 0.25f)
                    world.Box(woodMat, new Vector3(t, PromenadeY + 0.03f, -deckTo + 0.02f), new Vector3(0.014f, 0.06f, 0.014f), castShadows: false);
                world.Box(copingMat, new Vector3(0f, PromenadeY + 0.06f, -deckTo + 0.02f), new Vector3(2f * x, 0.01f, 0.02f), castShadows: false);
            }
            for (float t = -x + 0.6f; t < x; t += 1.5f)
            {
                if (Mathf.Abs(t - 3.3f) < 0.6f) continue;
                if (Mathf.RoundToInt(t / 1.5f) % 2 == 0) Palm(new Vector3(t, PromenadeY, -deckTo + 0.35f), 0.6f);
                else WorldLamp(new Vector3(t, PromenadeY, -deckTo + 0.15f));
            }
            // Boardwalk kiosks: striped awnings.
            for (float t = -9f; t <= 9f; t += 4.5f)
            {
                var p = new Vector3(t + 1.2f, PromenadeY, -9.75f);
                // World.fbx's kiosks carry the same five awning colors, in this order.
                if (WorldModel("Kiosk" + Mathf.RoundToInt((t + 9f) / 4.5f), Matrix4x4.Translate(p))) continue;
                world.Box(white, p + Vector3.up * 0.06f, new Vector3(0.3f, 0.12f, 0.22f));
                world.Box(shirtMats[(int)(t + 9f) % shirtMats.Length], p + new Vector3(0f, 0.13f, -0.04f), new Vector3(0.34f, 0.02f, 0.3f), Quaternion.Euler(-12f, 0f, 0f));
            }
            AddWalkers2(new Vector3(-x, PromenadeY, -9.7f), new Vector3(x, PromenadeY, -9.7f), 30);
            // Beach: sand from the boardwalk down to a winding shoreline, then wet sand, surf, and water that deepens
            // from turquoise shallows to the blue of the open sea.
            var deck = new List<Vector3>();
            var shore = new List<Vector3>();
            var wet = new List<Vector3>();
            var shallow = new List<Vector3>();
            var mid = new List<Vector3>();
            for (float t = -x; t <= x + 0.01f; t += 0.4f)
            {
                float z = ShoreZ(t);
                deck.Add(new Vector3(t, LandY - 0.012f, -deckTo));
                shore.Add(new Vector3(t, LandY - 0.012f, z));
                wet.Add(new Vector3(t, LandY - 0.016f, z - 0.35f));
                shallow.Add(new Vector3(t, SeaY + 0.004f, z - 1.1f - Mathf.Sin(t * 0.37f) * 0.3f));
                mid.Add(new Vector3(t, SeaY + 0.002f, z - 2.8f - Mathf.Sin(t * 0.21f + 1f) * 0.6f));
            }
            worldSand.Band(deck, shore, 0.6f);
            var wetSand = new MeshData();
            wetSand.Band(shore, wet, 0.6f);
            Mesh(wetSand, "Wet Sand", kit.Lit(Color.white, 0f, 0.55f, wetSandTexture));
            var shallows = new MeshData();
            shallows.Band(Lowered(wet, SeaY + 0.004f), shallow, 0.9f);
            Mesh(shallows, "Shallows", shallowMat);
            var midWater = new MeshData();
            midWater.Band(Lowered(shallow, SeaY + 0.002f), mid, 0.9f);
            Mesh(midWater, "Mid Water", midWaterMat);
            // Two lines of surf that wash in and out over the wet sand.
            for (int n = 0; n < 2; n++)
            {
                var foam = new MeshData();
                var line = new List<Vector3>();
                // Broken into runs of foam with gaps, so it reads as surf rather than a painted line.
                for (int i = 0; i < wet.Count; i++)
                {
                    var p = wet[i];
                    line.Add(new Vector3(p.x, SeaY + 0.03f, p.z + 0.05f - n * 0.35f));
                    if (line.Count >= 4 + (i * 7 + n * 3) % 6 || i == wet.Count - 1)
                    {
                        if (line.Count > 1) foam.Strip(line, n == 0 ? 0.035f : 0.025f);
                        line.Clear();
                        i += 1 + (i + n) % 2;
                    }
                }
                var surf = Mesh(foam, "Surf", foamMat).transform;
                surf.gameObject.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                surfs.Add((surf, n * 1.7f));
            }
            // People strolling along the water's edge, following the curve.
            var stroll = new List<Vector3>();
            foreach (var p in shore) stroll.Add(p + new Vector3(0f, -0.004f, -0.12f));
            for (int c = 0; c < 26; c++)
            {
                var path = c % 2 == 0 ? stroll.ToArray() : Reversed(stroll);
                Walker(path, 0.08f + 0.05f * (float)scenery.NextDouble(), (float)scenery.NextDouble());
            }

            for (int n = 0; n < 90; n++)
            {
                float px = -x + 2f + (float)scenery.NextDouble() * (2f * x - 4f);
                float room = -deckTo - 0.5f - (ShoreZ(px) + 0.5f);
                var p = new Vector3(px, LandY - 0.012f, -deckTo - 0.5f - (float)scenery.NextDouble() * Mathf.Max(0f, room));
                if (Mathf.Abs(p.x - 3.3f) < 0.6f || room < 0.1f) continue;
                int shade = scenery.Next(shirtMats.Length);
                if (!WorldModel("Umbrella" + shade % 4, Matrix4x4.Translate(p)))
                {
                    world.Cylinder(white, p, 0.008f, 0.12f, false);
                    world.Add(ConeMesh, shirtMats[shade], Matrix4x4.TRS(p + Vector3.up * 0.12f, Quaternion.identity, new Vector3(0.16f, 0.035f, 0.16f)));
                }
                float towelYaw = (float)scenery.NextDouble() * 60f - 30f;
                world.Box(shirtMats[scenery.Next(shirtMats.Length)], p + new Vector3(0.08f, 0.002f, 0.02f), new Vector3(0.05f, 0.003f, 0.11f), towelYaw, false);
                towels.Add((p + new Vector3(0.08f, 0.0035f, 0.02f), towelYaw));
            }
            // The open sea out to the horizon, under the shallows.
            worldSea.WorldQuad(-400f, 400f, -400f, -deckTo, SeaY, 0.9f);

            // The pier with its Ferris wheel.
            const float pierX = 3.3f, pierTo = 19f;
            worldDeck.WorldQuad(pierX - 0.45f, pierX + 0.45f, -pierTo, -deckTo, PromenadeY + 0.006f, 0.4f);
            for (float z = -deckTo - 0.5f; z > -pierTo; z -= 0.8f)
                if (!WorldModel("PierBent", Matrix4x4.Translate(new Vector3(pierX, PromenadeY, z))))
                    foreach (float s in new[] { -0.4f, 0.4f })
                        world.Cylinder(woodMat, new Vector3(pierX + s, SeaY - 0.2f, z), 0.06f, PromenadeY - SeaY + 0.2f);
            foreach (float s in new[] { -0.44f, 0.44f })
                if (!RailingModel(new Vector3(pierX + s, PromenadeY + 0.005f, -deckTo), new Vector3(pierX + s, PromenadeY + 0.005f, -pierTo), 9))
                    for (float z = -deckTo; z > -pierTo; z -= 0.25f)
                        world.Box(copingMat, new Vector3(pierX + s, PromenadeY + 0.035f, z), new Vector3(0.014f, 0.06f, 0.014f), castShadows: false);
            FerrisWheel(new Vector3(pierX, PromenadeY, -17.2f), 1.5f);
            // A lighthouse at the end of a breakwater to the east.
            worldPave.WorldQuad(16f, 16.6f, -22f, -Shore, LandY - 0.01f, PaveTile);
            var lh = new Vector3(16.3f, LandY, -21.6f);
            if (!WorldModel("Lighthouse", Matrix4x4.Translate(lh)))
            {
                world.Cylinder(white, lh, 0.5f, 1.6f);
                world.Cylinder(kit.Lit(new Color(0.85f, 0.15f, 0.12f)), lh + Vector3.up * 0.5f, 0.505f, 0.3f);
                world.Cylinder(kit.Lit(new Color(0.85f, 0.15f, 0.12f)), lh + Vector3.up * 1.1f, 0.505f, 0.3f);
                world.Cylinder(darkGreenMat, lh + Vector3.up * 1.6f, 0.62f, 0.05f);
                world.Cylinder(lampGlobeMat, lh + Vector3.up * 1.65f, 0.32f, 0.22f);
                world.Add(ConeMesh, kit.Lit(new Color(0.85f, 0.15f, 0.12f)), Matrix4x4.TRS(lh + Vector3.up * 1.87f, Quaternion.identity, new Vector3(0.42f, 0.2f, 0.42f)));
            }

            // Boats crossing the bay.
            for (int n = 0; n < 6; n++)
            {
                float z = -16f - n * 4.5f, half = 60f;
                var boat = Boat(n);
                var path = new[] { new Vector3(-half, SeaY, z), new Vector3(half, SeaY, z) };
                if (n % 2 == 1) System.Array.Reverse(path);
                var m = AddMover(boat, path, 0.35f + 0.1f * n, (float)scenery.NextDouble(), false);
                m.Bob = 0.4f;
            }
        }

        /// <summary>People walking a straight stretch back and forth.</summary>
        void AddWalkers2(Vector3 a, Vector3 b, int count)
        {
            for (int c = 0; c < count; c++)
            {
                var offset = Vector3.forward * ((float)scenery.NextDouble() * 0.4f - 0.2f);
                var path = c % 2 == 0 ? new[] { a + offset, b + offset } : new[] { b + offset, a + offset };
                Walker(path, 0.1f + 0.07f * (float)scenery.NextDouble(), (float)scenery.NextDouble());
            }
        }

        /// <summary>World.fbx boat per kind: sailboats on the even ones, then a tug, a motor yacht and a ferry.</summary>
        static readonly string[] BoatModels = { "Sailboat", "Tugboat", "Sailboat", "Yacht", "Sailboat", "Ferry" };

        Transform Boat(int kind)
        {
            var boat = new GameObject("Boat").transform;
            boat.SetParent(root, false);
            var hull = kind % 3 == 0 ? white : kind % 3 == 1 ? kit.Lit(new Color(0.15f, 0.25f, 0.5f)) : kit.Lit(new Color(0.8f, 0.2f, 0.15f));
            if (library.Spawn("World", BoatModels[kind % BoatModels.Length], boat, accent: hull.color) != null) return boat;
            kit.Box(boat, hull, new Vector3(0f, 0.04f, 0f), new Vector3(0.22f, 0.08f, 0.7f));
            kit.Box(boat, hull, new Vector3(0f, 0.04f, 0.37f), new Vector3(0.15f, 0.078f, 0.1f)).transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            if (kind % 2 == 0)
            {
                // A sailing boat: mast and sail.
                kit.Cylinder(boat, woodMat, new Vector3(0f, 0.08f, 0.05f), 0.015f, 0.6f);
                kit.Box(boat, white, new Vector3(0f, 0.38f, -0.08f), new Vector3(0.006f, 0.48f, 0.26f));
            }
            else kit.Box(boat, white, new Vector3(0f, 0.12f, -0.08f), new Vector3(0.16f, 0.08f, 0.3f));
            return boat;
        }

        void FerrisWheel(Vector3 foot, float radius)
        {
            var steel = kit.Lit(new Color(0.92f, 0.92f, 0.95f), 0.4f, 0.5f);
            float hubY = radius + 0.25f;
            // World.fbx is modeled for a 1.5 radius wheel.
            float fit = radius / 1.5f;
            bool modeled = WorldModel("FerrisBase", Matrix4x4.TRS(foot, Quaternion.identity, Vector3.one * fit));
            // A-frame legs in front of and behind the wheel, which faces the board (north).
            if (!modeled)
            foreach (float s in new[] { -0.22f, 0.22f })
                foreach (float lean in new[] { -1f, 1f })
                {
                    var bottom = foot + new Vector3(lean * radius * 0.45f, 0f, s);
                    var top = foot + new Vector3(0f, hubY, s);
                    var mid = (bottom + top) / 2f;
                    world.Box(steel, mid, new Vector3(0.04f, (top - bottom).magnitude, 0.04f), Quaternion.FromToRotation(Vector3.up, top - bottom));
                }
            var wheel = new GameObject("Ferris Wheel").transform;
            wheel.SetParent(root, false);
            wheel.position = foot + Vector3.up * hubY;
            wheel.rotation = Quaternion.identity;
            var rim = kit.Lit(new Color(0.95f, 0.3f, 0.35f), 0.3f, 0.5f);
            // Spokes, rims and hub turn as one piece: the model, or baked into the wheel's own mesh (its local frame).
            var model = library.Spawn("World", "FerrisWheel", wheel);
            if (model != null) model.transform.localScale = Vector3.one * fit;
            var frame = new Batcher();
            const int spokes = 16;
            for (int n = 0; n < spokes; n++)
            {
                float a = n * 360f / spokes;
                var dir = Quaternion.Euler(0f, 0f, a) * Vector3.up;
                var next = Quaternion.Euler(0f, 0f, a + 360f / spokes) * Vector3.up;
                if (model == null)
                {
                    frame.Box(steel, Vector3.zero, new Vector3(0.015f, radius * 2f, 0.015f), Quaternion.Euler(0f, 0f, a));
                    foreach (float side in new[] { -0.15f, 0.15f })
                        frame.Box(rim, (dir + next) / 2f * radius + Vector3.forward * side, new Vector3(0.03f, (next - dir).magnitude * radius, 0.03f), Quaternion.FromToRotation(Vector3.up, next - dir));
                }
                var cabinPivot = new GameObject("Cabin").transform;
                cabinPivot.SetParent(wheel, false);
                cabinPivot.localPosition = dir * radius;
                var cabin = library.Spawn("World", "FerrisCabin", cabinPivot, accent: shirtMats[n % shirtMats.Length].color);
                if (cabin != null) cabin.transform.localScale = Vector3.one * fit;
                else
                {
                    kit.Box(cabinPivot, shirtMats[n % shirtMats.Length], new Vector3(0f, -0.1f, 0f), new Vector3(0.14f, 0.13f, 0.2f));
                    kit.Box(cabinPivot, white, new Vector3(0f, -0.025f, 0f), new Vector3(0.16f, 0.02f, 0.22f));
                }
                cabins.Add(cabinPivot);
            }
            if (model == null) frame.Box(steel, Vector3.zero, new Vector3(0.1f, 0.1f, 0.5f));
            frame.Bake(wheel, "Wheel", extraMeshes);
            foreach (Transform t in wheel)
                if (t.name.StartsWith("Wheel")) t.gameObject.isStatic = false;
            spinners.Add((wheel, 7f));
        }

        // ---- west: the station square and its line ----

        /// <summary>The station square west of the board (x0..x1 across, z -RailHalf..RailHalf).</summary>
        const float RailX0 = -OuterWalkTo - 0.3f, RailX1 = -14f, RailHalf = 2.3f;
        /// <summary>The main line's centerline, from the buffers in the square out over the river to the haze.</summary>
        readonly List<Vector3> railLine = new List<Vector3>();

        /// <summary>
        /// A compact station square: paved, with a brick station hall (arched windows, slate roof, a clock gable),
        /// a canopied platform, a siding with freight wagons and buffer stops. One main line leaves it to the north,
        /// curves away across the grass and crosses the river on a girder bridge into the distance; a train runs out
        /// along it and back.
        /// </summary>
        void BuildRailYard()
        {
            const float mainX = -11.05f, sidingX = -10.45f;
            worldPave.WorldQuad(RailX1, RailX0, -RailHalf, RailHalf, LandY - 0.004f, PaveTile);
            worldGrass.WorldQuad(-40f, RailX0, -9.05f, -RailHalf, LandY - 0.006f, LawnTile);
            worldGrass.WorldQuad(-40f, RailX0, RailHalf, 9.05f, LandY - 0.006f, LawnTile);
            worldGrass.WorldQuad(-40f, RailX1, -RailHalf, RailHalf, LandY - 0.006f, LawnTile);
            // Low hedges round the square, open where the line leaves.
            world.Box(hedgeMat, new Vector3((RailX0 + RailX1) / 2f, LandY + 0.04f, -RailHalf), new Vector3(RailX0 - RailX1, 0.08f, 0.08f));
            world.Box(hedgeMat, new Vector3(RailX1, LandY + 0.04f, 0f), new Vector3(0.08f, 0.08f, RailHalf * 2f));
            world.Box(hedgeMat, new Vector3((RailX1 + mainX - 0.35f) / 2f, LandY + 0.04f, RailHalf), new Vector3(mainX - 0.35f - RailX1, 0.08f, 0.08f));

            // The main line: straight up the square, then curving north-west over the river and away.
            var keys = new[]
            {
                new Vector3(mainX, 0f, -RailHalf + 0.2f), new Vector3(mainX, 0f, 1.5f), new Vector3(mainX - 0.4f, 0f, 5.5f),
                new Vector3(-13.5f, 0f, 9f), new Vector3(-17.5f, 0f, 11.6f), new Vector3(-21f, 0f, 14f),
                new Vector3(-28f, 0f, 19f), new Vector3(-45f, 0f, 30f), new Vector3(-80f, 0f, 52f),
            };
            for (int k = 0; k < keys.Length - 1; k++)
            {
                var p0 = keys[Mathf.Max(0, k - 1)];
                var p1 = keys[k];
                var p2 = keys[k + 1];
                var p3 = keys[Mathf.Min(keys.Length - 1, k + 2)];
                int steps = Mathf.Max(2, Mathf.CeilToInt(Vector3.Distance(p1, p2) / 0.4f));
                for (int s = 0; s < steps; s++)
                {
                    float u = s / (float)steps;
                    railLine.Add(0.5f * (2f * p1 + (p2 - p0) * u + (2f * p0 - 5f * p1 + 4f * p2 - p3) * u * u + (3f * p1 - p0 - 3f * p2 + p3) * u * u * u));
                }
            }
            railLine.Add(keys[keys.Length - 1]);
            var ballast = new List<Vector3>();
            foreach (var p in railLine) ballast.Add(new Vector3(p.x, LandY - 0.002f, p.z));
            worldGravel.Strip(ballast, 0.3f);
            Track(railLine, true);
            Track(new List<Vector3> { new Vector3(sidingX, 0f, -RailHalf + 0.2f), new Vector3(sidingX, 0f, 1.2f), new Vector3(mainX + 0.1f, 0f, 2.6f) }, false);
            worldGravel.WorldQuad(sidingX - 0.15f, sidingX + 0.15f, -RailHalf + 0.1f, 1.3f, LandY - 0.002f, 0.5f);
            foreach (float x in new[] { mainX, sidingX })
                Buffers(new Vector3(x, LandY, -RailHalf + 0.12f));

            // Freight wagons on the siding.
            for (int n = 0; n < 3; n++)
            {
                var p = new Vector3(sidingX, LandY + 0.1f, -RailHalf + 0.5f + n * 0.5f);
                if (WorldModel("Wagon" + n, Matrix4x4.Translate(new Vector3(sidingX, LandY, p.z)))) continue;
                world.Box(wagonMats[n % wagonMats.Length], p, new Vector3(0.18f, 0.15f, 0.46f));
                world.Box(roofDarkMat, p + Vector3.up * 0.085f, new Vector3(0.19f, 0.02f, 0.47f));
            }

            // The platform and its canopy along the west side of the main line.
            float px0 = mainX - 0.17f, px1 = mainX - 0.62f;
            if (!WorldModel("Platform", Matrix4x4.Translate(new Vector3((px0 + px1) / 2f, LandY, 0f))))
            {
                world.Box(copingMat, new Vector3((px0 + px1) / 2f, LandY + 0.03f, 0f), new Vector3(px0 - px1, 0.06f, 3.6f));
                world.Box(kit.Lit(new Color(0.95f, 0.8f, 0.2f)), new Vector3(px0 - 0.02f, LandY + 0.061f, 0f), new Vector3(0.015f, 0.002f, 3.6f), castShadows: false);
                var canopy = kit.Lit(new Color(0.2f, 0.42f, 0.32f), 0.3f, 0.4f);
                for (float z = -1.5f; z <= 1.51f; z += 0.5f)
                    world.Cylinder(canopy, new Vector3((px0 + px1) / 2f, LandY + 0.06f, z), 0.025f, 0.24f);
                world.Box(canopy, new Vector3((px0 + px1) / 2f, LandY + 0.31f, 0f), new Vector3(0.62f, 0.02f, 3.4f), Quaternion.Euler(0f, 0f, 6f));
            }
            // A signal beside the main line where it leaves the square (model only).
            WorldModel("Signal", Matrix4x4.Translate(new Vector3(mainX - 0.2f, LandY, 2f)));
            for (int n = 0; n < 5; n++) Bench(new Vector3((px0 + px1) / 2f - 0.05f, LandY + 0.06f, -1.2f + n * 0.6f), Vector3.forward);

            // The station hall: brick with arched windows, a slate roof and a clock gable facing the line.
            float hx = mainX - 1.35f;
            var hall = new Vector3(hx, LandY, 0f);
            if (!WorldModel("StationHall", Matrix4x4.Translate(hall)))
            {
                world.Box(brickWorldMat, hall + Vector3.up * 0.2f, new Vector3(0.9f, 0.4f, 2.6f));
                world.Box(copingMat, hall + Vector3.up * 0.41f, new Vector3(0.96f, 0.025f, 2.66f));
                var slate = kit.Lit(new Color(0.36f, 0.4f, 0.47f), 0f, 0.3f);
                foreach (float s in new[] { -1f, 1f })
                    world.Box(slate, hall + new Vector3(s * 0.24f, 0.52f, 0f), new Vector3(0.56f, 0.025f, 2.7f), Quaternion.Euler(0f, 0f, -s * 25f));
                world.Box(slate, hall + Vector3.up * 0.635f, new Vector3(0.04f, 0.03f, 2.7f));
                var glass = kit.Lit(new Color(0.22f, 0.3f, 0.4f), 0.4f, 0.8f);
                foreach (float s in new[] { -1f, 1f })
                    for (float z = -1.05f; z <= 1.06f; z += 0.35f)
                    {
                        world.Box(glass, hall + new Vector3(s * 0.452f, 0.19f, z), new Vector3(0.006f, 0.17f, 0.14f), castShadows: false);
                        world.Ball(glass, hall + new Vector3(s * 0.452f, 0.275f, z), new Vector3(0.006f, 0.14f, 0.14f), false);
                        world.Box(copingMat, hall + new Vector3(s * 0.455f, 0.1f, z), new Vector3(0.01f, 0.012f, 0.17f), castShadows: false);
                    }
                // The clock gable over the middle of the platform side.
                var gable = hall + new Vector3(0.42f, 0f, 0f);
                world.Box(brickWorldMat, gable + Vector3.up * 0.55f, new Vector3(0.12f, 0.3f, 0.5f));
                world.Box(slate, gable + new Vector3(0f, 0.74f, -0.13f), new Vector3(0.14f, 0.02f, 0.3f), Quaternion.Euler(30f, 0f, 0f));
                world.Box(slate, gable + new Vector3(0f, 0.74f, 0.13f), new Vector3(0.14f, 0.02f, 0.3f), Quaternion.Euler(-30f, 0f, 0f));
                world.Add(BoxMesh, white, Matrix4x4.TRS(gable + new Vector3(0.065f, 0.56f, 0f), Quaternion.Euler(0f, 0f, 90f), new Vector3(0.22f, 0.006f, 0.22f)));
                world.Box(BlackMat, gable + new Vector3(0.07f, 0.6f, 0f), new Vector3(0.004f, 0.08f, 0.012f), castShadows: false);
                world.Box(BlackMat, gable + new Vector3(0.07f, 0.56f, 0.03f), new Vector3(0.004f, 0.012f, 0.06f), castShadows: false);
            }

            // The girder bridge where the line crosses the river.
            for (int k = 1; k < railLine.Count; k++)
            {
                var a = railLine[k - 1];
                var b = railLine[k];
                float river = 13.5f + Mathf.Sin(a.x * 0.35f) * 1.2f + Mathf.Sin(a.x * 0.11f) * 0.8f;
                if (Mathf.Abs(a.z - river) > 1.1f) continue;
                var mid = (a + b) / 2f;
                float yaw = Mathf.Atan2(b.x - a.x, b.z - a.z) * Mathf.Rad2Deg;
                var rot = Quaternion.Euler(0f, yaw, 0f);
                float len = Vector3.Distance(a, b) + 0.02f;
                // World.fbx's span is 0.4 long, stretched to each segment.
                if (WorldModel("GirderSpan", Matrix4x4.TRS(mid + Vector3.up * LandY, rot, new Vector3(1f, 1f, len / 0.4f))))
                {
                    if (k % 2 == 0) WorldModel("BridgePier", Matrix4x4.TRS(mid + Vector3.up * LandY, rot, Vector3.one));
                    continue;
                }
                world.Box(SteelMat, mid + Vector3.up * (LandY + 0.03f), new Vector3(0.36f, 0.04f, len), rot);
                foreach (float s in new[] { -1f, 1f })
                {
                    world.Box(SteelMat, mid + rot * new Vector3(s * 0.19f, LandY + 0.12f, 0f), new Vector3(0.025f, 0.2f, len), rot);
                    world.Box(SteelMat, mid + rot * new Vector3(s * 0.19f, LandY + 0.22f, 0f), new Vector3(0.04f, 0.025f, len), rot);
                }
                if (k % 2 == 0) world.Box(copingMat, mid + Vector3.up * (LandY - 0.05f), new Vector3(0.3f, 0.1f, 0.12f), rot);
            }

            // The train: a locomotive and four coaches, out along the line to the haze and back into the square.
            var train = new GameObject("Train").transform;
            train.SetParent(root, false);
            bool modeled = library.Spawn("World", "Loco", train) != null;
            var coach = kit.Lit(new Color(0.85f, 0.85f, 0.88f), 0.3f, 0.5f);
            var stripe = kit.Lit(new Color(0.85f, 0.2f, 0.15f), 0.2f, 0.5f);
            if (!modeled)
            {
                kit.Box(train, stripe, new Vector3(0f, 0.11f, -0.25f), new Vector3(0.19f, 0.17f, 0.5f));
                kit.Box(train, coach, new Vector3(0f, 0.13f, 0.02f), new Vector3(0.18f, 0.13f, 0.06f)).transform.localRotation = Quaternion.Euler(-30f, 0f, 0f);
                kit.Box(train, windowMat, new Vector3(0f, 0.16f, -0.02f), new Vector3(0.17f, 0.05f, 0.03f));
            }
            for (int n = 0; n < 4; n++)
            {
                float z = -0.8f - n * 0.56f;
                if (modeled)
                {
                    // Each coach is its own child of the train, which the mover drives as one.
                    var car = new GameObject("Coach").transform;
                    car.SetParent(train, false);
                    car.localPosition = new Vector3(0f, 0f, z);
                    library.Spawn("World", "Coach", car);
                    continue;
                }
                kit.Box(train, coach, new Vector3(0f, 0.11f, z), new Vector3(0.18f, 0.16f, 0.52f));
                kit.Box(train, stripe, new Vector3(0f, 0.09f, z), new Vector3(0.185f, 0.025f, 0.52f));
                kit.Box(train, windowMat, new Vector3(0f, 0.14f, z), new Vector3(0.185f, 0.04f, 0.46f));
            }
            var line = new List<Vector3>();
            int start = 0;
            while (start < railLine.Count - 1 && railLine[start].z < 1.5f) start++;
            for (int k = start; k < railLine.Count; k++) line.Add(railLine[k] + Vector3.up * (railLine[k].z > 9.5f && Mathf.Abs(railLine[k].z - (13.5f + Mathf.Sin(railLine[k].x * 0.35f) * 1.2f + Mathf.Sin(railLine[k].x * 0.11f) * 0.8f)) < 1.1f ? LandY + 0.05f : LandY + 0.002f));
            var mover = AddMover(train, line.ToArray(), 1.1f, 0f, false);
            mover.ShuttlePause = 3f;
        }

        /// <summary>Rails on sleepers along a polyline (or only the curve between its points for the siding's points).</summary>
        void Track(List<Vector3> pts, bool main)
        {
            var rail = kit.Lit(new Color(0.5f, 0.48f, 0.46f), 0.7f, 0.5f);
            var tie = kit.Lit(new Color(0.35f, 0.27f, 0.2f), 0f, 0.1f);
            for (int k = 1; k < pts.Count; k++)
            {
                var a = pts[k - 1];
                var b = pts[k];
                var dir = b - a;
                float len = dir.magnitude;
                if (len < 1e-4f) continue;
                var rot = Quaternion.LookRotation(dir / len);
                var mid = (a + b) / 2f;
                foreach (float s in new[] { -0.06f, 0.06f })
                    world.Box(rail, mid + rot * new Vector3(s, 0f, 0f) + Vector3.up * (LandY + 0.012f), new Vector3(0.012f, 0.012f, len + 0.01f), rot, false);
                for (float t = 0f; t < len; t += 0.09f)
                    world.Box(tie, a + dir * (t / len) + Vector3.up * (LandY + 0.003f), new Vector3(0.2f, 0.008f, 0.03f), rot, false);
            }
        }

        void Buffers(Vector3 p)
        {
            if (WorldModel("Buffers", Matrix4x4.Translate(p))) return;
            var red = kit.Lit(new Color(0.8f, 0.15f, 0.12f), 0.2f, 0.5f);
            world.Box(red, p + new Vector3(0f, 0.07f, 0f), new Vector3(0.24f, 0.08f, 0.06f));
            foreach (float s in new[] { -0.07f, 0.07f })
                world.Cylinder(SteelMat, p + new Vector3(s, 0f, 0.02f), 0.04f, 0.07f);
        }

        /// <summary>Is a point on the main line's way (kept clear of park trees)?</summary>
        bool NearRail(Vector3 p)
        {
            for (int k = 0; k < railLine.Count; k += 2)
            {
                float dx = p.x - railLine[k].x, dz = p.z - railLine[k].z;
                if (dx * dx + dz * dz < 0.7f * 0.7f) return true;
            }
            return false;
        }

        Material SteelMat => kit.Lit(new Color(0.3f, 0.32f, 0.36f), 0.6f, 0.45f);
        Material BlackMat => kit.Lit(new Color(0.08f, 0.08f, 0.09f), 0.2f, 0.4f);

        // ---- north: riverside park ----

        void BuildPark()
        {
            const float z0 = OuterWalkTo, z1 = 40f, x = 40f;
            worldGrass.WorldQuad(-x, x, z0, z1, LandY - 0.004f, LawnTile);
            // A river winding across, with stone banks.
            var river = new List<Vector3>();
            for (float t = -x; t <= x; t += 0.5f)
                river.Add(new Vector3(t, LandY + 0.002f, 13.5f + Mathf.Sin(t * 0.35f) * 1.2f + Mathf.Sin(t * 0.11f) * 0.8f));
            var banks = new MeshData();
            banks.Strip(river, 1.5f);
            Mesh(banks, "River Banks", copingMat);
            var water = new List<Vector3>();
            foreach (var p in river) water.Add(p + Vector3.up * 0.003f);
            worldWater.Strip(water, 1.3f);
            // Two arched footbridges.
            foreach (float bx in new[] { -4f, 5.5f })
            {
                float bz = 13.5f + Mathf.Sin(bx * 0.35f) * 1.2f + Mathf.Sin(bx * 0.11f) * 0.8f;
                if (WorldModel("Footbridge", Matrix4x4.Translate(new Vector3(bx, LandY, bz)))) continue;
                for (int n = 0; n < 8; n++)
                {
                    float t = (n + 0.5f) / 8f, y = Mathf.Sin(t * Mathf.PI) * 0.18f;
                    world.Box(copingMat, new Vector3(bx, LandY + y + 0.02f, bz - 1f + t * 2f), new Vector3(0.4f, 0.04f, 0.27f), Quaternion.Euler(-Mathf.Cos(t * Mathf.PI) * 18f, 0f, 0f));
                }
            }
            // Paths, a bandstand, a pond, benches and plenty of trees.
            var path = new List<Vector3>();
            for (float t = -x; t <= x; t += 0.5f) path.Add(new Vector3(t, LandY + 0.001f, 10.6f + Mathf.Sin(t * 0.5f) * 0.3f));
            pathTop.Strip(path, 0.3f);
            var stand = new Vector3(-8f, LandY, 11.3f);
            if (!WorldModel("Bandstand", Matrix4x4.Translate(stand)))
            {
                world.Cylinder(copingMat, stand, 1.1f, 0.08f);
                for (int n = 0; n < 8; n++)
                {
                    float a = n * Mathf.PI / 4f;
                    world.Cylinder(white, stand + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.48f + Vector3.up * 0.08f, 0.03f, 0.35f);
                }
                world.Add(ConeMesh, kit.Lit(new Color(0.2f, 0.55f, 0.45f), 0.3f, 0.4f), Matrix4x4.TRS(stand + Vector3.up * 0.43f, Quaternion.identity, new Vector3(1.25f, 0.35f, 1.25f)));
            }
            worldWater.Disc(new Vector3(9f, LandY + 0.004f, 11.4f), 1.1f, 0.6f, 24, 15f);
            for (int n = 0; n < 14; n++) Bench(new Vector3(-14f + n * 2.1f, LandY, 10.25f), Vector3.right);
            // Trees: real ones near the board, simple lollipops further back.
            for (int n = 0; n < 34; n++)
            {
                var p = new Vector3(-16f + (float)scenery.NextDouble() * 32f, LandY, 9.6f + (float)scenery.NextDouble() * 2.4f);
                if (Mathf.Abs(p.x + 8f) < 0.9f || Mathf.Abs(p.z - 10.6f) < 0.25f) continue;
                float size = 0.45f + (float)scenery.NextDouble() * 0.25f;
                if (!ArenaClearing(p)) Tree(p, size, 0.6f);
            }
            // Groves of baked trees between the path and the river and along the far bank.
            for (int g = 0; g < 26; g++)
            {
                var center = new Vector3(-30f + g * 2.4f + (float)scenery.NextDouble(), LandY, g % 2 == 0 ? 11.6f : 16.2f + (float)scenery.NextDouble() * 1.5f);
                float riverZ = 13.5f + Mathf.Sin(center.x * 0.35f) * 1.2f + Mathf.Sin(center.x * 0.11f) * 0.8f;
                for (int n = 0; n < 7; n++)
                {
                    var p = center + new Vector3((float)scenery.NextDouble() * 1.6f - 0.8f, 0f, (float)scenery.NextDouble() * 1.2f - 0.6f);
                    if (Mathf.Abs(p.z - riverZ) < 1f || Mathf.Abs(p.z - 10.6f) < 0.3f || p.z < 9.4f) continue;
                    FarTree(p, 0.5f + (float)scenery.NextDouble() * 0.45f);
                }
            }
            for (int n = 0; n < 260; n++)
            {
                var p = new Vector3(-x + (float)scenery.NextDouble() * 2f * x, LandY, 15.5f + (float)scenery.NextDouble() * 22f);
                FarTree(p, 0.6f + (float)scenery.NextDouble() * 0.6f);
            }
            AddWalkers2(new Vector3(-20f, LandY, 10.6f), new Vector3(20f, LandY, 10.6f), 24);
        }

        // ---- east: palm avenue and midtown ----

        void BuildMidtown()
        {
            const float z = 9.05f;
            // A divided avenue with palms down the median.
            float a0 = OuterWalkTo, a1 = a0 + 1.4f;
            worldRoad.Quad(a0, a0 + 0.6f, -z, z, RoadY, true, 0.6f);
            worldRoad.Quad(a1 - 0.6f, a1, -z, z, RoadY, true, 0.6f);
            worldGrass.WorldQuad(a0 + 0.6f, a1 - 0.6f, -z, z, PromenadeY, LawnTile);
            for (float t = -z + 0.5f; t < z; t += 1.1f) Palm(new Vector3((a0 + a1) / 2f, PromenadeY, t), 0.6f);
            var north = new[] { new Vector3(a0 + 0.15f, RoadY + 0.003f, -z - 3f), new Vector3(a0 + 0.15f, RoadY + 0.003f, z + 3f) };
            var south = new[] { new Vector3(a1 - 0.15f, RoadY + 0.003f, z + 3f), new Vector3(a1 - 0.15f, RoadY + 0.003f, -z - 3f) };
            for (int c = 0; c < 5; c++)
            {
                foreach (var lane in new[] { north, south })
                {
                    var car = new GameObject("Car").transform;
                    car.SetParent(root, false);
                    if (library.Spawn("Vehicles", CarModels[(c * 3 + (lane == north ? 1 : 0)) % CarModels.Length], car, accent: shirtMats[scenery.Next(shirtMats.Length)].color) == null)
                        kit.Box(car, kit.Lit(Color.white), new Vector3(0f, 0.03f, 0f), new Vector3(0.08f, 0.05f, 0.16f));
                    AddMover(car, lane, 0.8f, c / 5f + (float)scenery.NextDouble() * 0.1f, false);
                }
            }
            // Midtown blocks: sidewalks with mid-rise buildings, streets between them.
            float b0 = a1 + 0.1f;
            worldRoad.Quad(b0 - 0.1f, 40f, -z, z, RoadY - 0.001f, true, 0.6f);
            for (float bx = b0; bx < 30f; bx += 2.4f)
                for (float bz = -8.4f; bz < 8.4f; bz += 2.4f)
                {
                    worldPave.WorldQuad(bx, bx + 2f, bz, bz + 2f, PromenadeY, PaveTile);
                    world.Box(curbMat, new Vector3(bx + 1f, (PromenadeY + RoadY) / 2f, bz + 1f), new Vector3(2f, PromenadeY - RoadY, 2f), castShadows: false);
                    int count = 1 + scenery.Next(3);
                    for (int n = 0; n < count; n++)
                    {
                        float w = 0.7f + (float)scenery.NextDouble() * 0.6f, d = 0.7f + (float)scenery.NextDouble() * 0.6f;
                        float h = 0.6f + (float)scenery.NextDouble() * (bx < 16f ? 1.4f : 3f);
                        var p = new Vector3(bx + 0.15f + w / 2f + (count > 1 ? n * (1.7f - w) / (count - 1) : 0.45f), PromenadeY, bz + 0.15f + d / 2f + (float)scenery.NextDouble() * (1.7f - d));
                        Building(p, w, d, h, scenery.Next(TowerTones.Length), bx < 16f, true);
                    }
                }
        }

        /// <summary>
        /// A plain building block with a roof cap and rooftop box (midtown and the skyline ring). Detailed ones (midtown)
        /// get World.fbx's shop-front base and cornice cap stretched to the footprint, and rooftop plant at true size.
        /// </summary>
        void Building(Vector3 foot, float w, float d, float h, int tone, bool shadows, bool detailed = false)
        {
            // About 6 x 10 windows per unit of wall; sizes are rounded so similar buildings share a material.
            var (tint, metallic, smoothness) = TowerTones[tone];
            var facade = kit.Lit(tint, metallic, smoothness, worldFacade, new Vector2(Mathf.Max(0.5f, Mathf.Round(w * 2f) / 2f), Mathf.Max(0.5f, Mathf.Round(h * 2f) / 2f)));
            world.Add(BoxMesh, facade, Matrix4x4.TRS(foot + Vector3.up * (h / 2f), Quaternion.identity, new Vector3(w, h, d)), shadows);
            // Variants from the position, not the seeded sequence, so the layout stays the same.
            int pick = Mathf.Abs(Mathf.RoundToInt(foot.x * 73f + foot.z * 31f));
            var stretch = new Vector3(w, 1f, d);
            if (detailed && WorldModel("MidCap" + pick % 2, Matrix4x4.TRS(foot + Vector3.up * h, Quaternion.identity, stretch), shadows))
            {
                WorldModel("MidBase", Matrix4x4.TRS(foot, Quaternion.identity, stretch), false);
                if (h > 0.9f) WorldModel("MidGear" + pick % 3, Matrix4x4.TRS(foot + Vector3.up * h, Quaternion.Euler(0f, pick % 4 * 90f, 0f), Vector3.one), shadows);
                return;
            }
            // The skyline's roofs: World.fbx's parapet roof (with rooftop plant on the taller ones), stretched to the block.
            if (WorldModel(h > 1f ? "FarRoof1" : "FarRoof0", Matrix4x4.TRS(foot + Vector3.up * h, Quaternion.identity, stretch), false)) return;
            world.Box(roofDarkMat, foot + Vector3.up * (h + 0.01f), new Vector3(w * 1.02f, 0.02f, d * 1.02f), castShadows: false);
            if (h > 1f) world.Box(roofDarkMat, foot + new Vector3(w * 0.15f, h + 0.06f, 0f), new Vector3(w * 0.3f, 0.1f, d * 0.3f), castShadows: false);
        }

        // ---- background ----

        void BuildHorizon()
        {
            // The land everywhere that isn't sea.
            var land = new MeshData();
            land.WorldQuad(-400f, 400f, -10.3f, 400f, LandY - 0.02f, 3f);
            Mesh(land, "Land", kit.Lit(new Color(0.37f, 0.52f, 0.31f), 0f, 0.05f));
            // A ring of towers (none out over the sea), hazier the further out.
            for (int n = 0; n < 150; n++)
            {
                float a = (float)scenery.NextDouble() * Mathf.PI * 2f;
                float r = 30f + (float)scenery.NextDouble() * 32f;
                var p = new Vector3(Mathf.Cos(a) * r, LandY, Mathf.Sin(a) * r);
                if (p.z < -14f) continue;
                if (p.x < -14f && Mathf.Abs(p.z) < 10f && r < 34f) continue;
                float h = 1.5f + Mathf.Pow((float)scenery.NextDouble(), 2.5f) * 9f;
                float w = 1.4f + (float)scenery.NextDouble() * 1.8f, d = w * (0.7f + (float)scenery.NextDouble() * 0.6f);
                int tone = scenery.Next(TowerTones.Length);
                Building(p, w, d, h, tone, false);
                // Taller ones step back once or twice, like the downtown towers.
                if (h > 4f) Building(p + Vector3.up * h, w * 0.7f, d * 0.7f, h * 0.35f, tone, false);
                if (h > 7f) Building(p + Vector3.up * h * 1.35f, w * 0.42f, d * 0.42f, h * 0.2f, tone, false);
            }
            // Hills beyond, and islands out to sea.
            var hill = kit.Lit(new Color(0.38f, 0.54f, 0.34f), 0f, 0.05f);
            for (int n = 0; n < 14; n++)
            {
                float a = Mathf.Lerp(-10f, 190f, n / 13f) * Mathf.Deg2Rad;
                float r = 95f + (float)scenery.NextDouble() * 40f;
                world.Ball(hill, new Vector3(Mathf.Cos(a) * r, -3f, Mathf.Sin(a) * r), new Vector3(60f + (float)scenery.NextDouble() * 40f, 22f + (float)scenery.NextDouble() * 18f, 40f), false);
            }
            foreach (var (ix, iz, s) in new[] { (-40f, -90f, 1f), (55f, -120f, 1.4f), (-90f, -150f, 1.8f) })
            {
                world.Ball(hill, new Vector3(ix, -2f, iz), new Vector3(30f * s, 9f * s, 16f * s), false);
                worldSand.Disc(new Vector3(ix, SeaY + 0.01f, iz), 16f * s, 8.5f * s, 24);
            }
        }

        /// <summary>A distant tree: a <see cref="TreeKit"/> tree baked into the world meshes (it does not sway).</summary>
        /// <summary>
        /// The colosseum's ground (<see cref="Arena"/>) and its avenue from the promenade: kept clear of park trees.
        /// Callers still draw their random numbers first, so the rest of the scenery stays where it was.
        /// </summary>
        bool ArenaClearing(Vector3 p)
        {
            if (NearRail(p)) return true;
            var d = p - Arena.Center;
            d.y = 0f;
            return d.magnitude < 5.4f || (Mathf.Abs(p.x) < 1.4f && p.z > OuterWalkTo && p.z < Arena.Center.z);
        }

        void FarTree(Vector3 p, float h)
        {
            if (ArenaClearing(p)) return;
            int kind = TreeKind(p);
            var mats = TreeMaterials(kind);
            var m = Matrix4x4.TRS(p, Quaternion.Euler(0f, (p.x * 131f + p.z * 71f) % 360f, 0f), Vector3.one * (h / 0.2f));
            world.Add(TreeKit.Get(kind), mats[0], m, false, 0);
            world.Add(TreeKit.Get(kind), mats[1], m, true, 1);
        }

        /// <summary>Meshes and resolved materials of each World.fbx group (null when missing), read once for baking.</summary>
        readonly Dictionary<string, (Mesh mesh, Material[] mats, Matrix4x4 local)[]> worldParts = new Dictionary<string, (Mesh, Material[], Matrix4x4)[]>();

        /// <summary>Bakes World.fbx's <paramref name="group"/> into the static world at <paramref name="m"/>; false when the model is missing.</summary>
        bool WorldModel(string group, Matrix4x4 m, bool castShadows = true)
        {
            if (!worldParts.TryGetValue(group, out var parts))
            {
                var holder = new GameObject(group).transform;
                if (library.Spawn("World", group, holder) is GameObject model)
                {
                    var list = new List<(Mesh, Material[], Matrix4x4)>();
                    foreach (var f in model.GetComponentsInChildren<MeshFilter>())
                        list.Add((f.sharedMesh, f.GetComponent<Renderer>().sharedMaterials, f.transform.localToWorldMatrix));
                    parts = list.ToArray();
                }
                Destroy(holder.gameObject);
                worldParts[group] = parts;
            }
            if (parts == null) return false;
            foreach (var (mesh, mats, local) in parts)
                for (int i = 0; i < mats.Length && i < mesh.subMeshCount; i++)
                    world.Add(mesh, mats[i], m * local, castShadows, i);
            return true;
        }

        /// <summary>World.fbx's 1 unit Railing laid in <paramref name="sections"/> equal sections from a to b; false when the model is missing.</summary>
        bool RailingModel(Vector3 a, Vector3 b, int sections)
        {
            var step = (b - a) / sections;
            var turn = Matrix4x4.TRS(Vector3.zero, Quaternion.FromToRotation(Vector3.right, step), new Vector3(step.magnitude, 1f, 1f));
            for (int i = 0; i < sections; i++)
                if (!WorldModel("Railing", Matrix4x4.Translate(a + step * i) * turn, false)) return false;
            return true;
        }

        /// <summary>The palms' bark and frond materials, shared by every palm (made with the first one).</summary>
        Material[] palmMats;

        /// <summary>A palm: a leaning trunk in segments and a crown of drooping fronds that sways.</summary>
        void Palm(Vector3 p, float h)
        {
            // One renderer: the shared TreeKit palm, leaning its own way.
            var palm = new GameObject("Palm").transform;
            palm.SetParent(root, false);
            palm.position = p;
            float yaw = (float)scenery.NextDouble() * 360f;
            float lean = (float)scenery.NextDouble() * 6f - 3f;
            var turn = Quaternion.Euler(0f, yaw, 0f);
            palm.rotation = turn;
            palm.localScale = Vector3.one * h;
            if (library.Spawn("World", "Palm", palm) != null)
            {
                swaying.Add((palm, Phase(p) + lean, 1.4f, turn));
                return;
            }
            palm.gameObject.AddComponent<MeshFilter>().sharedMesh = TreeKit.Palm();
            var r = palm.gameObject.AddComponent<MeshRenderer>();
            palmMats ??= new[] { kit.Lit(new Color(0.55f, 0.45f, 0.33f), 0f, 0.1f), kit.Lit(new Color(0.22f, 0.55f, 0.2f), 0f, 0.2f) };
            r.sharedMaterials = palmMats;
            swaying.Add((palm, Phase(p) + lean, 1.4f, turn));
        }

        void WorldLamp(Vector3 p)
        {
            if (WorldModel("WorldLamp", Matrix4x4.Translate(p), false)) return;
            world.Cylinder(darkGreenMat, p, 0.025f, 0.32f, false);
            world.Box(darkGreenMat, p + new Vector3(0f, 0.32f, 0f), new Vector3(0.12f, 0.012f, 0.02f), castShadows: false);
            foreach (float s in new[] { -0.055f, 0.055f })
                world.Ball(lampGlobeMat, p + new Vector3(s, 0.3f, 0f), Vector3.one * 0.04f, false);
        }

        /// <summary>A blimp in the game's colors circling the city slowly, high above the skyline.</summary>
        void BuildBlimp()
        {
            blimp = new GameObject("Blimp").transform;
            blimp.SetParent(root, false);
            if (library.Spawn("World", "Blimp", blimp) != null) return;
            var body = kit.Lit(new Color(0.95f, 0.82f, 0.25f), 0.2f, 0.6f);
            var red = kit.Lit(new Color(0.85f, 0.15f, 0.12f), 0.1f, 0.5f);
            kit.Ball(blimp, body, Vector3.zero, new Vector3(0.7f, 0.7f, 2.2f));
            kit.Box(blimp, red, new Vector3(0f, 0f, 0f), new Vector3(0.71f, 0.16f, 1.3f));
            kit.Box(blimp, white, new Vector3(0f, -0.4f, 0.1f), new Vector3(0.2f, 0.12f, 0.45f));
            foreach (var (rot, off) in new[] { (0f, Vector3.up), (90f, Vector3.right), (180f, Vector3.down), (270f, Vector3.left) })
            {
                var fin = kit.Box(blimp, red, off * 0.3f + Vector3.back * 0.95f, new Vector3(0.03f, 0.35f, 0.4f));
                fin.transform.localRotation = Quaternion.Euler(0f, 0f, rot);
            }
        }

        /// <summary>
        /// The shoreline: mostly around <see cref="Shore"/>, with a sandy point to the east and a cove to the west,
        /// so the water's edge never runs ruler straight.
        /// </summary>
        static float ShoreZ(float x) =>
            -Shore + 0.45f * Mathf.Sin(x * 0.23f) + 0.3f * Mathf.Sin(x * 0.61f + 1.3f)
            + 1.1f * Mathf.Exp(-Mathf.Pow((x + 12f) / 3.5f, 2f)) - 0.9f * Mathf.Exp(-Mathf.Pow((x - 9f) / 4f, 2f));

        static List<Vector3> Lowered(List<Vector3> points, float y)
        {
            var copy = new List<Vector3>(points.Count);
            foreach (var p in points) copy.Add(new Vector3(p.x, y, p.z));
            return copy;
        }

        static Vector3[] Reversed(List<Vector3> points)
        {
            var copy = points.ToArray();
            System.Array.Reverse(copy);
            return copy;
        }

        /// <summary>A copy of the animated water in another tint (destroyed with the city, drifted with the original).</summary>
        Material WaterTint(Color tint)
        {
            var m = new Material(library.Water) { color = tint };
            extraMaterials.Add(m);
            return m;
        }

        void AnimateWorld()
        {
            float dt = Time.deltaTime, time = Time.time;
            var drift = library.Water.mainTextureOffset;
            seaMat.mainTextureOffset = drift;
            midWaterMat.mainTextureOffset = drift;
            shallowMat.mainTextureOffset = drift;
            foreach (var (surf, phase) in surfs)
                if (surf != null) surf.localPosition = new Vector3(0f, 0f, Mathf.Sin(time * 0.9f + phase) * 0.12f);
            for (int n = 0; n < movers.Count; n++)
            {
                var m = movers[n];
                float total = m.Total;
                if (m.ShuttlePause > 0f)
                {
                    if (m.Wait > 0f) m.Wait -= dt;
                    else
                    {
                        m.Distance += m.Direction * m.Speed * dt;
                        if (m.Distance >= total || m.Distance <= 0f)
                        {
                            m.Distance = Mathf.Clamp(m.Distance, 0f, total);
                            m.Direction = -m.Direction;
                            m.Wait = m.ShuttlePause;
                        }
                    }
                }
                else
                {
                    m.Distance += m.Speed * dt;
                    if (m.Distance > total) m.Distance = m.Loop ? m.Distance % total : 0f;
                }
                int seg = m.Segment = PathSegment(m.Cumulative, m.Last, m.Distance, m.Segment);
                var from = m.Path[seg];
                var to = m.Path[(seg + 1) % m.Path.Length];
                float t = Mathf.InverseLerp(m.Cumulative[seg], m.Cumulative[seg + 1], m.Distance);
                var p = Vector3.Lerp(from, to, t);
                if (m.Bob > 0f) p.y += Mathf.Abs(Mathf.Sin((m.Distance * 40f) + m.Speed * 10f)) * 0.006f * m.Bob;
                m.Position = p;
                m.Heading = to - from;
                if (m.T != null) m.T.SetPositionAndRotation(p, Quaternion.LookRotation(m.Heading));
            }
            foreach (var (t, speed) in spinners)
                if (t != null) t.Rotate(Vector3.forward, speed * dt, Space.Self);
            foreach (var cabin in cabins)
                if (cabin != null) cabin.rotation = Quaternion.identity;
            if (blimp != null)
            {
                float a = time * 0.025f;
                var pos = new Vector3(Mathf.Cos(a) * 16f, 7.5f + Mathf.Sin(time * 0.3f) * 0.2f, Mathf.Sin(a) * 16f);
                var ahead = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a));
                blimp.SetPositionAndRotation(pos, Quaternion.LookRotation(ahead) * Quaternion.Euler(0f, 0f, Mathf.Sin(time * 0.5f) * 2f));
            }
        }

        // ---- meshes and textures ----

        static Mesh coneMesh, boxMesh;

        static Mesh BoxMesh
        {
            get
            {
                if (boxMesh != null) return boxMesh;
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                boxMesh = go.GetComponent<MeshFilter>().sharedMesh;
                Destroy(go);
                return boxMesh;
            }
        }

        /// <summary>A unit cone (base radius 0.5 at y = 0, tip at y = 1), for umbrellas and roofs.</summary>
        static Mesh ConeMesh
        {
            get
            {
                if (coneMesh != null) return coneMesh;
                const int n = 16;
                var v = new List<Vector3> { new Vector3(0f, 1f, 0f), Vector3.zero };
                var tris = new List<int>();
                for (int i = 0; i < n; i++)
                {
                    float a = i * Mathf.PI * 2f / n;
                    v.Add(new Vector3(Mathf.Cos(a) * 0.5f, 0f, Mathf.Sin(a) * 0.5f));
                }
                for (int i = 0; i < n; i++)
                {
                    int a = 2 + i, b = 2 + (i + 1) % n;
                    tris.AddRange(new[] { 0, b, a, 1, a, b });
                }
                coneMesh = new Mesh { name = "Cone", hideFlags = HideFlags.HideAndDontSave };
                coneMesh.SetVertices(v);
                coneMesh.SetTriangles(tris, 0);
                coneMesh.SetUVs(0, new List<Vector2>(new Vector2[v.Count]));
                coneMesh.RecalculateNormals();
                coneMesh.RecalculateBounds();
                return coneMesh;
            }
        }

        /// <summary>A window grid for the outer buildings: one unit-sized face carries 6 x 10 windows.</summary>
        static Texture2D WorldFacade()
        {
            const int W = 96, H = 160;
            var t = new Texture2D(W, H, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, anisoLevel = 4, name = "World Facade" };
            var px = new Color[W * H];
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                int cx = x % 16, cy = y % 16;
                bool window = cx >= 3 && cx <= 12 && cy >= 4 && cy <= 12;
                float lit = Mathf.PerlinNoise(x / 16 * 0.9f, y / 16 * 0.9f);
                px[y * W + x] = window ? Color.Lerp(new Color(0.25f, 0.33f, 0.45f), new Color(0.62f, 0.72f, 0.82f), lit) : Color.white;
            }
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }
    }
}
