using System;
using System.Linq;
using System.Threading.Tasks;
using Monopoly.Core;
using Newtonsoft.Json;
using UnityEngine;
using static Monopoly.Game.Gui;

namespace Monopoly.Game
{
    /// <summary>
    /// The launch screen over the Friendslop Edition art: Play (host or join an online lobby), Test (the hot-seat game
    /// where you control every player), Settings and Credits. The lobby shows the join code and each player's name and
    /// token; the host starts the game whenever everyone is in.
    /// </summary>
    public sealed class MainMenu : MonoBehaviour
    {
        enum Page { Main, Play, Join, Lobby, Settings, Credits }

        static readonly Color Green = new Color(0.16f, 0.50f, 0.34f, 0.96f);
        static readonly Color DarkGreen = new Color(0.09f, 0.36f, 0.23f, 1f);
        static readonly Color Red = new Color(0.78f, 0.14f, 0.12f);

        Page page;
        Texture2D background;
        NetSession net;
        HotSeatGame game;
        CityExplorer explorer;
        string playerName, joinCode = "", status, error;
        bool busy;
        /// <summary>Host: the lobby's rules choice is "House rules" (the toggles show) rather than official rules.</summary>
        bool houseMode;
        const string HouseRulesKey = "lobby.houseRules";
        float W, H;
        GUIStyle label, title, small, buttonText, field, center;

        void Awake()
        {
            background = Resources.Load<Texture2D>("Art/Menu/menu");
            playerName = PlayerPrefs.GetString("player.name", "Player");
            GameSettings.Apply();
        }

        // ---- navigation ----

        void StartTest()
        {
            game = gameObject.AddComponent<HotSeatGame>();
            game.Exit = BackFromGame;
        }

        /// <summary>Explore City: the board and its world with no game, for looking at the city and its models.</summary>
        void StartExplore()
        {
            explorer = gameObject.AddComponent<CityExplorer>();
            explorer.Exit = () => explorer = null;
        }

        void BackFromGame()
        {
            game = null;
            net = null;
            page = Page.Main;
        }

        void Host()
        {
            SaveName();
            Connect("Creating your lobby...", async session =>
            {
                await session.HostAsync(playerName);
                // The host's last choice of rules carries over to the next lobby.
                var saved = SavedHouseRules();
                houseMode = AnyOn(saved);
                session.SetHouseRules(saved);
            });
        }

        static HouseRules SavedHouseRules()
        {
            try
            {
                return JsonConvert.DeserializeObject<HouseRules>(PlayerPrefs.GetString(HouseRulesKey, "")) ?? new HouseRules();
            }
            catch (JsonException)
            {
                return new HouseRules();
            }
        }

        static bool AnyOn(HouseRules rules) => HotSeatGame.RuleToggles.Any(t => t.get(rules));

        /// <summary>Host: applies a rules change to the lobby and remembers it for next time.</summary>
        void SetLobbyRules(HouseRules rules)
        {
            net.SetHouseRules(rules);
            PlayerPrefs.SetString(HouseRulesKey, JsonConvert.SerializeObject(rules));
        }

        void Join()
        {
            SaveName();
            if (joinCode.Trim().Length == 0)
            {
                error = "Type the join code from your host.";
                return;
            }
            Connect("Joining lobby...", session => session.JoinAsync(joinCode, playerName));
        }

        /// <summary>Opens a new session, runs the host or join step on it, and moves to the lobby once it's in.</summary>
        async void Connect(string message, Func<NetSession, Task> connect)
        {
            busy = true;
            error = null;
            status = message;
            net = NetSession.Create();
            Watch(net);
            try
            {
                await connect(net);
                page = Page.Lobby;
            }
            catch (Exception e)
            {
                Fail(e);
            }
            busy = false;
            status = null;
        }

