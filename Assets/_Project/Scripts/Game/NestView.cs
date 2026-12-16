using System.Collections.Generic;
using Formicarium.Simulation;
using UnityEngine;

namespace Formicarium.Game
{
    /// <summary>
    /// Draws the acrylic formicarium the way the mockups do: a printed board (moss, lava or oak)
    /// on a cream tray, seen at an angle, with carved chambers and tunnels, screws, a water chamber
    /// and a glass arena box on the back-right corner. The board is painted once into a texture;
    /// a plane transform lets ants and food be placed in board coordinates.
    /// </summary>
    public sealed class NestView
    {
        const float PixelsPerUnit = 80f;
        const float BoardRadius = 14f / 30f;
        const float TrayMargin = 12f / 30f;
        const float TrayRadius = 18f / 30f;
        const float BoardThickness = 15.52f / 30f;
        const float TrayDrop = 25.22f / 30f;
        const float BoxHeight = 1.42f;
        const float CarvePixelsPerUnit = 40f;
        const float FloorShift = 3.5f / 30f;
        const float Px = 1f / 30f;

        /// <summary>Painted boards by nest layout and substrate; painting one takes about a second.</summary>
        static readonly Dictionary<string, Sprite> BoardCache = new Dictionary<string, Sprite>();

        static readonly Vector2[] ScrewSpots =
        {
            new Vector2(10, 10), new Vector2(100, 8), new Vector2(290, 106), new Vector2(10, 200),
            new Vector2(150, 202), new Vector2(290, 200), new Vector2(10, 110), new Vector2(176, 8)
        };

        readonly Nest nest;
        readonly SpriteRenderer board;
        readonly SpriteRenderer lid;
        readonly SpriteRenderer waterFill;
        readonly Rect boxFloor;
        float[] carve;
        int carveWidth, carveHeight;

        public NestView(Transform parent, Nest nest, Substrate substrate)
        {
            this.nest = nest;
            Root = new GameObject("Formicarium").transform;
            Root.SetParent(parent, false);
            Plane = Projection.BuildPlaneRoot(Root, "Board");

            var a = nest.ArenaRect;
            boxFloor = new Rect(a.MinX - 0.15f, a.MinY - 0.12f, Mathf.Min(nest.Board.MaxX - 0.12f, a.MaxX + 0.08f) - (a.MinX - 0.15f),
                Mathf.Min(nest.Board.MaxY - 0.1f, a.MaxY + 0.1f) - (a.MinY - 0.12f));
            ContentBounds = ComputeBounds();
            BuildCarveField();

            board = NewRenderer("BoardPicture", Root, 0);
            lid = NewRenderer("ArenaLid", Root, 20);
            lid.sprite = BuildLid();

            waterFill = NewRenderer("Water", Plane, 1);
            waterFill.sprite = WhiteSprite();
            waterFill.color = Palette.Water;

            SetSubstrate(substrate);
        }

        public Transform Root { get; }

        /// <summary>Children of this transform are positioned in board coordinates.</summary>
        public Transform Plane { get; }

        public Substrate Substrate { get; private set; }

        /// <summary>World rectangle covering the whole picture, for camera framing.</summary>
        public Rect ContentBounds { get; }

        public static Vector2 ToWorld(Vec2 p) => Projection.PlaneToWorld(new Vector2(p.X, p.Y));
        public static Vector2 ToWorld(Vector2 p) => Projection.PlaneToWorld(p);
        public static Vec2 ToPlane(Vector2 world)
        {
            var p = Projection.WorldToPlane(world);
            return new Vec2(p.x, p.y);
        }

        public Vector2 WaterAnchor => ToWorld(new Vector2(
            (NestGenerator.WaterChamberRect.MinX + NestGenerator.WaterChamberRect.MaxX) * 0.5f,
            (NestGenerator.WaterChamberRect.MinY + NestGenerator.WaterChamberRect.MaxY) * 0.5f));

