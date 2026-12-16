using System.Collections.Generic;
using Formicarium.Simulation;
using UnityEngine;

namespace Formicarium.Game
{
    /// <summary>Mirrors the simulation state into sprites each frame: ants, carried loads, seeds and brood.</summary>
    public sealed class ColonyView
    {
        const int OrderSeeds = 4;
        const int OrderBrood = 5;
        const int OrderRing = 8;
        const int OrderAnts = 10;
        const float QueenScale = 1.25f;

        readonly Colony colony;
        readonly Transform root;
        readonly Sprite[] workerFrames = { SpriteFactory.Ant(false, 0), SpriteFactory.Ant(false, 1) };
        readonly Sprite[] queenFrames = { SpriteFactory.Ant(true, 0), SpriteFactory.Ant(true, 1) };
        readonly Sprite seedSprite = SpriteFactory.Seed();
        readonly Sprite[] broodSprites = { SpriteFactory.Brood(0), SpriteFactory.Brood(1), SpriteFactory.Brood(2) };

        readonly Dictionary<int, AntView> ants = new Dictionary<int, AntView>();
        readonly Dictionary<int, SpriteRenderer> arenaSeeds = new Dictionary<int, SpriteRenderer>();
        readonly Dictionary<int, SpriteRenderer> brood = new Dictionary<int, SpriteRenderer>();
        readonly Dictionary<int, List<SpriteRenderer>> piles = new Dictionary<int, List<SpriteRenderer>>();
        readonly HashSet<int> seen = new HashSet<int>();
        readonly List<int> stale = new List<int>();
        readonly SpriteRenderer ring;
        float time;

        public ColonyView(Transform parent, Colony colony)
        {
            this.colony = colony;
            root = new GameObject("Colony").transform;
            root.SetParent(parent, false);

            ring = NewRenderer("SelectionRing", SpriteFactory.Ring(), OrderRing);
            ring.enabled = false;

            foreach (var store in colony.Nest.SeedStores)
                piles[store.Id] = BuildPile(store);
        }

        public Transform Root => root;

        public Vector2 AntPosition(int id) => ants.TryGetValue(id, out var view) ? (Vector2)view.Transform.position : Vector2.zero;

        public void Sync(float dt, int selectedId)
        {
            time += dt;
            SyncAnts(dt);
            SyncArenaSeeds();
            SyncBrood();
            SyncPiles();

            if (selectedId >= 0 && ants.TryGetValue(selectedId, out var selected))
            {
                ring.enabled = true;
                ring.transform.position = selected.Transform.position;
                float pulse = 1f + 0.08f * Mathf.Sin(time * 5f);
                ring.transform.localScale = Vector3.one * pulse * (selected.IsQueen ? 1.6f : 1f);
            }
            else
            {
                ring.enabled = false;
            }
        }

        void SyncAnts(float dt)
        {
            seen.Clear();
            foreach (var ant in colony.Ants)
            {
                seen.Add(ant.Id);
                if (!ants.TryGetValue(ant.Id, out var view))
                {
                    view = CreateAntView(ant);
                    ants.Add(ant.Id, view);
                }

                view.Update(ant, dt, ant.Role == AntRole.Queen ? queenFrames : workerFrames);
            }

            RemoveStale(ants, view => Object.Destroy(view.Transform.gameObject));
        }

        AntView CreateAntView(Ant ant)
        {
            bool queen = ant.Role == AntRole.Queen;
            var body = NewRenderer(queen ? "Queen" : ant.Name, queen ? queenFrames[0] : workerFrames[0], queen ? OrderAnts - 1 : OrderAnts);
            body.transform.localScale = Vector3.one * (queen ? QueenScale : ant.Size);

            var load = new GameObject("Load").AddComponent<SpriteRenderer>();
            load.transform.SetParent(body.transform, false);
            load.transform.localPosition = new Vector3(0.17f, 0f, 0f);
            load.sprite = seedSprite;
            load.sortingOrder = OrderAnts + 1;
            load.enabled = false;

            return new AntView(body, load, queen, new Vector2(ant.Position.X, ant.Position.Y), ant.Heading);
        }

        void SyncArenaSeeds()
        {
            seen.Clear();
            foreach (var seed in colony.ArenaSeeds)
            {
                seen.Add(seed.Id);
                if (arenaSeeds.ContainsKey(seed.Id))
                    continue;
                var r = NewRenderer("Seed", seedSprite, OrderSeeds);
                r.transform.position = new Vector3(seed.Position.X, seed.Position.Y, 0f);
                r.transform.rotation = Quaternion.Euler(0f, 0f, (seed.Id * 47) % 360);
                arenaSeeds.Add(seed.Id, r);
            }

            RemoveStale(arenaSeeds, r => Object.Destroy(r.gameObject));
        }