        void Watch(NetSession session)
        {
            session.GameStarted += info =>
            {
                game = gameObject.AddComponent<HotSeatGame>();
                game.Exit = BackFromGame;
                game.Rejoin = () =>
                {
                    BackFromGame();
                    RejoinLast();
                };
                game.BeginOnline(session, info);
            };
            session.ErrorReceived += message =>
            {
                if (game == null) error = message;
            };
            session.Disconnected += message =>
            {
                if (game != null) return;
                LeaveLobby();
                error ??= message;
            };
        }

        /// <summary>The join code of the last online game this player was seated in, if it hasn't finished.</summary>
        static string LastGameCode => PlayerPrefs.GetString(NetSession.RejoinCodeKey, "");

        /// <summary>Joins the last game again; the saved rejoin key gets this player their old seat back.</summary>
        void RejoinLast()
        {
            if (LastGameCode.Length == 0) return;
            joinCode = LastGameCode;
            page = Page.Join;
            Join();
        }

        void Fail(Exception e)
        {
            Debug.LogException(e);
            error = "Couldn't connect: " + e.Message +
                    "\nCheck your internet, and that Relay and Lobby are enabled for this project in the Unity Cloud dashboard.";
            if (net != null) net.Leave();
            net = null;
        }

        void LeaveLobby()
        {
            if (net != null) net.Leave();
            net = null;
            page = Page.Play;
        }

        void SaveName()
        {
            playerName = string.IsNullOrWhiteSpace(playerName) ? "Player" : playerName.Trim();
            PlayerPrefs.SetString("player.name", playerName);
        }

        // ---- drawing ----

        void OnGUI()
        {
            if (game != null || explorer != null) return;
            EnsureStyles();
            DrawBackground();
            W = BeginScaled();
            H = RefHeight;

            GUI.enabled = !busy;
            switch (page)
            {
                case Page.Main: DrawMain(); break;
                case Page.Play: DrawPlay(); break;
                case Page.Join: DrawJoin(); break;
                case Page.Lobby: DrawLobby(); break;
                case Page.Settings: DrawSettings(); break;
                case Page.Credits: DrawCredits(); break;
            }
            GUI.enabled = true;

            if (status != null) Banner(status, new Color(0f, 0f, 0f, 0.75f));
            else if (error != null) Banner(error, new Color(0.55f, 0.08f, 0.08f, 0.92f));
        }

        /// <summary>The menu art, scaled to cover the whole screen.</summary>
        void DrawBackground()
        {
            var screen = new Rect(0f, 0f, Screen.width, Screen.height);
            GUI.DrawTexture(screen, Texture2D.whiteTexture, ScaleMode.StretchToFill, false, 0f, new Color(0.05f, 0.04f, 0.03f), 0f, 0f);
            if (background != null) GUI.DrawTexture(screen, background, ScaleMode.ScaleAndCrop);
        }

        void DrawMain()
        {
            float x = W / 2f - 160f, y = H * 0.58f;
            if (BigButton(new Rect(x, y, 320f, 60f), "Play", Green)) { page = Page.Play; error = null; }
            if (BigButton(new Rect(x, y + 72f, 155f, 52f), "Test (hot seat)", DarkGreen)) StartTest();
            if (BigButton(new Rect(x + 165f, y + 72f, 155f, 52f), "Explore City", DarkGreen)) StartExplore();
            if (BigButton(new Rect(x, y + 136f, 155f, 46f), "Settings", DarkGreen)) page = Page.Settings;
            if (BigButton(new Rect(x + 165f, y + 136f, 155f, 46f), "Credits", DarkGreen)) page = Page.Credits;
            if (BigButton(new Rect(x + 90f, y + 194f, 140f, 38f), "Quit", new Color(0.25f, 0.25f, 0.27f, 0.9f))) Application.Quit();
        }