        public void SetSubstrate(Substrate substrate)
        {
            if (Substrate == substrate)
                return;
            Substrate = substrate;
            string key = LayoutKey() + substrate.Kind;
            if (!BoardCache.TryGetValue(key, out var sprite) || sprite == null)
            {
                sprite = BuildBoard(substrate);
                BoardCache[key] = sprite;
            }

            board.sprite = sprite;
        }

        string LayoutKey()
        {
            float hash = 0f;
            foreach (var c in nest.Chambers)
                hash = hash * 1.37f + c.Center.X * 3.1f + c.Center.Y * 7.3f + c.RadiusX;
            return $"{nest.Chambers.Count}-{nest.Tunnels.Count}-{hash:0.000}-";
        }

        public void UpdateClimate(Climate climate)
        {
            var r = NestGenerator.WaterChamberRect;
            float inset = 0.05f;
            float fill = Mathf.Clamp01(climate.Humidity / 100f);
            float width = (r.Width - 2f * inset) * Mathf.Max(0.02f, fill);
            waterFill.transform.localPosition = new Vector3(r.MinX + inset + width * 0.5f, (r.MinY + r.MaxY) * 0.5f, 0f);
            waterFill.transform.localScale = new Vector3(width, r.Height - 2f * inset, 1f);
        }

        // ---------------------------------------------------------------- geometry

        Rect ComputeBounds()
        {
            var b = nest.Board;
            var corners = new List<Vector2>
            {
                ToWorld(new Vector2(b.MinX - TrayMargin, b.MinY - TrayMargin)),
                ToWorld(new Vector2(b.MaxX + TrayMargin, b.MinY - TrayMargin)),
                ToWorld(new Vector2(b.MaxX + TrayMargin, b.MaxY + TrayMargin)),
                ToWorld(new Vector2(b.MinX - TrayMargin, b.MaxY + TrayMargin))
            };
            Vector2 min = corners[0], max = corners[0];
            foreach (var c in corners)
            {
                min = Vector2.Min(min, c);
                max = Vector2.Max(max, c);
            }

            min.y -= TrayDrop + 0.1f;
            var boxTop = ToWorld(new Vector2(boxFloor.xMax, boxFloor.yMax)) + new Vector2(0f, BoxHeight);
            max = Vector2.Max(max, boxTop + new Vector2(0.1f, 0.1f));
            var shadowCentre = Projection.SvgToWorld(179.6f, 149.7f);
            min = Vector2.Min(min, shadowCentre - new Vector2(166.8f, 69.8f) * Px);
            max = Vector2.Max(max, shadowCentre + new Vector2(166.8f, 69.8f) * Px);
            return Rect.MinMaxRect(min.x - 0.05f, min.y - 0.05f, max.x + 0.05f, max.y + 0.05f);
        }

        Vector2[] BoxCorners(float lift)
        {
            var up = new Vector2(0f, lift);
            return new[]
            {
                ToWorld(new Vector2(boxFloor.xMin, boxFloor.yMin)) + up, // front-left
                ToWorld(new Vector2(boxFloor.xMax, boxFloor.yMin)) + up, // front-right
                ToWorld(new Vector2(boxFloor.xMax, boxFloor.yMax)) + up, // back-right
                ToWorld(new Vector2(boxFloor.xMin, boxFloor.yMax)) + up  // back-left
            };
        }

