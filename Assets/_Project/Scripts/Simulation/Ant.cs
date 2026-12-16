using System.Collections.Generic;

namespace Formicarium.Simulation
{
    public enum AntRole
    {
        Queen,
        Nurse,
        Forager
    }

    public enum AntTask
    {
        Idle,
        Walking,
        Resting,
        GoingToSeed,
        CarryingSeed,
        StoringSeed,
        Patrolling,
        FetchingFood,
        FeedingBrood,
        TendingBrood,
        LayingEggs
    }

    internal readonly struct Waypoint
    {
        public Waypoint(Vec2 position, int chamberId)
        {
            Position = position;
            ChamberId = chamberId;
        }

        public Vec2 Position { get; }

        /// <summary>Chamber the ant counts as being in once it reaches this point.</summary>
        public int ChamberId { get; }
    }

    public sealed class Ant
    {
        internal readonly Queue<Waypoint> Route = new Queue<Waypoint>();
        internal float Speed;
        internal float Resilience;
        internal float Timer;
        internal int TargetSeedId = -1;

        internal Ant(int id, AntRole role, Vec2 position, int chamberId, float size)
        {
            Id = id;
            Role = role;
            Position = position;
            ChamberId = chamberId;
            TargetChamberId = chamberId;
            Size = size;
        }

        public int Id { get; }
        public AntRole Role { get; internal set; }
        public AntTask Task { get; internal set; }
        public Vec2 Position { get; internal set; }

        /// <summary>Direction of travel in radians (0 = right, counter-clockwise).</summary>
        public float Heading { get; internal set; }

        /// <summary>Chamber the ant is in, or the last one it passed through.</summary>
        public int ChamberId { get; internal set; }

        public int TargetChamberId { get; internal set; }
        public bool CarryingSeed { get; internal set; }
        public bool CarryingFood { get; internal set; }

        /// <summary>0 = dead, 1 = perfectly healthy.</summary>
        public float Health { get; internal set; } = 1f;

        /// <summary>Age in simulated seconds.</summary>
        public float Age { get; internal set; }

        /// <summary>Body size multiplier (Messor workers vary in size).</summary>
        public float Size { get; }

        public bool IsMoving => Route.Count > 0;

        public string Name => Role == AntRole.Queen ? "Queen" : $"Worker #{Id}";

        public string RoleName => Role switch
        {
            AntRole.Queen => "Queen",
            AntRole.Nurse => "Nurse",
            _ => "Forager"
        };
    }

    public enum BroodStage
    {
        Egg,
        Larva,
        Pupa
    }

    public sealed class Brood
    {
        internal Brood(int id, BroodStage stage, Vec2 position)
        {
            Id = id;
            Stage = stage;
            Position = position;
        }

        public int Id { get; }
        public BroodStage Stage { get; internal set; }

        /// <summary>Progress through the current stage, 0–1.</summary>
        public float Progress { get; internal set; }

        public Vec2 Position { get; }
    }

    /// <summary>A seed lying on the arena floor.</summary>
    public sealed class ArenaSeed
    {
        internal int ClaimedBy = -1;

        internal ArenaSeed(int id, Vec2 position)
        {
            Id = id;
            Position = position;
        }

        public int Id { get; }
        public Vec2 Position { get; }
        public bool IsClaimed => ClaimedBy >= 0;
    }

    public readonly struct ColonyEvent
    {
        public ColonyEvent(float time, string text)
        {
            Time = time;
            Text = text;
        }

        public float Time { get; }
        public string Text { get; }
    }
}