        void DrawPlay()
        {
            bool canRejoin = LastGameCode.Length > 0;
            var r = Panel(460f, canRejoin ? 396f : 330f, "Play Online");
            GUI.Label(new Rect(r.x + 30f, r.y + 66f, 120f, 34f), "Your name", label);
            playerName = GUI.TextField(new Rect(r.x + 150f, r.y + 66f, r.width - 180f, 34f), playerName ?? "", 16, field);
            if (BigButton(new Rect(r.x + 30f, r.y + 120f, r.width - 60f, 56f), "Host Game", Green)) Host();
            if (BigButton(new Rect(r.x + 30f, r.y + 186f, r.width - 60f, 56f), "Join Game", DarkGreen)) { page = Page.Join; error = null; }
            if (canRejoin && BigButton(new Rect(r.x + 30f, r.y + 252f, r.width - 60f, 56f), $"Rejoin last game ({LastGameCode})", new Color(0.62f, 0.52f, 0.16f)))
            {
                error = null;
                RejoinLast();
            }
            if (BigButton(new Rect(r.center.x - 70f, r.yMax - 58f, 140f, 40f), "Back", Red)) page = Page.Main;
        }

        void DrawJoin()
        {
            var r = Panel(460f, 340f, "Join Game");
            GUI.Label(new Rect(r.x + 30f, r.y + 66f, 120f, 34f), "Your name", label);
            playerName = GUI.TextField(new Rect(r.x + 150f, r.y + 66f, r.width - 180f, 34f), playerName ?? "", 16, field);
            GUI.Label(new Rect(r.x + 30f, r.y + 116f, r.width - 60f, 26f), "Join code from your host", label);
            joinCode = GUI.TextField(new Rect(r.x + 30f, r.y + 146f, r.width - 60f, 56f), joinCode ?? "", 12,
                Style(field, 32, TextAnchor.MiddleCenter)).ToUpperInvariant();
            if (BigButton(new Rect(r.x + 30f, r.y + 216f, r.width - 60f, 52f), "Join", Green)) Join();
            if (BigButton(new Rect(r.center.x - 70f, r.yMax - 52f, 140f, 38f), "Back", Red)) page = Page.Play;
        }

