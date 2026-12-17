using Curlaway.Core;
using UnityEngine;

namespace Curlaway.Gameplay
{
    // Which line a board point picks. Takes no style on purpose: how a line looks must never change where it can be tapped.
    public static class TapGeometry
    {
        public static int Pick(Board board, Vector2 at, GameplayConfig config)
        {
            return HitTest.Pick(board, new Vec2(at.x, at.y), config.hitRadius, config.arcSegments);
        }
    }
}
