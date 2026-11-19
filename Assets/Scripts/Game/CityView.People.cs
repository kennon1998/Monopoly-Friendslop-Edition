using System.Collections.Generic;
using UnityEngine;

namespace Monopoly.Game
{
    /// <summary>
    /// The city's citizens, Monopoly Plus style but smaller: little low-poly people (legs, body, arms, head, often
    /// hair) going about their day. They walk with swinging arms and legs, jog, walk dogs, stand in groups chatting and
    /// gesturing, wave, sit on benches, sunbathe on beach towels, swim in the shallows and jump about at the playground.
    /// A crowd mills around the landmark's square in the center.
    /// They are not GameObjects: every frame each visible citizen's parts are posed in code and drawn with GPU
    /// instancing, one batch per mesh and color, so a few hundred people cost a handful of draw calls and no
    /// transforms. People far from the camera are skipped.
    /// </summary>
    public sealed partial class CityView
    {
        enum Activity { Walk, Jog, Chat, Wave, Sit, Sunbathe, Swim, Jump }

        sealed class Citizen
        {
            public Activity Kind;
            public Mover Path;
            public Vector3 Position;
            public float Yaw, Phase, Scale = 1f;
            public int Shirt, Pants, Skin, Hair;
            public bool Dog;
            /// <summary>A spectator in the colosseum, sent home once the turn order is settled.</summary>
            public bool Spectator;
            /// <summary>An inmate in the jail cell, only drawn while the cell is down; wears the jail's own colors.</summary>
            public bool Inmate;
            /// <summary>Taken over by a roaming bankrupt player (CityView.Roam); Hidden while they drive a car.</summary>
            public bool Possessed, Hidden;
            public Material ShirtMat, SkinMat, PantsMat;
            /// <summary>Inmates only: drawn while this is below the number <see cref="inmatesShown"/> picked for the drop.</summary>
            public int InmateSlot;
        }

        /// <summary>The colosseum empties once the game starts: its spectators are dropped (fewer people to draw).</summary>
        public void ClearSpectators() => citizens.RemoveAll(c => c.Spectator);

        readonly List<Citizen> citizens = new List<Citizen>();
        /// <summary>Benches as they are placed (seat point, facing yaw), so some can be given sitters.</summary>
        readonly List<(Vector3 seat, float yaw)> benches = new List<(Vector3, float)>();
        /// <summary>Beach towels (center, yaw) for the sunbathers.</summary>
        readonly List<(Vector3 at, float yaw)> towels = new List<(Vector3, float)>();

        Material[] peopleShirts, peoplePants, peopleSkin, peopleHair;
        Material dogMat;
        /// <summary>Matrices per (mesh, material) batch, refilled every frame.</summary>
        readonly Dictionary<(Mesh, Material), List<Matrix4x4>> batches = new Dictionary<(Mesh, Material), List<Matrix4x4>>();
        static readonly Matrix4x4[] chunk = new Matrix4x4[1023];
        Mesh cubeMesh, ballMesh;
        // The body parts from People.fbx (Tools~/Blender/city_people.py), each filling the same unit volume as the
        // cube or sphere it replaces so the part matrices pose it unchanged; the primitives stand in without the file.
        Mesh torsoMesh, headMesh, legMesh, armMesh, handMesh;
        Mesh[] hairMeshes;
        System.Random crowd;

        /// <summary>One part's mesh from People.fbx, baked into its group's frame, or the fallback primitive.</summary>
        Mesh PeoplePart(string group, Mesh fallback)
        {
            var go = library.Spawn("People", group, null);
            if (go == null) return fallback;
            var filter = go.GetComponentInChildren<MeshFilter>();
            var mesh = fallback;
            if (filter != null && filter.sharedMesh != null && filter.sharedMesh.isReadable)
            {
                mesh = new Mesh { name = "Citizen " + group };
                mesh.CombineMeshes(new[] { new CombineInstance { mesh = filter.sharedMesh, transform = go.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix } }, true, true);
                extraMeshes.Add(mesh);
            }
            Destroy(go);
            return mesh;
        }