        /// <summary>
        /// Monopoly Plus style lobby: the join code up top, six player slots (empty ones wait for friends), your own
        /// slot editable (name and token), and the host's Start button.
        /// </summary>
        void DrawLobby()
        {
            if (net == null) { page = Page.Play; return; }
            var r = Panel(720f, 780f, net.IsHost ? "Your Lobby" : "Lobby");

            var codeBox = new Rect(r.x + 30f, r.y + 62f, r.width - 60f, 70f);
            Fill(codeBox, new Color(0f, 0f, 0f, 0.3f), 10f);
            GUI.Label(new Rect(codeBox.x + 20f, codeBox.y, 160f, codeBox.height), "JOIN CODE", Style(label, font: FontStyle.Bold));
            GUI.Label(new Rect(codeBox.x + 160f, codeBox.y, 300f, codeBox.height), net.JoinCode ?? "...", Style(title, 40, color: Gold));
            if (GUI.Button(new Rect(codeBox.xMax - 120f, codeBox.y + 17f, 100f, 36f), "Copy")) GUIUtility.systemCopyBuffer = net.JoinCode;

            ulong me = net.LocalClientId;
            for (int seat = 0; seat < NetSession.MaxPlayers; seat++)
            {
                var row = new Rect(r.x + 30f, r.y + 144f + seat * 58f, r.width - 60f, 52f);
                Fill(row, new Color(0f, 0f, 0f, 0.2f), 10f);
                if (seat >= net.Players.Count)
                {
                    string dots = new string('.', 1 + (int)(Time.time * 2f) % 3);
                    GUI.Label(row, "Waiting for a player to join" + dots, Style(center, color: new Color(1f, 1f, 1f, 0.55f)));
                    continue;
                }
                var p = net.Players[seat];
                var color = BoardView.PlayerColors[seat];
                Fill(new Rect(row.x, row.y, 10f, row.height), color, 4f);
                GUI.Label(new Rect(row.x + 20f, row.y, 40f, row.height), (seat + 1).ToString(), Style(title, 24));
                bool mine = p.ClientId == me;
                if (mine)
                {
                    string edited = GUI.TextField(new Rect(row.x + 60f, row.y + 10f, 230f, 34f), playerName ?? "", 16, field);
                    if (edited != playerName)
                    {
                        playerName = edited;
                        net.SetProfile(playerName, -1);
                    }
                    if (GUI.Button(new Rect(row.x + 310f, row.y + 10f, 34f, 34f), "<")) net.SetProfile(playerName, NextToken(p.Token, -1));
                    TokenPicture(new Rect(row.x + 350f, row.y + 2f, 50f, 50f), p.Token, true);
                    GUI.Label(new Rect(row.x + 402f, row.y, 112f, row.height), HotSeatGame.TokenName(p.Token), Style(center, 16, font: FontStyle.Bold));
                    if (GUI.Button(new Rect(row.x + 514f, row.y + 10f, 34f, 34f), ">")) net.SetProfile(playerName, NextToken(p.Token, 1));
                    GUI.Label(new Rect(row.xMax - 90f, row.y, 80f, row.height), "(you)", Style(small, align: TextAnchor.MiddleRight, color: Gold));
                }
                else
                {
                    GUI.Label(new Rect(row.x + 60f, row.y, 260f, row.height), p.Name, Style(label, 20, font: FontStyle.Bold));
                    TokenPicture(new Rect(row.x + 350f, row.y + 2f, 50f, 50f), p.Token, false);
                    GUI.Label(new Rect(row.x + 402f, row.y, 112f, row.height), HotSeatGame.TokenName(p.Token), Style(center, 16));
                    if (seat == 0) GUI.Label(new Rect(row.xMax - 90f, row.y, 80f, row.height), "host", Style(small, align: TextAnchor.MiddleRight));
                }
            }

            DrawLobbyRules(new Rect(r.x + 30f, r.y + 500f, r.width - 60f, 200f));

            var bottom = new Rect(r.x + 30f, r.yMax - 66f, r.width - 60f, 50f);
            if (BigButton(new Rect(bottom.x, bottom.y, 160f, bottom.height), "Leave", Red)) LeaveLobby();
            if (net.IsHost)
            {
                bool ready = net.Players.Count >= 2;
                GUI.enabled = ready && !busy;
                if (BigButton(new Rect(bottom.xMax - 260f, bottom.y, 260f, bottom.height), "Start Game", Green)) net.StartGame();
                GUI.enabled = !busy;
                if (!ready) GUI.Label(new Rect(bottom.x + 170f, bottom.y, bottom.width - 440f, bottom.height), "Need at least 2 players", Style(small, align: TextAnchor.MiddleCenter));
            }
            else GUI.Label(new Rect(bottom.x + 170f, bottom.y, bottom.width - 170f, bottom.height), "Waiting for the host to start the game...", center);
        }

