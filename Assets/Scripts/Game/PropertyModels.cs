using System.Collections.Generic;
using UnityEngine;

namespace Monopoly.Game
{
    /// <summary>
    /// A themed low poly building for each color property's city lot (a diner for Mediterranean, a capitol for States,
    /// a lighthouse for Atlantic...). Houses make the same building taller and a hotel makes it a tall landmark, so the
    /// property keeps its identity at every level. Unowned buildings are drawn faded, mortgaged ones gray.
    /// Local space: the building stands on y = 0, centered on the lot, with its front facing local -Z (the tile).
    /// </summary>
    public sealed class PropertyModels
    {
        static readonly Color Cream = new Color(0.95f, 0.90f, 0.80f), White = new Color(0.96f, 0.96f, 0.94f), Stone = new Color(0.86f, 0.84f, 0.78f);
        static readonly Color Brick = new Color(0.62f, 0.30f, 0.22f), Roof = new Color(0.30f, 0.30f, 0.33f), Red = new Color(0.78f, 0.16f, 0.13f);
        static readonly Color Gold = new Color(0.95f, 0.78f, 0.30f), Glass = new Color(0.55f, 0.72f, 0.90f), Wood = new Color(0.55f, 0.40f, 0.26f);
        static readonly Color Leaf = new Color(0.25f, 0.56f, 0.28f), Black = new Color(0.10f, 0.10f, 0.11f), Metal = new Color(0.68f, 0.70f, 0.73f);

        readonly ModelKit kit;
        readonly Texture2D facade;

        Transform holder;
        float W, D, H;
        bool faded, gray;

        public PropertyModels(ModelKit modelKit, Texture2D facadeTexture)
        {
            kit = modelKit;
            facade = facadeTexture;
        }

        /// <summary>Builds the property's building into <paramref name="parent"/> and returns the height of its highest point.</summary>
        public float Build(Transform parent, int index, float width, int level, bool mortgaged)
        {
            holder = parent;
            W = width;
            D = width * 0.8f;
            int houses = Mathf.Clamp(level, 0, 4);
            H = level == 5 ? 1.7f : 0.32f + 0.24f * houses;
            faded = level < 0;
            gray = mortgaged;

            switch (index)
            {
                case 1: return Diner();
                case 3: return RowHouses();
                case 6: return Pagoda();
                case 8: return Barn();
                case 9: return Colonial();
                case 11: return Townhouse();
                case 13: return Capitol();
                case 14: return Manor();
                case 16: return Church();
                case 18: return MusicHall();
                case 19: return ArtDeco();
                case 21: return Stable();
                case 23: return RacingGarage();
                case 24: return ChicagoTowers();
                case 26: return Lighthouse();
                case 27: return Cottage();
                case 29: return Gardens();
                case 31: return SurfMotel();
                case 32: return Mill();
                case 34: return WhiteHouse();
                case 37: return LuxuryTower();
                case 39: return Casino();
                default:
                    Block(Vector3.zero, W * 0.8f, D * 0.7f, H, Cream);
                    return H;
            }
        }

        // ---- the properties ----

        float Diner()
        {
            float h = H * 0.85f;
            Block(Vector3.zero, W, D * 0.7f, h, Cream);
            Cube(new Vector3(0f, h * 0.5f, 0f), new Vector3(W * 1.01f, 0.04f, D * 0.71f), Mat(Red));
            Cube(new Vector3(0f, h + 0.015f, 0f), new Vector3(W * 1.05f, 0.03f, D * 0.75f), Mat(Roof));
            Cyl(new Vector3(W * 0.3f, h, 0f), 0.02f, 0.18f, Mat(Metal));
            Cube(new Vector3(W * 0.3f, h + 0.22f, 0f), new Vector3(0.2f, 0.09f, 0.025f), Mat(Red));
            return h + 0.27f;
        }

