using UnityEngine;

namespace Monopoly.Game
{
    /// <summary>
    /// Ride-along cameras for passing the time between turns (K cycles them in a game): behind the web-swinger as he
    /// swings through downtown, behind the helicopter, chasing a car round the downtown loop, and looking down
    /// from the blimp's gondola.
    /// </summary>
    public sealed partial class CityView
    {
        public static readonly string[] FunCameraNames = { "Web-swinger cam", "Helicopter cam", "Car cam", "Blimp cam" };

        Vector3 spiderDir = Vector3.forward, spiderLast;

        /// <summary>The eye and look-at point for ride-along camera <paramref name="index"/>; false if it has nothing to follow.</summary>
        public bool FunCamera(int index, out Vector3 eye, out Vector3 look)
        {
            eye = look = Vector3.zero;
            switch (index)
            {
                case 0:
                {
                    if (spider == null) return false;
                    // Behind and a little above him, along the way he is travelling (his own facing flips at corners).
                    var p = spider.position;
                    var moved = p - spiderLast;
                    moved.y = 0f;
                    if (moved.sqrMagnitude > 1e-6f) spiderDir = Vector3.Slerp(spiderDir, moved.normalized, 1f - Mathf.Exp(-6f * Time.deltaTime)).normalized;
                    spiderLast = p;
                    eye = p - spiderDir * 0.34f + Vector3.up * 0.12f;
                    look = p + spiderDir * 0.6f + Vector3.up * 0.02f;
                    return true;
                }
                case 1:
                {
                    if (heli == null) return false;
                    var forward = heli.forward;
                    forward.y = 0f;
                    forward = forward.sqrMagnitude > 1e-6f ? forward.normalized : Vector3.forward;
                    // Behind and above it, so it reads parked on a rooftop pad as well as in flight.
                    eye = heli.position - forward * 0.38f + Vector3.up * 0.2f;
                    look = heli.position + forward * 0.9f - Vector3.up * 0.05f;
                    return true;
                }
                case 2:
                {
                    if (cars.Count == 0 || cars[0].Body == null) return false;
                    var body = cars[0].Body;
                    eye = body.position - body.forward * 0.24f + Vector3.up * 0.075f;
                    look = body.position + body.forward * 0.6f + Vector3.up * 0.03f;
                    return true;
                }
                case 3:
                {
                    if (blimp == null) return false;
                    eye = blimp.position + Vector3.down * 0.55f;
                    look = blimp.position + blimp.forward * 3f + Vector3.down * 4.5f;
                    return true;
                }
            }
            return false;
        }
    }
}
