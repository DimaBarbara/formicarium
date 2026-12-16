using System.Collections.Generic;
using Formicarium.Simulation;
using UnityEngine;

namespace Formicarium.Game
{
    /// <summary>Mirrors the simulation into sprites each frame: ants, loads, seeds, brood, food in the arena.</summary>
    public sealed class ColonyView
    {
        const int OrderItems = 4;
        const int OrderBrood = 5;
        const int OrderAnts = 10;
        const int OrderRing = 12;
        const float QueenScale = 0.85f;

        readonly Colony colony;
        readonly Transform plane;
        readonly Transform root;
        readonly Dictionary<int, AntView> ants = new Dictionary<int, AntView>();
        readonly Dictionary<int, SpriteRenderer> seeds = new Dictionary<int, SpriteRenderer>();
        readonly Dictionary<int, SpriteRenderer> items = new Dictionary<int, SpriteRenderer>();
        readonly Dictionary<int, SpriteRenderer> brood = new Dictionary<int, SpriteRenderer>();
        readonly Dictionary<int, List<SpriteRenderer>> piles = new Dictionary<int, List<SpriteRenderer>>();
        readonly HashSet<int> seen = new HashSet<int>();
        readonly List<int> stale = new List<int>();
        readonly SpriteRenderer ring;
        float time;

        public ColonyView(Transform worldParent, Transform plane, Colony colony)
        {
            this.colony = colony;
            this.plane = plane;
            root = new GameObject("Colony").transform;
            root.SetParent(plane, false);

            ring = new GameObject("SelectionRing").AddComponent<SpriteRenderer>();
            ring.transform.SetParent(worldParent, false);
            ring.sprite = Art.SelectionRing;
            ring.sortingOrder = OrderRing;
            ring.enabled = false;

            foreach (var store in colony.Nest.SeedStores)
                piles[store.Id] = BuildPile(store);
        }

        public void Destroy()
        {
            Kill(root.gameObject);
            Kill(ring.gameObject);
        }

        /// <summary>Where an ant is drawn, in world space.</summary>
        public Vector2 AntWorldPosition(int id)
        {
            var ant = colony.FindAnt(id);
            return ant != null ? NestView.ToWorld(ant.Position) : Vector2.zero;
        }

        public void Sync(float dt, int highlightedId)
        {
            time += dt;
            SyncAnts(dt);
            SyncSeeds();
            SyncItems();
            SyncBrood();
            SyncPiles();

            var highlighted = highlightedId >= 0 ? colony.FindAnt(highlightedId) : null;
            ring.enabled = highlighted != null;
            if (highlighted != null)
            {
                ring.transform.position = AntWorldPosition(highlightedId);
                float pulse = Mathf.Lerp(12f, 17f, 0.5f + 0.5f * Mathf.Sin(time * Mathf.PI * 2f / 1.6f)) / 14f;
                ring.transform.localScale = Vector3.one * pulse * (highlighted.Role == AntRole.Queen ? 1.4f : 1f);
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

                view.Update(ant, dt, ant.Role == AntRole.Queen ? Art.QueenFrames : Art.WorkerFrames);
            }

            RemoveStale(ants, view => Kill(view.Body.gameObject));
        }

        AntView CreateAntView(Ant ant)
        {
            bool queen = ant.Role == AntRole.Queen;
            var body = NewRenderer(queen ? "Queen" : "Worker " + ant.Id, (queen ? Art.QueenFrames : Art.WorkerFrames)[0],
                queen ? OrderAnts - 1 : OrderAnts);
            body.transform.localScale = Vector3.one * (queen ? QueenScale : ant.Size);

            var load = new GameObject("Load").AddComponent<SpriteRenderer>();
            load.transform.SetParent(body.transform, false);
            load.transform.localPosition = new Vector3(0.36f, 0f, 0f);
            load.sortingOrder = OrderAnts + 1;
            load.enabled = false;

            return new AntView(body, load, ant);
        }

        void SyncSeeds()
        {
            seen.Clear();
            foreach (var seed in colony.ArenaSeeds)
            {
                seen.Add(seed.Id);
                if (seeds.ContainsKey(seed.Id))
                    continue;
                var r = NewRenderer("Seed", Art.Seed, OrderItems);
                r.transform.localPosition = new Vector3(seed.Position.X, seed.Position.Y, 0f);
                r.transform.localRotation = Quaternion.Euler(0f, 0f, seed.Id * 47 % 360);
                seeds.Add(seed.Id, r);
            }

            RemoveStale(seeds, r => Kill(r.gameObject));
        }