        float RowHouses()
        {
            var colors = new[] { Brick, new Color(0.72f, 0.46f, 0.32f), new Color(0.55f, 0.32f, 0.28f) };
            var heights = new[] { H, H * 0.88f, H * 1.08f };
            float unit = W / 3f, top = 0f;
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * unit, h = heights[i];
                Block(new Vector3(x, 0f, 0f), unit * 0.96f, D * 0.7f, h, colors[i]);
                Cube(new Vector3(x, h + 0.01f, 0f), new Vector3(unit, 0.02f, D * 0.72f), Mat(White));
                Cube(new Vector3(x, 0.02f, -D * 0.38f), new Vector3(unit * 0.4f, 0.04f, 0.06f), Mat(Stone));
                Cube(new Vector3(x + unit * 0.25f, h + 0.06f, D * 0.2f), new Vector3(0.04f, 0.1f, 0.04f), Mat(Brick));
                top = Mathf.Max(top, h + 0.11f);
            }
            return top;
        }

        float Pagoda()
        {
            Block(Vector3.zero, W * 0.7f, D * 0.7f, H, Red);
            var tile = new Color(0.16f, 0.42f, 0.30f);
            for (int t = 0; t < 3; t++)
            {
                float y = H + t * 0.09f, size = W * (1f - t * 0.22f);
                Cube(new Vector3(0f, y + 0.012f, 0f), new Vector3(size, 0.025f, size * 0.9f), Mat(tile));
                Cube(new Vector3(0f, y + 0.05f, 0f), new Vector3(size * 0.55f, 0.05f, size * 0.5f), Mat(Red));
            }
            Cyl(new Vector3(0f, H + 0.27f, 0f), 0.02f, 0.12f, Mat(Gold));
            return H + 0.39f;
        }

        float Barn()
        {
            float h = H * 0.8f, w = W * 0.72f;
            Block(new Vector3(-W * 0.1f, 0f, 0f), w, D, h, new Color(0.72f, 0.16f, 0.12f));
            Gable(h, w * 1.02f, D * 1.02f, Mat(Roof), -W * 0.1f);
            Cube(new Vector3(-W * 0.1f, h * 0.4f, -D / 2f - 0.006f), new Vector3(w * 0.5f, 0.02f, 0.01f), Mat(White), roll: 35f);
            Cube(new Vector3(-W * 0.1f, h * 0.4f, -D / 2f - 0.006f), new Vector3(w * 0.5f, 0.02f, 0.01f), Mat(White), roll: -35f);
            Cyl(new Vector3(W * 0.36f, 0f, D * 0.1f), D * 0.32f, H * 1.15f, Mat(new Color(0.82f, 0.82f, 0.80f)));
            Ball(new Vector3(W * 0.36f, H * 1.15f, D * 0.1f), new Vector3(D * 0.32f, D * 0.24f, D * 0.32f), Mat(Metal));
            return H * 1.15f + D * 0.12f;
        }

        float Colonial()
        {
            Block(Vector3.zero, W * 0.9f, D * 0.72f, H, White);
            Gable(H, W * 0.92f, D * 0.74f, Mat(Roof));
            Columns(-D * 0.36f - 0.05f, W * 0.6f, H * 0.7f, 4, Mat(White));
            Cube(new Vector3(0f, H + D * 0.37f + 0.04f, 0f), new Vector3(0.06f, 0.08f, 0.06f), Mat(White));
            return H + D * 0.37f + 0.08f;
        }

        float Townhouse()
        {
            Block(Vector3.zero, W * 0.85f, D * 0.7f, H, new Color(0.93f, 0.68f, 0.72f));
            var iron = Mat(new Color(0.12f, 0.30f, 0.22f));
            for (float y = 0.22f; y < H - 0.05f; y += 0.22f)
            {
                Cube(new Vector3(0f, y, -D * 0.35f - 0.03f), new Vector3(W * 0.85f, 0.012f, 0.06f), iron);
                Cube(new Vector3(0f, y + 0.03f, -D * 0.35f - 0.058f), new Vector3(W * 0.85f, 0.025f, 0.006f), iron);
            }
            Cube(new Vector3(0f, H + 0.015f, 0f), new Vector3(W * 0.9f, 0.03f, D * 0.74f), Mat(White));
            return H + 0.03f;
        }