        void BeginPeople()
        {
            crowd = new System.Random(2718);
            cubeMesh = BoxMesh;
            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ballMesh = ball.GetComponent<MeshFilter>().sharedMesh;
            Destroy(ball);
            torsoMesh = PeoplePart("Torso", cubeMesh);
            legMesh = PeoplePart("Leg", cubeMesh);
            armMesh = PeoplePart("Arm", cubeMesh);
            headMesh = PeoplePart("Head", ballMesh);
            handMesh = PeoplePart("Hand", ballMesh);
            hairMeshes = new[] { PeoplePart("Hair0", ballMesh), PeoplePart("Hair1", ballMesh), PeoplePart("Hair2", ballMesh) };
            Material Instanced(Color c)
            {
                var template = Resources.Load<Material>("Materials/LitTemplate");
                var m = template != null ? new Material(template) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
                m.color = c;
                m.SetFloat("_Smoothness", 0.25f);
                m.enableInstancing = true;
                extraMaterials.Add(m);
                return m;
            }
            peopleShirts = new[]
            {
                Instanced(new Color(0.85f, 0.2f, 0.2f)), Instanced(new Color(0.2f, 0.45f, 0.85f)), Instanced(new Color(0.95f, 0.85f, 0.25f)),
                Instanced(new Color(0.96f, 0.96f, 0.96f)), Instanced(new Color(0.3f, 0.7f, 0.4f)), Instanced(new Color(0.9f, 0.45f, 0.7f)),
                Instanced(new Color(0.55f, 0.35f, 0.8f)), Instanced(new Color(0.95f, 0.55f, 0.2f)), Instanced(new Color(0.25f, 0.75f, 0.8f)),
            };
            peoplePants = new[] { Instanced(new Color(0.2f, 0.24f, 0.36f)), Instanced(new Color(0.3f, 0.3f, 0.32f)), Instanced(new Color(0.55f, 0.45f, 0.32f)), Instanced(new Color(0.12f, 0.12f, 0.14f)) };
            peopleSkin = new[] { Instanced(new Color(0.96f, 0.80f, 0.66f)), Instanced(new Color(0.78f, 0.58f, 0.42f)), Instanced(new Color(0.52f, 0.36f, 0.25f)) };
            peopleHair = new[] { Instanced(new Color(0.15f, 0.1f, 0.07f)), Instanced(new Color(0.45f, 0.28f, 0.14f)), Instanced(new Color(0.9f, 0.78f, 0.45f)), Instanced(new Color(0.6f, 0.6f, 0.62f)) };
            dogMat = Instanced(new Color(0.62f, 0.44f, 0.28f));
            inmateShirt = Instanced(new Color(1f, 0.45f, 0.05f));
            // Pale through to black.
            inmateSkin = new[]
            {
                Instanced(new Color(0.98f, 0.86f, 0.76f)), Instanced(new Color(0.93f, 0.76f, 0.62f)), Instanced(new Color(0.80f, 0.60f, 0.42f)), Instanced(new Color(0.64f, 0.44f, 0.29f)), Instanced(new Color(0.47f, 0.31f, 0.20f)),
                Instanced(new Color(0.32f, 0.21f, 0.14f)), Instanced(new Color(0.18f, 0.12f, 0.08f)),
            };
        }

        Material inmateShirt;
        Material[] inmateSkin;

        Citizen NewCitizen(Activity kind, Vector3 at, float yaw, float scale = 1f)
        {
            var c = new Citizen
            {
                Kind = kind, Position = at, Yaw = yaw, Scale = scale * (0.92f + 0.16f * (float)crowd.NextDouble()),
                Phase = (float)crowd.NextDouble() * 10f, Shirt = crowd.Next(peopleShirts.Length), Pants = crowd.Next(peoplePants.Length),
                Skin = crowd.Next(peopleSkin.Length), Hair = crowd.Next(peopleHair.Length + 1) - 1,
            };
            citizens.Add(c);
            return c;
        }

