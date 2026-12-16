using System;
using System.Collections.Generic;

namespace Formicarium.Simulation
{
    /// <summary>
    /// The whole simulation: nest, climate, ants, brood and seeds. Advance it with <see cref="Tick"/>;
    /// the player cares for it with <see cref="Water"/>, <see cref="Heat"/> and <see cref="AddSeeds"/>.
    /// Pure C#, no Unity types, deterministic for a given seed and sequence of calls.
    /// </summary>
    public sealed class Colony
    {
        public const float DayLength = 120f;
        public const int MaxPopulation = 90;
        public const int StoreCapacity = 60;
        public const int MaxArenaSeeds = 60;
        public const float EggInterval = 18f;

        const float StepSize = 0.1f;
        const int MaxEvents = 30;
        static readonly float[] StageDuration = { 25f, 35f, 25f };

        readonly Random rng;
        readonly List<Ant> ants = new List<Ant>();
        readonly List<Brood> brood = new List<Brood>();
        readonly List<ArenaSeed> arenaSeeds = new List<ArenaSeed>();
        readonly List<ColonyEvent> events = new List<ColonyEvent>();
        readonly Dictionary<int, int> storeSeeds = new Dictionary<int, int>();
        readonly Dictionary<string, float> lastReport = new Dictionary<string, float>();
        readonly List<Chamber> restChambers = new List<Chamber>();

        int nextAntId = 1;
        int nextBroodId = 1;
        int nextSeedId = 1;
        float eggTimer;
        float foodDebt;

        public Colony(Nest nest, Climate climate, int seed)
        {
            Nest = nest ?? throw new ArgumentNullException(nameof(nest));
            Climate = climate ?? throw new ArgumentNullException(nameof(climate));
            rng = new Random(seed);
            foreach (var store in nest.SeedStores)
                storeSeeds[store.Id] = 0;
            foreach (var chamber in nest.Chambers)
                if (chamber.Type == ChamberType.Gallery || chamber.Type == ChamberType.Entrance)
                    restChambers.Add(chamber);
            Wellbeing = Wellbeing.Evaluate(climate, 0, 0f);
        }

        public Nest Nest { get; }
        public Climate Climate { get; }
        public Wellbeing Wellbeing { get; private set; }

        /// <summary>Simulated seconds since the colony was founded.</summary>
        public float Time { get; private set; }

        public int Day => 1 + (int)(Time / DayLength);

        /// <summary>0 = fed, 1 = starving. Rises only while the seed stores are empty.</summary>
        public float Hunger { get; private set; }

        public Ant Queen { get; private set; }
        public bool IsQueenAlive => Queen != null;
        public bool IsExtinct => ants.Count == 0;

        public IReadOnlyList<Ant> Ants => ants;
        public IReadOnlyList<Brood> Brood => brood;
        public IReadOnlyList<ArenaSeed> ArenaSeeds => arenaSeeds;

        /// <summary>Colony log, oldest first.</summary>
        public IReadOnlyList<ColonyEvent> Events => events;

        public int TotalSeedsHarvested { get; private set; }
        public int TotalBorn { get; private set; }
        public int TotalDied { get; private set; }
        public int TotalBroodLost { get; private set; }

        public int WorkerCount => ants.Count - (Queen != null ? 1 : 0);
        public int BroodCapacity => 4 + (int)(WorkerCount * 0.6f);

        public int StoredSeeds
        {
            get
            {
                int total = 0;
                foreach (var count in storeSeeds.Values)
                    total += count;
                return total;
            }
        }

        public int SeedsInStore(int chamberId) => storeSeeds.TryGetValue(chamberId, out int count) ? count : 0;

        public int CountRole(AntRole role)
        {
            int count = 0;
            foreach (var ant in ants)
                if (ant.Role == role)
                    count++;
            return count;
        }

        public int CountBrood(BroodStage stage)
        {
            int count = 0;
            foreach (var b in brood)
                if (b.Stage == stage)
                    count++;
            return count;
        }

        public Ant FindAnt(int id)
        {
            foreach (var ant in ants)
                if (ant.Id == id)
                    return ant;
            return null;
        }

