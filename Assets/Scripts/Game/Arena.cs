using System.Collections.Generic;
using UnityEngine;

namespace Monopoly.Game
{
    /// <summary>
    /// The colosseum where players roll for turn order (Monopoly Plus does it in a rooftop arena): a white marble
    /// Greek colosseum in the park north of the board, on a stepped podium, with two storeys of columned arcades round
    /// the outside, three tiers of seats inside, flags in the players' colors along the top, burning braziers, a
    /// sand ring and a lawn floor inlaid with a gold $ mosaic. Each player's piece stands on a fluted pedestal in a
    /// row along the north side; the dice are thrown into the middle. Static stone is baked with <see cref="Batcher"/>.
    /// </summary>
    public sealed class Arena
    {
        /// <summary>The middle of the arena floor (on the ground; the floor itself is raised to <see cref="FloorY"/>).</summary>
        public static readonly Vector3 Center = new Vector3(0f, 0f, 24f);
        public const float FloorY = 0.3f;
        const float FloorRadius = 2.5f, OuterRadius = 4.2f, WallTop = 1.55f, PedestalHeight = 0.36f;

        /// <summary>Pieces line up along +X, so (as on the board) "inward" from them is toward the arena's middle (-Z).</summary>
        public static readonly Vector3 Right = Vector3.right;

        readonly ModelKit kit;
        readonly Transform root;
        readonly List<(Transform flame, float phase)> flames = new List<(Transform, float)>();
        readonly List<(Transform flag, float phase, float yaw)> flags = new List<(Transform, float, float)>();
        readonly List<Mesh> meshes = new List<Mesh>();
        int players;

        /// <summary>The city's Blender models (Colosseum.fbx), or null to build the colosseum from boxes.</summary>
        readonly CityModels library;

        public Arena(ModelKit modelKit, Transform parent, int playerCount, CityModels models)
        {
            kit = modelKit;
            library = models;
            players = playerCount;
            root = new GameObject("Colosseum").transform;
            root.SetParent(parent, false);
            Build();
        }

        public void Dispose()
        {
            foreach (var m in meshes) Object.Destroy(m);
            meshes.Clear();
        }

        /// <summary>The detailed colosseum is up (the turn order intro, Explore City).</summary>
        public bool Detailed { get; private set; } = true;

        /// <summary>
        /// Once the game starts the colosseum is only scenery on the skyline: the detailed one (pedestals, braziers,
        /// pennants, seats) is swapped for a cheap stand-in of a podium, an arcaded wall and the floor.
        /// </summary>
        public void Simplify()
        {
            if (!Detailed) return;
            Detailed = false;
            flames.Clear();
            flags.Clear();
            for (int i = root.childCount - 1; i >= 0; i--) Object.Destroy(root.GetChild(i).gameObject);
            Dispose();
            var holder = new GameObject("Colosseum (far)").transform;
            holder.SetParent(root, false);
            holder.position = Center;
            if (library != null && library.Spawn("Colosseum", "ColosseumFar", holder) != null) return;
            var b = new Batcher();
            var marble = kit.Lit(new Color(0.95f, 0.93f, 0.88f), 0f, 0.35f);
            var shade = kit.Lit(new Color(0.82f, 0.79f, 0.73f), 0f, 0.25f);
            b.Cylinder(shade, Center, (OuterRadius + 0.6f) * 2f, FloorY);
            b.Cylinder(kit.Lit(new Color(0.34f, 0.62f, 0.26f), 0f, 0.1f), Center, FloorRadius * 2f, FloorY + 0.4f);
            const int bays = 18;
            for (int i = 0; i < bays; i++)
            {
                var dir = Quaternion.Euler(0f, (i + 0.5f) * 360f / bays, 0f) * Vector3.forward;
                float width = 2f * Mathf.PI * OuterRadius / bays * 1.04f;
                var rot = Quaternion.LookRotation(dir);
                b.Box(marble, Center + dir * OuterRadius + Vector3.up * ((FloorY + WallTop) / 2f), new Vector3(width, WallTop - FloorY, 0.3f), rot);
                b.Box(shade, Center + dir * (OuterRadius + 0.16f) + Vector3.up * (FloorY + 0.45f), new Vector3(width * 0.55f, 0.32f, 0.03f), rot, false);
                b.Box(shade, Center + dir * (OuterRadius + 0.16f) + Vector3.up * (FloorY + 0.93f), new Vector3(width * 0.55f, 0.32f, 0.03f), rot, false);
            }
            b.Bake(root, "Colosseum (far)", meshes);
        }