        float Capitol()
        {
            float h = H * 0.8f, dome = W * 0.42f;
            Block(Vector3.zero, W * 0.95f, D * 0.7f, h, Stone);
            Columns(-D * 0.35f - 0.05f, W * 0.7f, h * 0.75f, 6, Mat(White));
            Cyl(new Vector3(0f, h, 0f), dome, 0.08f, Mat(White));
            Ball(new Vector3(0f, h + 0.08f, 0f), new Vector3(dome, dome * 0.9f, dome), Mat(new Color(0.62f, 0.80f, 0.72f)));
            Cyl(new Vector3(0f, h + 0.08f + dome * 0.42f, 0f), 0.015f, 0.08f, Mat(Gold));
            return h + 0.16f + dome * 0.42f;
        }

        float Manor()
        {
            Block(Vector3.zero, W * 0.9f, D * 0.7f, H, Brick);
            Cube(new Vector3(0f, H * 0.5f, 0f), new Vector3(W * 0.91f, 0.02f, D * 0.71f), Mat(White));
            Gable(H, W * 0.92f, D * 0.72f, Mat(Roof));
            foreach (float x in new[] { -W * 0.36f, W * 0.36f })
                Cube(new Vector3(x, H + 0.08f, 0f), new Vector3(0.05f, 0.16f, 0.05f), Mat(Brick));
            Columns(-D * 0.35f - 0.05f, W * 0.25f, H * 0.55f, 2, Mat(White));
            return H + D * 0.36f;
        }

        float Church()
        {
            float nave = H * 0.7f, tower = H * 1.25f, tw = W * 0.28f, z = -D * 0.35f;
            Block(new Vector3(0f, 0f, D * 0.1f), W * 0.55f, D * 0.8f, nave, Stone);
            Gable(nave, D * 0.82f, W * 0.57f, Mat(Roof), 0f, D * 0.1f, true);
            Block(new Vector3(0f, 0f, z), tw, tw, tower, Stone);
            Cube(new Vector3(0f, tower + 0.05f, z), new Vector3(tw * 0.75f, 0.1f, tw * 0.75f), Mat(Roof));
            Cube(new Vector3(0f, tower + 0.13f, z), new Vector3(tw * 0.42f, 0.08f, tw * 0.42f), Mat(Roof));
            Cyl(new Vector3(0f, tower + 0.17f, z), 0.015f, 0.12f, Mat(Gold));
            Cube(new Vector3(0f, tower + 0.27f, z), new Vector3(0.05f, 0.012f, 0.012f), Mat(Gold));
            return tower + 0.3f;
        }

        float MusicHall()
        {
            Block(Vector3.zero, W * 0.9f, D * 0.72f, H, new Color(0.55f, 0.15f, 0.18f));
            float marquee = Mathf.Min(0.3f, H * 0.6f), front = -D * 0.36f - 0.06f;
            Cube(new Vector3(0f, marquee, front), new Vector3(W * 0.8f, 0.08f, 0.12f), Mat(Gold));
            for (int n = 0; n < 6; n++)
                Ball(new Vector3((n - 2.5f) * W * 0.13f, marquee, front - 0.062f), Vector3.one * 0.018f, Mat(new Color(1f, 0.95f, 0.7f)));
            var guitar = Mat(new Color(0.85f, 0.45f, 0.15f));
            Ball(new Vector3(0f, H + 0.1f, 0f), new Vector3(0.16f, 0.18f, 0.04f), guitar);
            Ball(new Vector3(0f, H + 0.22f, 0f), new Vector3(0.12f, 0.13f, 0.04f), guitar);
            Cube(new Vector3(0f, H + 0.38f, 0f), new Vector3(0.025f, 0.24f, 0.02f), Mat(Black));
            return H + 0.5f;
        }

