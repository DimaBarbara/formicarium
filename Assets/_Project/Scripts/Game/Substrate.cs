using UnityEngine;

namespace Formicarium.Game
{
    public enum SubstrateKind
    {
        Moss,
        Lava,
        Oak
    }

    /// <summary>The printed acrylic board finishes from the start screen: moss, lava and oak.</summary>
    public sealed class Substrate
    {
        static readonly Color[] MossDots =
        {
            Palette.Hex(0x4B6A24), Palette.Hex(0xA8C761), Palette.Hex(0x7FA33F),
            Palette.Hex(0x3F5A1E), Palette.Hex(0x93B84E), Palette.Hex(0x6C8F35)
        };

        Substrate(SubstrateKind kind, string name, Color top, Color side, Color wall)
        {
            Kind = kind;
            Name = name;
            Top = top;
            Side = side;
            Wall = wall;
        }

        public SubstrateKind Kind { get; }
        public string Name { get; }
        public Color Top { get; }
        public Color Side { get; }

        /// <summary>Colour of the carved cavity walls.</summary>
        public Color Wall { get; }

        public static readonly Substrate Moss = new Substrate(SubstrateKind.Moss, "Мох", Palette.Hex(0x5F7F30), Palette.Hex(0x4A6324), Palette.Hex(0x2F4214));
        public static readonly Substrate Lava = new Substrate(SubstrateKind.Lava, "Лава", Palette.Hex(0xE9772C), Palette.Hex(0xB4501C), Palette.Hex(0x7A2E10));
        public static readonly Substrate Oak = new Substrate(SubstrateKind.Oak, "Дуб", Palette.Hex(0xC98C50), Palette.Hex(0x9A6233), Palette.Hex(0x6E4220));

        public static readonly Substrate[] All = { Moss, Lava, Oak };

        public static Substrate Get(SubstrateKind kind) => All[(int)kind];

        /// <summary>Printed pattern at a point of the board (units of ~30 mockup pixels).</summary>
        public Color Pattern(Vector2 p)
        {
            var col = Top;
            switch (Kind)
            {
                case SubstrateKind.Moss:
                    col = Dots(p, col, 0.3f, 0.9f, 0.05f, 0.18f, (h, c) => MossDots[(int)(h * MossDots.Length) % MossDots.Length].WithAlpha(0.85f));
                    break;
                case SubstrateKind.Lava:
                    col = Dots(p, col, 0.45f, 0.8f, 0.11f, 0.33f, (h, c) => Palette.Hex(0xF6A547, 0.55f));
                    col = Dots(p + new Vector2(17.3f, 5.1f), col, 0.6f, 0.22f, 0.05f, 0.13f, (h, c) => Palette.Hex(0x7B2B0E, 0.8f));
                    break;
                default:
                    col = Grain(p, col);
                    break;
            }

            return col;
        }

        static Color Dots(Vector2 p, Color col, float cell, float chance, float rMin, float rMax, System.Func<float, Color, Color> colour)
        {
            int cx = Mathf.FloorToInt(p.x / cell), cy = Mathf.FloorToInt(p.y / cell);
            for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                int gx = cx + dx, gy = cy + dy;
                if (Hash(gx, gy, 1) > chance)
                    continue;
                var centre = new Vector2((gx + Hash(gx, gy, 2)) * cell, (gy + Hash(gx, gy, 3)) * cell);
                float r = Mathf.Lerp(rMin, rMax, Hash(gx, gy, 4));
                float d = (p - centre).magnitude - r;
                if (d < 0.01f)
                {
                    var dot = colour(Hash(gx, gy, 5), col);
                    float a = dot.a * Mathf.Clamp01(0.5f - d / 0.012f);
                    col = Color.Lerp(col, new Color(dot.r, dot.g, dot.b, 1f), a);
                }
            }

            return col;
        }

        static Color Grain(Vector2 p, Color col)
        {
            var line = Palette.Hex(0xA3672F);
            const float spacing = 0.4f;
            int k = Mathf.FloorToInt(p.y / spacing);
            for (int j = k - 1; j <= k + 1; j++)
            {
                float y = j * spacing + 0.06f * Mathf.Sin(p.x * 1.1f + j * 2.3f) + 0.03f * Mathf.Sin(p.x * 3.7f + j);
                float d = Mathf.Abs(p.y - y) - 0.02f;
                col = Color.Lerp(col, line, 0.6f * Mathf.Clamp01(0.5f - d / 0.012f));
            }

            const float knotCell = 2.4f;
            int kx = Mathf.FloorToInt(p.x / knotCell), ky = Mathf.FloorToInt(p.y / knotCell);
            if (Hash(kx, ky, 7) < 0.5f)
            {
                var c = new Vector2((kx + 0.2f + 0.6f * Hash(kx, ky, 8)) * knotCell, (ky + 0.2f + 0.6f * Hash(kx, ky, 9)) * knotCell);
                float d = Mathf.Abs(Raster.SdEllipse(p - c, new Vector2(0.6f, 0.24f))) - 0.02f;
                col = Color.Lerp(col, Palette.Hex(0x8E5726), 0.7f * Mathf.Clamp01(0.5f - d / 0.012f));
            }

            return col;
        }

        public static float Hash(int x, int y, int salt)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + salt * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
            }
        }
    }
}
