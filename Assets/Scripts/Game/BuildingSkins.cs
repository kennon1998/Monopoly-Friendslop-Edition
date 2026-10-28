using System.Collections.Generic;
using UnityEngine;

namespace Monopoly.Game
{
    /// <summary>The wall finish of a building. The glass ones are the skyscraper photos; the rest are generated.</summary>
    public enum WallStyle { Painted, Brick, Clapboard, Stucco, Stone, Planks, Metal, GlassGrid, GlassOffice, TiledBands }

    /// <summary>The covering of a roof, generated as a repeating texture.</summary>
    public enum RoofStyle { Gravel, Shingles, ClayTiles, Slate, MetalSeam, Shakes }

    /// <summary>
    /// Wall and roof textures for the city's buildings. Walls are one window bay per texture copy (a window with its
    /// wall around it, about 0.09 x 0.11 units, the same as the plain window grid), drawn in light values so the
    /// building's color tints them; brick and the photos carry their own color. Roofs are one patch of covering per
    /// copy, <see cref="RoofTile"/> units across, with rows that run along the texture's U axis (the ridge).
    /// The skyscraper and brick photos come from Resources/Art/City. Generated textures belong to this object:
    /// call <see cref="Dispose"/> when the board is torn down.
    /// </summary>
    public sealed class BuildingSkins
    {
        const int BayW = 64, BayH = 80, RoofPx = 64;
        /// <summary>World size of one copy of a roof texture.</summary>
        public const float RoofTile = 0.16f;

        /// <summary>Photos: glass curtain wall (Facade005), office windows (Facade006), tiled bands, red brick (Bricks086).</summary>
        public readonly Texture2D GlassGrid, GlassOffice, TiledBands, BrickPhoto;

        readonly Texture2D painted;
        readonly Dictionary<(WallStyle, bool), Texture2D> walls = new Dictionary<(WallStyle, bool), Texture2D>();
        readonly Dictionary<RoofStyle, Texture2D> roofs = new Dictionary<RoofStyle, Texture2D>();
        readonly List<Texture2D> made = new List<Texture2D>();

        /// <param name="paintedWindows">The plain window grid (or the drop-in facade) used for painted walls.</param>
        public BuildingSkins(Texture2D paintedWindows)
        {
            painted = paintedWindows;
            GlassGrid = City("skyscraper_a");
            GlassOffice = City("glass_office");
            TiledBands = City("tiled_facade");
            BrickPhoto = City("brick_red");
        }

        /// <summary>A photo texture from Resources/Art/City set to repeat, or null when it is missing.</summary>
        public static Texture2D City(string name)
        {
            var t = Resources.Load<Texture2D>("Art/City/" + name);
            if (t != null) t.wrapMode = TextureWrapMode.Repeat;
            return t;
        }

        public void Dispose()
        {
            foreach (var t in made) Object.Destroy(t);
            made.Clear();
            walls.Clear();
            roofs.Clear();
        }

        /// <summary>One window bay of the given wall (or a plain patch of it when <paramref name="windows"/> is false).</summary>
        public Texture2D Wall(WallStyle style, bool windows = true)
        {
            if (style == WallStyle.Painted && windows) return painted;
            if (walls.TryGetValue((style, windows), out var t)) return t;
            return walls[(style, windows)] = Make($"Wall {style}{(windows ? "" : " plain")}", BayW, BayH, (x, y) => WallPixel(style, windows, x, y));
        }

        public Texture2D Roof(RoofStyle style)
        {
            if (roofs.TryGetValue(style, out var t)) return t;
            return roofs[style] = Make("Roof " + style, RoofPx, RoofPx, (x, y) => RoofPixel(style, x, y));
        }

        // ---- walls ----

