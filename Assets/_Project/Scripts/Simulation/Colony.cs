using System;
using System.Collections.Generic;

namespace Formicarium.Simulation
{
    /// <summary>
    /// The whole simulation: nest, climate, ants, brood, food and cleanliness. Advance it with
    /// <see cref="Tick"/>; the player cares for it with <see cref="Water"/>, <see cref="SetHeater"/>,
    /// <see cref="PlaceFood"/> and <see cref="Clean"/>. Pure C#, deterministic for a seed and call sequence.
    /// </summary>
    public sealed class Colony
    {
        public const float DayLength = 120f;

        /// <summary>The in-game clock starts at 06:00 on day 1.</summary>
        public const float ClockStartHours = 6f;

        public const int MaxPopulation = 90;
        public const int StoreCapacity = 60;
        public const int MaxArenaSeeds = 60;
        public const int SeedsPerPortion = 20;
        public const int CricketPieces = 6;
        public const int HoneySips = 10;
        public const float EggInterval = 16f;

        const float StepSize = 0.1f;
        const int MaxEvents = 60;
        static readonly float[] StageDuration = { 25f, 35f, 25f };

        readonly Random rng;
        readonly List<Ant> ants = new List<Ant>();
        readonly List<Brood> brood = new List<Brood>();
        readonly List<ArenaSeed> arenaSeeds = new List<ArenaSeed>();
        readonly List<ArenaItem> arenaItems = new List<ArenaItem>();
        readonly List<ColonyEvent> events = new List<ColonyEvent>();
        readonly Dictionary<int, int> storeSeeds = new Dictionary<int, int>();
        readonly Dictionary<string, float> lastReport = new Dictionary<string, float>();
        readonly List<Chamber> restChambers = new List<Chamber>();

        int nextAntId = 1;
        int nextBroodId = 1;
        int nextItemId = 1;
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
            Cleanliness = 85f;
            Wellbeing = Wellbeing.Evaluate(climate, 0, 0f, Cleanliness);
        }

        public Nest Nest { get; }
        public Climate Climate { get; }
        public Wellbeing Wellbeing { get; private set; }

        /// <summary>Simulated seconds since the colony was founded.</summary>
        public float Time { get; private set; }

        public int Day => 1 + (int)(Time / DayLength);

        /// <summary>0 = midnight, 0.5 = noon.</summary>
        public float TimeOfDay => ((Time / DayLength) + ClockStartHours / 24f) % 1f;

        /// <summary>0 = fed, 1 = starving. Rises only while the seed stores are empty.</summary>
        public float Hunger { get; private set; }

        /// <summary>Protein for the larvae (from crickets), 0–1.</summary>
        public float Protein { get; private set; }

        /// <summary>Sugar for the workers (from honey water), 0–1.</summary>
        public float Sugar { get; private set; }

        /// <summary>How clean the nest and arena are, 0–100 %.</summary>
        public float Cleanliness { get; private set; }

        public Ant Queen { get; private set; }
        public bool IsQueenAlive => Queen != null;
        public bool IsExtinct => ants.Count == 0;

        public IReadOnlyList<Ant> Ants => ants;
        public IReadOnlyList<Brood> Brood => brood;
        public IReadOnlyList<ArenaSeed> ArenaSeeds => arenaSeeds;
        public IReadOnlyList<ArenaItem> ArenaItems => arenaItems;

        /// <summary>Colony journal, oldest first.</summary>
        public IReadOnlyList<ColonyEvent> Events => events;

        public int TotalSeedsHarvested { get; private set; }
        public int TotalBorn { get; private set; }
        public int TotalDied { get; private set; }
        public int TotalBroodLost { get; private set; }

        public int WorkerCount => ants.Count - (Queen != null ? 1 : 0);
        public int BroodCapacity => 6 + (int)(WorkerCount * 0.7f);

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

        /// <summary>Seeds eaten per in-game day at the current population.</summary>
        public float SeedsPerDay => ConsumptionPerSecond() * DayLength;

        /// <summary>How many in-game days the stored seeds will last.</summary>
        public float FoodDays => StoredSeeds / Math.Max(0.01f, SeedsPerDay);