        /// <summary>
        /// Official rules or House rules, with the house rule toggles under House rules. Only the host can change them;
        /// everyone else sees the host's choices.
        /// </summary>
        void DrawLobbyRules(Rect r)
        {
            Fill(r, new Color(0f, 0f, 0f, 0.2f), 10f);
            var rules = net.HouseRules;
            bool house = net.IsHost ? houseMode : AnyOn(rules);
            GUI.Label(new Rect(r.x + 20f, r.y + 8f, 120f, 36f), "RULES", Style(label, font: FontStyle.Bold));
            bool wasEnabled = GUI.enabled;
            GUI.enabled = wasEnabled && net.IsHost;
            var official = new Rect(r.x + 140f, r.y + 8f, 200f, 36f);
            var houseButton = new Rect(official.xMax + 10f, r.y + 8f, 200f, 36f);
            if (GUI.Toggle(official, !house, "Official rules", "button") && house)
            {
                houseMode = false;
                SetLobbyRules(new HouseRules());
            }
            if (GUI.Toggle(houseButton, house, "House rules", "button") && !house) houseMode = true;

            var body = new Rect(r.x + 20f, r.y + 54f, r.width - 40f, r.height - 62f);
            if (!house)
                GUI.Label(body, "The standard US rulebook: unbought properties go to auction, no money on Free Parking, " +
                                "build evenly, $100 Luxury Tax.",
                    Style(small, 16, TextAnchor.MiddleCenter, wrap: true));
            else
            {
                var toggles = HotSeatGame.RuleToggles;
                float w = (body.width - 10f) / 2f;
                for (int i = 0; i < toggles.Length; i++)
                {
                    var cell = new Rect(body.x + (i % 2) * (w + 10f), body.y + (i / 2) * 34f, w, 30f);
                    bool on = toggles[i].get(rules);
                    if (GUI.Toggle(cell, on, (on ? "ON    " : "OFF   ") + toggles[i].label, "button") != on)
                    {
                        var changed = rules.Clone();
                        toggles[i].set(changed, !on);
                        SetLobbyRules(changed);
                    }
                }
            }
            GUI.enabled = wasEnabled;
        }

        // ---- token pictures ----

        RenderTexture tokenPictures;
        ModelKit pictureKit;
        GameObject pictureStudio;
        int shownToken = -1;
        float tokenChangedAt;

        /// <summary>
        /// A picture of a playing piece on a light disc. The player's own one pops in with a bounce each time they
        /// switch tokens. The pictures are rendered once, the first time the lobby shows them.
        /// </summary>
        void TokenPicture(Rect r, int token, bool mine)
        {
            if (tokenPictures == null)
            {
                pictureStudio = new GameObject("Lobby Token Studio");
                pictureStudio.transform.position = new Vector3(0f, -200f, 0f);
                pictureKit = new ModelKit(pictureStudio.transform);
                var slots = new System.Collections.Generic.List<(GameObject, float)>();
                for (int t = 0; t < HotSeatGame.TokenCount; t++) slots.Add((TokenStudio.Make(pictureKit, t, Gold, 0.8f), 30f));
                tokenPictures = TokenStudio.Render(this, pictureStudio.transform, slots);
            }
            Fill(r, new Color(1f, 1f, 1f, 0.85f), r.width / 2f);
            var saved = GUI.matrix;
            if (mine)
            {
                if (token != shownToken)
                {
                    shownToken = token;
                    tokenChangedAt = Time.unscaledTime;
                }
                ScaleAround(Mathf.Max(0.05f, Ease.OutBack(Mathf.Clamp01((Time.unscaledTime - tokenChangedAt) / 0.3f))), r.center);
            }
            GUI.DrawTextureWithTexCoords(Inset(r, -6f), tokenPictures, TokenStudio.Slot(Mathf.Clamp(token, 0, HotSeatGame.TokenCount - 1), HotSeatGame.TokenCount), true);
            GUI.matrix = saved;
        }

        void OnDestroy()
        {
            if (tokenPictures != null) tokenPictures.Release();
            pictureKit?.Dispose();
            if (pictureStudio != null) Destroy(pictureStudio);
        }

        /// <summary>The next token in the given direction that nobody else in the lobby has.</summary>
        int NextToken(int current, int step)
        {
            for (int n = 1; n <= HotSeatGame.TokenCount; n++)
            {
                int t = ((current + step * n) % HotSeatGame.TokenCount + HotSeatGame.TokenCount) % HotSeatGame.TokenCount;
                if (net.Players.All(p => p.ClientId == net.LocalClientId || p.Token != t)) return t;
            }
            return current;
        }