        float ArtDeco()
        {
            float tall = H * 1.35f + 0.2f;
            var limestone = new Color(0.86f, 0.80f, 0.68f);
            Block(Vector3.zero, W * 0.85f, D * 0.8f, tall * 0.55f, limestone);
            Cube(new Vector3(0f, tall * 0.55f, 0f), new Vector3(W * 0.87f, 0.025f, D * 0.82f), Mat(Gold));
            Block(new Vector3(0f, tall * 0.55f, 0f), W * 0.6f, D * 0.6f, tall * 0.3f, limestone);
            Cube(new Vector3(0f, tall * 0.85f, 0f), new Vector3(W * 0.62f, 0.02f, D * 0.62f), Mat(Gold));
            Block(new Vector3(0f, tall * 0.85f, 0f), W * 0.38f, D * 0.38f, tall * 0.15f, limestone);
            Cyl(new Vector3(0f, tall, 0f), 0.02f, 0.25f, Mat(Metal));
            return tall + 0.25f;
        }

        float Stable()
        {
            float h = H * 0.6f, z = D * 0.15f;
            Block(new Vector3(0f, 0f, z), W * 0.9f, D * 0.5f, h, Wood);
            Gable(h, W * 0.92f, D * 0.52f, Mat(new Color(0.20f, 0.40f, 0.25f)), 0f, z);
            Cube(new Vector3(0f, h + D * 0.26f + 0.03f, z), new Vector3(0.06f, 0.06f, 0.06f), Mat(White));
            for (int n = 0; n < 5; n++)
                Cube(new Vector3((n - 2f) * W * 0.22f, 0.04f, -D * 0.4f), new Vector3(0.012f, 0.08f, 0.012f), Mat(White));
            Cube(new Vector3(0f, 0.065f, -D * 0.4f), new Vector3(W * 0.9f, 0.01f, 0.008f), Mat(White));
            Cube(new Vector3(0f, 0.035f, -D * 0.4f), new Vector3(W * 0.9f, 0.01f, 0.008f), Mat(White));
            var horse = Mat(new Color(0.45f, 0.28f, 0.16f));
            Cube(new Vector3(W * 0.15f, 0.07f, -D * 0.2f), new Vector3(0.09f, 0.04f, 0.03f), horse);
            Cube(new Vector3(W * 0.15f + 0.05f, 0.1f, -D * 0.2f), new Vector3(0.03f, 0.045f, 0.025f), horse);
            foreach (float x in new[] { -0.035f, 0.035f })
                Cube(new Vector3(W * 0.15f + x, 0.025f, -D * 0.2f), new Vector3(0.01f, 0.05f, 0.025f), horse);
            return h + D * 0.3f;
        }

        float RacingGarage()
        {
            float x0 = W * 0.12f, z0 = D * 0.1f;
            Block(new Vector3(x0, 0f, z0), W * 0.65f, D * 0.6f, H, new Color(0.90f, 0.90f, 0.92f));
            for (int a = 0; a < 4; a++)
            for (int b = 0; b < 2; b++)
                Cube(new Vector3(x0 + (a - 1.5f) * 0.05f, H - 0.04f - b * 0.05f, z0 - D * 0.3f - 0.005f), new Vector3(0.05f, 0.05f, 0.006f), Mat((a + b) % 2 == 0 ? Black : White));
            Cube(new Vector3(-W * 0.3f, 0.03f, -D * 0.25f), new Vector3(0.07f, 0.03f, 0.15f), Mat(Red));
            Cube(new Vector3(-W * 0.3f, 0.06f, -D * 0.25f + 0.07f), new Vector3(0.08f, 0.01f, 0.02f), Mat(Black));
            return H;
        }

