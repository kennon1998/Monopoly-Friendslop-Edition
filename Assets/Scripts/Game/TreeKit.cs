using UnityEngine;

namespace Monopoly.Game
{
    /// <summary>
    /// Stylized trees, Monopoly Plus style, read from the Blender models in Trees.fbx (<see cref="Load"/>). Each kind is
    /// one mesh with two submeshes (bark, leaves), built once and shared by every tree in the city and its world, so a
    /// tree costs one renderer. Meshes are 0.2 units tall with their base at the origin, like the old tree models.
    /// The cache survives Play sessions (no domain reload), so it is HideAndDontSave and rebuilt if destroyed.
    /// </summary>
    public static class TreeKit
    {
        public const int Kinds = 6;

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
            if (meshes[kind] == null) meshes[kind] = Load("Tree" + kind);
            return meshes[kind];
        }

        /// <summary>
        /// The Blender model <paramref name="group"/> from Resources/Art/CityModels/Trees.fbx (Tools~/Blender/city_trees.py),
        /// copied into a mesh in this kit's layout (base at the origin, submesh 0 bark, 1 leaves); empty when missing.
        /// </summary>
        static Mesh Load(string group)
        {
            var file = Resources.Load<GameObject>("Art/CityModels/Trees");
            var node = file != null ? file.transform.Find(group) : null;
            var filter = node != null ? node.GetComponentInChildren<MeshFilter>() : null;
            var source = filter != null ? filter.sharedMesh : null;
            var renderer = filter != null ? filter.GetComponent<MeshRenderer>() : null;
            var mats = renderer != null ? renderer.sharedMaterials : null;
            if (source == null || !source.isReadable || source.subMeshCount != 2 || mats == null || mats.Length != 2)
            {
                Debug.LogError($"Tree model {group} is missing or not Read/Write enabled (Trees.fbx).");
                return new Mesh { name = group, hideFlags = HideFlags.HideAndDontSave, subMeshCount = 2 };
            }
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
    }
}
