using UnityEngine;

namespace Curlaway.Gameplay
{
    public enum GestureKind
    {
        None,
        Tap,
        Pan,
        Pinch,
    }

    public struct GestureFrame
    {
        public GestureKind Kind;
        public Vector2 Position;
        public Vector2 PanDelta;
        public Vector2 PinchCenter;
        public float PinchScale;
    }

    // Turns raw pointer samples into taps, pans and pinches; positions are in pixels.
    public sealed class GestureTracker
    {
        enum Mode
        {
            Idle,
            Down,
            Panning,
            Pinching,
        }

        readonly double maxTapSeconds;
        Mode mode;
        double startTime;
        Vector2 startPos;
        Vector2 lastPos;
        float lastPinchDistance;

        // A single press that has not yet become a pan or a pinch.
        public bool IsDown => mode == Mode.Down;
        public Vector2 DownPosition => startPos;

        public GestureTracker(double maxTapSeconds)
        {
            this.maxTapSeconds = maxTapSeconds;
        }

        public GestureFrame Step(double time, int pressed, Vector2 p0, Vector2 p1, float slopPx)
        {
            var frame = new GestureFrame { PinchScale = 1f };

            if (pressed >= 2)
            {
                if (mode != Mode.Pinching) lastPinchDistance = 0;
                mode = Mode.Pinching;
                float distance = Vector2.Distance(p0, p1);
                frame.Kind = GestureKind.Pinch;
                frame.PinchCenter = (p0 + p1) * 0.5f;
                if (lastPinchDistance > 0) frame.PinchScale = distance / lastPinchDistance;
                lastPinchDistance = distance;
                return frame;
            }

            if (pressed == 1)
            {
                if (mode == Mode.Idle)
                {
                    mode = Mode.Down;
                    startTime = time;
                    startPos = p0;
                    lastPos = p0;
                }
                else if (mode == Mode.Pinching)
                {
                    // A finger left over from a pinch must not pan or tap.
                    lastPinchDistance = 0;
                }
                else if (mode == Mode.Down && Vector2.Distance(p0, startPos) > slopPx)
                {
                    mode = Mode.Panning;
                }

                if (mode == Mode.Panning)
                {
                    frame.Kind = GestureKind.Pan;
                    frame.Position = p0;
                    frame.PanDelta = p0 - lastPos;
                }
                if (mode != Mode.Pinching) lastPos = p0;
                return frame;
            }

            if (mode == Mode.Down && time - startTime <= maxTapSeconds)
            {
                frame.Kind = GestureKind.Tap;
                frame.Position = lastPos;
            }
            mode = Mode.Idle;
            return frame;
        }
    }
}
