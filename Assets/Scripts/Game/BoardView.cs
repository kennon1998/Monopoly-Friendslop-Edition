using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Monopoly.Core;
using UnityEngine;
using EventType = Monopoly.Core.EventType;
using Random = UnityEngine.Random;

namespace Monopoly.Game
{
    /// <summary>
    /// The 3D board. Plays <see cref="GameEvent"/>s as animations one after another. The engine state is already
    /// final when an animation starts, so <see cref="SkipAll"/> can always jump straight to it.
    /// </summary>
    public sealed partial class BoardView : MonoBehaviour
    {
        public static readonly Color[] PlayerColors =
        {
            new Color(0.86f, 0.18f, 0.18f), new Color(0.20f, 0.45f, 0.95f), new Color(0.15f, 0.70f, 0.30f),
            new Color(0.95f, 0.80f, 0.10f), new Color(0.60f, 0.30f, 0.85f), new Color(0.98f, 0.50f, 0.10f),
        };


        /// <summary>Pip positions per face value, in face coordinates from -1 to 1.</summary>
        internal static readonly Vector2[][] Pips =
        {
            null,
            new[] { new Vector2(0, 0) },
            new[] { new Vector2(-1, -1), new Vector2(1, 1) },
            new[] { new Vector2(-1, -1), new Vector2(0, 0), new Vector2(1, 1) },
            new[] { new Vector2(-1, -1), new Vector2(1, 1), new Vector2(-1, 1), new Vector2(1, -1) },
            new[] { new Vector2(-1, -1), new Vector2(1, 1), new Vector2(-1, 1), new Vector2(1, -1), new Vector2(0, 0) },
            new[] { new Vector2(-1, -1), new Vector2(1, 1), new Vector2(-1, 1), new Vector2(1, -1), new Vector2(-1, 0), new Vector2(1, 0) },
        };

        const float TokenSize = 0.5f;
        const float DieSize = 0.34f;

        GameEngine engine;
        GameState S => engine.State;
        GameData D => engine.Data;

        ModelKit kit;
        Transform root;
        Material houseMat, hotelMat, plateMat;
        Material[] ownerMats;

        Transform[] tokens;
        int[] shownPos;
        readonly Transform[] dice = new Transform[2];
        readonly Dictionary<int, List<GameObject>> buildings = new Dictionary<int, List<GameObject>>();
        readonly Dictionary<int, int> shownBuildings = new Dictionary<int, int>();
        readonly Dictionary<int, GameObject> ownerStrips = new Dictionary<int, GameObject>();
        readonly Dictionary<int, GameObject> plates = new Dictionary<int, GameObject>();
        /// <summary>The cage over each jailed player's token.</summary>
        readonly Dictionary<int, Transform> cages = new Dictionary<int, Transform>();

        readonly Queue<GameEvent> queue = new Queue<GameEvent>();
        Coroutine runner;
        bool running;
        bool dismissed;

        Camera cam;
        CameraDirector director;
        CityView city;

        float rollCharge;
        int chargePlayer = -1;
        readonly Vector3[] diceRest = new Vector3[2];
        readonly Quaternion[] diceRestRotation = { Quaternion.identity, Quaternion.identity };
        static readonly Vector3[] HoverSpin = { new Vector3(1f, 0.3f, 0.2f).normalized, new Vector3(-0.4f, 1f, 0.5f).normalized };

        /// <summary>A pop-up shown during playback (rent, tax, purchases). Banners are small and sit at the top.</summary>
        public sealed class Notice
        {
            public int Player = -1;
            public string Title;
            public string Body;
            public int Deed = -1;
            public bool Banner;
        }

        /// <summary>The latest event texts in the order they were shown, for the log panel (the last <see cref="LogLength"/>).</summary>
        public readonly List<string> Played = new List<string>();
        /// <summary>How many events have been shown in all, so the log panel can tell when a new one arrives.</summary>
        public int PlayedTotal { get; private set; }
        const int LogLength = 60;

        /// <summary>Events played only for show (the turn order throws), which the log already has.</summary>
        readonly HashSet<GameEvent> unlogged = new HashSet<GameEvent>();

        /// <summary>Plays an animation for an event without adding it to the log, e.g. a turn order throw.</summary>
        public void PlayUnlogged(GameEvent e)
        {
            unlogged.Add(e);
            Play(new[] { e });
        }

        void Log(GameEvent e)
        {
            if (unlogged.Remove(e)) return;
            Played.Add(e.ToString());
            if (Played.Count > LogLength) Played.RemoveAt(0);
            PlayedTotal++;
        }
        public bool Busy => running || queue.Count > 0;
        /// <summary>Animation speed multiplier (fast forward).</summary>
        public float Speed = 1f;
        public CardData ShownCard { get; private set; }
        public bool ShownCardIsChance { get; private set; }
        public Notice ShownNotice { get; private set; }
        /// <summary>Every player's token rendered side by side; see <see cref="TokenIconRect"/>.</summary>
        public RenderTexture TokenIcons { get; private set; }

        /// <summary>Texture coordinates of one player's picture inside <see cref="TokenIcons"/>.</summary>
        public Rect TokenIconRect(int player) => new Rect(player / (float)IconSlots, 0f, 1f / IconSlots, 1f);

        /// <summary>Texture coordinates of Mr. Monopoly's picture inside <see cref="TokenIcons"/>.</summary>
        public Rect PresenterIconRect => TokenIconRect(S.Players.Count);

        /// <summary>One picture per player plus Mr. Monopoly.</summary>
        int IconSlots => S.Players.Count + 1;

        public void Init(GameEngine gameEngine)
        {
            engine = gameEngine;
            root = new GameObject("Board").transform;
            kit = new ModelKit(root);

            houseMat = kit.Lit(new Color(0.10f, 0.62f, 0.25f), 0f, 0.5f);
            hotelMat = kit.Lit(new Color(0.85f, 0.12f, 0.12f), 0f, 0.5f);
            plateMat = kit.Lit(new Color(0.25f, 0.25f, 0.28f), 0f, 0.2f);
            ownerMats = new Material[PlayerColors.Length];
            for (int i = 0; i < ownerMats.Length; i++) ownerMats[i] = kit.Lit(PlayerColors[i], 0f, 0.5f);

            SetUpCameraAndLight();
            BuildBoard();
            city = gameObject.AddComponent<CityView>();
            city.Build(kit, D, root, () => Speed);
            arena = new Arena(kit, root, S.Players.Count, city.Library);
            BuildTokens();
            BuildDice();
            BuildTokenIcons();
            city.OwnerIcons = TokenIcons;
            city.OwnerIconRect = TokenIconRect;

            director = gameObject.AddComponent<CameraDirector>();
            director.Init(cam);

            foreach (var e in S.Log) Log(e);
            SyncAll();
            Sfx.Ambience(Sfx.CityAmbience);
            director.Tile(S.Player(S.CurrentPlayer).Position);
        }

