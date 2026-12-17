using UnityEngine;

namespace Curlaway.Gameplay
{
    // Pairs two nearby taps in quick succession; a pair is consumed so a third tap starts a new one.
    public sealed class DoubleTap
    {
        bool hasLast;
        double lastTime;
        Vector2 lastPos;

        public bool Register(double time, Vector2 px, float slopPx, double window)
        {
            if (hasLast && time - lastTime <= window && Vector2.Distance(px, lastPos) <= slopPx)
            {
                hasLast = false;
                return true;
            }
            hasLast = true;
            lastTime = time;
            lastPos = px;
            return false;
        }
    }
}