        void SyncBrood()
        {
            seen.Clear();
            foreach (var b in colony.Brood)
            {
                seen.Add(b.Id);
                if (!brood.TryGetValue(b.Id, out var r))
                {
                    r = NewRenderer("Brood", broodSprites[0], OrderBrood);
                    r.transform.position = new Vector3(b.Position.X, b.Position.Y, 0f);
                    r.transform.rotation = Quaternion.Euler(0f, 0f, (b.Id * 61) % 360);
                    brood.Add(b.Id, r);
                }

                r.sprite = broodSprites[(int)b.Stage];
            }

            RemoveStale(brood, r => Object.Destroy(r.gameObject));
        }

        void SyncPiles()
        {
            foreach (var pair in piles)
            {
                int count = colony.SeedsInStore(pair.Key);
                var list = pair.Value;
                for (int i = 0; i < list.Count; i++)
                    list[i].enabled = i < count;
            }
        }

        /// <summary>Seed slots heaped on the floor of a store chamber, bottom row first.</summary>
        List<SpriteRenderer> BuildPile(Chamber store)
        {
            var list = new List<SpriteRenderer>();
            var random = new System.Random(store.Id);
            float floor = store.Center.Y - store.RadiusY * 0.78f;
            for (int row = 0; list.Count < Colony.StoreCapacity && row < 12; row++)
            {
                float y = floor + row * 0.05f;
                float dy = (y - store.Center.Y) / store.RadiusY;
                float halfWidth = store.RadiusX * Mathf.Sqrt(Mathf.Max(0f, 1f - dy * dy)) * (0.85f - row * 0.06f);
                for (float x = -halfWidth; x <= halfWidth && list.Count < Colony.StoreCapacity; x += 0.08f)
                {
                    var r = NewRenderer("StoredSeed", seedSprite, OrderSeeds);
                    float jitter = (float)random.NextDouble() * 0.03f;
                    r.transform.position = new Vector3(store.Center.X + x + jitter, y + jitter * 0.5f, 0f);
                    r.transform.rotation = Quaternion.Euler(0f, 0f, random.Next(360));
                    r.enabled = false;
                    list.Add(r);
                }
            }

            // fill from the middle of the bottom row outwards so piles look heaped
            list.Sort((a, b) =>
            {
                float ka = a.transform.position.y * 4f + Mathf.Abs(a.transform.position.x - store.Center.X);
                float kb = b.transform.position.y * 4f + Mathf.Abs(b.transform.position.x - store.Center.X);
                return ka.CompareTo(kb);
            });
            return list;
        }

        SpriteRenderer NewRenderer(string name, Sprite sprite, int order)
        {
            var r = new GameObject(name).AddComponent<SpriteRenderer>();
            r.transform.SetParent(root, false);
            r.sprite = sprite;
            r.sortingOrder = order;
            return r;
        }

        void RemoveStale<T>(Dictionary<int, T> map, System.Action<T> destroy)
        {
            stale.Clear();
            foreach (var key in map.Keys)
                if (!seen.Contains(key))
                    stale.Add(key);
            foreach (var key in stale)
            {
                destroy(map[key]);
                map.Remove(key);
            }
        }

        sealed class AntView
        {
            readonly SpriteRenderer body;
            readonly SpriteRenderer load;
            Vector2 lastPosition;
            float angle;
            float stride;
            int frame;

            public AntView(SpriteRenderer body, SpriteRenderer load, bool queen, Vector2 position, float heading)
            {
                this.body = body;
                this.load = load;
                IsQueen = queen;
                lastPosition = position;
                angle = heading * Mathf.Rad2Deg;
                body.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, angle));
            }

            public Transform Transform => body.transform;
            public bool IsQueen { get; }

            public void Update(Ant ant, float dt, Sprite[] frames)
            {
                var position = new Vector2(ant.Position.X, ant.Position.Y);
                float moved = (position - lastPosition).magnitude;
                lastPosition = position;

                float target = ant.Heading * Mathf.Rad2Deg;
                angle = Mathf.LerpAngle(angle, target, 1f - Mathf.Exp(-dt * 14f));
                body.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, angle));

                stride += moved;
                if (stride > 0.045f)
                {
                    stride = 0f;
                    frame = 1 - frame;
                }

                body.sprite = frames[frame];
                body.color = Color.Lerp(new Color(0.55f, 0.5f, 0.45f), Color.white, Mathf.Clamp01(ant.Health * 1.5f));

                bool carrying = ant.CarryingSeed || ant.CarryingFood;
                load.enabled = carrying;
                if (carrying)
                    load.transform.localScale = Vector3.one * (ant.CarryingFood ? 0.6f : 1f);
            }
        }
    }
}
