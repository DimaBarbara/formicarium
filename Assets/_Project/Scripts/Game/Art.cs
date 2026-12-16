using System.Collections.Generic;
using UnityEngine;

namespace Formicarium.Game
{
    public enum Icon
    {
        Sun,
        Settings,
        Colony,
        Drop,
        Journal,
        Shop,
        Snowflake,
        Back,
        Lock
    }

    /// <summary>
    /// Every picture in the game, drawn in code from the shapes in the approved mockups
    /// (ant symbols, the magnifier, icons). Results are cached.
    /// </summary>
    public static class Art
    {
        /// <summary>Plane units per unit of the mockup's small ant symbol: a worker is ~0.62 units long.</summary>
        const float AntUnit = 0.0373f;

        static Sprite[] workerFrames, queenFrames;
        static Sprite seed, crumb, protein, egg, larva, pupa, cricket, leftovers, honey, ring;
        static Texture2D background;
        static readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();

        public static Sprite[] WorkerFrames => workerFrames ??= new[] { SmallAnt(false, 0), SmallAnt(false, 1) };
        public static Sprite[] QueenFrames => queenFrames ??= new[] { SmallAnt(true, 0), SmallAnt(true, 1) };

        public static Sprite Seed => seed ??= Oval("Seed", new Vector2(0.085f, 0.055f), Palette.Seed, Palette.SeedEdge, 0.018f);
        public static Sprite Crumb => crumb ??= Oval("Crumb", new Vector2(0.05f, 0.04f), Palette.Crumb, Palette.CrumbEdge, 0.012f);
        public static Sprite Protein => protein ??= Oval("Protein", new Vector2(0.07f, 0.045f), Palette.Cricket, Palette.Ink, 0.015f);
        public static Sprite Egg => egg ??= Oval("Egg", new Vector2(0.055f, 0.04f), Palette.Egg, Palette.EggEdge, 0.012f);
        public static Sprite Larva => larva ??= Oval("Larva", new Vector2(0.09f, 0.055f), Palette.Larva, Palette.LarvaEdge, 0.014f);
        public static Sprite Pupa => pupa ??= Oval("Pupa", new Vector2(0.12f, 0.06f), Palette.Pupa, Palette.PupaEdge, 0.016f);
        public static Sprite Cricket => cricket ??= DrawCricket(false);
        public static Sprite Leftovers => leftovers ??= DrawCricket(true);
        public static Sprite Honey => honey ??= DrawHoney();
        public static Sprite SelectionRing => ring ??= DrawRing();

        public static Texture2D WorkerTexture => WorkerFrames[0].texture;

        // ---------------------------------------------------------------- small ants (map)

        static readonly Vector2[][] WorkerLegs =
        {
            new[] { V(1.5f, -0f), V(2.2f, -4.4f), V(4.6f, -5.6f) },     // front, left
            new[] { V(1f, 0f), V(-1.5f, 4.2f), V(-4f, 5.2f) },          // middle, right
            new[] { V(0f, 0f), V(-3.2f, -3f), V(-6.4f, -3.2f) },        // hind, left
            new[] { V(1.5f, 0f), V(2.2f, 4.4f), V(4.6f, 5.6f) },        // front, right
            new[] { V(1f, 0f), V(-1.5f, -4.2f), V(-4f, -5.2f) },        // middle, left
            new[] { V(0f, 0f), V(-3.2f, 3f), V(-6.4f, 3.2f) }           // hind, right
        };

        static readonly Vector2[][] QueenLegs =
        {
            new[] { V(3f, 0f), V(4f, -6f), V(7f, -7.4f) },
            new[] { V(2f, 0f), V(-1f, 5.6f), V(-4.4f, 7f) },
            new[] { V(0f, 0f), V(-4.6f, -4f), V(-8.8f, -4.4f) },
            new[] { V(3f, 0f), V(4f, 6f), V(7f, 7.4f) },
            new[] { V(2f, 0f), V(-1f, -5.6f), V(-4.4f, -7f) },
            new[] { V(0f, 0f), V(-4.6f, 4f), V(-8.8f, 4.4f) }
        };

        static Vector2 V(float x, float y) => new Vector2(x, y);

