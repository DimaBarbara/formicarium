using System.Collections.Generic;
using Formicarium.Simulation;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Formicarium.Game
{
    /// <summary>
    /// Runs the prototype: owns the simulation, ticks it, and wires views, camera, input and HUD.
    /// Created automatically when Main.unity plays (see <see cref="Bootstrap"/>).
    /// </summary>
    public sealed class FormicariumGame : MonoBehaviour
    {
        public const string SceneName = "Main";
        const float FastSpeed = 3f;

        [SerializeField] int seed = 2026;

        NestView nestView;
        ColonyView colonyView;
        CameraRig rig;
        Hud hud;
        PointerInput input;

        public Colony Colony { get; private set; }
        public Camera Camera { get; private set; }
        public int FollowedAntId { get; private set; } = -1;
        public float Speed { get; private set; } = 1f;
        public IReadOnlyList<(string text, Vector2 position)> NestLabels => nestView.Labels;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (SceneManager.GetActiveScene().name != SceneName)
                return;
            if (FindAnyObjectByType<FormicariumGame>() != null)
                return;
            new GameObject("Formicarium").AddComponent<FormicariumGame>();
        }

        void Awake()
        {
            if (Application.isMobilePlatform)
            {
                Screen.orientation = ScreenOrientation.Portrait;
                Application.targetFrameRate = 60;
            }

            Setup(Camera.main);
        }

        /// <summary>Builds the colony and everything that draws it. Safe to call once.</summary>
        public void Setup(Camera targetCamera)
        {
            if (Colony != null)
                return;

            Camera = targetCamera != null ? targetCamera : CreateCamera();
            Camera.orthographic = true;
            Camera.clearFlags = CameraClearFlags.SolidColor;
            Camera.backgroundColor = Palette.Background;

            hud = GetComponent<Hud>();
            if (hud == null)
                hud = gameObject.AddComponent<Hud>();
            hud.Init(this);
            input = new PointerInput();
            BuildColony();
        }

        void BuildColony()
        {
            Colony = Colony.CreateStarter(seed);
            nestView = new NestView(transform, Colony.Nest);
            colonyView = new ColonyView(transform, Colony);
            rig = new CameraRig(Camera, nestView.ContentBounds);
            FollowedAntId = -1;
            Advance(0f, 0f, snapCamera: true);
        }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            HandleInput();
            Advance(dt * Speed, dt, snapCamera: false);
        }

        /// <summary>Steps the simulation and refreshes the views. Also used for editor captures.</summary>
        public void Advance(float simulatedSeconds, float frameSeconds, bool snapCamera)
        {
            if (!Colony.IsExtinct)
                Colony.Tick(simulatedSeconds);

            if (FollowedAntId >= 0 && Colony.FindAnt(FollowedAntId) == null)
            {
                hud.Toast("The ant you were following has died.");
                StopFollowing();
            }

            colonyView.Sync(Mathf.Max(frameSeconds, simulatedSeconds), FollowedAntId);
            nestView.UpdateClimate(Colony.Climate);
            Vector2 target = FollowedAntId >= 0 ? colonyView.AntPosition(FollowedAntId) : Vector2.zero;
            rig.Update(frameSeconds, hud.TopInsetPx, hud.BottomInsetPx, target, snapCamera);
        }

        void HandleInput()
        {
            var gestures = input.Read(hud.IsOverUi);
            if (gestures.Zoom != 1f)
                rig.Zoom(gestures.Zoom);
            if (gestures.Drag != Vector2.zero)
            {
                if (rig.IsFollowing)
                    StopFollowing();
                rig.Pan(gestures.Drag);
            }

            if (gestures.Tapped)
                Select(gestures.TapPosition);
        }

        void Select(Vector2 screenPosition)
        {
            Vector3 world = Camera.ScreenToWorldPoint(new Vector3(screenPosition.x, screenPosition.y, 10f));
            float worldPerPixel = 2f * Camera.orthographicSize / Mathf.Max(1, Camera.pixelHeight);
            float radius = Mathf.Max(0.22f, 36f * worldPerPixel);

            Ant best = null;
            float bestDistance = radius;
            foreach (var ant in Colony.Ants)
            {
                float d = Vector2.Distance(new Vector2(ant.Position.X, ant.Position.Y), world);
                if (ant.Role == AntRole.Queen)
                    d -= 0.12f;
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = ant;
                }
            }

            if (best != null)
                Follow(best.Id);
            else if (FollowedAntId >= 0)
                StopFollowing();
        }

        // ---------------------------------------------------------------- actions (HUD)

        public void Water() => Colony.Water();
        public void Heat() => Colony.Heat();
        public void AddSeeds() => Colony.AddSeeds();
        public void ToggleSpeed() => Speed = Speed > 1f ? 1f : FastSpeed;

        public void Follow(int antId)
        {
            FollowedAntId = antId;
            rig.Follow();
        }

        public void StopFollowing()
        {
            FollowedAntId = -1;
            rig.StopFollowing();
        }

        public void ShowOverview()
        {
            FollowedAntId = -1;
            rig.ShowOverview();
        }

        public void Restart()
        {
            Destroy(nestView.Root.gameObject);
            Destroy(colonyView.Root.gameObject);
            Colony = null;
            Speed = 1f;
            BuildColony();
        }

        static Camera CreateCamera()
        {
            var cam = new GameObject("Main Camera").AddComponent<Camera>();
            cam.tag = "MainCamera";
            return cam;
        }
    }
}
