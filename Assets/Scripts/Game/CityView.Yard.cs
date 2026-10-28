using System.Collections.Generic;
using UnityEngine;

namespace Monopoly.Game
{
    /// <summary>
    /// A property lot's garden, rebuilt with its building so it grows with development (like Monopoly Plus, where an
    /// upgraded lot gets a grander setting, not just a taller building):
    /// <list type="bullet">
    /// <item>For sale or mortgaged: an unkempt lawn with tufts of long grass and a straggly bush or two.</item>
    /// <item>Owned: clipped shrubs at the front corners and a low hedge along the back.</item>
    /// <item>1 house: flower borders down both sides. 2: small trees at the back corners. 3: lamps either side of
    /// the door and topiary. 4: tall clipped hedges framing the lot.</item>
    /// <item>Hotel: a red carpet to the door between gold lamps and two flagpoles flying the owner's color.</item>
    /// </list>
    /// Plus the owner's plaque on the front of the plinth: a panel in their color with their token on it. Each garden
    /// is baked into a few meshes under the building, destroyed with it.
    /// </summary>
    public sealed partial class CityView
    {
        /// <summary>Token pictures for the owner plaques (set by <see cref="BoardView"/> once rendered).</summary>
        public Texture OwnerIcons;
        /// <summary>Texture coordinates of a player's picture in <see cref="OwnerIcons"/>.</summary>
        public System.Func<int, Rect> OwnerIconRect;

        readonly Dictionary<int, Material> plaqueIcons = new Dictionary<int, Material>();

        /// <summary>Destroys the meshes baked for one garden when its building goes.</summary>
        sealed class OwnedMeshes : MonoBehaviour
        {
            public readonly List<Mesh> Meshes = new List<Mesh>();
            void OnDestroy() { foreach (var m in Meshes) Destroy(m); }
        }

