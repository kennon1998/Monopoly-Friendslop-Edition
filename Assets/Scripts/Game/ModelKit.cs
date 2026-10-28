using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Monopoly.Game
{
    /// <summary>
    /// Loads meshes from Resources/Art and hands out copies scaled to a target size, sitting on their
    /// bottom center. Materials are built at runtime from the pipeline's default Lit material.
    /// </summary>
    public sealed class ModelKit
    {
        readonly Dictionary<string, Transform> parts = new Dictionary<string, Transform>();
        readonly Material template;
        readonly GameObject source;

        public ModelKit(Transform parent)
        {
            // A real asset, so URP/Lit ships in builds. A primitive's material is only URP's in the editor;
            // in a player it's the built-in Standard material, which URP renders magenta.
            template = Resources.Load<Material>("Materials/LitTemplate");
            if (template == null)
            {
                Debug.LogError("Resources/Materials/LitTemplate.mat is missing; builds will render magenta without it.");
                template = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            }

            var prefab = Resources.Load<GameObject>("Art/MonopolySet/Monopoly");
            if (prefab == null)
            {
                Debug.LogWarning("Monopoly.FBX not found in Resources/Art/MonopolySet; using primitives.");
                return;
            }
            // Instantiated once so each part keeps the FBX axis conversion in its world rotation.
            source = Object.Instantiate(prefab, parent);
            source.name = "MonopolySet (source)";
            foreach (var t in source.GetComponentsInChildren<Transform>(true))
                if (!parts.ContainsKey(t.name)) parts[t.name] = t;
            source.SetActive(false);
        }

        readonly Dictionary<(Color, float, float, Texture, Vector2), Material> materials = new Dictionary<(Color, float, float, Texture, Vector2), Material>();

        /// <summary>
        /// A lit material, shared by every caller asking for the same look (so callers must not modify it).
        /// <paramref name="tiling"/> defaults to (1, 1).
        /// </summary>
        public Material Lit(Color color, float metallic = 0f, float smoothness = 0.4f, Texture texture = null, Vector2 tiling = default)
        {
            if (tiling == default) tiling = Vector2.one;
            var key = (color, metallic, smoothness, texture, tiling);
            if (materials.TryGetValue(key, out var m)) return m;
            m = new Material(template) { color = color, mainTextureScale = tiling };
            if (texture != null) m.mainTexture = texture;
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Smoothness", smoothness);
            return materials[key] = m;
        }

        /// <summary>A tinted window grid tiled so each window is about 0.09 units wide and 0.11 tall.</summary>
        public Material Facade(Color color, float width, float height, Texture windows) =>
            Lit(color, 0f, 0.2f, windows, new Vector2(Mathf.Max(1f, Mathf.Round(width / 0.09f)), Mathf.Max(1f, Mathf.Round(height / 0.11f))));

        Material worldText;

        /// <summary>
        /// The built-in font's material for 3D text (TextMesh) in the world. The font's own material draws on top of
        /// everything (GUI depth test); this copy is hidden behind walls like any other object.
        /// </summary>
        public Material WorldText(Font font)
        {
            if (worldText != null) return worldText;
            // Resources/Materials/WorldText (Monopoly/World Text shader); a real asset so the shader ships in builds.
            var template = Resources.Load<Material>("Materials/WorldText");
            worldText = template != null ? new Material(template) : new Material(font.material);
            worldText.name = "World Text";
            worldText.mainTexture = font.material.mainTexture;
            materials[(Color.clear, -1f, -1f, font.material.mainTexture, Vector2.zero)] = worldText;
            return worldText;
        }

        /// <summary>Destroys every material this kit made; call when the board is torn down.</summary>
        public void Dispose()
        {
            foreach (var m in materials.Values) Object.Destroy(m);
            materials.Clear();
            worldText = null;
        }

        /// <summary>A copy of an FBX part whose largest dimension is <paramref name="size"/>, or null if missing.</summary>
        public GameObject Part(string name, float size, Material material)
        {
            if (!parts.TryGetValue(name, out var src) || src.GetComponentInChildren<Renderer>(true) == null) return null;
            var copy = Object.Instantiate(src.gameObject);
            copy.SetActive(true);
            copy.transform.SetPositionAndRotation(Vector3.zero, src.rotation);
            copy.transform.localScale = src.lossyScale;
            return Wrap(copy, name, size, material);
        }

        /// <summary>A copy of a model loaded from Resources, fitted like <see cref="Part"/>.</summary>
        public GameObject Model(string resourcePath, float size, Material material)
        {
            var prefab = Resources.Load<GameObject>(resourcePath);
            if (prefab == null) return null;
            var copy = Object.Instantiate(prefab);
            copy.transform.SetPositionAndRotation(Vector3.zero, prefab.transform.rotation);
            return Wrap(copy, prefab.name, size, material);
        }

        public GameObject Primitive(PrimitiveType type, Material material, Transform parent = null)
        {
            var go = GameObject.CreatePrimitive(type);
            Object.Destroy(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = material;
            if (parent != null) go.transform.SetParent(parent, false);
            return go;
        }

        /// <summary>A box of the given size centered on a local position.</summary>
        public GameObject Box(Transform parent, Material material, Vector3 localPosition, Vector3 size)
        {
            var box = Primitive(PrimitiveType.Cube, material, parent);
            box.transform.localPosition = localPosition;
            box.transform.localScale = size;
            return box;
        }

        /// <summary>An upright cylinder standing on <paramref name="basePosition"/> (a Unity cylinder is 2 units tall).</summary>
        public GameObject Cylinder(Transform parent, Material material, Vector3 basePosition, float diameter, float height)
        {
            var g = Primitive(PrimitiveType.Cylinder, material, parent);
            g.transform.localPosition = basePosition + Vector3.up * (height / 2f);
            g.transform.localScale = new Vector3(diameter, height / 2f, diameter);
            return g;
        }

        public GameObject Ball(Transform parent, Material material, Vector3 center, Vector3 size)
        {
            var g = Primitive(PrimitiveType.Sphere, material, parent);
            g.transform.localPosition = center;
            g.transform.localScale = size;
            return g;
        }

        /// <summary>Wraps a model built at the origin so it sits on its bottom center with <paramref name="size"/> as its largest dimension.</summary>
        public static GameObject Fit(GameObject model, float size) => Wrap(model, model.name, size, null);

        static GameObject Wrap(GameObject model, string name, float size, Material material)
        {
            foreach (var c in model.GetComponentsInChildren<Collider>(true)) Object.Destroy(c);
            var renderers = model.GetComponentsInChildren<Renderer>(true);
            if (material != null)
                foreach (var r in renderers)
                    r.sharedMaterials = Enumerable.Repeat(material, r.sharedMaterials.Length).ToArray();

            var bounds = renderers[0].bounds;
            foreach (var r in renderers) bounds.Encapsulate(r.bounds);

            var root = new GameObject(name);
            model.transform.SetParent(root.transform, true);
            model.transform.position -= new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            float largest = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
            root.transform.localScale = Vector3.one * (largest > 0f ? size / largest : 1f);
            return root;
        }
    }
}