        float ChicagoTowers()
        {
            var tint = new Color(0.28f, 0.32f, 0.40f);
            var heights = new[] { H * 1.3f + 0.15f, H + 0.15f, H * 0.8f + 0.15f, H * 1.15f + 0.15f };
            var offsets = new[] { new Vector2(-1f, 1f), new Vector2(1f, 1f), new Vector2(-1f, -1f), new Vector2(1f, -1f) };
            for (int n = 0; n < 4; n++)
                Block(new Vector3(offsets[n].x * W * 0.2f, 0f, offsets[n].y * D * 0.2f), W * 0.4f, D * 0.4f, heights[n], tint);
            foreach (float x in new[] { -0.04f, 0.04f })
                Cyl(new Vector3(-W * 0.2f + x, heights[0], D * 0.2f), 0.012f, 0.28f, Mat(Metal));
            return heights[0] + 0.28f;
        }

        float Lighthouse()
        {
            Block(new Vector3(W * 0.25f, 0f, 0f), W * 0.4f, D * 0.5f, 0.22f, White);
            Gable(0.22f, W * 0.42f, D * 0.52f, Mat(Red), W * 0.25f);
            float x = -W * 0.2f, dia = W * 0.3f, top = H * 1.3f + 0.2f;
            Cyl(new Vector3(x, 0f, 0f), dia, top, Mat(White));
            for (int n = 1; n <= 3; n++) Cyl(new Vector3(x, top * n / 4f - 0.03f, 0f), dia * 1.04f, 0.06f, Mat(Red));
            Cyl(new Vector3(x, top, 0f), dia * 0.75f, 0.09f, Mat(new Color(1f, 0.92f, 0.55f)));
            Ball(new Vector3(x, top + 0.1f, 0f), new Vector3(dia * 0.85f, 0.08f, dia * 0.85f), Mat(Red));
            return top + 0.14f;
        }

        float Cottage()
        {
            float h = H * 0.8f, z = D * 0.15f;
            Cube(new Vector3(0f, 0.006f, -D * 0.2f), new Vector3(W * 0.95f, 0.012f, D * 0.5f), Mat(new Color(0.93f, 0.85f, 0.62f)));
            Block(new Vector3(0f, 0f, z), W * 0.7f, D * 0.5f, h, new Color(0.62f, 0.80f, 0.90f));
            Gable(h, W * 0.72f, D * 0.52f, Mat(White), 0f, z);
            Cyl(new Vector3(-W * 0.3f, 0f, -D * 0.3f), 0.01f, 0.14f, Mat(White));
            Ball(new Vector3(-W * 0.3f, 0.14f, -D * 0.3f), new Vector3(0.15f, 0.03f, 0.15f), Mat(Red));
            return h + D * 0.27f;
        }

        float Gardens()
        {
            float h = H * 0.7f, z = D * 0.15f;
            Block(new Vector3(0f, 0f, z), W * 0.6f, D * 0.45f, h, new Color(0.78f, 0.93f, 0.92f));
            Gable(h, W * 0.62f, D * 0.47f, Mat(new Color(0.85f, 0.97f, 0.97f)), 0f, z);
            var flowers = new[] { new Color(0.95f, 0.35f, 0.45f), new Color(0.98f, 0.85f, 0.25f), new Color(0.65f, 0.40f, 0.85f) };
            for (int n = 0; n < 3; n++)
                Ball(new Vector3((n - 1f) * W * 0.28f, 0.03f, -D * 0.3f), new Vector3(0.09f, 0.05f, 0.09f), Mat(flowers[n]));
            Cyl(new Vector3(W * 0.35f, 0f, D * 0.25f), 0.012f, 0.12f, Mat(White));
            Ball(new Vector3(W * 0.35f, 0.13f, D * 0.25f), new Vector3(0.12f, 0.06f, 0.12f), Mat(White));
            return h + D * 0.24f;
        }

