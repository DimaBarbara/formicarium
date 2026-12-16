using System.Collections.Generic;
using UnityEngine;

namespace Formicarium.Game
{
    public enum FontKind
    {
        /// <summary>Unbounded 700, headings and numbers.</summary>
        Heading,

        /// <summary>Nunito 700.</summary>
        Body,

        /// <summary>Nunito 800.</summary>
        Strong
    }

    /// <summary>
    /// Drawing kit for the mockup look in IMGUI. Layout is written in the mockups' design units
    /// (a 390-wide phone frame) and scaled to the real screen and safe area; text is rendered at
    /// the real pixel size so it stays crisp.
    /// </summary>
    public sealed class Ui
    {
        public const float FrameWidth = 390f;
        public const float FrameHeight = 844f;

        readonly Dictionary<string, GUIStyle> styles = new Dictionary<string, GUIStyle>();
        readonly Dictionary<string, GUIStyle> panels = new Dictionary<string, GUIStyle>();
        readonly Dictionary<string, Texture2D> gauges = new Dictionary<string, Texture2D>();
        readonly Font heading;
        readonly Font body;
        readonly Font strong;
        float cachedScale = -1f;

        public Ui()
        {
            heading = Resources.Load<Font>("Fonts/Unbounded-Bold");
            body = Resources.Load<Font>("Fonts/Nunito-Bold");
            strong = Resources.Load<Font>("Fonts/Nunito-ExtraBold");
        }

        /// <summary>Screen pixels per design unit.</summary>
        public float S { get; private set; } = 1f;

        /// <summary>Screen position (pixels, top-left origin) of the design frame's origin.</summary>
        public Vector2 Origin { get; private set; }

        /// <summary>Usable height of the frame in design units (at least 844 on phones).</summary>
        public float Height { get; private set; } = FrameHeight;

        public bool IsRepaint => Event.current.type == EventType.Repaint;

        public void Begin()
        {
            var safe = Screen.safeArea;
            float top = Screen.height - safe.yMax;
            float bottom = safe.y;
            float usable = Mathf.Max(1f, Screen.height - top - bottom);
            S = Mathf.Max(0.5f, Mathf.Min(Screen.width / FrameWidth, usable / FrameHeight));
            Origin = new Vector2(Mathf.Round((Screen.width - FrameWidth * S) * 0.5f), Mathf.Round(top));
            Height = usable / S;
            if (!Mathf.Approximately(S, cachedScale))
            {
                cachedScale = S;
                styles.Clear();
                foreach (var p in panels.Values)
                    Object.Destroy(p.normal.background);
                panels.Clear();
                foreach (var t in gauges.Values)
                    Object.Destroy(t);
                gauges.Clear();
            }
        }

        public Rect R(float x, float y, float w, float h) => new Rect(Origin.x + x * S, Origin.y + y * S, w * S, h * S);
        public Rect R(Rect design) => R(design.x, design.y, design.width, design.height);
        public Vector2 ToDesign(Vector2 screenTopLeft) => (screenTopLeft - Origin) / S;

        // ---------------------------------------------------------------- text

        public GUIStyle Style(FontKind font, float size, Color color, TextAnchor anchor = TextAnchor.UpperLeft, bool wrap = false, bool italic = false)
        {
            string key = $"{font}|{size}|{ColorUtility.ToHtmlStringRGBA(color)}|{anchor}|{wrap}|{italic}";
            if (styles.TryGetValue(key, out var style))
                return style;
            style = new GUIStyle
            {
                font = font switch { FontKind.Heading => heading, FontKind.Strong => strong, _ => body },
                fontSize = Mathf.Max(6, Mathf.RoundToInt(size * S)),
                alignment = anchor,
                wordWrap = wrap,
                clipping = TextClipping.Overflow,
                richText = false,
                fontStyle = italic ? FontStyle.Italic : FontStyle.Normal,
                normal = { textColor = color }
            };
            styles[key] = style;
            return style;
        }

        public void Text(float x, float y, float w, float h, string text, GUIStyle style) => GUI.Label(R(x, y, w, h), text, style);

        /// <summary>Width of a single line of text, in design units.</summary>
        public float Measure(string text, GUIStyle style) => style.CalcSize(new GUIContent(text)).x / S;

        public float MeasureHeight(string text, GUIStyle style, float width) => style.CalcHeight(new GUIContent(text), width * S) / S;

        // ---------------------------------------------------------------- panels

        /// <summary>A rounded card: fill, border and the mockups' hard "0 3px 0 #0A0806" shadow.</summary>
        public void Panel(float x, float y, float w, float h, Color fill, Color border, float borderWidth, float radius, bool shadow = false)
        {
            if (!IsRepaint)
                return;
            if (shadow)
                DrawRounded(R(x, y + 3f, w, h), Palette.Shadow, Palette.Shadow, 0f, radius);
            DrawRounded(R(x, y, w, h), fill, border, borderWidth, radius);
        }

        public void Panel(Rect d, Color fill, Color border, float borderWidth, float radius, bool shadow = false) =>
            Panel(d.x, d.y, d.width, d.height, fill, border, borderWidth, radius, shadow);

