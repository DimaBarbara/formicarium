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

    /// <summary>A chamber carved into the substrate (or the open foraging arena).</summary>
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
        public int Row { get; }
        public int Column { get; }
        public IReadOnlyList<int> Neighbours => neighbours;

        public string DisplayName => Type switch
        {
            ChamberType.Entrance => "the entrance chamber",
            ChamberType.QueenChamber => "the royal chamber",
            ChamberType.Nursery => "the nursery",
            ChamberType.SeedStore => "the seed store",
            ChamberType.Arena => "the arena",
            _ => $"chamber {Id + 1}"
        };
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

    /// <summary>The formicarium: chambers, tunnels and the open arena, all in world units (side view, y up).</summary>
    public sealed class Nest
    {
        readonly List<Chamber> chambers = new List<Chamber>();
        readonly List<Tunnel> tunnels = new List<Tunnel>();
        readonly List<Chamber> seedStores = new List<Chamber>();

        internal Nest(Rect2 substrateRect, Rect2 arenaRect, float arenaFloorY, float tunnelWidth)
        {
            SubstrateRect = substrateRect;
            ArenaRect = arenaRect;
            ArenaFloorY = arenaFloorY;
            TunnelWidth = tunnelWidth;
        }

        public Rect2 SubstrateRect { get; }
        public Rect2 ArenaRect { get; }
        public float ArenaFloorY { get; }
        public float TunnelWidth { get; }

        public IReadOnlyList<Chamber> Chambers => chambers;
        public IReadOnlyList<Tunnel> Tunnels => tunnels;
        public IReadOnlyList<Chamber> SeedStores => seedStores;

        public Chamber Arena { get; internal set; }
        public Chamber Entrance { get; internal set; }
        public Chamber QueenChamber { get; internal set; }
        public Chamber Nursery { get; internal set; }

        /// <summary>Number of chambers inside the substrate (the arena is not counted).</summary>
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

        /// <summary>A random spot an ant can stand on: the floor half of a chamber, or the arena's sand.</summary>
        public Vec2 RandomPointIn(Chamber chamber, Random rng)
        {
            if (chamber.Type == ChamberType.Arena)
            {
                float t = (float)rng.NextDouble();
                float x = ArenaRect.MinX + 0.35f + t * (ArenaRect.Width - 0.7f);
                return new Vec2(x, ArenaFloorY + 0.04f + (float)rng.NextDouble() * 0.05f);
            }

            double angle = rng.NextDouble() * Math.PI * 2.0;
            float r = (float)Math.Sqrt(rng.NextDouble()) * 0.55f;
            float px = chamber.Center.X + (float)Math.Cos(angle) * r * chamber.RadiusX;
            float py = chamber.Center.Y - chamber.RadiusY * 0.25f + (float)Math.Sin(angle) * r * chamber.RadiusY * 0.6f;
            return new Vec2(px, py);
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
