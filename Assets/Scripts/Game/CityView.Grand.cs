using System.Collections.Generic;
using UnityEngine;

namespace Monopoly.Game
{
    /// <summary>
    /// Two places in downtown that take over whole runs of tower cells (the towers' seeded draws and build-order
    /// slots are still used up, so every other tower keeps its Blender model):
    /// <list type="bullet">
    /// <item>The Grand Park along the top row of downtown: a long formal park over the quiet cross streets, with a
    /// canal down the middle lined with fountain jets, a fountain plaza on the landmark's axis, avenues of trees,
    /// a lily pond with an island gazebo at the west end and flower parterres round a bandstand at the east end.</item>
    /// <item>The natural history museum on two cells by the west dice street (Landmarks.fbx), with a T. rex skeleton
    /// striding across its forecourt.</item>
    /// </list>
    /// </summary>
    public sealed partial class CityView
    {
        /// <summary>The top row of downtown is the Grand Park.</summary>
        static bool InGrandPark(int i, int j) => j == Cells - 2;

        /// <summary>The museum's two cells, by the west dice street.</summary>
        static bool InMuseum(int i, int j) => i == 1 && (j == 2 || j == 3);

        /// <summary>A cell given to the park or the museum: its tower's seeded draws are used up and its model slot skipped.</summary>
        void SkipTower()
        {
            Range(0.75f, 1.2f);
            Range(0.62f, 0.8f);
            Pick(Palette);
            towerCount++;
        }

