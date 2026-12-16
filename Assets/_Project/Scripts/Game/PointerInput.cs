using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Formicarium.Game
{
    /// <summary>Turns mouse and touch into taps, drags and zoom inside the formicarium view. Positions are screen pixels, origin bottom-left.</summary>
    public sealed class PointerInput
    {
        public struct Gestures
        {
            public bool Tapped;
            public Vector2 TapPosition;
            public Vector2 Drag;
            public float Zoom;
        }

        Vector2 pressStart;
        Vector2 lastPosition;
        bool pressing;
        bool dragging;
        bool ignorePress;
        float lastPinchDistance;

        float DragThreshold => Mathf.Max(10f, Screen.dpi > 0 ? Screen.dpi * 0.08f : 10f);

        public Gestures Read(Func<Vector2, bool> isOutsideView)
        {
            var g = new Gestures { Zoom = 1f };
#if ENABLE_INPUT_SYSTEM
            var touchscreen = Touchscreen.current;
            if (touchscreen != null && ReadPinch(touchscreen, ref g))
                return g;
            lastPinchDistance = 0f;

            var mouse = Mouse.current;
            if (mouse != null)
            {
                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f && !isOutsideView(mouse.position.ReadValue()))
                    g.Zoom = Mathf.Clamp(1f - Mathf.Clamp(scroll, -3f, 3f) * 0.08f, 0.6f, 1.4f);
            }

            var pointer = Pointer.current;
            if (pointer == null)
                return g;
            Vector2 position = pointer.position.ReadValue();
            bool pressedNow = pointer.press.wasPressedThisFrame;
            bool held = pointer.press.isPressed;
            bool released = pointer.press.wasReleasedThisFrame;
#else
            if (Input.touchCount >= 2)
            {
                var a = Input.GetTouch(0).position;
                var b = Input.GetTouch(1).position;
                ApplyPinch(a, b, ref g);
                return g;
            }

            lastPinchDistance = 0f;
            float scroll = Input.mouseScrollDelta.y;
            if (Mathf.Abs(scroll) > 0.01f && !isOutsideView(Input.mousePosition))
                g.Zoom = Mathf.Clamp(1f - Mathf.Clamp(scroll, -3f, 3f) * 0.08f, 0.6f, 1.4f);
            Vector2 position = Input.mousePosition;
            bool pressedNow = Input.GetMouseButtonDown(0);
            bool held = Input.GetMouseButton(0);
            bool released = Input.GetMouseButtonUp(0);
#endif
            if (pressedNow)
            {
                pressing = true;
                dragging = false;
                ignorePress = isOutsideView(position);
                pressStart = lastPosition = position;
            }
            else if (pressing && held && !ignorePress)
            {
                if (!dragging && (position - pressStart).magnitude > DragThreshold)
                    dragging = true;
                if (dragging)
                    g.Drag = position - lastPosition;
                lastPosition = position;
            }

            if (pressing && released)
            {
                if (!dragging && !ignorePress)
                {
                    g.Tapped = true;
                    g.TapPosition = position;
                }

                pressing = false;
            }

            return g;
        }

#if ENABLE_INPUT_SYSTEM
        bool ReadPinch(Touchscreen touchscreen, ref Gestures g)
        {
            Vector2 a = default, b = default;
            int active = 0;
            foreach (var touch in touchscreen.touches)
            {
                if (!touch.isInProgress)
                    continue;
                if (active == 0)
                    a = touch.position.ReadValue();
                else if (active == 1)
                    b = touch.position.ReadValue();
                active++;
            }

            if (active < 2)
                return false;
            ApplyPinch(a, b, ref g);
            return true;
        }
#endif

        void ApplyPinch(Vector2 a, Vector2 b, ref Gestures g)
        {
            float distance = (a - b).magnitude;
            if (lastPinchDistance > 1f && distance > 1f)
                g.Zoom = lastPinchDistance / distance;
            lastPinchDistance = distance;
            // a pinch is never a tap or a drag
            dragging = true;
            ignorePress = true;
        }
    }
}
