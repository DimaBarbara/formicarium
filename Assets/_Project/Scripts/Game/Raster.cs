using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Formicarium.Game
{
    /// <summary>
    /// A small anti-aliased software painter: shapes are signed-distance functions composited in order,
    /// like an SVG. Used to draw every texture in the game from code. Coordinates are in "units"
    /// (world units, or SVG units of the mockups) with y up.
    /// </summary>
    public sealed class Raster
    {
        readonly float ox;
        readonly float oy;
        readonly float ppu;

        public Raster(int width, int height, float originX, float originY, float pixelsPerUnit)
        {
            Width = width;
            Height = height;
            ox = originX;
            oy = originY;
            ppu = pixelsPerUnit;
            Pixels = new Color[width * height];
        }

        public static Raster ForBounds(Rect bounds, float pixelsPerUnit) =>
            new Raster(Mathf.CeilToInt(bounds.width * pixelsPerUnit), Mathf.CeilToInt(bounds.height * pixelsPerUnit),
                bounds.xMin, bounds.yMin, pixelsPerUnit);

        public int Width { get; }
        public int Height { get; }
        public Color[] Pixels { get; }
        public float PixelsPerUnit => ppu;
        public Rect Bounds => new Rect(ox, oy, Width / ppu, Height / ppu);

        public Vector2 PixelCenter(int x, int y) => new Vector2(ox + (x + 0.5f) / ppu, oy + (y + 0.5f) / ppu);

        /// <summary>Paints <paramref name="color"/> where <paramref name="sdf"/> &lt; 0, anti-aliased over one pixel.</summary>
        public void Fill(Func<Vector2, float> sdf, Color color, Rect bbox)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt((bbox.xMin - ox) * ppu) - 1);
            int x1 = Mathf.Min(Width - 1, Mathf.CeilToInt((bbox.xMax - ox) * ppu) + 1);
            int y0 = Mathf.Max(0, Mathf.FloorToInt((bbox.yMin - oy) * ppu) - 1);
            int y1 = Mathf.Min(Height - 1, Mathf.CeilToInt((bbox.yMax - oy) * ppu) + 1);
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                float coverage = Mathf.Clamp01(0.5f - sdf(PixelCenter(x, y)) * ppu);
                if (coverage > 0f)
                    Blend(y * Width + x, color, coverage);
            }
        }

        public void Blend(int index, Color color, float coverage)
        {
            float a = color.a * coverage;
            if (a <= 0f)
                return;
            var dst = Pixels[index];
            float outA = a + dst.a * (1f - a);
            if (outA <= 1e-5f)
                return;
            Pixels[index] = new Color(
                (color.r * a + dst.r * dst.a * (1f - a)) / outA,
                (color.g * a + dst.g * dst.a * (1f - a)) / outA,
                (color.b * a + dst.b * dst.a * (1f - a)) / outA,
                outA);
        }

        // ---------------------------------------------------------------- shapes

        public void Circle(Vector2 c, float r, Color color) =>
            Fill(p => (p - c).magnitude - r, color, Box(c, new Vector2(r, r)));

        public void Ring(Vector2 c, float r, float width, Color color) =>
            Fill(p => Mathf.Abs((p - c).magnitude - r) - width * 0.5f, color, Box(c, Vector2.one * (r + width)));

        public void Ellipse(Vector2 c, Vector2 r, float degrees, Color color)
        {
            var (cos, sin) = Rotation(degrees);
            Fill(p => SdEllipse(Unrotate(p - c, cos, sin), r), color, Box(c, Vector2.one * Mathf.Max(r.x, r.y)));
        }

        public void EllipseStroke(Vector2 c, Vector2 r, float degrees, float width, Color color)
        {
            var (cos, sin) = Rotation(degrees);
            Fill(p => Mathf.Abs(SdEllipse(Unrotate(p - c, cos, sin), r)) - width * 0.5f, color,
                Box(c, Vector2.one * (Mathf.Max(r.x, r.y) + width)));
        }

        /// <summary>Filled ellipse with an outline drawn across its edge, like SVG fill + stroke.</summary>
        public void EllipseOutlined(Vector2 c, Vector2 r, float degrees, Color fill, Color stroke, float width)
        {
            Ellipse(c, r, degrees, fill);
            if (width > 0f)
                EllipseStroke(c, r, degrees, width, stroke);
        }

        public void Line(Vector2 a, Vector2 b, float width, Color color) =>
            Fill(p => SdSegment(p, a, b) - width * 0.5f, color, Bounds2(new[] { a, b }, width));

        public void Polyline(IList<Vector2> points, float width, Color color)
        {
            Fill(p =>
            {
                float d = float.MaxValue;
                for (int i = 1; i < points.Count; i++)
                    d = Mathf.Min(d, SdSegment(p, points[i - 1], points[i]));
                return d - width * 0.5f;
            }, color, Bounds2(points, width));
        }

        public void Polygon(IList<Vector2> points, Color color) =>
            Fill(p => SdPolygon(p, points), color, Bounds2(points, 0f));

        public void PolygonStroke(IList<Vector2> points, float width, Color color) =>
            Fill(p => Mathf.Abs(SdPolygon(p, points)) - width * 0.5f, color, Bounds2(points, width));

        public void RoundRect(Rect r, float radius, Color color) =>
            Fill(p => SdRoundBox(p, r, radius), color, r);

        public void RoundRectStroke(Rect r, float radius, float width, Color color) =>
            Fill(p => Mathf.Abs(SdRoundBox(p, r, radius)) - width * 0.5f, color,
                new Rect(r.x - width, r.y - width, r.width + 2f * width, r.height + 2f * width));

        // ---------------------------------------------------------------- output

        public Texture2D ToTexture(string name, bool readable = false)
        {
            var tex = new Texture2D(Width, Height, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };
            tex.SetPixels(Pixels);
            tex.Apply(false, !readable);
            return tex;
        }

        /// <summary>Sprite whose pivot is the given point in raster units and whose size is measured in <paramref name="unitsPerRasterUnit"/>.</summary>
        public Sprite ToSprite(string name, Vector2 pivotUnits, float unitsPerRasterUnit = 1f)
        {
            var tex = ToTexture(name);
            var pivot = new Vector2((pivotUnits.x - ox) * ppu / Width, (pivotUnits.y - oy) * ppu / Height);
            var sprite = Sprite.Create(tex, new Rect(0, 0, Width, Height), pivot, ppu / unitsPerRasterUnit, 0, SpriteMeshType.FullRect);
            sprite.name = name;
            return sprite;
        }

        // ---------------------------------------------------------------- signed distance functions

        public static float SdEllipse(Vector2 p, Vector2 r)
        {
            float k0 = new Vector2(p.x / r.x, p.y / r.y).magnitude;
            float k1 = new Vector2(p.x / (r.x * r.x), p.y / (r.y * r.y)).magnitude;
            if (k1 < 1e-6f)
                return -Mathf.Min(r.x, r.y);
            return k0 * (k0 - 1f) / k1;
        }

        public static float SdSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            var pa = p - a;
            var ba = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(1e-8f, ba.sqrMagnitude));
            return (pa - ba * t).magnitude;
        }

        public static float SdPolygon(Vector2 p, IList<Vector2> v)
        {
            int n = v.Count;
            float d = Vector2.Dot(p - v[0], p - v[0]);
            float s = 1f;
            for (int i = 0, j = n - 1; i < n; j = i, i++)
            {
                var e = v[j] - v[i];
                var w = p - v[i];
                var b = w - e * Mathf.Clamp01(Vector2.Dot(w, e) / Mathf.Max(1e-8f, Vector2.Dot(e, e)));
                d = Mathf.Min(d, Vector2.Dot(b, b));
                bool c1 = p.y >= v[i].y, c2 = p.y < v[j].y, c3 = e.x * w.y > e.y * w.x;
                if ((c1 && c2 && c3) || (!c1 && !c2 && !c3))
                    s = -s;
            }

            return s * Mathf.Sqrt(d);
        }

        public static float SdRoundBox(Vector2 p, Rect r, float radius)
        {
            var c = r.center;
            var half = new Vector2(r.width * 0.5f - radius, r.height * 0.5f - radius);
            var q = new Vector2(Mathf.Abs(p.x - c.x) - half.x, Mathf.Abs(p.y - c.y) - half.y);
            return new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - radius;
        }

        static (float cos, float sin) Rotation(float degrees)
        {
            float rad = degrees * Mathf.Deg2Rad;
            return (Mathf.Cos(rad), Mathf.Sin(rad));
        }

        static Vector2 Unrotate(Vector2 v, float cos, float sin) => new Vector2(v.x * cos + v.y * sin, -v.x * sin + v.y * cos);

        static Rect Box(Vector2 c, Vector2 half) => new Rect(c - half, half * 2f);

        static Rect Bounds2(IList<Vector2> points, float pad)
        {
            Vector2 min = points[0], max = points[0];
            foreach (var p in points)
            {
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }

            return new Rect(min - Vector2.one * pad, max - min + Vector2.one * (2f * pad));
        }
    }

    /// <summary>Reads absolute SVG path data (M, L, H, V, C, Q, Z) into polylines, flipping y so SVG "down" becomes "up".</summary>
    public static class SvgPath
    {
        public static List<List<Vector2>> Parse(string d, int samplesPerCurve = 10, bool flipY = true)
        {
            var result = new List<List<Vector2>>();
            List<Vector2> current = null;
            var tokens = Tokenise(d);
            int i = 0;
            char command = 'M';
            Vector2 pen = Vector2.zero, start = Vector2.zero;

            float Next() => float.Parse(tokens[i++], CultureInfo.InvariantCulture);
            Vector2 Point() => new Vector2(Next(), Next());

            while (i < tokens.Count)
            {
                if (char.IsLetter(tokens[i][0]))
                    command = tokens[i++][0];

                switch (command)
                {
                    case 'M':
                        pen = start = Point();
                        current = new List<Vector2> { pen };
                        result.Add(current);
                        command = 'L';
                        break;
                    case 'L':
                        pen = Point();
                        current.Add(pen);
                        break;
                    case 'H':
                        pen = new Vector2(Next(), pen.y);
                        current.Add(pen);
                        break;
                    case 'V':
                        pen = new Vector2(pen.x, Next());
                        current.Add(pen);
                        break;
                    case 'C':
                    {
                        var c1 = Point();
                        var c2 = Point();
                        var end = Point();
                        for (int s = 1; s <= samplesPerCurve; s++)
                        {
                            float t = s / (float)samplesPerCurve, u = 1f - t;
                            current.Add(u * u * u * pen + 3f * u * u * t * c1 + 3f * u * t * t * c2 + t * t * t * end);
                        }

                        pen = end;
                        break;
                    }
                    case 'Q':
                    {
                        var c = Point();
                        var end = Point();
                        for (int s = 1; s <= samplesPerCurve; s++)
                        {
                            float t = s / (float)samplesPerCurve, u = 1f - t;
                            current.Add(u * u * pen + 2f * u * t * c + t * t * end);
                        }

                        pen = end;
                        break;
                    }
                    case 'Z':
                    case 'z':
                        if (current != null && current.Count > 0 && current[current.Count - 1] != start)
                            current.Add(start);
                        pen = start;
                        command = 'M';
                        if (i < tokens.Count && !char.IsLetter(tokens[i][0]))
                            i = tokens.Count;
                        break;
                    default:
                        throw new FormatException($"Unsupported SVG path command '{command}'.");
                }
            }

            if (flipY)
                foreach (var poly in result)
                    for (int k = 0; k < poly.Count; k++)
                        poly[k] = new Vector2(poly[k].x, -poly[k].y);
            return result;
        }

        static List<string> Tokenise(string d)
        {
            var tokens = new List<string>();
            int i = 0;
            while (i < d.Length)
            {
                char c = d[i];
                if (char.IsLetter(c) && c != 'e' && c != 'E')
                {
                    tokens.Add(c.ToString());
                    i++;
                }
                else if (c == '-' || c == '.' || char.IsDigit(c))
                {
                    int start = i++;
                    bool dot = c == '.';
                    while (i < d.Length)
                    {
                        char k = d[i];
                        if (char.IsDigit(k)) i++;
                        else if (k == '.' && !dot) { dot = true; i++; }
                        else if ((k == 'e' || k == 'E')) { i++; if (i < d.Length && (d[i] == '-' || d[i] == '+')) i++; }
                        else break;
                    }

                    tokens.Add(d.Substring(start, i - start));
                }
                else
                {
                    i++;
                }
            }

            return tokens;
        }
    }
}
