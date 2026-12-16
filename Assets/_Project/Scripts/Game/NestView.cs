using System.Collections.Generic;
using Formicarium.Simulation;
using UnityEngine;

namespace Formicarium.Game
{
    /// <summary>
    /// Paints the acrylic formicarium (substrate, carved chambers and tunnels, the arena and frame)
    /// into one texture at start-up, plus overlays that show humidity and the heat mat.
    /// </summary>
    public sealed class NestView
    {
        const int PixelsPerUnit = 100;
        const float Frame = 0.12f;

        readonly Nest nest;
        readonly SpriteRenderer wetOverlay;
        readonly SpriteRenderer heatGlow;
        readonly SpriteRenderer heatMat;
        readonly List<(string text, Vector2 position)> labels = new List<(string, Vector2)>();

        public NestView(Transform parent, Nest nest)
        {
            this.nest = nest;
            Root = new GameObject("Nest").transform;
            Root.SetParent(parent, false);

            var sub = nest.SubstrateRect;
            var arena = nest.ArenaRect;
            var outer = new Rect(sub.MinX - Frame, sub.MinY - Frame, sub.Width + 2f * Frame, arena.MaxY + Frame - (sub.MinY - Frame));
            ContentBounds = new Rect(outer.xMin - 0.15f, outer.yMin - 0.55f, outer.width + 0.3f, outer.height + 0.7f);

            var background = new GameObject("Formicarium").AddComponent<SpriteRenderer>();
            background.transform.SetParent(Root, false);
            background.sprite = BuildBackground(ContentBounds);
            background.transform.position = new Vector3(ContentBounds.center.x, ContentBounds.center.y, 0f);
            background.sortingOrder = 0;

            wetOverlay = MakeQuad("Humidity", new Rect(sub.MinX, sub.MinY, sub.Width, sub.Height), 1);

            heatGlow = new GameObject("HeatGlow").AddComponent<SpriteRenderer>();
            heatGlow.transform.SetParent(Root, false);
            heatGlow.sprite = SpriteFactory.VerticalFade();
            heatGlow.transform.position = new Vector3(sub.Center.X, sub.MinY, 0f);
            heatGlow.transform.localScale = new Vector3(sub.Width, 3.2f, 1f);
            heatGlow.sortingOrder = 2;

            heatMat = MakeQuad("HeatMat", new Rect(sub.MinX + 0.2f, outer.yMin - 0.32f, sub.Width - 0.4f, 0.16f), 1);

            labels.Add(("Arena", new Vector2(arena.MinX + 0.55f, arena.MaxY - 0.3f)));
            AddLabel(nest.Entrance, "Entrance");
            AddLabel(nest.QueenChamber, "Queen");
            AddLabel(nest.Nursery, "Nursery");
            foreach (var store in nest.SeedStores)
                AddLabel(store, "Seed store");
        }

        public Transform Root { get; }

        /// <summary>World rectangle covering everything drawn, used to frame the camera.</summary>
        public Rect ContentBounds { get; }

        /// <summary>Names of the special chambers, at world positions just above them.</summary>
        public IReadOnlyList<(string text, Vector2 position)> Labels => labels;

        public void UpdateClimate(Climate climate)
        {
            // damp soil darkens, dry soil turns dusty, soaking soil grows a greenish film of mould
            float h = climate.Humidity;
            Color tint;
            if (h > CareRules.MouldHumidity)
                tint = new Color(0.32f, 0.42f, 0.22f, 0.22f * Mathf.InverseLerp(CareRules.MouldHumidity, 100f, h) + 0.1f);
            else if (h >= CareRules.IdealHumidityMin)
                tint = new Color(0f, 0f, 0f, 0.3f * Mathf.InverseLerp(CareRules.IdealHumidityMin, CareRules.MouldHumidity, h));
            else
                tint = new Color(0.8f, 0.68f, 0.5f, 0.12f * (1f - h / CareRules.IdealHumidityMin));
            wetOverlay.color = tint;

            float heat = Mathf.Clamp01((climate.Temperature - Climate.RoomTemperature) / 12f);
            heatGlow.color = new Color(Palette.Heat.r, Palette.Heat.g, Palette.Heat.b, 0.28f * heat);
            heatMat.color = Color.Lerp(Palette.Hex(0x2A1D15), Palette.Heat, 0.25f + 0.75f * heat);
        }

