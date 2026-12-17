using System.Collections.Generic;
using UnityEngine;

namespace Curlaway.Gameplay
{
    // Reuses line visuals across levels and retries so a level start only allocates when the board is bigger than any before.
    public sealed class LinePool
    {
        readonly Stack<LineVisual> free = new Stack<LineVisual>();
        readonly Transform parent;
        readonly Material material;
        readonly GameplayConfig config;

        public LinePool(Transform parent, Material material, GameplayConfig config, int prewarm)
        {
            this.parent = parent;
            this.material = material;
            this.config = config;
            for (int i = 0; i < prewarm; i++) free.Push(new LineVisual(parent, material, config));
        }

        public int FreeCount => free.Count;

        public LineVisual Get()
        {
            return free.Count > 0 ? free.Pop() : new LineVisual(parent, material, config);
        }

        public void Release(LineVisual visual)
        {
            visual.Unbind();
            free.Push(visual);
        }
    }
}