        public bool HasLeftovers
        {
            get
            {
                foreach (var item in arenaItems)
                    if (item.Kind == ArenaItemKind.Leftovers)
                        return true;
                return false;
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

        /// <summary>A founding colony as offered on the start screen: the queen and 12 workers.</summary>
        public static Colony CreateStarter(int seed = 2026)
        {
            var colony = new Colony(NestGenerator.Generate(seed), new Climate(62f, 24f, HeaterMode.Low), seed);
            colony.SpawnStarterPopulation();
            return colony;
        }

        void SpawnStarterPopulation()
        {
            Queen = SpawnAnt(AntRole.Queen, Nest.QueenChamber, 1f);
            Queen.Age = DayLength * 30f;
            for (int i = 0; i < 3; i++)
                SpawnAnt(AntRole.Nurse, Nest.Nursery).Age = Range(5f, 40f) * DayLength;
            for (int i = 0; i < 2; i++)
                SpawnAnt(AntRole.Miller, Nest.SeedStores[i % Nest.SeedStores.Count], Range(1.09f, 1.15f)).Age = Range(5f, 40f) * DayLength;
            for (int i = 0; i < 7; i++)
                SpawnAnt(AntRole.Forager, i < 2 ? Nest.Arena : RandomRestChamber()).Age = Range(5f, 40f) * DayLength;

            AddBrood(BroodStage.Egg, 6);
            AddBrood(BroodStage.Larva, 4);
            AddBrood(BroodStage.Pupa, 2);

            foreach (var store in Nest.SeedStores)
                storeSeeds[store.Id] = 10;
            ScatterSeeds(8);
            Log(new ColonyEvent(Time, ColonyEventKind.Founded, value: WorkerCount));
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
            Log(new ColonyEvent(Time, ColonyEventKind.Watered, value: (int)Climate.Humidity));
        }

        public void SetHeater(HeaterMode mode)
        {
            if (Climate.Heater == mode)
                return;
            Climate.SetHeater(mode);
            Log(new ColonyEvent(Time, ColonyEventKind.HeaterChanged, value: (int)mode));
        }

        /// <summary>Puts food into the arena. Returns false if there was no room for it.</summary>
        public bool PlaceFood(FoodKind kind)
        {
            bool placed;
            switch (kind)
            {
                case FoodKind.Seeds:
                    placed = ScatterSeeds(SeedsPerPortion) > 0;
                    break;
                case FoodKind.Cricket:
                    placed = PlaceItem(ArenaItemKind.Cricket, CricketPieces);
                    break;
                default:
                    placed = PlaceItem(ArenaItemKind.HoneyWater, HoneySips);
                    break;
            }

            if (placed)
                Log(new ColonyEvent(Time, ColonyEventKind.FoodPlaced, value: (int)kind));
            return placed;
        }

        /// <summary>Clears the midden and any leftovers; cleanliness back to 100 %.</summary>
        public void Clean()
        {
            arenaItems.RemoveAll(i => i.Kind == ArenaItemKind.Leftovers);
            Cleanliness = 100f;
            Log(new ColonyEvent(Time, ColonyEventKind.Cleaned));
        }

        bool PlaceItem(ArenaItemKind kind, int amount)
        {
            int same = 0;
            foreach (var item in arenaItems)
                if (item.Kind == kind)
                    same++;
            if (same >= 2)
                return false;
            arenaItems.Add(new ArenaItem(nextItemId++, kind, Nest.RandomPointIn(Nest.Arena, rng), amount, Time));
            return true;
        }

        int ScatterSeeds(int count)
        {
            var arena = Nest.ArenaRect;
            float cx = Range(arena.MinX + 0.8f, arena.MaxX - 0.8f);
            float cy = Range(arena.MinY + 0.6f, arena.MaxY - 0.6f);
            int added = 0;
            for (int i = 0; i < count && arenaSeeds.Count < MaxArenaSeeds; i++)
            {
                float x = Math.Clamp(cx + Range(-0.6f, 0.6f), arena.MinX + 0.2f, arena.MaxX - 0.2f);
                float y = Math.Clamp(cy + Range(-0.45f, 0.45f), arena.MinY + 0.2f, arena.MaxY - 0.2f);
                arenaSeeds.Add(new ArenaSeed(nextItemId++, new Vec2(x, y)));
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
            Climate.Tick(dt, TimeOfDay);
            UpdateFood(dt);
            UpdateCleanliness(dt);
            Wellbeing = Wellbeing.Evaluate(Climate, StoredSeeds, Hunger, Cleanliness);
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
                    case AntRole.Miller: UpdateMiller(ant, dt); break;
                    default: UpdateForager(ant, dt); break;
                }

                UpdateHealth(ant, dt);
                if (ant.Health <= 0f)
                    KillAnt(i);
            }

            foreach (var issue in Wellbeing.Issues)
                Report("issue:" + issue, new ColonyEvent(Time, ColonyEventKind.Issue, issue: issue), 45f);
        }

        float ConsumptionPerSecond() =>
            0.004f * WorkerCount + 0.006f * CountBrood(BroodStage.Larva) + (Queen != null ? 0.01f : 0f);

        void UpdateFood(float dt)
        {
            foodDebt += ConsumptionPerSecond() * dt;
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

            Protein = Math.Max(0f, Protein - dt * 0.0015f * (1f + CountBrood(BroodStage.Larva) * 0.08f));
            Sugar = Math.Max(0f, Sugar - dt / 500f);
        }

        void UpdateCleanliness(float dt)
        {
            float dirt = 0.02f * ants.Count / 10f;
            foreach (var item in arenaItems)
            {
                if (item.Kind == ArenaItemKind.Leftovers)
                    dirt += 0.08f;
                else if (item.Kind == ArenaItemKind.Cricket && Time - item.PlacedAt > DayLength)
                    dirt += 0.05f;
            }

            Cleanliness = Math.Max(0f, Cleanliness - dirt * dt);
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
            Queen.StartTimer(3f);
            Queen.Route.Clear();
            Queen.Record(AntDeed.LaidEggs, Time, DayLength);
        }

        void UpdateBrood(float dt)
        {
            float wellbeing = Wellbeing.Overall;
            bool starving = StoredSeeds == 0 && Hunger > 0.3f;
            float proteinBoost = 1f + 0.8f * Protein;

            for (int i = brood.Count - 1; i >= 0; i--)
            {
                var b = brood[i];
                if (wellbeing < 0.3f && rng.NextDouble() < (0.3f - wellbeing) * 0.03f * dt)
                {
                    brood.RemoveAt(i);
                    TotalBroodLost++;
                    Report("brood-loss", new ColonyEvent(Time, ColonyEventKind.BroodDying, issue: MainIssue()), 20f);
                    continue;
                }

                if (b.Stage == BroodStage.Larva && starving)
                    continue;

                float rate = (0.25f + 0.75f * wellbeing) / StageDuration[(int)b.Stage];
                if (b.Stage == BroodStage.Larva)
                    rate *= proteinBoost;
                b.Progress += rate * dt;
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
            float size = Range(0.85f, 1.15f);
            int workers = Math.Max(1, WorkerCount);
            AntRole role;
            if (size > 1.08f && CountRole(AntRole.Miller) < Math.Max(1, (int)(workers * 0.2f)))
                role = AntRole.Miller;
            else if (CountRole(AntRole.Nurse) < Math.Max(2, (int)(workers * 0.3f)))
                role = AntRole.Nurse;
            else
                role = AntRole.Forager;

            var ant = SpawnAnt(role, Nest.Nursery, size);
            ant.Position = pupa.Position;
            ant.Record(AntDeed.Eclosed, Time, DayLength);
            TotalBorn++;
            Log(new ColonyEvent(Time, ColonyEventKind.WorkerEclosed, ant.Id, (int)role));
        }

        void UpdateHealth(Ant ant, float dt)
        {
            float wellbeing = Wellbeing.Overall;
            if (wellbeing < 0.5f)
                ant.Health -= (0.5f - wellbeing) * 0.012f * dt / ant.Resilience;
            else
                ant.Health = Math.Min(1f, ant.Health + (0.004f + 0.004f * Sugar) * dt);
        }

        void KillAnt(int index)
        {
            var ant = ants[index];
            ReleaseClaims(ant);
            ants.RemoveAt(index);
            TotalDied++;
            if (ant == Queen)
            {
                Queen = null;
                Log(new ColonyEvent(Time, ColonyEventKind.QueenDied));
            }
            else
            {
                Report("deaths", new ColonyEvent(Time, ColonyEventKind.WorkersDying, issue: MainIssue()), 15f);
            }
        }

        void ReleaseClaims(Ant ant)
        {
            if (ant.TargetItemId < 0)
                return;
            foreach (var seed in arenaSeeds)
                if (seed.Id == ant.TargetItemId)
                    seed.ClaimedBy = -1;
            ant.TargetItemId = -1;
        }

        CareIssue MainIssue() => Wellbeing.Issues.Count > 0 ? Wellbeing.Issues[0] : CareIssue.TooDry;

        // ---------------------------------------------------------------- behaviour

        void UpdateQueen(Ant queen, float dt)
        {
            if (queen.Task != AntTask.LayingEggs)
            {
                if (queen.Task != AntTask.Resting)
                    queen.StartTimer(30f);
                queen.Task = AntTask.Resting;
                queen.Timer -= dt;
                if (queen.Timer <= 0f)
                    queen.StartTimer(30f);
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
                    var seed = FindSeed(ant.TargetItemId);
                    if (seed == null)
                    {
                        ant.TargetItemId = -1;
                        ant.Task = AntTask.Idle;
                        break;
                    }

                    if (!Move(ant, dt))
                        break;

                    arenaSeeds.Remove(seed);
                    ant.TargetItemId = -1;
                    var store = ClosestStore(ant.ChamberId, needsSeeds: false, needsRoom: true);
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
                        ant.StartTimer(1.2f);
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
                        ant.Record(AntDeed.BroughtSeed, Time, DayLength);
                        ant.Task = AntTask.Idle;
                    }

                    break;

                case AntTask.GoingToCricket:
                {
                    var cricket = FindItem(ant.TargetItemId);
                    if (cricket == null || cricket.Kind != ArenaItemKind.Cricket || cricket.Amount <= 0)
                    {
                        ant.TargetItemId = -1;
                        ant.Task = AntTask.Idle;
                        break;
                    }

                    if (!Move(ant, dt))
                        break;

                    cricket.Amount--;
                    if (cricket.Amount <= 0)
                    {
                        cricket.Kind = ArenaItemKind.Leftovers;
                        Log(new ColonyEvent(Time, ColonyEventKind.CricketEaten));
                    }

                    ant.TargetItemId = -1;
                    ant.CarryingProtein = true;
                    RouteTo(ant, Nest.Nursery, NearBroodPoint());
                    ant.Task = AntTask.CarryingProtein;
                    break;
                }

                case AntTask.CarryingProtein:
                    if (Move(ant, dt))
                    {
                        ant.CarryingProtein = false;
                        Protein = Math.Min(1f, Protein + 0.15f);
                        ant.Record(AntDeed.BroughtProtein, Time, DayLength);
                        ant.Task = AntTask.Idle;
                    }

                    break;

                case AntTask.GoingToHoney:
                {
                    var honey = FindItem(ant.TargetItemId);
                    if (honey == null || honey.Amount <= 0)
                    {
                        ant.TargetItemId = -1;
                        ant.Task = AntTask.Idle;
                        break;
                    }

                    if (Move(ant, dt))
                    {
                        ant.Task = AntTask.DrinkingHoney;
                        ant.StartTimer(3f);
                    }

                    break;
                }

                case AntTask.DrinkingHoney:
                    ant.Timer -= dt;
                    if (ant.Timer <= 0f)
                    {
                        var honey = FindItem(ant.TargetItemId);
                        if (honey != null && honey.Amount > 0)
                        {
                            honey.Amount--;
                            Sugar = Math.Min(1f, Sugar + 0.08f);
                            if (honey.Amount <= 0)
                                arenaItems.Remove(honey);
                        }

                        ant.TargetItemId = -1;
                        ant.Record(AntDeed.DrankHoney, Time, DayLength);
                        ant.Task = AntTask.Idle;
                    }

                    break;

                case AntTask.Patrolling:
                    ant.Timer -= dt;
                    if (HasWorkInArena())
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
                        ant.StartTimer(Range(5f, 12f));
                    }

                    break;

                default:
                    Rest(ant, dt, wakeForWork: true);
                    break;
            }
        }

