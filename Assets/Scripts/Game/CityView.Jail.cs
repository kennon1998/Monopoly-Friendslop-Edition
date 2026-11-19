using System.Collections.Generic;
using UnityEngine;

namespace Monopoly.Game
{
    /// <summary>
    /// The jail, souped up like Monopoly Plus's: a tall barred cell that drops over the In Jail square while anyone is
    /// in jail (open between the bars, so the pieces stay in view), with 7 to 10 inmates in orange jumpsuits along its walls, a brick guard tower on the board's corner with a
    /// searchlight that sweeps its beam round and red and blue lights flashing on its roof, two smaller towers at the ends of
    /// the corner, and chain-link fences topped with barbed wire along the promenade.
    /// </summary>
    public sealed partial class CityView
    {
        readonly List<Transform> searchlights = new List<Transform>();
        readonly List<(Renderer light, int group)> sirens = new List<(Renderer, int)>();

        void BuildJail()
        {
            var jail = new Batcher();
            var steel = kit.Lit(new Color(0.24f, 0.25f, 0.28f), 0.75f, 0.55f);
            var stone = kit.Lit(new Color(0.62f, 0.6f, 0.56f), 0f, 0.2f);
            var roofTile = kit.Lit(new Color(0.42f, 0.24f, 0.18f), 0f, 0.25f);

            // The cell over the orange In Jail square (Jail.fbx JailCell, or primitives without it). It is its own
            // object so it can drop down only while someone is in jail.
            var cell = BoardLayout.PxToWorld(383f, 4413f);
            const float half = 0.68f;
            jailCell = new GameObject("Jail Cell").transform;
            jailCell.SetParent(root, false);
            var cellModel = library.Spawn("Jail", "JailCell", jailCell);
            if (cellModel != null) cellModel.transform.localPosition = cell;
            else CellPrimitives(cell, half, steel);
            jailCell.localPosition = Vector3.up * CellLift;
            jailCell.gameObject.SetActive(false);
            Inmates(cell, half);

            // The main guard tower on the corner of the promenade, a smaller one at each end of the jail corner.
            float r = (PromenadeFrom + PromenadeTo) / 2f;
            var corner = new Vector3(-r, PromenadeY, -r);
            GuardTower(jail, corner, 1.7f, 0.42f, "GuardTower", stone, roofTile, steel);
            float end = BoardLayout.BoardSize / 2f - (609f - 18f) / 4800f * BoardLayout.BoardSize;
            GuardTower(jail, new Vector3(-r, PromenadeY, -end - 0.15f), 1.1f, 0.3f, "GuardTowerSmall", stone, roofTile, steel);
            GuardTower(jail, new Vector3(-end - 0.15f, PromenadeY, -r), 1.1f, 0.3f, "GuardTowerSmall", stone, roofTile, steel);

            // Chain-link fences between them, along the board's edge, with barbed wire along the top.
            Fence(jail, new Vector3(-PromenadeFrom - 0.05f, PromenadeY, -end), new Vector3(-PromenadeFrom - 0.05f, PromenadeY, -PromenadeFrom - 0.05f), steel);
            Fence(jail, new Vector3(-end, PromenadeY, -PromenadeFrom - 0.05f), new Vector3(-PromenadeFrom - 0.05f, PromenadeY, -PromenadeFrom - 0.05f), steel);
            jail.Bake(root, "Jail", extraMeshes);
        }

        /// <summary>
        /// The fallback cell when Jail.fbx is missing: corner posts, a top frame, a grid of bars across the top and
        /// vertical bars down every side, baked under <see cref="jailCell"/>.
        /// </summary>
        void CellPrimitives(Vector3 cell, float half, Material steel)
        {
            var jail = new Batcher();
            const float height = 0.95f, bar = 0.016f;
            for (int c = 0; c < 4; c++)
            {
                var post = cell + CornerOffset(c, half);
                jail.Box(steel, post + Vector3.up * (height / 2f), new Vector3(0.05f, height, 0.05f));
                jail.Box(steel, post + Vector3.up * 0.02f, new Vector3(0.08f, 0.04f, 0.08f));
                jail.Ball(steel, post + Vector3.up * (height + 0.03f), Vector3.one * 0.07f);
            }
            foreach (float s in new[] { -1f, 1f })
            {
                jail.Box(steel, cell + new Vector3(0f, height, s * half), new Vector3(half * 2f + 0.05f, 0.04f, 0.04f));
                jail.Box(steel, cell + new Vector3(s * half, height, 0f), new Vector3(0.04f, 0.04f, half * 2f + 0.05f));
                jail.Box(steel, cell + new Vector3(0f, 0.03f, s * half), new Vector3(half * 2f, 0.02f, 0.03f));
                jail.Box(steel, cell + new Vector3(s * half, 0.03f, 0f), new Vector3(0.03f, 0.02f, half * 2f));
            }
            for (float t = -half + 0.12f; t < half - 0.05f; t += 0.12f)
            {
                foreach (float s in new[] { -1f, 1f })
                {
                    jail.Box(steel, cell + new Vector3(t, height / 2f, s * half), new Vector3(bar, height, bar));
                    jail.Box(steel, cell + new Vector3(s * half, height / 2f, t), new Vector3(bar, height, bar));
                }
                jail.Box(steel, cell + new Vector3(t, height + 0.005f, 0f), new Vector3(bar, bar, half * 2f));
                jail.Box(steel, cell + new Vector3(0f, height + 0.005f, t), new Vector3(half * 2f, bar, bar));
            }
            // A JAIL plate on the frame's city-facing top beam.
            jail.Box(kit.Lit(new Color(0.95f, 0.65f, 0.12f), 0.2f, 0.5f), cell + new Vector3(half * 0.25f, height + 0.08f, half), new Vector3(0.5f, 0.12f, 0.02f));

            jail.Bake(jailCell, "Jail Cell", extraMeshes);
        }