        float SurfMotel()
        {
            float z = D * 0.15f;
            Block(new Vector3(0f, 0f, z), W * 0.85f, D * 0.45f, H, new Color(0.35f, 0.72f, 0.72f));
            for (float y = 0.2f; y < H - 0.05f; y += 0.2f)
                Cube(new Vector3(0f, y, z - D * 0.225f - 0.02f), new Vector3(W * 0.85f, 0.012f, 0.04f), Mat(White));
            foreach (float x in new[] { -W * 0.4f, W * 0.4f })
            {
                Cyl(new Vector3(x, 0f, -D * 0.3f), 0.022f, 0.32f, Mat(Wood));
                for (int f = 0; f < 4; f++)
                    Cube(new Vector3(x, 0.32f, -D * 0.3f), new Vector3(0.17f, 0.01f, 0.04f), Mat(Leaf), yaw: f * 45f, roll: 12f);
            }
            Cube(new Vector3(0f, 0.07f, -D * 0.38f), new Vector3(0.045f, 0.14f, 0.01f), Mat(new Color(0.98f, 0.55f, 0.15f)), roll: 10f);
            return H;
        }

        float Mill()
        {
            float h = H * 0.7f, z = D * 0.1f;
            Block(new Vector3(0f, 0f, z), W * 0.85f, D * 0.6f, h, Brick);
            for (int s = 0; s < 3; s++)
                Gable(h, D * 0.62f, W * 0.28f, Mat(Roof), (s - 1f) * W * 0.28f, z, true);
            float chimney = H * 1.4f + 0.2f;
            Cyl(new Vector3(W * 0.32f, 0f, -D * 0.25f), 0.07f, chimney, Mat(Brick));
            Cyl(new Vector3(W * 0.32f, chimney - 0.05f, -D * 0.25f), 0.075f, 0.03f, Mat(White));
            return chimney;
        }

        float WhiteHouse()
        {
            float h = H * 0.75f;
            Block(Vector3.zero, W * 0.95f, D * 0.6f, h, White);
            Columns(-D * 0.3f - 0.05f, W * 0.4f, h * 0.8f, 4, Mat(White));
            Cube(new Vector3(0f, h + 0.015f, 0f), new Vector3(W * 0.97f, 0.03f, D * 0.62f), Mat(White));
            Cyl(new Vector3(0f, h, 0f), 0.008f, 0.2f, Mat(Metal));
            Cube(new Vector3(0.05f, h + 0.17f, 0f), new Vector3(0.09f, 0.05f, 0.004f), Mat(Red));
            Cube(new Vector3(0.025f, h + 0.18f, -0.003f), new Vector3(0.035f, 0.025f, 0.004f), Mat(new Color(0.15f, 0.25f, 0.6f)));
            return h + 0.21f;
        }

        float LuxuryTower()
        {
            float t = H * 1.3f + 0.25f;
            Block(Vector3.zero, W * 0.7f, D * 0.7f, t, new Color(0.62f, 0.78f, 0.88f));
            for (float y = 0.15f; y < t - 0.05f; y += 0.15f)
                Cube(new Vector3(0f, y, 0f), new Vector3(W * 0.73f, 0.01f, D * 0.73f), Mat(White));
            Cube(new Vector3(0f, t + 0.01f, 0f), new Vector3(W * 0.7f, 0.02f, D * 0.7f), Mat(Leaf));
            foreach (float x in new[] { -W * 0.15f, W * 0.15f })
                Ball(new Vector3(x, t + 0.06f, 0f), Vector3.one * 0.08f, Mat(Leaf));
            Ball(new Vector3(-W * 0.4f, 0.05f, -D * 0.35f), Vector3.one * 0.08f, Mat(Leaf));
            return t + 0.1f;
        }

