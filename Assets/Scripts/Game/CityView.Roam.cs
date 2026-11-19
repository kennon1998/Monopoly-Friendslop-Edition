using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Monopoly.Game
{
    /// <summary>
    /// Roam mode for bankrupt players (<see cref="HotSeatGame"/> V / C): take over one of the citizens and walk
    /// anywhere (WASD relative to the camera, right mouse looks, Shift runs, Space jumps), or hop into one of the
    /// downtown cars (E) and drive it with arcade handling. Nothing blocks them: there are no walls, they walk through
    /// buildings, and the ground is found with a downward raycast against colliders that are cooked onto the scenery
    /// (a few per frame, nearest first) the first time anyone roams; the city has no colliders otherwise. Leaving puts
    /// the citizen back on their routine and the cars back on their loop.
    /// </summary>
    public sealed partial class CityView
    {
        const float WalkSpeed = 0.18f, RunSpeed = 0.6f, StepUp = 0.05f, Gravity = 1.2f, JumpSpeed = 0.32f;
        const float CarTop = 1.5f, CarBoost = 2.6f, CarReverse = 0.6f, CarAccel = 1.4f, CarBrake = 3.5f, CarDrag = 0.7f, CarTurn = 130f;
        /// <summary>How close a car must be to get in, and the soft edge of the world (well short of the hills).</summary>
        const float CarReach = 0.3f, WorldLimit = 80f;

        Citizen roamer;
        Car roamCar;
        /// <summary>Cars driven and left parked this roam; they go back on their loops when it ends.</summary>
        readonly List<Car> parkedCars = new List<Car>();
        (Activity kind, Vector3 position, float yaw, float phase) roamerWas;
        Vector3 roamVelocity, camFocus;
        float roamVy, roamAnim, carSpeed, camYaw, camPitch = 18f, camZoom = 1f, savedNear;
        bool roamGrounded;

        readonly List<MeshFilter> colliderQueue = new List<MeshFilter>();
        float nextColliderScan;

        public bool Roaming => roamer != null;
        public bool RoamDriving => roamCar != null;
        /// <summary>A car within reach of the citizen (for the help panel's "E Get in").</summary>
        public bool RoamCarNearby => roamer != null && roamCar == null && NearestCar(roamer.Position, CarReach) != null;

        /// <summary>
        /// Takes over the ordinary citizen nearest to where the camera is looking (straight into the nearest car
        /// with <paramref name="drive"/>). False if there is no one to take over.
        /// </summary>
        public bool BeginRoam(bool drive)
        {
            if (roamer != null) return true;
            var cam = Camera.main;
            var near = Vector3.zero;
            if (cam != null)
            {
                var ray = new Ray(cam.transform.position, cam.transform.forward);
                near = new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float d) && d < 60f ? ray.GetPoint(d) : cam.transform.position;
            }
            if (drive && cars.Count > 0) near = NearestCar(near, float.MaxValue).Body.position;
            Citizen best = null;
            float bestD = float.MaxValue;
            foreach (var c in citizens)
            {
                if (c.Spectator || c.Inmate || (c.Kind != Activity.Walk && c.Kind != Activity.Jog && c.Kind != Activity.Chat && c.Kind != Activity.Wave)) continue;
                // Walkers first: a standing citizen has to be twice as close to win.
                float d = (c.Position - near).sqrMagnitude * (c.Path != null ? 1f : 4f);
                if (d < bestD) { bestD = d; best = c; }
            }
            if (best == null) return false;
            roamer = best;
            roamerWas = (best.Kind, best.Position, best.Yaw, best.Phase);
            best.Possessed = true;
            best.Kind = Activity.Walk;
            roamVelocity = Vector3.zero;
            roamVy = 0f;
            roamAnim = 0f;
            camYaw = best.Yaw;
            camPitch = 18f;
            camZoom = 1f;
            camFocus = best.Position;
            if (cam != null)
            {
                savedNear = cam.nearClipPlane;
                cam.nearClipPlane = 0.01f;
            }
            nextColliderScan = 0f;
            if (drive && cars.Count > 0) GetIn(NearestCar(best.Position, float.MaxValue));
            return true;
        }

        /// <summary>Gives the citizen back to their routine and every car taken back to its loop.</summary>
        public void EndRoam()
        {
            if (roamer == null) return;
            if (roamCar != null) parkedCars.Add(roamCar);
            roamCar = null;
            foreach (var car in parkedCars) ReturnCar(car);
            parkedCars.Clear();
            roamer.Possessed = roamer.Hidden = false;
            (roamer.Kind, roamer.Position, roamer.Yaw, roamer.Phase) = roamerWas;
            roamer = null;
            var cam = Camera.main;
            if (cam != null && savedNear > 0f) cam.nearClipPlane = savedNear;
        }

        /// <summary>E: into the car within reach, or out of the one being driven. False if there is no car near.</summary>
        public bool RoamToggleCar()
        {
            if (roamer == null) return false;
            if (roamCar != null)
            {
                // Out on the driver's side; the car stays parked where it is until roaming ends.
                var body = roamCar.Body;
                roamer.Position = body.position - body.right * 0.07f;
                roamer.Yaw = body.eulerAngles.y;
                roamer.Hidden = false;
                parkedCars.Add(roamCar);
                roamCar = null;
                roamVelocity = Vector3.zero;
                roamVy = 0f;
                return true;
            }
            var near = NearestCar(roamer.Position, CarReach);
            if (near == null) return false;
            GetIn(near);
            return true;
        }

        void GetIn(Car car)
        {
            roamCar = car;
            parkedCars.Remove(car);
            // Carrying on at the speed it was going, if it was still on its loop.
            carSpeed = car.Driven ? 0f : car.Speed;
            car.Driven = true;
            roamer.Hidden = true;
            roamVy = 0f;
            camYaw = car.Body.eulerAngles.y;
            camPitch = 14f;
        }

        Car NearestCar(Vector3 at, float reach)
        {
            Car best = null;
            float bestD = reach * reach;
            foreach (var car in cars)
            {
                if (car.Body == null || car == roamCar) continue;
                var d = car.Body.position - at;
                d.y = 0f;
                if (d.sqrMagnitude < bestD) { bestD = d.sqrMagnitude; best = car; }
            }
            return best;
        }

        /// <summary>Puts a car back on its loop at the point nearest to where it was left.</summary>
        void ReturnCar(Car car)
        {
            car.Driven = false;
            if (car.Body == null) return;
            var p = car.Body.position;
            p.y = 0f;
            float best = float.MaxValue;
            for (int i = 0; i < car.Path.Length; i++)
            {
                var a = car.Path[i];
                var b = car.Path[(i + 1) % car.Path.Length];
                float t = Mathf.Clamp01(Vector3.Dot(p - a, b - a) / Mathf.Max(1e-6f, (b - a).sqrMagnitude));
                float d = (p - Vector3.Lerp(a, b, t)).sqrMagnitude;
                if (d >= best) continue;
                best = d;
                car.Distance = Mathf.Lerp(car.Cumulative[i], car.Cumulative[i + 1], t);
            }
            car.Segment = 0;
        }

        /// <summary>Moves the roamer (on foot or in the car), keeps them on the ground and places the camera behind them.</summary>
        void UpdateRoam()
        {
            if (roamer == null) return;
            CookColliders();
            float dt = Time.deltaTime;
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            Vector2 input = Vector2.zero;
            bool fast = false, space = false;
            if (kb != null)
            {
                input.x = (kb.dKey.isPressed || kb.rightArrowKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed || kb.leftArrowKey.isPressed ? 1f : 0f);
                input.y = (kb.wKey.isPressed || kb.upArrowKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed || kb.downArrowKey.isPressed ? 1f : 0f);
                fast = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
                space = roamCar != null ? kb.spaceKey.isPressed : kb.spaceKey.wasPressedThisFrame;
            }
            bool looking = mouse != null && mouse.rightButton.isPressed;
            if (looking)
            {
                var delta = mouse.delta.ReadValue();
                camYaw += delta.x * 0.25f;
                camPitch = Mathf.Clamp(camPitch - delta.y * 0.2f, -5f, 75f);
            }
            float scroll = mouse != null ? mouse.scroll.ReadValue().y : 0f;
            if (Mathf.Abs(scroll) > 0.01f) camZoom = Mathf.Clamp(camZoom * (scroll > 0f ? 0.9f : 1.1f), 0.4f, 6f);

            if (roamCar != null) Drive(dt, input, fast, space, looking);
            else Walk(dt, input, fast, space);

            // Third person: behind and above, the target eased so steps and bumps don't shake the view.
            var target = roamCar != null ? roamCar.Body.position + Vector3.up * 0.03f : roamer.Position + Vector3.up * 0.045f;
            camFocus = Vector3.Lerp(camFocus, target, 1f - Mathf.Exp(-14f * dt));
            float distance = (roamCar != null ? 0.38f : 0.24f) * camZoom;
            var eye = camFocus - Quaternion.Euler(camPitch, camYaw, 0f) * Vector3.forward * distance;
            // Never below the ground under the eye.
            eye.y = Mathf.Max(eye.y, GroundAt(eye, 0.05f, eye.y - 1f) + 0.01f);
            var cam = Camera.main;
            if (cam != null) cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(camFocus - eye, Vector3.up));
        }

        void Walk(float dt, Vector2 input, bool run, bool jump)
        {
            var c = roamer;
            var move = Quaternion.Euler(0f, camYaw, 0f) * new Vector3(input.x, 0f, input.y);
            if (move.sqrMagnitude > 1f) move.Normalize();
            roamVelocity = Vector3.MoveTowards(roamVelocity, move * (run ? RunSpeed : WalkSpeed), (run ? 3f : 1.5f) * dt);
            var pos = c.Position + roamVelocity * dt;
            float speed = roamVelocity.magnitude;
            if (speed > 0.01f) c.Yaw = Mathf.MoveTowardsAngle(c.Yaw, Mathf.Atan2(roamVelocity.x, roamVelocity.z) * Mathf.Rad2Deg, 600f * dt);
            Settle(ref pos, jump && roamGrounded);
            c.Position = pos;

            // The citizen's own walk and jog cycles, run at a rate that matches the speed (Pose reads Phase + time).
            c.Kind = speed > 0.3f ? Activity.Jog : Activity.Walk;
            // In the air the legs hold their pose.
            if (roamGrounded && speed > 0.01f) roamAnim += dt * Mathf.Min(speed / (c.Kind == Activity.Jog ? 0.13f : 0.06f), 3f);
            // Standing still: legs together (the walk cycle at a zero crossing).
            else if (roamGrounded) roamAnim = Mathf.Round(roamAnim * 7f / Mathf.PI) * Mathf.PI / 7f;
            c.Phase = roamAnim - Time.time;
        }

        void Drive(float dt, Vector2 input, bool boost, bool handbrake, bool looking)
        {
            var body = roamCar.Body;
            float yaw = body.eulerAngles.y;
            if (handbrake) carSpeed = Mathf.MoveTowards(carSpeed, 0f, CarBrake * dt);
            else if (input.y > 0f) carSpeed = Mathf.MoveTowards(carSpeed, boost ? CarBoost : CarTop, (carSpeed < 0f ? CarBrake : CarAccel * (boost ? 1.6f : 1f)) * dt);
            else if (input.y < 0f) carSpeed = Mathf.MoveTowards(carSpeed, -CarReverse, (carSpeed > 0f ? CarBrake : CarAccel) * dt);
            else carSpeed = Mathf.MoveTowards(carSpeed, 0f, CarDrag * dt);
            // Steering bites with speed (and turns the other way in reverse, like a real car).
            yaw += input.x * CarTurn * Mathf.Clamp(carSpeed / 0.4f, -1f, 1f) * dt;
            var forward = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            var pos = body.position + forward * (carSpeed * dt);
            Settle(ref pos, false);
            body.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            roamer.Position = pos;
            // The chase camera swings round behind the car unless the player is looking about.
            if (!looking) camYaw = Mathf.LerpAngle(camYaw, yaw, 1f - Mathf.Exp(-3f * dt));
        }

        /// <summary>Keeps a position on the ground (stepping up small rises), falling under gravity, inside the world.</summary>
        void Settle(ref Vector3 pos, bool jump)
        {
            float dt = Time.deltaTime;
            var flat = new Vector2(pos.x, pos.z);
            if (flat.magnitude > WorldLimit)
            {
                flat = flat.normalized * WorldLimit;
                pos.x = flat.x;
                pos.z = flat.y;
            }
            float ground = GroundAt(pos, StepUp, pos.y);
            if (roamVy <= 0f && pos.y - ground <= 0.015f)
            {
                pos.y = ground;
                roamVy = 0f;
                roamGrounded = true;
            }
            else
            {
                roamVy -= Gravity * dt;
                pos.y += roamVy * dt;
                roamGrounded = pos.y <= ground;
                if (roamGrounded) { pos.y = ground; roamVy = 0f; }
            }
            if (jump && roamGrounded)
            {
                roamVy = JumpSpeed;
                roamGrounded = false;
            }
        }

        /// <summary>The top of whatever is under <paramref name="at"/>, looking down from <paramref name="above"/> over it (or <paramref name="fallback"/>).</summary>
        static float GroundAt(Vector3 at, float above, float fallback) =>
            Physics.Raycast(at + Vector3.up * above, Vector3.down, out var hit, 60f) ? hit.point.y : fallback;

        /// <summary>
        /// Gives the scenery colliders for the ground raycast, a few milliseconds' worth per frame, nearest first, and
        /// looks again every few seconds for anything built since (lot gardens, scaffolds). Cars, movers and spinning
        /// parts are skipped. Runtime meshes (the baked scenery) get exact mesh colliders; imported meshes that are not
        /// readable get their bounding box, which a ray starting inside them passes through.
        /// </summary>
        void CookColliders()
        {
            var top = root != null ? root.parent : null;
            if (top == null) return;
            if (colliderQueue.Count == 0 && Time.unscaledTime >= nextColliderScan)
            {
                nextColliderScan = Time.unscaledTime + 3f;
                var skip = new HashSet<Transform>();
                foreach (var car in cars) if (car.Body != null) skip.Add(car.Body);
                foreach (var m in movers) if (m.T != null) skip.Add(m.T);
                foreach (var (t, _) in spinners) if (t != null) skip.Add(t);
                foreach (var f in top.GetComponentsInChildren<MeshFilter>())
                {
                    if (f.sharedMesh == null || f.TryGetComponent<Collider>(out _)) continue;
                    bool moving = false;
                    for (var t = f.transform; t != null && t != top && !moving; t = t.parent) moving = skip.Contains(t);
                    if (!moving) colliderQueue.Add(f);
                }
                var at = roamer.Position;
                colliderQueue.Sort((a, b) => Distance(b, at).CompareTo(Distance(a, at)));
            }
            var clock = System.Diagnostics.Stopwatch.StartNew();
            // Nearest last, so the list is used as a stack.
            while (colliderQueue.Count > 0 && clock.ElapsedMilliseconds < 4)
            {
                var f = colliderQueue[colliderQueue.Count - 1];
                colliderQueue.RemoveAt(colliderQueue.Count - 1);
                if (f == null || f.sharedMesh == null || f.TryGetComponent<Collider>(out _)) continue;
                if (f.sharedMesh.isReadable) f.gameObject.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh;
                else
                {
                    var box = f.gameObject.AddComponent<BoxCollider>();
                    box.center = f.sharedMesh.bounds.center;
                    box.size = f.sharedMesh.bounds.size;
                }
            }
        }

        static float Distance(MeshFilter f, Vector3 at) =>
            f != null && f.TryGetComponent<Renderer>(out var r) ? r.bounds.SqrDistance(at) : float.MaxValue;
    }
}