        public void Teardown()
        {
            if (root != null) Destroy(root.gameObject);
            if (director != null) Destroy(director);
            if (city != null) Destroy(city);
            arena?.Dispose();
            if (TokenIcons != null) TokenIcons.Release();
            kit?.Dispose();
            Sfx.Ambience(null);
            Sfx.Loop(null);
        }

        /// <summary>
        /// Hold-to-roll feedback: while charge is above zero the dice float in the player's hand and shake harder
        /// as it fills. The next <see cref="EventType.DiceRolled"/> throws them from there.
        /// </summary>
        public void SetRollCharge(int player, float charge)
        {
            bool started = rollCharge <= 0.001f && charge > 0.001f;
            bool cancelled = rollCharge > 0.001f && charge <= 0.001f;
            rollCharge = charge;
            chargePlayer = player;
            if (running) return;
            if (started) Sfx.Loop(Sfx.DiceShake, 0.8f);
            else if (cancelled) Sfx.Loop(null);
            if (started) RaiseReach(player);
            else if (cancelled) ClearReach(false);
            if (started)
            {
                var travel = Travel(player);
                var inward = CameraDirector.Inward(travel);
                var token = tokens[player];
                if (InArena)
                    // In the colosseum: from the arena floor, looking up at the piece on its pedestal.
                    director.Shot(() => token.position + new Vector3(0.5f, 0.55f, -2.1f), () => token.position + Vector3.up * 0.35f, 0.5f, 0.3f);
                else director.Shot(() => token.position - inward * 1.1f - travel * 0.7f + Vector3.up * 1.0f,
                    () => HandSpot(player, 0) * 0.5f + HandSpot(player, 1) * 0.5f - Vector3.up * 0.3f, 0.5f, 0.3f);
            }
            else if (cancelled)
            {
                if (InArena) ArenaOverview();
                else director.Tile(shownPos[player]);
            }
        }

        Vector3 HandSpot(int player, int die)
        {
            var travel = Travel(player);
            var inward = CameraDirector.Inward(travel);
            return tokens[player].position + Vector3.up * 0.9f + inward * 0.35f + travel * (die == 0 ? -0.14f : 0.14f);
        }

        void Update()
        {
            AnimateReach();
            arena?.Animate(Time.time);
            if (running || tokens == null) return;
            float k = 1f - Mathf.Exp(-10f * Time.deltaTime);
            bool charging = rollCharge > 0.001f && chargePlayer >= 0;
            for (int d = 0; d < 2; d++)
            {
                if (charging)
                {
                    var target = HandSpot(chargePlayer, d) + Vector3.up * (0.25f * rollCharge) + Random.insideUnitSphere * (0.04f * rollCharge);
                    dice[d].position = Vector3.Lerp(dice[d].position, target, k);
                    dice[d].Rotate(HoverSpin[d], (180f + 900f * rollCharge) * Time.deltaTime, Space.World);
                }
                else
                {
                    dice[d].position = Vector3.Lerp(dice[d].position, diceRest[d], k);
                    dice[d].rotation = Quaternion.Slerp(dice[d].rotation, diceRestRotation[d], k);
                }
            }
        }

        /// <summary>The board camera (Explore City switches it off and flies the camera itself).</summary>
        public CameraDirector Director => director;

        /// <summary>
        /// The city flyover once turn order is settled (about 11 seconds, skippable): a swoop down past GO onto the
        /// boardwalk, low along the promenade with the skyline rising, round the jail corner over the rail yard, up
        /// over the park for the whole city, and round to the east, ending high over the board.
        /// </summary>
        public void Flyover(Action done)
        {
            // World positions: the board is 14 units across with GO at the south-east corner.
            var eyes = new[]
            {
                new Vector3(10f, 2.4f, -12.5f), new Vector3(3f, 0.9f, -9.2f), new Vector3(-6.5f, 1.6f, -8.6f),
                new Vector3(-10.5f, 3.6f, -1f), new Vector3(-6f, 6.5f, 10f), new Vector3(4f, 9f, 12f), new Vector3(11f, 9.5f, -2f),
            };
            var looks = new[]
            {
                new Vector3(4f, 0.6f, -6.5f), new Vector3(-0.5f, 1.4f, -2.5f), new Vector3(-2f, 1.6f, -1f),
                new Vector3(-1f, 1.2f, 0.5f), new Vector3(0f, 0.8f, 0f), new Vector3(0f, 0.4f, 0f), new Vector3(0f, 0.2f, 0f),
            };
            director.Cinematic(eyes, looks, 11f, done);
        }

        int funCamera;

        /// <summary>The ride-along camera on now (K cycles them), or null when the board camera is in charge.</summary>
        public string FunCameraName => funCamera > 0 ? CityView.FunCameraNames[funCamera - 1] : null;

        /// <summary>
        /// K: steps through the ride-along cameras (web-swinger, helicopter, car, blimp) and back to the board. The
        /// game's own shots wait meanwhile and pick up again when it ends.
        /// </summary>
        public void CycleFunCamera()
        {
            funCamera = (funCamera + 1) % (CityView.FunCameraNames.Length + 1);
            if (funCamera == 0)
            {
                director.EndFollow();
                return;
            }
            int index = funCamera - 1;
            director.Follow((out Vector3 eye, out Vector3 look) => city.FunCamera(index, out eye, out look));
        }

        /// <summary>Cuts the flyover short; its callback still runs.</summary>
        public void SkipFlyover() => director.SkipCinematic();

        /// <summary>Redraws every lot from the state with the usual animations (Explore City's development preview).</summary>
        public void ShowDeeds() => RefreshDeeds(true);

        /// <summary>Moves the camera to a tile and its city lot (property management), unless an animation is running.</summary>
        public void FocusTile(int index)
        {
            if (!Busy) director.Tile(index);
        }