        /// <summary>Someone walking a path (looping, or there and back for two points); a few jog, some walk a dog.</summary>
        void Walker(Vector3[] path, float speed, float start)
        {
            var m = AddMover(null, path, speed, start);
            var c = NewCitizen(Activity.Walk, path[0], 0f);
            c.Path = m;
            int roll = crowd.Next(10);
            if (roll == 0) { c.Kind = Activity.Jog; m.Speed *= 2.2f; }
            else if (roll == 1) c.Dog = true;
        }

        /// <summary>A group of 2 to 4 people standing in a ring, chatting; one may wave.</summary>
        void ChatGroup(Vector3 center, float y)
        {
            int n = 2 + crowd.Next(3);
            float r = 0.022f + 0.004f * n, turn = (float)crowd.NextDouble() * 360f;
            for (int i = 0; i < n; i++)
            {
                float a = (turn + i * 360f / n) * Mathf.Deg2Rad;
                var at = new Vector3(center.x + Mathf.Cos(a) * r, y, center.z + Mathf.Sin(a) * r);
                // Facing the middle of the group.
                float yaw = Mathf.Atan2(center.x - at.x, center.z - at.z) * Mathf.Rad2Deg;
                NewCitizen(i == 0 && crowd.Next(3) == 0 ? Activity.Wave : Activity.Chat, at, yaw);
            }
        }

        /// <summary>After the city and world are built: sitters, sunbathers, swimmers, kids, groups and the central crowd.</summary>
        void PopulateCity()
        {
            foreach (var (seat, yaw) in benches)
                if (crowd.Next(10) < 4) NewCitizen(Activity.Sit, seat, yaw);
            foreach (var (at, yaw) in towels)
                if (crowd.Next(10) < 6) NewCitizen(Activity.Sunbathe, at, yaw);
            for (int n = 0; n < 22; n++)
            {
                float x = -20f + (float)crowd.NextDouble() * 40f;
                if (Mathf.Abs(x - 3.3f) < 0.8f) continue;
                var at = new Vector3(x, SeaY, ShoreZ(x) - 0.6f - (float)crowd.NextDouble() * 1.2f);
                NewCitizen(Activity.Swim, at, (float)crowd.NextDouble() * 360f);
            }
            for (int n = 0; n < 12; n++)
            {
                float x = -24f + (float)crowd.NextDouble() * 48f;
                NewCitizen(Activity.Jump, new Vector3(x, LandY - 0.012f, ShoreZ(x) + 0.35f), (float)crowd.NextDouble() * 360f, 0.7f);
            }

            // Groups chatting on the corner plazas, the promenade corners, the boardwalk, the park and midtown.
            for (int s = 0; s < 4; s++)
            {
                var dir = Side(s);
                var along = SideAlong(s);
                var corner = (dir + along) * (Half - 0.35f);
                ChatGroup(corner, WalkTop);
                ChatGroup(dir * (PromenadeFrom + 0.4f) + along * (2f - s), PromenadeY);
                ChatGroup(dir * (PromenadeFrom + 0.4f) - along * (3.5f + s * 0.4f), PromenadeY);
            }
            for (float t = -14f; t < 14f; t += 3.1f) ChatGroup(new Vector3(t, PromenadeY, -9.85f), PromenadeY);
            for (int n = 0; n < 10; n++) ChatGroup(new Vector3(-15f + n * 3.2f, LandY, 9.8f + (n % 3) * 0.5f), LandY);
            for (int n = 0; n < 8; n++) ChatGroup(new Vector3(11.4f + (n % 4) * 2.4f, PromenadeY, -7.5f + n * 2f), PromenadeY);

            // The center: the landmark's square busy with people looking up at the tower and milling about.
            var heart = Cell(4, 4);
            float h = TileW * Pad / 2f - 0.05f;
            for (int n = 0; n < 18; n++)
            {
                float a = n * Mathf.PI * 2f / 18f + (float)crowd.NextDouble() * 0.2f;
                var at = heart + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * h * (0.9f + 0.12f * (float)crowd.NextDouble());
                at = new Vector3(Mathf.Clamp(at.x, heart.x - h, heart.x + h), WalkTop, Mathf.Clamp(at.z, heart.z - h, heart.z + h));
                float yaw = Mathf.Atan2(heart.x - at.x, heart.z - at.z) * Mathf.Rad2Deg;
                NewCitizen(n % 5 == 0 ? Activity.Wave : Activity.Chat, at, yaw);
            }
            var ring = new[] { heart + new Vector3(-h, WalkTop, -h), heart + new Vector3(-h, WalkTop, h), heart + new Vector3(h, WalkTop, h), heart + new Vector3(h, WalkTop, -h) };
            for (int n = 0; n < 6; n++) Walker(n % 2 == 0 ? ring : Reversed(new List<Vector3>(ring)), 0.05f + 0.02f * (float)crowd.NextDouble(), n / 6f);

            // The colosseum's stands, packed and facing the floor: most jump and cheer, some wave, some chat.
            for (int tier = 0; tier < Arena.SeatTiers; tier++)
            {
                int seats = 40 + tier * 8;
                for (int n = 0; n < seats; n++)
                {
                    float degrees = (n + 0.5f * tier) * 360f / seats;
                    // Leave the eight stairways clear.
                    if (Mathf.Abs(Mathf.DeltaAngle(degrees, Mathf.Round((degrees - 22.5f) / 45f) * 45f + 22.5f)) < 6f) continue;
                    if (crowd.Next(10) < 2) continue;
                    var at = Arena.Seat(tier, degrees);
                    float yaw = Mathf.Atan2(Arena.Center.x - at.x, Arena.Center.z - at.z) * Mathf.Rad2Deg;
                    int roll = crowd.Next(10);
                    NewCitizen(roll < 5 ? Activity.Jump : roll < 8 ? Activity.Wave : Activity.Chat, at, yaw).Spectator = true;
                }
            }
        }