        /// <summary>Top-down ant facing +x, after the mockup's "mant"/"mqueen" symbols. Two poses = tripod gait.</summary>
        static Sprite SmallAnt(bool queen, int pose)
        {
            var bounds = queen ? new Rect(-15f, -9f, 31f, 18f) : new Rect(-8f, -7f, 20f, 14f);
            var r = Raster.ForBounds(bounds, 10f);
            var legs = queen ? QueenLegs : WorkerLegs;
            float swing = pose == 0 ? 0.6f : -0.6f;
            for (int i = 0; i < legs.Length; i++)
            {
                float shift = i < 3 ? swing : -swing;
                var leg = legs[i];
                var points = new[] { leg[0], leg[1] + new Vector2(shift * 0.6f, 0f), leg[2] + new Vector2(shift, 0f) };
                r.Polyline(points, queen ? 1.4f : 1.2f, Palette.AntLegs);
            }

            float headX = queen ? 7.6f : 5.2f;
            float antennaBase = queen ? 9.4f : 6.6f;
            for (int side = -1; side <= 1; side += 2)
            {
                var a = queen
                    ? new[] { V(antennaBase, 1.4f * side), V(11.4f, 4.4f * side), V(14f, 3.8f * side) }
                    : new[] { V(antennaBase, 1.2f * side), V(8.2f, 3.6f * side), V(10.2f, 3f * side) };
                r.Polyline(a, queen ? 1.2f : 1.1f, Palette.AntLegs);
            }

            if (queen)
            {
                r.EllipseOutlined(V(-8f, 0f), V(6.4f, 4.6f), 0f, Palette.AntBody, Palette.AntOutline, 0.8f);
                r.Polyline(new[] { V(-11f, -3.6f), V(-10.5f, 0f), V(-11f, 3.6f) }, 0.7f, Palette.QueenStripe);
                r.Polyline(new[] { V(-7.6f, -4.4f), V(-7f, 0f), V(-7.6f, 4.4f) }, 0.7f, Palette.QueenStripe);
                r.Ellipse(V(-9f, 1.8f), V(2.4f, 1.1f), 0f, Palette.QueenHighlight);
                r.Circle(V(-1f, 0f), 1.3f, Palette.AntBody);
                r.EllipseOutlined(V(2.6f, 0f), V(3.4f, 2.3f), 0f, Palette.AntThorax, Palette.AntOutline, 0.5f);
            }
            else
            {
                r.EllipseOutlined(V(-5f, 0f), V(3.7f, 2.9f), 0f, Palette.AntBody, Palette.AntOutline, 0.7f);
                r.Ellipse(V(-5.8f, 1f), V(1.4f, 0.8f), 0f, Palette.AntHighlight);
                r.Circle(V(-1.1f, 0f), 1f, Palette.AntBody);
                r.EllipseOutlined(V(1.3f, 0f), V(2.3f, 1.35f), 0f, Palette.AntThorax, Palette.AntOutline, 0.5f);
            }

            r.EllipseOutlined(V(headX, 0f), queen ? V(3.1f, 2.9f) : V(2.6f, 2.4f), 0f, Palette.AntBody, Palette.AntOutline, 0.7f);
            float m = headX + 2.2f;
            r.Line(V(m, 1f), V(m + 1.2f, 0.3f), 0.8f, Palette.Mandible);
            r.Line(V(m, -1f), V(m + 1.2f, -0.3f), 0.8f, Palette.Mandible);

            return r.ToSprite(queen ? "Queen" : "Worker", Vector2.zero, AntUnit);
        }

        // ---------------------------------------------------------------- items

        static Sprite Oval(string name, Vector2 radius, Color fill, Color edge, float edgeWidth)
        {
            var bounds = new Rect(-radius.x - 0.03f, -radius.y - 0.03f, 2f * radius.x + 0.06f, 2f * radius.y + 0.06f);
            var r = Raster.ForBounds(bounds, 600f);
            r.EllipseOutlined(Vector2.zero, radius, 0f, fill, edge, edgeWidth);
            if (name == "Larva")
                for (int i = -2; i <= 2; i++)
                    r.Line(V(i * 0.03f, -radius.y * 0.7f), V(i * 0.03f, radius.y * 0.7f), 0.006f, Palette.LarvaEdge.WithAlpha(0.6f));
            return r.ToSprite(name, Vector2.zero);
        }

