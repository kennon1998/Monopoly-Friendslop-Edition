using System;
using Monopoly.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using static Monopoly.Game.Gui;

namespace Monopoly.Game
{
    /// <summary>
    /// Explore City, from the main menu: the board, the city and the world around it with no game running, for
    /// looking at the Blender models and the scenery. Two cameras:
    /// <list type="bullet">
    /// <item>Free look: hold the right mouse button to look, WASD to move, Q / E down and up, Shift to go fast,
    /// the scroll wheel sets the speed.</item>
    /// <item>Viewpoints: the camera holds still on a set view (overview, each side of the board, downtown,
    /// the waterfront, the rail yard, the park, the boulevard); Left / Right step through them, O orbits slowly.</item>
    /// </list>
    /// F (or Tab) switches between them, starting free look from wherever the viewpoint was. The number keys show
    /// every property at a development level (U: for sale, 0: owned, 1 to 4 houses, 5 hotels), B builds one house at
    /// a time across every lot up to hotels (B again pauses), J drops or lifts the jail cell with its inmates, M mortgages them all,
    /// C cycles the owner, H hides the help, Esc goes back to the menu. Nothing here touches a real game.
    /// </summary>
    public sealed class CityExplorer : MonoBehaviour
    {
        public Action Exit;

        static readonly (string name, Vector3 eye, Vector3 look)[] Viewpoints =
        {
            ("Overview", new Vector3(0f, 13f, -15f), new Vector3(0f, 0f, 0.5f)),
            ("GO side", new Vector3(3f, 3.2f, -10.5f), new Vector3(0f, 0.6f, -3f)),
            ("Jail side", new Vector3(-10.5f, 3.2f, -3f), new Vector3(-3f, 0.6f, 0f)),
            ("Free Parking side", new Vector3(-3f, 3.2f, 10.5f), new Vector3(0f, 0.6f, 3f)),
            ("Go To Jail side", new Vector3(10.5f, 3.2f, 3f), new Vector3(3f, 0.6f, 0f)),
            ("Downtown, street level", new Vector3(-1.75f, 0.35f, -3.6f), new Vector3(-1.4f, 0.9f, 1f)),
            ("Skyline", new Vector3(5f, 1.6f, -5f), new Vector3(0f, 2.2f, 0f)),
            ("Waterfront", new Vector3(-4f, 2.2f, -15f), new Vector3(2f, 0f, -10f)),
            ("Station", new Vector3(-15.5f, 2.4f, -5f), new Vector3(-11.5f, 0f, 2.5f)),
            ("Museum", new Vector3(-6.1f, 0.9f, -2.9f), new Vector3(-3.4f, 0.25f, -1.75f)),
            ("Grand Park", new Vector3(2.2f, 2.2f, 6.6f), new Vector3(0f, 0f, 3.5f)),
            ("Park and wheel", new Vector3(-6f, 2.4f, 15.5f), new Vector3(-1f, 1.2f, 10.5f)),
            ("Boulevard", new Vector3(9.8f, 0.9f, 11f), new Vector3(9.8f, 0.2f, 0f)),
            ("Horizon", new Vector3(0f, 6f, 22f), new Vector3(0f, 1f, -10f)),
            ("Colosseum", new Vector3(0f, 3.4f, 18.4f), new Vector3(0f, 0.55f, 24.35f)),
        };

        GameEngine engine;
        BoardView view;
        Camera cam;
        bool free, orbit, showHelp = true;
        int viewpoint;
        float yaw, pitch, speed = 3f, orbitAngle;
        Vector3 eyeVelocity, lookVelocity, eye, look;
        int level = -1, owner;
        bool mortgaged, building, jailDown;
        const float BuildInterval = 0.4f;
        float buildTimer;
        GUIStyle text, heading;

        void Start()
        {
            string Text(string file) => Resources.Load<TextAsset>("GameData/" + file).text;
            var data = GameData.Load(Text("board"), Text("deeds"), Text("chance"), Text("community_chest"), Text("rules"));
            var rng = new SystemRandom(7);
            engine = GameEngine.NewGame(data, new[] { "Explorer", "Guest", "Visitor", "Tourist" }, rng, rng, data.Rules.HouseRules.Clone());
            view = gameObject.AddComponent<BoardView>();
            view.Init(engine);
            view.Director.SetDepthOfField(false);
            view.Director.enabled = false;
            cam = Camera.main;
            eye = cam.transform.position;
            look = eye + cam.transform.forward * 5f;
            GoTo(0, true);
        }