        /// <summary>Poses every citizen near the camera and draws them, batched by mesh and color.</summary>
        void DrawPeople()
        {
            if (citizens.Count == 0) return;
            foreach (var list in batches.Values) list.Clear();
            var cam = Camera.main;
            var eye = cam != null ? cam.transform.position : Vector3.zero;
            float t = Time.time;
            for (int n = 0; n < citizens.Count; n++)
            {
                var c = citizens[n];
                if (c.Inmate && (cellDrop < 0.9f || c.InmateSlot >= inmatesShown)) continue;
                if (c.Hidden) continue;
                if (c.Path != null && !c.Possessed) c.Position = c.Path.Position;
                if ((c.Position - eye).sqrMagnitude > DrawDistance * DrawDistance) continue;
                // Walkers face along their path; only the ones being drawn need it worked out.
                if (c.Path != null && !c.Possessed) c.Yaw =Mathf.Atan2(c.Path.Heading.x, c.Path.Heading.z) * Mathf.Rad2Deg;
                Pose(c, t);
            }
            foreach (var pair in batches)
            {
                var list = pair.Value;
                var rp = new RenderParams(pair.Key.Item2) { shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off, receiveShadows = true };
                for (int start = 0; start < list.Count; start += chunk.Length)
                {
                    int count = Mathf.Min(chunk.Length, list.Count - start);
                    list.CopyTo(start, chunk, 0, count);
                    Graphics.RenderMeshInstanced(rp, pair.Key.Item1, 0, chunk, count);
                }
            }
        }

        /// <summary>The matrices for one (mesh, material) batch, made the first time it is used.</summary>
        List<Matrix4x4> Batch(Mesh mesh, Material material)
        {
            if (!batches.TryGetValue((mesh, material), out var list)) batches[(mesh, material)] = list = new List<Matrix4x4>();
            return list;
        }

        void Add(Mesh mesh, Material material, Matrix4x4 m) => Batch(mesh, material).Add(m);

        /// <summary>Citizens further than this from the camera are not drawn.</summary>
        const float DrawDistance = 45f;