        /// <summary>A small founding colony: queen, 4 nurses, 10 foragers, some brood and seeds.</summary>
        public static Colony CreateStarter(int seed = 2026)
        {
            var colony = new Colony(NestGenerator.Generate(seed), new Climate(60f, 25f), seed);
            colony.SpawnStarterPopulation();
            return colony;
        }

        void SpawnStarterPopulation()
        {
            Queen = SpawnAnt(AntRole.Queen, Nest.QueenChamber);
            for (int i = 0; i < 4; i++)
                SpawnAnt(AntRole.Nurse, Nest.Nursery);
            for (int i = 0; i < 10; i++)
                SpawnAnt(AntRole.Forager, i < 3 ? Nest.Arena : RandomRestChamber());

            AddBrood(BroodStage.Egg, 4);
            AddBrood(BroodStage.Larva, 3);
            AddBrood(BroodStage.Pupa, 2);

            foreach (var store in Nest.SeedStores)
                storeSeeds[store.Id] = 10;
            ScatterSeeds(6);
            Log("A young Messor structor colony has moved into the formicarium.");
        }

        void AddBrood(BroodStage stage, int count)
        {
            for (int i = 0; i < count; i++)
            {
                var b = new Brood(nextBroodId++, stage, BroodSpot());
                b.Progress = (float)rng.NextDouble() * 0.8f;
                brood.Add(b);
            }
        }

        // ---------------------------------------------------------------- player actions

        public void Water()
        {
            Climate.Water();
            Log($"You watered the nest. Humidity is now {Climate.Humidity:0}%.");
        }

        public void Heat()
        {
            Climate.Heat();
            Log($"You switched on the heat mat. The nest is {Climate.Temperature:0.0} °C.");
        }

        public int AddSeeds(int count = 12)
        {
            int added = ScatterSeeds(count);
            if (added > 0)
                Log($"You scattered {added} seeds in the arena.");
            else
                Log("The arena is already full of seeds.");
            return added;
        }

        int ScatterSeeds(int count)
        {
            var arena = Nest.ArenaRect;
            float centre = Range(arena.MinX + 1.2f, arena.MaxX - 1.2f);
            int added = 0;
            for (int i = 0; i < count && arenaSeeds.Count < MaxArenaSeeds; i++)
            {
                float x = Math.Clamp(centre + Range(-1.2f, 1.2f), arena.MinX + 0.3f, arena.MaxX - 0.3f);
                arenaSeeds.Add(new ArenaSeed(nextSeedId++, new Vec2(x, Nest.ArenaFloorY + 0.03f)));
                added++;
            }

            return added;
        }

        // ---------------------------------------------------------------- simulation

        /// <summary>Advance the simulation by <paramref name="seconds"/> of game time.</summary>
        public void Tick(float seconds)
        {
            while (seconds > 1e-5f)
            {
                float dt = Math.Min(StepSize, seconds);
                Step(dt);
                seconds -= dt;
            }
        }

        void Step(float dt)
        {
            Time += dt;
            Climate.Tick(dt);
            UpdateFood(dt);
            Wellbeing = Wellbeing.Evaluate(Climate, StoredSeeds, Hunger);
            UpdateQueenLaying(dt);
            UpdateBrood(dt);

            for (int i = ants.Count - 1; i >= 0; i--)
            {
                var ant = ants[i];
                ant.Age += dt;
                switch (ant.Role)
                {
                    case AntRole.Queen: UpdateQueen(ant, dt); break;
                    case AntRole.Nurse: UpdateNurse(ant, dt); break;
                    default: UpdateForager(ant, dt); break;
                }

                UpdateHealth(ant, dt);
                if (ant.Health <= 0f)
                    KillAnt(i);
            }

            foreach (var issue in Wellbeing.Issues)
                Report("issue:" + issue, $"The nest is {issue}.", 45f);
        }

        void UpdateFood(float dt)
        {
            int larvae = CountBrood(BroodStage.Larva);
            float rate = 0.004f * WorkerCount + 0.006f * larvae + (Queen != null ? 0.01f : 0f);
            foodDebt += rate * dt;
            while (foodDebt >= 1f && TakeStoredSeed())
                foodDebt -= 1f;

            if (foodDebt >= 1f)
            {
                foodDebt = 1f;
                Hunger = Math.Min(1f, Hunger + dt / 90f);
            }
            else
            {
                Hunger = Math.Max(0f, Hunger - dt / 30f);
            }
        }

