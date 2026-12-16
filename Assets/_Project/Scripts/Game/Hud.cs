using System.Collections.Generic;
using Formicarium.Simulation;
using UnityEngine;

namespace Formicarium.Game
{
    /// <summary>
    /// Immediate-mode HUD: colony stats and care gauges at the top, care buttons at the bottom,
    /// and a panel for the ant being followed. Scales with screen size and respects the safe area.
    /// </summary>
    public sealed class Hud : MonoBehaviour
    {
        const float TopHeight = 116f;
        const float BarHeight = 52f;
        const float AntPanelHeight = 82f;

        FormicariumGame game;
        readonly List<Rect> uiRects = new List<Rect>();
        float scale = 1f;
        string toast;
        float toastUntil;

        GUIStyle panel, title, body, small, label, button, buttonActive, mood, centred;
        Texture2D texPanel, texBar, texIdeal, texFill, texMarker, texEdge;

        public float TopInsetPx { get; private set; }
        public float BottomInsetPx { get; private set; }

        public void Init(FormicariumGame owner) => game = owner;

        public void Toast(string message, float seconds = 3f)
        {
            toast = message;
            toastUntil = Time.unscaledTime + seconds;
        }

        /// <summary>True when a screen point (origin bottom-left) is over a HUD element.</summary>
        public bool IsOverUi(Vector2 screenPosition)
        {
            var p = new Vector2(screenPosition.x, Screen.height - screenPosition.y);
            foreach (var r in uiRects)
                if (r.Contains(p))
                    return true;
            return false;
        }

        void OnGUI()
        {
            if (game == null || game.Colony == null)
                return;
            EnsureStyles();

            scale = Mathf.Clamp(Mathf.Min(Screen.width / 400f, Screen.height / 720f), 1f, 4f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            uiRects.Clear();

            var safe = Screen.safeArea;
            float vw = Screen.width / scale;
            float vh = Screen.height / scale;
            float topPad = (Screen.height - safe.yMax) / scale + 6f;
            float bottomPad = safe.y / scale + 6f;
            float width = Mathf.Min(vw - 12f, 470f);
            float x = (vw - width) * 0.5f;

            var colony = game.Colony;
            var followed = game.FollowedAntId >= 0 ? colony.FindAnt(game.FollowedAntId) : null;

            DrawLabels(topPad + TopHeight, vh - bottomPad - BarHeight);
            DrawTopPanel(colony, new Rect(x, topPad, width, TopHeight));
            DrawLatestEvent(colony, new Rect(x, topPad + TopHeight + 4f, width, 20f));

            float barY = vh - bottomPad - BarHeight;
            DrawButtons(new Rect(x, barY, width, BarHeight));
            if (followed != null)
                DrawAntPanel(colony, followed, new Rect(x, barY - AntPanelHeight - 6f, width, AntPanelHeight));
            if (!colony.IsQueenAlive)
                DrawGameOver(colony, new Rect(x + 16f, vh * 0.38f, width - 32f, 116f));
            DrawToast(new Rect(x, barY - (followed != null ? AntPanelHeight + 6f : 0f) - 32f, width, 26f));

            TopInsetPx = (topPad + TopHeight + 26f) * scale;
            BottomInsetPx = (bottomPad + BarHeight + (followed != null ? AntPanelHeight + 6f : 0f) + 8f) * scale;
        }

        // ---------------------------------------------------------------- sections

        void DrawTopPanel(Colony colony, Rect r)
        {
            Box(r);
            GUI.Label(new Rect(r.x + 12f, r.y + 6f, r.width * 0.6f, 20f), "FORMICARIUM", title);
            small.alignment = TextAnchor.UpperRight;
            GUI.Label(new Rect(r.x + r.width * 0.4f, r.y + 9f, r.width * 0.6f - 12f, 18f),
                $"Messor structor  ·  Day {colony.Day}", small);
            small.alignment = TextAnchor.UpperLeft;

            GUI.Label(new Rect(r.x + 12f, r.y + 27f, r.width - 24f, 18f),
                $"Workers {colony.WorkerCount}   ·   Brood {colony.Brood.Count} " +
                $"({colony.CountBrood(BroodStage.Egg)} eggs, {colony.CountBrood(BroodStage.Larva)} larvae, {colony.CountBrood(BroodStage.Pupa)} pupae)",
                body);

            float gw = (r.width - 24f - 16f) / 3f;
            float gy = r.y + 50f;
            var climate = colony.Climate;
            Gauge(new Rect(r.x + 12f, gy, gw, 34f), $"Humidity {climate.Humidity:0}%",
                climate.Humidity / 100f, CareRules.IdealHumidityMin / 100f, CareRules.IdealHumidityMax / 100f,
                CareRules.HumidityScore(climate.Humidity));
            Gauge(new Rect(r.x + 20f + gw, gy, gw, 34f), $"Temp {climate.Temperature:0.0} °C",
                Mathf.InverseLerp(15f, 40f, climate.Temperature),
                Mathf.InverseLerp(15f, 40f, CareRules.IdealTemperatureMin), Mathf.InverseLerp(15f, 40f, CareRules.IdealTemperatureMax),
                CareRules.TemperatureScore(climate.Temperature));
            int seeds = colony.StoredSeeds;
            string food = seeds > 0 ? $"Food {seeds} seeds" : $"Hungry {colony.Hunger * 100f:0}%";
            Gauge(new Rect(r.x + 28f + gw * 2f, gy, gw, 34f), food,
                Mathf.Clamp01(seeds / 40f), 10f / 40f, 1f, colony.Wellbeing.Food * (seeds > 0 ? 1f : 0.5f));

            var wellbeing = colony.Wellbeing;
            string status = wellbeing.Mood switch
            {
                ColonyMood.Thriving => "Thriving — the colony is growing",
                ColonyMood.Content => "Content",
                ColonyMood.Stressed => "Stressed",
                _ => "Suffering"
            };
            if (wellbeing.Issues.Count > 0)
                status += ": " + string.Join(", ", wellbeing.Issues);
            mood.normal.textColor = Palette.ForMood(wellbeing.Mood);
            GUI.Label(new Rect(r.x + 12f, r.y + 90f, r.width - 24f, 20f), status, mood);
        }

        void Gauge(Rect r, string text, float value, float idealMin, float idealMax, float score)
        {
            GUI.Label(new Rect(r.x, r.y, r.width, 16f), text, small);
            var bar = new Rect(r.x, r.y + 19f, r.width, 7f);
            GUI.DrawTexture(bar, texBar);
            GUI.DrawTexture(new Rect(bar.x + bar.width * idealMin, bar.y, bar.width * (idealMax - idealMin), bar.height), texIdeal);
            var fillColor = score >= 0.85f ? Palette.Amber : score >= 0.4f ? Palette.Warning * 0.8f : Palette.Danger;
            fillColor.a = 1f;
            GUI.color = fillColor;
            GUI.DrawTexture(new Rect(bar.x, bar.y + 2f, bar.width * Mathf.Clamp01(value), bar.height - 4f), texFill);
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(bar.x + bar.width * Mathf.Clamp01(value) - 1f, bar.y - 2f, 2f, bar.height + 4f), texMarker);
        }

