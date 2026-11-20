using System.Collections.Generic;
using Monopoly.Core;
using UnityEngine;

namespace Monopoly.Game
{
    /// <summary>
    /// IMGUI kit shared by the main menu and the game: reference-height scaling, flat shapes, matrix helpers that
    /// respect that scaling, the Monopoly Plus palette, and cached style variants so OnGUI does not allocate a
    /// GUIStyle for every label on every pass.
    /// </summary>
    public static class Gui
    {
        /// <summary>The GUI is laid out for a screen this many units tall and scaled to the real height.</summary>
        public const float RefHeight = 900f;

        public static readonly Color PanelBody = new Color(0.16f, 0.50f, 0.34f, 0.97f);
        public static readonly Color PanelHeader = new Color(0.09f, 0.36f, 0.23f, 1f);
        public static readonly Color Gold = new Color(1f, 0.82f, 0.25f);
        /// <summary>Red (sell, mortgage, cancel) and green (buy, build, propose) action buttons.</summary>
        public static readonly Color ActionRed = new Color(0.72f, 0.14f, 0.12f);
        public static readonly Color ActionGreen = new Color(0.18f, 0.58f, 0.26f);

        static float ScaleFactor => Screen.height / RefHeight;

        /// <summary>Scales the GUI to the reference height and returns the screen width in GUI units.</summary>
        public static float BeginScaled()
        {
            float scale = ScaleFactor;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            return Screen.width / scale;
        }

        /// <summary>A screen point (pixels, origin bottom left, as from Camera.WorldToScreenPoint) in GUI units.</summary>
        public static Vector2 FromScreen(Vector3 screenPoint)
        {
            float scale = ScaleFactor;
            return new Vector2(screenPoint.x / scale, (Screen.height - screenPoint.y) / scale);
        }

        public static string Money(int amount) => "$" + amount;

        public static Rect Inset(Rect r, float m) => new Rect(r.x + m, r.y + m, r.width - 2f * m, r.height - 2f * m);

        public static void Fill(Rect r, Color c, float radius = 0f) =>
            GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, c, 0f, radius);

        public static void Outline(Rect r, Color c, float width)
        {
            Fill(new Rect(r.x, r.y, r.width, width), c);
            Fill(new Rect(r.x, r.yMax - width, r.width, width), c);
            Fill(new Rect(r.x, r.y, width, r.height), c);
            Fill(new Rect(r.xMax - width, r.y, width, r.height), c);
        }

        /// <summary>
        /// Monopoly Plus panel: soft shadow, frosted white rim, a body that shades darker toward the bottom with faint
        /// light streaks, and a darker header of the given height with a light line under it.
        /// </summary>
        public static void Frame(Rect r, float headerHeight, Color body, Color header)
        {
            Shadow(r, 12f);
            GlassRim(r, 10f);
            Gradient(r, Color.Lerp(body, Color.white, 0.08f), Color.Lerp(body, Color.black, 0.2f), 10f);
            Sheen(r, 10f);
            var headTop = Color.Lerp(header, Color.white, 0.07f);
            var headBottom = Color.Lerp(header, Color.black, 0.15f);
            Gradient(new Rect(r.x, r.y, r.width, headerHeight), headTop, headBottom, 10f);
            // Square off the header's bottom corners with the matching end of the gradient.
            Gradient(new Rect(r.x, r.y + headerHeight - 12f, r.width, 12f), Color.Lerp(headTop, headBottom, (headerHeight - 12f) / headerHeight), headBottom);
            Fill(new Rect(r.x, r.y + headerHeight, r.width, 1.5f), new Color(1f, 1f, 1f, 0.16f));
        }

        public static void Frame(Rect r, float headerHeight) => Frame(r, headerHeight, PanelBody, PanelHeader);

        static readonly Dictionary<(Color, Color), Texture2D> gradients = new Dictionary<(Color, Color), Texture2D>();

