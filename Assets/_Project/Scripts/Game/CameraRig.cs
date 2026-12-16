using UnityEngine;

namespace Formicarium.Game
{
    /// <summary>
    /// Frames the formicarium inside the camera's render texture: the whole slab by default,
    /// zoomed onto a followed ant, or free pan and pinch/scroll zoom.
    /// </summary>
    public sealed class CameraRig
    {
        const float MinSizeFraction = 0.22f;
        const float FollowSizeFraction = 0.42f;

        enum Mode { Overview, Follow, Free }

        readonly Camera cam;
        readonly Rect content;
        Mode mode = Mode.Overview;
        Vector2 centre;
        float size = -1f;
        float targetSize;

        public CameraRig(Camera cam, Rect content)
        {
            this.cam = cam;
            this.content = content;
            centre = content.center;
        }

        public bool IsFollowing => mode == Mode.Follow;
        public bool IsOverview => mode == Mode.Overview;

        public void ShowOverview() => mode = Mode.Overview;

        public void Follow()
        {
            if (mode != Mode.Follow)
                targetSize = OverviewSize() * FollowSizeFraction;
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

        public void Pan(Vector2 pixelDelta)
        {
            if (mode != Mode.Free)
                targetSize = size;
            mode = Mode.Free;
            centre -= pixelDelta * (2f * size / Mathf.Max(1, cam.pixelHeight));
        }

        /// <summary>factor &lt; 1 zooms in, &gt; 1 zooms out.</summary>
        public void Zoom(float factor)
        {
            float overview = OverviewSize();
            if (mode == Mode.Overview)
            {
                mode = Mode.Free;
                targetSize = size;
            }

            targetSize = Mathf.Clamp(targetSize * factor, overview * MinSizeFraction, overview);
            if (mode == Mode.Free && targetSize >= overview * 0.99f)
                mode = Mode.Overview;
        }

        public void Update(float dt, Vector2 followTarget, bool snap)
        {
            float overview = OverviewSize();
            if (size < 0f)
                size = overview;
            float k = snap ? 1f : 1f - Mathf.Exp(-dt * 7f);

            switch (mode)
            {
                case Mode.Overview:
                    size = Mathf.Lerp(size, overview, k);
                    centre = Vector2.Lerp(centre, content.center, k);
                    break;
                case Mode.Follow:
                    size = Mathf.Lerp(size, targetSize, k);
                    centre = Vector2.Lerp(centre, followTarget, snap ? 1f : 1f - Mathf.Exp(-dt * 5f));
                    break;
                default:
                    size = Mathf.Lerp(size, targetSize, k);
                    break;
            }

            float halfWidth = size * cam.aspect, halfHeight = size;
            centre.x = content.width * 0.5f <= halfWidth ? content.center.x : Mathf.Clamp(centre.x, content.xMin + halfWidth, content.xMax - halfWidth);
            centre.y = content.height * 0.5f <= halfHeight ? content.center.y : Mathf.Clamp(centre.y, content.yMin + halfHeight, content.yMax - halfHeight);

            cam.orthographicSize = size;
            cam.transform.position = new Vector3(centre.x, centre.y, -10f);
        }

        float OverviewSize() => Mathf.Max(content.height * 0.5f, content.width * 0.5f / Mathf.Max(0.1f, cam.aspect)) * 1.02f;
    }
}