        void DrawLatestEvent(Colony colony, Rect r)
        {
            if (colony.Events.Count == 0)
                return;
            var latest = colony.Events[colony.Events.Count - 1];
            float age = colony.Time - latest.Time;
            if (age > 10f)
                return;
            var c = Palette.Muted;
            c.a = Mathf.Clamp01((10f - age) / 2f);
            centred.normal.textColor = c;
            GUI.Label(r, latest.Text, centred);
        }

        void DrawButtons(Rect r)
        {
            Box(r);
            float gap = 6f;
            float bw = (r.width - 12f - gap * 4f) / 5f;
            float y = r.y + 7f;
            float h = r.height - 14f;
            float bx = r.x + 6f;

            if (GUI.Button(new Rect(bx, y, bw, h), "Water", button))
                game.Water();
            bx += bw + gap;
            if (GUI.Button(new Rect(bx, y, bw, h), "Heat", button))
                game.Heat();
            bx += bw + gap;
            if (GUI.Button(new Rect(bx, y, bw, h), "Add seeds", button))
                game.AddSeeds();
            bx += bw + gap;
            if (GUI.Button(new Rect(bx, y, bw, h), $"Speed {game.Speed:0}x", game.Speed > 1f ? buttonActive : button))
                game.ToggleSpeed();
            bx += bw + gap;
            if (GUI.Button(new Rect(bx, y, bw, h), "Whole nest", button))
                game.ShowOverview();
        }

        void DrawAntPanel(Colony colony, Ant ant, Rect r)
        {
            Box(r);
            GUI.Label(new Rect(r.x + 12f, r.y + 7f, r.width - 130f, 20f), $"{ant.Name}  ·  {ant.RoleName}", title);
            GUI.Label(new Rect(r.x + 12f, r.y + 30f, r.width - 130f, 20f), colony.DescribeActivity(ant), body);

            var bar = new Rect(r.x + 12f, r.y + 60f, 90f, 6f);
            GUI.Label(new Rect(r.x + 12f, r.y + 44f, 200f, 16f), $"Health {ant.Health * 100f:0}%   ·   Age {ant.Age / Colony.DayLength:0.0} days", small);
            GUI.DrawTexture(bar, texBar);
            GUI.color = ant.Health > 0.5f ? Palette.Good : ant.Health > 0.25f ? Palette.Warning : Palette.Danger;
            GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * ant.Health, bar.height), texFill);
            GUI.color = Color.white;