        void OnDestroy()
        {
            if (view == null) return;
            view.Teardown();
            Destroy(view);
        }

        void GoTo(int index, bool snap)
        {
            viewpoint = (index % Viewpoints.Length + Viewpoints.Length) % Viewpoints.Length;
            free = false;
            orbit = false;
            if (!snap) return;
            eye = Viewpoints[viewpoint].eye;
            look = Viewpoints[viewpoint].look;
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || cam == null) return;
            if (kb.escapeKey.wasPressedThisFrame)
            {
                Exit?.Invoke();
                Destroy(this);
                return;
            }
            if (kb.hKey.wasPressedThisFrame) showHelp = !showHelp;
            if (kb.fKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame) ToggleFree();
            if (kb.rightArrowKey.wasPressedThisFrame) GoTo(viewpoint + 1, false);
            if (kb.leftArrowKey.wasPressedThisFrame) GoTo(viewpoint - 1, false);
            if (kb.oKey.wasPressedThisFrame && !free) { orbit = !orbit; orbitAngle = 0f; }
            ReadDevelopment(kb);
            if (kb.jKey.wasPressedThisFrame) view.City.SetJailOccupied(jailDown = !jailDown);
            if (kb.kKey.wasPressedThisFrame)
            {
                // The ride-along cameras use the board camera, which Explore City otherwise keeps switched off.
                view.CycleFunCamera();
                view.Director.enabled = view.FunCameraName != null;
                if (view.FunCameraName == null)
                {
                    eye = cam.transform.position;
                    look = eye + cam.transform.forward * 5f;
                }
            }
            if (view.FunCameraName != null) return;

            if (free) FreeLook(kb);
            else Hold();
        }

        void ToggleFree()
        {
            free = !free;
            if (!free) return;
            // Free look starts from the current view.
            var forward = (look - eye).normalized;
            yaw = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
            pitch = -Mathf.Asin(Mathf.Clamp(forward.y, -1f, 1f)) * Mathf.Rad2Deg;
            orbit = false;
        }