        static Sprite DrawCricket(bool eaten)
        {
            // mockup: ellipse 9 x 3.6, head r 2.6, legs; 1 unit = 1/30 plane unit
            var r = Raster.ForBounds(new Rect(-13f, -10f, 26f, 20f), 12f);
            var body = eaten ? Palette.Hex(0x8C7A5C) : Palette.Cricket;
            if (eaten)
            {
                r.EllipseOutlined(V(-4f, 1f), V(4f, 2.4f), 20f, body, Palette.Ink, 1f);
                r.EllipseOutlined(V(4f, -1.5f), V(3f, 1.8f), -30f, body, Palette.Ink, 1f);
                r.Polyline(new[] { V(-8f, -3f), V(-11f, -7f) }, 1.1f, Palette.Ink);
                r.Polyline(new[] { V(6f, 3f), V(10f, 6f) }, 1.1f, Palette.Ink);
                r.Polyline(new[] { V(0f, -5f), V(3f, -8f) }, 1.1f, Palette.Ink);
            }
            else
            {
                r.Polyline(new[] { V(-4f, -2f), V(-9f, -7f) }, 1.2f, Palette.Ink);
                r.Polyline(new[] { V(2f, -2f), V(6f, -8f) }, 1.2f, Palette.Ink);
                r.Polyline(new[] { V(-2f, 2f), V(-7f, 7f) }, 1.2f, Palette.Ink);
                r.EllipseOutlined(Vector2.zero, V(9f, 3.6f), 0f, body, Palette.Ink, 1f);
                r.EllipseOutlined(V(9f, 0f), V(2.6f, 2.6f), 0f, Palette.CricketHead, Palette.Ink, 0.8f);
            }

            return r.ToSprite(eaten ? "Leftovers" : "Cricket", Vector2.zero, 1f / 30f);
        }

        static Sprite DrawHoney()
        {
            var r = Raster.ForBounds(new Rect(-12.5f, -12.5f, 25f, 25f), 12f);
            r.Circle(Vector2.zero, 11f, Color.white);
            r.Ring(Vector2.zero, 11f, 1.6f, Palette.Ink);
            r.Circle(Vector2.zero, 7.5f, Palette.Honey);
            r.Circle(V(-2.5f, 2.5f), 2f, Palette.HoneyShine);
            return r.ToSprite("Honey", Vector2.zero, 1f / 30f);
        }

        static Sprite DrawRing()
        {
            var r = Raster.ForBounds(new Rect(-18f, -18f, 36f, 36f), 8f);
            r.Ring(Vector2.zero, 14f, 3f, Palette.Amber);
            return r.ToSprite("Ring", Vector2.zero, 1f / 30f);
        }

        // ---------------------------------------------------------------- magnifier (ant screen)

        const string LensWall = "M315.2 163.2 C311.3 189.3 291.6 240.1 275.0 265.7 C258.4 291.2 247.3 309.3 215.9 316.5 C184.4 323.7 118.0 318.7 86.6 308.8 C55.1 298.8 42.4 275.3 27.3 256.9 C12.1 238.5 -5.3 224.8 -4.1 198.5 C-3.0 172.2 13.9 124.3 33.9 99.1 C54.0 73.8 91.1 54.8 116.1 47.0 C141.0 39.3 153.2 42.1 183.7 52.5 C214.1 62.9 276.8 91.0 298.8 109.4 C320.7 127.9 319.2 137.2 315.2 163.2Z";
        const string LensFloor = "M311.1 177.8 C307.2 202.8 288.0 251.5 271.9 276.0 C255.7 300.4 244.8 317.8 214.2 324.6 C183.6 331.5 118.8 326.7 88.2 317.2 C57.5 307.7 45.1 285.2 30.3 267.6 C15.6 250.0 -1.4 236.9 -0.3 211.7 C0.8 186.5 17.3 140.6 36.8 116.4 C56.4 92.2 92.6 74.0 116.9 66.6 C141.2 59.1 153.2 61.9 182.9 71.8 C212.5 81.8 273.7 108.7 295.0 126.3 C316.4 144.0 315.0 152.9 311.1 177.8Z";