        /// <summary>Toggles between the whole-board view and the current player's tile.</summary>
        public void ToggleOverview()
        {
            overview = !overview;
            var p = S.Player(S.CurrentPlayer);
            if (overview) director.Overview(BoardLayout.Side(p.Position));
            else director.Tile(p.Position);
        }

        bool overview;

        // ---- playback ----

        public void Play(IEnumerable<GameEvent> events)
        {
            foreach (var e in events) queue.Enqueue(e);
            if (running) return;
            running = true;
            runner = StartCoroutine(Run());
        }

        /// <summary>Drops every pending animation and shows the current state.</summary>
        public void SkipAll()
        {
            if (runner != null) StopCoroutine(runner);
            runner = null;
            running = false;
            while (queue.Count > 0) Log(queue.Dequeue());
            ShownCard = null;
            ShownNotice = null;
            ClearReach(true);
            SyncAll();
            if (S.Phase == TurnPhase.GameOver) director.Overview(0);
            else director.Tile(S.Player(S.CurrentPlayer).Position);
        }

        /// <summary>Closes the card or notice on screen.</summary>
        public void Dismiss() => dismissed = true;

        IEnumerator Run()
        {
            while (queue.Count > 0)
            {
                var e = queue.Dequeue();
                Log(e);
                yield return PlayEvent(e);
            }
            SyncAll();
            running = false;
            runner = null;
        }

        /// <summary>
        /// Raised as money-moving events play: (payer, payee, amount), with -1 for the Bank. The interface uses it to
        /// fly bills between player cards and tick the cash counters at the moment the money changes hands.
        /// </summary>
        public event Action<int, int, int> MoneyMoved;

        void NotifyMoney(GameEvent e)
        {
            int from, to;
            switch (e.Type)
            {
                case EventType.PaidMoney: from = e.Player; to = e.Other; break;
                case EventType.ReceivedMoney: from = e.Other; to = e.Player; break;
                case EventType.PassedGo:
                case EventType.FreeParkingPayout:
                case EventType.BuildingSold:
                case EventType.Mortgaged: from = -1; to = e.Player; break;
                case EventType.BoughtDeed:
                case EventType.AuctionWon:
                case EventType.BuildingBuilt:
                case EventType.Unmortgaged:
                case EventType.MortgageTransferResolved: from = e.Player; to = -1; break;
                default: return;
            }
            if (e.Amount <= 0) return;
            MoneyMoved?.Invoke(from, to, e.Amount);
            Sfx.Play(Sfx.Cash, 0.7f);
        }

        /// <summary>Where a player's token stands right now (for screen-space markers like the turn order pins).</summary>
        public Vector3 TokenPosition(int player) => tokens[player].position;

        IEnumerator PlayEvent(GameEvent e)
        {
            NotifyMoney(e);
            switch (e.Type)
            {
                case EventType.TurnStarted:
                    ClearReach(false);
                    overview = false;
                    director.Tile(shownPos[e.Player]);
                    yield return Wait(0.7f);
                    break;
                case EventType.DiceRolled:
                    yield return ThrowDice(e.Player, e.Dice);
                    NarrowReach(e.Player);
                    yield return Wait(0.5f);
                    break;
                case EventType.Moved:
                    yield return Walk(e.Player, e.Amount, e.DeedIndex);
                    ClearReach(false);
                    director.Tile(e.DeedIndex);
                    yield return Wait(0.6f);
                    break;
                case EventType.AuctionStarted:
                    director.Overview(BoardLayout.Side(e.DeedIndex));
                    break;
                case EventType.GameOver:
                    if (e.Player >= 0)
                    {
                        director.Tile(shownPos[e.Player]);
                        StartCoroutine(Celebrate(e.Player));
                    }
                    else director.Overview(0);
                    break;
                case EventType.SentToJail:
                    ClearReach(false);
                    director.Tile(D.Rules.JailIndex);
                    shownPos[e.Player] = D.Rules.JailIndex;
                    yield return Hop(tokens[e.Player], Spot(e.Player, D.Rules.JailIndex, true), 0.7f, 1.4f);
                    Sfx.Play(Sfx.JailCage);
                    city.SetJailOccupied(true);
                    yield return DropCage(e.Player);
                    yield return Wait(0.4f);
                    break;
                case EventType.LeftJail:
                    yield return LiftCage(e.Player);
                    yield return Hop(tokens[e.Player], Spot(e.Player, D.Rules.JailIndex, false), 0.35f, 0.3f);
                    break;
                case EventType.CardDrawn:
                    Sfx.Play(Sfx.CardDraw);
                    yield return ShowCard(e.CardId);
                    break;
                case EventType.PaidMoney:
                {
                    int pos = shownPos[e.Player];
                    if (e.Other >= 0 && D.IsOwnable(pos) && S.Deed(pos).Owner == e.Other)
                        yield return ShowNotice(new Notice { Player = e.Player, Title = "Rent", Deed = pos, Body = $"Paid ${e.Amount} to {S.Player(e.Other).Name}" }, 2.4f);
                    else if (e.Other < 0 && D.Space(pos).Type == SpaceType.Tax)
                        yield return ShowNotice(new Notice { Player = e.Player, Title = D.Space(pos).Name, Body = $"Paid ${e.Amount} to the Bank" }, 2f);
                    break;
                }
                case EventType.BoughtDeed:
                    // No dialog over it: the camera closes in on the lot to watch the crate drop and the building go up,
                    // then a small banner confirms the purchase.
                    Sfx.Play(Sfx.Buy);
                    yield return WatchLot(e.DeedIndex);
                    yield return ShowNotice(new Notice { Player = e.Player, Banner = true, Title = "Purchased!", Body = $"{D.Space(e.DeedIndex).Name} for ${e.Amount}" }, 1.4f);
                    director.Tile(e.DeedIndex);
                    break;
                case EventType.AuctionWon:
                    RefreshDeeds(true);
                    yield return ShowNotice(new Notice { Player = e.Player, Title = "Sold at auction!", Deed = e.DeedIndex, Body = $"{S.Player(e.Player).Name} wins it for ${e.Amount}" }, 2f);
                    break;
                case EventType.AuctionNoSale:
                    yield return ShowNotice(new Notice { Title = "No sale", Deed = e.DeedIndex, Body = "Nobody bid. It stays with the Bank." }, 1.6f);
                    break;
                case EventType.PassedGo:
                case EventType.FreeParkingPayout:
                    yield return ShowNotice(new Notice { Player = e.Player, Banner = true, Title = $"Collect ${e.Amount}", Body = e.Type == EventType.PassedGo ? "Salary from GO" : "Free Parking" }, 1.2f);
                    break;
                case EventType.BuildingBuilt:
                case EventType.BuildingSold:
                    Sfx.Play(e.Type == EventType.BuildingBuilt ? Sfx.Build : Sfx.Sell);
                    RefreshDeeds(true);
                    yield return Wait(0.3f);
                    break;
                case EventType.Mortgaged:
                case EventType.Unmortgaged:
                case EventType.MortgageTransferResolved:
                case EventType.TradeAccepted:
                    RefreshDeeds(true);
                    yield return Wait(0.3f);
                    break;
                case EventType.Bankrupt:
                    tokens[e.Player].gameObject.SetActive(false);
                    RefreshDeeds(true);
                    yield return ShowNotice(new Notice { Player = e.Player, Title = "Bankrupt!", Body = e.Text }, 2.5f);
                    break;
            }
        }

