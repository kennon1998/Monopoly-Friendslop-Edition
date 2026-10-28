using System.Collections.Generic;
using UnityEngine;

namespace Monopoly.Game
{
    /// <summary>
    /// Air traffic: one airliner on a long loop around the board above the skyline, and a helicopter hopping
    /// between the rooftop helipads inside the city, on a route of its own well clear of the airliner's.
    /// </summary>
    public sealed partial class CityView
    {
        // ---- the airliner ----

        Transform airliner;
        Renderer[] navLights, strobes, planeBeacons;
        float flightT, bank;

        /// <summary>Tops of the towers and the landmark as (center, half width, top height), so the helicopter flies over them.</summary>
        readonly List<(Vector2 center, float half, float top)> skyline = new List<(Vector2, float, float)>();

        void BuildAirliner()
        {
            airliner = new GameObject("Airliner").transform;
            airliner.SetParent(root, false);
            var model = library.Spawn("Vehicles", "Airliner", airliner);
            if (model == null)
            {
                Destroy(airliner.gameObject);
                airliner = null;
                return;
            }
            airliner.localScale = Vector3.one * 1.15f;
            navLights = Parts(model, "_LightL", "_LightR");
            strobes = Parts(model, "_Strobe");
            planeBeacons = Parts(model, "_Beacon");
            // Thin contrails from the engines that taper away behind.
            var trail = kit.Lit(new Color(1f, 1f, 1f), 0f, 0f);
            foreach (float x in new[] { -0.1f, 0.1f })
            {
                var t = new GameObject("Contrail").AddComponent<TrailRenderer>();
                t.transform.SetParent(airliner, false);
                t.transform.localPosition = new Vector3(x, -0.035f, -0.03f);
                t.sharedMaterial = trail;
                t.time = 2.2f;
                t.minVertexDistance = 0.05f;
                t.widthCurve = new AnimationCurve(new Keyframe(0f, 0.012f), new Keyframe(0.15f, 0.02f), new Keyframe(1f, 0f));
                t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                t.receiveShadows = false;
            }
        }

        static Renderer[] Parts(GameObject model, params string[] suffixes)
        {
            var found = new List<Renderer>();
            foreach (var r in model.GetComponentsInChildren<Renderer>())
                foreach (var s in suffixes)
                    if (r.name.EndsWith(s)) found.Add(r);
            return found.ToArray();
        }

        /// <summary>The airliner's loop: a wide ellipse around the board whose radius and height breathe slowly.</summary>
        static Vector3 FlightPath(float t) => new Vector3(
            Mathf.Cos(t) * (6.6f + 0.6f * Mathf.Sin(2f * t)),
            5.7f + 0.4f * Mathf.Sin(1.5f * t),
            Mathf.Sin(t) * (5.9f + 0.5f * Mathf.Sin(2f * t + 1f)));

        void FlyAirliner()
        {
            if (airliner == null) return;
            flightT += Time.deltaTime * 0.065f;
            var p = FlightPath(flightT);
            var a = FlightPath(flightT + 0.01f);
            var b = FlightPath(flightT + 0.02f);
            // Bank into the turn by how sharply the path bends (left turns roll the left wing down).
            float turn = -Vector3.Cross(new Vector3(a.x - p.x, 0f, a.z - p.z).normalized, new Vector3(b.x - a.x, 0f, b.z - a.z).normalized).y;
            bank = Mathf.Lerp(bank, Mathf.Clamp(turn * 1400f, -35f, 35f), Time.deltaTime * 1.5f);
            airliner.SetPositionAndRotation(p, Quaternion.LookRotation(a - p) * Quaternion.Euler(0f, 0f, bank));

            float t = Time.time;
            foreach (var r in navLights) r.enabled = true;
            // Double white strobe flash and a slow red beacon.
            float s = Mathf.Repeat(t, 1.3f);
            foreach (var r in strobes) r.enabled = s < 0.05f || (s > 0.14f && s < 0.19f);
            foreach (var r in planeBeacons) r.enabled = Mathf.Repeat(t + 0.4f, 1f) < 0.12f;
        }

        // ---- the helicopter ----

        enum HeliState { Parked, SpinUp, Lift, Turn, Cruise, Descend, SpinDown }

        Transform heli, heliRotor, heliTail;
        Renderer[] heliLights;
        List<Vector3> pads;
        HeliState heliState;
        int heliPad;
        float heliT, heliWait, rotorSpeed, cruiseY, heliYaw, yawFrom, yawTo;
        Vector3 heliFrom, heliTo;
        bool landing;

        void BuildHelicopter()
        {
            pads = CityModels.Helipads(root);
            if (pads.Count == 0) return;
            heli = new GameObject("Helicopter").transform;
            heli.SetParent(root, false);
            var model = library.Spawn("Vehicles", "Helicopter", heli);
            if (model == null)
            {
                Destroy(heli.gameObject);
                heli = null;
                return;
            }
            heli.localScale = Vector3.one * 1.2f;
            heliLights = Parts(model, "_Lights");
            heliRotor = new GameObject("Rotor").transform;
            heliRotor.SetParent(heli, false);
            heliRotor.localPosition = new Vector3(0f, 0.105f, 0.005f);
            library.Spawn("Vehicles", "HeliRotor", heliRotor);
            heliTail = new GameObject("Tail Rotor").transform;
            heliTail.SetParent(heli, false);
            heliTail.localPosition = new Vector3(0.012f, 0.075f, -0.205f);
            library.Spawn("Vehicles", "HeliTail", heliTail);

            heliPad = 0;
            heliYaw = 35f;
            heli.SetPositionAndRotation(pads[0], Quaternion.Euler(0f, heliYaw, 0f));
            heliState = HeliState.Parked;
            heliWait = 3f;
        }