        bool TakeStoredSeed()
        {
            int bestStore = -1;
            int bestCount = 0;
            foreach (var pair in storeSeeds)
            {
                if (pair.Value > bestCount)
                {
                    bestCount = pair.Value;
                    bestStore = pair.Key;
                }
            }

            if (bestStore < 0)
                return false;
            storeSeeds[bestStore] = bestCount - 1;
            return true;
        }

        void UpdateQueenLaying(float dt)
        {
            if (Queen == null)
                return;

            if (Queen.Task == AntTask.LayingEggs)
            {
                Queen.Timer -= dt;
                if (Queen.Timer <= 0f)
                    Queen.Task = AntTask.Resting;
            }

            eggTimer += dt * Wellbeing.Overall;
            if (eggTimer < EggInterval)
                return;
            eggTimer = 0f;

            if (brood.Count >= BroodCapacity || ants.Count + brood.Count >= MaxPopulation || StoredSeeds == 0)
                return;

            brood.Add(new Brood(nextBroodId++, BroodStage.Egg, BroodSpot()));
            Queen.Task = AntTask.LayingEggs;
            Queen.Timer = 3f;
            Queen.Route.Clear();
        }

        void UpdateBrood(float dt)
        {
            float wellbeing = Wellbeing.Overall;
            bool starving = StoredSeeds == 0 && Hunger > 0.3f;

            for (int i = brood.Count - 1; i >= 0; i--)
            {
                var b = brood[i];
                if (wellbeing < 0.3f && rng.NextDouble() < (0.3f - wellbeing) * 0.03f * dt)
                {
                    brood.RemoveAt(i);
                    TotalBroodLost++;
                    Report("brood-loss", $"Brood is dying in the nursery: the nest is {Wellbeing.MainIssue}.", 20f);
                    continue;
                }

                if (b.Stage == BroodStage.Larva && starving)
                    continue;

                b.Progress += (0.25f + 0.75f * wellbeing) / StageDuration[(int)b.Stage] * dt;
                if (b.Progress < 1f)
                    continue;

                if (b.Stage == BroodStage.Pupa)
                {
                    brood.RemoveAt(i);
                    Eclose(b);
                }
                else
                {
                    b.Stage++;
                    b.Progress = 0f;
                }
            }
        }

        void Eclose(Brood pupa)
        {
            int nurses = CountRole(AntRole.Nurse);
            var role = nurses < Math.Max(2, (int)(WorkerCount * 0.3f)) ? AntRole.Nurse : AntRole.Forager;
            var ant = SpawnAnt(role, Nest.Nursery);
            ant.Position = pupa.Position;
            TotalBorn++;
            Log($"{ant.Name} has eclosed in the nursery and joins the {(role == AntRole.Nurse ? "nurses" : "foragers")}.");
        }

        void UpdateHealth(Ant ant, float dt)
        {
            float wellbeing = Wellbeing.Overall;
            if (wellbeing < 0.5f)
                ant.Health -= (0.5f - wellbeing) * 0.012f * dt / ant.Resilience;
            else
                ant.Health = Math.Min(1f, ant.Health + 0.004f * dt);
        }

        void KillAnt(int index)
        {
            var ant = ants[index];
            if (ant.TargetSeedId >= 0)
            {
                var seed = FindSeed(ant.TargetSeedId);
                if (seed != null)
                    seed.ClaimedBy = -1;
            }

            ants.RemoveAt(index);
            TotalDied++;
            if (ant == Queen)
            {
                Queen = null;
                Log("The queen has died. Without her the colony cannot grow.");
            }
            else
            {
                Report("deaths", $"Workers are dying: the nest is {Wellbeing.MainIssue}.", 15f);
            }
        }

        // ---------------------------------------------------------------- behaviour

        void UpdateQueen(Ant queen, float dt)
        {
            if (queen.Task != AntTask.LayingEggs)
            {
                queen.Task = AntTask.Resting;
                if (!queen.IsMoving && rng.NextDouble() < dt * 0.08)
                    queen.Route.Enqueue(new Waypoint(Nest.RandomPointIn(Nest.QueenChamber, rng), Nest.QueenChamber.Id));
            }

            Move(queen, dt);
        }