        IEnumerator Animate(float duration, Action<float> step)
        {
            float t = 0f;
            while (t < 1f)
            {
                t = Mathf.Min(1f, t + Time.deltaTime * Speed / duration);
                step(t);
                yield return null;
            }
        }

        IEnumerator Wait(float seconds) => Animate(seconds, _ => { });

        /// <summary>
        /// A close 3/4 shot of a deed's city lot while its buildings change (the purchase crate and build-up),
        /// holding until the city's transitions finish (capped, in case one is cut short).
        /// </summary>
        IEnumerator WatchLot(int index)
        {
            var center = city.LotCenter(index);
            if (center.HasValue)
            {
                var travel = BoardLayout.TravelDirection(index);
                var inward = CameraDirector.Inward(travel);
                var look = center.Value + Vector3.up * 0.35f;
                var eye = look - inward * 2.4f - travel * 1.1f + Vector3.up * 2.0f;
                director.Shot(eye, look, 0.5f, 0.35f);
                yield return Wait(0.6f);
            }
            RefreshDeeds(true);
            yield return null;
            for (float t = 0f; city.Transitions > 0 && t < 6f; t += Time.deltaTime * Speed) yield return null;
            yield return Wait(0.4f);
        }

        IEnumerator ShowCard(string id)
        {
            ShownCard = D.Card(id);
            ShownCardIsChance = D.DeckOf(id) == DeckType.Chance;
            yield return WaitForDismiss(4f);
            ShownCard = null;
        }

        IEnumerator ShowNotice(Notice notice, float seconds)
        {
            ShownNotice = notice;
            yield return WaitForDismiss(seconds);
            ShownNotice = null;
        }

        /// <summary>Waits until the player clicks OK or the time runs out (sped up by fast forward).</summary>
        IEnumerator WaitForDismiss(float seconds)
        {
            dismissed = false;
            for (float t = 0f; !dismissed && t < seconds; t += Time.deltaTime * Speed) yield return null;
        }

        // ---- tokens ----

        Vector3 Spot(int player, int index, bool inJail) =>
            InArena ? Arena.Pedestal(player, S.Players.Count) : BoardLayout.TokenSpot(index, player, inJail);

        IEnumerator Walk(int player, int steps, int target)
        {
            var token = tokens[player];
            int n = Mathf.Abs(steps), dir = steps >= 0 ? 1 : -1;
            var firstHeading = BoardLayout.TravelDirection(shownPos[player]) * dir;
            director.Chase(token, firstHeading);
            yield return Wait(0.25f);

            // Long moves step a little quicker so a 12 never drags.
            float stepTime = Mathf.Lerp(0.46f, 0.34f, Mathf.Clamp01((n - 1) / 11f));
            for (int k = 0; k < n; k++)
            {
                int next = (shownPos[player] + dir + GameData.BoardSize) % GameData.BoardSize;
                var to = Spot(player, next, false);
                director.SetHeading(to - token.position);
                yield return Hop(token, to, stepTime, 0.2f);
                Sfx.Play(Sfx.TokenStep, 0.6f, 0.08f);
                shownPos[player] = next;
            }
            Sfx.Play(Sfx.TokenLand, 0.8f);
            if (shownPos[player] != target)
            {
                director.Tile(target);
                yield return Hop(token, Spot(player, target, false), 0.6f, 0.8f);
                shownPos[player] = target;
            }
        }

        /// <summary>The winner's piece jumps and spins on its space for as long as the board is up.</summary>
        IEnumerator Celebrate(int player)
        {
            var token = tokens[player];
            for (float t = 0f; token != null; t += Time.deltaTime)
            {
                var rest = Spot(player, shownPos[player], S.Players[player].InJail);
                float k = Mathf.Repeat(t, 1.4f) / 1.4f;
                // Half the cycle in the air with a full turn, half resting.
                float air = Mathf.Clamp01(k * 2f);
                token.SetPositionAndRotation(rest + Vector3.up * (4f * 0.45f * air * (1f - air)), Quaternion.Euler(0f, Ease.OutBack(air) * 360f, 0f));
                yield return null;
            }
        }

        IEnumerator Hop(Transform token, Vector3 to, float duration, float height)
        {
            var from = token.position;
            var flat = to - from;
            flat.y = 0f;
            var tiltAxis = flat.sqrMagnitude > 1e-6f ? Vector3.Cross(Vector3.up, flat.normalized) : Vector3.right;
            yield return Animate(duration, t =>
            {
                token.position = Vector3.Lerp(from, to, t) + Vector3.up * (4f * height * t * (1f - t));
                token.rotation = Quaternion.AngleAxis(Mathf.Sin(t * Mathf.PI) * 12f, tiltAxis);
            });
            token.rotation = Quaternion.identity;
        }

        // ---- dice ----

        static Vector3 FaceNormal(int value)
        {
            switch (value)
            {
                case 1: return Vector3.up;
                case 6: return Vector3.down;
                case 2: return Vector3.right;
                case 5: return Vector3.left;
                case 3: return Vector3.forward;
                default: return Vector3.back;
            }
        }

