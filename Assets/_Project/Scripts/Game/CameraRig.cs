using UnityEngine;

namespace Formicarium.Game
{
    /// <summary>
    /// Orthographic camera framing: whole formicarium between the HUD bars, following an ant,
    /// or free pan/zoom. Works in portrait (phone) and landscape (editor Game view).
    /// </summary>
    public sealed class CameraRig
    {
        const float FollowSize = 2.4f;
        const float MinSize = 1.2f;

        enum Mode { Overview, Follow, Free }

        readonly Camera cam;
        readonly Rect content;
        Mode mode = Mode.Overview;
        Vector2 viewCentre;
        float size;
        float targetSize = FollowSize;
        float topPx;
        float bottomPx;

        public CameraRig(Camera cam, Rect content)
        {
            this.cam = cam;
            this.content = content;
            viewCentre = content.center;
            size = OverviewSize();
            Apply();
        }

        public bool IsFollowing => mode == Mode.Follow;

        public void ShowOverview() => mode = Mode.Overview;

        public void Follow()
        {
            if (mode != Mode.Follow)
                targetSize = Mathf.Min(FollowSize, OverviewSize());
            mode = Mode.Follow;
        }

        public void StopFollowing()
        {
            if (mode == Mode.Follow)
            {
                mode = Mode.Free;
                targetSize = size;
            }
        }

        /// <summary>Drag the view by a screen-space delta in pixels.</summary>
        public void Pan(Vector2 screenDelta)
        {
            if (mode != Mode.Free)
                targetSize = size;
            mode = Mode.Free;
            viewCentre -= screenDelta * WorldPerPixel;
            viewCentre = ClampCentre(viewCentre, size);
        }

        /// <summary>factor &lt; 1 zooms in, &gt; 1 zooms out.</summary>
        public void Zoom(float factor)
        {
            if (mode == Mode.Overview)
            {
                mode = Mode.Free;
                targetSize = size;
            }

            float overview = OverviewSize();
            targetSize = Mathf.Clamp(targetSize * factor, MinSize, overview);
            if (mode == Mode.Free && targetSize >= overview * 0.98f)
                mode = Mode.Overview;
        }

        /// <param name="top">Screen pixels covered by the HUD at the top.</param>
        /// <param name="bottom">Screen pixels covered by the HUD at the bottom.</param>
        /// <param name="followTarget">World position of the followed ant.</param>
        /// <param name="snap">Jump straight to the target framing.</param>
        public void Update(float dt, float top, float bottom, Vector2 followTarget, bool snap = false)
        {
            topPx = top;
            bottomPx = bottom;
            float k = snap ? 1f : 1f - Mathf.Exp(-dt * 7f);

            switch (mode)
            {
                case Mode.Overview:
                    size = Mathf.Lerp(size, OverviewSize(), k);
                    viewCentre = Vector2.Lerp(viewCentre, content.center, k);
                    break;
                case Mode.Follow:
                    size = Mathf.Lerp(size, targetSize, k);
                    viewCentre = Vector2.Lerp(viewCentre, followTarget, snap ? 1f : 1f - Mathf.Exp(-dt * 5f));
                    break;
                default:
                    size = Mathf.Lerp(size, targetSize, k);
                    break;
            }

            viewCentre = ClampCentre(viewCentre, size);
            Apply();
        }

        float WorldPerPixel => 2f * size / Mathf.Max(1, cam.pixelHeight);

        float VisibleFraction => Mathf.Clamp(1f - (topPx + bottomPx) / Mathf.Max(1, cam.pixelHeight), 0.3f, 1f);

        float OverviewSize()
        {
            float byHeight = content.height * 0.5f / VisibleFraction;
            float byWidth = content.width * 0.5f / Mathf.Max(0.1f, cam.aspect);
            return Mathf.Max(byHeight, byWidth) * 1.02f;
        }

        Vector2 ClampCentre(Vector2 centre, float viewSize)
        {
            float halfHeight = viewSize * VisibleFraction;
            float halfWidth = viewSize * cam.aspect;
            float x = content.width * 0.5f <= halfWidth
                ? content.center.x
                : Mathf.Clamp(centre.x, content.xMin + halfWidth, content.xMax - halfWidth);
            float y = content.height * 0.5f <= halfHeight
                ? content.center.y
                : Mathf.Clamp(centre.y, content.yMin + halfHeight, content.yMax - halfHeight);
            if (mode == Mode.Follow)
            {
                x = Mathf.Clamp(centre.x, content.xMin, content.xMax);
                y = Mathf.Clamp(centre.y, content.yMin, content.yMax);
            }

            return new Vector2(x, y);
        }

        void Apply()
        {
            cam.orthographicSize = size;
            // shift the camera so viewCentre sits in the middle of the area between the HUD bars
            float offset = (topPx - bottomPx) * size / Mathf.Max(1, cam.pixelHeight);
            cam.transform.position = new Vector3(viewCentre.x, viewCentre.y + offset, -10f);
        }
    }
}