        void UpdateForager(Ant ant, float dt)
        {
            switch (ant.Task)
            {
                case AntTask.Idle:
                    DecideForager(ant);
                    break;

                case AntTask.GoingToSeed:
                {
                    var seed = FindSeed(ant.TargetSeedId);
                    if (seed == null)
                    {
                        ant.TargetSeedId = -1;
                        ant.Task = AntTask.Idle;
                        break;
                    }

                    if (!Move(ant, dt))
                        break;

                    arenaSeeds.Remove(seed);
                    ant.TargetSeedId = -1;
                    var store = ChooseStore(ant);
                    if (store == null)
                    {
                        ant.Task = AntTask.Idle;
                        break;
                    }

                    ant.CarryingSeed = true;
                    RouteTo(ant, store, Nest.RandomPointIn(store, rng));
                    ant.Task = AntTask.CarryingSeed;
                    break;
                }

                case AntTask.CarryingSeed:
                    if (Move(ant, dt))
                    {
                        ant.Task = AntTask.StoringSeed;
                        ant.Timer = 1.2f;
                    }

                    break;

                case AntTask.StoringSeed:
                    ant.Timer -= dt;
                    if (ant.Timer <= 0f)
                    {
                        if (storeSeeds.ContainsKey(ant.ChamberId))
                            storeSeeds[ant.ChamberId] = Math.Min(StoreCapacity, storeSeeds[ant.ChamberId] + 1);
                        ant.CarryingSeed = false;
                        TotalSeedsHarvested++;
                        ant.Task = AntTask.Idle;
                    }

                    break;

                case AntTask.Patrolling:
                    ant.Timer -= dt;
                    if (HasFreeSeed() && StoreHasRoom())
                    {
                        ant.Task = AntTask.Idle;
                        break;
                    }

                    if (Move(ant, dt))
                    {
                        if (ant.Timer > 0f)
                            ant.Route.Enqueue(new Waypoint(Nest.RandomPointIn(Nest.Arena, rng), Nest.Arena.Id));
                        else
                            ant.Task = AntTask.Idle;
                    }

                    break;

                case AntTask.Walking:
                    if (Move(ant, dt))
                    {
                        ant.Task = AntTask.Resting;
                        ant.Timer = Range(5f, 12f);
                    }

                    break;

                default:
                    Rest(ant, dt, wakeForSeeds: true);
                    break;
            }
        }

        void DecideForager(Ant ant)
        {
            if (ChooseStore(ant) != null)
            {
                var seed = ClosestFreeSeed(ant.Position);
                if (seed != null)
                {
                    seed.ClaimedBy = ant.Id;
                    ant.TargetSeedId = seed.Id;
                    RouteTo(ant, Nest.Arena, seed.Position);
                    ant.Task = AntTask.GoingToSeed;
                    return;
                }
            }

            if (rng.NextDouble() < 0.35)
            {
                RouteTo(ant, Nest.Arena, Nest.RandomPointIn(Nest.Arena, rng));
                ant.Task = AntTask.Patrolling;
                ant.Timer = Range(5f, 10f);
                return;
            }

            var chamber = RandomRestChamber();
            RouteTo(ant, chamber, Nest.RandomPointIn(chamber, rng));
            ant.Task = AntTask.Walking;
        }

        void UpdateNurse(Ant ant, float dt)
        {
            switch (ant.Task)
            {
                case AntTask.Idle:
                    DecideNurse(ant);
                    break;

                case AntTask.FetchingFood:
                    if (Move(ant, dt))
                    {
                        ant.CarryingFood = true;
                        RouteTo(ant, Nest.Nursery, NearBroodPoint());
                        ant.Task = AntTask.FeedingBrood;
                        ant.Timer = Range(3f, 6f);
                    }

                    break;

                case AntTask.FeedingBrood:
                    if (Move(ant, dt))
                    {
                        ant.Timer -= dt;
                        if (ant.Timer <= 0f)
                        {
                            ant.CarryingFood = false;
                            ant.Task = AntTask.Idle;
                        }
                    }

                    break;

                case AntTask.TendingBrood:
                    ant.Timer -= dt;
                    if (Move(ant, dt))
                    {
                        if (ant.Timer <= 0f)
                            ant.Task = AntTask.Idle;
                        else if (rng.NextDouble() < dt * 0.3)
                            ant.Route.Enqueue(new Waypoint(NearBroodPoint(), Nest.Nursery.Id));
                    }

                    break;

                case AntTask.Walking:
                    if (Move(ant, dt))
                    {
                        ant.Task = AntTask.Resting;
                        ant.Timer = Range(5f, 10f);
                    }

                    break;

                default:
                    Rest(ant, dt, wakeForSeeds: false);
                    break;
            }
        }