        void DecideForager(Ant ant)
        {
            if (CountBrood(BroodStage.Larva) > 0 && Protein < 0.8f && rng.NextDouble() < 0.6)
            {
                var cricket = ClosestItem(ant.Position, ArenaItemKind.Cricket);
                if (cricket != null)
                {
                    ant.TargetItemId = cricket.Id;
                    RouteTo(ant, Nest.Arena, cricket.Position + new Vec2(Range(-0.15f, 0.15f), Range(-0.1f, 0.1f)));
                    ant.Task = AntTask.GoingToCricket;
                    return;
                }
            }

            if (Sugar < 0.7f && rng.NextDouble() < 0.35)
            {
                var honey = ClosestItem(ant.Position, ArenaItemKind.HoneyWater);
                if (honey != null)
                {
                    ant.TargetItemId = honey.Id;
                    RouteTo(ant, Nest.Arena, honey.Position + new Vec2(Range(-0.18f, 0.18f), Range(-0.12f, 0.12f)));
                    ant.Task = AntTask.GoingToHoney;
                    return;
                }
            }

            if (ClosestStore(ant.ChamberId, needsSeeds: false, needsRoom: true) != null)
            {
                var seed = ClosestFreeSeed(ant.Position);
                if (seed != null)
                {
                    seed.ClaimedBy = ant.Id;
                    ant.TargetItemId = seed.Id;
                    RouteTo(ant, Nest.Arena, seed.Position);
                    ant.Task = AntTask.GoingToSeed;
                    return;
                }
            }

            if (rng.NextDouble() < 0.35)
            {
                RouteTo(ant, Nest.Arena, Nest.RandomPointIn(Nest.Arena, rng));
                ant.Task = AntTask.Patrolling;
                ant.StartTimer(Range(5f, 10f));
                return;
            }

            var chamber = RandomRestChamber();
            RouteTo(ant, chamber, Nest.RandomPointIn(chamber, rng));
            ant.Task = AntTask.Walking;
        }