        /// <summary>
        /// Picks the next stop: another helipad, or with only one pad a hover beside the landmark and back.
        /// Cruises high enough to clear every tower near the straight line between the two.
        /// </summary>
        void PlanHeliLeg()
        {
            heliFrom = heli.position;
            if (pads.Count > 1)
            {
                int next = (heliPad + 1 + Random.Range(0, pads.Count - 1)) % pads.Count;
                heliPad = next;
                heliTo = pads[next];
                landing = true;
            }
            else
            {
                landing = !landing;
                float a = Random.Range(0f, Mathf.PI * 2f);
                heliTo = landing ? pads[0] : new Vector3(Mathf.Cos(a) * 2.2f, 0f, Mathf.Sin(a) * 2.2f);
            }
            float clear = Mathf.Max(heliFrom.y, heliTo.y);
            for (int i = 0; i <= 24; i++)
            {
                var p = Vector3.Lerp(heliFrom, heliTo, i / 24f);
                foreach (var (center, half, top) in skyline)
                    if (Mathf.Abs(p.x - center.x) < half + 0.3f && Mathf.Abs(p.z - center.y) < half + 0.3f) clear = Mathf.Max(clear, top);
            }
            cruiseY = clear + 0.4f;
            if (!landing) heliTo.y = cruiseY;
        }

        void FlyHelicopter()
        {
            if (heli == null) return;
            float dt = Time.deltaTime;
            heliT += dt;
            var pos = heli.position;
            float pitch = 0f;
            switch (heliState)
            {
                case HeliState.Parked:
                    rotorSpeed = Mathf.MoveTowards(rotorSpeed, 0f, dt * 0.5f);
                    if (heliT > heliWait) Next(HeliState.SpinUp);
                    break;
                case HeliState.SpinUp:
                    rotorSpeed = Mathf.Clamp01(heliT / 2f);
                    if (heliT > 2f)
                    {
                        PlanHeliLeg();
                        Next(HeliState.Lift);
                    }
                    break;
                case HeliState.Lift:
                {
                    float k = Mathf.Clamp01(heliT / 2.4f);
                    pos.y = Mathf.Lerp(heliFrom.y, cruiseY, Mathf.SmoothStep(0f, 1f, k));
                    if (k >= 1f)
                    {
                        yawFrom = heliYaw;
                        var d = heliTo - pos;
                        yawTo = yawFrom + Mathf.DeltaAngle(yawFrom, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg);
                        heliFrom = pos;
                        Next(HeliState.Turn);
                    }
                    break;
                }
                case HeliState.Turn:
                {
                    float k = Mathf.Clamp01(heliT / 1.2f);
                    heliYaw = Mathf.Lerp(yawFrom, yawTo, Mathf.SmoothStep(0f, 1f, k));
                    if (k >= 1f) Next(HeliState.Cruise);
                    break;
                }
                case HeliState.Cruise:
                {
                    var flatTo = new Vector3(heliTo.x, cruiseY, heliTo.z);
                    float duration = Mathf.Max(1.5f, Vector3.Distance(heliFrom, flatTo) / 0.9f);
                    float k = Mathf.Clamp01(heliT / duration);
                    pos = Vector3.Lerp(heliFrom, flatTo, Mathf.SmoothStep(0f, 1f, k));
                    // Nose down to speed up, nose up to slow down.
                    pitch = Mathf.Sin(k * Mathf.PI * 2f) * 12f;
                    if (k >= 1f)
                    {
                        heliFrom = pos;
                        if (landing) Next(HeliState.Descend);
                        else
                        {
                            // A hover beside the landmark, then back to the pad.
                            PlanHeliLeg();
                            yawFrom = heliYaw;
                            var d = heliTo - pos;
                            yawTo = yawFrom + Mathf.DeltaAngle(yawFrom, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg);
                            heliFrom = pos;
                            Next(HeliState.Turn);
                        }
                    }
                    break;
                }
                case HeliState.Descend:
                {
                    float k = Mathf.Clamp01(heliT / 2.6f);
                    pos.y = Mathf.Lerp(heliFrom.y, heliTo.y, Mathf.SmoothStep(0f, 1f, k));
                    if (k >= 1f) Next(HeliState.SpinDown);
                    break;
                }
                case HeliState.SpinDown:
                    rotorSpeed = Mathf.Clamp01(1f - heliT / 2.5f);
                    if (heliT > 2.5f)
                    {
                        heliWait = Random.Range(5f, 9f);
                        Next(HeliState.Parked);
                    }
                    break;
            }
            // A gentle bob while it hangs in the air.
            float hover = heliState == HeliState.Parked || heliState == HeliState.SpinUp || heliState == HeliState.SpinDown ? 0f : Mathf.Sin(Time.time * 2.1f) * 0.008f;
            heli.SetPositionAndRotation(pos + Vector3.up * hover, Quaternion.Euler(pitch, heliYaw, Mathf.Sin(Time.time * 1.3f) * 2f * rotorSpeed));
            heliRotor.Rotate(0f, rotorSpeed * 1500f * dt, 0f, Space.Self);
            heliTail.Rotate(rotorSpeed * 2200f * dt, 0f, 0f, Space.Self);
            bool blink = Mathf.Repeat(Time.time, 1f) < 0.15f;
            foreach (var r in heliLights) r.enabled = blink;
        }

        void Next(HeliState state)
        {
            heliState = state;
            heliT = 0f;
        }
    }
}