        void DecideNurse(Ant ant)
        {
            if (brood.Count > 0)
            {
                if (StoredSeeds > 0 && rng.NextDouble() < 0.45)
                {
                    var store = ClosestStore(ant.ChamberId, needsSeeds: true, needsRoom: false);
                    if (store != null)
                    {
                        RouteTo(ant, store, Nest.RandomPointIn(store, rng));
                        ant.Task = AntTask.FetchingFood;
                        return;
                    }
                }

                RouteTo(ant, Nest.Nursery, NearBroodPoint());
                ant.Task = AntTask.TendingBrood;
                ant.Timer = Range(6f, 12f);
                return;
            }

            var chamber = rng.NextDouble() < 0.5 ? Nest.Nursery : Nest.QueenChamber;
            RouteTo(ant, chamber, Nest.RandomPointIn(chamber, rng));
            ant.Task = AntTask.Walking;
        }

        void Rest(Ant ant, float dt, bool wakeForSeeds)
        {
            ant.Task = AntTask.Resting;
            ant.Timer -= dt;
            Move(ant, dt);

            if (wakeForSeeds && HasFreeSeed() && StoreHasRoom() && rng.NextDouble() < dt * 0.6)
            {
                ant.Task = AntTask.Idle;
                return;
            }

            if (ant.Timer <= 0f && !ant.IsMoving)
            {
                ant.Task = AntTask.Idle;
                return;
            }

            if (!ant.IsMoving && rng.NextDouble() < dt * 0.12)
            {
                var chamber = Nest.Get(ant.ChamberId);
                ant.Route.Enqueue(new Waypoint(Nest.RandomPointIn(chamber, rng), chamber.Id));
            }
        }

        // ---------------------------------------------------------------- movement

        void RouteTo(Ant ant, Chamber target, Vec2 point)
        {
            ant.Route.Clear();
            ant.TargetChamberId = target.Id;
            if (ant.ChamberId != target.Id)
            {
                foreach (int id in Nest.FindPath(ant.ChamberId, target.Id))
                    ant.Route.Enqueue(new Waypoint(Nest.Get(id).Center, id));
            }

            ant.Route.Enqueue(new Waypoint(point, target.Id));
        }

        /// <summary>Walks the ant along its route. Returns true once it has nowhere left to go.</summary>
        static bool Move(Ant ant, float dt)
        {
            float speed = ant.Speed * (ant.Health < 0.3f ? 0.5f : 1f);
            float remaining = speed * dt;
            while (remaining > 0f && ant.Route.Count > 0)
            {
                var waypoint = ant.Route.Peek();
                var delta = waypoint.Position - ant.Position;
                float length = delta.Length;
                if (length > 1e-4f)
                    ant.Heading = MathF.Atan2(delta.Y, delta.X);

                if (length <= remaining)
                {
                    ant.Position = waypoint.Position;
                    ant.ChamberId = waypoint.ChamberId;
                    ant.Route.Dequeue();
                    remaining -= length;
                }
                else
                {
                    ant.Position += delta / length * remaining;
                    remaining = 0f;
                }
            }

            return ant.Route.Count == 0;
        }

        // ---------------------------------------------------------------- helpers