        void AddLabel(Chamber chamber, string text) =>
            labels.Add((text, new Vector2(chamber.Center.X, chamber.Center.Y + chamber.RadiusY + 0.12f)));

        SpriteRenderer MakeQuad(string name, Rect rect, int order)
        {
            var renderer = new GameObject(name).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(Root, false);
            renderer.sprite = SpriteFactory.White;
            renderer.transform.position = new Vector3(rect.center.x, rect.center.y, 0f);
            renderer.transform.localScale = new Vector3(rect.width, rect.height, 1f);
            renderer.sortingOrder = order;
            renderer.color = Color.clear;
            return renderer;
        }

        // ---------------------------------------------------------------- texture

        Sprite BuildBackground(Rect bounds)
        {
            int w = Mathf.CeilToInt(bounds.width * PixelsPerUnit);
            int h = Mathf.CeilToInt(bounds.height * PixelsPerUnit);
            var carve = new float[w * h];
            for (int i = 0; i < carve.Length; i++)
                carve[i] = 10f;

            foreach (var chamber in nest.Chambers)
            {
                if (chamber.Type == ChamberType.Arena)
                    continue;
                var c = ToVector(chamber.Center);
                var r = new Vector2(chamber.RadiusX, chamber.RadiusY);
                Stamp(carve, w, h, bounds, c - r, c + r, p => SpriteFactory.Ellipse(p, c, r));
            }

            float halfTunnel = nest.TunnelWidth * 0.5f;
            foreach (var tunnel in nest.Tunnels)
            {
                var a = ToVector(nest.Get(tunnel.A).Center);
                var b = ToVector(nest.Get(tunnel.B).Center);
                Stamp(carve, w, h, bounds, Vector2.Min(a, b) - Vector2.one * halfTunnel, Vector2.Max(a, b) + Vector2.one * halfTunnel,
                    p => SpriteFactory.Segment(p, a, b) - halfTunnel);
            }

            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var p = new Vector2(bounds.xMin + (x + 0.5f) / PixelsPerUnit, bounds.yMin + (y + 0.5f) / PixelsPerUnit);
                pixels[y * w + x] = Shade(p, carve[y * w + x]);
            }

