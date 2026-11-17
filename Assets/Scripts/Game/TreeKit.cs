using System.Collections.Generic;
using UnityEngine;

namespace Monopoly.Game
{
    /// <summary>
    /// Stylized trees, Monopoly Plus style, read from the Blender models in Trees.fbx (<see cref="Load"/>), or, when
    /// that file is missing, made in code: a tapered trunk with a branch or two under a lumpy canopy of
    /// overlapping leaf blobs (round broadleaves in several shapes), or stacked, ragged tiers (conifers). Each kind is
    /// one mesh with two submeshes (bark, leaves), built once and shared by every tree in the city and its world, so a
    /// tree costs one renderer. Meshes are 0.2 units tall with their base at the origin, like the old tree models.
    /// The cache survives Play sessions (no domain reload), so it is HideAndDontSave and rebuilt if destroyed.
    /// </summary>
    public static class TreeKit
    {
        public const int Kinds = 6;
        const float Height = 0.2f;

        static Mesh[] meshes;

        /// <summary>Leaf colors per kind: three summer greens, a yellow-green, a blue-green conifer, a dark conifer.</summary>
        public static readonly Color[] Leaves =
        {
            new Color(0.27f, 0.58f, 0.24f), new Color(0.36f, 0.64f, 0.22f), new Color(0.20f, 0.50f, 0.27f),
            new Color(0.55f, 0.70f, 0.22f), new Color(0.18f, 0.44f, 0.33f), new Color(0.14f, 0.36f, 0.22f),
        };

        public static readonly Color Bark = new Color(0.42f, 0.29f, 0.19f);

        public static Mesh Get(int kind)
        {
            if (meshes == null || meshes.Length != Kinds) meshes = new Mesh[Kinds];
            kind = (kind % Kinds + Kinds) % Kinds;
            if (meshes[kind] == null) meshes[kind] = Load("Tree" + kind) ?? Build(kind);
            return meshes[kind];
        }

        /// <summary>
        /// The Blender model <paramref name="group"/> from Resources/Art/CityModels/Trees.fbx (Tools~/Blender/city_trees.py),
        /// copied into a mesh in this kit's layout (base at the origin, submesh 0 bark, 1 leaves), or null when missing.
        /// </summary>
        static Mesh Load(string group)
        {
            var file = Resources.Load<GameObject>("Art/CityModels/Trees");
            var node = file != null ? file.transform.Find(group) : null;
            var filter = node != null ? node.GetComponentInChildren<MeshFilter>() : null;
            var source = filter != null ? filter.sharedMesh : null;
            var renderer = filter != null ? filter.GetComponent<MeshRenderer>() : null;
            var mats = renderer != null ? renderer.sharedMaterials : null;
            if (source == null || !source.isReadable || source.subMeshCount != 2 || mats == null || mats.Length != 2) return null;
            // The import keeps Blender's slot order (bark first); remap by name in case it ever doesn't.
            int bark = mats[1] != null && mats[1].name.StartsWith("C_bark") ? 1 : 0;
            // Bake any node transform the import left between the group and its mesh.
            var m = node.worldToLocalMatrix * filter.transform.localToWorldMatrix;
            var vertices = source.vertices;
            var normals = source.normals;
            for (int i = 0; i < vertices.Length; i++)
            {
                vertices[i] = m.MultiplyPoint3x4(vertices[i]);
                if (i < normals.Length) normals[i] = m.MultiplyVector(normals[i]).normalized;
            }
            var mesh = new Mesh { name = group, hideFlags = HideFlags.HideAndDontSave };
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = source.uv;
            mesh.subMeshCount = 2;
            mesh.SetTriangles(source.GetTriangles(bark), 0);
            mesh.SetTriangles(source.GetTriangles(1 - bark), 1);
            mesh.RecalculateBounds();
            return mesh;
        }