        /// <summary>Where player <paramref name="slot"/>'s piece stands: on top of its pedestal.</summary>
        public static Vector3 Pedestal(int slot, int count)
        {
            float x = (slot - (count - 1) / 2f) * 0.62f;
            return Center + new Vector3(x, FloorY + PedestalHeight, 1.05f);
        }

        public const int SeatTiers = 3;

        /// <summary>A spot on seat tier <paramref name="tier"/> (0 lowest) at <paramref name="degrees"/> round the arena.</summary>
        public static Vector3 Seat(int tier, float degrees)
        {
            var dir = Quaternion.Euler(0f, degrees, 0f) * Vector3.forward;
            return Center + dir * (FloorRadius + 0.35f + tier * 0.4f) + Vector3.up * (FloorY + 0.22f + tier * 0.24f);
        }

        /// <summary>Where the dice land: the middle of the floor, a little in front of the pedestals.</summary>
        public static Vector3 DiceLanding => Center + new Vector3(0f, FloorY, -0.1f);

        /// <summary>The wide view of the arena while players roll (eye, look).</summary>
        public static (Vector3 eye, Vector3 look) Overview => (Center + new Vector3(0f, 3.4f, -5.6f), Center + new Vector3(0f, 0.55f, 0.35f));

        void Build()
        {
            var b = new Batcher();
            var marble = kit.Lit(new Color(0.95f, 0.93f, 0.88f), 0f, 0.35f);
            var shade = kit.Lit(new Color(0.82f, 0.79f, 0.73f), 0f, 0.25f);
            var seat = kit.Lit(new Color(0.88f, 0.84f, 0.76f), 0f, 0.2f);
            var gold = kit.Lit(new Color(1f, 0.8f, 0.28f), 0.85f, 0.7f);
            var lawn = kit.Lit(new Color(0.34f, 0.62f, 0.26f), 0f, 0.1f);
            var sand = kit.Lit(new Color(0.92f, 0.82f, 0.6f), 0f, 0.05f);
            var terracotta = kit.Lit(new Color(0.72f, 0.36f, 0.22f), 0f, 0.3f);
            var c = Center;

            // The architecture: the Blender model (Art/CityModels/Colosseum) or, without it, the same plan in boxes.
            var holder = new GameObject("Architecture").transform;
            holder.SetParent(root, false);
            holder.position = c;
            if (library == null || library.Spawn("Colosseum", "Colosseum", holder) == null)
                Architecture(b, marble, shade, seat, gold, sand, terracotta);
            // The lawn and its gold $ inlay, inside the sand ring.
            b.Cylinder(lawn, c, FloorRadius * 1.45f, FloorY + 0.006f);
            Mosaic(gold, c + Vector3.up * (FloorY + 0.007f));

            // Pedestals: fluted columns with a base and a capital, one per player in a row on the north side.
            for (int p = 0; p < players; p++)
            {
                var top = Pedestal(p, players);
                var foot = new Vector3(top.x, FloorY, top.z);
                b.Box(shade, foot + Vector3.up * 0.025f, new Vector3(0.36f, 0.05f, 0.36f));
                b.Cylinder(marble, foot + Vector3.up * 0.05f, 0.26f, PedestalHeight - 0.1f);
                for (int f = 0; f < 10; f++)
                {
                    var flute = Quaternion.Euler(0f, f * 36f, 0f) * Vector3.forward * 0.128f;
                    b.Box(shade, foot + flute + Vector3.up * (PedestalHeight / 2f), new Vector3(0.02f, PedestalHeight - 0.12f, 0.012f), Quaternion.LookRotation(flute));
                }
                b.Box(marble, foot + Vector3.up * (PedestalHeight - 0.03f), new Vector3(0.38f, 0.06f, 0.38f));
                b.Box(gold, foot + Vector3.up * (PedestalHeight - 0.005f), new Vector3(0.3f, 0.012f, 0.3f));
            }

            // Braziers on tall stands around the floor, with flames that flicker.
            var bronze = kit.Lit(new Color(0.55f, 0.38f, 0.2f), 0.8f, 0.5f);
            var fire = kit.Lit(new Color(1f, 0.55f, 0.12f), 0f, 0.9f);
            var core = kit.Lit(new Color(1f, 0.9f, 0.4f), 0f, 0.9f);
            for (int i = 0; i < 6; i++)
            {
                var dir = Quaternion.Euler(0f, i * 60f + 30f, 0f) * Vector3.forward;
                var foot = c + dir * (FloorRadius - 0.12f) + Vector3.up * FloorY;
                b.Cylinder(bronze, foot, 0.04f, 0.45f);
                b.Cylinder(bronze, foot + Vector3.up * 0.45f, 0.18f, 0.06f);
                var flame = new GameObject("Flame").transform;
                flame.SetParent(root, false);
                flame.position = foot + Vector3.up * 0.52f;
                kit.Ball(flame, fire, Vector3.up * 0.04f, new Vector3(0.14f, 0.16f, 0.14f)).GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                kit.Ball(flame, core, Vector3.up * 0.03f, new Vector3(0.08f, 0.1f, 0.08f)).GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                flames.Add((flame, i * 1.7f));
            }

            // Flagpoles on top of the wall, pennants in the players' colors.
            for (int i = 0; i < 12; i++)
            {
                var dir = Quaternion.Euler(0f, i * 30f + 15f, 0f) * Vector3.forward;
                var foot = c + dir * (OuterRadius - 0.05f) + Vector3.up * WallTop;
                b.Cylinder(marble, foot, 0.025f, 0.5f, false);
                var pivot = new GameObject("Pennant").transform;
                pivot.SetParent(root, false);
                pivot.position = foot + Vector3.up * 0.47f;
                pivot.rotation = Quaternion.LookRotation(Vector3.Cross(Vector3.up, dir));
                var color = BoardView.PlayerColors[i % BoardView.PlayerColors.Length];
                kit.Box(pivot, kit.Lit(color, 0f, 0.4f), new Vector3(0f, -0.05f, 0.11f), new Vector3(0.006f, 0.1f, 0.22f)).GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                flags.Add((pivot, i * 0.9f, pivot.eulerAngles.y));
            }

            // A paved approach from the board's promenade up to the entrance, between rows of cypress-like trees.
            var path = kit.Lit(new Color(0.9f, 0.87f, 0.8f), 0f, 0.2f);
            b.Box(path, new Vector3(0f, -0.015f, (9.1f + c.z - OuterRadius - 0.6f) / 2f), new Vector3(1.1f, 0.03f, c.z - OuterRadius - 0.6f - 9.1f), castShadows: false);
            var cypress = kit.Lit(new Color(0.16f, 0.38f, 0.22f), 0f, 0.15f);
            for (float z = 10.2f; z < c.z - OuterRadius - 0.8f; z += 1.1f)
                foreach (float x in new[] { -0.85f, 0.85f })
                {
                    b.Cylinder(kit.Lit(TreeKit.Bark, 0f, 0.1f), new Vector3(x, 0f, z), 0.04f, 0.15f, false);
                    b.Ball(cypress, new Vector3(x, 0.45f, z), new Vector3(0.22f, 0.7f, 0.22f));
                }

            b.Bake(root, "Colosseum", meshes);
        }