        static Color WallPixel(WallStyle style, bool windows, int x, int y)
        {
            var wall = WallBackground(style, x, y);
            if (!windows) return wall;

            // Window opening for this style (x0..x1, y0..y1 inclusive); corrugated metal has a continuous ribbon window.
            int x0 = 20, x1 = 43, y0 = 18, y1 = 61;
            if (style == WallStyle.Stone) { y0 = 14; y1 = 65; }
            if (style == WallStyle.Planks) { x0 = 22; x1 = 41; y0 = 30; y1 = 57; }
            if (style == WallStyle.Metal) { x0 = -1; x1 = BayW; y0 = 42; y1 = 62; }
            bool ribbon = style == WallStyle.Metal;
            var trim = style == WallStyle.Brick ? new Color(0.90f, 0.88f, 0.84f) : Color.white;

            if (!ribbon)
            {
                // Sill under the window and, on brick and stone, a lintel over it.
                if (y >= y0 - 4 && y < y0 - 1 && x >= x0 - 3 && x <= x1 + 3) return new Color(0.88f, 0.87f, 0.84f);
                if ((style == WallStyle.Brick || style == WallStyle.Stone) && y > y1 + 1 && y <= y1 + 4 && x >= x0 - 2 && x <= x1 + 2)
                    return new Color(0.84f, 0.82f, 0.78f);
                // Louvered shutters either side of a clapboard window.
                if (style == WallStyle.Clapboard && y >= y0 && y <= y1 && ((x >= x0 - 9 && x <= x0 - 3) || (x >= x1 + 3 && x <= x1 + 9)))
                    return (y - y0) % 3 == 0 ? new Color(0.30f, 0.30f, 0.32f) : new Color(0.40f, 0.40f, 0.42f);
            }
            if (y < y0 - 1 || y > y1 + 1 || x < x0 - 1 || x > x1 + 1) return wall;
            // Frame, then glass with a mullion and transom, darker low and catching the sky high, with a diagonal glint.
            bool frame = y == y0 - 1 || y == y1 + 1 || (!ribbon && (x == x0 - 1 || x == x1 + 1));
            int mid = ribbon ? 0 : (x0 + x1) / 2;
            bool bar = (!ribbon && x == mid) || y == y0 + (y1 - y0) * 2 / 3 || (ribbon && x % 16 == 0);
            if (frame || bar) return trim;
            float t = (y - y0) / (float)(y1 - y0);
            var glass = Color.Lerp(new Color(0.15f, 0.21f, 0.29f), new Color(0.52f, 0.64f, 0.76f), t);
            int diagonal = ((x - x0) + (y - y0)) % 46;
            if (diagonal >= 22 && diagonal < 28) glass += new Color(0.09f, 0.09f, 0.09f);
            glass.a = 1f;
            return glass;
        }

        static Color WallBackground(WallStyle style, int x, int y)
        {
            switch (style)
            {
                case WallStyle.Brick:
                {
                    // Courses 8 px tall, bricks 16 px long, every other course offset by half a brick.
                    int course = y / 8, offset = course % 2 * 8;
                    if (y % 8 == 0 || (x + offset) % 16 == 0) return new Color(0.78f, 0.75f, 0.70f);
                    float h = Hash(course, (x + offset) / 16 % 4, 3);
                    var brick = new Color(0.66f, 0.30f, 0.22f) * (0.82f + 0.3f * h) + Grain(x, y) * 0.5f;
                    brick.a = 1f;
                    return brick;
                }
                case WallStyle.Clapboard:
                {
                    // Boards 8 px tall; each one's lower edge overlaps the next and throws a thin shadow.
                    int k = y % 8;
                    if (k == 0) return Gray(0.64f);
                    return Gray(0.98f - 0.07f * (1f - k / 8f) + Grain(x, y).r * 0.3f);
                }
                case WallStyle.Stucco:
                    return Gray(0.9f + (Smooth(x, y, 8, 5, BayW, BayH) - 0.5f) * 0.08f + Grain(x, y).r);
                case WallStyle.Stone:
                {
                    // Cut stone courses 16 px tall, blocks 32 px long, offset every other course.
                    int course = y / 16, offset = course % 2 * 16;
                    if (y % 16 == 0 || (x + offset) % 32 == 0) return Gray(0.66f);
                    return Gray(0.84f + 0.1f * Hash(course, (x + offset) / 32 % 2, 7) + Grain(x, y).r);
                }
                case WallStyle.Planks:
                {
                    // Vertical boards 8 px wide with dark gaps and a little grain running up them.
                    if (x % 8 == 0) return Gray(0.42f);
                    float board = Hash(x / 8, 0, 11);
                    return Gray(0.8f + 0.12f * board + 0.04f * Mathf.Sin((y + board * 40f) * 0.5f) + Grain(x, y).r);
                }
                case WallStyle.Metal:
                    // Corrugated sheet: ridges every 6 px.
                    return Gray(0.84f + 0.12f * Mathf.Cos(x * Mathf.PI * 2f / 6f));
                default:
                    return Color.white;
            }
        }