        Ant SpawnAnt(AntRole role, Chamber chamber)
        {
            var ant = new Ant(nextAntId++, role, Nest.RandomPointIn(chamber, rng), chamber.Id,
                role == AntRole.Queen ? 1f : Range(0.85f, 1.15f))
            {
                Speed = role == AntRole.Queen ? 0.2f : Range(0.55f, 0.8f),
                Resilience = role == AntRole.Queen ? 3f : Range(0.8f, 1.3f),
                Heading = Range(0f, MathF.PI * 2f),
                Task = role == AntRole.Queen ? AntTask.Resting : AntTask.Idle
            };
            ants.Add(ant);
            return ant;
        }

        Vec2 BroodSpot() => Nest.RandomPointIn(Nest.Nursery, rng);

        Vec2 NearBroodPoint()
        {
            if (brood.Count == 0)
                return Nest.RandomPointIn(Nest.Nursery, rng);
            var b = brood[rng.Next(brood.Count)];
            return b.Position + new Vec2(Range(-0.12f, 0.12f), Range(-0.04f, 0.06f));
        }

        Chamber RandomRestChamber() => restChambers[rng.Next(restChambers.Count)];

        Chamber ChooseStore(Ant ant) => ClosestStore(ant.ChamberId, needsSeeds: false, needsRoom: true);

        Chamber ClosestStore(int fromChamber, bool needsSeeds, bool needsRoom)
        {
            Chamber best = null;
            float bestLength = float.MaxValue;
            foreach (var store in Nest.SeedStores)
            {
                int count = SeedsInStore(store.Id);
                if (needsSeeds && count == 0)
                    continue;
                if (needsRoom && count >= StoreCapacity)
                    continue;
                float length = Nest.PathLength(Nest.FindPath(fromChamber, store.Id));
                if (length < bestLength)
                {
                    bestLength = length;
                    best = store;
                }
            }

            return best;
        }

        bool StoreHasRoom()
        {
            foreach (var count in storeSeeds.Values)
                if (count < StoreCapacity)
                    return true;
            return false;
        }

        bool HasFreeSeed()
        {
            foreach (var seed in arenaSeeds)
                if (!seed.IsClaimed)
                    return true;
            return false;
        }

        ArenaSeed ClosestFreeSeed(Vec2 from)
        {
            ArenaSeed best = null;
            float bestDistance = float.MaxValue;
            foreach (var seed in arenaSeeds)
            {
                if (seed.IsClaimed)
                    continue;
                float d = Vec2.Distance(from, seed.Position);
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = seed;
                }
            }

            return best;
        }

        ArenaSeed FindSeed(int id)
        {
            foreach (var seed in arenaSeeds)
                if (seed.Id == id)
                    return seed;
            return null;
        }

        float Range(float min, float max) => min + (float)rng.NextDouble() * (max - min);

        void Log(string text)
        {
            events.Add(new ColonyEvent(Time, text));
            if (events.Count > MaxEvents)
                events.RemoveAt(0);
        }

        void Report(string key, string text, float minInterval)
        {
            if (lastReport.TryGetValue(key, out float last) && Time - last < minInterval)
                return;
            lastReport[key] = Time;
            Log(text);
        }

        // ---------------------------------------------------------------- descriptions

        /// <summary>What the ant is doing, in plain words for the follow panel.</summary>
        public string DescribeActivity(Ant ant)
        {
            string text = ant.Task switch
            {
                AntTask.LayingEggs => "Laying an egg",
                AntTask.Resting when ant.Role == AntRole.Queen => "Resting in the royal chamber",
                AntTask.Resting => $"Resting in {Nest.Get(ant.ChamberId).DisplayName}",
                AntTask.Walking => $"Walking to {Nest.Get(ant.TargetChamberId).DisplayName}",
                AntTask.GoingToSeed => ant.ChamberId == Nest.Arena.Id
                    ? "Walking over to a seed in the arena"
                    : "Heading out to the arena for a seed",
                AntTask.CarryingSeed => "Carrying a seed to the seed store",
                AntTask.StoringSeed => "Stacking a seed in the seed store",
                AntTask.Patrolling => "Searching the arena for seeds",
                AntTask.FetchingFood => "Fetching seed meal for the brood",
                AntTask.FeedingBrood => "Feeding the larvae",
                AntTask.TendingBrood => "Tending the eggs and larvae",
                _ => "Deciding what to do next"
            };

            if (ant.Health < 0.35f)
                text += " (weak)";
            return text;
        }
    }
}