        /// <summary>The colosseum in boxes, used when the Blender model is missing.</summary>
        void Architecture(Batcher b, Material marble, Material shade, Material seat, Material gold, Material sand, Material terracotta)
        {
            var c = Center;
            // Stepped podium: three rounded steps up to the floor.
            for (int s = 0; s < 3; s++)
                b.Cylinder(s % 2 == 0 ? marble : shade, c, (OuterRadius + 0.6f - s * 0.2f) * 2f, FloorY - s * 0.1f);
            // Floor: a sand ring.
            b.Cylinder(sand, c, FloorRadius * 2f, FloorY + 0.002f);
            // A low marble kerb round the floor.
            Ring(b, marble, FloorRadius + 0.05f, FloorY, 0.12f, 0.1f, 40);

            // Three tiers of seats rising toward the outer wall, with stairs every eighth of the way round.
            for (int t = 0; t < 3; t++)
            {
                float r = FloorRadius + 0.35f + t * 0.4f;
                float top = FloorY + 0.22f + t * 0.24f;
                Ring(b, t % 2 == 0 ? seat : shade, r, 0f, 0.42f, top, 48);
                Ring(b, marble, r - 0.19f, top, 0.06f, 0.025f, 48);
            }
            for (int s = 0; s < 8; s++)
            {
                var dir = Quaternion.Euler(0f, s * 45f + 22.5f, 0f) * Vector3.forward;
                for (int t = 0; t < 6; t++)
                {
                    float r = FloorRadius + 0.2f + t * 0.2f;
                    b.Box(marble, c + dir * r + Vector3.up * (FloorY + 0.05f + t * 0.12f), new Vector3(0.22f, 0.1f, 0.2f), Quaternion.LookRotation(dir));
                }
            }

            // The outer wall: two storeys of arcades (columns with a beam above each storey), a solid attic on top.
            const int bays = 36;
            float wallR = OuterRadius;
            for (int i = 0; i < bays; i++)
            {
                var dir = Quaternion.Euler(0f, i * 360f / bays, 0f) * Vector3.forward;
                for (int storey = 0; storey < 2; storey++)
                {
                    float y0 = FloorY + storey * 0.48f, h = 0.4f;
                    var foot = c + dir * wallR + Vector3.up * y0;
                    b.Cylinder(marble, foot, 0.075f, h);
                    b.Box(shade, foot + Vector3.up * 0.02f, new Vector3(0.11f, 0.04f, 0.11f), Quaternion.LookRotation(dir));
                    b.Box(shade, foot + Vector3.up * (h - 0.015f), new Vector3(0.12f, 0.03f, 0.12f), Quaternion.LookRotation(dir));
                    // An inner pier behind each column so the arcade has depth and the seats have a back.
                    b.Box(seat, c + dir * (wallR - 0.22f) + Vector3.up * (y0 + h / 2f), new Vector3(0.12f, h, 0.18f), Quaternion.LookRotation(dir));
                }
            }
            Ring(b, marble, wallR - 0.1f, FloorY + 0.4f, 0.36f, 0.08f, bays);
            Ring(b, marble, wallR - 0.1f, FloorY + 0.88f, 0.36f, 0.08f, bays);
            Ring(b, shade, wallR - 0.1f, FloorY + 0.96f, 0.3f, WallTop - FloorY - 0.96f, bays);
            Ring(b, marble, wallR - 0.08f, WallTop, 0.4f, 0.05f, bays);
            // A terracotta frieze band on the attic, with gold studs.
            Ring(b, terracotta, wallR + 0.065f, FloorY + 1.1f, 0.02f, 0.12f, bays);
            for (int i = 0; i < bays; i++)
            {
                var dir = Quaternion.Euler(0f, (i + 0.5f) * 360f / bays, 0f) * Vector3.forward;
                b.Ball(gold, c + dir * (wallR + 0.08f) + Vector3.up * (FloorY + 1.16f), Vector3.one * 0.045f, false);
            }

            // Grand entrance on the south (toward the board): a pediment over two big columns.
            var south = c + Vector3.back * (wallR + 0.35f);
            foreach (float x in new[] { -0.35f, 0.35f })
            {
                b.Cylinder(marble, south + new Vector3(x, 0f, 0f), 0.14f, 1.1f);
                b.Box(shade, south + new Vector3(x, 1.1f, 0f), new Vector3(0.2f, 0.05f, 0.2f));
            }
            b.Box(marble, south + Vector3.up * 1.17f, new Vector3(1.05f, 0.1f, 0.3f));
            b.Add(Pediment(), marble, Matrix4x4.TRS(south + Vector3.up * 1.22f, Quaternion.identity, new Vector3(1.1f, 0.28f, 0.3f)));
            b.Box(gold, south + new Vector3(0f, 1.3f, -0.155f), new Vector3(0.12f, 0.12f, 0.01f));
        }

