using System.Collections.Generic;
using UnityEngine;

namespace Monopoly.Game
{
    /// <summary>
    /// Collects static scenery (boxes, cylinders, balls, quads) and bakes it into one mesh per material, so the
    /// hundreds of curbs, planters, posts and distant buildings around the city cost a handful of draw calls instead
    /// of one GameObject each. Nothing added here can move afterwards.
    /// </summary>
    public sealed class Batcher
    {
        static Mesh cube, cylinder, sphere, quad;

        /// <summary>Everything added with one material, and whether that material's mesh casts shadows.</summary>
        sealed class Group
        {
            public readonly List<CombineInstance> Parts = new List<CombineInstance>();
            public bool CastShadows;
        }

        /// <summary>Largest number of parts baked into one mesh, so no single mesh gets unwieldy for culling.</summary>
        const int ChunkSize = 1500;

        readonly Dictionary<Material, Group> groups = new Dictionary<Material, Group>();

        static Mesh Builtin(PrimitiveType type)
        {
            var go = GameObject.CreatePrimitive(type);
            var mesh = go.GetComponent<MeshFilter>().sharedMesh;
            Object.Destroy(go);
            return mesh;
        }

        static void EnsureMeshes()
        {
            if (cube != null) return;
            cube = Builtin(PrimitiveType.Cube);
            cylinder = Builtin(PrimitiveType.Cylinder);
            sphere = Builtin(PrimitiveType.Sphere);
            quad = Builtin(PrimitiveType.Quad);
        }

        public Batcher() => EnsureMeshes();

        public void Add(Mesh mesh, Material material, Matrix4x4 matrix, bool castShadows = true, int subMesh = 0)
        {
            if (!groups.TryGetValue(material, out var group)) groups[material] = group = new Group();
            group.Parts.Add(new CombineInstance { mesh = mesh, transform = matrix, subMeshIndex = subMesh });
            // A material casts shadows if any of its parts asks to.
            group.CastShadows |= castShadows;
        }

        /// <summary>A box of the given size centered at <paramref name="center"/>, turned by <paramref name="yaw"/> degrees.</summary>
        public void Box(Material m, Vector3 center, Vector3 size, float yaw = 0f, bool castShadows = true) =>
            Add(cube, m, Matrix4x4.TRS(center, Quaternion.Euler(0f, yaw, 0f), size), castShadows);

        public void Box(Material m, Vector3 center, Vector3 size, Quaternion rotation, bool castShadows = true) =>
            Add(cube, m, Matrix4x4.TRS(center, rotation, size), castShadows);

        /// <summary>An upright cylinder standing on <paramref name="basePoint"/>.</summary>
        public void Cylinder(Material m, Vector3 basePoint, float diameter, float height, bool castShadows = true) =>
            Add(cylinder, m, Matrix4x4.TRS(basePoint + Vector3.up * (height / 2f), Quaternion.identity, new Vector3(diameter, height / 2f, diameter)), castShadows);

        public void Ball(Material m, Vector3 center, Vector3 size, bool castShadows = true) =>
            Add(sphere, m, Matrix4x4.TRS(center, Quaternion.identity, size), castShadows);

        /// <summary>A flat quad lying face up.</summary>
        public void Ground(Material m, Vector3 center, Vector2 size, float yaw = 0f) =>
            Add(quad, m, Matrix4x4.TRS(center, Quaternion.Euler(90f, yaw, 0f), new Vector3(size.x, size.y, 1f)), false);

        /// <summary>Bakes everything added so far under <paramref name="parent"/>; the meshes go into <paramref name="owned"/> to destroy later.</summary>
        public void Bake(Transform parent, string name, List<Mesh> owned)
        {
            foreach (var pair in groups)
            {
                var list = pair.Value.Parts;
                // Split into chunks so no single mesh gets unwieldy for culling.
                for (int start = 0; start < list.Count; start += ChunkSize)
                {
                    var chunk = new CombineInstance[Mathf.Min(ChunkSize, list.Count - start)];
                    list.CopyTo(start, chunk, 0, chunk.Length);
                    var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                    mesh.CombineMeshes(chunk, true, true);
                    mesh.RecalculateBounds();
                    owned.Add(mesh);
                    var go = new GameObject($"{name} ({pair.Key.name})");
                    go.transform.SetParent(parent, false);
                    go.isStatic = true;
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var r = go.AddComponent<MeshRenderer>();
                    r.sharedMaterial = pair.Key;
                    r.shadowCastingMode = pair.Value.CastShadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }
            groups.Clear();
        }
    }
}