        void GrandPark(float pad)
        {
            var a = Cell(1, Cells - 2);
            var b = Cell(Cells - 2, Cells - 2);
            float x0 = a.x - pad / 2f, x1 = b.x + pad / 2f, hz = pad / 2f, zc = a.z;
            var center = new Vector3((x0 + x1) / 2f, 0f, zc);
            float hx = (x1 - x0) / 2f;
            ground.Box(curbMat, new Vector3(center.x, (Base + WalkTop) / 2f, zc), new Vector3(hx * 2f, WalkTop - Base - 0.001f, hz * 2f), castShadows: false);
            Curbs(x0, x1, zc - hz, zc + hz);
            paveTop.WorldQuad(x0, x1, zc - hz, zc + hz, WalkTop, PaveTile);

            // The lawn: a long stadium shape inside a paved border.
            float lx = hx - 0.07f, lz = hz - 0.07f;
            var rim = new List<Vector3>();
            const int end = 14;
            for (int n = 0; n <= end; n++)
            {
                float t = -Mathf.PI / 2f + Mathf.PI * n / end;
                rim.Add(new Vector3(center.x + lx - lz + Mathf.Cos(t) * lz, WalkTop + 0.0006f, zc + Mathf.Sin(t) * lz));
            }
            for (int n = 0; n <= end; n++)
            {
                float t = Mathf.PI / 2f + Mathf.PI * n / end;
                rim.Add(new Vector3(center.x - lx + lz + Mathf.Cos(t) * lz, WalkTop + 0.0006f, zc + Mathf.Sin(t) * lz));
            }
            grassTop.Fan(new Vector3(center.x, WalkTop + 0.0006f, zc), rim, LawnTile);
            var top = new Vector3(center.x, WalkTop, zc);

            // Gravel walks either side of the canal, the whole length.
            foreach (float side in new[] { -1f, 1f })
                pathTop.WorldQuad(x0 + lz + 0.1f, x1 - lz - 0.1f, zc + side * 0.15f - 0.04f, zc + side * 0.15f + 0.04f, WalkTop + 0.0009f, 0.5f);

            // The canal: stone coping round a long water channel, fountain jets along it.
            float cx0 = center.x - hx * 0.62f, cx1 = center.x + hx * 0.62f;
            ground.Box(copingMat, new Vector3((cx0 + cx1) / 2f, WalkTop + 0.008f, zc), new Vector3(cx1 - cx0 + 0.03f, 0.016f, 0.15f));
            // A Blender rim standing just proud of the water round the basin's edge.
            EdgeStrips("Rim", cx0 - 0.015f, cx1 + 0.015f, zc - 0.075f, zc + 0.075f, WalkTop, 0.015f, 0f, castShadows: true);
            var canal = new MeshData();
            canal.WorldQuad(cx0, cx1, zc - 0.06f, zc + 0.06f, WalkTop + 0.0165f, 0.3f);
            Mesh(canal, "Canal", library.Water);
            for (float x = cx0 + 0.25f; x < cx1 - 0.2f; x += 0.42f)
            {
                if (Mathf.Abs(x - center.x) < 0.5f) continue;
                if (!Prop("JetBase", new Vector3(x, WalkTop + 0.016f, zc)))
                    ground.Cylinder(copingMat, new Vector3(x, WalkTop + 0.016f, zc), 0.03f, 0.012f, false);
                var jet = new GameObject("Jet").transform;
                jet.SetParent(root, false);
                jet.position = new Vector3(x, WalkTop + 0.03f, zc);
                Spray(jet, 0.05f);
            }

            // The plaza on the landmark's axis: cobbles round a tiered fountain.
            var plaza = new Vector3(Cell(4, 4).x, WalkTop, zc);
            cobbleTop.Disc(plaza + Vector3.up * 0.0012f, 0.4f, hz - 0.04f, 32);
            var fountain = new GameObject("Grand Fountain").transform;
            fountain.SetParent(root, false);
            fountain.position = plaza + Vector3.up * 0.002f;
            fountain.localScale = Vector3.one * 0.95f;
            var model = library.Spawn("Specials", "Fountain", fountain);
            if (model != null) Spray(fountain, CityModels.Top(model, fountain, "Tiers") - 0.03f);
            for (int n = 0; n < 4; n++)
            {
                float ang = n * Mathf.PI / 2f + Mathf.PI / 4f;
                Bench(plaza + new Vector3(Mathf.Cos(ang) * 0.32f, 0f, Mathf.Sin(ang) * 0.3f), new Vector3(-Mathf.Sin(ang), 0f, Mathf.Cos(ang)));
            }

            // Avenues of trees along both long edges, clear of the plaza and the two ends.
            for (float x = x0 + 0.7f; x < x1 - 0.6f; x += 0.38f)
            {
                if (Mathf.Abs(x - plaza.x) < 0.5f) continue;
                foreach (float side in new[] { -1f, 1f })
                    Tree(new Vector3(x + side * 0.08f, WalkTop, zc + side * (hz - 0.13f)), Range2(0.17f, 0.22f), 0.9f);
            }
            for (float x = cx0 + 0.45f; x < cx1 - 0.3f; x += 0.84f)
                if (Mathf.Abs(x - plaza.x) > 0.6f)
                    foreach (float side in new[] { -1f, 1f })
                        Bench(new Vector3(x, WalkTop, zc + side * 0.21f), Vector3.right);

            // West end: a lily pond with an island and a little domed gazebo on it, reeds and stepping stones.
            var pond = new Vector3(x0 + lz + 0.2f, WalkTop + 0.0013f, zc);
            mulchTop.Disc(pond, 0.36f, hz - 0.12f, 28);
            var water = new MeshData();
            water.Disc(pond + Vector3.up * 0.001f, 0.33f, hz - 0.15f, 28);
            Mesh(water, "Lily Pond", library.Water);
            var island = pond + Vector3.right * 0.04f;
            grassTop.Disc(island + Vector3.up * 0.002f, 0.12f, 0.1f, 16, 0f, LawnTile);
            Gazebo(island + Vector3.up * 0.002f, 0.8f);
            for (int n = 0; n < 7; n++)
            {
                float ang = n * 0.9f;
                var lily = pond + new Vector3(Mathf.Cos(ang) * 0.28f, 0f, Mathf.Sin(ang) * (hz - 0.2f));
                // Lily pads, every third one flowering.
                if (!Prop(n % 3 == 0 ? "LilyPad1" : "LilyPad0", lily, n * 61f))
                    ground.Cylinder(shrub2Mat, lily, 0.03f, 0.008f, false);
            }
            for (int n = 0; n < 6; n++)
                SteppingStone(pond + new Vector3(0.18f + n * 0.05f, 0.002f, 0.02f * (n % 2)), new Vector3(0.03f, 0.01f, 0.026f), n * 37f);

            // East end: flower parterres in rings round a bandstand.
            var east = new Vector3(x1 - lz - 0.2f, WalkTop, zc);
            pathTop.Disc(east + Vector3.up * 0.001f, 0.3f, hz - 0.1f, 28);
            for (int ring = 0; ring < 2; ring++)
            {
                mulchTop.Ring(east + Vector3.up * 0.0014f, 0.14f + ring * 0.09f, 0.19f + ring * 0.09f, 28);
                FlowerRing(east, 0.165f + ring * 0.09f, 14 + ring * 6);
            }
            Gazebo(east, 1f);
            for (int n = 0; n < 4; n++)
                Planter(east + new Vector3((n % 2 == 0 ? -1f : 1f) * 0.34f, 0f, (n / 2 == 0 ? -1f : 1f) * (hz - 0.1f)), n % 3);

            // People strolling the walks.
            foreach (float side in new[] { -1f, 1f })
            {
                var walk = new[] { new Vector3(x0 + lz + 0.15f, WalkTop, zc + side * 0.15f), new Vector3(x1 - lz - 0.15f, WalkTop, zc + side * 0.15f) };
                for (int n = 0; n < 8; n++)
                    Walker(n % 2 == 0 ? walk : new[] { walk[1], walk[0] }, 0.07f + 0.03f * (float)crowd.NextDouble(), n / 8f);
            }
        }

