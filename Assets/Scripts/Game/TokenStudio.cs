using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Monopoly.Game
{
    /// <summary>
    /// Builds the playing pieces (Top Hat, Thimble, Iron, Wheelbarrow from the FBX, Mr. Monopoly, and a pawn in the
    /// player's color) and renders pictures of them for the interface: models are lined up in a studio well away from
    /// the board and a small orthographic camera renders them once into a texture, one square slot each.
    /// Used by the board (player cards, dialogs) and the lobby (token picker).
    /// </summary>
    public static class TokenStudio
    {
        /// <summary>Token index to FBX part name; the next index is Mr. Monopoly and anything after it a pawn.</summary>
        static readonly string[] Parts = { "Top Hat", "Thimble", "Iron", "Wheel Barrow" };
        public const string GuyModel = "Art/MonopolyGuy/Monopoly Guy";
        /// <summary>Size a pawn is modeled at; other sizes scale it.</summary>
        const float PawnSize = 0.5f;
        const int SlotPixels = 192;

        public static Material GuyMaterial(ModelKit kit) => kit.Lit(Color.white, 0f, 0.3f, Resources.Load<Texture2D>("Art/MonopolyGuy/tex_6"));

        /// <summary>A playing piece about <paramref name="size"/> units across; <paramref name="pawnColor"/> colors the pawn.</summary>
        public static GameObject Make(ModelKit kit, int token, Color pawnColor, float size)
        {
            GameObject model = null;
            if (token < Parts.Length) model = kit.Part(Parts[token], size, kit.Lit(new Color(0.80f, 0.80f, 0.83f), 0.85f, 0.65f));
            else if (token == Parts.Length) model = kit.Model(GuyModel, size * 1.2f, GuyMaterial(kit));
            if (model == null)
            {
                model = Pawn(kit, pawnColor);
                model.transform.localScale = Vector3.one * (size / PawnSize);
            }
            return model;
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
