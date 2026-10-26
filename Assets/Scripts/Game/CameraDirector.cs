using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Monopoly.Game
{
    /// <summary>
    /// Monopoly Plus style camera. <see cref="BoardView"/> calls a shot for each moment of a turn (turn intro,
    /// dice throw, chase while walking, landing) and the camera glides between them with critically damped
    /// smoothing. Right drag or scroll takes manual control until the next shot.
    /// </summary>
    public sealed class CameraDirector : MonoBehaviour
    {
        enum Mode { Shot, Chase, Free }

        Camera cam;
        Mode mode;

        Func<Vector3> shotEye, shotLook;
        float eyeSmooth = 0.6f, lookSmooth = 0.4f;

        Transform chased;
        Vector3 heading = Vector3.left, headingTarget = Vector3.left;

        Vector3 eye, look, eyeVelocity, lookVelocity;
        float freeYaw, freePitch, freeDistance;

        public void Init(Camera camera)
        {
            cam = camera;
            eye = cam.transform.position;
            look = Vector3.zero;
            Overview(0);
        }

        /// <summary>Direction from a tile toward the board center, given the travel direction along its side.</summary>
        public static Vector3 Inward(Vector3 travel) => Vector3.Cross(Vector3.up, travel);

        /// <summary>A fixed or tracking shot. The functions are read every frame, so they can follow moving things.</summary>
        public void Shot(Func<Vector3> eyeAt, Func<Vector3> lookAt, float eyeTime = 0.6f, float lookTime = 0.4f)
        {
            mode = Mode.Shot;
            shotEye = eyeAt;
            shotLook = lookAt;
            eyeSmooth = eyeTime;
            lookSmooth = lookTime;
        }

        public void Shot(Vector3 eyeAt, Vector3 lookAt, float eyeTime = 0.6f, float lookTime = 0.4f) =>
            Shot(() => eyeAt, () => lookAt, eyeTime, lookTime);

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
            mode = Mode.Chase;
            chased = target;
            heading = headingTarget = initialHeading.normalized;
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
            ReadInput();
            float dt = Time.deltaTime;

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