        static readonly float[] LensCrumbs =
        {
            90, 194, 1.7f, 156, 262, 2.7f, 207, 208, 3f, 79, 199, 2.8f, 198, 212, 1.7f, 111, 191, 2.1f, 214, 190, 3.3f,
            227, 175, 2.3f, 153, 172, 2.3f, 232, 181, 2.7f, 83, 228, 3.3f, 99, 171, 1.7f, 163, 172, 1.7f, 154, 262, 2.3f,
            136, 234, 1.7f, 170, 187, 2.7f, 242, 175, 2.6f, 175, 185, 2f, 249, 270, 1.7f, 194, 265, 2f, 176, 174, 2.2f,
            188, 229, 3f, 76, 205, 3.2f, 171, 215, 2.3f, 247, 227, 1.5f, 212, 203, 2.4f, 101, 214, 2.1f, 77, 233, 1.7f,
            209, 173, 3.1f, 213, 220, 2.9f
        };

        static readonly float[] LensSeeds = { 60, 210, 20, 88, 238, 70, 236, 214, -30, 250, 250, 10, 214, 262, 60, 46, 240, -10 };

        /// <summary>Inside of the magnifier: substrate, a carved chamber, crumbs and seeds, clipped to a circle. 300 x 300 SVG units.</summary>
        public static Texture2D LensBackground(Substrate substrate) => Cached("lens-" + substrate.Kind, () =>
        {
            var r = new Raster(600, 600, 0f, -300f, 2f);
            r.Fill(p => -1f, substrate.Top, new Rect(0f, -300f, 300f, 300f));
            if (substrate.Kind == SubstrateKind.Oak)
            {
                for (int k = 0; k <= 25; k++)
                {
                    var line = new List<Vector2>();
                    for (int x = 0; x <= 300; x += 10)
                        line.Add(V(x, -(k * 12f + 2.5f * Mathf.Sin(x * 0.021f + k * 1.7f))));
                    r.Polyline(line, 2.4f, Palette.Hex(0xA3672F, 0.6f));
                }
            }
            else
            {
                for (int i = 0; i < r.Pixels.Length; i++)
                {
                    var p = r.PixelCenter(i % r.Width, i / r.Width);
                    r.Pixels[i] = substrate.Pattern(new Vector2(p.x, -p.y) / 70f);
                }
            }

            var wall = SvgPath.Parse(LensWall, 12)[0];
            var floor = SvgPath.Parse(LensFloor, 12)[0];
            r.Polygon(wall, Palette.Hex(0x6E4220));
            r.PolygonStroke(wall, 4f, Palette.Ink);
            r.Polygon(floor, Palette.Cream);

            for (int i = 0; i < LensCrumbs.Length; i += 3)
            {
                var c = V(LensCrumbs[i], -LensCrumbs[i + 1]);
                r.Circle(c, LensCrumbs[i + 2], Palette.Crumb);
                r.Ring(c, LensCrumbs[i + 2], 0.8f, Palette.CrumbEdge);
            }

            for (int i = 0; i < LensSeeds.Length; i += 3)
                r.EllipseOutlined(V(LensSeeds[i], -LensSeeds[i + 1]), V(14f, 9f), -LensSeeds[i + 2], Palette.Seed, Palette.Ink, 2.4f);

            // clip to the lens
            var centre = V(150f, -150f);
            for (int y = 0; y < r.Height; y++)
            for (int x = 0; x < r.Width; x++)
            {
                float d = (r.PixelCenter(x, y) - centre).magnitude - 140f;
                int i = y * r.Width + x;
                var c = r.Pixels[i];
                c.a *= Mathf.Clamp01(0.5f - d * 2f);
                r.Pixels[i] = c;
            }

            return r.ToTexture("LensBackground");
        });

        /// <summary>The magnifier's frame: black rim, amber ring and a glint. Drawn over the lens content.</summary>
        public static Texture2D LensFrame => Cached("lens-frame", () =>
        {
            var r = new Raster(600, 600, 0f, -300f, 2f);
            var c = V(150f, -150f);
            r.Ring(c, 140f, 8f, Palette.Shadow);
            r.Ring(c, 135f, 3f, Palette.Amber);
            var arc = new List<Vector2>();
            float a0 = Mathf.Atan2(70f - 150f, 60f - 150f), a1 = Mathf.Atan2(30f - 150f, 120f - 150f);
            for (int i = 0; i <= 16; i++)
            {
                float a = Mathf.Lerp(a0, a1, i / 16f);
                arc.Add(V(150f + Mathf.Cos(a) * 121f, -(150f + Mathf.Sin(a) * 121f)));
            }

            r.Polyline(arc, 8f, new Color(1f, 1f, 1f, 0.5f));
            return r.ToTexture("LensFrame");
        });