        void BuildYard(Transform holder, int index, Lot lot, int level, int owner, bool mortgaged, bool garden)
        {
            // Lawn extents in the holder's frame (x along the street, -z toward the tile), inside the coping.
            float hx, z0, z1;
            if (lot.Corner) { hx = lot.Width * 0.725f - 0.02f; z0 = -hx; z1 = hx; }
            else { hx = Pad * TileW / 2f - 0.02f; z0 = -0.33f * TileW + 0.02f; z1 = 0.35f * TileW - 0.02f; }
            float bx = lot.Width / 2f;
            // Small lots and the stations / utilities (whose models fill the plinth) get only the corner planting.
            bool room = garden && !lot.Corner;
            float sx = (bx + hx) / 2f, margin = hx - bx;
            int seed = index * 7919;
            var b = new Batcher();
            int flower = Mathf.Abs(seed) % flowerMats.Length;

            if (owner < 0 || mortgaged)
            {
                // Unkempt: long grass and a couple of straggly bushes.
                for (int n = 0; n < 14; n++)
                {
                    float u = Hash01(seed, n), v = Hash01(seed, n + 50);
                    var p = new Vector3(Mathf.Lerp(-hx, hx, u), 0.012f, Mathf.Lerp(z0, z1, v));
                    if (Mathf.Abs(p.x) < bx && p.z > z0 + 0.06f && p.z < bx) continue;
                    b.Box(shrub2Mat, p, new Vector3(0.006f, 0.024f, 0.006f), Quaternion.Euler(Hash01(seed, n + 9) * 30f - 15f, u * 360f, 0f), false);
                }
                b.Ball(shrubMat, new Vector3(-hx + 0.04f, 0.02f, z1 - 0.04f), new Vector3(0.06f, 0.04f, 0.05f));
                if (room) b.Ball(shrub2Mat, new Vector3(hx - 0.05f, 0.016f, z0 + 0.05f), new Vector3(0.05f, 0.032f, 0.045f), false);
                Bake(b, holder);
                return;
            }

            // Owned: clipped shrubs at the front corners, a low hedge along the back.
            foreach (float s in new[] { -1f, 1f })
                b.Ball(shrubMat, new Vector3(s * (hx - 0.035f), 0.028f, z0 + 0.035f), new Vector3(0.055f, 0.05f, 0.055f));
            if (room) b.Box(hedgeMat, new Vector3(0f, 0.018f, z1 - 0.02f), new Vector3(hx * 2f - 0.02f, 0.036f, 0.03f));

            if (level >= 1)
            {
                // Flower borders down both sides.
                foreach (float s in room ? new[] { -1f, 1f } : new[] { 1f })
                {
                    float x = room ? s * sx : 0f, len = room ? (z1 - z0) * 0.62f : hx * 1.2f;
                    float zc = room ? (z0 + z1) / 2f : z1 - 0.03f;
                    var bed = room ? new Vector3(margin * 0.75f, 0.004f, len) : new Vector3(len, 0.004f, 0.04f);
                    b.Box(mulchMat, new Vector3(x, 0.001f, zc), bed, castShadows: false);
                    int count = Mathf.RoundToInt((room ? len : len) / 0.03f);
                    for (int n = 0; n < count; n++)
                    {
                        float t = (n + 0.5f) / count - 0.5f;
                        var p = room ? new Vector3(x + (n % 2 == 0 ? -1f : 1f) * margin * 0.18f, 0.012f, zc + t * len)
                                     : new Vector3(t * len, 0.012f, zc + (n % 2 == 0 ? -0.008f : 0.008f));
                        b.Ball(flowerMats[(flower + n % 2) % flowerMats.Length], p, Vector3.one * 0.02f, false);
                    }
                }
            }
            if (level >= 2 && room)
            {
                // Two small trees at the back corners (they sway with the rest).
                foreach (float s in new[] { -1f, 1f })
                {
                    var t = holder.TransformPoint(new Vector3(s * (hx - 0.04f), 0f, z1 - 0.045f));
                    YardTree(holder, t, 0.15f);
                }
            }
            if (level >= 3)
            {
                // Lamps either side of the door, topiary balls on stems.
                foreach (float s in new[] { -1f, 1f })
                {
                    var p = new Vector3(s * Mathf.Min(bx * 0.55f, hx - 0.06f), 0f, z0 + 0.03f);
                    var gold = level == 5 ? kit.Lit(new Color(0.95f, 0.78f, 0.3f), 0.8f, 0.6f) : darkGreenMat;
                    b.Cylinder(gold, p, 0.01f, 0.11f, false);
                    b.Ball(lampGlobeMat, p + Vector3.up * 0.118f, Vector3.one * 0.022f, false);
                    if (room)
                    {
                        var topiary = new Vector3(s * sx, 0f, z0 + 0.09f);
                        b.Box(copingMat, topiary + Vector3.up * 0.012f, new Vector3(0.04f, 0.024f, 0.04f));
                        b.Cylinder(woodMat, topiary + Vector3.up * 0.024f, 0.005f, 0.03f, false);
                        b.Ball(hedgeMat, topiary + Vector3.up * 0.065f, Vector3.one * 0.04f);
                    }
                }
            }
            if (level >= 4 && room)
            {
                // Tall clipped hedges framing the sides.
                foreach (float s in new[] { -1f, 1f })
                    b.Box(hedgeMat, new Vector3(s * (hx - 0.012f), 0.03f, (z0 + z1) / 2f + 0.05f), new Vector3(0.022f, 0.06f, (z1 - z0) * 0.7f));
            }
            if (level == 5 && !mortgaged)
            {
                // Premiere-night searchlights at the front corners, sweeping the sky.
                foreach (float s in new[] { -1f, 1f })
                    Searchlight(holder, holder.TransformPoint(new Vector3(s * (hx - 0.05f), 0.03f, z0 + 0.05f)), 0.01f, new Vector3(0f, 1f, 0.45f), 3.2f, 0.45f);
            }
            if (level == 5)
            {
                // Hotel: a red carpet to the door and two flagpoles in the owner's color.
                b.Box(kit.Lit(new Color(0.72f, 0.08f, 0.1f), 0f, 0.3f), new Vector3(0f, 0.002f, (z0 - 0.005f + -bx) / 2f), new Vector3(0.07f, 0.004f, Mathf.Max(0.02f, -bx - z0 + 0.005f)), castShadows: false);
                foreach (float s in new[] { -1f, 1f })
                {
                    var foot = new Vector3(s * (hx - 0.02f), 0f, z0 + 0.02f);
                    b.Cylinder(lampGlobeMat, foot, 0.008f, 0.3f, false);
                    var pivot = new GameObject("Flag").transform;
                    pivot.SetParent(holder, false);
                    pivot.localPosition = foot + Vector3.up * 0.28f;
                    kit.Box(pivot, kit.Lit(BoardView.PlayerColors[owner], 0f, 0.3f), new Vector3(-s * 0.035f, -0.02f, 0f), new Vector3(0.07f, 0.045f, 0.003f));
                    dangling.Add((pivot, Vector3.up, 14f, 2.6f, Phase(pivot.position)));
                }
            }
            Bake(b, holder);
        }