        IEnumerator ThrowDice(int player, int[] values)
        {
            // Thrown from the player's token into the board's middle, which is clear of tokens.
            var travel = Travel(player);
            var inward = CameraDirector.Inward(travel);
            var hand = tokens[player].position;
            Vector3 land;
            if (InArena)
            {
                // Into the middle of the colosseum floor, watched from the south side of the arena.
                land = Arena.DiceLanding + Vector3.up * (DieSize / 2f);
                director.Shot(() => land + new Vector3(0f, 1.4f, -2.5f), () => (dice[0].position + dice[1].position) / 2f, 0.45f, 0.12f);
            }
            else
            {
                // Lands on the city's boulevard just inside the property row, level with the player.
                float street = BoardLayout.InnerHalfWorld - CityView.StreetDepth;
                float lateral = Mathf.Clamp(Vector3.Dot(hand, travel), -street + 0.4f, street - 0.4f);
                land = travel * lateral - inward * street + Vector3.up * (DieSize / 2f + 0.06f);
                director.Shot(() => land - inward * 1.8f - travel * 0.7f + Vector3.up * 2.2f,
                    () => (dice[0].position + dice[1].position) / 2f, 0.45f, 0.12f);
            }

            var from = new Vector3[2];
            var to = new Vector3[2];
            var startRot = new Quaternion[2];
            var endRot = new Quaternion[2];
            var spinAxis = new Vector3[2];
            for (int d = 0; d < 2; d++)
            {
                float sideOffset = d == 0 ? -1f : 1f;
                // Thrown from the hand when hold-to-roll lifted the dice there, otherwise from above the token.
                bool inHand = Vector3.Distance(dice[d].position, HandSpot(player, d)) < 0.8f;
                from[d] = inHand ? dice[d].position : HandSpot(player, d) + Vector3.up * 0.3f;
                to[d] = land + travel * (sideOffset * 0.3f) + inward * Random.Range(-0.06f, 0.06f);
                endRot[d] = Quaternion.AngleAxis(Random.Range(0f, 360f), Vector3.up) * Quaternion.FromToRotation(FaceNormal(values[d]), Vector3.up);
                startRot[d] = inHand ? dice[d].rotation : Random.rotation;
                diceRest[d] = to[d];
                diceRestRotation[d] = endRot[d];
                spinAxis[d] = Random.onUnitSphere;
                dice[d].gameObject.SetActive(true);
            }
            Sfx.Loop(null);
            Sfx.Play(Sfx.DiceThrow);

            // Like a real throw: tossed down out of the hand, three bounces that lose height, then a short roll into
            // place. Each segment covers part of the way along the ground; the tumble slows down as it goes.
            // (share of the way, bounce height, seconds) per segment; the toss has no bounce of its own.
            var hops = new[] { (0.45f, 0f, 0.4f), (0.30f, 0.34f, 0.27f), (0.16f, 0.13f, 0.18f), (0.09f, 0.03f, 0.12f) };
            const float rollTime = 0.22f;
            float covered = 0f;
            var tumble = new float[2];
            var spinRate = new float[2];
            for (int d = 0; d < 2; d++) spinRate[d] = Random.Range(900f, 1300f);
            var segmentStart = (Vector3[])from.Clone();
            // Pieces the dice run into fall over, and stand back up once the dice settle.
            var knocked = new List<Knock>();
            var previous = (Vector3[])from.Clone();

            foreach (var (share, height, time) in hops)
            {
                float a = covered, b = covered + share;
                // The first arc starts at hand height; later ones start on the ground.
                var starts = (Vector3[])segmentStart.Clone();
                yield return Animate(time, t =>
                {
                    for (int d = 0; d < 2; d++)
                    {
                        var ground = Vector3.Lerp(from[d], to[d], Mathf.Lerp(a, b, t));
                        ground.y = to[d].y;
                        // The toss drops fast out of the hand (low enough to bowl over pieces nearby); bounces arc.
                        float lift = a > 0f
                            ? Mathf.Lerp(starts[d].y - to[d].y, 0f, t) + 4f * height * t * (1f - t)
                            : (starts[d].y - to[d].y) * (1f - t) * (1f - t);
                        dice[d].position = ground + Vector3.up * Mathf.Max(0f, lift);
                        tumble[d] += spinRate[d] * Time.deltaTime * Speed;
                        dice[d].rotation = Quaternion.AngleAxis(tumble[d], spinAxis[d]) * startRot[d];
                    }
                    KnockTokens(knocked, previous);
                });
                covered = b;
                for (int d = 0; d < 2; d++)
                {
                    segmentStart[d] = dice[d].position;
                    spinRate[d] *= 0.55f;
                }
                Sfx.Play(Sfx.DiceBounce, Mathf.Clamp01(height * 1.3f + 0.2f), 0.12f);
            }

            // Roll the last bit and tip over onto the rolled face.
            var rollFrom = new[] { dice[0].rotation, dice[1].rotation };
            var slideFrom = new[] { dice[0].position, dice[1].position };
            yield return Animate(rollTime, t =>
            {
                float e = Mathf.SmoothStep(0f, 1f, t);
                for (int d = 0; d < 2; d++)
                {
                    dice[d].position = Vector3.Lerp(slideFrom[d], to[d], e);
                    dice[d].rotation = Quaternion.Slerp(rollFrom[d], endRot[d], e);
                }
                KnockTokens(knocked, previous);
            });
            for (int d = 0; d < 2; d++)
            {
                dice[d].position = to[d];
                dice[d].rotation = endRot[d];
            }
            if (values[0] == values[1]) Sfx.Play(Sfx.Doubles);
            if (knocked.Count > 0) yield return StandBackUp(knocked, previous);
        }

        /// <summary>A piece the dice bowled over: where it stood, which way it falls, and how far it has fallen (0 to 1).</summary>
        sealed class Knock
        {
            public Transform Token;
            public Vector3 Position, Direction;
            public Quaternion Rotation;
            public float Fall;
        }