        // Each part's fixed offset and size within its parent (body, hip, shoulder or dog), worked out once.
        static readonly Matrix4x4 TorsoPart = Matrix4x4.TRS(new Vector3(0f, 0.026f, 0f), Quaternion.identity, new Vector3(0.0125f, 0.016f, 0.008f));
        static readonly Matrix4x4 HeadPart = Matrix4x4.TRS(new Vector3(0f, 0.0395f, 0f), Quaternion.identity, Vector3.one * 0.0105f);
        static readonly Matrix4x4 HairPart = Matrix4x4.TRS(new Vector3(0f, 0.0425f, 0.0008f), Quaternion.identity, new Vector3(0.0112f, 0.0068f, 0.0112f));
        static readonly Matrix4x4 LegPart = Matrix4x4.TRS(new Vector3(0f, -0.009f, 0f), Quaternion.identity, new Vector3(0.0045f, 0.018f, 0.005f));
        static readonly Matrix4x4 SleevePart = Matrix4x4.TRS(new Vector3(0f, -0.0065f, 0f), Quaternion.identity, new Vector3(0.0035f, 0.013f, 0.0035f));
        static readonly Matrix4x4 HandPart = Matrix4x4.TRS(new Vector3(0f, -0.0135f, 0f), Quaternion.identity, Vector3.one * 0.0035f);
        static readonly Matrix4x4 DogOffset = Matrix4x4.TRS(new Vector3(0.012f, 0f, -0.02f), Quaternion.identity, Vector3.one);

