using System;
using System.Collections.Generic;

namespace Formicarium.Simulation
{
    public enum ChamberType
    {
        Gallery,
        Entrance,
        QueenChamber,
        Nursery,
        SeedStore,
        Arena
    }

    /// <summary>A chamber carved into the board (or the open foraging arena).</summary>
    public sealed class Chamber
    {
        internal readonly List<int> neighbours = new List<int>();

        public Chamber(int id, ChamberType type, Vec2 center, float radiusX, float radiusY, int row, int column)
        {
            Id = id;
            Type = type;
            Center = center;
            RadiusX = radiusX;
            RadiusY = radiusY;
            Row = row;
            Column = column;
        }

        public int Id { get; }
        public ChamberType Type { get; internal set; }
        public Vec2 Center { get; internal set; }
        public float RadiusX { get; internal set; }
        public float RadiusY { get; internal set; }

        /// <summary>Grid row, 0 = back of the board. -1 for the arena.</summary>
        public int Row { get; }

        public int Column { get; }

        /// <summary>Phase offsets that make each chamber's outline a little irregular when drawn.</summary>
        public float ShapeA { get; internal set; }

        public float ShapeB { get; internal set; }

        public IReadOnlyList<int> Neighbours => neighbours;
    }

    /// <summary>A tunnel between two chambers, drawn and walked as a straight line between their centres.</summary>
    public readonly struct Tunnel
    {
        public Tunnel(int a, int b)
        {
            A = a;
            B = b;
        }

        public int A { get; }
        public int B { get; }
    }

    /// <summary>
    /// The formicarium seen from above: a rectangular board with chambers and tunnels carved into it,
    /// and an open arena box on one corner. World units, x to the right, y towards the back.
    /// </summary>
    public sealed class Nest
    {
        readonly List<Chamber> chambers = new List<Chamber>();
        readonly List<Tunnel> tunnels = new List<Tunnel>();
        readonly List<Chamber> seedStores = new List<Chamber>();

        internal Nest(Rect2 board, Rect2 arenaRect, float tunnelWidth)
        {
            Board = board;
            ArenaRect = arenaRect;
            TunnelWidth = tunnelWidth;
        }

        public Rect2 Board { get; }
        public Rect2 ArenaRect { get; }
        public float TunnelWidth { get; }

        public IReadOnlyList<Chamber> Chambers => chambers;
        public IReadOnlyList<Tunnel> Tunnels => tunnels;
        public IReadOnlyList<Chamber> SeedStores => seedStores;

        public Chamber Arena { get; internal set; }
        public Chamber Entrance { get; internal set; }
        public Chamber QueenChamber { get; internal set; }
        public Chamber Nursery { get; internal set; }

        /// <summary>Number of chambers carved into the board (the arena is not counted).</summary>
        public int NestChamberCount
        {
            get
            {
                int count = 0;
                foreach (var c in chambers)
                    if (c.Type != ChamberType.Arena)
                        count++;
                return count;
            }
        }

        public Chamber Get(int id) => chambers[id];

        internal void Add(Chamber chamber)
        {
            if (chamber.Id != chambers.Count)
                throw new ArgumentException("Chamber ids must be sequential.", nameof(chamber));
            chambers.Add(chamber);
        }

        internal void RegisterSeedStore(Chamber chamber) => seedStores.Add(chamber);

        internal void Connect(int a, int b)
        {
            if (a == b || AreConnected(a, b))
                return;
            chambers[a].neighbours.Add(b);
            chambers[b].neighbours.Add(a);
            tunnels.Add(new Tunnel(a, b));
        }

        public bool AreConnected(int a, int b) => chambers[a].neighbours.Contains(b);

        /// <summary>Shortest path (by tunnel length) as a list of chamber ids, including both ends. Empty if unreachable.</summary>
        public List<int> FindPath(int from, int to)
        {
            var path = new List<int>();
            if (from == to)
            {
                path.Add(from);
                return path;
            }

            int n = chambers.Count;
            var dist = new float[n];
            var prev = new int[n];
            var done = new bool[n];
            for (int i = 0; i < n; i++)
            {
                dist[i] = float.MaxValue;
                prev[i] = -1;
            }

            dist[from] = 0f;
            for (int iteration = 0; iteration < n; iteration++)
            {
                int u = -1;
                float best = float.MaxValue;
                for (int i = 0; i < n; i++)
                {
                    if (!done[i] && dist[i] < best)
                    {
                        best = dist[i];
                        u = i;
                    }
                }

                if (u < 0 || u == to)
                    break;
                done[u] = true;

                foreach (int v in chambers[u].neighbours)
                {
                    float d = dist[u] + Vec2.Distance(chambers[u].Center, chambers[v].Center);
                    if (d < dist[v])
                    {
                        dist[v] = d;
                        prev[v] = u;
                    }
                }
            }

            if (dist[to] == float.MaxValue)
                return path;

            for (int at = to; at != -1; at = prev[at])
                path.Add(at);
            path.Reverse();
            return path;
        }

        public float PathLength(IReadOnlyList<int> path)
        {
            float length = 0f;
            for (int i = 1; i < path.Count; i++)
                length += Vec2.Distance(chambers[path[i - 1]].Center, chambers[path[i]].Center);
            return length;
        }

        /// <summary>A random spot an ant can stand on inside a chamber, or anywhere on the arena floor.</summary>
        public Vec2 RandomPointIn(Chamber chamber, Random rng)
        {
            if (chamber.Type == ChamberType.Arena)
            {
                var a = ArenaRect;
                return new Vec2(a.MinX + 0.3f + (float)rng.NextDouble() * (a.Width - 0.6f),
                    a.MinY + 0.3f + (float)rng.NextDouble() * (a.Height - 0.6f));
            }

            double angle = rng.NextDouble() * Math.PI * 2.0;
            float r = (float)Math.Sqrt(rng.NextDouble()) * 0.55f;
            return new Vec2(chamber.Center.X + (float)Math.Cos(angle) * r * chamber.RadiusX,
                chamber.Center.Y + (float)Math.Sin(angle) * r * chamber.RadiusY);
        }

        public Chamber NearestChamber(Vec2 point)
        {
            Chamber best = null;
            float bestDistance = float.MaxValue;
            foreach (var c in chambers)
            {
                float d = Vec2.Distance(point, c.Center);
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = c;
                }
            }

            return best;
        }
    }
}