        /// <summary>
        /// Ten inmates in all-orange jumpsuits, skin pale to black, in the bands along the cell's two long walls
        /// (clear of the pieces' jail spots): talkers, wavers, one pacing and some doing jumping jacks. Each time the
        /// cell drops, 7 to 10 of them show (<see cref="inmatesShown"/>); they vanish when it lifts.
        /// </summary>
        void Inmates(Vector3 cell, float half)
        {
            var rng = new System.Random(1961);
            float wall = half - 0.11f;
            int slot = 0;
            Citizen Inmate(Activity kind, float x, float z, float yaw)
            {
                var c = new Citizen
                {
                    Kind = kind, Position = cell + new Vector3(x, 0f, z), Yaw = yaw, Inmate = true, InmateSlot = slot++,
                    Scale = 0.95f + 0.12f * (float)rng.NextDouble(), Phase = (float)rng.NextDouble() * 10f,
                    Hair = rng.Next(3) == 0 ? -1 : 0,
                    ShirtMat = inmateShirt, PantsMat = inmateShirt, SkinMat = inmateSkin[slot % inmateSkin.Length],
                };
                citizens.Add(c);
                return c;
            }
            // The first seven always show; slots 7 to 9 only when the drop picks 8 to 10.
            var pace = new[] { cell + new Vector3(-0.55f, 0f, -wall), cell + new Vector3(0.15f, 0f, -wall) };
            Inmate(Activity.Walk, pace[0].x - cell.x, -wall, 90f).Path = AddMover(null, pace, 0.05f, 0.3f);
            Inmate(Activity.Chat, -0.42f, wall, 90f);
            Inmate(Activity.Chat, -0.33f, wall, -90f);
            Inmate(Activity.Chat, 0.12f, wall, 180f);
            Inmate(Activity.Wave, 0.5f, wall, 180f);
            Inmate(Activity.Jump, 0.45f, -wall, 0f);
            Inmate(Activity.Chat, 0.28f, -wall, 0f);
            Inmate(Activity.Jump, -0.1f, wall, 180f);
            Inmate(Activity.Wave, 0.62f, -wall, 0f);
            Inmate(Activity.Chat, 0.32f, wall, 180f);
        }

        /// <summary>How many inmates (by <see cref="Citizen.InmateSlot"/>) show this time the cell is down.</summary>
        int inmatesShown = 10;

