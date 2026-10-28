using System.Collections.Generic;
using UnityEngine;

namespace Monopoly.Game
{
    /// <summary>
    /// The web-swinger: a jointed figure (the Sp_* limbs in Vehicles.fbx) swinging block by block around the
    /// streets that ring the landmark's 3 x 3 cells. Each swing shoots a web to the side of the taller building
    /// beside the block and swings through like a pendulum, alternating hands; at each corner he lets go and
    /// flips into the next street. Legs tuck and kick and the free arm reaches through every swing.
    /// </summary>
    public sealed partial class CityView
    {
        /// <summary>The loop runs on the grid lines around the center cells: lines 3 to 6.</summary>
        const int LoopFrom = 3, LoopTo = 6;
        const float SwingSeconds = 0.95f;
        /// <summary>Height of the hand where one swing hands over to the next (over the cross streets).</summary>
        const float SwingHandoff = 0.85f;
        const float SpiderScale = 1.3f;

        struct SwingLeg
        {
            public Vector3 Start, End, Anchor;
            /// <summary>The first block after a corner: he flips into it before the web catches.</summary>
            public bool Corner;
        }

        Transform spider, web, torso, head, pelvis;
        Transform[] shoulders = new Transform[2], elbows = new Transform[2], hips = new Transform[2], knees = new Transform[2];
        readonly List<SwingLeg> route = new List<SwingLeg>();
        int leg;
        float legT;

        static float Line(int k) => -Half + k * TileW;

        void BuildSwinger()
        {
            var parts = new Dictionary<string, Transform>();
            spider = new GameObject("Web Swinger").transform;
            spider.SetParent(root, false);
            spider.localScale = Vector3.one * SpiderScale;
            Transform Part(string name, Transform parent, Vector3 at)
            {
                var joint = new GameObject(name).transform;
                joint.SetParent(parent, false);
                joint.localPosition = at;
                return library.Spawn("Vehicles", name, joint) != null ? joint : null;
            }
            pelvis = Part("Sp_Pelvis", spider, Vector3.zero);
            if (pelvis == null)
            {
                Destroy(spider.gameObject);
                spider = null;
                return;
            }
            torso = Part("Sp_Torso", pelvis, new Vector3(0f, 0.004f, 0f));
            head = Part("Sp_Head", torso, new Vector3(0f, 0.05f, 0f));
            for (int s = 0; s < 2; s++)
            {
                float side = s == 0 ? 1f : -1f;
                shoulders[s] = Part("Sp_UpperArm", torso, new Vector3(0.019f * side, 0.044f, 0f));
                elbows[s] = Part("Sp_Forearm", shoulders[s], new Vector3(0f, -0.028f, 0f));
                hips[s] = Part("Sp_Thigh", pelvis, new Vector3(0.009f * side, -0.004f, 0f));
                knees[s] = Part("Sp_Shin", hips[s], new Vector3(0f, -0.034f, 0f));
            }
            web = kit.Primitive(PrimitiveType.Cylinder, kit.Lit(new Color(0.95f, 0.95f, 0.95f), 0f, 0.6f), root).transform;
            web.name = "Web";
            PlanSwingRoute();
        }

        /// <summary>The legs of the loop: one per block, anchored on the taller of the two buildings flanking it.</summary>
        void PlanSwingRoute()
        {
            var corners = new[] { (LoopFrom, LoopFrom), (LoopTo, LoopFrom), (LoopTo, LoopTo), (LoopFrom, LoopTo) };
            for (int c = 0; c < 4; c++)
            {
                var (x0, z0) = corners[c];
                var (x1, z1) = corners[(c + 1) % 4];
                bool alongX = z0 == z1;
                int steps = alongX ? Mathf.Abs(x1 - x0) : Mathf.Abs(z1 - z0);
                int dir = alongX ? System.Math.Sign(x1 - x0) : System.Math.Sign(z1 - z0);
                for (int s = 0; s < steps; s++)
                {
                    int p = (alongX ? x0 : z0) + s * dir, q = alongX ? z0 : x0;
                    var start = alongX ? new Vector3(Line(p), 0f, Line(q)) : new Vector3(Line(q), 0f, Line(p));
                    var end = alongX ? new Vector3(Line(p + dir), 0f, Line(q)) : new Vector3(Line(q), 0f, Line(p + dir));
                    // The block lies in cell min(p, p + dir) along the street, on either side of line q.
                    int cell = Mathf.Min(p, p + dir);
                    float best = -1f;
                    Vector3 anchor = Vector3.zero;
                    foreach (int across in new[] { q - 1, q })
                    {
                        int i = alongX ? cell : across, j = alongX ? across : cell;
                        float top = roofs[i, j];
                        if (top <= best) continue;
                        best = top;
                        var center = Cell(i, j);
                        // On the street-side face of that building, high but below its roof.
                        var toStreet = alongX ? new Vector3(0f, 0f, Line(q) - center.z) : new Vector3(Line(q) - center.x, 0f, 0f);
                        anchor = center + toStreet.normalized * TileW * Pad * 0.36f;
                        anchor.y = Mathf.Clamp(top - 0.06f, SwingHandoff + 0.5f, SwingHandoff + 1.4f);
                    }
                    route.Add(new SwingLeg { Start = start + Vector3.up * SwingHandoff, End = end + Vector3.up * SwingHandoff, Anchor = anchor, Corner = s == 0 });
                }
            }
        }