        // ---- roofs ----

        static Color RoofPixel(RoofStyle style, int x, int y)
        {
            switch (style)
            {
                case RoofStyle.Shingles:
                {
                    // Rows 8 px tall of 16 px tabs, offset by half a tab each row, shaded toward the overlap.
                    int row = y / 8, offset = row % 2 * 8, k = y % 8;
                    if (k == 0) return Gray(0.32f);
                    if ((x + offset) % 16 == 0 && k > 2) return Gray(0.38f);
                    return Gray(0.6f + 0.2f * Hash(row, (x + offset) / 16 % 4, 5) - 0.1f * (1f - k / 8f) + Grain(x, y).r * 2f);
                }
                case RoofStyle.ClayTiles:
                {
                    // Barrel tiles: rounded columns 8 px wide, courses 16 px tall with a shadow under each.
                    int k = y % 16;
                    float round = Mathf.Cos((x % 8 - 3.5f) / 8f * Mathf.PI);
                    float shade = k < 2 ? 0.45f : 0.62f + 0.34f * round;
                    return Gray(shade * (0.92f + 0.12f * Hash(y / 16, x / 8, 9)));
                }
                case RoofStyle.Slate:
                {
                    // Small slates 16 px wide in rows 8 px tall, offset, each a slightly different shade.
                    int row = y / 8, offset = row % 2 * 8;
                    if (y % 8 == 0 || (x + offset) % 16 == 0) return Gray(0.3f);
                    return Gray(0.55f + 0.2f * Hash(row, (x + offset) / 16 % 4, 13) + Grain(x, y).r);
                }
                case RoofStyle.MetalSeam:
                {
                    // Standing seams running down the slope every 16 px.
                    int k = x % 16;
                    if (k == 0) return Gray(1f);
                    if (k == 1) return Gray(0.62f);
                    return Gray(0.8f + 0.06f * Mathf.Sin(k / 16f * Mathf.PI));
                }
                case RoofStyle.Shakes:
                {
                    // Split wood shakes: rows 8 px tall, uneven widths, grain along the slope.
                    int row = y / 8, k = y % 8;
                    int shift = (int)(Hash(row, 0, 17) * 8f);
                    int width = 8 + (int)(Hash(row, (x + shift) / 8, 19) * 4f);
                    if (k == 0 || (x + shift) % width == 0) return Gray(0.34f);
                    return Gray(0.66f + 0.16f * Hash(row, (x + shift) / 8, 23) + 0.05f * Mathf.Sin(x * 1.7f + row) - 0.08f * (1f - k / 8f));
                }
                default:
                    // Tar and gravel: fine speckle over soft blotches.
                    return Gray(0.6f + 0.16f * Hash(x, y, 29) + (Smooth(x, y, 16, 31, RoofPx, RoofPx) - 0.5f) * 0.12f);
            }
        }

        // ---- helpers ----

        Texture2D Make(string name, int w, int h, System.Func<int, int, Color> pixel)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true)
            {
                name = name, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 8,
            };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                px[y * w + x] = pixel(x, y);
            t.SetPixels(px);
            t.Apply(true);
            made.Add(t);
            return t;
        }

        static Color Gray(float v) => new Color(v, v, v, 1f);

        /// <summary>A repeatable pseudo-random value in [0, 1) for an integer cell.</summary>
        static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 2147483647);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFFFF) / 16777216f;
            }
        }

        /// <summary>Fine surface grain, centered on zero.</summary>
        static Color Grain(int x, int y)
        {
            float g = (Hash(x, y, 1) - 0.5f) * 0.05f;
            return new Color(g, g, g, 0f);
        }

        /// <summary>Smooth value noise on a <paramref name="cell"/> px lattice that wraps with the texture (sizes divisible by the cell).</summary>
        static float Smooth(int x, int y, int cell, int seed, int w, int h)
        {
            int cx = x / cell, cy = y / cell;
            float fx = (x % cell) / (float)cell, fy = (y % cell) / (float)cell;
            int wrapX = w / cell, wrapY = h / cell;
            float a = Hash(cx % wrapX, cy % wrapY, seed), b = Hash((cx + 1) % wrapX, cy % wrapY, seed);
            float c = Hash(cx % wrapX, (cy + 1) % wrapY, seed), d = Hash((cx + 1) % wrapX, (cy + 1) % wrapY, seed);
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }
    }
}