        /// <summary>Signed distance field of all cavities (chambers and tunnels), in board units.</summary>
        void BuildCarveField()
        {
            var b = nest.Board;
            carveWidth = Mathf.CeilToInt(b.Width * CarvePixelsPerUnit) + 1;
            carveHeight = Mathf.CeilToInt(b.Height * CarvePixelsPerUnit) + 1;
            carve = new float[carveWidth * carveHeight];
            for (int i = 0; i < carve.Length; i++)
                carve[i] = 1f;

            foreach (var c in nest.Chambers)
            {
                if (c.Type == ChamberType.Arena)
                    continue;
                var centre = new Vector2(c.Center.X, c.Center.Y);
                var radius = new Vector2(c.RadiusX, c.RadiusY);
                float shapeA = c.ShapeA, shapeB = c.ShapeB;
                StampCarve(centre - radius * 1.25f, centre + radius * 1.25f, p =>
                {
                    var d = p - centre;
                    float angle = Mathf.Atan2(d.y / radius.y, d.x / radius.x);
                    float k = 1f + 0.09f * Mathf.Sin(3f * angle + shapeA) + 0.05f * Mathf.Sin(5f * angle + shapeB);
                    return Raster.SdEllipse(d, radius * k);
                });
            }

            float half = nest.TunnelWidth * 0.5f;
            var arena = nest.ArenaRect;
            foreach (var t in nest.Tunnels)
            {
                var a = nest.Get(t.A);
                var bb = nest.Get(t.B);
                var pa = new Vector2(a.Center.X, a.Center.Y);
                var pb = new Vector2(bb.Center.X, bb.Center.Y);
                StampCarve(Vector2.Min(pa, pb) - Vector2.one * half, Vector2.Max(pa, pb) + Vector2.one * half, p =>
                {
                    if (p.x > arena.MinX - 0.05f && p.y > arena.MinY - 0.05f && p.x < arena.MaxX && p.y < arena.MaxY)
                        return 1f;
                    return Raster.SdSegment(p, pa, pb) - half;
                });
            }
        }

        void StampCarve(Vector2 min, Vector2 max, System.Func<Vector2, float> sdf)
        {
            const float margin = 0.15f;
            int x0 = Mathf.Max(0, Mathf.FloorToInt((min.x - margin) * CarvePixelsPerUnit));
            int x1 = Mathf.Min(carveWidth - 1, Mathf.CeilToInt((max.x + margin) * CarvePixelsPerUnit));
            int y0 = Mathf.Max(0, Mathf.FloorToInt((min.y - margin) * CarvePixelsPerUnit));
            int y1 = Mathf.Min(carveHeight - 1, Mathf.CeilToInt((max.y + margin) * CarvePixelsPerUnit));
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                float d = sdf(new Vector2(x / CarvePixelsPerUnit, y / CarvePixelsPerUnit));
                int i = y * carveWidth + x;
                if (d < carve[i])
                    carve[i] = d;
            }
        }

        float Carve(Vector2 p)
        {
            float fx = p.x * CarvePixelsPerUnit, fy = p.y * CarvePixelsPerUnit;
            int x = Mathf.FloorToInt(fx), y = Mathf.FloorToInt(fy);
            if (x < 0 || y < 0 || x >= carveWidth - 1 || y >= carveHeight - 1)
                return 1f;
            float tx = fx - x, ty = fy - y;
            int i = y * carveWidth + x;
            return Mathf.Lerp(Mathf.Lerp(carve[i], carve[i + 1], tx), Mathf.Lerp(carve[i + carveWidth], carve[i + carveWidth + 1], tx), ty);
        }

        // ---------------------------------------------------------------- painting