        void DrawSettings()
        {
            var r = Panel(620f, 640f, "Settings");
            float y = r.y + 66f;

            Section(r, ref y, "Display");
            var sizes = GameSettings.Resolutions;
            int res = GameSettings.ResolutionIndex;
            string resLabel = res >= 0 && res < sizes.Length ? $"{sizes[res].width} x {sizes[res].height}" : $"{Screen.width} x {Screen.height}";
            int pick = Cycle(r, ref y, "Resolution", resLabel, res, sizes.Length);
            if (pick != res && sizes.Length > 0) { GameSettings.ResolutionIndex = pick; GameSettings.Apply(); }
            if (Toggle(r, ref y, "Fullscreen", GameSettings.Fullscreen, out bool full)) { GameSettings.Fullscreen = full; GameSettings.Apply(); }
            if (Toggle(r, ref y, "VSync", GameSettings.VSync, out bool vsync)) { GameSettings.VSync = vsync; GameSettings.Apply(); }
            GUI.enabled = !GameSettings.VSync;
            int fps = Cycle(r, ref y, "Frame rate cap", GameSettings.FpsLabel(GameSettings.FpsIndex), GameSettings.FpsIndex, GameSettings.FpsOptions.Length);
            if (fps != GameSettings.FpsIndex) { GameSettings.FpsIndex = fps; GameSettings.Apply(); }
            GUI.enabled = true;
            var names = QualitySettings.names;
            int quality = Cycle(r, ref y, "Graphics quality", names.Length > 0 ? names[GameSettings.Quality] : "Default", GameSettings.Quality, names.Length);
            if (quality != GameSettings.Quality) { GameSettings.Quality = quality; GameSettings.Apply(); }

            Section(r, ref y, "Sound");
            GameSettings.MasterVolume = Slider(r, ref y, "Master volume", GameSettings.MasterVolume);
            GameSettings.MusicVolume = Slider(r, ref y, "Music", GameSettings.MusicVolume);
            GameSettings.EffectsVolume = Slider(r, ref y, "Effects", GameSettings.EffectsVolume);

            Section(r, ref y, "Gameplay");
            int speed = Cycle(r, ref y, "Animation speed", GameSettings.AnimationSpeed + "x", GameSettings.SpeedIndex, GameSettings.SpeedOptions.Length);
            if (speed != GameSettings.SpeedIndex) GameSettings.SpeedIndex = speed;

            if (BigButton(new Rect(r.center.x - 80f, r.yMax - 58f, 160f, 42f), "Back", Red))
            {
                PlayerPrefs.Save();
                page = Page.Main;
            }
        }

        void DrawCredits()
        {
            var r = Panel(560f, 420f, "Credits");
            GUI.Label(new Rect(r.x, r.y + 80f, r.width, 40f), "MONOPOLY: FRIENDSLOP EDITION", Style(title, 26, color: Gold));
            GUI.Label(new Rect(r.x, r.y + 132f, r.width, 30f), "Created by", center);
            GUI.Label(new Rect(r.x, r.y + 160f, r.width, 46f), "Kennon LeJeune", Style(title, 30));
            GUI.Label(new Rect(r.x, r.y + 214f, r.width, 30f), "Brought to you by", center);
            GUI.Label(new Rect(r.x, r.y + 242f, r.width, 46f), "The LeJeune Brothers", Style(title, 30, color: Gold));
            GUI.Label(new Rect(r.x + 40f, r.y + 296f, r.width - 80f, 50f),
                "A private, non-commercial fan project. MONOPOLY is a trademark of Hasbro.",
                Style(small, align: TextAnchor.MiddleCenter, wrap: true));
            if (BigButton(new Rect(r.center.x - 70f, r.yMax - 58f, 140f, 42f), "Back", Red)) page = Page.Main;
        }

        // ---- widgets ----