        void SyncItems()
        {
            seen.Clear();
            foreach (var item in colony.ArenaItems)
            {
                seen.Add(item.Id);
                if (!items.TryGetValue(item.Id, out var r))
                {
                    r = NewRenderer("ArenaItem", Art.Honey, OrderItems);
                    r.transform.localPosition = new Vector3(item.Position.X, item.Position.Y, 0f);
                    r.transform.localRotation = Quaternion.Euler(0f, 0f, item.Kind == ArenaItemKind.HoneyWater ? 0f : item.Id * 37 % 80 - 40);
                    items.Add(item.Id, r);
                }

                r.sprite = item.Kind switch
                {
                    ArenaItemKind.Cricket => Art.Cricket,
                    ArenaItemKind.Leftovers => Art.Leftovers,
                    _ => Art.Honey
                };
            }

            RemoveStale(items, r => Kill(r.gameObject));
        }

        void SyncBrood()
        {
            seen.Clear();
            foreach (var b in colony.Brood)
            {
                seen.Add(b.Id);
                if (!brood.TryGetValue(b.Id, out var r))
                {
                    r = NewRenderer("Brood", Art.Egg, OrderBrood);
                    r.transform.localPosition = new Vector3(b.Position.X, b.Position.Y, 0f);
                    r.transform.localRotation = Quaternion.Euler(0f, 0f, b.Id * 61 % 360);
                    brood.Add(b.Id, r);
                }

                r.sprite = b.Stage switch
                {
                    BroodStage.Egg => Art.Egg,
                    BroodStage.Larva => Art.Larva,
                    _ => Art.Pupa
                };
            }

            RemoveStale(brood, r => Kill(r.gameObject));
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

        /// <summary>Seed slots heaped on the floor of a store chamber, filled from the middle outwards.</summary>
        List<SpriteRenderer> BuildPile(Chamber store)
        {
            var list = new List<SpriteRenderer>();
            var random = new System.Random(store.Id);
            for (int row = 0; list.Count < Colony.StoreCapacity && row < 14; row++)
            {
                float y = store.Center.Y - store.RadiusY * 0.55f + row * 0.065f;
                float dy = (y - store.Center.Y) / store.RadiusY;
                float halfWidth = store.RadiusX * 0.72f * Mathf.Sqrt(Mathf.Max(0f, 1f - dy * dy));
                for (float x = -halfWidth; x <= halfWidth && list.Count < Colony.StoreCapacity; x += 0.11f)
                {
                    var r = NewRenderer("StoredSeed", Art.Seed, OrderItems);
                    float jitter = (float)random.NextDouble() * 0.04f;
                    r.transform.localPosition = new Vector3(store.Center.X + x + jitter, y + jitter * 0.5f, 0f);
                    r.transform.localRotation = Quaternion.Euler(0f, 0f, random.Next(360));
                    r.enabled = false;
                    list.Add(r);
                }
            }

            var centre = new Vector2(store.Center.X, store.Center.Y - store.RadiusY * 0.55f);
            list.Sort((a, b) =>
                ((Vector2)a.transform.localPosition - centre).sqrMagnitude.CompareTo(((Vector2)b.transform.localPosition - centre).sqrMagnitude));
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

        public static void Kill(Object o)
        {
            if (o == null)
                return;
            if (Application.isPlaying)
                Object.Destroy(o);
            else
                Object.DestroyImmediate(o);
        }

        sealed class AntView
        {
            readonly SpriteRenderer load;
            Vector2 lastPosition;
            float angle;
            float stride;
            int frame;

            public AntView(SpriteRenderer body, SpriteRenderer load, Ant ant)
            {
                Body = body;
                this.load = load;
                lastPosition = new Vector2(ant.Position.X, ant.Position.Y);
                angle = ant.Heading * Mathf.Rad2Deg;
                body.transform.localPosition = lastPosition;
                body.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            }

            public SpriteRenderer Body { get; }

            public void Update(Ant ant, float dt, Sprite[] frames)
            {
                var position = new Vector2(ant.Position.X, ant.Position.Y);
                stride += (position - lastPosition).magnitude;
                lastPosition = position;

                angle = Mathf.LerpAngle(angle, ant.Heading * Mathf.Rad2Deg, 1f - Mathf.Exp(-dt * 14f));
                Body.transform.localPosition = position;
                Body.transform.localRotation = Quaternion.Euler(0f, 0f, angle);

                if (stride > 0.06f)
                {
                    stride = 0f;
                    frame = 1 - frame;
                }

                Body.sprite = frames[frame];
                Body.color = Color.Lerp(new Color(0.6f, 0.55f, 0.5f), Color.white, Mathf.Clamp01(ant.Health * 1.5f));

                Sprite carried = ant.CarryingSeed ? Art.Seed : ant.CarryingProtein ? Art.Protein : ant.CarryingFood ? Art.Crumb : null;
                load.enabled = carried != null;
                if (carried != null)
                    load.sprite = carried;
            }
        }
    }
}