            var tex = SpriteFactory.NewTexture(w, h, "Formicarium");
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), PixelsPerUnit, 0, SpriteMeshType.FullRect);
        }

        static void Stamp(float[] carve, int w, int h, Rect bounds, Vector2 min, Vector2 max, System.Func<Vector2, float> sdf)
        {
            const float margin = 0.2f;
            int x0 = Mathf.Max(0, Mathf.FloorToInt((min.x - margin - bounds.xMin) * PixelsPerUnit));
            int x1 = Mathf.Min(w - 1, Mathf.CeilToInt((max.x + margin - bounds.xMin) * PixelsPerUnit));
            int y0 = Mathf.Max(0, Mathf.FloorToInt((min.y - margin - bounds.yMin) * PixelsPerUnit));
            int y1 = Mathf.Min(h - 1, Mathf.CeilToInt((max.y + margin - bounds.yMin) * PixelsPerUnit));
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                var p = new Vector2(bounds.xMin + (x + 0.5f) / PixelsPerUnit, bounds.yMin + (y + 0.5f) / PixelsPerUnit);
                float d = sdf(p);
                int i = y * w + x;
                if (d < carve[i])
                    carve[i] = d;
            }
        }

        Color Shade(Vector2 p, float carve)
        {
            var sub = nest.SubstrateRect;
            var arena = nest.ArenaRect;
            var outer = new Rect(sub.MinX - Frame, sub.MinY - Frame, sub.Width + 2f * Frame, arena.MaxY + Frame - (sub.MinY - Frame));
            if (!outer.Contains(p))
                return Palette.Background;

            bool inSubstrate = p.x >= sub.MinX && p.x <= sub.MaxX && p.y >= sub.MinY && p.y <= sub.MaxY;
            bool inArena = p.x >= arena.MinX && p.x <= arena.MaxX && p.y >= arena.MinY && p.y <= arena.MaxY;
            bool inSand = inArena && p.y < nest.ArenaFloorY;
            float grain = Fbm(p * 3.2f);
            float fine = Noise(p * 40f);

            Color col;
            if (inSubstrate)
            {
                col = Palette.Substrate * (0.8f + 0.35f * grain + 0.06f * fine);
                col *= 1f + 0.05f * Mathf.Sin(p.y * 7f + grain * 4f);
            }
            else if (inSand)
            {
                col = Palette.Sand * (0.8f + 0.25f * grain + 0.2f * fine);
                if (nest.ArenaFloorY - p.y < 0.03f)
                    col = Color.Lerp(col, Palette.SandTop, 0.7f);
            }
            else if (inArena)
            {
                float t = (p.y - nest.ArenaFloorY) / (arena.MaxY - nest.ArenaFloorY);
                col = Color.Lerp(Palette.ArenaBottom, Palette.ArenaTop, Mathf.Clamp01(t));
                // a faint diagonal reflection on the acrylic
                float streak = Mathf.Abs(Mathf.Repeat(p.x * 0.7f + p.y * 0.9f, 6f) - 3f);
                col = Color.Lerp(col, Palette.AmberDim, 0.035f * Mathf.Clamp01(1f - streak / 0.35f));
            }
            else
            {
                col = Palette.Acrylic;
            }

            bool carvable = inSubstrate || inSand || !inArena;
            if (carvable)
            {
                // soft shadow, then an amber rim, then the carved cavity, all anti-aliased
                if (inSubstrate)
                    col *= Mathf.Lerp(0.72f, 1f, Mathf.InverseLerp(0.03f, 0.16f, carve));
                float rim = 0.75f * Mathf.Clamp01(1f - Mathf.Abs(carve - 0.018f) / 0.03f);
                col = Color.Lerp(col, Palette.AmberRim, rim);
                float depth = Mathf.Clamp01(-carve / 0.22f);
                var cavity = Color.Lerp(Palette.CavityEdge, Palette.CavityCore, depth) * (0.92f + 0.12f * fine);
                col = Color.Lerp(col, cavity, Mathf.Clamp01(0.5f - carve * PixelsPerUnit));
            }

            // amber edges of the acrylic case and of the divider between nest and arena
            float edge = Mathf.Min(Mathf.Min(p.x - outer.xMin, outer.xMax - p.x), Mathf.Min(p.y - outer.yMin, outer.yMax - p.y));
            if (edge < 0.035f)
                col = Color.Lerp(col, Palette.Amber, 0.85f);
            else if (!inSubstrate && !inArena && carve >= 0f)
                col = Color.Lerp(col, Palette.AmberDim, 0.18f);

            col.a = 1f;
            return col;
        }

        static Vector2 ToVector(Vec2 v) => new Vector2(v.X, v.Y);

        static float Fbm(Vector2 p) => 0.55f * Noise(p) + 0.3f * Noise(p * 2.1f + new Vector2(5.2f, 1.3f)) + 0.15f * Noise(p * 4.3f + new Vector2(2.7f, 8.1f));

        static float Noise(Vector2 p)
        {
            int x = Mathf.FloorToInt(p.x), y = Mathf.FloorToInt(p.y);
            float fx = p.x - x, fy = p.y - y;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            float a = Hash(x, y), b = Hash(x + 1, y), c = Hash(x, y + 1), d = Hash(x + 1, y + 1);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        static float Hash(int x, int y)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
            }
        }
    }
}
