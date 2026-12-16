using System;
using System.Collections.Generic;

namespace Formicarium.Simulation
{
    /// <summary>
    /// Builds a side-view acrylic formicarium: a 6 x 5 grid of jittered chambers (30 in total)
    /// joined by a random spanning tree of tunnels plus a few extra loops, with the arena on top.
    /// The same seed always gives the same nest.
    /// </summary>
    public static class NestGenerator
    {
        public const int Rows = 6;
        public const int Columns = 5;
        public const int ChamberCount = Rows * Columns;

        public static int ChamberId(int row, int column) => row * Columns + column;

        public static Nest Generate(int seed)
        {
            var rng = new Random(seed);
            var substrate = new Rect2(-4.2f, -8.0f, 4.2f, 2.6f);
            var arena = new Rect2(-4.2f, 2.75f, 4.2f, 6.4f);
            var nest = new Nest(substrate, arena, arena.MinY + 0.3f, 0.2f);

            float cellWidth = substrate.Width / Columns;
            float cellHeight = (substrate.Height - 0.4f) / Rows;
            for (int row = 0; row < Rows; row++)
            {
                for (int column = 0; column < Columns; column++)
                {
                    float x = substrate.MinX + cellWidth * (column + 0.5f) + Range(rng, -0.2f, 0.2f);
                    float y = substrate.MaxY - 0.2f - cellHeight * (row + 0.5f) + Range(rng, -0.2f, 0.2f);
                    nest.Add(new Chamber(ChamberId(row, column), ChamberType.Gallery, new Vec2(x, y),
                        Range(rng, 0.4f, 0.55f), Range(rng, 0.25f, 0.34f), row, column));
                }
            }

            // Grid neighbours only, so tunnels never cross each other or other chambers.
            var edges = new List<(int a, int b)>();
            for (int row = 0; row < Rows; row++)
            {
                for (int column = 0; column < Columns; column++)
                {
                    if (column + 1 < Columns)
                        edges.Add((ChamberId(row, column), ChamberId(row, column + 1)));
                    if (row + 1 < Rows)
                        edges.Add((ChamberId(row, column), ChamberId(row + 1, column)));
                }
            }

            Shuffle(edges, rng);
            var parent = new int[ChamberCount];
            for (int i = 0; i < parent.Length; i++)
                parent[i] = i;

            var spare = new List<(int a, int b)>();
            foreach (var (a, b) in edges)
            {
                int rootA = Find(parent, a);
                int rootB = Find(parent, b);
                if (rootA != rootB)
                {
                    parent[rootA] = rootB;
                    nest.Connect(a, b);
                }
                else
                {
                    spare.Add((a, b));
                }
            }

            foreach (var (a, b) in spare)
                if (rng.NextDouble() < 0.3)
                    nest.Connect(a, b);

            var entrance = MakeSpecial(nest, ChamberId(0, Columns / 2), ChamberType.Entrance, 0.5f, 0.3f);
            var queen = MakeSpecial(nest, ChamberId(Rows - 1, Columns / 2), ChamberType.QueenChamber, 0.62f, 0.36f);
            var nursery = MakeSpecial(nest, ChamberId(Rows - 1, Columns / 2 + 1), ChamberType.Nursery, 0.64f, 0.36f);
            var storeLeft = MakeSpecial(nest, ChamberId(1, 0), ChamberType.SeedStore, 0.62f, 0.37f);
            var storeRight = MakeSpecial(nest, ChamberId(1, Columns - 1), ChamberType.SeedStore, 0.62f, 0.37f);
            nest.Connect(queen.Id, nursery.Id);

            nest.Entrance = entrance;
            nest.QueenChamber = queen;
            nest.Nursery = nursery;
            nest.RegisterSeedStore(storeLeft);
            nest.RegisterSeedStore(storeRight);

            var arenaNode = new Chamber(ChamberCount, ChamberType.Arena,
                new Vec2(entrance.Center.X, nest.ArenaFloorY + 0.06f), arena.Width * 0.5f, arena.Height * 0.5f, -1, -1);
            nest.Add(arenaNode);
            nest.Arena = arenaNode;
            nest.Connect(entrance.Id, arenaNode.Id);
            return nest;
        }

        static Chamber MakeSpecial(Nest nest, int id, ChamberType type, float radiusX, float radiusY)
        {
            var chamber = nest.Get(id);
            chamber.Type = type;
            chamber.RadiusX = radiusX;
            chamber.RadiusY = radiusY;

            var bounds = nest.SubstrateRect;
            float x = Math.Clamp(chamber.Center.X, bounds.MinX + radiusX + 0.12f, bounds.MaxX - radiusX - 0.12f);
            float y = Math.Clamp(chamber.Center.Y, bounds.MinY + radiusY + 0.12f, bounds.MaxY - radiusY - 0.12f);
            chamber.Center = new Vec2(x, y);
            return chamber;
        }

        static int Find(int[] parent, int i)
        {
            while (parent[i] != i)
            {
                parent[i] = parent[parent[i]];
                i = parent[i];
            }

            return i;
        }

        static void Shuffle<T>(IList<T> list, Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        static float Range(Random rng, float min, float max) => min + (float)rng.NextDouble() * (max - min);
    }
}