            if (GUI.Button(new Rect(r.xMax - 112f, r.y + 22f, 100f, 36f), "Stop following", button))
                game.StopFollowing();
        }

        void DrawGameOver(Colony colony, Rect r)
        {
            Box(r);
            centred.normal.textColor = Palette.Text;
            GUI.Label(new Rect(r.x + 12f, r.y + 12f, r.width - 24f, 40f),
                colony.IsExtinct ? "The colony has died out." : "The queen has died. Without her the colony cannot grow.", centred);
            if (GUI.Button(new Rect(r.center.x - 90f, r.y + 60f, 180f, 40f), "Start a new colony", buttonActive))
                game.Restart();
        }

        void DrawToast(Rect r)
        {
            if (string.IsNullOrEmpty(toast) || Time.unscaledTime > toastUntil)
                return;
            var size = centred.CalcSize(new GUIContent(toast));
            var box = new Rect(r.center.x - size.x * 0.5f - 12f, r.y, size.x + 24f, r.height);
            Box(box);
            centred.normal.textColor = Palette.Amber;
            GUI.Label(box, toast, centred);
        }

        void DrawLabels(float minY, float maxY)
        {
            var cam = game.Camera;
            if (cam == null)
                return;
            foreach (var (text, position) in game.NestLabels)
            {
                var sp = cam.WorldToScreenPoint(new Vector3(position.x, position.y, 0f));
                float gx = sp.x / scale;
                float gy = (Screen.height - sp.y) / scale;
                if (gy < minY + 4f || gy > maxY - 4f)
                    continue;
                GUI.Label(new Rect(gx - 50f, gy - 9f, 100f, 16f), text, label);
            }
        }

        // ---------------------------------------------------------------- styles

        void Box(Rect r)
        {
            GUI.DrawTexture(r, texEdge);
            GUI.DrawTexture(new Rect(r.x + 1f, r.y + 1f, r.width - 2f, r.height - 2f), texPanel);
            uiRects.Add(new Rect(r.x * scale, r.y * scale, r.width * scale, r.height * scale));
        }

        void EnsureStyles()
        {
            if (panel != null)
                return;

            texPanel = Solid(Palette.Panel);
            texEdge = Solid(Palette.PanelEdge);
            texBar = Solid(Palette.Hex(0x2A211A));
            texIdeal = Solid(Palette.Hex(0x4A3620));
            texFill = Solid(Color.white);
            texMarker = Solid(Palette.Text);

            panel = new GUIStyle { normal = { background = texPanel } };
            title = new GUIStyle { fontSize = 15, fontStyle = FontStyle.Bold, normal = { textColor = Palette.Amber }, clipping = TextClipping.Clip };
            body = new GUIStyle { fontSize = 12, normal = { textColor = Palette.Text }, clipping = TextClipping.Clip };
            small = new GUIStyle { fontSize = 11, normal = { textColor = Palette.Muted }, clipping = TextClipping.Clip };
            mood = new GUIStyle { fontSize = 12, fontStyle = FontStyle.Bold, clipping = TextClipping.Clip };
            centred = new GUIStyle { fontSize = 12, alignment = TextAnchor.MiddleCenter, wordWrap = true, normal = { textColor = Palette.Muted } };
            label = new GUIStyle
            {
                fontSize = 10,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(Palette.Amber.r, Palette.Amber.g, Palette.Amber.b, 0.85f) }
            };

            button = MakeButton(Palette.Hex(0x2A1F17), Palette.Hex(0x3A2A1E), Palette.Amber, Palette.Amber);
            buttonActive = MakeButton(Palette.AmberDim, Palette.Amber, Palette.Amber, Palette.Hex(0x1A120C));
        }

        GUIStyle MakeButton(Color normal, Color hover, Color active, Color text)
        {
            return new GUIStyle
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true,
                normal = { background = Solid(normal), textColor = text },
                hover = { background = Solid(hover), textColor = text },
                active = { background = Solid(active), textColor = Palette.Hex(0x1A120C) }
            };
        }

        static Texture2D Solid(Color color)
        {
            var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave };
            tex.SetPixel(0, 0, color);
            tex.Apply();
            return tex;
        }
    }
}