        static Mesh Build(int kind)
        {
            var rnd = new System.Random(91 + kind * 17);
            var bark = new Part();
            var leaves = new Part();
            bool conifer = kind >= 4;
            if (conifer)
            {
                Trunk(bark, Vector3.zero, Vector3.up * 0.06f, 0.012f, 0.008f, 6);
                // Four ragged tiers, wide at the bottom, each a jagged cone.
                float y = 0.035f;
                for (int t = 0; t < 4; t++)
                {
                    float r = Mathf.Lerp(0.07f, 0.025f, t / 3f), h = Mathf.Lerp(0.07f, 0.05f, t / 3f);
                    Cone(leaves, new Vector3(0f, y, 0f), r, h, 9, rnd);
                    y += h * 0.55f;
                }
            }
            else
            {
                float trunkTop = kind == 3 ? 0.07f : 0.085f;
                Trunk(bark, Vector3.zero, new Vector3(0.004f, trunkTop, 0f), 0.013f, 0.008f, 6);
                Trunk(bark, new Vector3(0.002f, trunkTop * 0.7f, 0f), new Vector3(0.035f, trunkTop + 0.025f, 0.01f), 0.006f, 0.004f, 5);
                Trunk(bark, new Vector3(0.002f, trunkTop * 0.75f, 0f), new Vector3(-0.03f, trunkTop + 0.02f, -0.015f), 0.005f, 0.0035f, 5);
                // The canopy: a big central blob and smaller ones around and above it, each lumpy.
                int blobs = kind == 1 ? 7 : kind == 3 ? 4 : 6;
                float spread = kind == 2 ? 0.045f : 0.038f, size = kind == 3 ? 0.06f : 0.05f;
                Blob(leaves, new Vector3(0f, trunkTop + 0.045f, 0f), size * 1.1f, rnd);
                for (int b = 0; b < blobs; b++)
                {
                    float a = b * Mathf.PI * 2f / blobs + (float)rnd.NextDouble() * 0.6f;
                    float up = (float)rnd.NextDouble() * 0.04f;
                    var c = new Vector3(Mathf.Cos(a) * spread, trunkTop + 0.03f + up, Mathf.Sin(a) * spread);
                    Blob(leaves, c, size * (0.62f + (float)rnd.NextDouble() * 0.3f), rnd);
                }
                Blob(leaves, new Vector3(0.006f, trunkTop + 0.085f, -0.004f), size * 0.75f, rnd);
            }

            var mesh = new Mesh { name = "Tree " + kind, hideFlags = HideFlags.HideAndDontSave };
            var vertices = new List<Vector3>(bark.V);
            vertices.AddRange(leaves.V);
            var normals = new List<Vector3>(bark.N);
            normals.AddRange(leaves.N);
            // Normalize to the standard tree height, base at the origin.
            float top = 0f;
            foreach (var v in vertices) top = Mathf.Max(top, v.y);
            float k = Height / top;
            for (int i = 0; i < vertices.Count; i++) vertices[i] *= k;
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(bark.T, 0);
            var leafTris = new List<int>(leaves.T.Count);
            foreach (int t in leaves.T) leafTris.Add(t + bark.V.Count);
            mesh.SetTriangles(leafTris, 1);
            mesh.SetUVs(0, new List<Vector2>(new Vector2[vertices.Count]));
            mesh.RecalculateBounds();
            return mesh;
        }

        sealed class Part
        {
            public readonly List<Vector3> V = new List<Vector3>(), N = new List<Vector3>();
            public readonly List<int> T = new List<int>();
        }

        /// <summary>A tapered n-sided cylinder from <paramref name="a"/> to <paramref name="b"/>.</summary>
        static void Trunk(Part p, Vector3 a, Vector3 b, float r0, float r1, int sides)
        {
            var axis = (b - a).normalized;
            var side = Vector3.Cross(axis, Mathf.Abs(axis.y) > 0.9f ? Vector3.forward : Vector3.up).normalized;
            var other = Vector3.Cross(axis, side);
            int s = p.V.Count;
            for (int i = 0; i < sides; i++)
            {
                float t = i * Mathf.PI * 2f / sides;
                var d = side * Mathf.Cos(t) + other * Mathf.Sin(t);
                p.V.Add(a + d * r0); p.N.Add(d);
                p.V.Add(b + d * r1); p.N.Add(d);
            }
            for (int i = 0; i < sides; i++)
            {
                int i0 = s + 2 * i, i1 = s + 2 * ((i + 1) % sides);
                p.T.AddRange(new[] { i0, i0 + 1, i1 + 1, i0, i1 + 1, i1 });
            }
        }

        /// <summary>A lumpy leaf ball: an icosphere (one subdivision) with its points pushed in and out a little.</summary>
        static void Blob(Part p, Vector3 center, float radius, System.Random rnd)
        {
            var (verts, tris) = Icosphere();
            int s = p.V.Count;
            var squash = new Vector3(1f, 0.82f, 1f);
            foreach (var v in verts)
            {
                float lump = 1f + ((float)rnd.NextDouble() - 0.5f) * 0.28f;
                p.V.Add(center + Vector3.Scale(v, squash) * radius * lump);
                // Soft, rounded light: normals straight out from the blob, tipped up a touch so tops read brighter.
                p.N.Add((v + Vector3.up * 0.25f).normalized);
            }
            foreach (int t in tris) p.T.Add(s + t);
        }

