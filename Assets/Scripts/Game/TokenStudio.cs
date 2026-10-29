using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Monopoly.Game
{
    /// <summary>
    /// Builds the classic pewter playing pieces and renders pictures of them for the interface: models are lined up in
    /// a studio well away from the board and a small orthographic camera renders them once into a texture, one square
    /// slot each. Top Hat, Thimble, Iron and Wheelbarrow come from the FBX; the Race Car, Scottie Dog, Battleship and
    /// Boot are modeled here from primitives. Billy, The Doorman, Viscous and the Cat are painted figures from Resources/Art/Tokens.
    /// Mr. Monopoly is the dialogs' presenter, not a piece.
    /// Used by the board (player cards, dialogs) and the lobby (token picker).
    /// </summary>
    public static class TokenStudio
    {
        /// <summary>Token index to FBX part name; indices after these are the modeled pieces (see <see cref="Make"/>).</summary>
        static readonly string[] Parts = { "Top Hat", "Thimble", "Iron", "Wheel Barrow" };
        public const string GuyModel = "Art/MonopolyGuy/Monopoly Guy";
        /// <summary>Size a pawn is modeled at; other sizes scale it.</summary>
        const float PawnSize = 0.5f;
        const int SlotPixels = 192;

        public static Material GuyMaterial(ModelKit kit) => kit.Lit(Color.white, 0f, 0.3f, Resources.Load<Texture2D>("Art/MonopolyGuy/tex_6"));

        static Material Pewter(ModelKit kit) => kit.Lit(new Color(0.80f, 0.80f, 0.83f), 0.85f, 0.65f);

        /// <summary>
        /// A playing piece about <paramref name="size"/> units across. A pawn in <paramref name="pawnColor"/> stands in
        /// only if a piece's model is missing.
        /// </summary>
        public static GameObject Make(ModelKit kit, int token, Color pawnColor, float size)
        {
            GameObject model = null;
            var pewter = Pewter(kit);
            if (token < Parts.Length) model = kit.Part(Parts[token], size, pewter);
            else
            {
                switch (token - Parts.Length)
                {
                    case 0: model = ModelKit.Fit(RaceCar(kit, pewter), size); break;
                    case 1: model = ModelKit.Fit(ScottieDog(kit, pewter), size); break;
                    case 2: model = ModelKit.Fit(Battleship(kit, pewter), size); break;
                    case 3: model = ModelKit.Fit(Boot(kit, pewter), size); break;
                    default:
                        int figure = token - Parts.Length - 4;
                        if (figure < Figures.Length) model = Figure(kit, Figures[figure], size);
                        break;
                }
            }
            if (model == null)
            {
                model = Pawn(kit, pawnColor);
                model.transform.localScale = Vector3.one * (size / PawnSize);
            }
            return model;
        }

        // ---- the painted figures after the modeled pieces: the Deadlock ones (Tools~/Blender/tokens_deadlock.py) and
        // the Cat (Tools~/Blender/tokens_cat.py) ----

        /// <summary>Models in Resources/Art/Tokens, in token order after the Boot.</summary>
        static readonly string[] Figures = { "Billy", "Doorman", "Viscous", "Cat" };

        /// <summary>
        /// A painted figure, fitted to <paramref name="size"/>. Its materials are named Tok_RRGGBB_mMM_sSS (metallic and
        /// smoothness in percent) and are swapped for the kit's shared lit materials in those colors.
        /// </summary>
        static GameObject Figure(ModelKit kit, string name, float size)
        {
            var model = kit.Model("Art/Tokens/" + name, size, null);
            if (model == null) return null;
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                var materials = r.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                    if (materials[i] != null && TryPaint(kit, materials[i].name, out var painted)) materials[i] = painted;
                r.sharedMaterials = materials;
            }
            return model;
        }

        static bool TryPaint(ModelKit kit, string name, out Material material)
        {
            material = null;
            var parts = name.Split('_');
            if (parts.Length < 4 || parts[0] != "Tok" || !ColorUtility.TryParseHtmlString("#" + parts[1], out var color)) return false;
            if (!int.TryParse(parts[2].TrimStart('m'), out int metallic) || !int.TryParse(parts[3].TrimStart('s'), out int smooth)) return false;
            material = kit.Lit(color, metallic / 99f, smooth / 99f);
            return true;
        }

        // ---- the modeled pieces: built about a unit long on the X axis (side on to the picture camera), standing on y = 0 ----

        static GameObject Piece(string name) => new GameObject(name);

        static GameObject Cube(ModelKit kit, Material m, Transform parent, Vector3 center, Vector3 size, Vector3 euler = default)
        {
            var g = kit.Box(parent, m, center, size);
            g.transform.localRotation = Quaternion.Euler(euler);
            return g;
        }

        /// <summary>A cylinder centered on <paramref name="center"/> whose axis is local X, Y or Z.</summary>
        static GameObject Rod(ModelKit kit, Material m, Transform parent, Vector3 center, float diameter, float length, char axis, Vector3 tilt = default)
        {
            var g = kit.Primitive(PrimitiveType.Cylinder, m, parent);
            g.transform.localPosition = center;
            var toAxis = axis == 'x' ? Quaternion.Euler(0f, 0f, 90f) : axis == 'z' ? Quaternion.Euler(90f, 0f, 0f) : Quaternion.identity;
            g.transform.localRotation = Quaternion.Euler(tilt) * toAxis;
            g.transform.localScale = new Vector3(diameter, length / 2f, diameter);
            return g;
        }

        static GameObject Blob(ModelKit kit, Material m, Transform parent, Vector3 center, Vector3 size) => kit.Ball(parent, m, center, size);

        /// <summary>The 1930s open-wheel racer: a long tapering body, open cockpit with windscreen and wheel, four spoked wheels and side exhausts.</summary>
        static GameObject RaceCar(ModelKit kit, Material m)
        {
            var car = Piece("Race Car");
            var t = car.transform;
            const float bodyY = 0.17f;
            Rod(kit, m, t, new Vector3(0.02f, bodyY, 0f), 0.2f, 0.66f, 'x');
            Blob(kit, m, t, new Vector3(0.36f, bodyY, 0f), new Vector3(0.16f, 0.19f, 0.19f));       // rounded nose with the grille
            Blob(kit, m, t, new Vector3(-0.36f, bodyY + 0.01f, 0f), new Vector3(0.42f, 0.2f, 0.2f)); // long pointed tail
            Cube(kit, m, t, new Vector3(0.44f, bodyY, 0f), new Vector3(0.012f, 0.12f, 0.11f));      // grille
            // Cockpit: seat back and headrest fairing, windscreen, steering wheel.
            Blob(kit, m, t, new Vector3(-0.14f, bodyY + 0.1f, 0f), new Vector3(0.18f, 0.12f, 0.14f));
            Cube(kit, m, t, new Vector3(0.0f, bodyY + 0.13f, 0f), new Vector3(0.012f, 0.07f, 0.13f), new Vector3(0f, 0f, 22f));
            Rod(kit, m, t, new Vector3(-0.05f, bodyY + 0.13f, 0f), 0.07f, 0.01f, 'x', new Vector3(0f, 0f, -30f));
            // Hood straps and the side exhaust pipes.
            Cube(kit, m, t, new Vector3(0.18f, bodyY, 0f), new Vector3(0.015f, 0.205f, 0.205f));
            foreach (float side in new[] { -1f, 1f })
            {
                Rod(kit, m, t, new Vector3(0.0f, bodyY - 0.02f, side * 0.11f), 0.025f, 0.34f, 'x', new Vector3(0f, 0f, 4f));
                for (int n = 0; n < 3; n++)
                    Rod(kit, m, t, new Vector3(0.12f - n * 0.03f, bodyY + 0.01f, side * 0.1f), 0.012f, 0.05f, 'z', new Vector3(0f, side * 30f, 0f));
            }
            // Four exposed wheels on axles, each with a hub cap.
            foreach (float x in new[] { 0.28f, -0.26f })
            {
                Rod(kit, m, t, new Vector3(x, 0.12f, 0f), 0.025f, 0.36f, 'z');
                foreach (float side in new[] { -1f, 1f })
                {
                    Rod(kit, m, t, new Vector3(x, 0.12f, side * 0.17f), 0.24f, 0.07f, 'z');
                    Rod(kit, m, t, new Vector3(x, 0.12f, side * 0.21f), 0.08f, 0.02f, 'z');
                }
            }
            return car;
        }

        /// <summary>The Scottie: a long low body with a fringe of fur, short legs, a square head with a beard, pricked ears and an upright tail.</summary>
        static GameObject ScottieDog(ModelKit kit, Material m)
        {
            var dog = Piece("Scottie Dog");
            var t = dog.transform;
            Cube(kit, m, t, new Vector3(0f, 0.3f, 0f), new Vector3(0.62f, 0.26f, 0.24f));
            Blob(kit, m, t, new Vector3(0.2f, 0.32f, 0f), new Vector3(0.3f, 0.3f, 0.26f));   // deep chest
            Blob(kit, m, t, new Vector3(-0.24f, 0.32f, 0f), new Vector3(0.24f, 0.27f, 0.25f)); // rump
            Cube(kit, m, t, new Vector3(0f, 0.17f, 0f), new Vector3(0.56f, 0.06f, 0.26f));   // fur fringe under the belly
            foreach (float x in new[] { 0.2f, -0.22f })
                foreach (float side in new[] { -1f, 1f })
                    Cube(kit, m, t, new Vector3(x, 0.09f, side * 0.08f), new Vector3(0.09f, 0.18f, 0.08f));
            // Head, long muzzle with its beard, nose, eyebrows and ears.
            Cube(kit, m, t, new Vector3(0.34f, 0.5f, 0f), new Vector3(0.18f, 0.2f, 0.17f), new Vector3(0f, 0f, -8f));
            Cube(kit, m, t, new Vector3(0.48f, 0.46f, 0f), new Vector3(0.18f, 0.11f, 0.12f));
            Cube(kit, m, t, new Vector3(0.46f, 0.38f, 0f), new Vector3(0.15f, 0.08f, 0.12f), new Vector3(0f, 0f, 10f));
            Blob(kit, m, t, new Vector3(0.575f, 0.48f, 0f), new Vector3(0.05f, 0.05f, 0.06f));
            Cube(kit, m, t, new Vector3(0.41f, 0.58f, 0f), new Vector3(0.06f, 0.03f, 0.15f));
            foreach (float side in new[] { -1f, 1f })
                Cube(kit, m, t, new Vector3(0.3f, 0.66f, side * 0.055f), new Vector3(0.05f, 0.13f, 0.04f), new Vector3(side * 8f, 0f, -6f));
            Cube(kit, m, t, new Vector3(-0.36f, 0.5f, 0f), new Vector3(0.05f, 0.17f, 0.05f), new Vector3(0f, 0f, 18f));
            return dog;
        }

        /// <summary>The battleship: a long hull with a pointed bow and round stern, deckhouse and bridge, funnel, mast and two gun turrets.</summary>
        static GameObject Battleship(ModelKit kit, Material m)
        {
            var ship = Piece("Battleship");
            var t = ship.transform;
            Cube(kit, m, t, new Vector3(0f, 0.08f, 0f), new Vector3(0.72f, 0.16f, 0.24f));
            Cube(kit, m, t, new Vector3(0.36f, 0.08f, 0f), new Vector3(0.17f, 0.16f, 0.17f), new Vector3(0f, 45f, 0f)); // bow
            Rod(kit, m, t, new Vector3(-0.36f, 0.08f, 0f), 0.24f, 0.16f, 'y');                                      // stern
            Cube(kit, m, t, new Vector3(0f, 0.163f, 0f), new Vector3(0.74f, 0.012f, 0.25f));                        // deck edge
            // Superstructure: deckhouse, bridge, funnel and mast.
            Cube(kit, m, t, new Vector3(-0.02f, 0.21f, 0f), new Vector3(0.3f, 0.09f, 0.15f));
            Cube(kit, m, t, new Vector3(0.06f, 0.3f, 0f), new Vector3(0.11f, 0.1f, 0.12f));
            Cube(kit, m, t, new Vector3(0.06f, 0.36f, 0f), new Vector3(0.13f, 0.02f, 0.14f));
            Rod(kit, m, t, new Vector3(-0.09f, 0.31f, 0f), 0.07f, 0.13f, 'y', new Vector3(0f, 0f, 8f));
            Rod(kit, m, t, new Vector3(0.05f, 0.46f, 0f), 0.018f, 0.2f, 'y');
            Rod(kit, m, t, new Vector3(0.05f, 0.5f, 0f), 0.012f, 0.12f, 'z');
            // Gun turrets fore and aft with their barrels.
            foreach (float x in new[] { 0.24f, -0.25f })
            {
                float dir = Mathf.Sign(x);
                Rod(kit, m, t, new Vector3(x, 0.195f, 0f), 0.12f, 0.055f, 'y');
                foreach (float z in new[] { -0.025f, 0.025f })
                    Rod(kit, m, t, new Vector3(x + dir * 0.1f, 0.205f, z), 0.016f, 0.14f, 'x', new Vector3(0f, 0f, dir * 6f));
            }
            return ship;
        }

        /// <summary>The boot: a heeled sole, rounded toe, laced front and a tall shaft with a rolled top.</summary>
        static GameObject Boot(ModelKit kit, Material m)
        {
            var boot = Piece("Boot");
            var t = boot.transform;
            Cube(kit, m, t, new Vector3(0.04f, 0.035f, 0f), new Vector3(0.5f, 0.03f, 0.19f));     // sole
            Cube(kit, m, t, new Vector3(-0.17f, 0.025f, 0f), new Vector3(0.12f, 0.05f, 0.17f));   // heel
            Cube(kit, m, t, new Vector3(0.02f, 0.11f, 0f), new Vector3(0.36f, 0.13f, 0.18f));     // foot
            Blob(kit, m, t, new Vector3(0.21f, 0.1f, 0f), new Vector3(0.2f, 0.14f, 0.18f));       // toe
            Cube(kit, m, t, new Vector3(-0.1f, 0.33f, 0f), new Vector3(0.2f, 0.42f, 0.17f), new Vector3(0f, 0f, -4f)); // shaft
            Cube(kit, m, t, new Vector3(-0.115f, 0.55f, 0f), new Vector3(0.23f, 0.04f, 0.19f), new Vector3(0f, 0f, -4f)); // rolled top
            Blob(kit, m, t, new Vector3(-0.1f, 0.2f, 0f), new Vector3(0.23f, 0.2f, 0.18f));       // ankle
            // Laces across the instep and up the front of the shaft.
            for (int n = 0; n < 5; n++)
                Rod(kit, m, t, new Vector3(0.1f - n * 0.022f, 0.18f + n * 0.065f, 0f), 0.014f, 0.15f, 'z');
            return boot;
        }

        static GameObject Pawn(ModelKit kit, Color color)
        {
            var pawn = new GameObject("Pawn");
            var m = kit.Lit(color, 0.1f, 0.6f);
            var body = kit.Primitive(PrimitiveType.Cylinder, m, pawn.transform);
            body.transform.localScale = new Vector3(0.18f, 0.12f, 0.18f);
            body.transform.localPosition = new Vector3(0f, 0.12f, 0f);
            var head = kit.Primitive(PrimitiveType.Sphere, m, pawn.transform);
            head.transform.localScale = Vector3.one * 0.16f;
            head.transform.localPosition = new Vector3(0f, 0.3f, 0f);
            return pawn;
        }

        /// <summary>Texture coordinates of slot <paramref name="index"/> of <paramref name="count"/> in a rendered strip.</summary>
        public static Rect Slot(int index, int count) => new Rect(index / (float)count, 0f, 1f / count, 1f);

        /// <summary>
        /// Lines the models up in <paramref name="studio"/> (one unit apart, each turned by its yaw; null leaves a slot
        /// empty), renders them into a new texture over the next frames, then hides the studio. Place the studio somewhere
        /// no other camera looks first.
        /// </summary>
        public static RenderTexture Render(MonoBehaviour host, Transform studio, IReadOnlyList<(GameObject model, float yaw)> slots)
        {
            int count = slots.Count;
            for (int i = 0; i < count; i++)
            {
                var model = slots[i].model;
                if (model == null) continue;
                model.transform.SetParent(studio, false);
                model.transform.localPosition = new Vector3(i + 0.5f, 0f, 0f);
                model.transform.localRotation = Quaternion.Euler(0f, slots[i].yaw, 0f);
            }

            var texture = new RenderTexture(SlotPixels * count, SlotPixels, 16, RenderTextureFormat.ARGB32) { name = "Token Pictures", antiAliasing = 4 };
            var cameraObject = new GameObject("Token Camera");
            cameraObject.transform.SetParent(studio, false);
            cameraObject.transform.localPosition = new Vector3(count / 2f, 0.42f + 4f * Mathf.Tan(12f * Mathf.Deg2Rad), -4f);
            cameraObject.transform.localRotation = Quaternion.Euler(12f, 0f, 0f);
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 0.5f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0f, 0f, 0f, 0f);
            camera.allowHDR = false;
            camera.allowMSAA = false;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 10f;
            camera.depth = -10f;
            camera.targetTexture = texture;
            host.StartCoroutine(Finish(camera, studio.gameObject));
            return texture;
        }

        /// <summary>A couple of frames is enough to render; then the camera and models stop costing anything.</summary>
        static IEnumerator Finish(Camera camera, GameObject studio)
        {
            yield return null;
            yield return null;
            if (camera != null) camera.enabled = false;
            if (studio != null) studio.SetActive(false);
        }
    }
}