        void GuardTower(Batcher b, Vector3 foot, float height, float width, string model, Material stone, Material roofMat, Material steel)
        {
            float cabinY = height * 0.8f + 0.02f, reach = (width + 0.14f) / 2f + 0.02f;
            // Jail.fbx: a stone tower with a gallery the searchlight sweeps round and a cabin; its siren domes are
            // the chunks SirenRed / SirenBlue.
            var tower = library.Spawn("Jail", model, root);
            if (tower != null)
            {
                tower.transform.localPosition = foot;
                Searchlight(root, foot + Vector3.up * (cabinY + 0.12f), reach, new Vector3(0f, -0.3f, 1f), 2.4f, 0.7f);
                foreach (var light in tower.GetComponentsInChildren<Renderer>())
                {
                    if (light.name.EndsWith("_SirenRed")) sirens.Add((light, 0));
                    else if (light.name.EndsWith("_SirenBlue")) sirens.Add((light, 1));
                }
                return;
            }

            // Brick shaft on a stone footing, a stone band and an overhanging cabin with windows, then a hipped roof.
            b.Box(stone, foot + Vector3.up * 0.04f, new Vector3(width + 0.06f, 0.08f, width + 0.06f));
            b.Box(brickWorldMat, foot + Vector3.up * (height * 0.4f), new Vector3(width, height * 0.8f, width));
            b.Box(stone, foot + Vector3.up * (height * 0.8f), new Vector3(width + 0.08f, 0.04f, width + 0.08f));
            float cabin = width + 0.14f;
            b.Box(stone, foot + Vector3.up * (cabinY + 0.03f), new Vector3(cabin, 0.06f, cabin));
            for (int c = 0; c < 4; c++)
                b.Box(stone, foot + CornerOffset(c, cabin / 2f - 0.02f, cabinY + 0.13f), new Vector3(0.04f, 0.2f, 0.04f));
            b.Box(windowMat, foot + Vector3.up * (cabinY + 0.13f), new Vector3(cabin - 0.04f, 0.16f, cabin - 0.04f));
            b.Box(roofMat, foot + Vector3.up * (cabinY + 0.25f), new Vector3(cabin + 0.08f, 0.03f, cabin + 0.08f));
            b.Add(ConeMesh, roofMat, Matrix4x4.TRS(foot + Vector3.up * (cabinY + 0.265f), Quaternion.Euler(0f, 45f, 0f), new Vector3(cabin * 1.45f, 0.22f, cabin * 1.45f)));
            // Slit windows down the shaft.
            for (float y = 0.25f; y < height * 0.75f; y += 0.28f)
                b.Box(steel, foot + new Vector3(0f, y, -width / 2f - 0.002f), new Vector3(0.03f, 0.1f, 0.004f), castShadows: false);

            // A searchlight on a bracket that sweeps round, and siren lights on the roof that flash red and blue.
            Searchlight(root, foot + Vector3.up * (cabinY + 0.12f), reach, new Vector3(0f, -0.3f, 1f), 2.4f, 0.7f);
            var red = kit.Lit(new Color(1f, 0.15f, 0.1f), 0f, 0.9f);
            var blue = kit.Lit(new Color(0.2f, 0.4f, 1f), 0f, 0.9f);
            foreach (var (mat, side, group) in new[] { (red, -1f, 0), (blue, 1f, 1) })
            {
                var siren = kit.Ball(root, mat, foot + new Vector3(side * 0.05f, cabinY + 0.42f, 0f), Vector3.one * 0.05f);
                sirens.Add((siren.GetComponent<Renderer>(), group));
            }
        }

        /// <summary>A chain-link fence from a to b: posts, rails, a diamond mesh and barbed wire coils on top.</summary>
        void Fence(Batcher b, Vector3 a, Vector3 c, Material steel)
        {
            const float height = 0.32f;
            var dir = c - a;
            float length = dir.magnitude;
            var along = dir / length;
            // Jail.fbx's Fence runs FenceLength along +Z (both C# fences are that long; stretched if that changes).
            var model = library.Spawn("Jail", "Fence", root);
            if (model != null)
            {
                model.transform.localPosition = a;
                model.transform.localRotation = Quaternion.LookRotation(along);
                model.transform.localScale = new Vector3(1f, 1f, length / FenceLength);
                return;
            }
            float yaw = Mathf.Atan2(along.x, along.z) * Mathf.Rad2Deg;
            var wire = kit.Lit(new Color(0.62f, 0.64f, 0.66f), 0.8f, 0.5f);
            for (float t = 0f; t <= length + 0.01f; t += 0.3f)
                b.Box(steel, a + along * t + Vector3.up * (height / 2f), new Vector3(0.022f, height, 0.022f), castShadows: false);
            foreach (float y in new[] { 0.02f, height })
                b.Box(steel, a + along * (length / 2f) + Vector3.up * y, new Vector3(0.012f, 0.012f, length), yaw, false);
            // The diamond mesh: two sets of thin diagonals.
            const float step = 0.05f;
            for (float t = 0f; t < length - step; t += step)
            {
                var mid = a + along * (t + step / 2f) + Vector3.up * (height / 2f);
                foreach (float lean in new[] { -1f, 1f })
                {
                    var rot = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(lean * Mathf.Atan2(step, height) * Mathf.Rad2Deg, 0f, 0f);
                    b.Box(wire, mid, new Vector3(0.003f, Mathf.Sqrt(height * height + step * step), 0.003f), rot, false);
                }
            }
            // Barbed wire: a coil of small loops along the top.
            for (float t = 0.02f; t < length; t += 0.035f)
            {
                var p = a + along * t + Vector3.up * (height + 0.03f);
                b.Box(wire, p, new Vector3(0.004f, 0.05f, 0.004f), Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(t * 2400f, 0f, 0f), false);
            }
        }

        const float FenceLength = 1.83375f;

