using System;
using System.Collections.Generic;

namespace Formicarium.Simulation
{
    /// <summary>
    /// Builds the acrylic formicarium board: a 7 x 5 grid of jittered chambers joined by a random
    /// spanning tree of tunnels plus a few loops. The back-right 2 x 2 cells hold the arena box,
    /// which leaves 31 chambers. The same seed always gives the same nest.
    /// </summary>
    public static class NestGenerator
    {
        public const int Rows = 5;
        public const int Columns = 7;
        public const int ArenaColumns = 2;
        public const int ArenaRows = 2;
        public const int ChamberCount = Rows * Columns - ArenaColumns * ArenaRows;

        public static readonly Rect2 BoardRect = new Rect2(0f, 0f, 10f, 7f);

        /// <summary>Front strip of the board kept free of chambers (the water chamber lives there).</summary>
        public static readonly Rect2 WaterChamberRect = new Rect2(6.4f, 0.28f, 8.5f, 0.68f);

        const float GridMinX = 0.25f;
        const float GridMaxX = 9.75f;
        const float GridMinY = 0.85f;
        const float GridMaxY = 6.85f;

        public static Nest Generate(int seed)
        {
            var rng = new Random(seed);
            float cellWidth = (GridMaxX - GridMinX) / Columns;
            float cellHeight = (GridMaxY - GridMinY) / Rows;
            var arena = new Rect2(GridMaxX - cellWidth * ArenaColumns + 0.12f, GridMaxY - cellHeight * ArenaRows + 0.05f,
                GridMaxX - 0.05f, GridMaxY - 0.05f);
            var nest = new Nest(BoardRect, arena, 0.27f);

            // grid cell -> chamber id (or -1 under the arena)
            var ids = new int[Rows, Columns];
            int next = 0;
            for (int row = 0; row < Rows; row++)
            {
                for (int column = 0; column < Columns; column++)
                {
                    if (IsArenaCell(row, column))
                    {
                        ids[row, column] = -1;
                        continue;
                    }

                    float x = GridMinX + cellWidth * (column + 0.5f) + Range(rng, -0.22f, 0.22f);
                    float y = GridMaxY - cellHeight * (row + 0.5f) + Range(rng, -0.18f, 0.18f);
                    var chamber = new Chamber(next, ChamberType.Gallery, new Vec2(x, y),
                        Range(rng, 0.32f, 0.44f), Range(rng, 0.28f, 0.37f), row, column)
                    {
                        ShapeA = Range(rng, 0f, 6.283f),
                        ShapeB = Range(rng, 0f, 6.283f)
                    };
                    nest.Add(chamber);
                    ids[row, column] = next++;
                }
            }

            var edges = new List<(int a, int b)>();
            for (int row = 0; row < Rows; row++)
            {
                for (int column = 0; column < Columns; column++)
                {
                    int id = ids[row, column];
                    if (id < 0)
                        continue;
                    if (column + 1 < Columns && ids[row, column + 1] >= 0)
                        edges.Add((id, ids[row, column + 1]));
                    if (row + 1 < Rows && ids[row + 1, column] >= 0)
                        edges.Add((id, ids[row + 1, column]));
                }
            }

            // one diagonal per 2 x 2 block at most, so tunnels never cross
            for (int row = 0; row + 1 < Rows; row++)
            {
                for (int column = 0; column + 1 < Columns; column++)
                {
                    if (rng.NextDouble() > 0.45)
                        continue;
                    bool falling = rng.NextDouble() < 0.5;
                    int a = falling ? ids[row, column] : ids[row, column + 1];
                    int b = falling ? ids[row + 1, column + 1] : ids[row + 1, column];
                    if (a >= 0 && b >= 0)
                        edges.Add((a, b));
                }
            }

            Shuffle(edges, rng);
            var parent = new int[next];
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
                if (rng.NextDouble() < 0.35)
                    nest.Connect(a, b);

            var entrance = MakeSpecial(nest, ids[ArenaRows, Columns - ArenaColumns], ChamberType.Entrance, 0.46f, 0.36f);
            var queen = MakeSpecial(nest, ids[3, 1], ChamberType.QueenChamber, 0.58f, 0.44f);
            var nursery = MakeSpecial(nest, ids[3, 2], ChamberType.Nursery, 0.58f, 0.44f);
            var storeFront = MakeSpecial(nest, ids[4, 4], ChamberType.SeedStore, 0.56f, 0.42f);
            var storeBack = MakeSpecial(nest, ids[1, 3], ChamberType.SeedStore, 0.56f, 0.42f);
            nest.Connect(queen.Id, nursery.Id);

            nest.Entrance = entrance;
            nest.QueenChamber = queen;
            nest.Nursery = nursery;
            nest.RegisterSeedStore(storeFront);
            nest.RegisterSeedStore(storeBack);

            var arenaNode = new Chamber(next, ChamberType.Arena, new Vec2(arena.MinX + 0.45f, arena.MinY + 0.35f),
                arena.Width * 0.5f, arena.Height * 0.5f, -1, -1);
            nest.Add(arenaNode);
            nest.Arena = arenaNode;
            nest.Connect(entrance.Id, arenaNode.Id);
            return nest;
        }

        static bool IsArenaCell(int row, int column) => row < ArenaRows && column >= Columns - ArenaColumns;

        static Chamber MakeSpecial(Nest nest, int id, ChamberType type, float radiusX, float radiusY)
        {
            var chamber = nest.Get(id);
            chamber.Type = type;
            chamber.RadiusX = radiusX;
            chamber.RadiusY = radiusY;
            // bigger chambers sit exactly in the middle of their cell so they never touch a neighbour
            float cellWidth = (GridMaxX - GridMinX) / Columns;
            float cellHeight = (GridMaxY - GridMinY) / Rows;
            chamber.Center = new Vec2(GridMinX + cellWidth * (chamber.Column + 0.5f), GridMaxY - cellHeight * (chamber.Row + 0.5f));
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