        /// <summary>
        /// Knocks over any standing piece a die touches (a tumbling die reaches out to its corners, about 0.87 of its
        /// size from the center), tipping it the way the die was moving, and advances the falls already under way.
        /// Jailed pieces are safe in their cages.
        /// </summary>
        void KnockTokens(List<Knock> knocked, Vector3[] previous)
        {
            const float reach = DieSize * 0.87f;
            for (int d = 0; d < 2; d++)
            {
                var die = dice[d].position;
                var motion = die - previous[d];
                motion.y = 0f;
                previous[d] = die;
                for (int i = 0; i < tokens.Length; i++)
                {
                    var token = tokens[i];
                    if (!token.gameObject.activeSelf || cages.ContainsKey(i) || knocked.Exists(k => k.Token == token)) continue;
                    var offset = token.position - die;
                    offset.y = 0f;
                    if (offset.magnitude > reach + 0.14f || die.y - reach > token.position.y + TokenSize) continue;
                    var direction = motion.sqrMagnitude > 1e-8f ? motion.normalized : offset.sqrMagnitude > 1e-8f ? offset.normalized : Vector3.forward;
                    knocked.Add(new Knock { Token = token, Position = token.position, Rotation = token.rotation, Direction = direction });
                    Sfx.Play(Sfx.TokenLand, 0.7f, 0.15f);
                }
            }
            foreach (var k in knocked)
            {
                if (k.Fall >= 1f) continue;
                k.Fall = Mathf.Min(1f, k.Fall + Time.deltaTime * Speed / 0.3f);
                // Falls fast like it's hit, with a little skid; the puck edge lifts the base as it tips.
                float e = 1f - (1f - k.Fall) * (1f - k.Fall);
                float angle = 84f * e;
                var lift = Vector3.up * (0.18f * Mathf.Sin(angle * Mathf.Deg2Rad));
                k.Token.SetPositionAndRotation(k.Position + k.Direction * (0.16f * e) + lift,
                    Quaternion.AngleAxis(angle, Vector3.Cross(Vector3.up, k.Direction)) * k.Rotation);
            }
        }

        /// <summary>Once the dice settle, the fallen pieces finish falling, then hop back up onto the spots they stood on.</summary>
        IEnumerator StandBackUp(List<Knock> knocked, Vector3[] previous)
        {
            yield return Animate(0.45f, _ => KnockTokens(knocked, previous));
            var fallen = knocked.Select(k => (k.Token.position, k.Token.rotation)).ToList();
            yield return Animate(0.45f, t =>
            {
                float s = Mathf.SmoothStep(0f, 1f, t);
                for (int n = 0; n < knocked.Count; n++)
                {
                    var k = knocked[n];
                    k.Token.SetPositionAndRotation(Vector3.Lerp(fallen[n].position, k.Position, s) + Vector3.up * (4f * 0.25f * t * (1f - t)),
                        Quaternion.Slerp(fallen[n].rotation, k.Rotation, s));
                }
            });
            foreach (var k in knocked) k.Token.SetPositionAndRotation(k.Position, k.Rotation);
            Sfx.Play(Sfx.TokenLand, 0.6f);
        }

        // ---- deeds ----

        void SyncAll()
        {
            for (int i = 0; i < S.Players.Count; i++)
            {
                var p = S.Players[i];
                shownPos[i] = p.Position;
                tokens[i].gameObject.SetActive(!p.Bankrupt);
                tokens[i].SetPositionAndRotation(Spot(i, p.Position, p.InJail), Quaternion.identity);

                bool caged = p.InJail && !p.Bankrupt;
                cages.TryGetValue(i, out var cage);
                if (caged && cage == null) cages[i] = MakeCage(Spot(i, D.Rules.JailIndex, true));
                else if (!caged && cage != null)
                {
                    Destroy(cage.gameObject);
                    cages.Remove(i);
                }
                else if (caged)
                {
                    cage.position = Spot(i, D.Rules.JailIndex, true);
                    cage.localScale = Vector3.one;
                }
            }
            city.SetJailOccupied(cages.Count > 0);
            RefreshDeeds(false);
        }

        // ---- jail ----

        /// <summary>A barred cage that fits over a token in the jail cell: posts, bars, frame, top plate and a padlock.</summary>
        Transform MakeCage(Vector3 at)
        {
            const float size = 0.44f, height = 0.7f;
            var iron = kit.Lit(new Color(0.22f, 0.22f, 0.25f), 0.8f, 0.5f);
            var cage = new GameObject("Jail Cage").transform;
            cage.SetParent(root, false);
            cage.SetPositionAndRotation(at, Quaternion.identity);

            void Bar(Vector3 basePosition, float diameter) => kit.Cylinder(cage, iron, basePosition, diameter, height);
            float half = size / 2f;
            for (int side = 0; side < 4; side++)
            {
                var along = Quaternion.Euler(0f, side * 90f, 0f) * Vector3.right;
                var outward = Quaternion.Euler(0f, side * 90f, 0f) * Vector3.back;
                Bar(outward * half + along * half, 0.03f);
                for (int n = 1; n <= 3; n++) Bar(outward * half + along * (half - n * size / 4f), 0.014f);
                foreach (float y in new[] { 0.012f, height * 0.5f })
                {
                    var rail = kit.Primitive(PrimitiveType.Cube, iron, cage);
                    rail.transform.localPosition = outward * half + Vector3.up * y;
                    rail.transform.localScale = side % 2 == 0 ? new Vector3(size, 0.02f, 0.02f) : new Vector3(0.02f, 0.02f, size);
                }
            }
            var plate = kit.Primitive(PrimitiveType.Cube, iron, cage);
            plate.transform.localPosition = Vector3.up * height;
            plate.transform.localScale = new Vector3(size + 0.04f, 0.035f, size + 0.04f);
            var padlock = kit.Primitive(PrimitiveType.Cube, kit.Lit(new Color(0.95f, 0.78f, 0.30f), 0.8f, 0.6f), cage);
            padlock.transform.localPosition = new Vector3(0f, height * 0.35f, -half - 0.02f);
            padlock.transform.localScale = new Vector3(0.06f, 0.07f, 0.025f);
            return cage;
        }

        /// <summary>The cage falls from above onto the jailed token and lands with a bounce.</summary>
        IEnumerator DropCage(int player)
        {
            if (cages.TryGetValue(player, out var existing) && existing != null) Destroy(existing.gameObject);
            var target = Spot(player, D.Rules.JailIndex, true);
            var cage = MakeCage(target + Vector3.up * 3f);
            cages[player] = cage;
            yield return Animate(0.45f, t => cage.position = target + Vector3.up * (3f * (1f - t * t)));
            yield return Animate(0.25f, t =>
            {
                float squash = Mathf.Sin(t * Mathf.PI) * 0.18f;
                cage.localScale = new Vector3(1f + squash, 1f - squash, 1f + squash);
                cage.position = target + Vector3.up * (Mathf.Sin(t * Mathf.PI) * 0.06f);
            });
            cage.localScale = Vector3.one;
            cage.position = target;
        }