        /// <summary>A ring of boxes round the arena's middle (radius r, from height y, thickness and height given).</summary>
        void Ring(Batcher b, Material m, float r, float y, float thickness, float height, int segments)
        {
            float width = 2f * Mathf.PI * r / segments * 1.04f;
            for (int i = 0; i < segments; i++)
            {
                var dir = Quaternion.Euler(0f, (i + 0.5f) * 360f / segments, 0f) * Vector3.forward;
                b.Box(m, Center + dir * r + Vector3.up * (y + height / 2f), new Vector3(width, height, thickness), Quaternion.LookRotation(dir));
            }
        }

        /// <summary>A big gold $ laid into the lawn inside a gold ring, the way the reference arena has its logo.</summary>
        void Mosaic(Material gold, Vector3 at)
        {
            const int segments = 40;
            for (int i = 0; i < segments; i++)
            {
                var dir = Quaternion.Euler(0f, (i + 0.5f) * 360f / segments, 0f) * Vector3.forward;
                var piece = kit.Box(root, gold, at + dir * 1.15f, new Vector3(2f * Mathf.PI * 1.15f / segments * 1.05f, 0.004f, 0.08f));
                piece.transform.rotation = Quaternion.LookRotation(dir);
                piece.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var label = new GameObject("Logo").AddComponent<TextMesh>();
            label.transform.SetParent(root, false);
            // Lying flat, reading the right way up from the south (where the camera watches).
            label.transform.SetPositionAndRotation(at + Vector3.up * 0.001f, Quaternion.Euler(90f, 0f, 0f));
            label.font = font;
            label.GetComponent<MeshRenderer>().sharedMaterial = kit.WorldText(font);
            label.text = "$";
            label.fontSize = 120;
            label.characterSize = 0.13f;
            label.fontStyle = FontStyle.Bold;
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.color = new Color(1f, 0.82f, 0.25f);
        }

        static Mesh pediment;

        /// <summary>A triangular prism 1 unit wide, 1 tall and 1 deep, base on y = 0 (the gable over the entrance).</summary>
        static Mesh Pediment()
        {
            if (pediment != null) return pediment;
            var v = new[]
            {
                new Vector3(-0.5f, 0f, -0.5f), new Vector3(0.5f, 0f, -0.5f), new Vector3(0f, 1f, -0.5f),
                new Vector3(-0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, 0.5f), new Vector3(0f, 1f, 0.5f),
            };
            pediment = new Mesh { name = "Pediment", hideFlags = HideFlags.HideAndDontSave };
            pediment.vertices = new[] { v[0], v[2], v[1], v[3], v[4], v[5], v[0], v[3], v[5], v[0], v[5], v[2], v[1], v[2], v[5], v[1], v[5], v[4] };
            var tris = new int[18];
            for (int i = 0; i < 18; i++) tris[i] = i;
            pediment.triangles = tris;
            pediment.uv = new Vector2[18];
            pediment.RecalculateNormals();
            pediment.RecalculateBounds();
            return pediment;
        }

        /// <summary>Flames flicker and pennants flutter; call every frame.</summary>
        public void Animate(float time)
        {
            foreach (var (flame, phase) in flames)
            {
                if (flame == null) continue;
                float f = 1f + Mathf.Sin(time * 13f + phase) * 0.12f + Mathf.Sin(time * 7.3f + phase * 2f) * 0.08f;
                flame.localScale = new Vector3(2f - f, f * 1.15f, 2f - f);
            }
            foreach (var (flag, phase, yaw) in flags)
                if (flag != null) flag.rotation = Quaternion.Euler(0f, yaw + Mathf.Sin(time * 3.1f + phase) * 18f, 0f);
        }
    }
}
