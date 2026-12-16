using UnityEngine;

namespace Formicarium.Game
{
    /// <summary>Draws every sprite in code with small signed-distance shapes; no imported art.</summary>
    public static class SpriteFactory
    {
        /// <summary>Pixels per world unit for ant sprites: a 64 px worker is 0.3 units long.</summary>
        const float AntPixelsPerUnit = 213f;

        static Sprite white;

        public static Sprite White
        {
            get
            {
                if (white == null)
                {
                    var tex = NewTexture(4, 4, "White");
                    var pixels = new Color32[16];
                    for (int i = 0; i < pixels.Length; i++)
                        pixels[i] = new Color32(255, 255, 255, 255);
                    tex.SetPixels32(pixels);
                    tex.Apply();
                    white = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f, 0, SpriteMeshType.FullRect);
                }

                return white;
            }
        }

        /// <summary>Vertical alpha ramp, opaque at the bottom. 1 x 1 world unit, pivot at the bottom.</summary>
        public static Sprite VerticalFade()
        {
            const int size = 64;
            var tex = NewTexture(size, size, "Fade");
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                byte a = (byte)(255f * Mathf.Pow(1f - y / (size - 1f), 2f));
                for (int x = 0; x < size; x++)
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0f), size, 0, SpriteMeshType.FullRect);
        }

        /// <summary>Top-down ant silhouette facing +x. Two leg poses give a walking cycle.</summary>
        public static Sprite Ant(bool queen, int legPhase)
        {
            int w = queen ? 84 : 64;
            int h = queen ? 52 : 40;
            var pixels = new Color[w * h];
            var c = new Vector2(w * 0.5f, h * 0.5f);
            float swing = legPhase == 0 ? 2.5f : -2.5f;

            Color body = queen ? Palette.QueenBody : Palette.AntBody;
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f) - c;
                float gaster = queen
                    ? Ellipse(p, new Vector2(-19f, 0f), new Vector2(17f, 10.5f))
                    : Ellipse(p, new Vector2(-13f, 0f), new Vector2(10.5f, 7.5f));
                float petiole = Ellipse(p, new Vector2(queen ? 0f : -2f, 0f), new Vector2(3f, 2.4f));
                float thorax = queen
                    ? Ellipse(p, new Vector2(8f, 0f), new Vector2(9f, 6f))
                    : Ellipse(p, new Vector2(4f, 0f), new Vector2(6.5f, 4.2f));
                float head = queen
                    ? Ellipse(p, new Vector2(22f, 0f), new Vector2(7f, 7f))
                    : Ellipse(p, new Vector2(16f, 0f), new Vector2(6.2f, 6f));

                float legs = float.MaxValue;
                float hipX = queen ? 8f : 4f;
                for (int i = -1; i <= 1; i++)
                {
                    float phase = (i == 0 ? -swing : swing);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        var hip = new Vector2(hipX + i * 3f, 0f);
                        var knee = hip + new Vector2(i * 6f + phase * side, side * (queen ? 10f : 8f));
                        var foot = knee + new Vector2(i * 7f + phase * side * 0.5f, side * (queen ? 9f : 8f));
                        legs = Mathf.Min(legs, Segment(p, hip, knee) - 0.9f, Segment(p, knee, foot) - 0.75f);
                    }
                }

                float headX = queen ? 22f : 16f;
                float antennae = float.MaxValue;
                for (int side = -1; side <= 1; side += 2)
                {
                    var a0 = new Vector2(headX + 3f, side * 3f);
                    var a1 = new Vector2(headX + 7f, side * 8f);
                    var a2 = new Vector2(headX + 13f, side * 6.5f);
                    antennae = Mathf.Min(antennae, Segment(p, a0, a1) - 0.7f, Segment(p, a1, a2) - 0.6f);
                }

                float mandibles = Segment(p, new Vector2(headX + 5f, -2f), new Vector2(headX + 8f, 0f)) - 1f;
                mandibles = Mathf.Min(mandibles, Segment(p, new Vector2(headX + 5f, 2f), new Vector2(headX + 8f, 0f)) - 1f);

                float trunk = Mathf.Min(Mathf.Min(gaster, petiole), thorax);
                float all = Mathf.Min(Mathf.Min(trunk, head), Mathf.Min(Mathf.Min(legs, antennae), mandibles));

                Color col = all == head || all == mandibles ? Palette.AntHead : all == trunk ? body : Palette.AntLegs;
                // soft sheen along the back so dark ants read on dark ground
                if (trunk < 0f && p.y > 0f)
                    col = Color.Lerp(col, Palette.AmberDim, 0.12f * Mathf.Clamp01(p.y / 6f));

                float alpha = Mathf.Clamp01(0.5f - all);
                float outline = Mathf.Clamp01(1f - Mathf.Abs(all - 0.9f) / 1.1f) * (queen ? 0.85f : 0.6f);
                Color result = col;
                result.a = alpha;
                if (alpha < 1f)
                {
                    var rim = Palette.AmberRim;
                    rim.a = outline * (1f - alpha);
                    result = Over(result, rim);
                }

                pixels[y * w + x] = result;
            }

            return ToSprite(pixels, w, h, queen ? "Queen" : "Worker", AntPixelsPerUnit);
        }

        public static Sprite Seed()
        {
            const int w = 22, h = 16;
            var pixels = new Color[w * h];
            var c = new Vector2(w * 0.5f, h * 0.5f);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f) - c;
                float d = Ellipse(p, Vector2.zero, new Vector2(9.5f, 6.5f));
                Color col = Color.Lerp(Palette.Seed, Palette.SeedDark, Mathf.Clamp01((d + 4f) / 4f));
                if (p.y > 1.5f && p.x < 2f)
                    col = Color.Lerp(col, Color.white, 0.25f);
                col.a = Mathf.Clamp01(0.5f - d);
                pixels[y * w + x] = col;
            }

            return ToSprite(pixels, w, h, "Seed", 240f);
        }

        public static Sprite Brood(int stage)
        {
            // 0 egg, 1 larva, 2 pupa
            Vector2 radius = stage switch
            {
                0 => new Vector2(5f, 3.6f),
                1 => new Vector2(9f, 6.5f),
                _ => new Vector2(12f, 6f)
            };
            int w = Mathf.CeilToInt(radius.x * 2f + 4f), h = Mathf.CeilToInt(radius.y * 2f + 4f);
            var pixels = new Color[w * h];
            var c = new Vector2(w * 0.5f, h * 0.5f);
            Color baseColor = stage == 2 ? Palette.Pupa : Palette.Brood;
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f) - c;
                float d = Ellipse(p, Vector2.zero, radius);
                Color col = Color.Lerp(baseColor, baseColor * 0.75f, Mathf.Clamp01((d + 3f) / 3f));
                if (stage == 1 && Mathf.Repeat(p.x + 20f, 4f) < 0.9f)
                    col *= 0.9f;
                if (stage == 2 && p.x > radius.x * 0.45f)
                    col = Color.Lerp(col, Palette.SeedDark, 0.35f);
                col.a = Mathf.Clamp01(0.5f - d);
                pixels[y * w + x] = col;
            }

            return ToSprite(pixels, w, h, "Brood" + stage, 200f);
        }

        public static Sprite Ring()
        {
            const int size = 96;
            var pixels = new Color[size * size];
            float r = size * 0.5f - 4f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Abs(new Vector2(x + 0.5f - size * 0.5f, y + 0.5f - size * 0.5f).magnitude - r);
                var col = Palette.Amber;
                col.a = Mathf.Clamp01(2.2f - d);
                pixels[y * size + x] = col;
            }

            return ToSprite(pixels, size, size, "Ring", size / 0.55f);
        }

        // ---------------------------------------------------------------- helpers

        public static float Ellipse(Vector2 p, Vector2 centre, Vector2 radius)
        {
            var q = new Vector2((p.x - centre.x) / radius.x, (p.y - centre.y) / radius.y);
            return (q.magnitude - 1f) * Mathf.Min(radius.x, radius.y);
        }

        public static float Segment(Vector2 p, Vector2 a, Vector2 b)
        {
            var pa = p - a;
            var ba = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(1e-6f, ba.sqrMagnitude));
            return (pa - ba * t).magnitude;
        }

        static Color Over(Color top, Color bottom)
        {
            float a = top.a + bottom.a * (1f - top.a);
            if (a <= 1e-5f)
                return Color.clear;
            Color c = (top * top.a + bottom * bottom.a * (1f - top.a)) / a;
            c.a = a;
            return c;
        }

        static Sprite ToSprite(Color[] pixels, int w, int h, string name, float pixelsPerUnit)
        {
            var tex = NewTexture(w, h, name);
            tex.SetPixels(pixels);
            tex.Apply();
            var sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), pixelsPerUnit, 0, SpriteMeshType.FullRect);
            sprite.name = name;
            return sprite;
        }

        public static Texture2D NewTexture(int w, int h, string name) => new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            name = name,
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.DontSave
        };
    }
}