        Sprite BuildBoard(Substrate substrate)
        {
            var r = Raster.ForBounds(ContentBounds, PixelsPerUnit);
            var b = nest.Board;
            var boardRect = new Rect(b.MinX, b.MinY, b.Width, b.Height);
            var trayRect = new Rect(b.MinX - TrayMargin, b.MinY - TrayMargin, b.Width + 2f * TrayMargin, b.Height + 2f * TrayMargin);
            var shadowCentre = Projection.SvgToWorld(179.6f, 149.7f);
            var shadowRadius = new Vector2(166.8f, 69.8f) * Px;
            float pixel = 1f / PixelsPerUnit;
            var arenaNode = new Vector2(nest.Arena.Center.X, nest.Arena.Center.Y);
            var glare = new[]
            {
                new[] { new Vector2(20, 210), new Vector2(120, 0), new Vector2(150, 0), new Vector2(50, 210) },
                new[] { new Vector2(170, 210), new Vector2(250, 40), new Vector2(262, 40), new Vector2(182, 210) }
            };
            var glarePlane = new List<Vector2[]>();
            foreach (var g in glare)
            {
                var poly = new Vector2[g.Length];
                for (int i = 0; i < g.Length; i++)
                    poly[i] = new Vector2(g[i].x * Px, b.MaxY - g[i].y * Px);
                glarePlane.Add(poly);
            }

            var backWall = new[] { BoxCorners(0f)[3], BoxCorners(0f)[2], BoxCorners(BoxHeight)[2], BoxCorners(BoxHeight)[3] };
            var leftWall = new[] { BoxCorners(0f)[3], BoxCorners(0f)[0], BoxCorners(BoxHeight)[0], BoxCorners(BoxHeight)[3] };

            float SdTray(Vector2 p) => Raster.SdRoundBox(p, trayRect, TrayRadius);
            float SdBoard(Vector2 p) => Raster.SdRoundBox(p, boardRect, BoardRadius);

            for (int y = 0; y < r.Height; y++)
            for (int x = 0; x < r.Width; x++)
            {
                var w = r.PixelCenter(x, y);
                int index = y * r.Width + x;

                var p = Projection.WorldToPlane(w);
                float top = SdBoard(p);
                bool hidden = top < -pixel; // fully covered by the board's top surface

                // soft shadow under the tray
                var sd = (w - shadowCentre) / shadowRadius;
                float shadow = 0.35f * Mathf.Clamp01((1f - sd.magnitude) / 0.18f);
                if (shadow > 0f)
                    r.Blend(index, Color.black, shadow);

                // tray: dark silhouette, grey sides, cream top
                float trayTop = SdTray(Projection.WorldToPlane(w + new Vector2(0f, BoardThickness)));
                bool nearTray = !hidden && trayTop < TrayDrop + 0.3f;
                float traySide = nearTray ? MinAlong(w, BoardThickness, TrayDrop, SdTray) : 1f;
                if (traySide < 3f * pixel)
                {
                    r.Blend(index, Palette.Ink, Coverage(traySide - 2f * Px));
                    r.Blend(index, Palette.TraySide, Coverage(traySide));
                }

                if (!hidden && trayTop < 3f * pixel)
                {
                    r.Blend(index, Palette.TrayTop, Coverage(trayTop));
                    r.Blend(index, Palette.Ink, Coverage(Mathf.Abs(trayTop) - Px));
                }

                // board side
                float boardSide = nearTray ? MinAlong(w, 0f, BoardThickness, SdBoard) : 1f;
                if (boardSide < 3f * pixel)
                {
                    r.Blend(index, Palette.Ink, Coverage(boardSide - 2f * Px));
                    r.Blend(index, substrate.Side, Coverage(boardSide));
                }

                // board top
                if (top < 3f * pixel)
                {
                    float inside = Coverage(top);
                    if (inside > 0f)
                    {
                        var col = substrate.Pattern(p);
                        col = PaintCavities(p, col, substrate);
                        col = PaintDetails(p, col, arenaNode);
                        foreach (var g in glarePlane)
                        {
                            float gd = Raster.SdPolygon(p, g);
                            col = Color.Lerp(col, Color.white, 0.16f * Mathf.Clamp01(0.5f - gd / pixel));
                        }

                        r.Blend(index, col, inside);
                    }

                    r.Blend(index, Palette.Ink, Coverage(Mathf.Abs(top) - 1.1f * Px));
                }

                // glass walls at the back of the arena box (behind the ants)
                float back = Raster.SdPolygon(w, backWall);
                if (back < 2f * Px)
                {
                    r.Blend(index, Palette.Glass, 0.45f * Coverage(back));
                    r.Blend(index, Color.white, Coverage(Mathf.Abs(back) - 0.8f * Px));
                }

                float left = Raster.SdPolygon(w, leftWall);
                if (left < 2f * Px)
                {
                    r.Blend(index, Palette.Glass, 0.35f * Coverage(left));
                    r.Blend(index, Color.white, Coverage(Mathf.Abs(left) - 0.8f * Px));
                }
            }

            return r.ToSprite("Formicarium-" + substrate.Kind, Vector2.zero);

            float Coverage(float d) => Mathf.Clamp01(0.5f - d * PixelsPerUnit);
        }

