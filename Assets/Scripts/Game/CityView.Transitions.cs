using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Monopoly.Game
{
    /// <summary>
    /// How a lot changes on screen, and the little effects that go with it:
    /// <list type="bullet">
    /// <item>For sale: a FOR SALE board hanging from a post arm, swaying in the breeze.</item>
    /// <item>Bought (or traded): the sign flies off, the old building sinks and the new one pops up in a burst of
    /// confetti in the owner's color.</item>
    /// <item>A house or hotel built: scaffolding springs up with builders on it, a tower crane climbs beside the lot
    /// and swings a load over the roof for each floor, which rises with a squash and stretch in puffs of dust and
    /// sparks; it ends in a pop of confetti and the site packs up. A hotel finishes with a big fireworks show.</item>
    /// <item>A house sold: the building lowers back down in a cloud of dust.</item>
    /// <item>Mortgaged: the building goes gray and a red MORTGAGED banner unrolls across its front, crossed with
    /// chains and a padlock that swings. Mortgage lifted: a burst of gold sparkles and a little bounce.</item>
    /// <item>Bankrupt: the building falls apart in a cloud of dust.</item>
    /// </list>
    /// Fountains spray droplets from their top bowl into the basin. All of it follows the board's animation speed.
    /// </summary>
    public sealed partial class CityView
    {
        enum Change { Appear, Crumble, Sold, Traded, Mortgaged, Unmortgaged, Built, Demolished }

        /// <summary>Something hanging that sways about one local axis (signs, padlocks).</summary>
        readonly List<(Transform pivot, Vector3 axis, float amplitude, float speed, float phase)> dangling = new List<(Transform, Vector3, float, float, float)>();

        /// <summary>Short-lived bits: confetti, dust, sparks, fireworks.</summary>
        sealed class Bit
        {
            public Transform T;
            public Vector3 Velocity, Spin, Scale;
            public float Life, Age, Gravity, Grow;
        }
        readonly List<Bit> bits = new List<Bit>();

        /// <summary>A fountain's droplets: (drop, fountain, top height, phase, heading).</summary>
        readonly List<(Transform drop, Transform fountain, float top, float phase, float heading)> drops = new List<(Transform, Transform, float, float, float)>();

        /// <summary>Each lot's construction site while it stands, so a newer change on the lot clears it at once.</summary>
        readonly Dictionary<Lot, GameObject> sites = new Dictionary<Lot, GameObject>();

        /// <summary>Firework shows and flash lights playing now; past a few, new ones are trimmed so a city of hotels stays smooth.</summary>
        int fireworkShows, flashes;

        enum Burst { Peony, Ring, Willow, Crackle }

        Change Classify(Lot lot, int level, int owner, bool mortgaged)
        {
            if (lot.Building == null) return Change.Appear;
            if (lot.Owner >= 0 && owner < 0) return Change.Crumble;
            if (lot.Owner < 0 && owner >= 0) return Change.Sold;
            if (lot.Owner != owner) return Change.Traded;
            if (!lot.Mortgaged && mortgaged) return Change.Mortgaged;
            if (lot.Mortgaged && !mortgaged) return Change.Unmortgaged;
            return level > lot.Level ? Change.Built : Change.Demolished;
        }

        /// <summary>Height of the highest point of <paramref name="g"/> above its origin.</summary>
        static float Height(GameObject g)
        {
            float top = 0f;
            foreach (var r in g.GetComponentsInChildren<Renderer>()) top = Mathf.Max(top, r.bounds.max.y);
            return top - g.transform.position.y;
        }

        /// <summary>Runs a builder and returns the height of what it built into <paramref name="holder"/>.</summary>
        static float Built(Transform holder, Action build)
        {
            build();
            return Height(holder.gameObject);
        }

        IEnumerator Transition(Change change, GameObject old, Lot lot, float oldTop)
        {
            var building = lot.Building;
            var t = building.transform;
            float top = Height(building);
            var owner = lot.Owner >= 0 ? BoardView.PlayerColors[lot.Owner] : Color.white;
            // A build still going up here is superseded: its crane and scaffolding go now, not after it finishes.
            if (sites.TryGetValue(lot, out var stale))
            {
                if (stale != null) Destroy(stale);
                sites.Remove(lot);
            }
            switch (change)
            {
                case Change.Appear:
                    yield return Rise(t, 0f, true);
                    break;
                case Change.Crumble:
                    StartCoroutine(Crumble(old));
                    Dust(lot.Center, lot.Width, 18, 1.2f);
                    yield return Rise(t, 1.0f, false);
                    break;
                case Change.Sold:
                case Change.Traded:
                    if (old != null)
                    {
                        FlingSign(old);
                        StartCoroutine(Sink(old));
                    }
                    if (change == Change.Sold)
                    {
                        // Like Monopoly Plus: a crate in the owner's color drops onto the lot and bursts open.
                        t.localScale = new Vector3(1f, 0.001f, 1f);
                        yield return CrateDrop(lot, owner);
                        yield return Rise(t, 0f, true);
                    }
                    else yield return Rise(t, 0.25f, true);
                    Confetti(lot.Center + Vector3.up * (Base + top * 0.8f), owner, 36);
                    break;
                case Change.Mortgaged:
                    Destroy(old);
                    Dust(lot.Center, lot.Width, 8, 0.6f);
                    yield return Unroll(t);
                    break;
                case Change.Unmortgaged:
                    Destroy(old);
                    Sparkle(lot.Center + Vector3.up * (Base + top * 0.6f), 24);
                    yield return Bounce(t);
                    break;
                case Change.Built:
                    Destroy(old);
                    yield return Construct(lot, t, oldTop, top, lot.Level == 5, owner);
                    break;
                case Change.Demolished:
                    Destroy(old);
                    yield return Lower(lot, t, oldTop, top);
                    break;
            }
        }

        // ---- for sale and mortgage props ----

        /// <summary>A FOR SALE board hanging from the arm of a post at the front left of the lot, clear of porches.</summary>
        void Sign(Transform holder, float w)
        {
            // At least 0.235 out so the arm clears the casino's canopy on the small corner lots.
            float x = -w * 0.4f, z = -Mathf.Max(w * 0.52f, 0.235f);
            var post = library.Spawn(LotFx, "SignPost", holder);
            if (post != null) post.transform.localPosition = new Vector3(x, 0f, z);
            else
            {
                Box(holder, wood, new Vector3(x, 0.1f, z), new Vector3(0.012f, 0.2f, 0.012f));
                Box(holder, wood, new Vector3(x + 0.05f, 0.195f, z), new Vector3(0.11f, 0.01f, 0.01f));
            }
            var pivot = new GameObject("Sign").transform;
            pivot.SetParent(holder, false);
            pivot.localPosition = new Vector3(x + 0.062f, 0.19f, z);
            if (library.Spawn(LotFx, "SignBoard", pivot) == null)
            {
                foreach (float cx in new[] { -0.035f, 0.035f })
                    Box(pivot, metal, new Vector3(cx, -0.012f, 0f), new Vector3(0.002f, 0.024f, 0.002f));
                Box(pivot, white, new Vector3(0f, -0.06f, 0f), new Vector3(0.1f, 0.07f, 0.008f));
                Box(pivot, beacon, new Vector3(0f, -0.05f, -0.0045f), new Vector3(0.088f, 0.022f, 0.002f));
                Box(pivot, kit.Lit(new Color(0.15f, 0.15f, 0.18f)), new Vector3(0f, -0.078f, -0.0045f), new Vector3(0.06f, 0.008f, 0.002f));
            }
            dangling.Add((pivot, Vector3.right, 10f, 1.7f, Phase(holder.position)));
        }

        /// <summary>
        /// A red MORTGAGED banner hung across the front from a rod (child "Banner", unrolled by <see cref="Unroll"/>),
        /// with crossed chains and a padlock (child "Padlock") that swings.
        /// </summary>
        void MortgageBanner(Transform holder, float w, float top)
        {
            float y = Mathf.Clamp(top * 0.55f, 0.13f, 0.32f) + 0.05f, z = -w * 0.47f, bw = w * 0.85f;
            // Pushed out in front of the few models whose eaves or canopies reach past it at banner height.
            if (BannerFronts.TryGetValue(LotIndex(holder), out float front)) z = Mathf.Min(z, front - 0.02f);
            var pivot = new GameObject("Banner").transform;
            pivot.SetParent(holder, false);
            pivot.localPosition = new Vector3(0f, y, z);
            // The Blender banner is modeled 0.4 wide and stretched to fit; its rod knobs and chain links keep their size.
            var cloth = library.Spawn(LotFx, "Banner", pivot);
            if (cloth != null)
            {
                cloth.transform.localScale = new Vector3(bw / 0.4f, 1f, 1f);
                foreach (float sx in new[] { -1f, 1f })
                {
                    var knob = library.Spawn(LotFx, "RodKnob", pivot);
                    if (knob != null) knob.transform.localPosition = new Vector3(sx * (bw / 2f + 0.014f), 0f, 0f);
                }
            }
            else
            {
                Box(pivot, kit.Lit(new Color(0.35f, 0.08f, 0.06f), 0.3f, 0.4f), Vector3.zero, new Vector3(bw + 0.02f, 0.008f, 0.008f));
                Box(pivot, kit.Lit(new Color(0.8f, 0.1f, 0.08f), 0f, 0.35f), new Vector3(0f, -0.045f, 0f), new Vector3(bw, 0.09f, 0.004f));
                Box(pivot, white, new Vector3(0f, -0.045f, -0.003f), new Vector3(bw * 0.78f, 0.026f, 0.002f));
            }
            var chain = kit.Lit(new Color(0.25f, 0.25f, 0.27f), 0.7f, 0.5f);
            float angle = Mathf.Atan2(0.09f, bw) * Mathf.Rad2Deg, length = Mathf.Sqrt(bw * bw + 0.0081f);
            foreach (float a in new[] { angle, -angle })
            {
                var links = library.Spawn(LotFx, "Chain", pivot);
                var t = links != null ? links.transform : Box(pivot, chain, Vector3.zero, new Vector3(length, 0.006f, 0.004f)).transform;
                t.localPosition = new Vector3(0f, -0.045f, links != null ? -0.0085f : -0.006f);
                t.localRotation = Quaternion.Euler(0f, 0f, a);
                if (links != null) t.localScale = new Vector3(length / 0.4f, 1f, 1f);
            }
            var lockPivot = new GameObject("Padlock").transform;
            lockPivot.SetParent(pivot, false);
            lockPivot.localPosition = new Vector3(0f, -0.045f, -0.01f);
            if (library.Spawn(LotFx, "Padlock", lockPivot) == null)
            {
                var gold = kit.Lit(new Color(0.95f, 0.76f, 0.28f), 0.8f, 0.6f);
                Box(lockPivot, gold, new Vector3(0f, -0.034f, 0f), new Vector3(0.032f, 0.028f, 0.012f));
                Box(lockPivot, chain, new Vector3(0f, -0.036f, -0.0065f), new Vector3(0.005f, 0.01f, 0.002f));
                foreach (float sx in new[] { -0.011f, 0.011f })
                    Box(lockPivot, metal, new Vector3(sx, -0.012f, 0f), new Vector3(0.004f, 0.022f, 0.004f));
                Box(lockPivot, metal, new Vector3(0f, -0.001f, 0f), new Vector3(0.026f, 0.004f, 0.004f));
            }
            dangling.Add((lockPivot, Vector3.forward, 14f, 2.3f, Phase(holder.position)));
        }

        static float Phase(Vector3 p) => Mathf.Repeat(p.x * 1.7f + p.z * 2.3f, Mathf.PI * 2f);

        /// <summary>The banner unrolls down from its rod and the padlock drops in with a bounce.</summary>
        IEnumerator Unroll(Transform building)
        {
            var banner = building.Find("Banner");
            if (banner == null) yield break;
            var padlock = banner.Find("Padlock");
            var rest = padlock != null ? padlock.localPosition : Vector3.zero;
            for (float k = 0f; k < 1f; k += Step / 0.7f)
            {
                if (banner == null) yield break;
                banner.localScale = new Vector3(1f, Mathf.Max(0.02f, Mathf.Clamp01(k * 1.6f)), 1f);
                if (padlock != null) padlock.localPosition = rest + Vector3.up * (0.12f * (1f - Ease.OutBack(Mathf.Clamp01(k * 1.4f - 0.4f))));
                yield return null;
            }
            if (banner != null) banner.localScale = Vector3.one;
            if (padlock != null) padlock.localPosition = rest;
        }

        /// <summary>The old building's FOR SALE board pops off its post and tumbles away.</summary>
        void FlingSign(GameObject old)
        {
            var sign = old.transform.Find("Sign");
            if (sign == null) return;
            sign.SetParent(root, true);
            bits.Add(new Bit { T = sign, Velocity = Vector3.up * 1.1f + old.transform.right * 0.4f, Spin = new Vector3(400f, 200f, 90f), Scale = sign.localScale, Life = 1.1f, Gravity = 2.5f });
        }

        // ---- building and selling ----

        /// <summary>
        /// Scaffolding springs up and a tower crane climbs its mast beside the lot, slewing its jib in. Then, a floor at
        /// a time, the jib swings its load over the roof and the new floor goes up: it dips first, stretches thin as it
        /// rises, overshoots and lands with a squash and a wobble, in a puff of dust and welding sparks, while builders
        /// in hard hats hammer away on the scaffold, climbing as the building grows. On completion the building settles
        /// with a last squash, confetti in the owner's color pops off the roof, the scaffold drops and the crane swings
        /// away and climbs back down. A hotel ends in fireworks. About 2.6 seconds for a house, 3.5 for a hotel.
        /// </summary>
        IEnumerator Construct(Lot lot, Transform building, float oldTop, float newTop, bool hotel, Color owner)
        {
            float from = Mathf.Clamp(oldTop / Mathf.Max(0.01f, newTop), 0.05f, 1f);
            building.localScale = new Vector3(1f, from, 1f);
            var site = new GameObject("Construction").transform;
            site.SetParent(root, false);
            site.SetPositionAndRotation(building.position, building.rotation);
            var siteObject = site.gameObject;
            sites[lot] = siteObject;
            float w = lot.Width;
            float scaffoldHeight = newTop + 0.04f;
            var scaffold = Scaffold(site, w * 0.98f, w * 0.82f, scaffoldHeight).transform;
            // The scaffold's lift height (as ScaffoldModules stretches it), so the builders stand on its planks.
            float lift = scaffoldHeight / Mathf.Max(1, Mathf.RoundToInt(scaffoldHeight / 0.11f));
            var (crew, arms) = Crew(site, w * 0.49f + 0.025f, w * 0.41f + 0.025f);

            Transform jib = null;
            var mastHolder = new GameObject("Crane").transform;
            mastHolder.SetParent(site, false);
            var mastAt = new Vector3(w * 0.62f, 0f, w * 0.15f);
            mastHolder.localPosition = mastAt;
            float mastHeight = newTop + 0.3f;
            // The LotFx mast is stacked from lattice sections (baked into one mesh); the older Vehicles mast is stretched.
            bool sections = FxParts("CraneSection") != null;
            if (sections)
            {
                var b = new Batcher();
                int n = Mathf.Max(1, Mathf.RoundToInt(mastHeight / 0.05f));
                for (int i = 0; i < n; i++)
                    Fx(b, "CraneSection", Matrix4x4.TRS(Vector3.up * (i * mastHeight / n), Quaternion.identity, new Vector3(1f, mastHeight / n / 0.05f, 1f)));
                Fx(b, "CraneBase", Matrix4x4.identity);
                b.Bake(mastHolder, "Crane Mast", mastHolder.gameObject.AddComponent<OwnedMeshes>().Meshes);
            }
            if (sections || library.Spawn("Vehicles", "CraneMast", mastHolder) != null)
            {
                if (!sections) mastHolder.localScale = new Vector3(1f, mastHeight, 1f);
                var topHolder = new GameObject("Crane Top").transform;
                topHolder.SetParent(site, false);
                topHolder.localPosition = mastAt + Vector3.up * mastHeight;
                topHolder.localRotation = Quaternion.Euler(0f, 180f, 0f);
                jib = topHolder;
                // The LotFx top carries its own trolley, hook and beam load at 0.3 along the jib.
                if (library.Spawn(LotFx, "CraneTop", topHolder) == null)
                {
                    library.Spawn("Vehicles", "CraneTop", topHolder);
                    Box(topHolder, metal, new Vector3(0.3f, -0.15f, 0f), new Vector3(0.003f, 0.3f, 0.003f));
                    Box(topHolder, kit.Lit(new Color(0.85f, 0.55f, 0.15f)), new Vector3(0.3f, -0.31f, 0f), new Vector3(0.06f, 0.012f, 0.016f));
                }
            }
            var mastScale = mastHolder.localScale;

            // How far (degrees) the jib swings off the building between loads; it alternates sides floor by floor.
            const float slewOut = 65f;
            static float Side(int floor) => floor % 2 == 0 ? 1f : -1f;

            // Sets the site: the scaffold's height (0 to 1, may overshoot), how far up its mast the crane has climbed
            // (the jib rides up with it, unfolding) and the jib's swing off the building.
            void Pose(float scaffoldUp, float craneUp, float slew)
            {
                scaffold.localScale = new Vector3(1f, Mathf.Max(0.01f, scaffoldUp), 1f);
                float crewSize = Mathf.Clamp01(scaffoldUp);
                for (int i = 0; i < crew.Length; i++) crew[i].localScale = Vector3.one * Mathf.Max(0.01f, crewSize);
                mastHolder.localScale = new Vector3(mastScale.x, mastScale.y * Mathf.Max(0.01f, craneUp), mastScale.z);
                if (jib == null) return;
                jib.localPosition = mastAt + Vector3.up * (mastHeight * craneUp);
                jib.localScale = Vector3.one * Mathf.Max(0.01f, Ease.OutBack(Mathf.Clamp01(craneUp * 1.25f)));
                jib.localRotation = Quaternion.Euler(0f, 180f + slew, 0f);
            }

            // The builders hammer, and each climbs to the plank just under the growing roof (lower ones a lift lower).
            void Work(float height, float time)
            {
                for (int i = 0; i < crew.Length; i++)
                {
                    float plank = Mathf.Max(0f, (Mathf.Floor((height - 0.05f) / lift) - (i == 1 ? 1 : 0)) * lift);
                    var p = crew[i].localPosition;
                    p.y = Mathf.MoveTowards(p.y, plank, 0.6f * Step);
                    crew[i].localPosition = p;
                    arms[i].localRotation = Quaternion.Euler(-70f + Mathf.Abs(Mathf.Sin(time * 9f + i * 2.1f)) * 80f, 0f, 0f);
                }
            }

            try
            {
                // Scaffolding springs up; the crane climbs a beat behind it, swinging its jib round from the back.
                for (float k = 0f; k < 1f; k += Step / 0.5f)
                {
                    if (site == null) yield break;
                    float crane = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(k * 1.4f - 0.3f));
                    Pose(Ease.OutBack(Mathf.Clamp01(k * 1.4f)), crane, Mathf.Lerp(160f, slewOut * Side(0), crane));
                    yield return null;
                }
                if (site == null) yield break;
                Pose(1f, 1f, slewOut * Side(0));

                int floors = Mathf.Max(2, Mathf.RoundToInt((1f - from) * newTop / 0.11f));
                float duration = hotel ? 2.4f : 1.5f, time = 0f;
                int landed = -1;
                for (float k = 0f; k < 1f; k += Step / duration)
                {
                    if (site == null || building == null) yield break;
                    time += Step;
                    float f = k * floors, q = f - Mathf.Floor(f);
                    int n = Mathf.Min(floors - 1, (int)f);
                    // Each floor: the jib swings the load in (first fifth), the floor goes up (to 0.7), then it settles
                    // while the jib swings out to the other side for the next load.
                    float rise = Mathf.Clamp01((q - 0.2f) / 0.5f);
                    float level = Mathf.Lerp(from, 1f, (n + BackInOut(rise)) / floors);
                    float wobble = q > 0.7f ? Mathf.Sin((q - 0.7f) / 0.3f * Mathf.PI * 2f) * 0.045f * (1f - (q - 0.7f) / 0.3f) : 0f;
                    float thin = Mathf.Sin(rise * Mathf.PI) * 0.05f;
                    building.localScale = new Vector3(1f - thin + wobble, level * (1f - wobble), 1f - thin + wobble);
                    float slew = slewOut * (Side(n) * (1f - Mathf.SmoothStep(0f, 1f, q / 0.2f)) + Side(n + 1) * Mathf.SmoothStep(0f, 1f, (q - 0.75f) / 0.25f));
                    Pose(1f, 1f, slew);
                    Work(newTop * level, time);
                    if (q >= 0.7f && landed < n)
                    {
                        landed = n;
                        Landing(building.position + Vector3.up * (newTop * level), site, w);
                        Dust(lot.Center, w, 3, 0.5f);
                    }
                    yield return null;
                }
                if (site == null || building == null) yield break;

                // Done: one last squash and settle, a pop of confetti off the roof, and the site packs up.
                var roofTop = building.position + Vector3.up * newTop;
                Dust(lot.Center, w, hotel ? 16 : 10, 0.8f);
                Confetti(roofTop + Vector3.up * 0.05f, owner, hotel ? 48 : 22);
                Sparkle(roofTop, hotel ? 20 : 10);
                if (hotel) StartCoroutine(Fireworks(roofTop, owner));
                float park = slewOut * Side(floors);
                for (float k = 0f; k < 1f; k += Step / 0.6f)
                {
                    if (site == null) yield break;
                    if (building != null)
                    {
                        float s = 1f - Mathf.Sin(k * Mathf.PI * 2f) * 0.08f * (1f - k);
                        building.localScale = new Vector3(1f / Mathf.Sqrt(s), s, 1f / Mathf.Sqrt(s));
                    }
                    float crane = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(k * 1.4f - 0.3f));
                    Pose(1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(k * 1.3f)), crane, Mathf.Lerp(park, park * 2.4f, 1f - crane));
                    Work(newTop, time += Step);
                    yield return null;
                }
                if (building != null) building.localScale = Vector3.one;
            }
            finally
            {
                // However it ends (finished, superseded, or its building replaced), nothing of the site is left.
                if (site != null) Destroy(site.gameObject);
                if (sites.TryGetValue(lot, out var current) && ReferenceEquals(current, siteObject)) sites.Remove(lot);
            }
        }

        /// <summary>Ease in and out that pulls back a little before it starts and overshoots a little before it settles.</summary>
        static float BackInOut(float t)
        {
            const float c = 1.70158f * 1.525f;
            if (t < 0.5f) return 2f * t * t * ((c + 1f) * 2f * t - c);
            float u = 2f * t - 2f;
            return (u * u * ((c + 1f) * u + c) + 2f) / 2f;
        }

        /// <summary>
        /// Three builders in orange vests, jeans and yellow hard hats on the front of the scaffold (a <paramref name="hw"/>
        /// by <paramref name="hd"/> half footprint), facing the wall, each with a hammering arm. Returns them and their arms.
        /// </summary>
        (Transform[] crew, Transform[] arms) Crew(Transform site, float hw, float hd)
        {
            var vest = kit.Lit(new Color(1f, 0.45f, 0.08f), 0f, 0.3f);
            var hat = kit.Lit(new Color(1f, 0.84f, 0.12f), 0f, 0.6f);
            var skin = kit.Lit(new Color(0.84f, 0.63f, 0.48f), 0f, 0.3f);
            var jeans = kit.Lit(new Color(0.2f, 0.27f, 0.45f), 0f, 0.2f);
            var crew = new Transform[3];
            var arms = new Transform[3];
            for (int i = 0; i < crew.Length; i++)
            {
                var man = new GameObject("Builder").transform;
                man.SetParent(site, false);
                man.localPosition = new Vector3((i - 1) * hw * 0.6f, 0f, -hd - 0.012f);
                Box(man, jeans, new Vector3(0f, 0.009f, 0f), new Vector3(0.012f, 0.018f, 0.008f));
                Box(man, vest, new Vector3(0f, 0.026f, 0f), new Vector3(0.016f, 0.017f, 0.01f));
                kit.Ball(man, skin, new Vector3(0f, 0.04f, 0f), Vector3.one * 0.011f);
                kit.Ball(man, hat, new Vector3(0f, 0.045f, 0f), new Vector3(0.014f, 0.007f, 0.014f));
                var arm = new GameObject("Arm").transform;
                arm.SetParent(man, false);
                arm.localPosition = new Vector3(0.0105f, 0.032f, 0f);
                Box(arm, vest, new Vector3(0f, -0.007f, 0f), new Vector3(0.005f, 0.015f, 0.005f));
                foreach (var r in man.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                crew[i] = man;
                arms[i] = arm;
            }
            return (crew, arms);
        }

        /// <summary>A floor lands at <paramref name="roof"/>: dust puffs out over the edges and welding sparks spray.</summary>
        void Landing(Vector3 roof, Transform site, float w)
        {
            var dust = kit.Lit(new Color(0.72f, 0.68f, 0.62f), 0f, 0f);
            var spark = kit.Lit(new Color(1f, 0.72f, 0.25f), 0.6f, 0.9f);
            for (int i = 0; i < 8; i++)
            {
                var out_ = site.rotation * (Quaternion.Euler(0f, i * 45f + Random.Range(-15f, 15f), 0f) * Vector3.forward);
                AddBit(dust, roof + out_ * w * 0.4f, Vector3.one * Random.Range(0.03f, 0.05f), out_ * Random.Range(0.12f, 0.25f) + Vector3.up * 0.05f, Random.Range(0.4f, 0.6f), -0.05f, true, 1.3f);
            }
            for (int i = 0; i < 10; i++)
            {
                var at = roof + site.rotation * new Vector3(Random.Range(-0.4f, 0.4f) * w, 0f, -0.4f * w);
                AddBit(spark, at, Vector3.one * 0.008f, Random.onUnitSphere * Random.Range(0.2f, 0.45f) + Vector3.up * 0.35f, Random.Range(0.3f, 0.5f), 2.2f, false);
            }
        }

        /// <summary>Scaffolding around a w x d footprint: poles at the corners and along the faces, planks every floor.</summary>
        GameObject Scaffold(Transform site, float w, float d, float height)
        {
            var g = new GameObject("Scaffold");
            g.transform.SetParent(site, false);
            var pole = kit.Lit(new Color(0.72f, 0.74f, 0.76f), 0.6f, 0.5f);
            var plank = kit.Lit(new Color(0.62f, 0.46f, 0.28f), 0f, 0.2f);
            var net = kit.Lit(new Color(0.15f, 0.45f, 0.75f), 0f, 0.2f);
            float hw = w / 2f + 0.025f, hd = d / 2f + 0.025f;
            if (!ScaffoldModules(g.transform, hw, hd, height))
            {
                foreach (var (x, z) in new[] { (-hw, -hd), (0f, -hd), (hw, -hd), (-hw, hd), (hw, hd), (-hw, 0f), (hw, 0f) })
                    Box(g.transform, pole, new Vector3(x, height / 2f, z), new Vector3(0.006f, height, 0.006f));
                for (float y = 0.11f; y < height; y += 0.11f)
                {
                    Box(g.transform, plank, new Vector3(0f, y, -hd), new Vector3(w + 0.05f, 0.004f, 0.03f));
                    Box(g.transform, plank, new Vector3(-hw, y, 0f), new Vector3(0.03f, 0.004f, d + 0.05f));
                    Box(g.transform, plank, new Vector3(hw, y, 0f), new Vector3(0.03f, 0.004f, d + 0.05f));
                    Box(g.transform, pole, new Vector3(0f, y + 0.04f, -hd - 0.012f), new Vector3(w + 0.05f, 0.003f, 0.003f));
                }
            }
            // A safety net over the back half of the front.
            Box(g.transform, net, new Vector3(hw * 0.5f, height * 0.6f, -hd - 0.004f), new Vector3(hw, height * 0.5f, 0.002f));
            return g;
        }

        /// <summary>
        /// Tiles the LotFx scaffold modules (0.1 wide bays, 0.11 lifts, stretched a little to fit) up the front and both
        /// sides, with base plates, a ladder per lift and guard rails on top, baked into one mesh per material.
        /// False when the models are missing.
        /// </summary>
        bool ScaffoldModules(Transform g, float hw, float hd, float height)
        {
            if (FxParts("ScaffoldBay") == null) return false;
            const float bay = 0.1f, lift = 0.11f;
            int lifts = Mathf.Max(1, Mathf.RoundToInt(height / lift));
            float sy = height / (lifts * lift);
            var b = new Batcher();
            // Each face: its start corner, its run, and the turn that puts the module's +X along it and -Z outward.
            var faces = new[]
            {
                (new Vector3(-hw, 0f, -hd), new Vector3(2f * hw, 0f, 0f), 0f),
                (new Vector3(-hw, 0f, hd), new Vector3(0f, 0f, -2f * hd), 90f),
                (new Vector3(hw, 0f, -hd), new Vector3(0f, 0f, 2f * hd), -90f),
            };
            for (int f = 0; f < faces.Length; f++)
            {
                var (start, run, yaw) = faces[f];
                int n = Mathf.Max(1, Mathf.RoundToInt(run.magnitude / bay));
                var turn = Quaternion.Euler(0f, yaw, 0f);
                var stretch = new Vector3(run.magnitude / n / bay, sy, 1f);
                for (int i = 0; i <= n; i++)
                {
                    var at = start + run * ((float)i / n);
                    Fx(b, "ScaffoldFoot", Matrix4x4.TRS(at, turn, Vector3.one));
                    for (int k = 0; k < lifts; k++)
                    {
                        var p = at + Vector3.up * (k * lift * sy);
                        if (i == n)
                        {
                            Fx(b, "ScaffoldEnd", Matrix4x4.TRS(p, turn, new Vector3(1f, sy, 1f)));
                            continue;
                        }
                        Fx(b, (i + k) % 3 == 0 ? "ScaffoldBayBrace" : "ScaffoldBay", Matrix4x4.TRS(p, turn, stretch));
                        // A ladder up each lift of the front, alternating ends.
                        if (f == 0 && i == (k % 2 == 0 ? 0 : n - 1)) Fx(b, "ScaffoldLadder", Matrix4x4.TRS(p, turn, stretch));
                    }
                    var top = at + Vector3.up * height;
                    if (i < n) Fx(b, "ScaffoldTop", Matrix4x4.TRS(top, turn, new Vector3(stretch.x, 1f, 1f)));
                    else Fx(b, "ScaffoldEnd", Matrix4x4.TRS(top, turn, new Vector3(1f, 0.06f / lift, 1f)));
                }
            }
            b.Bake(g, "Scaffold", g.gameObject.AddComponent<OwnedMeshes>().Meshes);
            return true;
        }

        /// <summary>The building lowers from its old height to its new one in a cloud of dust, shaking a little.</summary>
        IEnumerator Lower(Lot lot, Transform building, float oldTop, float newTop)
        {
            float from = Mathf.Max(1f, oldTop / Mathf.Max(0.01f, newTop));
            var rest = building.localPosition;
            Dust(lot.Center, lot.Width, 14, 1f);
            for (float k = 0f; k < 1f; k += Step / 0.7f)
            {
                if (building == null) yield break;
                building.localScale = new Vector3(1f, Mathf.Lerp(from, 1f, Mathf.SmoothStep(0f, 1f, k)), 1f);
                building.localPosition = rest + new Vector3(Mathf.Sin(k * 90f) * 0.006f * (1f - k), 0f, 0f);
                yield return null;
            }
            if (building == null) yield break;
            building.localScale = Vector3.one;
            building.localPosition = rest;
        }

        /// <summary>A quick squash and stretch.</summary>
        IEnumerator Bounce(Transform building)
        {
            for (float k = 0f; k < 1f; k += Step / 0.45f)
            {
                if (building == null) yield break;
                float s = 1f + Mathf.Sin(k * Mathf.PI * 2f) * 0.08f * (1f - k);
                building.localScale = new Vector3(1f / Mathf.Sqrt(s), s, 1f / Mathf.Sqrt(s));
                yield return null;
            }
            if (building != null) building.localScale = Vector3.one;
        }

        // ---- effects ----

        Bit AddBit(Material m, Vector3 position, Vector3 size, Vector3 velocity, float life, float gravity, bool ball, float grow = 0f)
        {
            var g = ball ? kit.Ball(root, m, Vector3.zero, size) : kit.Box(root, m, Vector3.zero, size);
            g.transform.position = position;
            g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var bit = new Bit { T = g.transform, Velocity = velocity, Spin = UnityEngine.Random.onUnitSphere * UnityEngine.Random.Range(200f, 720f) * (ball ? 0f : 1f), Scale = size, Life = life, Gravity = gravity, Grow = grow };
            bits.Add(bit);
            return bit;
        }

        /// <summary>
        /// A wooden shipping crate banded in the owner's color, stamped with a gold $, falls onto the lot, lands with
        /// a squash and a puff of dust, then bursts: its planks fly off and the new building rises out of it.
        /// </summary>
        IEnumerator CrateDrop(Lot lot, Color owner)
        {
            float size = lot.Width * 0.85f;
            var crate = new GameObject("Crate").transform;
            crate.SetParent(root, false);
            crate.rotation = Quaternion.LookRotation(lot.Inward, Vector3.up);
            var plank = kit.Lit(new Color(0.66f, 0.47f, 0.28f), 0f, 0.2f);
            var frame = kit.Lit(new Color(0.45f, 0.30f, 0.17f), 0f, 0.2f);
            // The LotFx crate is modeled 0.5 on a side with its strap in "paint", scaled to the lot.
            var model = library.Spawn(LotFx, "Crate", crate, accent: owner);
            if (model != null) model.transform.localScale = Vector3.one * (size / 0.5f);
            else CrateBoxes(crate, size, plank, frame, kit.Lit(owner, 0.1f, 0.5f));

            var ground = lot.Center + Vector3.up * LotTop;
            // The drop: falling from high above, a little spin as it comes.
            for (float k = 0f; k < 1f; k += Step / 0.45f)
            {
                crate.position = ground + Vector3.up * (1.6f * (1f - k * k));
                crate.rotation = Quaternion.LookRotation(lot.Inward, Vector3.up) * Quaternion.Euler(0f, (1f - k) * 25f, 0f);
                yield return null;
            }
            crate.position = ground;
            Dust(lot.Center, lot.Width, 10, 0.7f);
            for (float k = 0f; k < 1f; k += Step / 0.22f)
            {
                float squash = Mathf.Sin(k * Mathf.PI) * 0.2f;
                crate.localScale = new Vector3(1f + squash, 1f - squash, 1f + squash);
                yield return null;
            }
            crate.localScale = Vector3.one;
            for (float k = 0f; k < 1f; k += Step / 0.3f) yield return null;

            // Burst: planks fly out in every direction and the crate is gone.
            var center = ground + Vector3.up * size / 2f;
            for (int i = 0; i < 10; i++)
            {
                var outward = Quaternion.Euler(0f, i * 36f, 0f) * Vector3.forward;
                var at = center + outward * size * 0.4f;
                var velocity = outward * UnityEngine.Random.Range(0.6f, 1.1f) + Vector3.up * UnityEngine.Random.Range(0.6f, 1.1f);
                // The LotFx board is 0.4 long (0.8 of the 0.5 crate), so it scales with the crate.
                var board = library.Spawn(LotFx, "CratePlank", root);
                if (board == null)
                {
                    AddBit(i % 3 == 0 ? frame : plank, at, new Vector3(size * 0.8f, size * 0.1f, 0.02f), velocity, 1.1f, 3f, false);
                    continue;
                }
                board.transform.SetPositionAndRotation(at, Quaternion.LookRotation(outward, Vector3.up));
                foreach (var r in board.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                bits.Add(new Bit { T = board.transform, Velocity = velocity, Spin = UnityEngine.Random.onUnitSphere * UnityEngine.Random.Range(200f, 720f), Scale = Vector3.one * (size / 0.5f), Life = 1.1f, Gravity = 3f });
            }
            Dust(lot.Center, lot.Width, 14, 0.9f);
            Destroy(crate.gameObject);
        }

        /// <summary>The primitive crate, used when LotFx.fbx has no Crate.</summary>
        void CrateBoxes(Transform crate, float size, Material plank, Material frame, Material band)
        {
            var gold = kit.Lit(new Color(1f, 0.82f, 0.25f), 0.7f, 0.7f);
            kit.Box(crate, plank, new Vector3(0f, size / 2f, 0f), Vector3.one * size);
            // Frame battens on every edge, a band in the owner's color round the middle, and a $ on the front.
            for (int e = 0; e < 4; e++)
            {
                float x = (e % 2 == 0 ? -0.5f : 0.5f) * size, z = (e / 2 == 0 ? -0.5f : 0.5f) * size;
                kit.Box(crate, frame, new Vector3(x, size / 2f, z), new Vector3(0.025f, size + 0.01f, 0.025f));
            }
            foreach (float y in new[] { 0.01f, size - 0.01f })
            {
                kit.Box(crate, frame, new Vector3(0f, y, -size / 2f), new Vector3(size, 0.025f, 0.025f));
                kit.Box(crate, frame, new Vector3(0f, y, size / 2f), new Vector3(size, 0.025f, 0.025f));
                kit.Box(crate, frame, new Vector3(-size / 2f, y, 0f), new Vector3(0.025f, 0.025f, size));
                kit.Box(crate, frame, new Vector3(size / 2f, y, 0f), new Vector3(0.025f, 0.025f, size));
            }
            kit.Box(crate, band, new Vector3(0f, size / 2f, 0f), new Vector3(size + 0.012f, size * 0.16f, size + 0.012f));
            kit.Box(crate, gold, new Vector3(0f, size * 0.5f, -size / 2f - 0.008f), new Vector3(size * 0.1f, size * 0.42f, 0.006f));
            foreach (float y in new[] { 0.36f, 0.5f, 0.64f })
                kit.Box(crate, gold, new Vector3((y - 0.5f) * size * -0.5f, size * y, -size / 2f - 0.009f), new Vector3(size * 0.26f, size * 0.07f, 0.006f));
        }

        static Vector3 Spread(float up, float out_) => new Vector3(UnityEngine.Random.Range(-out_, out_), up, UnityEngine.Random.Range(-out_, out_));

        void Confetti(Vector3 at, Color color, int count)
        {
            var colors = new[] { kit.Lit(color, 0f, 0.5f), kit.Lit(new Color(0.98f, 0.82f, 0.25f), 0.6f, 0.6f), white };
            for (int i = 0; i < count; i++)
                AddBit(colors[i % 3], at, new Vector3(0.014f, 0.002f, 0.009f), Spread(UnityEngine.Random.Range(0.7f, 1.3f), 0.45f), UnityEngine.Random.Range(1.2f, 1.8f), 1.5f, false);
        }

        void Dust(Vector3 center, float w, int count, float life)
        {
            var dust = kit.Lit(new Color(0.72f, 0.68f, 0.62f), 0f, 0f);
            for (int i = 0; i < count; i++)
            {
                var p = center + new Vector3(UnityEngine.Random.Range(-0.5f, 0.5f) * w, Base + 0.03f, UnityEngine.Random.Range(-0.5f, 0.5f) * w);
                float s = UnityEngine.Random.Range(0.04f, 0.08f);
                AddBit(dust, p, Vector3.one * s, Spread(UnityEngine.Random.Range(0.05f, 0.18f), 0.12f), life * UnityEngine.Random.Range(0.7f, 1.2f), -0.05f, true, 1.4f);
            }
        }

        void Sparkle(Vector3 at, int count)
        {
            var gold = kit.Lit(new Color(1f, 0.85f, 0.3f), 0.8f, 0.9f);
            for (int i = 0; i < count; i++)
                AddBit(gold, at, Vector3.one * 0.018f, UnityEngine.Random.onUnitSphere * UnityEngine.Random.Range(0.3f, 0.7f) + Vector3.up * 0.3f, 0.9f, 0.6f, true);
        }

        /// <summary>Firework star colors besides the owner's: red, sky blue, gold, green, magenta, silver.</summary>
        static readonly Color[] FireworkColors =
        {
            new Color(1f, 0.25f, 0.22f), new Color(0.3f, 0.7f, 1f), new Color(1f, 0.82f, 0.3f),
            new Color(0.4f, 1f, 0.45f), new Color(1f, 0.4f, 0.95f), new Color(0.92f, 0.94f, 1f),
        };

        /// <summary>
        /// A hotel's grand finale over its roof <paramref name="top"/>: seven shells climb on sparkling trails and burst
        /// high over the city in turn (peony, ring, gold willow with falling glitter, crackle), the first and last in
        /// the owner's color, each flashing light over the rooftops; then a ragged volley of five and one big shell in
        /// the owner's color. About 6 seconds. Past a few shows at once (every lot dressed as a hotel at a key press),
        /// later ones fire a single shell, so the frame rate holds.
        /// </summary>
        IEnumerator Fireworks(Vector3 top, Color owner)
        {
            if (fireworkShows >= 8) yield break;
            bool small = fireworkShows >= 3;
            fireworkShows++;
            try
            {
                // Small shows (many hotels finishing together) launch at scattered moments rather than in one frame.
                if (small) for (float d = 0f, wait = Random.Range(0f, 1.2f); d < wait; d += Step) yield return null;
                int shells = small ? 1 : 7;
                for (int i = 0; i < shells; i++)
                {
                    var color = i == 0 || i == shells - 1 ? owner : FireworkColors[Random.Range(0, FireworkColors.Length)];
                    StartCoroutine(Shell(top, color, small ? Burst.Peony : (Burst)(i % 4), !small, small ? 0.75f : 1f));
                    for (float d = 0f, gap = Random.Range(0.35f, 0.55f); d < gap; d += Step) yield return null;
                }
                if (small) yield break;
                for (float d = 0f; d < 0.5f; d += Step) yield return null;
                for (int i = 0; i < 5; i++)
                {
                    StartCoroutine(Shell(top, FireworkColors[(i * 2 + 1) % FireworkColors.Length], (Burst)Random.Range(0, 4), i % 2 == 0, 0.9f));
                    for (float d = 0f, gap = Random.Range(0.08f, 0.16f); d < gap; d += Step) yield return null;
                }
                for (float d = 0f; d < 0.45f; d += Step) yield return null;
                StartCoroutine(Shell(top, owner, Burst.Peony, true, 1.4f));
            }
            finally { fireworkShows--; }
        }

        /// <summary>
        /// One shell: it whistles up from the roof on a trail of sparks, wobbling a little and slowing at the top, and
        /// bursts as <paramref name="kind"/> with a white pop and (if <paramref name="flash"/>) a flash of light.
        /// <paramref name="size"/> scales its height and spread; everything scales with the board.
        /// </summary>
        IEnumerator Shell(Vector3 top, Color color, Burst kind, bool flash, float size)
        {
            float u = BoardLayout.Scale * size;
            var launch = top + new Vector3(Random.Range(-0.12f, 0.12f), 0.02f, Random.Range(-0.12f, 0.12f));
            var burst = top + new Vector3(Random.Range(-0.6f, 0.6f) * BoardLayout.Scale, Random.Range(1.0f, 1.5f) * u, Random.Range(-0.6f, 0.6f) * BoardLayout.Scale);
            // Over-bright base colors so the stars read as glowing against the sunlit city.
            var star = kit.Lit(color * 1.5f, 0f, 0.9f);
            var hot = kit.Lit(Color.Lerp(color, Color.white, 0.6f) * 1.5f, 0f, 0.9f);
            var gold = kit.Lit(new Color(1.5f, 1.15f, 0.5f), 0.3f, 0.9f);
            var pop = kit.Lit(new Color(1.6f, 1.6f, 1.6f), 0f, 0.9f);

            var head = kit.Ball(root, hot, Vector3.zero, Vector3.one * 0.03f * u).transform;
            head.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            float climb = Random.Range(0.55f, 0.7f), phase = Random.Range(0f, 6f), trail = 0f;
            for (float k = 0f; k < 1f; k += Step / climb)
            {
                if (head == null) yield break;
                float e = 1f - (1f - k) * (1f - k);
                head.position = Vector3.Lerp(launch, burst, e) + new Vector3(Mathf.Sin(k * 20f + phase), 0f, Mathf.Cos(k * 17f + phase)) * (0.02f * u * (1f - k));
                // The trail: a spark left behind about 50 times a second (whatever the frame rate), drifting down and dying fast.
                if ((trail -= Step) <= 0f)
                {
                    trail = 0.02f;
                    AddBit(gold, head.position, Vector3.one * 0.012f * u, Spread(-0.1f * u, 0.05f * u), Random.Range(0.25f, 0.45f), 0.6f * u, false);
                }
                yield return null;
            }
            if (head == null) yield break;
            Destroy(head.gameObject);

            AddBit(pop, burst, Vector3.one * 0.14f * u, Vector3.zero, 0.16f, 0f, true, 1.8f);
            if (flash) StartCoroutine(Flash(burst, Color.Lerp(color, Color.white, 0.35f), 5f * u));
            float speed = 0.7f * u, g = 0.3f * u, starSize = 0.04f * u;
            // Star counts grow with the shell's size squared: small shells are sparse, the big closing one is dense.
            float many = size * size;
            switch (kind)
            {
                case Burst.Peony:
                    // A sphere of stars with a hot white core.
                    for (int i = 0, n = Mathf.RoundToInt(56 * many); i < n; i++)
                        AddBit(star, burst, Vector3.one * starSize, Random.onUnitSphere * speed * Random.Range(0.92f, 1.05f), Random.Range(1.2f, 1.6f), g, true);
                    for (int i = 0; i < 14; i++)
                        AddBit(hot, burst, Vector3.one * starSize * 0.7f, Random.onUnitSphere * speed * 0.45f, 0.9f, g, true);
                    break;
                case Burst.Ring:
                {
                    // A ring on a tilted plane, with a few stars in the middle.
                    var axis = Quaternion.Euler(Random.Range(-55f, 55f), Random.Range(0f, 360f), 0f) * Vector3.up;
                    var spoke = Vector3.Cross(axis, Vector3.right).normalized;
                    int ring = Mathf.RoundToInt(40 * many);
                    for (int i = 0; i < ring; i++)
                        AddBit(star, burst, Vector3.one * starSize, Quaternion.AngleAxis(i * 360f / ring, axis) * spoke * speed, Random.Range(1.3f, 1.5f), g * 0.6f, true);
                    for (int i = 0; i < 10; i++)
                        AddBit(pop, burst, Vector3.one * starSize * 0.6f, Random.onUnitSphere * speed * 0.3f, 0.8f, g, true);
                    break;
                }
                case Burst.Willow:
                {
                    // Slow gold stars that droop and leave falling glitter behind them like willow branches.
                    var stars = new Bit[Mathf.RoundToInt(36 * many)];
                    for (int i = 0; i < stars.Length; i++)
                        stars[i] = AddBit(gold, burst, Vector3.one * starSize * 0.8f, Random.onUnitSphere * speed * 0.6f + Vector3.up * 0.15f * u, Random.Range(2f, 2.4f), g * 1.3f, true);
                    for (int i = 0; i < 10; i++)
                        AddBit(star, burst, Vector3.one * starSize, Random.onUnitSphere * speed * 0.5f, 1.2f, g, true);
                    for (float d = 0f, next = 0f; d < 1.8f; d += Step)
                    {
                        if ((next -= Step) <= 0f)
                        {
                            next = 0.06f;
                            for (int n = 0; n < 8; n++)
                            {
                                var s = stars[Random.Range(0, stars.Length)];
                                if (s.T != null && s.Age < s.Life * 0.9f)
                                    AddBit(gold, s.T.position, Vector3.one * 0.01f * u, Vector3.down * 0.05f * u, Random.Range(0.5f, 0.8f), 0.15f * u, false);
                            }
                        }
                        yield return null;
                    }
                    break;
                }
                case Burst.Crackle:
                    // A quick burst, then the air around it crackles with white and gold pops in waves.
                    for (int i = 0, n = Mathf.RoundToInt(32 * many); i < n; i++)
                        AddBit(star, burst, Vector3.one * starSize, Random.onUnitSphere * speed * Random.Range(0.8f, 1f), Random.Range(0.6f, 0.8f), g, true);
                    for (float d = 0f; d < 0.55f; d += Step) yield return null;
                    for (int wave = 0; wave < 4; wave++)
                    {
                        var center = burst + Vector3.down * (0.12f * u * wave);
                        for (int i = 0; i < 14; i++)
                            AddBit(i % 3 == 0 ? gold : pop, center + Random.insideUnitSphere * 0.55f * u, Vector3.one * 0.022f * u, Random.onUnitSphere * 0.15f * u, Random.Range(0.18f, 0.3f), 0f, false);
                        for (float d = 0f; d < 0.1f; d += Step) yield return null;
                    }
                    break;
            }
        }

        /// <summary>A point light at a burst that lights the rooftops below and fades fast (at most four at once).</summary>
        IEnumerator Flash(Vector3 at, Color color, float range)
        {
            if (flashes >= 4) yield break;
            flashes++;
            var light = new GameObject("Firework Flash").AddComponent<Light>();
            light.transform.SetParent(root, false);
            light.transform.position = at;
            light.type = LightType.Point;
            light.shadows = LightShadows.None;
            light.color = color;
            light.range = range;
            try
            {
                for (float k = 0f; k < 1f; k += Step / 0.45f)
                {
                    if (light == null) yield break;
                    light.intensity = 8f * (1f - k) * (1f - k);
                    yield return null;
                }
            }
            finally
            {
                flashes--;
                if (light != null) Destroy(light.gameObject);
            }
        }

        /// <summary>Droplets arcing from the fountain's top bowl out into the basin, and a little central jet.</summary>
        void Spray(Transform fountain, float top)
        {
            for (int i = 0; i < 16; i++)
            {
                var drop = kit.Ball(fountain, water, Vector3.zero, Vector3.one * 0.014f).transform;
                drop.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                drops.Add((drop, fountain, top, i / 16f, i * 137.5f * Mathf.Deg2Rad));
            }
        }

        /// <summary>Moves everything above every frame: sways, bits, fountain droplets.</summary>
        void AnimateEffects()
        {
            float time = Time.time;
            for (int i = dangling.Count - 1; i >= 0; i--)
            {
                var (pivot, axis, amplitude, speed, phase) = dangling[i];
                if (pivot == null)
                {
                    dangling.RemoveAt(i);
                    continue;
                }
                // A breeze: a slow sway with an occasional stronger gust.
                float gust = 0.6f + 0.4f * Mathf.Sin(time * 0.37f + phase * 3f);
                pivot.localRotation = Quaternion.AngleAxis(Mathf.Sin(time * speed + phase) * amplitude * gust, axis);
            }

            float step = Step;
            for (int i = bits.Count - 1; i >= 0; i--)
            {
                var b = bits[i];
                b.Age += step;
                if (b.T == null || b.Age >= b.Life)
                {
                    if (b.T != null) Destroy(b.T.gameObject);
                    bits.RemoveAt(i);
                    continue;
                }
                b.Velocity += Vector3.down * b.Gravity * step;
                b.Velocity *= 1f - 0.6f * step;
                b.T.position += b.Velocity * step;
                if (b.Spin != Vector3.zero) b.T.Rotate(b.Spin * step, Space.World);
                float k = b.Age / b.Life;
                float fade = k > 0.7f ? 1f - (k - 0.7f) / 0.3f : 1f;
                b.T.localScale = b.Scale * (1f + b.Grow * k) * fade;
            }

            for (int i = drops.Count - 1; i >= 0; i--)
            {
                var (drop, fountain, top, phase, heading) = drops[i];
                if (drop == null || fountain == null)
                {
                    drops.RemoveAt(i);
                    continue;
                }
                float t = Mathf.Repeat(time * 0.85f + phase, 1f);
                float reach = 0.15f + 0.02f * Mathf.Sin(heading * 3f);
                float y = top + 0.22f * t - (0.22f + top - 0.045f) * t * t;
                drop.localPosition = new Vector3(Mathf.Cos(heading) * reach * t, y, Mathf.Sin(heading) * reach * t);
            }
        }
    }
}
