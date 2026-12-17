using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Curlaway.Gameplay
{
    // Polls the touchscreen (or the mouse when there is none) and turns it into taps, pans, pinches and scroll zoom.
    public sealed class GestureInput : MonoBehaviour
    {
        [SerializeField] GameplayConfig config;
        [SerializeField] BoardCamera boardCamera;

        GestureTracker tracker;
        // Set until every pointer is up, so a press that started elsewhere never ends as a board tap.
        bool ignoring;
        bool wasPressed;
        bool reportedDown;

        public event Action<Vector2> Tapped;
        // True when a single finger lands, false when it lifts or turns into a pan or pinch; fires before Tapped.
        public event Action<bool, Vector2> PressChanged;

        void OnEnable()
        {
            tracker = new GestureTracker(config.maxTapSeconds);
            ignoring = true;
        }

        void OnDisable()
        {
            if (!reportedDown) return;
            reportedDown = false;
            PressChanged?.Invoke(false, default);
        }

        void Update()
        {
            Vector2 px = boardCamera.PixelSize;
            ReadPointers(out int pressed, out Vector2 p0, out Vector2 p1);

            if (pressed == 0) ignoring = false;
            else if (!ignoring && !wasPressed && p0.y > px.y * (1f - boardCamera.TopReserved)) ignoring = true;
            wasPressed = pressed > 0;
            if (ignoring) pressed = 0;

            GestureFrame frame = tracker.Step(Time.unscaledTimeAsDouble, pressed, p0, p1, config.tapSlopFraction * px.y);
            if (tracker.IsDown != reportedDown)
            {
                reportedDown = tracker.IsDown;
                PressChanged?.Invoke(reportedDown, tracker.DownPosition);
            }

            switch (frame.Kind)
            {
                case GestureKind.Tap:
                    Tapped?.Invoke(frame.Position);
                    break;
                case GestureKind.Pan:
                    boardCamera.Pan(frame.PanDelta);
                    break;
                case GestureKind.Pinch:
                    if (frame.PinchScale != 1f) boardCamera.Zoom(frame.PinchScale, frame.PinchCenter);
                    break;
            }

            ApplyScroll();
        }

        static void ReadPointers(out int pressed, out Vector2 p0, out Vector2 p1)
        {
            pressed = 0;
            p0 = default;
            p1 = default;

            Touchscreen touchscreen = Touchscreen.current;
            if (touchscreen != null)
            {
                var touches = touchscreen.touches;
                for (int i = 0; i < touches.Count && pressed < 2; i++)
                {
                    if (!touches[i].isInProgress) continue;
                    Vector2 position = touches[i].position.ReadValue();
                    if (pressed == 0) p0 = position;
                    else p1 = position;
                    pressed++;
                }
                return;
            }

            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.isPressed)
            {
                p0 = mouse.position.ReadValue();
                pressed = 1;
            }
        }

        void ApplyScroll()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null) return;
            float notch = mouse.scroll.ReadValue().y;
            if (notch == 0f) return;
            float scale = notch > 0f ? config.scrollZoomStep : 1f / config.scrollZoomStep;
            boardCamera.Zoom(scale, mouse.position.ReadValue());
        }
    }
}