        /// <summary>
        /// One citizen's parts, about 0.05 units tall: legs swing from the hips, arms from the shoulders, the head
        /// (and hair) on top. Each activity sets the limb angles and how the body sits.
        /// </summary>
        void Pose(Citizen c, float t)
        {
            float phase = c.Phase + t;
            float legSwing = 0f, armL = 0f, armR = 0f, armSideR = 0f, lift = 0f, bodyPitch = 0f, legsForward = 0f;
            var rootRot = Quaternion.Euler(0f, c.Yaw, 0f);
            var pos = c.Position;
            switch (c.Kind)
            {
                case Activity.Walk:
                {
                    float s = Mathf.Sin(phase * 7f);
                    legSwing = s * 28f; armL = -s * 24f; armR = s * 24f;
                    lift = Mathf.Abs(Mathf.Cos(phase * 7f)) * 0.0015f;
                    break;
                }
                case Activity.Jog:
                {
                    float s = Mathf.Sin(phase * 11f);
                    legSwing = s * 45f; armL = -s * 50f - 30f; armR = s * 50f - 30f; bodyPitch = 8f;
                    lift = Mathf.Abs(Mathf.Cos(phase * 11f)) * 0.004f;
                    break;
                }
                case Activity.Chat:
                {
                    // Shifting weight, turning a little, and now and then a hand comes up to make a point.
                    rootRot = Quaternion.Euler(0f, c.Yaw + Mathf.Sin(phase * 0.7f) * 12f, 0f);
                    float talk = Mathf.Clamp01(Mathf.Sin(phase * 1.3f) * 2f - 1f);
                    armR = -talk * (50f + Mathf.Sin(phase * 9f) * 15f);
                    armL = Mathf.Sin(phase * 0.5f) * 5f;
                    lift = Mathf.Abs(Mathf.Sin(phase * 2f)) * 0.0006f;
                    break;
                }
                case Activity.Wave:
                    armSideR = 150f + Mathf.Sin(phase * 8f) * 25f;
                    break;
                case Activity.Sit:
                    // On the bench seat, legs forward, hands on knees.
                    legsForward = 85f; armL = armR = -35f; pos += Vector3.up * -0.006f;
                    break;
                case Activity.Sunbathe:
                    // Flat on the back on a towel, arms by the sides.
                    rootRot = Quaternion.Euler(0f, c.Yaw, 0f) * Quaternion.Euler(-90f, 0f, 0f);
                    pos += Vector3.up * 0.005f;
                    break;
                case Activity.Swim:
                {
                    // Head and shoulders above the water, arms turning over in a crawl, bobbing on the swell.
                    pos += Vector3.up * (-0.04f + Mathf.Sin(phase * 2.2f) * 0.002f);
                    armL = (phase * 220f) % 360f; armR = (phase * 220f + 180f) % 360f;
                    rootRot = Quaternion.Euler(0f, c.Yaw + Mathf.Sin(phase * 0.3f) * 30f, 0f);
                    break;
                }
                case Activity.Jump:
                {
                    float hop = Mathf.Abs(Mathf.Sin(phase * 4f));
                    lift = hop * 0.012f; armSideR = 140f * hop; armL = -140f * hop;
                    break;
                }
            }

            // About 0.065 units tall: small beside the buildings, still readable from the game camera.
            float k = c.Scale * 0.065f / 0.046f;
            var root = Matrix4x4.TRS(pos + Vector3.up * lift, rootRot, Vector3.one * k);
            // Only joggers lean forward; everyone else's body frame is the root's.
            var body = bodyPitch != 0f ? root * Matrix4x4.Rotate(Quaternion.Euler(bodyPitch, 0f, 0f)) : root;
            // The batches for this citizen's colors, looked up once (in the order the parts first add to them).
            var shirtMat = c.ShirtMat != null ? c.ShirtMat : peopleShirts[c.Shirt];
            var skinMat = c.SkinMat != null ? c.SkinMat : peopleSkin[c.Skin];
            var pants = Batch(legMesh, c.PantsMat != null ? c.PantsMat : peoplePants[c.Pants]);
            var sleeve = Batch(armMesh, shirtMat);
            var hand = Batch(handMesh, skinMat);
            Leg(root, -1f, legSwing - legsForward, pants);
            Leg(root, 1f, -legSwing - legsForward, pants);
            Add(torsoMesh, shirtMat, body * TorsoPart);
            Arm(body, -1f, armL, 0f, sleeve, hand);
            Arm(body, 1f, armR, armSideR, sleeve, hand);
            Add(headMesh, skinMat, body * HeadPart);
            // The cut comes from the phase, not the seeded sequence, so everyone else's layout stays the same.
            if (c.Hair >= 0) Add(hairMeshes[(int)(c.Phase * 7f) % hairMeshes.Length], peopleHair[c.Hair], body * HairPart);
            if (c.Dog)
            {
                // A little dog trotting just behind and to the side.
                var dog = root * DogOffset;
                float trot = Mathf.Abs(Mathf.Sin(phase * 12f)) * 0.0015f;
                Add(cubeMesh, dogMat, dog * Matrix4x4.TRS(new Vector3(0f, 0.008f + trot, 0f), Quaternion.identity, new Vector3(0.006f, 0.006f, 0.014f)));
                Add(cubeMesh, dogMat, dog * Matrix4x4.TRS(new Vector3(0f, 0.012f + trot, 0.008f), Quaternion.identity, new Vector3(0.006f, 0.006f, 0.006f)));
                for (int n = 0; n < 4; n++)
                {
                    float dx = n % 2 == 0 ? -0.0022f : 0.0022f, dz = n < 2 ? 0.005f : -0.005f;
                    float swing = Mathf.Sin(phase * 12f + (n == 0 || n == 3 ? 0f : Mathf.PI)) * 30f;
                    Add(cubeMesh, dogMat, dog * Matrix4x4.TRS(new Vector3(dx, 0.0025f, dz), Quaternion.Euler(swing, 0f, 0f), new Vector3(0.0015f, 0.005f, 0.0015f)));
                }
            }
        }

        /// <summary>A leg swinging from the hip (y 0.018).</summary>
        static void Leg(Matrix4x4 root, float side, float angle, List<Matrix4x4> pants)
        {
            var hip = root * Matrix4x4.TRS(new Vector3(side * 0.0032f, 0.018f, 0f), Quaternion.Euler(angle, 0f, 0f), Vector3.one);
            pants.Add(hip * LegPart);
        }

        /// <summary>An arm from the shoulder (y 0.032): swung forward and back, or raised out to the side.</summary>
        static void Arm(Matrix4x4 body, float side, float swing, float raise, List<Matrix4x4> sleeve, List<Matrix4x4> skin)
        {
            var shoulder = body * Matrix4x4.TRS(new Vector3(side * 0.0082f, 0.032f, 0f), Quaternion.Euler(swing, 0f, side * raise), Vector3.one);
            sleeve.Add(shoulder * SleevePart);
            skin.Add(shoulder * HandPart);
        }
    }
}