        /// <summary>A vertical gradient from <paramref name="top"/> to <paramref name="bottom"/>, with rounded corners.</summary>
        public static void Gradient(Rect r, Color top, Color bottom, float radius = 0f)
        {
            // "t == null" also catches a texture Unity destroyed when a Play session ended (Play mode has no domain reload).
            if (!gradients.TryGetValue((top, bottom), out var t) || t == null)
            {
                t = new Texture2D(1, 32, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
                for (int y = 0; y < 32; y++) t.SetPixel(0, y, Color.Lerp(bottom, top, y / 31f));
                t.Apply();
                gradients[(top, bottom)] = t;
            }
            GUI.DrawTexture(r, t, ScaleMode.StretchToFill, true, 0f, Color.white, 0f, radius);
        }

        /// <summary>A soft drop shadow under a rounded panel.</summary>
        public static void Shadow(Rect r, float radius, float spread = 10f, float offset = 6f)
        {
            for (int n = 3; n >= 1; n--)
            {
                float g = spread * n / 3f;
                Fill(new Rect(r.x - g, r.y - g + offset, r.width + 2f * g, r.height + 2f * g), new Color(0f, 0f, 0f, 0.07f), radius + g);
            }
        }

        /// <summary>The frosted white rim Monopoly Plus puts around its panels and player cards.</summary>
        public static void GlassRim(Rect r, float radius, float width = 5f)
        {
            Fill(new Rect(r.x - width, r.y - width, r.width + 2f * width, r.height + 2f * width), new Color(1f, 1f, 1f, 0.42f), radius + width);
            Fill(new Rect(r.x - 1f, r.y - 1f, r.width + 2f, r.height + 2f), new Color(1f, 1f, 1f, 0.55f), radius + 1f);
        }

        static Texture2D sheen;

        /// <summary>Faint diagonal light streaks over a panel body, like the brushed green of Monopoly Plus dialogs.</summary>
        public static void Sheen(Rect r, float radius, float strength = 1f)
        {
            if (sheen == null)
            {
                const int N = 128;
                sheen = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float d = (x + y) / (2f * N);
                    float band = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(d * Mathf.PI * 3f + 0.6f)), 6f);
                    float glow = Mathf.Clamp01(1f - y / (float)N) * 0.5f;
                    sheen.SetPixel(x, y, new Color(1f, 1f, 1f, 0.05f * band + 0.04f * glow));
                }
                sheen.Apply();
            }
            GUI.DrawTexture(r, sheen, ScaleMode.StretchToFill, true, 0f, new Color(1f, 1f, 1f, strength), 0f, radius);
        }

        /// <summary>Text with a soft dark shadow under it, for titles over colored panels.</summary>
        public static void ShadowLabel(Rect r, string text, GUIStyle style, float alpha = 0.45f)
        {
            GUI.Label(new Rect(r.x + 1f, r.y + 2f, r.width, r.height), text, Style(style, color: new Color(0f, 0f, 0f, alpha)));
            GUI.Label(r, text, style);
        }

        /// <summary>
        /// A key prompt: a small dark rounded pill with the key's name, like the controller glyphs on Monopoly Plus
        /// buttons. Returns its width.
        /// </summary>
        public static float KeyPill(Vector2 at, string key, GUIStyle style, float height = 22f)
        {
            var size = style.CalcSize(new GUIContent(key));
            var r = new Rect(at.x, at.y, Mathf.Max(height, size.x + 12f), height);
            Fill(r, new Color(0.05f, 0.08f, 0.07f, 0.75f), height / 2f);
            Fill(Inset(r, 1.5f), new Color(1f, 1f, 1f, 0.12f), height / 2f - 1.5f);
            GUI.Label(r, key, style);
            return r.width;
        }

        public static Texture2D Solid(Color c)
        {
            var t = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
            t.SetPixel(0, 0, c);
            t.Apply();
            return t;
        }

        /// <summary>
        /// Rotates later GUI drawing around a pivot in GUI coordinates. GUIUtility.RotateAroundPivot ignores the UI
        /// scale in GUI.matrix, so its shapes drift off target at any resolution other than the reference one.
        /// Save GUI.matrix before and restore it after.
        /// </summary>
        public static void Rotate(float angle, Vector2 pivot) =>
            GUI.matrix *= Matrix4x4.Translate(pivot) * Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, angle)) * Matrix4x4.Translate(-pivot);

        /// <summary>Scales later GUI drawing around a pivot in GUI coordinates (see <see cref="Rotate"/>).</summary>
        public static void ScaleAround(float scale, Vector2 pivot) =>
            GUI.matrix *= Matrix4x4.Translate(pivot) * Matrix4x4.Scale(new Vector3(scale, scale, 1f)) * Matrix4x4.Translate(-pivot);

        readonly struct StyleKey : System.IEquatable<StyleKey>
        {
            readonly GUIStyle source;
            readonly int size;
            readonly TextAnchor? align;
            readonly FontStyle? font;
            readonly Color? color;
            readonly bool? wrap;

            public StyleKey(GUIStyle source, int size, TextAnchor? align, FontStyle? font, Color? color, bool? wrap)
            {
                this.source = source;
                this.size = size;
                this.align = align;
                this.font = font;
                this.color = color;
                this.wrap = wrap;
            }

            public bool Equals(StyleKey o) => ReferenceEquals(source, o.source) && size == o.size && align == o.align
                                              && font == o.font && color == o.color && wrap == o.wrap;
            public override bool Equals(object obj) => obj is StyleKey o && Equals(o);
            public override int GetHashCode() =>
                (System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(source), size, align, font, color, wrap).GetHashCode();
        }

        static readonly Dictionary<StyleKey, GUIStyle> variants = new Dictionary<StyleKey, GUIStyle>();

        /// <summary>
        /// A copy of <paramref name="source"/> with the given overrides, made once and reused. Only pass values from a
        /// small fixed set (no colors that change every frame), since each distinct combination is kept.
        /// </summary>
        public static GUIStyle Style(GUIStyle source, int size = 0, TextAnchor? align = null, FontStyle? font = null, Color? color = null, bool? wrap = null)
        {
            var key = new StyleKey(source, size, align, font, color, wrap);
            if (variants.TryGetValue(key, out var style)) return style;
            style = new GUIStyle(source);
            if (size > 0) style.fontSize = size;
            if (align.HasValue) style.alignment = align.Value;
            if (font.HasValue) style.fontStyle = font.Value;
            if (color.HasValue) style.normal.textColor = color.Value;
            if (wrap.HasValue) style.wordWrap = wrap.Value;
            variants[key] = style;
            return style;
        }

        /// <summary>
        /// The Graphics, Sound and Gameplay settings rows (<see cref="GameSettings"/>) from <paramref name="y"/> down
        /// inside <paramref name="r"/>, shared by the main menu's Settings page and the in-game menu.
        /// </summary>
        public static void SettingsRows(Rect r, ref float y, GUIStyle label, GUIStyle centered, GUIStyle button, GUIStyle heading)
        {
            float row = y;
            void Section(string text)
            {
                GUI.Label(new Rect(r.x + 30f, row, r.width - 60f, 28f), text, heading);
                row += 30f;
            }
            int Cycle(string name, string value, int index, int count)
            {
                GUI.Label(new Rect(r.x + 40f, row, 200f, 32f), name, label);
                int result = index;
                if (count > 0)
                {
                    if (GUI.Button(new Rect(r.xMax - 290f, row, 36f, 32f), "<", button)) result = ((index < 0 ? 0 : index) - 1 + count) % count;
                    if (GUI.Button(new Rect(r.xMax - 76f, row, 36f, 32f), ">", button)) result = ((index < 0 ? -1 : index) + 1) % count;
                }
                GUI.Label(new Rect(r.xMax - 254f, row, 178f, 32f), value, centered);
                row += 36f;
                return result;
            }
            bool Toggle(string name, bool value, out bool result)
            {
                GUI.Label(new Rect(r.x + 40f, row, 200f, 32f), name, label);
                result = GUI.Toggle(new Rect(r.xMax - 290f, row, 250f, 32f), value, value ? "On" : "Off", button);
                row += 36f;
                return result != value;
            }
            float Slider(string name, float value)
            {
                GUI.Label(new Rect(r.x + 40f, row, 200f, 32f), name, label);
                float result = GUI.HorizontalSlider(new Rect(r.xMax - 290f, row + 10f, 190f, 20f), value, 0f, 1f);
                GUI.Label(new Rect(r.xMax - 92f, row, 52f, 32f), Mathf.RoundToInt(result * 100f) + "%", centered);
                row += 32f;
                return result;
            }

            Section("Graphics");
            var sizes = GameSettings.Resolutions;
            int res = GameSettings.ResolutionIndex;
            string resLabel = res >= 0 && res < sizes.Length ? $"{sizes[res].width} x {sizes[res].height}" : $"{Screen.width} x {Screen.height}";
            int pick = Cycle("Resolution", resLabel, res, sizes.Length);
            if (pick != res && sizes.Length > 0) { GameSettings.ResolutionIndex = pick; GameSettings.Apply(); }
            if (Toggle("Fullscreen", GameSettings.Fullscreen, out bool full)) { GameSettings.Fullscreen = full; GameSettings.Apply(); }
            if (Toggle("VSync", GameSettings.VSync, out bool vsync)) { GameSettings.VSync = vsync; GameSettings.Apply(); }
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && !GameSettings.VSync;
            int fps = Cycle("Frame rate cap", GameSettings.FpsLabel(GameSettings.FpsIndex), GameSettings.FpsIndex, GameSettings.FpsOptions.Length);
            if (fps != GameSettings.FpsIndex) { GameSettings.FpsIndex = fps; GameSettings.Apply(); }
            GUI.enabled = enabled;
            var names = QualitySettings.names;
            int quality = Cycle("Graphics quality", names.Length > 0 ? names[GameSettings.Quality] : "Default", GameSettings.Quality, names.Length);
            if (quality != GameSettings.Quality) { GameSettings.Quality = quality; GameSettings.Apply(); }

            Section("Sound");
            GameSettings.MasterVolume = Slider("Master volume", GameSettings.MasterVolume);
            GameSettings.MusicVolume = Slider("Music", GameSettings.MusicVolume);
            GameSettings.EffectsVolume = Slider("Effects", GameSettings.EffectsVolume);

            Section("Gameplay");
            int speed = Cycle("Animation speed", GameSettings.AnimationSpeed + "x", GameSettings.SpeedIndex, GameSettings.SpeedOptions.Length);
            if (speed != GameSettings.SpeedIndex) GameSettings.SpeedIndex = speed;
            y = row;
        }

        static readonly Dictionary<string, Color> groupColors = new Dictionary<string, Color>();

        /// <summary>A color group's color from board.json, parsed once. False for railroads, utilities and unknown groups.</summary>
        public static bool TryGroupColor(GameData data, DeedData deed, out Color color)
        {
            color = default;
            if (deed.Kind != SpaceType.Property || deed.Group == null) return false;
            if (groupColors.TryGetValue(deed.Group, out color)) return true;
            if (!data.Groups.TryGetValue(deed.Group, out var g) || g.Color == null || !ColorUtility.TryParseHtmlString(g.Color, out color)) return false;
            groupColors[deed.Group] = color;
            return true;
        }
    }

    /// <summary>Easing curves shared by the GUI and the board.</summary>
    public static class Ease
    {
        /// <summary>Ease out with a little overshoot past 1 before settling, for things popping into place.</summary>
        public static float OutBack(float t) => 1f + 2.2f * Mathf.Pow(t - 1f, 3f) + 1.2f * Mathf.Pow(t - 1f, 2f);
    }
}