        Color PaintCavities(Vector2 p, Color col, Substrate substrate)
        {
            float c = Carve(p);
            if (c > 0.12f)
                return col;
            const float outline = 1.7f * Px;
            float pixel = 1.2f / PixelsPerUnit;
            col = Color.Lerp(col, Palette.Ink, Mathf.Clamp01(0.5f - (c - outline) / pixel));
            float inside = Mathf.Clamp01(0.5f - c / pixel);
            if (inside <= 0f)
                return col;
            col = Color.Lerp(col, substrate.Wall, inside);
            float floor = Carve(p + new Vector2(0f, FloorShift));
            return Color.Lerp(col, Palette.Cream, inside * Mathf.Clamp01(0.5f - floor / pixel));
        }

        Color PaintDetails(Vector2 p, Color col, Vector2 arenaNode)
        {
            var b = nest.Board;
            float pixel = 1.2f / PixelsPerUnit;

            // tunnel hole into the arena
            float hole = Raster.SdEllipse(p - arenaNode, new Vector2(6f, 5f) * Px);
            if (hole < 0.05f)
            {
                col = Color.Lerp(col, Palette.Hole, Mathf.Clamp01(0.5f - hole / pixel));
                col = Color.Lerp(col, Palette.Ink, Mathf.Clamp01(0.5f - (Mathf.Abs(hole) - 0.6f * Px) / pixel));
            }

            // water chamber
            var wr = NestGenerator.WaterChamberRect;
            var water = new Rect(wr.MinX, wr.MinY, wr.Width, wr.Height);
            float wd = Raster.SdRoundBox(p, water, water.height * 0.5f);
            if (wd < 0.05f)
            {
                col = Color.Lerp(col, Palette.WaterEmpty, Mathf.Clamp01(0.5f - wd / pixel));
                col = Color.Lerp(col, Palette.Ink, Mathf.Clamp01(0.5f - (Mathf.Abs(wd) - 1.1f * Px) / pixel));
            }

            // screws
            foreach (var spot in ScrewSpots)
            {
                var c = new Vector2(spot.x * Px, b.MaxY - spot.y * Px);
                float r = 4.4f * Px;
                var d = p - c;
                if (d.sqrMagnitude > (r + 0.05f) * (r + 0.05f))
                    continue;
                float sd = d.magnitude - r;
                float shade = Mathf.Clamp01((d - new Vector2(-0.35f * r, 0.35f * r)).magnitude / (1.6f * r));
                var metal = shade < 0.55f
                    ? Color.Lerp(Palette.ScrewLight, Palette.ScrewMid, shade / 0.55f)
                    : Color.Lerp(Palette.ScrewMid, Palette.ScrewDark, (shade - 0.55f) / 0.45f);
                col = Color.Lerp(col, metal, Mathf.Clamp01(0.5f - sd / pixel));
                col = Color.Lerp(col, Palette.Ink, Mathf.Clamp01(0.5f - (Mathf.Abs(sd) - 0.5f * Px) / pixel));
                float slot = Raster.SdSegment(d, new Vector2(-2.6f, 1.4f) * Px, new Vector2(2.6f, -1.4f) * Px) - 0.5f * Px;
                col = Color.Lerp(col, Palette.ScrewSlot, Mathf.Clamp01(0.5f - slot / pixel));
            }

            return col;
        }

