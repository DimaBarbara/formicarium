using UnityEngine;

namespace Formicarium.Game
{
    /// <summary>
    /// The mockups draw the board with <c>matrix(0.9488 0.1291 -0.2017 0.6072 …)</c>: a tilted, foreshortened
    /// view from above. This maps board ("plane") coordinates to world coordinates the same way
    /// (1 world unit = 30 mockup pixels, y up), and back.
    /// </summary>
    public static class Projection
    {
        /// <summary>World direction of +x on the board.</summary>
        public static readonly Vector2 U = new Vector2(0.9488f, -0.1291f);

        /// <summary>World direction of +y (towards the back) on the board.</summary>
        public static readonly Vector2 V = new Vector2(0.2017f, 0.6072f);

        /// <summary>Mockup board units per plane unit.</summary>
        public const float MockupPixelsPerUnit = 30f;

        public static Vector2 PlaneToWorld(Vector2 p) => U * p.x + V * p.y;

        public static Vector2 WorldToPlane(Vector2 w)
        {
            float det = U.x * V.y - V.x * U.y;
            return new Vector2((w.x * V.y - V.x * w.y) / det, (U.x * w.y - U.y * w.x) / det);
        }

        /// <summary>A point in the mockup's 362 x 262 formicarium SVG, in world units.</summary>
        public static Vector2 SvgToWorld(float x, float y) => new Vector2(x / 30f - 0.5833f, -y / 30f + 5.489f);

        /// <summary>
        /// Splits the projection into rotation · scale · rotation so Unity transforms can reproduce it:
        /// root rotates by <paramref name="outer"/>, a child scales, a grandchild rotates by <paramref name="inner"/>.
        /// </summary>
        public static void Decompose(out float outer, out Vector2 scale, out float inner)
        {
            float a = U.x, c = U.y, b = V.x, d = V.y;
            float e = (a + d) * 0.5f, f = (a - d) * 0.5f, g = (c + b) * 0.5f, h = (c - b) * 0.5f;
            float q = Mathf.Sqrt(e * e + h * h), r = Mathf.Sqrt(f * f + g * g);
            float a1 = Mathf.Atan2(g, f), a2 = Mathf.Atan2(h, e);
            scale = new Vector2(q + r, q - r);
            inner = (a2 - a1) * 0.5f * Mathf.Rad2Deg;
            outer = (a2 + a1) * 0.5f * Mathf.Rad2Deg;
        }

        /// <summary>Builds root → scale → leaf transforms so children of the leaf, placed in plane coordinates, land in world space.</summary>
        public static Transform BuildPlaneRoot(Transform parent, string name)
        {
            Decompose(out float outer, out var scale, out float inner);
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.localRotation = Quaternion.Euler(0f, 0f, outer);
            var squash = new GameObject("Squash").transform;
            squash.SetParent(root, false);
            squash.localScale = new Vector3(scale.x, scale.y, 1f);
            var leaf = new GameObject("Plane").transform;
            leaf.SetParent(squash, false);
            leaf.localRotation = Quaternion.Euler(0f, 0f, inner);
            return leaf;
        }
    }
}