        /// <summary>Card with a dashed border (locked items on the start screen).</summary>
        public void DashedPanel(float x, float y, float w, float h, Color fill, Color dash, float radius)
        {
            if (!IsRepaint)
                return;
            DrawRounded(R(x, y, w, h), fill, fill, 0f, radius);
            const float on = 6f, off = 4f, width = 2f;
            for (float dx = x + radius; dx < x + w - radius; dx += on + off)
            {
                float len = Mathf.Min(on, x + w - radius - dx);
                Fill(dx, y, len, width, dash);
                Fill(dx, y + h - width, len, width, dash);
            }

            for (float dy = y + radius; dy < y + h - radius; dy += on + off)
            {
                float len = Mathf.Min(on, y + h - radius - dy);
                Fill(x, dy, width, len, dash);
                Fill(x + w - width, dy, width, len, dash);
            }

            // rounded corners as thin arcs
            for (int corner = 0; corner < 4; corner++)
            {
                float cx = corner % 2 == 0 ? x + radius : x + w - radius;
                float cy = corner < 2 ? y + radius : y + h - radius;
                float start = corner switch { 0 => 180f, 1 => 270f, 2 => 90f, _ => 0f };
                for (int i = 0; i < 6; i += 2)
                {
                    float a0 = (start + i * 15f) * Mathf.Deg2Rad, a1 = (start + (i + 1) * 15f) * Mathf.Deg2Rad;
                    Line(new Vector2(cx + Mathf.Cos(a0) * (radius - 1f), cy + Mathf.Sin(a0) * (radius - 1f)),
                        new Vector2(cx + Mathf.Cos(a1) * (radius - 1f), cy + Mathf.Sin(a1) * (radius - 1f)), width, dash);
                }
            }
        }

        public void Fill(float x, float y, float w, float h, Color color)
        {
            if (!IsRepaint)
                return;
            var old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(R(x, y, w, h), Texture2D.whiteTexture);
            GUI.color = old;
        }

        /// <summary>A straight line between two design points.</summary>
        public void Line(Vector2 a, Vector2 b, float width, Color color)
        {
            if (!IsRepaint)
                return;
            var pa = Origin + a * S;
            var pb = Origin + b * S;
            float length = (pb - pa).magnitude;
            if (length < 0.5f)
                return;
            float angle = Mathf.Atan2(pb.y - pa.y, pb.x - pa.x) * Mathf.Rad2Deg;
            var matrix = GUI.matrix;
            GUIUtility.RotateAroundPivot(angle, pa);
            var old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(new Rect(pa.x, pa.y - width * S * 0.5f, length, width * S), Texture2D.whiteTexture);
            GUI.color = old;
            GUI.matrix = matrix;
        }

        public void Image(float x, float y, float w, float h, Texture tex, Color? tint = null)
        {
            if (!IsRepaint || tex == null)
                return;
            var old = GUI.color;
            GUI.color = tint ?? Color.white;
            GUI.DrawTexture(R(x, y, w, h), tex, ScaleMode.StretchToFill, true);
            GUI.color = old;
        }

        /// <summary>Draws a texture rotated about a pivot (all in design units).</summary>
        public void ImageRotated(Rect design, Vector2 pivot, float degrees, Texture tex, float alpha = 1f)
        {
            if (!IsRepaint || tex == null)
                return;
            var matrix = GUI.matrix;
            GUIUtility.RotateAroundPivot(degrees, Origin + pivot * S);
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTexture(R(design), tex, ScaleMode.StretchToFill, true);
            GUI.color = old;
            GUI.matrix = matrix;
        }

        public void Icon(Icon icon, float x, float y, float size, Color color) => Image(x, y, size, size, Art.GetIcon(icon), color);

        /// <summary>An invisible hit area; true when tapped.</summary>
        public bool Hit(float x, float y, float w, float h) => GUI.Button(R(x, y, w, h), GUIContent.none, GUIStyle.none);

        // ---------------------------------------------------------------- composite widgets

        public bool AmberButton(float x, float y, float w, float h, string label, FontKind font = FontKind.Heading, float size = 13f, float radius = 16f)
        {
            Panel(x, y, w, h, Palette.Amber, Palette.Shadow, 2.5f, radius, true);
            Text(x, y, w, h, label, Style(font, size, Palette.DarkText, TextAnchor.MiddleCenter));
            return Hit(x, y, w, h);
        }

        public bool DarkButton(float x, float y, float w, float h, string label, FontKind font = FontKind.Heading, float size = 13f, float radius = 16f)
        {
            Panel(x, y, w, h, Palette.Card, Palette.CardBorder, 2f, radius, true);
            Text(x, y, w, h, label, Style(font, size, Palette.Text, TextAnchor.MiddleCenter));
            return Hit(x, y, w, h);
        }

        public bool IconButton(float x, float y, float size, Icon icon)
        {
            Panel(x, y, size, size, Palette.Card, Palette.CardBorder, 2f, 14f, true);
            Icon(icon, x + (size - 20f) * 0.5f, y + (size - 20f) * 0.5f, 20f, Palette.Text);
            return Hit(x, y, size, size);
        }