        static Material beamMat;

        /// <summary>
        /// A searchlight that sweeps round: a lamp on an arm <paramref name="reach"/> out from the pivot at
        /// <paramref name="at"/> (world), throwing a soft additive beam along <paramref name="direction"/> (in the
        /// lamp's frame, +Z outward). Used on the jail towers and in front of hotels.
        /// </summary>
        Transform Searchlight(Transform parent, Vector3 at, float reach, Vector3 direction, float length, float width)
        {
            var pivot = new GameObject("Searchlight").transform;
            pivot.SetParent(parent, true);
            pivot.position = at;
            var steel = kit.Lit(new Color(0.24f, 0.25f, 0.28f), 0.75f, 0.55f);
            var lampAt = new Vector3(0f, 0f, reach);
            var dir = direction.normalized;
            // Jail.fbx: a lamp barrel (lens at +0.09 along dir) tilting in an upright yoke; primitives without it.
            var model = library.Spawn("Jail", "SearchlightHead", pivot);
            if (model != null)
            {
                model.transform.localPosition = lampAt;
                model.transform.localRotation = Quaternion.LookRotation(dir);
                var yoke = library.Spawn("Jail", "SearchlightYoke", pivot);
                if (yoke != null) yoke.transform.localPosition = lampAt;
            }
            else
            {
                var head = kit.Cylinder(pivot, steel, lampAt, 0.07f, 0.09f);
                head.transform.localRotation = Quaternion.FromToRotation(Vector3.up, dir);
                kit.Ball(pivot, lampGlobeMat, lampAt + dir * 0.09f, Vector3.one * 0.06f);
            }
            if (beamMat == null) beamMat = Resources.Load<Material>("Materials/Beam");
            if (beamMat != null)
            {
                // The cone's tip (local +Y) sits on the lamp and it widens out along the beam.
                var beam = new GameObject("Beam");
                beam.transform.SetParent(pivot, false);
                beam.transform.localPosition = lampAt + dir * (0.09f + length);
                beam.transform.localRotation = Quaternion.FromToRotation(Vector3.up, -dir);
                beam.transform.localScale = new Vector3(width, length, width);
                beam.AddComponent<MeshFilter>().sharedMesh = ConeMesh;
                var r = beam.AddComponent<MeshRenderer>();
                r.sharedMaterial = beamMat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            searchlights.Add(pivot);
            return pivot;
        }

        const float CellLift = 3f;
        Transform jailCell;
        bool jailOccupied;
        float cellDrop, cellVelocity;

        /// <summary>
        /// The big barred cell over In Jail drops down (with a bounce) while anyone is in jail and lifts away when the
        /// last prisoner leaves.
        /// </summary>
        public void SetJailOccupied(bool occupied)
        {
            // A fresh drop (the cell is up) brings a new crowd of 7 to 10; topping up an occupied cell keeps it.
            if (occupied && !jailOccupied && cellDrop < 0.9f) inmatesShown = Random.Range(7, 11);
            jailOccupied = occupied;
        }

        float alarmUntil;

        /// <summary>Someone is being sent to jail: the towers' red and blue lights flash fast while the siren wails.</summary>
        public void SoundAlarm() => alarmUntil = Time.time + 2.4f;

        void AnimateCell()
        {
            if (jailCell == null) return;
            float target = jailOccupied ? 1f : 0f;
            if (jailOccupied)
            {
                // Falls fast, overshoots a little into the ground and settles.
                cellVelocity += (target - cellDrop) * 60f * Time.deltaTime - cellVelocity * 9f * Time.deltaTime;
                cellDrop += cellVelocity * Time.deltaTime;
            }
            else
            {
                cellVelocity = 0f;
                cellDrop = Mathf.MoveTowards(cellDrop, 0f, Time.deltaTime * 1.4f);
            }
            jailCell.gameObject.SetActive(cellDrop > 0.002f || jailOccupied);
            cellDrop = Mathf.Clamp(cellDrop, 0f, 1.03f);
            jailCell.localPosition = Vector3.up * (CellLift * (1f - cellDrop));
        }

        void AnimateJail()
        {
            AnimateCell();
            float t = Time.time;
            for (int n = searchlights.Count - 1; n >= 0; n--)
            {
                // Hotel lights go with their building when it is rebuilt.
                if (searchlights[n] == null) { searchlights.RemoveAt(n); continue; }
                searchlights[n].rotation = Quaternion.Euler(0f, t * 35f + n * 120f, 0f);
            }
            bool redOn = Mathf.Repeat(t * (t < alarmUntil ? 7f : 2.5f), 1f) < 0.5f;
            foreach (var (light, group) in sirens)
                if (light != null) light.enabled = (group == 0) == redOn;
        }
    }
}