        void UpdateMiller(Ant ant, float dt)
        {
            switch (ant.Task)
            {
                case AntTask.Idle:
                {
                    var store = ClosestStore(ant.ChamberId, needsSeeds: true, needsRoom: false);
                    if (store == null || rng.NextDouble() < 0.25)
                    {
                        var chamber = store ?? Nest.SeedStores[0];
                        RouteTo(ant, chamber, Nest.RandomPointIn(chamber, rng));
                        ant.Task = AntTask.Walking;
                        break;
                    }

                    RouteTo(ant, store, Nest.RandomPointIn(store, rng));
                    ant.Task = AntTask.MillingSeed;
                    ant.StartTimer(Range(8f, 14f));
                    break;
                }

                case AntTask.MillingSeed:
                    if (Move(ant, dt))
                    {
                        ant.Timer -= dt;
                        if (ant.Timer <= 0f)
                        {
                            ant.Record(AntDeed.MilledSeed, Time, DayLength);
                            ant.Task = AntTask.Idle;
                        }
                    }

                    break;

                case AntTask.Walking:
                    if (Move(ant, dt))
                    {
                        ant.Task = AntTask.Resting;
                        ant.StartTimer(Range(4f, 8f));
                    }

                    break;

                default:
                    Rest(ant, dt, wakeForWork: false);
                    break;
            }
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
                        ant.StartTimer(Range(3f, 6f));
                    }