        void YardTree(Transform holder, Vector3 at, float size)
        {
            int before = swaying.Count;
            Tree(at, size, 0.8f);
            // Parent it to the building so it comes and goes (and rises) with it.
            if (swaying.Count > before) swaying[swaying.Count - 1].tree.SetParent(holder, true);
        }

        void Bake(Batcher b, Transform holder)
        {
            var owned = holder.gameObject.AddComponent<OwnedMeshes>();
            b.Bake(holder, "Garden", owned.Meshes);
        }

        /// <summary>A plaque on the front of the plinth: a panel in the owner's color with their token on a white disc.</summary>
        void OwnerPlaque(Transform holder, Lot lot, int owner)
        {
            float front = lot.Corner ? -lot.Width * 0.725f : -0.33f * TileW;
            var plaque = new GameObject("Owner Plaque").transform;
            plaque.SetParent(holder, false);
            plaque.localPosition = new Vector3(0f, -(LotTop - WalkTop) / 2f + 0.012f, front - 0.012f);
            var color = BoardView.PlayerColors[owner];
            kit.Box(plaque, kit.Lit(Color.Lerp(color, Color.black, 0.35f), 0.2f, 0.5f), Vector3.zero, new Vector3(0.2f, 0.07f, 0.012f));
            kit.Box(plaque, kit.Lit(color, 0f, 0.45f), new Vector3(0f, 0f, -0.0035f), new Vector3(0.19f, 0.06f, 0.006f));
            var disc = kit.Primitive(PrimitiveType.Cylinder, white, plaque);
            disc.transform.localPosition = new Vector3(0f, 0f, -0.0075f);
            disc.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            disc.transform.localScale = new Vector3(0.062f, 0.001f, 0.062f);
            if (OwnerIcons == null || OwnerIconRect == null) return;
            if (!plaqueIcons.TryGetValue(owner, out var icon) || icon == null)
            {
                var template = Resources.Load<Material>("Materials/IconTemplate");
                icon = template != null ? new Material(template) : new Material(white);
                var r = OwnerIconRect(owner);
                icon.mainTexture = OwnerIcons;
                icon.mainTextureScale = new Vector2(r.width, r.height);
                icon.mainTextureOffset = new Vector2(r.x, r.y);
                plaqueIcons[owner] = icon;
                extraMaterials.Add(icon);
            }
            var quad = kit.Primitive(PrimitiveType.Quad, icon, plaque);
            quad.transform.localPosition = new Vector3(0f, 0.002f, -0.0095f);
            quad.transform.localScale = new Vector3(0.062f, 0.062f, 1f);
            quad.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        static float Hash01(int seed, int n)
        {
            unchecked
            {
                uint h = (uint)(seed * 374761393 + n * 668265263);
                h = (h ^ (h >> 13)) * 1274126177;
                return ((h ^ (h >> 16)) & 0xFFFFFF) / 16777216f;
            }
        }
    }
}