        /// <summary>A jagged cone tier for conifers.</summary>
        static void Cone(Part p, Vector3 baseCenter, float radius, float height, int sides, System.Random rnd)
        {
            int s = p.V.Count;
            var tip = baseCenter + Vector3.up * height;
            p.V.Add(tip); p.N.Add(Vector3.up);
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides;
                float r = radius * (i % 2 == 0 ? 1f : 0.8f) * (0.92f + (float)rnd.NextDouble() * 0.16f);
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                p.V.Add(baseCenter + d * r - Vector3.up * (i % 2 == 0 ? 0.01f : 0f));
                p.N.Add((d + Vector3.up * 0.6f).normalized);
            }
            for (int i = 0; i < sides; i++)
                p.T.AddRange(new[] { s, s + 1 + (i + 1) % sides, s + 1 + i });
            // Underside so the tier isn't see-through from below.
            int c = p.V.Count;
            p.V.Add(baseCenter); p.N.Add(Vector3.down);
            for (int i = 0; i < sides; i++)
                p.T.AddRange(new[] { c, s + 1 + i, s + 1 + (i + 1) % sides });
        }

        static Mesh palm;

        /// <summary>
        /// A palm 1 unit tall, base at the origin: a curving, tapering trunk in five segments and a crown of seven
        /// drooping fronds (bark submesh 0, fronds submesh 1). Shared by every palm.
        /// </summary>
        public static Mesh Palm()
        {
            if (palm != null) return palm;
            if ((palm = Load("Palm")) != null) return palm;
            var bark = new Part();
            var fronds = new Part();
            var top = Vector3.zero;
            var dir = Quaternion.Euler(9f, 0f, 0f) * Vector3.up;
            for (int n = 0; n < 5; n++)
            {
                var next = top + dir * 0.2f;
                Trunk(bark, top, next, 0.034f - n * 0.003f, 0.031f - n * 0.003f, 6);
                top = next;
                dir = Quaternion.Euler(-3f, 0f, 0f) * dir;
            }
            for (int n = 0; n < 7; n++)
            {
                // Each frond: a flat leaf shape that rises then droops, two triangles per section, both sides.
                var heading = Quaternion.Euler(0f, n * 360f / 7f, 0f);
                var prev = top;
                var sideAxis = heading * Vector3.right;
                for (int k = 1; k <= 4; k++)
                {
                    float t = k / 4f;
                    var p = top + heading * new Vector3(0f, 0.09f * Mathf.Sin(t * Mathf.PI) - 0.12f * t * t, 0.42f * t);
                    float w0 = 0.055f * Mathf.Sin((k - 1) / 4f * Mathf.PI + 0.3f), w1 = 0.055f * Mathf.Sin(t * Mathf.PI + 0.3f) * (k == 4 ? 0.2f : 1f);
                    int s = fronds.V.Count;
                    fronds.V.Add(prev - sideAxis * w0); fronds.V.Add(prev + sideAxis * w0);
                    fronds.V.Add(p - sideAxis * w1); fronds.V.Add(p + sideAxis * w1);
                    for (int i = 0; i < 4; i++) fronds.N.Add(Vector3.up);
                    fronds.T.AddRange(new[] { s, s + 2, s + 3, s, s + 3, s + 1, s, s + 3, s + 2, s, s + 1, s + 3 });
                    prev = p;
                }
            }
            palm = new Mesh { name = "Palm", hideFlags = HideFlags.HideAndDontSave };
            var vertices = new List<Vector3>(bark.V);
            vertices.AddRange(fronds.V);
            var normals = new List<Vector3>(bark.N);
            normals.AddRange(fronds.N);
            palm.SetVertices(vertices);
            palm.SetNormals(normals);
            palm.subMeshCount = 2;
            palm.SetTriangles(bark.T, 0);
            var frondTris = new List<int>(fronds.T.Count);
            foreach (int t in fronds.T) frondTris.Add(t + bark.V.Count);
            palm.SetTriangles(frondTris, 1);
            palm.SetUVs(0, new List<Vector2>(new Vector2[vertices.Count]));
            palm.RecalculateBounds();
            return palm;
        }

        static List<Vector3> icoVerts;
        static List<int> icoTris;

        /// <summary>A unit icosphere with one subdivision (42 points, 80 faces).</summary>
        static (List<Vector3>, List<int>) Icosphere()
        {
            if (icoVerts != null) return (icoVerts, icoTris);
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            var v = new List<Vector3>
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1),
            };
            for (int i = 0; i < v.Count; i++) v[i] = v[i].normalized;
            var f = new List<int>
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1,
            };
            var mid = new Dictionary<long, int>();
            int Mid(int a, int b)
            {
                long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                if (mid.TryGetValue(key, out int m)) return m;
                v.Add(((v[a] + v[b]) / 2f).normalized);
                return mid[key] = v.Count - 1;
            }
            var g = new List<int>();
            for (int i = 0; i < f.Count; i += 3)
            {
                int a = f[i], b = f[i + 1], c = f[i + 2];
                int ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
                g.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
            }
            icoVerts = v;
            icoTris = g;
            return (v, g);
        }
    }
}