        float Casino()
        {
            float h = H * 1.1f, dome = W * 0.5f, front = -D * 0.375f - 0.05f;
            Block(Vector3.zero, W * 0.9f, D * 0.75f, h, new Color(0.96f, 0.92f, 0.82f));
            Cube(new Vector3(0f, h, 0f), new Vector3(W * 0.92f, 0.03f, D * 0.77f), Mat(Gold));
            Ball(new Vector3(0f, h, 0f), new Vector3(dome, dome * 0.9f, dome), Mat(Gold));
            Cyl(new Vector3(0f, h + dome * 0.44f, 0f), 0.012f, 0.06f, Mat(Gold));
            float marquee = Mathf.Min(0.25f, h * 0.5f);
            Cube(new Vector3(0f, marquee, front), new Vector3(W * 0.8f, 0.06f, 0.1f), Mat(Red));
            for (int n = 0; n < 5; n++)
                Ball(new Vector3((n - 2f) * W * 0.16f, marquee, front - 0.052f), Vector3.one * 0.016f, Mat(new Color(1f, 0.95f, 0.7f)));
            Cube(new Vector3(0f, 0.006f, -D * 0.45f), new Vector3(W, 0.012f, 0.1f), Mat(Wood));
            return h + dome * 0.44f + 0.06f;
        }

        // ---- pieces ----

        /// <summary>Unowned colors are washed out and mortgaged ones gray, so status reads at a glance.</summary>
        Color Tone(Color c) =>
            gray ? Color.Lerp(c, new Color(0.45f, 0.45f, 0.47f), 0.8f)
            : faded ? Color.Lerp(c, new Color(0.80f, 0.80f, 0.78f), 0.55f)
            : c;

        Material Mat(Color c) => kit.Lit(Tone(c), 0f, 0.25f);

        Material Wall(Color c, float width, float height) => kit.Facade(Tone(c), width, height, facade);

        GameObject Cube(Vector3 position, Vector3 size, Material m, float yaw = 0f, float pitch = 0f, float roll = 0f)
        {
            var g = kit.Box(holder, m, position, size);
            g.transform.localRotation = Quaternion.Euler(pitch, yaw, roll);
            return g;
        }

        /// <summary>An upright cylinder standing on <paramref name="basePosition"/>.</summary>
        void Cyl(Vector3 basePosition, float diameter, float height, Material m) => kit.Cylinder(holder, m, basePosition, diameter, height);

        void Ball(Vector3 center, Vector3 size, Material m) => kit.Ball(holder, m, center, size);

        /// <summary>A windowed block standing on <paramref name="basePosition"/>.</summary>
        void Block(Vector3 basePosition, float width, float depth, float height, Color c) =>
            Cube(basePosition + Vector3.up * (height / 2f), new Vector3(width, height, depth), Wall(c, width, height));

        /// <summary>
        /// A pitched roof on top of a block at height y: a cube turned 45 degrees with its lower half inside the block.
        /// The ridge runs along X (or along Z when <paramref name="ridgeAlongZ"/>); <paramref name="length"/> is the ridge
        /// length and <paramref name="span"/> the width it covers, which also sets the roof's height (span / 2).
        /// </summary>
        void Gable(float y, float length, float span, Material m, float x = 0f, float z = 0f, bool ridgeAlongZ = false)
        {
            float s = span / Mathf.Sqrt(2f);
            if (ridgeAlongZ) Cube(new Vector3(x, y, z), new Vector3(s, s, length), m, roll: 45f);
            else Cube(new Vector3(x, y, z), new Vector3(length, s, s), m, pitch: 45f);
        }

        /// <summary>A row of columns across the front with a slab on top.</summary>
        void Columns(float z, float span, float height, int count, Material m)
        {
            for (int n = 0; n < count; n++)
            {
                float x = count == 1 ? 0f : Mathf.Lerp(-span / 2f, span / 2f, n / (count - 1f));
                Cyl(new Vector3(x, 0f, z), Mathf.Max(0.02f, span * 0.07f), height, m);
            }
            Cube(new Vector3(0f, height + 0.012f, z), new Vector3(span * 1.15f, 0.025f, 0.07f), m);
        }
    }
}