        /// <summary>Area covered by <see cref="BigAnt"/>, in the mockup's units with y up; the ant's origin is (0, 0).</summary>
        public static readonly Rect BigAntBounds = new Rect(-80f, -95f, 160f, 240f);

        /// <summary>The close-up harvester ant from the ant screen, head up (towards +y).</summary>
        public static Texture2D BigAnt(bool queen, bool withSeed) => Cached($"bigant-{queen}-{withSeed}", () =>
        {
            var r = new Raster(400, 600, BigAntBounds.xMin, BigAntBounds.yMin, 2.5f);
            var outline = Palette.Ink;
            var body = Palette.BigAnt;
            Vector2 P(float x, float y) => new Vector2(x, -y);

            float[][] legs =
            {
                new float[] { -10, -40, -34, -56, -50, -84, -56, -98 }, new float[] { 10, -40, 34, -56, 50, -84, 56, -98 },
                new float[] { -12, -30, -40, -26, -64, -8, -74, 4 }, new float[] { 12, -30, 40, -26, 64, -8, 74, 4 },
                new float[] { -10, -20, -34, 2, -50, 40, -56, 58 }, new float[] { 10, -20, 34, 2, 50, 40, 56, 58 }
            };
            foreach (var leg in legs)
            {
                var pts = new List<Vector2>();
                for (int i = 0; i < leg.Length; i += 2)
                    pts.Add(P(leg[i], leg[i + 1]));
                r.Polyline(pts, 8f, outline);
                r.Polyline(pts, 4.5f, body);
            }

            for (int s = -1; s <= 1; s += 2)
            {
                var antenna = new[] { P(14 * s, -92), P(30 * s, -118), P(54 * s, -112) };
                r.Polyline(antenna, 6f, outline);
                r.Polyline(antenna, 3f, body);
                r.EllipseOutlined(P(55 * s, -111), V(6f, 3.6f), 0f, body, outline, 1.6f);
            }

            var gasterCentre = queen ? P(0, 48) : P(0, 40);
            var gasterRadius = queen ? V(33f, 41f) : V(27f, 33f);
            r.EllipseOutlined(gasterCentre, gasterRadius, 0f, body, outline, 3f);
            foreach (var stripe in SvgPath.Parse(queen ? "M-31 36Q0 48 31 36M-30 58Q0 70 30 58" : "M-25 30Q0 40 25 30M-24 48Q0 58 24 48", 8))
                r.Polyline(stripe, 2f, Palette.Hex(0x56391F));
            r.Ellipse(queen ? P(-12, 32) : P(-10, 26), V(8f, 13f), 0f, Palette.QueenHighlight.WithAlpha(0.8f));
            r.EllipseOutlined(P(0, 6), V(8f, 6f), 0f, body, outline, 2.5f);
            r.EllipseOutlined(P(0, -6), V(6.5f, 5f), 0f, body, outline, 2.5f);
            r.EllipseOutlined(P(0, -26), V(13f, 17f), 0f, body, outline, 3f);
            r.EllipseOutlined(P(0, -44), V(15f, 11f), 0f, body, outline, 3f);
            r.Ellipse(P(-5, -46), V(5f, 3f), 0f, Palette.AntHighlight);

            if (withSeed)
            {
                r.EllipseOutlined(P(0, -124), V(15f, 10f), 0f, Palette.Seed, outline, 2.5f);
                r.Polyline(SvgPath.Parse("M-6 -128Q0 -131 6 -128", 6)[0], 2f, Palette.Hex(0x8B6232));
            }

            foreach (var mandible in SvgPath.Parse("M-18 -98Q-20 -114 -8 -122L-4 -114Q-10 -108 -8 -100Z M18 -98Q20 -114 8 -122L4 -114Q10 -108 8 -100Z", 6))
            {
                r.Polygon(mandible, Palette.Hex(0x4A2E18));
                r.PolygonStroke(mandible, 2.4f, outline);
            }

            var head = SvgPath.Parse("M-26 -70Q-30 -98 -12 -101Q0 -103 12 -101Q30 -98 26 -70Q22 -54 0 -56Q-22 -54 -26 -70Z", 8)[0];
            r.Polygon(head, body);
            r.PolygonStroke(head, 3f, outline);
            r.Line(P(0, -98), P(0, -66), 2f, Palette.QueenStripe);
            r.Ellipse(P(-12, -88), V(6f, 4f), 0f, Palette.AntHighlight);
            for (int s = -1; s <= 1; s += 2)
                r.EllipseOutlined(P(24 * s, -80), V(4f, 6f), 0f, Palette.AntOutline, Palette.Mandible, 1f);

            float[] hairs = { -18, 60, -3, 5, -6, 68, -3, 5, 8, 66, 3, 5, 20, 56, 3, 5, 22, 22, 3, 5, -22, 18, -3, 5 };
            for (int i = 0; i < hairs.Length; i += 4)
                r.Line(P(hairs[i], hairs[i + 1]), P(hairs[i] + hairs[i + 2], hairs[i + 1] + hairs[i + 3]), 1.4f, Palette.Hex(0xB48A5C));

            return r.ToTexture("BigAnt");
        });

