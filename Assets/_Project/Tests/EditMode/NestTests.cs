using System.Collections.Generic;
using NUnit.Framework;

namespace Formicarium.Simulation.Tests
{
    public class NestTests
    {
        [Test]
        public void Generate_CreatesAbout30ChambersPlusArena_AllReachable()
        {
            var nest = NestGenerator.Generate(2026);

            Assert.That(nest.NestChamberCount, Is.EqualTo(NestGenerator.ChamberCount));
            Assert.That(nest.NestChamberCount, Is.InRange(28, 32));
            Assert.That(nest.Arena.Type, Is.EqualTo(ChamberType.Arena));

            var seen = new HashSet<int> { nest.Arena.Id };
            var queue = new Queue<int>(seen);
            while (queue.Count > 0)
                foreach (int next in nest.Get(queue.Dequeue()).Neighbours)
                    if (seen.Add(next))
                        queue.Enqueue(next);

            Assert.That(seen.Count, Is.EqualTo(nest.Chambers.Count), "every chamber is reachable from the arena");
        }

        [Test]
        public void Generate_HasSpecialChambers()
        {
            var nest = NestGenerator.Generate(7);

            Assert.That(nest.QueenChamber.Type, Is.EqualTo(ChamberType.QueenChamber));
            Assert.That(nest.Nursery.Type, Is.EqualTo(ChamberType.Nursery));
            Assert.That(nest.Entrance.Type, Is.EqualTo(ChamberType.Entrance));
            Assert.That(nest.SeedStores.Count, Is.EqualTo(2));
            Assert.That(nest.AreConnected(nest.QueenChamber.Id, nest.Nursery.Id), Is.True);
            Assert.That(nest.AreConnected(nest.Entrance.Id, nest.Arena.Id), Is.True);
            float queenTrip = nest.PathLength(nest.FindPath(nest.Arena.Id, nest.QueenChamber.Id));
            Assert.That(queenTrip, Is.GreaterThan(4f), "the queen lives far from the arena");
        }

        [Test]
        public void Generate_KeepsArenaAndWaterChamberFreeOfChambers()
        {
            var nest = NestGenerator.Generate(2026);
            var board = nest.Board;

            Assert.That(board.Contains(new Vec2(nest.ArenaRect.MinX, nest.ArenaRect.MinY)), Is.True);
            Assert.That(board.Contains(new Vec2(nest.ArenaRect.MaxX, nest.ArenaRect.MaxY)), Is.True);
            foreach (var c in nest.Chambers)
            {
                if (c.Type == ChamberType.Arena)
                    continue;
                Assert.That(Overlaps(c, nest.ArenaRect), Is.False, $"chamber {c.Id} under the arena");
                Assert.That(Overlaps(c, NestGenerator.WaterChamberRect), Is.False, $"chamber {c.Id} over the water chamber");
                Assert.That(c.Center.X - c.RadiusX > board.MinX && c.Center.X + c.RadiusX < board.MaxX, Is.True);
                Assert.That(c.Center.Y - c.RadiusY > board.MinY && c.Center.Y + c.RadiusY < board.MaxY, Is.True);
            }
        }

        [Test]
        public void Generate_IsDeterministicForSameSeed()
        {
            var a = NestGenerator.Generate(42);
            var b = NestGenerator.Generate(42);

            Assert.That(a.Tunnels.Count, Is.EqualTo(b.Tunnels.Count));
            for (int i = 0; i < a.Chambers.Count; i++)
                Assert.That(a.Chambers[i].Center, Is.EqualTo(b.Chambers[i].Center));
        }

        [Test]
        public void FindPath_FromArenaToQueen_FollowsTunnels()
        {
            var nest = NestGenerator.Generate(2026);

            var path = nest.FindPath(nest.Arena.Id, nest.QueenChamber.Id);

            Assert.That(path[0], Is.EqualTo(nest.Arena.Id));
            Assert.That(path[1], Is.EqualTo(nest.Entrance.Id));
            Assert.That(path[path.Count - 1], Is.EqualTo(nest.QueenChamber.Id));
            for (int i = 1; i < path.Count; i++)
                Assert.That(nest.AreConnected(path[i - 1], path[i]), Is.True, $"step {i} uses a tunnel");
        }

        [Test]
        public void ChambersDoNotOverlap()
        {
            var nest = NestGenerator.Generate(2026);
            var chambers = nest.Chambers;

            for (int i = 0; i < chambers.Count; i++)
            for (int j = i + 1; j < chambers.Count; j++)
            {
                if (chambers[i].Type == ChamberType.Arena || chambers[j].Type == ChamberType.Arena)
                    continue;
                float dx = System.Math.Abs(chambers[i].Center.X - chambers[j].Center.X);
                float dy = System.Math.Abs(chambers[i].Center.Y - chambers[j].Center.Y);
                bool apart = dx > chambers[i].RadiusX + chambers[j].RadiusX || dy > chambers[i].RadiusY + chambers[j].RadiusY;
                Assert.That(apart, Is.True, $"chambers {i} and {j} overlap");
            }
        }

        static bool Overlaps(Chamber c, Rect2 r) =>
            c.Center.X + c.RadiusX > r.MinX && c.Center.X - c.RadiusX < r.MaxX &&
            c.Center.Y + c.RadiusY > r.MinY && c.Center.Y - c.RadiusY < r.MaxY;
    }
}
