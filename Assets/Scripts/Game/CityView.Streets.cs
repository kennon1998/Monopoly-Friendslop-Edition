using System.Collections.Generic;
using UnityEngine;

namespace Monopoly.Game
{
    /// <summary>
    /// The streets: strips of road surface (Resources/Materials/Road, ambientCG Road014C with its normal map) laid
    /// along every street between the lots, with the wear tracks running the way the street does, and painted
    /// markings on top (dashed white center lines downtown, a double yellow line on the dice street, zebra
    /// crosswalks at every intersection). Each is one mesh.
    /// </summary>
    public sealed partial class CityView
    {
        /// <summary>The road surface copied from Resources/Materials/Road (destroyed with the city).</summary>
        Material road;

        const float StreetY = Base + 0.002f, PaintY = Base + 0.0035f;

        /// <summary>Center and width of the street on grid line k (1 to 8; 1 and 8 are the wider dice streets).</summary>
        static (float center, float width) StreetLine(int k)
        {
            if (k == 1 || k == Cells - 1)
            {
                // From the frontage pads' back edge to the first downtown pad.
                float from = RingPadTo * TileW, to = (1f + (1f - Pad) / 2f) * TileW;
                float c = -Half + (from + to) / 2f;
                return (k == 1 ? c : -c, to - from);
            }
            return (-Half + k * TileW, (1f - Pad) * TileW);
        }

        void BuildStreets()
        {
            var template = Resources.Load<Material>("Materials/Road");
            if (template == null) return;
            road = new Material(template);

            var surface = new MeshData();
            var white = new MeshData();
            var yellow = new MeshData();
            float lo = StreetLine(1).center - StreetLine(1).width / 2f, hi = -lo;

            for (int k = 1; k < Cells; k++)
            {
                var (c, w) = StreetLine(k);
                // The street along Z runs the full length; the ones along X fill in between them.
                surface.Quad(c - w / 2f, c + w / 2f, lo, hi, StreetY, alongZ: true, uvWidth: w);
                for (int m = 1; m < Cells - 1; m++)
                {
                    var (a, aw) = StreetLine(m);
                    var (b, bw) = StreetLine(m + 1);
                    float s0 = a + aw / 2f, s1 = b - bw / 2f;
                    surface.Quad(s0, s1, c - w / 2f, c + w / 2f, StreetY, alongZ: false, uvWidth: w);
                    Markings(k, c, w, s0, s1, white, yellow);
                }
            }

            Mesh(surface, "Streets", road);
            Mesh(white, "Markings", kit.Lit(new Color(0.95f, 0.95f, 0.92f), 0f, 0.35f));
            Mesh(yellow, "Yellow Lines", kit.Lit(new Color(0.96f, 0.78f, 0.15f), 0f, 0.35f));
            // The base under the lots, seen in the alleys between the frontage lots.
            asphalt = new Material(road) { mainTextureScale = new Vector2(Half * 2f / 0.6f, Half * 2f / 0.6f) };
            extraMaterials.Add(asphalt);
        }

        /// <summary>
        /// Paint for one block of the street on line k (center c, width w) between s0 and s1 along it, drawn twice:
        /// once for the street along Z and once, mirrored, for the street along X.
        /// </summary>
        static void Markings(int k, float c, float w, float s0, float s1, MeshData white, MeshData yellow)
        {
            bool dice = k == 1 || k == Cells - 1;
            const float walk = 0.05f, stripe = 0.012f, gap = 0.014f;
            for (int axis = 0; axis < 2; axis++)
            {
                bool alongZ = axis == 0;
                void Rect(MeshData m, float across0, float across1, float along0, float along1)
                {
                    if (alongZ) m.Quad(across0, across1, along0, along1, PaintY, true, 1f);
                    else m.Quad(along0, along1, across0, across1, PaintY, false, 1f);
                }
                if (dice)
                {
                    // Double yellow line, unbroken.
                    Rect(yellow, c - 0.009f, c - 0.004f, s0, s1);
                    Rect(yellow, c + 0.004f, c + 0.009f, s0, s1);
                    continue;
                }
                // Zebra crosswalks at both ends, then a dashed center line between them.
                for (float x = c - w / 2f + gap; x + stripe <= c + w / 2f - gap / 2f; x += stripe + gap)
                {
                    Rect(white, x, x + stripe, s0 + 0.008f, s0 + 0.008f + walk);
                    Rect(white, x, x + stripe, s1 - 0.008f - walk, s1 - 0.008f);
                }
                float from = s0 + walk + 0.03f, to = s1 - walk - 0.03f;
                const float dash = 0.055f, space = 0.045f;
                int n = Mathf.Max(1, Mathf.FloorToInt((to - from + space) / (dash + space)));
                float start = (from + to) / 2f - (n * (dash + space) - space) / 2f;
                for (int i = 0; i < n; i++)
                {
                    float a = start + i * (dash + space);
                    Rect(white, c - 0.004f, c + 0.004f, a, a + dash);
                }
            }
        }

        GameObject Mesh(MeshData data, string name, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            var mesh = data.ToMesh(name);
            extraMeshes.Add(mesh);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        /// <summary>Flat quads facing up, collected into one mesh.</summary>
        sealed class MeshData
        {
            readonly List<Vector3> vertices = new List<Vector3>();
            readonly List<Vector2> uvs = new List<Vector2>();
            readonly List<int> triangles = new List<int>();

            /// <summary>
            /// The rectangle x0..x1 by z0..z1 at height y. Its texture runs along Z (or X), one copy across
            /// <paramref name="uvWidth"/> units and square copies along the street.
            /// </summary>
            public void Quad(float x0, float x1, float z0, float z1, float y, bool alongZ, float uvWidth)
            {
                if (x1 <= x0 || z1 <= z0) return;
                int i = vertices.Count;
                vertices.Add(new Vector3(x0, y, z0));
                vertices.Add(new Vector3(x0, y, z1));
                vertices.Add(new Vector3(x1, y, z1));
                vertices.Add(new Vector3(x1, y, z0));
                foreach (var v in vertices.GetRange(i, 4))
                    uvs.Add(alongZ ? new Vector2((v.x - x0) / uvWidth, v.z / uvWidth) : new Vector2((v.z - z0) / uvWidth, v.x / uvWidth));
                triangles.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }

            public Mesh ToMesh(string name)
            {
                var m = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                m.SetVertices(vertices);
                m.SetUVs(0, uvs);
                m.SetTriangles(triangles, 0);
                m.RecalculateNormals();
                m.RecalculateTangents();
                m.RecalculateBounds();
                return m;
            }
        }
    }
}
