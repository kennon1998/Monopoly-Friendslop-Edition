using System.Collections.Generic;
using Monopoly.Core;
using UnityEngine;
using EventType = Monopoly.Core.EventType;

namespace Monopoly.Game
{
    /// <summary>
    /// Monopoly Plus's distance cards: while a player holds to roll, numbered cards 2 to 12 rise along the inner edge
    /// of the tiles ahead of their piece, in their color (a card on a tile someone else owns carries a band in the
    /// owner's color, so the risk reads at a glance). When the dice land the others drop away and the card for the
    /// roll lifts and pulses over a gold ring until the piece arrives. Cosmetic only; a skip clears them.
    /// </summary>
    public sealed partial class BoardView
    {
        /// <summary>Off while players roll for turn order (those throws don't move anyone).</summary>
        public bool ShowReach = true;

        sealed class ReachCard
        {
            public Transform T;
            public int Steps, Tile;
            public float Height, Born, Target = 1f, Scale;
            public bool Chosen;
        }

        readonly List<ReachCard> reach = new List<ReachCard>();
        int reachPlayer = -1;
        Transform reachRing;
        static Font cardFont;

        /// <summary>Raises the 2 to 12 cards in front of <paramref name="player"/>'s piece.</summary>
        void RaiseReach(int player)
        {
            if (!ShowReach || reachPlayer == player && reach.Count > 0) return;
            ClearReach(true);
            reachPlayer = player;
            if (S.Player(player).InJail) return;
            var color = PlayerColors[player];
            for (int steps = 2; steps <= 12; steps++)
            {
                int tile = (shownPos[player] + steps) % GameData.BoardSize;
                int owner = D.IsOwnable(tile) ? S.Deed(tile).Owner : -1;
                var card = MakeCard(steps, tile, color, owner >= 0 && owner != player ? PlayerColors[owner] : (Color?)null);
                reach.Add(new ReachCard { T = card, Steps = steps, Tile = tile, Born = Time.time + (steps - 2) * 0.045f, Height = 0f, Scale = 0f });
            }
        }

        /// <summary>The dice have landed: keep only the card for the tile the piece is about to walk to.</summary>
        void NarrowReach(int player)
        {
            // Someone else's roll (online): their cards come up as the dice land, so everyone sees where they go.
            if (reachPlayer != player) RaiseReach(player);
            if (reachPlayer != player) return;
            int target = -1;
            foreach (var q in queue)
            {
                if (q.Type == EventType.TurnStarted) break;
                if (q.Type == EventType.Moved && q.Player == player) { target = q.DeedIndex; break; }
            }
            bool any = false;
            foreach (var c in reach)
            {
                c.Chosen = c.Tile == target;
                c.Target = c.Chosen ? 1.3f : 0f;
                any |= c.Chosen;
            }
            if (!any) return;
            var chosen = reach.Find(c => c.Chosen);
            // A ring of gold beads on the tile (open in the middle, so the tile stays readable).
            reachRing = new GameObject("Landing Ring").transform;
            reachRing.SetParent(root, false);
            reachRing.position = TileSpot(chosen.Tile) + Vector3.up * 0.01f;
            var gold = kit.Lit(new Color(1f, 0.82f, 0.25f), 0.7f, 0.75f);
            for (int n = 0; n < 20; n++)
            {
                float a = n * Mathf.PI * 2f / 20f;
                kit.Ball(reachRing, gold, new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.5f, new Vector3(0.07f, 0.04f, 0.07f));
            }
            reachRing.localScale = Vector3.one * 0.001f;
        }

        /// <summary>Drops every card (all at once when <paramref name="now"/>).</summary>
        void ClearReach(bool now)
        {
            foreach (var c in reach)
            {
                if (now || c.T == null) { if (c.T != null) Destroy(c.T.gameObject); continue; }
                c.Target = 0f;
                c.Chosen = false;
            }
            if (now) reach.Clear();
            if (reachRing != null) Destroy(reachRing.gameObject);
            reachRing = null;
            reachPlayer = -1;
        }

