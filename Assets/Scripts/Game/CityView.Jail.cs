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
            // The cell over the orange In Jail square (Jail.fbx JailCell). It is its own object so it can drop down
            // only while someone is in jail.
            var cell = BoardLayout.PxToWorld(383f, 4413f);
            const float half = 0.68f;
            jailCell = new GameObject("Jail Cell").transform;
            jailCell.SetParent(root, false);
            var cellModel = library.Spawn("Jail", "JailCell", jailCell);
            cellModel.transform.localPosition = cell;
            jailCell.localPosition = Vector3.up * CellLift;
            jailCell.gameObject.SetActive(false);
            Inmates(cell, half);

            // The main guard tower on the corner of the promenade, a smaller one at each end of the jail corner.
            float r = (PromenadeFrom + PromenadeTo) / 2f;
            var corner = new Vector3(-r, PromenadeY, -r);
            GuardTower(corner, 1.7f, 0.42f, "GuardTower");
            float end = BoardLayout.BoardSize / 2f - (609f - 18f) / 4800f * BoardLayout.BoardSize;
            GuardTower(new Vector3(-r, PromenadeY, -end - 0.15f), 1.1f, 0.3f, "GuardTowerSmall");
            GuardTower(new Vector3(-end - 0.15f, PromenadeY, -r), 1.1f, 0.3f, "GuardTowerSmall");

            // Chain-link fences between them, along the board's edge, with barbed wire along the top.
            Fence(new Vector3(-PromenadeFrom - 0.05f, PromenadeY, -end), new Vector3(-PromenadeFrom - 0.05f, PromenadeY, -PromenadeFrom - 0.05f));
            Fence(new Vector3(-end, PromenadeY, -PromenadeFrom - 0.05f), new Vector3(-PromenadeFrom - 0.05f, PromenadeY, -PromenadeFrom - 0.05f));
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

        void GuardTower(Vector3 foot, float height, float width, string model)
        {
            float cabinY = height * 0.8f + 0.02f, reach = (width + 0.14f) / 2f + 0.02f;
            // Jail.fbx: a stone tower with a gallery the searchlight sweeps round and a cabin; its siren domes are
            // the chunks SirenRed / SirenBlue.
            var tower = library.Spawn("Jail", model, root);
            tower.transform.localPosition = foot;
            Searchlight(root, foot + Vector3.up * (cabinY + 0.12f), reach, new Vector3(0f, -0.3f, 1f), 2.4f, 0.7f);
            foreach (var light in tower.GetComponentsInChildren<Renderer>())
            {
                if (light.name.EndsWith("_SirenRed")) sirens.Add((light, 0));
                else if (light.name.EndsWith("_SirenBlue")) sirens.Add((light, 1));
            }
        }

        /// <summary>A chain-link fence from a to b with barbed wire on top (Jail.fbx Fence, stretched to fit).</summary>
        void Fence(Vector3 a, Vector3 c)
        {
            var dir = c - a;
            // Jail.fbx's Fence runs FenceLength along +Z (both fences are that long; stretched if that changes).
            var model = library.Spawn("Jail", "Fence", root);
            model.transform.localPosition = a;
            model.transform.localRotation = Quaternion.LookRotation(dir);
            model.transform.localScale = new Vector3(1f, 1f, dir.magnitude / FenceLength);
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
            var lampAt = new Vector3(0f, 0f, reach);
            var dir = direction.normalized;
            // Jail.fbx: a lamp barrel (lens at +0.09 along dir) tilting in an upright yoke.
            var model = library.Spawn("Jail", "SearchlightHead", pivot);
            model.transform.localPosition = lampAt;
            model.transform.localRotation = Quaternion.LookRotation(dir);
            library.Spawn("Jail", "SearchlightYoke", pivot).transform.localPosition = lampAt;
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