        /// <summary>The cage lifts off and vanishes before the token steps out.</summary>
        IEnumerator LiftCage(int player)
        {
            if (!cages.TryGetValue(player, out var cage) || cage == null) yield break;
            var from = cage.position;
            yield return Animate(0.4f, t => cage.position = from + Vector3.up * (2.5f * t * t));
            // Removed only now, so a skip mid-lift lets SyncAll clean it up.
            cages.Remove(player);
            Destroy(cage.gameObject);
            city.SetJailOccupied(cages.Count > 0);
        }

        void RefreshDeeds(bool animate)
        {
            foreach (var d in S.Deeds)
            {
                int i = d.Index;

                ownerStrips.TryGetValue(i, out var strip);
                if (d.Owner >= 0)
                {
                    if (strip == null)
                    {
                        strip = kit.Primitive(PrimitiveType.Cube, ownerMats[d.Owner], root);
                        strip.name = "Owner " + D.Space(i).Name;
                        strip.transform.SetPositionAndRotation(BoardLayout.OwnerStripCenter(i) + Vector3.up * 0.006f, BoardLayout.TileRotation(i));
                        strip.transform.localScale = new Vector3(BoardLayout.TileWidthWorld * 0.8f, 0.012f, 0.07f * BoardLayout.Scale);
                        ownerStrips[i] = strip;
                    }
                    strip.GetComponent<Renderer>().sharedMaterial = ownerMats[d.Owner];
                }
                else if (strip != null)
                {
                    Destroy(strip);
                    ownerStrips.Remove(i);
                }

                plates.TryGetValue(i, out var plate);
                if (d.Mortgaged && plate == null)
                {
                    plate = kit.Primitive(PrimitiveType.Cube, plateMat, root);
                    plate.name = "Mortgaged " + D.Space(i).Name;
                    plate.transform.SetPositionAndRotation(BoardLayout.ColorBarCenter(i) + Vector3.up * 0.008f, BoardLayout.TileRotation(i));
                    plate.transform.localScale = new Vector3(BoardLayout.TileWidthWorld * 0.92f, 0.016f, BoardLayout.ColorBarDepthWorld * 1.1f);
                    plates[i] = plate;
                }
                else if (!d.Mortgaged && plate != null)
                {
                    Destroy(plate);
                    plates.Remove(i);
                }

                shownBuildings.TryGetValue(i, out int had);
                if (had != d.Buildings)
                {
                    RebuildBuildings(i, had, d.Buildings, animate);
                    shownBuildings[i] = d.Buildings;
                }
            }
            if (city != null) city.Refresh(S, animate);
        }

        void RebuildBuildings(int index, int had, int now, bool animate)
        {
            if (buildings.TryGetValue(index, out var old))
                foreach (var g in old)
                    if (g != null) Destroy(g);
            var list = new List<GameObject>();
            buildings[index] = list;

            bool hotel = now == 5;
            int count = hotel ? 1 : now;
            for (int n = 0; n < count; n++)
            {
                var b = hotel ? MakeBuilding("Hotel", 0.26f * BoardLayout.Scale, hotelMat) : MakeBuilding("House", 0.15f * BoardLayout.Scale, houseMat);
                b.transform.SetParent(root, true);
                var target = BoardLayout.BuildingSpot(index, n, count);
                b.transform.SetPositionAndRotation(target, BoardLayout.TileRotation(index));
                list.Add(b);
                if (animate && (hotel || n >= had)) StartCoroutine(Drop(b.transform, target, (n - (hotel ? 0 : had)) * 0.08f));
            }
        }

        GameObject MakeBuilding(string part, float size, Material material)
        {
            var b = kit.Part(part, size, material);
            if (b != null) return b;
            b = new GameObject(part);
            var cube = kit.Primitive(PrimitiveType.Cube, material, b.transform);
            cube.transform.localScale = new Vector3(size, size * 0.8f, size * 0.7f);
            cube.transform.localPosition = new Vector3(0f, size * 0.4f, 0f);
            return b;
        }

        IEnumerator Drop(Transform t, Vector3 target, float delay)
        {
            var scale = t.localScale;
            t.position = target + Vector3.up * 1.2f;
            yield return Wait(Mathf.Max(0.01f, delay));
            yield return Animate(0.3f, k =>
            {
                if (t != null) t.position = target + Vector3.up * (1.2f * (1f - k * k));
            });
            yield return Animate(0.18f, k =>
            {
                if (t == null) return;
                float squash = Mathf.Sin(k * Mathf.PI) * 0.25f;
                t.localScale = new Vector3(scale.x * (1f + squash), scale.y * (1f - squash), scale.z * (1f + squash));
            });
            if (t != null) t.localScale = scale;
        }

        // ---- scene building ----

        void SetUpCameraAndLight()
        {
            cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = go.AddComponent<Camera>();
            }
            cam.fieldOfView = 50f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 400f;

            // The day sky (Resources/Environment/Sky.mat, made by Editor/SkyboxSetup from the HDRI) lights the scene
            // and surrounds the table; without it, a dark warm backdrop with fog and a pendant lamp.
            var sky = Resources.Load<Material>("Environment/Sky");
            bool daylight = sky != null;
            if (daylight)
            {
                cam.clearFlags = CameraClearFlags.Skybox;
                RenderSettings.skybox = sky;
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Skybox;
                RenderSettings.ambientIntensity = 1.1f;
                // Aerial haze in the sky's horizon color: the skyline ring and the hills fade into it, the board stays crisp.
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.Linear;
                RenderSettings.fogColor = new Color(0.74f, 0.83f, 0.93f);
                RenderSettings.fogStartDistance = 18f;
                RenderSettings.fogEndDistance = 105f;
                DynamicGI.UpdateEnvironment();
                CaptureSkyReflections();
            }
            else
            {
                var backdrop = new Color(0.045f, 0.035f, 0.03f);
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = backdrop;
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.Linear;
                RenderSettings.fogColor = backdrop;
                RenderSettings.fogStartDistance = 22f;
                RenderSettings.fogEndDistance = 42f;
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(0.32f, 0.28f, 0.24f);
            }

