using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Monopoly.Game
{
    /// <summary>
    /// The city's Blender models in Resources/Art/CityModels (built by Tools~/Blender/build_city.py): one FBX per
    /// property with a child per development level (L0 to L5), Towers (Tower_00..., one per <see cref="CityView"/>
    /// tower in build order), Specials (landmark, station, utilities, fountain, trees) and Vehicles (cars, airliner,
    /// helicopter and rotors, crane, the web-swinger's limbs).
    /// Each material is named by its role, <c>Kind_style_RRGGBB[_mMetal_sSmooth]</c>, and rebuilt here with the
    /// game's own textures (<see cref="BuildingSkins"/>) through the shared <see cref="ModelKit"/> cache, so a
    /// caller can tone the colors (faded when unowned, gray when mortgaged). The models' UVs are baked to the
    /// texture sizes, so every material tiles once.
    /// </summary>
    public sealed class CityModels
    {
        const string Folder = "Art/CityModels/";

        readonly ModelKit kit;
        readonly BuildingSkins skins;
        readonly Dictionary<string, GameObject> files = new Dictionary<string, GameObject>();

        /// <summary>
        /// Every water surface in the city (pools, fountains, ponds) shares this material: Resources/Materials/Water
        /// (ripple caustics and a ripple normal map), copied so <see cref="AnimateWater"/> can drift it.
        /// </summary>
        public readonly Material Water;

        public CityModels(ModelKit modelKit, BuildingSkins buildingSkins)
        {
            kit = modelKit;
            skins = buildingSkins;
            var water = Resources.Load<Material>("Materials/Water");
            Water = water != null ? new Material(water) : kit.Lit(new Color(0.35f, 0.62f, 0.85f), 0.2f, 0.9f);
        }

        /// <summary>Drifts the ripples and lets the surface swell a little; call every frame.</summary>
        public void AnimateWater(float time)
        {
            Water.mainTextureOffset = new Vector2(time * 0.031f, time * 0.019f + Mathf.Sin(time * 0.6f) * 0.03f);
            if (Water.HasProperty("_BumpScale")) Water.SetFloat("_BumpScale", 0.75f + Mathf.Sin(time * 1.3f) * 0.25f);
        }

        public void Dispose() => UnityEngine.Object.Destroy(Water);

        /// <summary>The top centers of the helipads (chunks named Helipad) under <paramref name="root"/>.</summary>
        public static List<Vector3> Helipads(Transform root)
        {
            var pads = new List<Vector3>();
            foreach (var r in root.GetComponentsInChildren<Renderer>())
                if (r.name.EndsWith("_Helipad"))
                {
                    var b = r.bounds;
                    pads.Add(new Vector3(b.center.x, b.max.y, b.center.z));
                }
            return pads;
        }

        /// <summary>
        /// A copy of model <paramref name="group"/> from <paramref name="file"/>, placed at the origin of
        /// <paramref name="parent"/>. <paramref name="tone"/> changes every color; <paramref name="accent"/> replaces
        /// the "paint" color (a car's body). A missing model logs an error and gives an empty object.
        /// </summary>
        public GameObject Spawn(string file, string group, Transform parent, Func<Color, Color> tone = null, Color? accent = null)
        {
            if (!files.TryGetValue(file, out var prefab)) files[file] = prefab = Resources.Load<GameObject>(Folder + file);
            var source = prefab != null ? prefab.transform.Find(group) : null;
            if (source == null)
            {
                Debug.LogError($"City model {file}/{group} is missing (Tools~/Blender exports it).");
                var empty = new GameObject(group);
                empty.transform.SetParent(parent, false);
                return empty;
            }

            var copy = UnityEngine.Object.Instantiate(source.gameObject, parent, false);
            copy.name = group;
            copy.transform.localPosition = Vector3.zero;
            copy.transform.localRotation = Quaternion.identity;
            copy.transform.localScale = Vector3.one;
            foreach (var r in copy.GetComponentsInChildren<Renderer>(true))
            {
                var materials = r.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                    if (materials[i] != null) materials[i] = Resolve(materials[i].name, tone, accent);
                r.sharedMaterials = materials;
            }
            return copy;
        }

        /// <summary>
        /// Height of the highest point of <paramref name="model"/> above <paramref name="parent"/>'s origin, or of its
        /// <paramref name="part"/> chunk only (a tower's main "Shaft") when it has one.
        /// </summary>
        public static float Top(GameObject model, Transform parent, string part = null)
        {
            float top = 0f, partTop = 0f;
            foreach (var r in model.GetComponentsInChildren<Renderer>())
            {
                top = Mathf.Max(top, r.bounds.max.y);
                if (part != null && r.name.EndsWith("_" + part)) partTop = Mathf.Max(partTop, r.bounds.max.y);
            }
            return (partTop > 0f ? partTop : top) - parent.position.y;
        }

        Material Resolve(string name, Func<Color, Color> tone, Color? accent)
        {
            var parts = name.Split('_');
            if (parts.Length < 3 || parts[0].Length != 1) return kit.Lit(Color.magenta);
            string style = parts[1];
            var color = Hex(parts[2]);
            float metallic = 0f, smoothness = -1f;
            for (int i = 3; i < parts.Length; i++)
            {
                if (parts[i].Length < 2) continue;
                if (!float.TryParse(parts[i].Substring(1), NumberStyles.Float, CultureInfo.InvariantCulture, out float v)) continue;
                if (parts[i][0] == 'm') metallic = v / 100f;
                else if (parts[i][0] == 's') smoothness = v / 100f;
            }
            if (style == "paint" && accent.HasValue) color = accent.Value;
            if (tone != null) color = tone(color);

            switch (parts[0][0])
            {
                case 'W': return kit.Lit(color, 0f, 0.2f, skins.Wall(Wall(style)));
                case 'P': return kit.Lit(color, 0f, 0.2f, skins.Wall(Wall(style), false));
                case 'B': return kit.Lit(color, 0f, 0.2f, skins.BrickPhoto != null ? skins.BrickPhoto : skins.Wall(WallStyle.Brick, false));
                case 'R':
                {
                    var roof = Roof(style);
                    bool metal = roof == RoofStyle.MetalSeam;
                    return kit.Lit(color, metal ? 0.5f : 0f, metal ? 0.55f : 0.2f, skins.Roof(roof));
                }
                case 'G': return Photo(skins.GlassGrid, color, 0.2f, 0.7f);
                case 'O': return Photo(skins.GlassOffice, color, 0.1f, 0.55f);
                case 'T': return Photo(skins.TiledBands, color, 0f, 0.25f);
                case 'E': return kit.Lit(color, 0f, 0.9f);
                case 'A': return Water;
                default: return kit.Lit(color, metallic, smoothness < 0f ? 0.3f : smoothness);
            }
        }

        /// <summary>A photo facade, or the painted window grid when the photo is missing.</summary>
        Material Photo(Texture2D photo, Color color, float metallic, float smoothness) =>
            photo != null ? kit.Lit(color, metallic, smoothness, photo) : kit.Lit(color, 0f, 0.2f, skins.Wall(WallStyle.Painted));

        static WallStyle Wall(string style) =>
            Enum.TryParse(style, true, out WallStyle s) ? s : WallStyle.Painted;

        static RoofStyle Roof(string style)
        {
            switch (style)
            {
                case "clay": return RoofStyle.ClayTiles;
                case "seam": return RoofStyle.MetalSeam;
                default: return Enum.TryParse(style, true, out RoofStyle s) ? s : RoofStyle.Gravel;
            }
        }

        static Color Hex(string hex) =>
            hex.Length == 6 && int.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int v)
                ? new Color((v >> 16 & 255) / 255f, (v >> 8 & 255) / 255f, (v & 255) / 255f)
                : Color.white;
    }
}