        void Swing()
        {
            if (spider == null || route.Count == 0) return;
            legT += Time.deltaTime / SwingSeconds;
            if (legT >= 1f)
            {
                legT -= 1f;
                leg = (leg + 1) % route.Count;
            }
            var l = route[leg];
            float s = legT;

            // The hand swings from the start to the end of the block like a pendulum under the anchor:
            // slow at the ends, lowest and fastest in the middle.
            var travel = (l.End - l.Start).normalized;
            var lateral = Vector3.Cross(Vector3.up, travel);
            var mid = (l.Start + l.End) / 2f;
            float half = Vector3.Distance(l.Start, l.End) / 2f;
            float along = -Mathf.Cos(s * Mathf.PI) * half;
            float side = Vector3.Dot(mid - l.Anchor, lateral);
            float alongAnchor = Vector3.Dot(l.Anchor - mid, travel);
            float drop = l.Anchor.y - SwingHandoff;
            float radius2 = half * half + side * side + drop * drop;
            float dx = along - alongAnchor;
            float below = Mathf.Sqrt(Mathf.Max(0.01f, radius2 - dx * dx - side * side));
            var hand = mid + travel * along;
            hand.y = l.Anchor.y - below;

            // Body up toward the web, facing the way he travels; on a corner he flips in a tuck first.
            var up = (l.Anchor - hand).normalized;
            var rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(travel, up), up);
            bool flipping = l.Corner && s < 0.55f;
            if (flipping) rotation *= Quaternion.Euler(-360f * Mathf.SmoothStep(0f, 1f, s / 0.55f), 0f, 0f);
            spider.rotation = rotation;

            Pose(s, leg % 2, flipping);
            // Move the figure so the holding hand is on the web.
            var tip = elbows[leg % 2].TransformPoint(new Vector3(0f, -0.03f, 0f));
            spider.position += hand - tip;

            // The web: shot from the hand at the start of the swing, let go at the end (and during a flip).
            float shoot = l.Corner ? Mathf.InverseLerp(0.55f, 0.68f, s) : Mathf.InverseLerp(0f, 0.1f, s);
            bool attached = shoot > 0f && s < 0.95f;
            web.gameObject.SetActive(attached);
            if (attached)
            {
                var end = Vector3.Lerp(hand, l.Anchor, shoot);
                web.position = (hand + end) / 2f;
                web.rotation = Quaternion.FromToRotation(Vector3.up, (end - hand).normalized);
                web.localScale = new Vector3(0.006f, Vector3.Distance(end, hand) / 2f, 0.006f);
            }
        }

        /// <summary>
        /// The pose through a swing: the holding arm straight up the web, the other reaching ahead then trailing,
        /// knees tucked at the ends of the arc and legs stretched through the bottom; in a flip, a tight tuck.
        /// </summary>
        void Pose(float s, int hold, bool tuck)
        {
            float arc = Mathf.Sin(s * Mathf.PI);
            for (int k = 0; k < 2; k++)
            {
                float side = k == 0 ? 1f : -1f;
                if (tuck)
                {
                    shoulders[k].localRotation = Quaternion.Euler(-80f, 0f, side * 20f);
                    elbows[k].localRotation = Quaternion.Euler(-100f, 0f, 0f);
                    hips[k].localRotation = Quaternion.Euler(-110f, 0f, side * 10f);
                    knees[k].localRotation = Quaternion.Euler(130f, 0f, 0f);
                    continue;
                }
                if (k == hold)
                {
                    shoulders[k].localRotation = Quaternion.Euler(-8f, 0f, side * 172f);
                    elbows[k].localRotation = Quaternion.Euler(-5f, 0f, 0f);
                }
                else
                {
                    shoulders[k].localRotation = Quaternion.Euler(Mathf.Lerp(-70f, 40f, s), 0f, side * (35f + 20f * arc));
                    elbows[k].localRotation = Quaternion.Euler(-30f - 20f * arc, 0f, 0f);
                }
                // One leg leads, the other trails, both tucking up at the ends of the swing.
                float lead = k == hold ? 1f : 0.6f;
                hips[k].localRotation = Quaternion.Euler(-(15f + 70f * (1f - arc)) * lead, 0f, side * 6f);
                knees[k].localRotation = Quaternion.Euler(20f + 80f * (1f - arc) * lead, 0f, 0f);
            }
            torso.localRotation = Quaternion.Euler(tuck ? -35f : -10f * Mathf.Cos(s * Mathf.PI), 0f, 0f);
            head.localRotation = Quaternion.Euler(tuck ? -20f : 15f, 0f, 0f);
        }
    }
}