        Rect Panel(float w, float h, string heading)
        {
            var r = new Rect(W / 2f - w / 2f, Mathf.Max(20f, H * 0.56f - h / 2f), w, h);
            if (r.yMax > H - 20f) r.y = H - 20f - h;
            Frame(r, 50f, Green, DarkGreen);
            GUI.Label(new Rect(r.x, r.y, r.width, 50f), heading, title);
            return r;
        }

        bool BigButton(Rect r, string text, Color color)
        {
            bool hover = GUI.enabled && r.Contains(Event.current.mousePosition);
            var c = GUI.enabled ? color : Color.Lerp(color, Color.gray, 0.6f);
            Shadow(r, 10f, 5f, 3f);
            GlassRim(r, 10f, hover ? 4f : 2.5f);
            Gradient(r, Color.Lerp(c, Color.white, hover ? 0.3f : 0.18f), Color.Lerp(c, Color.black, 0.2f), 10f);
            // Half-width buttons take a smaller size when the label would not fit.
            var style = buttonText.CalcSize(new GUIContent(text)).x > r.width - 20f ? Style(buttonText, 19) : buttonText;
            ShadowLabel(r, text, style, 0.35f);
            return GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        void Section(Rect r, ref float y, string heading)
        {
            GUI.Label(new Rect(r.x + 30f, y, r.width - 60f, 30f), heading, Style(label, font: FontStyle.Bold, color: Gold));
            y += 32f;
        }

        int Cycle(Rect r, ref float y, string name, string value, int index, int count)
        {
            GUI.Label(new Rect(r.x + 40f, y, 220f, 32f), name, label);
            int result = index;
            if (count > 0)
            {
                if (GUI.Button(new Rect(r.xMax - 300f, y, 36f, 32f), "<")) result = ((index < 0 ? 0 : index) - 1 + count) % count;
                if (GUI.Button(new Rect(r.xMax - 76f, y, 36f, 32f), ">")) result = ((index < 0 ? -1 : index) + 1) % count;
            }
            GUI.Label(new Rect(r.xMax - 264f, y, 188f, 32f), value, center);
            y += 38f;
            return result;
        }

        bool Toggle(Rect r, ref float y, string name, bool value, out bool result)
        {
            GUI.Label(new Rect(r.x + 40f, y, 220f, 32f), name, label);
            result = GUI.Toggle(new Rect(r.xMax - 300f, y, 260f, 32f), value, value ? "On" : "Off", "button");
            y += 38f;
            return result != value;
        }

        float Slider(Rect r, ref float y, string name, float value)
        {
            GUI.Label(new Rect(r.x + 40f, y, 220f, 32f), name, label);
            float result = GUI.HorizontalSlider(new Rect(r.xMax - 300f, y + 10f, 200f, 20f), value, 0f, 1f);
            GUI.Label(new Rect(r.xMax - 92f, y, 52f, 32f), Mathf.RoundToInt(result * 100f) + "%", center);
            y += 34f;
            return result;
        }

        void Banner(string text, Color color)
        {
            var size = label.CalcHeight(new GUIContent(text), 760f);
            var r = new Rect(W / 2f - 400f, 18f, 800f, size + 24f);
            Fill(r, color, 10f);
            GUI.Label(new Rect(r.x + 20f, r.y + 12f, r.width - 40f, size), text, Style(label, align: TextAnchor.MiddleCenter, wrap: true));
        }

        void EnsureStyles()
        {
            if (label != null) return;
            label = new GUIStyle(GUI.skin.label) { fontSize = 18, wordWrap = true, alignment = TextAnchor.MiddleLeft, normal = { textColor = Color.white } };
            small = new GUIStyle(label) { fontSize = 14 };
            center = new GUIStyle(label) { alignment = TextAnchor.MiddleCenter };
            title = new GUIStyle(label) { fontSize = 26, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = false };
            buttonText = new GUIStyle(title) { fontSize = 24 };
            field = new GUIStyle(GUI.skin.textField) { fontSize = 20, alignment = TextAnchor.MiddleLeft };
        }
    }
}