                    break;

                case AntTask.FeedingBrood:
                    if (Move(ant, dt))
                    {
                        ant.Timer -= dt;
                        if (ant.Timer <= 0f)
                        {
                            ant.CarryingFood = false;
                            ant.Record(AntDeed.FedLarvae, Time, DayLength);
                            ant.Task = AntTask.Idle;
                        }
                    }

                    break;

                case AntTask.TendingBrood:
                    if (Move(ant, dt))
                    {
                        ant.Timer -= dt;
                        if (ant.Timer <= 0f)
                        {
                            ant.Record(AntDeed.TendedBrood, Time, DayLength);
                            ant.Task = AntTask.Idle;
                        }
                        else if (rng.NextDouble() < dt * 0.3)
                        {
                            ant.Route.Enqueue(new Waypoint(NearBroodPoint(), Nest.Nursery.Id));
                        }
                    }

                    break;

                case AntTask.Walking:
                    if (Move(ant, dt))
                    {
                        ant.Task = AntTask.Resting;
                        ant.StartTimer(Range(5f, 10f));
                    }

                    break;

                default:
                    Rest(ant, dt, wakeForWork: false);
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
                        ant.TimerTotal = 0f;
                        return;
                    }
                }

                RouteTo(ant, Nest.Nursery, NearBroodPoint());
                ant.Task = AntTask.TendingBrood;
                ant.StartTimer(Range(6f, 12f));
                return;
            }

            var chamber = rng.NextDouble() < 0.5 ? Nest.Nursery : Nest.QueenChamber;
            RouteTo(ant, chamber, Nest.RandomPointIn(chamber, rng));
            ant.Task = AntTask.Walking;
        }

        void Rest(Ant ant, float dt, bool wakeForWork)
        {
            ant.Task = AntTask.Resting;
            ant.Timer -= dt;
            Move(ant, dt);

            if (wakeForWork && HasWorkInArena() && rng.NextDouble() < dt * 0.6)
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

        bool HasWorkInArena()
        {
            if (HasFreeSeed() && StoreHasRoom())
                return true;
            foreach (var item in arenaItems)
            {
                if (item.Kind == ArenaItemKind.Cricket && CountBrood(BroodStage.Larva) > 0 && Protein < 0.8f)
                    return true;
                if (item.Kind == ArenaItemKind.HoneyWater && Sugar < 0.7f)
                    return true;
            }

            return false;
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
            ant.RouteTotal = ant.RemainingRoute();
        }

        /// <summary>Walks the ant along its route. Returns true once it has nowhere left to go.</summary>
        bool Move(Ant ant, float dt)
        {
            float speed = ant.Speed * (ant.Health < 0.3f ? 0.5f : 1f) * (1f + 0.2f * Sugar);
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

        Ant SpawnAnt(AntRole role, Chamber chamber, float size = -1f)
        {
            if (size < 0f)
                size = Range(0.85f, 1.07f);
            var ant = new Ant(nextAntId++, role, Nest.RandomPointIn(chamber, rng), chamber.Id, size, Time)
            {
                Speed = role == AntRole.Queen ? 0.2f : Range(0.6f, 0.85f),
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
            return b.Position + new Vec2(Range(-0.12f, 0.12f), Range(-0.08f, 0.08f));
        }

        Chamber RandomRestChamber() => restChambers[rng.Next(restChambers.Count)];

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

        ArenaItem ClosestItem(Vec2 from, ArenaItemKind kind)
        {
            ArenaItem best = null;
            float bestDistance = float.MaxValue;
            foreach (var item in arenaItems)
            {
                if (item.Kind != kind || item.Amount <= 0)
                    continue;
                float d = Vec2.Distance(from, item.Position);
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = item;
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

        ArenaItem FindItem(int id)
        {
            foreach (var item in arenaItems)
                if (item.Id == id)
                    return item;
            return null;
        }

        float Range(float min, float max) => min + (float)rng.NextDouble() * (max - min);

        void Log(ColonyEvent e)
        {
            events.Add(e);
            if (events.Count > MaxEvents)
                events.RemoveAt(0);
        }

        void Report(string key, ColonyEvent e, float minInterval)
        {
            if (lastReport.TryGetValue(key, out float last) && Time - last < minInterval)
                return;
            lastReport[key] = Time;
            Log(e);
        }
    }
}