        // ---------------------------------------------------------------- UI pictures

        /// <summary>Line icons from the mockups (24 x 24 viewBox, 2.2 stroke), white, to be tinted.</summary>
        public static Texture2D GetIcon(Icon icon) => Cached("icon-" + icon, () =>
        {
            var r = new Raster(72, 72, 0f, -24f, 3f);
            var white = Color.white;
            const float w = 2.2f;
            Vector2 P(float x, float y) => new Vector2(x, -y);
            void L(float x0, float y0, float x1, float y1, float width = w) => r.Line(P(x0, y0), P(x1, y1), width, white);
            void Path(string d, float width = w)
            {
                foreach (var poly in SvgPath.Parse(d, 10))
                    r.Polyline(poly, width, white);
            }

            switch (icon)
            {
                case Icon.Sun:
                    r.Ring(P(12, 12), 4f, w, white);
                    L(12, 2, 12, 4); L(12, 20, 12, 22); L(2, 12, 4, 12); L(20, 12, 22, 12);
                    L(5, 5, 6.5f, 6.5f); L(17.5f, 17.5f, 19, 19); L(5, 19, 6.5f, 17.5f); L(17.5f, 6.5f, 19, 5);
                    break;
                case Icon.Settings:
                    r.Ring(P(12, 12), 3f, w, white);
                    L(12, 2, 12, 5); L(12, 19, 12, 22); L(2, 12, 5, 12); L(19, 12, 22, 12);
                    L(4.9f, 4.9f, 7, 7); L(17, 17, 19.1f, 19.1f); L(4.9f, 19.1f, 7, 17); L(17, 7, 19.1f, 4.9f);
                    break;
                case Icon.Colony:
                    Path("M4 20 C5 15 8 12 12 12 C16 12 19 15 20 20");
                    r.Ring(P(12, 7), 3.5f, w, white);
                    break;
                case Icon.Drop:
                {
                    var pts = SvgPath.Parse("M12 3 C15 7 18 10 18 14", 10)[0];
                    for (int i = 1; i <= 12; i++)
                    {
                        float a = Mathf.PI * i / 12f;
                        pts.Add(P(12f + 6f * Mathf.Cos(a), 14f + 6f * Mathf.Sin(a)));
                    }

                    pts.AddRange(SvgPath.Parse("M6 14 C6 10 9 7 12 3", 10)[0]);
                    r.Polyline(pts, w, white);
                    break;
                }
                case Icon.Journal:
                    Path("M5 4 L16 4 Q19 4 19 7 L19 20 L8 20 Q5 20 5 17 Z");
                    L(9, 9, 15, 9); L(9, 13, 15, 13);
                    break;
                case Icon.Shop:
                    Path("M4 8 L20 8 L18.5 19 L5.5 19 Z");
                    Path("M9 8 Q9 5 12 5 Q15 5 15 8");
                    break;
                case Icon.Snowflake:
                    L(12, 2, 12, 22); L(4, 6, 20, 18); L(20, 6, 4, 18);
                    break;
                case Icon.Back:
                    Path("M15 5 L8 12 L15 19", 2.6f);
                    break;
                case Icon.Lock:
                    r.RoundRectStroke(new Rect(5f, -21f, 14f, 10f), 2f, w, white);
                    Path("M8 11 L8 8 Q8 4 12 4 Q16 4 16 8 L16 11");
                    break;
            }

            return r.ToTexture("Icon" + icon);
        });