        void FreeLook(Keyboard kb)
        {
            var mouse = Mouse.current;
            float dt = Time.unscaledDeltaTime;
            if (mouse != null)
            {
                if (mouse.rightButton.isPressed)
                {
                    var delta = mouse.delta.ReadValue();
                    yaw += delta.x * 0.15f;
                    pitch = Mathf.Clamp(pitch - delta.y * 0.15f, -89f, 89f);
                }
                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f) speed = Mathf.Clamp(speed * (scroll > 0f ? 1.15f : 0.87f), 0.2f, 40f);
            }
            var rotation = Quaternion.Euler(pitch, yaw, 0f);
            var move = Vector3.zero;
            if (kb.wKey.isPressed) move += Vector3.forward;
            if (kb.sKey.isPressed) move += Vector3.back;
            if (kb.aKey.isPressed) move += Vector3.left;
            if (kb.dKey.isPressed) move += Vector3.right;
            var lift = (kb.eKey.isPressed ? 1f : 0f) - (kb.qKey.isPressed ? 1f : 0f);
            float boost = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed ? 3f : 1f;
            eye += (rotation * move + Vector3.up * lift) * (speed * boost * dt);
            eye.y = Mathf.Max(eye.y, 0.08f);
            look = eye + rotation * Vector3.forward;
            cam.transform.SetPositionAndRotation(eye, rotation);
        }

        /// <summary>Glides to the chosen viewpoint and holds there (or circles it slowly with O).</summary>
        void Hold()
        {
            var (_, targetEye, targetLook) = Viewpoints[viewpoint];
            if (orbit)
            {
                orbitAngle += Time.unscaledDeltaTime * 6f;
                targetEye = targetLook + Quaternion.Euler(0f, orbitAngle, 0f) * (targetEye - targetLook);
            }
            float dt = Time.unscaledDeltaTime;
            eye = Vector3.SmoothDamp(eye, targetEye, ref eyeVelocity, orbit ? 0.15f : 0.9f, Mathf.Infinity, dt);
            look = Vector3.SmoothDamp(look, targetLook, ref lookVelocity, orbit ? 0.15f : 0.7f, Mathf.Infinity, dt);
            cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye, Vector3.up));
        }

        /// <summary>Number keys, U, M and C dress every lot at once, with the usual build and sale animations.</summary>
        void ReadDevelopment(Keyboard kb)
        {
            int was = level;
            bool wasMortgaged = mortgaged;
            int wasOwner = owner;
            if (kb.uKey.wasPressedThisFrame) level = -1;
            for (int n = 0; n <= 5; n++)
                if (kb[Key.Digit0 + n].wasPressedThisFrame || kb[Key.Numpad0 + n].wasPressedThisFrame) level = n;
            if (kb.mKey.wasPressedThisFrame) mortgaged = !mortgaged;
            if (kb.cKey.wasPressedThisFrame) owner = (owner + 1) % engine.State.Players.Count;
            if (kb.bKey.wasPressedThisFrame) building = !building;
            if (was != level) building = false;
            if (building) { BuildNext(); was = level; wasMortgaged = mortgaged; } // BuildNext already dressed the lots
            if (was == level && wasMortgaged == mortgaged && wasOwner == owner) return;

            foreach (var d in engine.State.Deeds)
            {
                var kind = engine.Data.Deed(d.Index).Kind;
                d.Owner = level < 0 ? -1 : owner;
                d.Buildings = level < 0 || kind != SpaceType.Property ? 0 : level;
                d.Mortgaged = level >= 0 && mortgaged && d.Buildings == 0;
            }
            view.ShowDeeds();
        }

        /// <summary>
        /// B: adds one house at a time, every <see cref="BuildInterval"/> seconds, to the least built lot (board order
        /// breaks ties), so the whole city goes up evenly from owned lots to hotels; B again pauses.
        /// </summary>
        void BuildNext()
        {
            buildTimer -= Time.unscaledDeltaTime;
            if (buildTimer > 0f) return;
            buildTimer = BuildInterval;
            mortgaged = false;
            if (level < 0)
            {
                // From for sale: every lot is bought first, then building starts on the next step.
                level = 0;
                foreach (var d in engine.State.Deeds) { d.Owner = owner; d.Buildings = 0; d.Mortgaged = false; }
                view.ShowDeeds();
                return;
            }
            DeedState next = null;
            foreach (var d in engine.State.Deeds)
                if (engine.Data.Deed(d.Index).Kind == SpaceType.Property && d.Buildings < 5 && (next == null || d.Buildings < next.Buildings))
                    next = d;
            if (next == null) { building = false; return; }
            next.Mortgaged = false;
            next.Buildings++;
            int lowest = 5;
            foreach (var d in engine.State.Deeds)
                if (engine.Data.Deed(d.Index).Kind == SpaceType.Property) lowest = Mathf.Min(lowest, d.Buildings);
            level = lowest;
            view.ShowDeeds();
        }

        void OnGUI()
        {
            if (!showHelp) return;
            if (text == null)
            {
                text = new GUIStyle(GUI.skin.label) { fontSize = 15, normal = { textColor = Color.white }, wordWrap = false };
                heading = new GUIStyle(text) { fontSize = 19, fontStyle = FontStyle.Bold };
            }
            BeginScaled();
            var r = new Rect(24f, RefHeight - 236f, 400f, 212f);
            Fill(r, new Color(0f, 0f, 0f, 0.55f), 12f);
            string mode = view.FunCameraName != null ? view.FunCameraName + "  (K: next)" : free ? $"Free look  (speed {speed:0.0})" : $"Viewpoint: {Viewpoints[viewpoint].name}{(orbit ? "  (orbiting)" : "")}";
            GUI.Label(new Rect(r.x + 16f, r.y + 10f, r.width - 32f, 26f), "Explore City", heading);
            GUI.Label(new Rect(r.x + 16f, r.y + 38f, r.width - 32f, 22f), mode, text);
            string lots = level < 0 ? "for sale" : level == 0 ? "owned" : level == 5 ? "hotels" : $"{level} house{(level > 1 ? "s" : "")}";
            string lotState = building ? $"building one by one, at least {lots}" : lots + (mortgaged && level >= 0 ? ", mortgaged" : "");
            GUI.Label(new Rect(r.x + 16f, r.y + 60f, r.width - 32f, 22f), "Lots: " + lotState, text);
            string help = free
                ? "Right mouse: look   WASD: move   Q/E: down/up\nShift: fast   Scroll: speed   F: viewpoints"
                : "Left/Right: next view   O: orbit   F: free look";
            GUI.Label(new Rect(r.x + 16f, r.y + 90f, r.width - 32f, 44f), help, text);
            GUI.Label(new Rect(r.x + 16f, r.y + 138f, r.width - 32f, 66f), "U: for sale   0: owned   1-4: houses   5: hotels\nB: build one by one   M: mortgage   C: owner\nJ: jail cell   K: ride along   H: hide   Esc: menu", text);
        }
    }
}