            // Soft key light (casts the shadows); indoors a pendant lamp also pools light on the board.
            Light sun = null;
            foreach (var l in FindObjectsByType<Light>())
                if (l.type == LightType.Directional) { sun = l; break; }
            if (sun == null)
            {
                sun = new GameObject("Sun").AddComponent<Light>();
                sun.type = LightType.Directional;
            }
            sun.transform.rotation = Quaternion.Euler(60f, -35f, 0f);
            sun.shadows = LightShadows.Soft;
            if (daylight)
            {
                // A clear afternoon: a warm sun from the south-west, a little lower for longer, softer shadows.
                sun.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
                sun.color = new Color(1f, 0.95f, 0.86f);
                sun.intensity = 1.3f;
                sun.shadowStrength = 0.6f;
                return;
            }
            sun.color = new Color(1f, 0.9f, 0.78f);
            sun.intensity = 0.55f;
            sun.shadowStrength = 0.6f;

            var pendant = new GameObject("Pendant Lamp").AddComponent<Light>();
            pendant.transform.SetParent(root, false);
            pendant.transform.SetPositionAndRotation(new Vector3(0f, 12f, 0f), Quaternion.Euler(90f, 0f, 0f));
            pendant.type = LightType.Spot;
            pendant.spotAngle = 80f;
            pendant.innerSpotAngle = 45f;
            pendant.range = 30f;
            pendant.intensity = 110f;
            pendant.color = new Color(1f, 0.85f, 0.65f);
        }

        /// <summary>
        /// A reflection probe that sees only the sky, rendered once, so the metal tokens and dice reflect the park.
        /// </summary>
        void CaptureSkyReflections()
        {
            var probe = new GameObject("Sky Reflections").AddComponent<ReflectionProbe>();
            probe.transform.SetParent(root, false);
            probe.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime;
            probe.refreshMode = UnityEngine.Rendering.ReflectionProbeRefreshMode.ViaScripting;
            probe.timeSlicingMode = UnityEngine.Rendering.ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            probe.cullingMask = 0;
            probe.size = new Vector3(200f, 200f, 200f);
            probe.resolution = 256;
            probe.RenderProbe();
        }

        void BuildBoard()
        {
            // BoardLayout is measured on this image; other board textures have different tile geometry.
            var texture = Resources.Load<Texture2D>("Art/MonopolySet/Monopoly Board US");
            if (texture == null) Debug.LogWarning("Board texture not found in Resources/Art/MonopolySet.");

            var top = kit.Primitive(PrimitiveType.Quad, kit.Lit(Color.white, 0f, 0.25f, texture), root);
            top.name = "Board Top";
            top.transform.SetPositionAndRotation(new Vector3(0f, 0.001f, 0f), Quaternion.Euler(90f, 0f, 0f));
            top.transform.localScale = new Vector3(BoardLayout.BoardSize, BoardLayout.BoardSize, 1f);

            var body = kit.Primitive(PrimitiveType.Cube, kit.Lit(new Color(0.92f, 0.92f, 0.86f), 0f, 0.3f), root);
            body.name = "Board Body";
            body.transform.position = new Vector3(0f, -0.1f, 0f);
            body.transform.localScale = new Vector3(BoardLayout.BoardSize + 0.1f, 0.2f, BoardLayout.BoardSize + 0.1f);
            // No table: the board sits in its own miniature world (CityView.World), its edge just above the promenade.
        }

        void BuildTokens()
        {
            int count = S.Players.Count;
            tokens = new Transform[count];
            shownPos = new int[count];
            for (int i = 0; i < count; i++)
            {
                var p = S.Players[i];
                var model = MakeTokenModel(i, TokenSize);
                var holder = new GameObject(p.Name).transform;
                holder.SetParent(root, false);
                var puck = kit.Primitive(PrimitiveType.Cylinder, ownerMats[i], holder);
                puck.transform.localScale = new Vector3(0.36f, 0.012f, 0.36f);
                puck.transform.localPosition = new Vector3(0f, 0.012f, 0f);
                model.transform.SetParent(holder, false);
                model.transform.localPosition = new Vector3(0f, 0.024f, 0f);
                tokens[i] = holder;
            }
        }

        GameObject MakeTokenModel(int player, float size) => TokenStudio.Make(kit, S.Players[player].Token, PlayerColors[player], size);

        /// <summary>
        /// Renders each player's token, plus Mr. Monopoly for the dialogs, once into <see cref="TokenIcons"/> for the
        /// interface, in a studio far below the table so the main camera never sees it.
        /// </summary>
        void BuildTokenIcons()
        {
            var studio = new GameObject("Token Studio").transform;
            studio.SetParent(root, false);
            studio.position = new Vector3(0f, -60f, 0f);
            var slots = new List<(GameObject, float)>();
            for (int i = 0; i < S.Players.Count; i++) slots.Add((MakeTokenModel(i, 0.8f), 30f));
            slots.Add((kit.Model(TokenStudio.GuyModel, 0.9f, TokenStudio.GuyMaterial(kit)), 200f));
            TokenIcons = TokenStudio.Render(this, studio, slots);
        }

        void BuildDice()
        {
            var dieMat = kit.Lit(new Color(0.97f, 0.97f, 0.95f), 0f, 0.7f);
            var pipMat = kit.Lit(new Color(0.08f, 0.08f, 0.10f), 0f, 0.5f);
            for (int d = 0; d < 2; d++)
            {
                var die = new GameObject("Die " + (d + 1)).transform;
                die.SetParent(root, false);
                kit.Primitive(PrimitiveType.Cube, dieMat, die);
                for (int v = 1; v <= 6; v++)
                {
                    var n = FaceNormal(v);
                    var t1 = Vector3.Cross(n, Mathf.Abs(n.y) > 0.5f ? Vector3.forward : Vector3.up).normalized;
                    var t2 = Vector3.Cross(n, t1);
                    foreach (var uv in Pips[v])
                    {
                        var pip = kit.Primitive(PrimitiveType.Sphere, pipMat, die);
                        pip.transform.localPosition = n * 0.5f + (t1 * uv.x + t2 * uv.y) * 0.27f;
                        pip.transform.localRotation = Quaternion.LookRotation(n);
                        pip.transform.localScale = new Vector3(0.18f, 0.18f, 0.06f);
                    }
                }
                die.localScale = Vector3.one * DieSize;
                die.SetPositionAndRotation(new Vector3(d == 0 ? -0.4f : 0.4f, DieSize / 2f, -1f), Quaternion.identity);
                diceRest[d] = die.position;
                dice[d] = die;
            }
        }
    }
}
