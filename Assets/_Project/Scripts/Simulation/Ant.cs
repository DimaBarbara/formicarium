using System;
using System.Collections.Generic;

namespace Formicarium.Simulation
{
    public enum AntRole
    {
        Queen,
        Nurse,
        Forager,

        /// <summary>Large-headed major worker that cracks seeds into "ant bread" in the seed stores.</summary>
        Miller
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
        MillingSeed,
        FetchingFood,
        FeedingBrood,
        TendingBrood,
        GoingToCricket,
        CarryingProtein,
        GoingToHoney,
        DrinkingHoney,
        LayingEggs
    }

    /// <summary>Things an ant remembers doing, for its diary.</summary>
    public enum AntDeed
    {
        Eclosed,
        BroughtSeed,
        MilledSeed,
        FedLarvae,
        TendedBrood,
        BroughtProtein,
        DrankHoney,
        LaidEggs
    }

    public readonly struct DiaryEntry
    {
        public DiaryEntry(float time, AntDeed deed, int count)
        {
            Time = time;
            Deed = deed;
            Count = count;
        }

        public float Time { get; }
        public AntDeed Deed { get; }
        public int Count { get; }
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
        const int DiaryLength = 8;

        internal readonly Queue<Waypoint> Route = new Queue<Waypoint>();
        readonly List<DiaryEntry> diary = new List<DiaryEntry>();
        internal float Speed;
        internal float Resilience;
        internal float Timer;
        internal float TimerTotal;
        internal float RouteTotal;
        internal int TargetItemId = -1;

        internal Ant(int id, AntRole role, Vec2 position, int chamberId, float size, float bornAt)
        {
            Id = id;
            Role = role;
            Position = position;
            ChamberId = chamberId;
            TargetChamberId = chamberId;
            Size = size;
            BornAt = bornAt;
        }

        public int Id { get; }
        public AntRole Role { get; internal set; }
        public AntTask Task { get; internal set; }
        public Vec2 Position { get; internal set; }

        /// <summary>Direction of travel in radians (0 = +x, counter-clockwise).</summary>
        public float Heading { get; internal set; }

        /// <summary>Chamber the ant is in, or the last one it passed through.</summary>
        public int ChamberId { get; internal set; }

        public int TargetChamberId { get; internal set; }
        public bool CarryingSeed { get; internal set; }
        public bool CarryingFood { get; internal set; }
        public bool CarryingProtein { get; internal set; }

        /// <summary>0 = dead, 1 = perfectly healthy.</summary>
        public float Health { get; internal set; } = 1f;

        /// <summary>Simulated seconds since the ant eclosed (starter ants begin older).</summary>
        public float Age { get; internal set; }

        public float BornAt { get; }

        /// <summary>Body size multiplier; Messor workers range from small minors to big-headed majors.</summary>
        public float Size { get; }

        public bool IsMajor => Size > 1.08f;

        /// <summary>A name the player gave this ant, or null.</summary>
        public string Nickname { get; set; }

        public bool IsMoving => Route.Count > 0;

        public IReadOnlyList<DiaryEntry> Diary => diary;

        /// <summary>How far the ant is through its current task, 0–1.</summary>
        public float TaskProgress
        {
            get
            {
                if (IsMoving && RouteTotal > 0.01f)
                    return Math.Clamp(1f - RemainingRoute() / RouteTotal, 0f, 1f);
                if (TimerTotal > 0.01f)
                    return Math.Clamp(1f - Timer / TimerTotal, 0f, 1f);
                return 0f;
            }
        }

        internal float RemainingRoute()
        {
            float length = 0f;
            var from = Position;
            foreach (var waypoint in Route)
            {
                length += Vec2.Distance(from, waypoint.Position);
                from = waypoint.Position;
            }

            return length;
        }

        internal void StartTimer(float seconds)
        {
            Timer = seconds;
            TimerTotal = seconds;
        }

        /// <summary>Adds to the diary, merging repeats of the same deed within one in-game day.</summary>
        internal void Record(AntDeed deed, float time, float dayLength)
        {
            if (diary.Count > 0)
            {
                var last = diary[diary.Count - 1];
                if (last.Deed == deed && (int)(last.Time / dayLength) == (int)(time / dayLength))
                {
                    diary[diary.Count - 1] = new DiaryEntry(last.Time, deed, last.Count + 1);
                    return;
                }
            }

            diary.Add(new DiaryEntry(time, deed, 1));
            if (diary.Count > DiaryLength)
                diary.RemoveAt(0);
        }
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

    /// <summary>A seed lying in the arena.</summary>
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

    public enum FoodKind
    {
        Seeds,
        Cricket,
        HoneyWater
    }

    public enum ArenaItemKind
    {
        Cricket,
        Leftovers,
        HoneyWater
    }

    /// <summary>A cricket, its leftovers, or a honey-water feeder in the arena.</summary>
    public sealed class ArenaItem
    {
        internal ArenaItem(int id, ArenaItemKind kind, Vec2 position, int amount, float placedAt)
        {
            Id = id;
            Kind = kind;
            Position = position;
            Amount = amount;
            PlacedAt = placedAt;
        }

        public int Id { get; }
        public ArenaItemKind Kind { get; internal set; }
        public Vec2 Position { get; }

        /// <summary>Cricket pieces or honey sips left.</summary>
        public int Amount { get; internal set; }

        public float PlacedAt { get; }
    }

    public enum ColonyEventKind
    {
        Founded,
        Watered,
        HeaterChanged,
        FoodPlaced,
        Cleaned,
        CricketEaten,
        WorkerEclosed,
        QueenDied,
        WorkersDying,
        BroodDying,
        Issue
    }

    /// <summary>One line of the colony journal. Text is produced by the game layer.</summary>
    public readonly struct ColonyEvent
    {
        public ColonyEvent(float time, ColonyEventKind kind, int antId = -1, int value = 0, CareIssue issue = default)
        {
            Time = time;
            Kind = kind;
            AntId = antId;
            Value = value;
            Issue = issue;
        }

        public float Time { get; }
        public ColonyEventKind Kind { get; }
        public int AntId { get; }

        /// <summary>Kind-specific number: heater mode, food kind, count, role…</summary>
        public int Value { get; }

        public CareIssue Issue { get; }
    }
}