        Vector3 TileSpot(int tile)
        {
            var travel = BoardLayout.TravelDirection(tile);
            var inward = CameraDirector.Inward(travel);
            return BoardLayout.TileCenter(tile) + inward * (BoardLayout.TileWidthWorld * 0.35f);
        }

        Transform MakeCard(int steps, int tile, Color color, Color? ownerBand)
        {
            var travel = BoardLayout.TravelDirection(tile);
            var inward = CameraDirector.Inward(travel);
            var card = new GameObject("Reach " + steps).transform;
            card.SetParent(root, false);
            // Standing just inside the tile's inner edge, its face toward the outside of the board (the camera).
            card.SetPositionAndRotation(BoardLayout.InnerEdgePoint(tile) - inward * 0.12f + Vector3.up * 0.001f, Quaternion.LookRotation(inward, Vector3.up));
            const float w = 0.36f, h = 0.58f;
            var shade = Color.Lerp(color, Color.black, 0.25f);
            kit.Box(card, kit.Lit(shade, 0.1f, 0.6f), new Vector3(0f, h / 2f, 0f), new Vector3(w, h, 0.03f));
            kit.Box(card, kit.Lit(Color.Lerp(color, Color.white, 0.15f), 0f, 0.5f), new Vector3(0f, h / 2f, -0.012f), new Vector3(w - 0.03f, h - 0.03f, 0.01f));
            kit.Box(card, kit.Lit(new Color(1f, 1f, 1f), 0f, 0.4f), new Vector3(0f, h * 0.45f, -0.018f), new Vector3(w - 0.07f, h * 0.55f, 0.004f));
            if (ownerBand.HasValue)
                kit.Box(card, kit.Lit(ownerBand.Value, 0f, 0.5f), new Vector3(0f, h * 0.87f, -0.018f), new Vector3(w - 0.07f, 0.04f, 0.004f));
            foreach (var r in card.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            if (cardFont == null) cardFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var label = new GameObject("Number").AddComponent<TextMesh>();
            label.transform.SetParent(card, false);
            label.transform.localPosition = new Vector3(0f, h * 0.45f, -0.021f);
            label.font = cardFont;
            label.GetComponent<MeshRenderer>().sharedMaterial = kit.WorldText(cardFont);
            label.text = steps.ToString();
            label.fontSize = 96;
            label.characterSize = 0.02f;
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.fontStyle = FontStyle.Bold;
            label.color = new Color(0.12f, 0.12f, 0.16f);
            card.localScale = new Vector3(1f, 0.001f, 1f);
            return card;
        }

        /// <summary>Cards grow and shrink toward their targets; the chosen one bobs and the ring under it opens up.</summary>
        void AnimateReach()
        {
            if (reach.Count == 0) return;
            float dt = Time.deltaTime * Speed;
            for (int n = reach.Count - 1; n >= 0; n--)
            {
                var c = reach[n];
                if (c.T == null) { reach.RemoveAt(n); continue; }
                if (Time.time < c.Born) continue;
                c.Scale = Mathf.MoveTowards(c.Scale, c.Target, dt * (c.Target > c.Scale ? 4f : 3f));
                float s = c.Target > 0f ? Ease.OutBack(Mathf.Clamp01(c.Scale / Mathf.Max(0.01f, c.Target))) * c.Target : c.Scale;
                float bob = c.Chosen ? Mathf.Sin(Time.time * 4f) * 0.03f + 0.08f : 0f;
                c.T.localScale = new Vector3(Mathf.Max(0.001f, s), Mathf.Max(0.001f, s), Mathf.Max(0.001f, s));
                var p = c.T.position;
                p.y = 0.001f + bob;
                c.T.position = p;
                if (c.Target <= 0f && c.Scale <= 0.001f)
                {
                    Destroy(c.T.gameObject);
                    reach.RemoveAt(n);
                }
            }
            if (reachRing != null)
            {
                float k = Mathf.MoveTowards(reachRing.localScale.y, 0.62f, dt * 2.5f);
                float pulse = 1f + Mathf.Sin(Time.time * 5f) * 0.05f;
                reachRing.localScale = new Vector3(k * pulse, k, k * pulse);
                reachRing.Rotate(Vector3.up, 40f * Time.deltaTime, Space.World);
            }
        }
    }
}
