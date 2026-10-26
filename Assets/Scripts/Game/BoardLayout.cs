using UnityEngine;

namespace Monopoly.Game
{
    /// <summary>
    /// Tile geometry measured from Resources/Art/MonopolySet/Monopoly Board US.png (4800 px square, an upscale of
    /// the US board with a thin outer frame).
    /// The board lies on the XZ plane centered at the origin; image top is +Z, GO is at +X -Z.
    /// </summary>
    public static class BoardLayout
    {
        public const float BoardSize = 14f;

        /// <summary>Board size relative to the original 10 unit board; camera framing and props scale by it.</summary>
        public const float Scale = BoardSize / 10f;

        const float ImagePx = 4800f;
        const float Outer0 = 18f, Inner0 = 609f, Inner1 = 4188f, Outer1 = 4781f;
        const float TileWidth = (Inner1 - Inner0) / 9f;
        const float TileDepth = Outer1 - Inner1;
        const float ColorBarDepth = 121f;
        /// <summary>Pixel offsets below were tuned on a board whose tiles were 191 px deep; this rescales them.</summary>
        const float K = TileDepth / 191f;

        /// <summary>Jail cell (orange square) and the Just Visiting strip in the bottom left corner.</summary>
        static readonly Vector2 JailCell = new Vector2(383f, 4413f);
        const float VisitingStripY = 4708f;

        public static float TileWidthWorld => TileWidth / ImagePx * BoardSize;

        /// <summary>Half the width of the open square inside the ring of tiles.</summary>
        public static float InnerHalfWorld => (Inner1 - Inner0) / 2f / ImagePx * BoardSize;

        /// <summary>The point on the board's inner edge in the middle of tile i (side tiles only).</summary>
        public static Vector3 InnerEdgePoint(int i)
        {
            var p = OnTilePx(i, 0f, 0f);
            return PxToWorld(p.x, p.y);
        }

        public static Vector3 PxToWorld(float x, float y) =>
            new Vector3((x / ImagePx - 0.5f) * BoardSize, 0f, (0.5f - y / ImagePx) * BoardSize);

        public static bool IsCorner(int i) => i % 10 == 0;

        /// <summary>0 bottom, 1 left, 2 top, 3 right (corners belong to the side they start).</summary>
        public static int Side(int i) => (i / 10) % 4;

        /// <summary>Tile center in image pixels.</summary>
        static Vector2 CenterPx(int i)
        {
            switch (i)
            {
                case 0: return new Vector2((Inner1 + Outer1) / 2, (Inner1 + Outer1) / 2);
                case 10: return new Vector2((Outer0 + Inner0) / 2, (Inner1 + Outer1) / 2);
                case 20: return new Vector2((Outer0 + Inner0) / 2, (Outer0 + Inner0) / 2);
                case 30: return new Vector2((Inner1 + Outer1) / 2, (Outer0 + Inner0) / 2);
            }
            int k = i % 10;
            switch (Side(i))
            {
                case 0: return new Vector2(Inner1 - (k - 0.5f) * TileWidth, (Inner1 + Outer1) / 2);
                case 1: return new Vector2((Outer0 + Inner0) / 2, Inner1 - (k - 0.5f) * TileWidth);
                case 2: return new Vector2(Inner0 + (k - 0.5f) * TileWidth, (Outer0 + Inner0) / 2);
                default: return new Vector2((Inner1 + Outer1) / 2, Inner0 + (k - 0.5f) * TileWidth);
            }
        }

        /// <summary>
        /// A point on a side tile: along runs -0.5..0.5 across the tile width (in movement order),
        /// depth is pixels outward from the board's inner edge (the color bar is 0..ColorBarDepth).
        /// </summary>
        static Vector2 OnTilePx(int i, float along, float depth)
        {
            var c = CenterPx(i);
            switch (Side(i))
            {
                case 0: return new Vector2(c.x - along * TileWidth, Inner1 + depth);
                case 1: return new Vector2(Inner0 - depth, c.y - along * TileWidth);
                case 2: return new Vector2(c.x + along * TileWidth, Inner0 - depth);
                default: return new Vector2(Inner1 + depth, c.y + along * TileWidth);
            }
        }

        public static Vector3 TileCenter(int i)
        {
            var c = CenterPx(i);
            return PxToWorld(c.x, c.y);
        }

        /// <summary>Where player slot (0-5) stands on a tile. Each player keeps its own slot so tokens never overlap.</summary>
        public static Vector3 TokenSpot(int i, int slot, bool inJail = false)
        {
            if (i == 10)
            {
                if (inJail)
                {
                    // Spaced so a jail cage (0.38 units) fits over each token without overlapping its neighbors.
                    var off = new Vector2((slot % 3 - 1) * 42f * K, (slot / 3 - 0.5f) * 44f * K);
                    return PxToWorld(JailCell.x + off.x, JailCell.y + off.y);
                }
                return PxToWorld(100f + slot * 95f, VisitingStripY);
            }
            if (IsCorner(i))
            {
                var c = CenterPx(i);
                return PxToWorld(c.x + (slot % 3 - 1) * 48f * K, c.y + (slot / 3 - 0.5f) * 56f * K);
            }
            float along = (slot % 3 - 1) * 0.28f;
            float depth = (slot < 3 ? 95f : 150f) * K;
            var p = OnTilePx(i, along, depth);
            return PxToWorld(p.x, p.y);
        }

        /// <summary>House n (0-3) of count on the color bar, or the hotel when count is 1.</summary>
        public static Vector3 BuildingSpot(int i, int n, int count)
        {
            float along = count == 1 ? 0f : (n - (count - 1) / 2f) * 0.24f;
            var p = OnTilePx(i, along, ColorBarDepth / 2f);
            return PxToWorld(p.x, p.y);
        }

        /// <summary>Center of the color bar (for the mortgage cover).</summary>
        public static Vector3 ColorBarCenter(int i)
        {
            var p = OnTilePx(i, 0f, ColorBarDepth / 2f);
            return PxToWorld(p.x, p.y);
        }

        /// <summary>Center of the thin owner strip along the tile's outer edge.</summary>
        public static Vector3 OwnerStripCenter(int i)
        {
            var p = OnTilePx(i, 0f, TileDepth - 10f * K);
            return PxToWorld(p.x, p.y);
        }

        public static float ColorBarDepthWorld => ColorBarDepth / ImagePx * BoardSize;

        /// <summary>Rotation that lines a flat strip up with the tile's width.</summary>
        public static Quaternion TileRotation(int i) => Quaternion.Euler(0f, Side(i) % 2 == 0 ? 0f : 90f, 0f);

        /// <summary>Direction of travel along the side this tile is on.</summary>
        public static Vector3 TravelDirection(int i)
        {
            switch (Side(i))
            {
                case 0: return Vector3.left;
                case 1: return Vector3.forward;
                case 2: return Vector3.right;
                default: return Vector3.back;
            }
        }
    }
}