        /// <summary>A round gazebo: a stone floor, six slim columns and a green dome with a gold finial.</summary>
        void Gazebo(Vector3 g, float scale)
        {
            if (Prop("Gazebo", g, 0f, scale, true)) return;
            float s = scale;
            ground.Cylinder(copingMat, g, 0.2f * s, 0.012f);
            for (int n = 0; n < 6; n++)
            {
                float ang = n * Mathf.PI / 3f;
                ground.Cylinder(white, g + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * 0.085f * s + Vector3.up * 0.012f, 0.012f * s, 0.1f * s);
            }
            ground.Cylinder(white, g + Vector3.up * (0.012f + 0.1f * s), 0.21f * s, 0.012f);
            ground.Ball(kit.Lit(new Color(0.25f, 0.55f, 0.45f), 0.3f, 0.5f), g + Vector3.up * (0.024f + 0.1f * s), new Vector3(0.2f, 0.12f, 0.2f) * s);
            ground.Ball(kit.Lit(new Color(1f, 0.8f, 0.25f), 0.8f, 0.7f), g + Vector3.up * (0.09f + 0.1f * s), Vector3.one * 0.018f * s);
        }

        /// <summary>The natural history museum and its forecourt, facing the west dice street.</summary>
        void Museum(float pad)
        {
            var a = Cell(1, 2);
            var b = Cell(1, 3);
            float hx = pad / 2f, z0 = a.z - pad / 2f, z1 = b.z + pad / 2f;
            var center = new Vector3(a.x, 0f, (z0 + z1) / 2f);
            ground.Box(curbMat, new Vector3(center.x, (Base + WalkTop) / 2f, center.z), new Vector3(hx * 2f, WalkTop - Base - 0.001f, z1 - z0), castShadows: false);
            Curbs(center.x - hx, center.x + hx, z0, z1);
            paveTop.WorldQuad(center.x - hx, center.x + hx, z0, z1, WalkTop, PaveTile);
            // The forecourt on the west side: a cobbled terrace with lawns at either end.
            float fx0 = center.x - hx + 0.03f, fx1 = center.x - hx + 0.36f;
            cobbleTop.WorldQuad(fx0, fx1, z0 + 0.25f, z1 - 0.25f, WalkTop + 0.0008f, 0.5f);
            grassTop.WorldQuad(fx0, fx1, z0 + 0.04f, z0 + 0.22f, WalkTop + 0.0008f, LawnTile);
            grassTop.WorldQuad(fx0, fx1, z1 - 0.22f, z1 - 0.04f, WalkTop + 0.0008f, LawnTile);
            Tree(new Vector3((fx0 + fx1) / 2f, WalkTop, z1 - 0.13f), 0.2f, 0.9f);

            // The building: front (local -Z) toward the street, -X.
            var holder = new GameObject("Museum").transform;
            holder.SetParent(root, false);
            holder.SetPositionAndRotation(new Vector3(center.x + 0.22f, WalkTop, center.z), Quaternion.LookRotation(Vector3.right));
            holder.localScale = Vector3.one * 0.9f;
            if (library.Spawn("Landmarks", "Museum", holder) == null)
            {
                kit.Box(holder, kit.Lit(new Color(0.9f, 0.86f, 0.78f)), new Vector3(0f, 0.25f, 0f), new Vector3(1.8f, 0.5f, 0.5f));
                kit.Ball(holder, kit.Lit(new Color(0.45f, 0.65f, 0.6f), 0.3f, 0.5f), new Vector3(0f, 0.55f, 0f), new Vector3(0.4f, 0.35f, 0.4f));
            }
            roofs[1, 2] = roofs[1, 3] = WalkTop + CityModels.Top(holder.gameObject, holder);

            // The T. rex on the south half of the forecourt, clear of the steps, striding off down the street.
            var rex = new GameObject("T. rex").transform;
            rex.SetParent(root, false);
            rex.SetPositionAndRotation(new Vector3(fx0 + 0.11f, WalkTop + 0.001f, center.z - 0.45f), Quaternion.LookRotation(Vector3.back));
            rex.localScale = Vector3.one * 0.9f;
            library.Spawn("Landmarks", "TRex", rex);
            // Visitors gathered round it.
            for (int n = 0; n < 7; n++)
            {
                float ang = n * Mathf.PI * 2f / 7f;
                var at = rex.position + new Vector3(Mathf.Cos(ang) * 0.16f, 0f, Mathf.Sin(ang) * 0.3f);
                NewCitizen(n % 3 == 0 ? Activity.Wave : Activity.Chat, at, Mathf.Atan2(rex.position.x - at.x, rex.position.z - at.z) * Mathf.Rad2Deg);
            }
        }
    }
}