        /// <summary>Rounded pill with an optional icon; returns its width.</summary>
        public float Pill(float xRight, float y, string text, Icon? icon, Color fill, Color border, Color textColor, float height = 30f)
        {
            var style = Style(FontKind.Strong, 12f, textColor, TextAnchor.MiddleLeft);
            float iconSize = icon.HasValue ? 15f : 0f;
            float gap = icon.HasValue ? 5f : 0f;
            float w = 10f + iconSize + gap + Measure(text, style) + 10f + 4f;
            float x = xRight - w;
            Panel(x, y, w, height, fill, border, 2f, height * 0.5f);
            if (icon.HasValue)
                Icon(icon.Value, x + 12f, y + (height - iconSize) * 0.5f, iconSize, textColor);
            Text(x + 12f + iconSize + gap, y, w, height, text, style);
            return w;
        }

        /// <summary>The ring gauges from the colony screen: dark disc, track and a coloured arc from 12 o'clock.</summary>
        public void Gauge(float x, float y, float size, float fraction, Color color, string value)
        {
            int pct = Mathf.RoundToInt(Mathf.Clamp01(fraction) * 100f);
            string key = $"{ColorUtility.ToHtmlStringRGB(color)}|{pct}";
            if (!gauges.TryGetValue(key, out var tex))
            {
                int px = Mathf.CeilToInt(64f * S);
                var r = new Raster(px, px, 0f, 0f, px / 64f);
                var c = new Vector2(32f, 32f);
                r.Circle(c, 29f, Palette.Card);
                r.Ring(c, 29f, 2f, Palette.CardBorder);
                r.Ring(c, 24f, 7f, Palette.CardBorder);
                if (pct > 0)
                {
                    var arc = new List<Vector2>();
                    int steps = Mathf.Max(2, pct);
                    for (int i = 0; i <= steps; i++)
                    {
                        float a = Mathf.PI * 0.5f - (pct / 100f) * Mathf.PI * 2f * i / steps;
                        arc.Add(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 24f);
                    }

                    r.Polyline(arc, 7f, color);
                }

                tex = r.ToTexture("Gauge");
                gauges[key] = tex;
            }

            Image(x, y, size, size, tex);
            Text(x, y, size, size, value, Style(FontKind.Heading, 12f, Palette.Text, TextAnchor.MiddleCenter));
        }

        /// <summary>A cream label on the formicarium with a leader line and a dot at <paramref name="anchor"/>.</summary>
        public void MapLabel(Vector2 anchor, Vector2 pillCentre, string text, Color fill)
        {
            var style = Style(FontKind.Strong, 11.5f, Palette.Ink, TextAnchor.MiddleCenter);
            float w = Measure(text, style) + 24f;
            const float h = 24f;
            var pill = new Rect(pillCentre.x - w * 0.5f, pillCentre.y - h * 0.5f, w, h);
            var attach = new Vector2(pill.center.x, anchor.y < pill.center.y ? pill.yMin : pill.yMax);
            Line(attach, anchor, 1.6f, Palette.Text);
            Panel(pill, fill, Palette.Ink, 2f, 12f);
            Text(pill.x, pill.y, pill.width, pill.height, text, style);
            DotAt(anchor);
        }

        public void DotAt(Vector2 anchor)
        {
            if (!IsRepaint)
                return;
            DrawRounded(R(anchor.x - 4.8f, anchor.y - 4.8f, 9.6f, 9.6f), Palette.Amber, Palette.Ink, 1.6f, 4.8f);
        }

        // ---------------------------------------------------------------- rounded-rectangle textures

        void DrawRounded(Rect screenRect, Color fill, Color border, float borderWidth, float radius)
        {
            int r = Mathf.Max(0, Mathf.RoundToInt(radius * S));
            r = Mathf.Min(r, Mathf.FloorToInt(Mathf.Min(screenRect.width, screenRect.height) * 0.5f));
            float bw = borderWidth * S;
            // the 9-slice corners must hold both the curve and the border
            int corner = Mathf.Max(r, Mathf.CeilToInt(bw) + 1);
            string key = $"{r}|{bw:0.0}|{ColorUtility.ToHtmlStringRGBA(fill)}|{ColorUtility.ToHtmlStringRGBA(border)}";
            if (!panels.TryGetValue(key, out var style))
            {
                int size = 2 * corner + 4;
                var raster = new Raster(size, size, 0f, 0f, 1f);
                var box = new Rect(0f, 0f, size, size);
                raster.Fill(p => Raster.SdRoundBox(p, box, r), bw > 0f ? border : fill, box);
                if (bw > 0f)
                {
                    var inner = new Rect(bw, bw, size - 2f * bw, size - 2f * bw);
                    raster.Fill(p => Raster.SdRoundBox(p, inner, Mathf.Max(0f, r - bw)), fill, inner);
                }

                style = new GUIStyle { normal = { background = raster.ToTexture("Panel") }, border = new RectOffset(corner + 2, corner + 2, corner + 2, corner + 2) };
                panels[key] = style;
            }

            style.Draw(screenRect, false, false, false, false);
        }
    }
}
