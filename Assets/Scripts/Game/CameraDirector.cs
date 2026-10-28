using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Monopoly.Game
{
    /// <summary>
    /// Monopoly Plus style camera. <see cref="BoardView"/> calls a shot for each moment of a turn (turn intro,
    /// dice throw, chase while walking, landing) and the camera glides between them with critically damped
    /// smoothing. Right drag or scroll takes manual control until the next shot. A <see cref="Cinematic"/> flies a
    /// set path (the city overview at the start of a game). The background goes soft with distance (a Gaussian
    /// depth of field focused on whatever the shot looks at), which gives the board the miniature, tilt-shift look of
    /// Monopoly Plus while the subject stays sharp.
    /// </summary>
    public sealed class CameraDirector : MonoBehaviour
    {
        enum Mode { Shot, Chase, Free, Cinematic, Follow }

        Camera cam;
        Mode mode;

        Func<Vector3> shotEye, shotLook;
        float eyeSmooth = 0.6f, lookSmooth = 0.4f;

        Transform chased;
        Vector3 heading = Vector3.left, headingTarget = Vector3.left;

        Vector3 eye, look, eyeVelocity, lookVelocity;
        float freeYaw, freePitch, freeDistance;

        /// <summary>A ride-along camera (K in a game); board shots asked for meanwhile wait until it ends.</summary>
        public delegate bool FollowTarget(out Vector3 eye, out Vector3 look);
        FollowTarget follow;
        Mode resumeMode = Mode.Shot;

        Vector3[] pathEyes, pathLooks;
        float pathTime, pathDuration;
        Action pathDone;

        Volume volume;
        VolumeProfile profile;
        DepthOfField depth;

        public void Init(Camera camera)
        {
            cam = camera;
            eye = cam.transform.position;
            look = Vector3.zero;
            Overview(0);

            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.hideFlags = HideFlags.DontSave;
            depth = profile.Add<DepthOfField>(true);
            depth.mode.Override(DepthOfFieldMode.Gaussian);
            depth.gaussianMaxRadius.Override(1.1f);
            depth.highQualitySampling.Override(true);
            var go = new GameObject("Depth of Field");
            volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 5f;
            volume.sharedProfile = profile;
        }

        void OnDestroy()
        {
            if (volume != null) Destroy(volume.gameObject);
            if (profile != null) Destroy(profile);
        }

        /// <summary>Turns the background softening on or off (Explore City's free look wants everything sharp).</summary>
        public void SetDepthOfField(bool on)
        {
            if (volume != null) volume.weight = on ? 1f : 0f;
        }

        /// <summary>True while a <see cref="Cinematic"/> is flying.</summary>
        public bool InCinematic => mode == Mode.Cinematic;

        /// <summary>
        /// Flies a smooth path through the given eye and look-at points over <paramref name="duration"/> seconds,
        /// starting from wherever the camera is, then holds the last view and calls <paramref name="done"/>.
        /// </summary>
        public void Cinematic(Vector3[] eyes, Vector3[] looks, float duration, Action done)
        {
            pathEyes = new Vector3[eyes.Length + 1];
            pathLooks = new Vector3[looks.Length + 1];
            pathEyes[0] = eye;
            pathLooks[0] = look;
            Array.Copy(eyes, 0, pathEyes, 1, eyes.Length);
            Array.Copy(looks, 0, pathLooks, 1, looks.Length);
            pathTime = 0f;
            pathDuration = duration;
            pathDone = done;
            follow = null;
            mode = Mode.Cinematic;
        }

        /// <summary>Ends a cinematic early (the player skipped it).</summary>
        public void SkipCinematic()
        {
            if (mode == Mode.Cinematic) pathTime = pathDuration;
        }

        /// <summary>A point on a Catmull-Rom spline through all <paramref name="keys"/>, t from 0 to 1.</summary>
        static Vector3 Spline(Vector3[] keys, float t)
        {
            int segments = keys.Length - 1;
            float f = Mathf.Clamp01(t) * segments;
            int i = Mathf.Min(segments - 1, (int)f);
            float u = f - i;
            var p0 = keys[Mathf.Max(0, i - 1)];
            var p1 = keys[i];
            var p2 = keys[i + 1];
            var p3 = keys[Mathf.Min(keys.Length - 1, i + 2)];
            return 0.5f * (2f * p1 + (p2 - p0) * u + (2f * p0 - 5f * p1 + 4f * p2 - p3) * u * u + (3f * p1 - p0 - 3f * p2 + p3) * u * u * u);
        }

        /// <summary>Direction from a tile toward the board center, given the travel direction along its side.</summary>
        public static Vector3 Inward(Vector3 travel) => Vector3.Cross(Vector3.up, travel);

        /// <summary>A fixed or tracking shot. The functions are read every frame, so they can follow moving things.</summary>
        public void Shot(Func<Vector3> eyeAt, Func<Vector3> lookAt, float eyeTime = 0.6f, float lookTime = 0.4f)
        {
            if (follow != null) resumeMode = Mode.Shot;
            else mode = Mode.Shot;
            shotEye = eyeAt;
            shotLook = lookAt;
            eyeSmooth = eyeTime;
            lookSmooth = lookTime;
        }

        public void Shot(Vector3 eyeAt, Vector3 lookAt, float eyeTime = 0.6f, float lookTime = 0.4f) =>
            Shot(() => eyeAt, () => lookAt, eyeTime, lookTime);

        /// <summary>Cuts straight to a view (no glide), e.g. when the game opens in the colosseum.</summary>
        public void Place(Vector3 eyeAt, Vector3 lookAt)
        {
            eye = eyeAt;
            look = lookAt;
            eyeVelocity = lookVelocity = Vector3.zero;
            Shot(eyeAt, lookAt);
        }

        /// <summary>High view of the whole board, turned so the given side (0 to 3) is nearest the camera.</summary>
        public void Overview(int side)
        {
            var rotation = Quaternion.Euler(55f, side * 90f, 0f);
            Shot(rotation * Vector3.back * (9f * BoardLayout.Scale), Vector3.zero, 0.8f, 0.6f);
        }

        /// <summary>
        /// The default 3/4 overhead view of a tile and the city lot in front of it: about 50 degrees down, swung
        /// 25 degrees off square so it reads as isometric, from the outside of the board.
        /// </summary>
        public void Tile(int index)
        {
            var travel = BoardLayout.TravelDirection(index);
            var inward = Inward(travel);
            var focus = BoardLayout.TileCenter(index) + inward * 0.9f;
            var across = (-inward * Mathf.Cos(25f * Mathf.Deg2Rad) - travel * Mathf.Sin(25f * Mathf.Deg2Rad)).normalized;
            const float distance = 6.5f, pitch = 50f * Mathf.Deg2Rad;
            Shot(focus + across * (distance * Mathf.Cos(pitch)) + Vector3.up * (distance * Mathf.Sin(pitch)), focus, 0.8f, 0.5f);
        }

        /// <summary>Trails behind a walking token, swinging around corners as its heading turns.</summary>
        public void Chase(Transform target, Vector3 initialHeading)
        {
            if (follow != null) resumeMode = Mode.Chase;
            else mode = Mode.Chase;
            chased = target;
            heading = headingTarget = initialHeading.normalized;
        }

        /// <summary>Rides along with something in the city until <see cref="EndFollow"/>; game shots resume after.</summary>
        public void Follow(FollowTarget target)
        {
            if (follow == null) resumeMode = mode == Mode.Chase ? Mode.Chase : Mode.Shot;
            follow = target;
            mode = Mode.Follow;
        }

        public void EndFollow()
        {
            if (follow == null) return;
            follow = null;
            mode = resumeMode;
        }

        /// <summary>Current direction of travel for the chase camera.</summary>
        public void SetHeading(Vector3 direction)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude > 1e-6f) headingTarget = direction.normalized;
        }

        void LateUpdate()
        {
            if (cam == null) return;
            float dt = Time.deltaTime;
            if (mode == Mode.Cinematic)
            {
                pathTime += dt;
                // Ease in and out over the whole flight; the spline itself keeps the speed even between keys.
                float k = Mathf.SmoothStep(0f, 1f, pathTime / pathDuration);
                eye = Spline(pathEyes, k);
                look = Spline(pathLooks, k);
                eyeVelocity = lookVelocity = Vector3.zero;
                cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye, Vector3.up));
                Focus();
                if (pathTime >= pathDuration)
                {
                    Shot(pathEyes[pathEyes.Length - 1], pathLooks[pathLooks.Length - 1]);
                    var done = pathDone;
                    pathDone = null;
                    done?.Invoke();
                }
                return;
            }
            if (mode != Mode.Follow) ReadInput();

            Vector3 targetEye, targetLook;
            float eyeTime = eyeSmooth, lookTime = lookSmooth;
            switch (mode)
            {
                case Mode.Chase when chased != null:
                    heading = Vector3.Slerp(heading, headingTarget, 1f - Mathf.Exp(-5f * dt)).normalized;
                    var p = chased.position;
                    p.y = 0f;
                    var outward = -Inward(heading);
                    // About 45 degrees down, behind and outside the token, so the next tiles and their lots stay in view.
                    targetEye = p - heading * 2.2f + outward * 1.6f + Vector3.up * 3.0f;
                    targetLook = p + heading * 1.2f;
                    eyeTime = 0.3f;
                    lookTime = 0.18f;
                    break;
                case Mode.Follow when follow != null:
                    if (!follow(out targetEye, out targetLook)) { targetEye = eye; targetLook = look; }
                    eyeTime = 0.12f;
                    lookTime = 0.08f;
                    break;
                case Mode.Free:
                    targetLook = look;
                    targetEye = look + Quaternion.Euler(freePitch, freeYaw, 0f) * Vector3.back * freeDistance;
                    eyeTime = 0.08f;
                    lookTime = 0.08f;
                    break;
                default:
                    targetEye = shotEye != null ? shotEye() : eye;
                    targetLook = shotLook != null ? shotLook() : look;
                    break;
            }

            eye = Vector3.SmoothDamp(eye, targetEye, ref eyeVelocity, eyeTime, Mathf.Infinity, dt);
            look = Vector3.SmoothDamp(look, targetLook, ref lookVelocity, lookTime, Mathf.Infinity, dt);
            cam.transform.position = eye;
            cam.transform.rotation = Quaternion.LookRotation(look - eye, Vector3.up);
            Focus();
        }

        /// <summary>Keeps what the camera looks at sharp; the blur builds up behind it.</summary>
        void Focus()
        {
            if (depth == null) return;
            // Only the world beyond the board softens: the blur starts past the far corner of the board, so tile
            // text and the city stay sharp however close the shot is (a close dice shot used to blur the board).
            float d = Vector3.Distance(eye, look);
            float half = BoardLayout.BoardSize / 2f, far = 0f;
            foreach (var corner in new[] { new Vector3(half, 0f, half), new Vector3(-half, 0f, half), new Vector3(half, 0f, -half), new Vector3(-half, 0f, -half) })
                far = Mathf.Max(far, Vector3.Distance(eye, corner));
            float start = Mathf.Max(d * 1.35f, far + 1f);
            depth.gaussianStart.Override(start);
            depth.gaussianEnd.Override(start + Mathf.Max(20f, d * 3f));
        }

        void ReadInput()
        {
            var mouse = Mouse.current;
            if (mouse == null) return;
            bool drag = mouse.rightButton.isPressed;
            float scroll = mouse.scroll.ReadValue().y;
            if (!drag && Mathf.Abs(scroll) < 0.01f) return;

            if (mode != Mode.Free)
            {
                var offset = eye - look;
                freeDistance = offset.magnitude;
                var angles = Quaternion.LookRotation(-offset).eulerAngles;
                freeYaw = angles.y;
                freePitch = angles.x > 180f ? angles.x - 360f : angles.x;
                mode = Mode.Free;
            }
            if (drag)
            {
                var delta = mouse.delta.ReadValue();
                freeYaw += delta.x * 0.25f;
                freePitch = Mathf.Clamp(freePitch - delta.y * 0.2f, 10f, 88f);
            }
            if (Mathf.Abs(scroll) > 0.01f)
                freeDistance = Mathf.Clamp(freeDistance * (scroll > 0f ? 0.9f : 1.1f), 1.5f, 22f);
        }
    }
}