        /// <summary>Minimum of a convex distance field along a vertical world segment (the extruded side of a slab).</summary>
        static float MinAlong(Vector2 w, float t0, float t1, System.Func<Vector2, float> sdf)
        {
            float F(float t) => sdf(Projection.WorldToPlane(w + new Vector2(0f, t)));
            float a = t0, b = t1;
            const float phi = 0.618034f;
            float c = b - phi * (b - a), d = a + phi * (b - a);
            float fc = F(c), fd = F(d);
            for (int i = 0; i < 14; i++)
            {
                if (fc < fd)
                {
                    b = d;
                    d = c;
                    fd = fc;
                    c = b - phi * (b - a);
                    fc = F(c);
                }
                else
                {
                    a = c;
                    c = d;
                    fc = fd;
                    d = a + phi * (b - a);
                    fd = F(d);
                }
            }

            return Mathf.Min(Mathf.Min(fc, fd), Mathf.Min(F(t0), F(t1)));
        }

        /// <summary>The arena box's lid, vent and front edges, drawn over the ants inside.</summary>
        Sprite BuildLid()
        {
            var floor = BoxCorners(0f);
            var top = BoxCorners(BoxHeight);
            var minW = Vector2.Min(Vector2.Min(top[0], top[1]), Vector2.Min(Vector2.Min(top[2], top[3]), Vector2.Min(floor[0], floor[1])));
            var maxW = Vector2.Max(Vector2.Max(top[0], top[1]), Vector2.Max(top[2], top[3]));
            var bounds = Rect.MinMaxRect(minW.x - 0.1f, minW.y - 0.1f, maxW.x + 0.1f, maxW.y + 0.1f);
            var r = Raster.ForBounds(bounds, PixelsPerUnit);

            r.Polygon(top, Palette.GlassLid.WithAlpha(0.5f));
            r.Line(floor[0], top[0], 1.6f * Px, Color.white.WithAlpha(0.8f));
            r.Line(floor[1], top[1], 1.6f * Px, Color.white.WithAlpha(0.8f));
            r.Line(floor[0], floor[1], 1.6f * Px, Palette.Ink.WithAlpha(0.75f));
            r.PolygonStroke(top, 1.6f * Px, Palette.Ink);

            // vent: a rounded grille on the lid, towards the back
            var centre = new Vector2(boxFloor.center.x + 0.3f, boxFloor.center.y + 0.15f);
            var vent = new List<Vector2>();
            var ventRect = new Rect(centre.x - 0.53f, centre.y - 0.4f, 1.06f, 0.8f);
            for (int i = 0; i < 48; i++)
            {
                float a = i / 48f * Mathf.PI * 2f;
                var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                // walk out to the rounded-rectangle edge
                float t = 0f;
                for (int k = 0; k < 24 && Raster.SdRoundBox(centre + dir * t, ventRect, 0.17f) < 0f; k++)
                    t += 0.03f;
                vent.Add(ToWorld(centre + dir * t) + new Vector2(0f, BoxHeight));
            }

            r.Polygon(vent, Color.white.WithAlpha(0.7f));
            r.PolygonStroke(vent, 1.2f * Px, Palette.Ink);
            for (int i = -3; i <= 3; i++)
            {
                var a = ToWorld(centre + new Vector2(i * 0.13f, -0.3f)) + new Vector2(0f, BoxHeight);
                var b = ToWorld(centre + new Vector2(i * 0.13f, 0.3f)) + new Vector2(0f, BoxHeight);
                r.Line(a, b, 1.2f * Px, Palette.Vent);
            }

            return r.ToSprite("ArenaLid", Vector2.zero);
        }

        static SpriteRenderer NewRenderer(string name, Transform parent, int order)
        {
            var renderer = new GameObject(name).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(parent, false);
            renderer.sortingOrder = order;
            return renderer;
        }

        static Sprite white;

        public static Sprite WhiteSprite()
        {
            if (white == null)
            {
                var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave };
                var px = new Color[16];
                for (int i = 0; i < px.Length; i++)
                    px[i] = Color.white;
                tex.SetPixels(px);
                tex.Apply();
                white = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
            }

            return white;
        }
    }
}
