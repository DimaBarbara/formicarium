using Formicarium.Simulation;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Formicarium.Game
{
    public enum GameScreen
    {
        Start,
        Colony,
        Ant,
        Care,
        Journal,
        Shop
    }

    /// <summary>
    /// Runs the game: owns the simulation, ticks it, renders the formicarium into a texture that the
    /// screens show, and handles taps on ants. Created automatically when Main.unity plays.
    /// </summary>
    public sealed class FormicariumGame : MonoBehaviour
    {
        public const string SceneName = "Main";
        const float FastSpeed = 3f;
        const float SpotlightSeconds = 7f;

        [SerializeField] int seed = 2026;

        NestView nestView;
        ColonyView colonyView;
        CameraRig rig;
        PointerInput input;
        RenderTexture view;
        Rect viewRect;
        bool viewShown;
        bool viewShownLastFrame;
        float spotlightTimer;

        public Colony Colony { get; private set; }
        public Camera Camera { get; private set; }
        public NestView Nest => nestView;
        public Substrate Substrate { get; private set; } = Substrate.Moss;
        public GameScreen Current { get; private set; } = GameScreen.Start;
        public int SelectedAntId { get; private set; } = -1;
        public int FollowedAntId { get; private set; } = -1;
        public int SpotlightAntId { get; private set; } = -1;
        public float Speed { get; private set; } = 1f;
        public FoodKind SelectedFood { get; set; } = FoodKind.Seeds;
        public bool SettingsOpen { get; set; }

        /// <summary>The formicarium picture for the current frame.</summary>
        public Texture View => view;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (SceneManager.GetActiveScene().name != SceneName)
                return;
            if (FindAnyObjectByType<FormicariumGame>() != null)
                return;
            new GameObject("Formicarium Game").AddComponent<FormicariumGame>();
        }

        void Awake()
        {
            if (Application.isMobilePlatform)
            {
                UnityEngine.Screen.orientation = ScreenOrientation.Portrait;
                Application.targetFrameRate = 60;
            }

            Setup(Camera.main);
        }

        /// <summary>Builds the camera, a preview colony and the UI. Safe to call once.</summary>
        public void Setup(Camera targetCamera)
        {
            if (Colony != null)
                return;

            Camera = targetCamera != null ? targetCamera : new GameObject("Main Camera").AddComponent<Camera>();
            Camera.orthographic = true;
            Camera.clearFlags = CameraClearFlags.SolidColor;
            Camera.backgroundColor = Palette.Background.WithAlpha(0f);

            // The formicarium camera renders into a texture; this one owns the screen so the
            // render pipeline sets up the back buffer (and its colour space) for the UI.
            var screenCamera = new GameObject("Screen Camera").AddComponent<Camera>();
            screenCamera.transform.SetParent(transform, false);
            screenCamera.clearFlags = CameraClearFlags.SolidColor;
            screenCamera.backgroundColor = Palette.Background;
            screenCamera.cullingMask = 0;
            screenCamera.orthographic = true;
            screenCamera.depth = -100f;

            input = new PointerInput();
            BuildColony(Substrate);
            if (GetComponent<GameUi>() == null)
                gameObject.AddComponent<GameUi>().Init(this);
        }

        void BuildColony(Substrate substrate)
        {
            if (colonyView != null)
                colonyView.Destroy();
            if (nestView != null)
                ColonyView.Kill(nestView.Root.gameObject);

            Substrate = substrate;
            Colony = Colony.CreateStarter(seed);
            nestView = new NestView(transform, Colony.Nest, substrate);
            colonyView = new ColonyView(nestView.Root, nestView.Plane, Colony);
            rig = new CameraRig(Camera, nestView.ContentBounds);
            SelectedAntId = FollowedAntId = SpotlightAntId = -1;
            Speed = 1f;
            Refresh(0f, 0f, true);
        }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            if (viewShownLastFrame && Current == GameScreen.Colony && !SettingsOpen)
                HandleInput();
            Refresh(dt * Speed, dt, false);

            Camera.enabled = viewShown;
            viewShownLastFrame = viewShown;
            viewShown = false;
        }

        /// <summary>Steps the simulation and refreshes the picture. Also used by editor captures.</summary>
        public void Refresh(float simulatedSeconds, float frameSeconds, bool snap)
        {
            if (!Colony.IsExtinct)
                Colony.Tick(simulatedSeconds);

            if (FollowedAntId >= 0 && Colony.FindAnt(FollowedAntId) == null)
                StopFollowing();
            UpdateSpotlight(frameSeconds);

            int highlighted = FollowedAntId >= 0 ? FollowedAntId : Current == GameScreen.Colony ? SpotlightAntId : -1;
            colonyView.Sync(Mathf.Max(frameSeconds, simulatedSeconds), highlighted);
            nestView.UpdateClimate(Colony.Climate);
            rig.Update(frameSeconds, colonyView.AntWorldPosition(FollowedAntId), snap);
        }

        void UpdateSpotlight(float dt)
        {
            spotlightTimer -= dt;
            var current = SpotlightAntId >= 0 ? Colony.FindAnt(SpotlightAntId) : null;
            if (current != null && spotlightTimer > 0f)
                return;
            spotlightTimer = SpotlightSeconds;
            Ant best = null;
            int bestScore = -1;
            foreach (var ant in Colony.Ants)
            {
                int score = ant.Task switch
                {
                    AntTask.MillingSeed when !ant.IsMoving => 5,
                    AntTask.CarryingSeed => 4,
                    AntTask.CarryingProtein => 4,
                    AntTask.FeedingBrood => 3,
                    AntTask.GoingToSeed => 2,
                    _ => 0
                };
                score = score * 100 + (ant.Id * 37 + (int)Colony.Time) % 97;
                if (ant.Role != AntRole.Queen && score > bestScore && ant.Id != SpotlightAntId)
                {
                    bestScore = score;
                    best = ant;
                }
            }

            SpotlightAntId = best?.Id ?? -1;
        }

        // ---------------------------------------------------------------- the formicarium view

        /// <summary>
        /// Called by the UI each frame with the screen rectangle (pixels, top-left origin) where the
        /// formicarium is shown. Sizes the render texture to match.
        /// </summary>
        public void ShowView(Rect screenRect)
        {
            viewShown = true;
            viewRect = screenRect;
            int w = Mathf.Max(16, Mathf.RoundToInt(screenRect.width));
            int h = Mathf.Max(16, Mathf.RoundToInt(screenRect.height));
            if (view != null && view.width == w && view.height == h)
                return;
            if (view != null)
            {
                Camera.targetTexture = null;
                view.Release();
                Destroy(view);
            }

            view = new RenderTexture(w, h, 16, RenderTextureFormat.ARGB32) { name = "Formicarium View", antiAliasing = 2 };
            view.Create();
            Camera.targetTexture = view;
            Camera.enabled = true;
            rig.Update(0f, colonyView.AntWorldPosition(FollowedAntId), true);
        }

        /// <summary>Where a world point appears on screen (pixels, top-left origin), or null when off the view.</summary>
        public Vector2? WorldToScreen(Vector2 world)
        {
            if (view == null)
                return null;
            var vp = Camera.WorldToViewportPoint(new Vector3(world.x, world.y, 0f));
            if (vp.x < 0f || vp.x > 1f || vp.y < 0f || vp.y > 1f)
                return null;
            return new Vector2(viewRect.x + vp.x * viewRect.width, viewRect.y + (1f - vp.y) * viewRect.height);
        }

        public Rect ViewRect => viewRect;

        void HandleInput()
        {
            var gestures = input.Read(IsOutsideView);
            if (gestures.Zoom != 1f)
                rig.Zoom(gestures.Zoom);
            if (gestures.Drag != Vector2.zero)
            {
                if (rig.IsFollowing)
                    StopFollowing();
                rig.Pan(gestures.Drag * (view != null ? view.height / Mathf.Max(1f, viewRect.height) : 1f));
            }

            if (gestures.Tapped)
                Tap(gestures.TapPosition);
        }

        bool IsOutsideView(Vector2 screenBottomLeft) =>
            !viewRect.Contains(new Vector2(screenBottomLeft.x, UnityEngine.Screen.height - screenBottomLeft.y));

        void Tap(Vector2 screenBottomLeft)
        {
            float lx = (screenBottomLeft.x - viewRect.x) / viewRect.width;
            float ly = 1f - (UnityEngine.Screen.height - screenBottomLeft.y - viewRect.y) / viewRect.height;
            var world = (Vector2)Camera.ViewportToWorldPoint(new Vector3(lx, ly, 10f));
            float worldPerPixel = 2f * Camera.orthographicSize / Mathf.Max(1f, viewRect.height);
            float radius = Mathf.Max(0.35f, 30f * worldPerPixel);

            Ant best = null;
            float bestDistance = radius;
            foreach (var ant in Colony.Ants)
            {
                float d = Vector2.Distance(NestView.ToWorld(ant.Position), world);
                if (ant.Role == AntRole.Queen)
                    d -= 0.15f;
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = ant;
                }
            }

            if (best != null)
                OpenAnt(best.Id);
            else if (FollowedAntId >= 0)
                StopFollowing();
        }

        // ---------------------------------------------------------------- actions (called by the UI)

        public void GoTo(GameScreen screen)
        {
            Current = screen;
            SettingsOpen = false;
        }

        public void OpenAnt(int id)
        {
            SelectedAntId = id;
            GoTo(GameScreen.Ant);
        }

        public void Follow(int id)
        {
            FollowedAntId = id;
            rig.Follow();
            GoTo(GameScreen.Colony);
        }

        public void StopFollowing()
        {
            FollowedAntId = -1;
            rig.StopFollowing();
            rig.ShowOverview();
        }

        public void ChooseSubstrate(Substrate substrate)
        {
            Substrate = substrate;
            nestView.SetSubstrate(substrate);
        }

        /// <summary>"Заселити жнеців": a fresh colony in the chosen formicarium.</summary>
        public void Settle()
        {
            BuildColony(Substrate);
            GoTo(GameScreen.Colony);
        }

        public void NewColony()
        {
            BuildColony(Substrate);
            GoTo(GameScreen.Start);
        }

        public void ToggleSpeed() => Speed = Speed > 1f ? 1f : FastSpeed;
        public void Water() => Colony.Water();
        public void SetHeater(HeaterMode mode) => Colony.SetHeater(mode);
        public void PlaceFood() => Colony.PlaceFood(SelectedFood);
        public void PlaceFood(FoodKind kind) => Colony.PlaceFood(kind);
        public void Clean() => Colony.Clean();

        public void Rename(int antId, string name)
        {
            var ant = Colony.FindAnt(antId);
            if (ant != null)
                ant.Nickname = string.IsNullOrWhiteSpace(name) ? null : name.Trim();
        }

        void OnDestroy()
        {
            if (view != null)
            {
                if (Camera != null)
                    Camera.targetTexture = null;
                view.Release();
            }
        }
    }
}