        /// <summary>Food pictures from the care screen (34 x 28 viewBox, coloured).</summary>
        public static Texture2D FoodIcon(Formicarium.Simulation.FoodKind kind) => Cached("food-" + kind, () =>
        {
            var r = new Raster(102, 84, 0f, -28f, 3f);
            Vector2 P(float x, float y) => new Vector2(x, -y);
            switch (kind)
            {
                case Formicarium.Simulation.FoodKind.Seeds:
                    r.EllipseOutlined(P(12, 16), V(8f, 5f), 20f, Palette.Seed, Palette.Shadow, 2f);
                    r.EllipseOutlined(P(22, 12), V(8f, 5f), -25f, Palette.SeedLight, Palette.Shadow, 2f);
                    break;
                case Formicarium.Simulation.FoodKind.Cricket:
                    r.EllipseOutlined(P(16, 15), V(11f, 5f), 0f, Palette.Hex(0x9A7440), Palette.Shadow, 2f);
                    r.EllipseOutlined(P(27, 14), V(3.5f, 3.5f), 0f, Palette.Cricket, Palette.Shadow, 1.6f);
                    r.Line(P(10, 18), P(5, 25), 2f, Palette.Soft);
                    r.Line(P(18, 18), P(22, 25), 2f, Palette.Soft);
                    r.Line(P(29, 11), P(33, 3), 2f, Palette.Soft);
                    break;
                default:
                    r.Circle(P(17, 15), 11f, Color.white);
                    r.Ring(P(17, 15), 11f, 2f, Palette.Shadow);
                    r.Circle(P(17, 15), 7f, Palette.Honey);
                    r.Circle(P(14.5f, 12.5f), 2f, Palette.HoneyShine);
                    break;
            }

            return r.ToTexture("Food" + kind);
        });

        /// <summary>Small substrate sample for the start screen chips (44 x 30) with a carved chamber.</summary>
        public static Texture2D Swatch(Substrate substrate) => Cached("swatch-" + substrate.Kind, () =>
        {
            var r = new Raster(132, 90, 0f, 0f, 3f);
            for (int i = 0; i < r.Pixels.Length; i++)
            {
                var p = r.PixelCenter(i % r.Width, i / r.Width);
                r.Pixels[i] = substrate.Pattern(p / 12f + new Vector2(3.1f, 1.7f));
            }

            r.EllipseOutlined(V(22f, 15f), V(9f, 5f), 0f, Palette.Cream, Palette.Ink, 1.2f);
            // rounded corners and outline
            var frame = new Rect(0.75f, 0.75f, 42.5f, 28.5f);
            for (int y = 0; y < r.Height; y++)
            for (int x = 0; x < r.Width; x++)
            {
                float d = Raster.SdRoundBox(r.PixelCenter(x, y), frame, 7f);
                int i = y * r.Width + x;
                var c = r.Pixels[i];
                c.a *= Mathf.Clamp01(0.5f - d * 3f);
                r.Pixels[i] = c;
            }

            r.RoundRectStroke(frame, 7f, 1.5f, Palette.Shadow);
            return r.ToTexture("Swatch");
        });

        /// <summary>The screens' radial gradient: radial-gradient(120% 60% at 50% 30%, #241D16, #14110D 70%).</summary>
        public static Texture2D Background
        {
            get
            {
                if (background != null)
                    return background;
                const int w = 98, h = 211;
                var pixels = new Color[w * h];
                for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float fx = (x + 0.5f) / w, fy = 1f - (y + 0.5f) / h;
                    float dx = (fx - 0.5f) * 390f / 468f, dy = (fy - 0.3f) * 844f / 506.4f;
                    float t = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy) / 0.7f);
                    pixels[y * w + x] = Color.Lerp(Palette.BackgroundCentre, Palette.Background, t);
                }

                background = new Texture2D(w, h, TextureFormat.RGBA32, false)
                {
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.DontSave
                };
                background.SetPixels(pixels);
                background.Apply(false, true);
                return background;
            }
        }

        static Texture2D Cached(string key, System.Func<Texture2D> make)
        {
            if (!textures.TryGetValue(key, out var tex) || tex == null)
            {
                tex = make();
                textures[key] = tex;
            }

            return tex;
        }
    }
}
