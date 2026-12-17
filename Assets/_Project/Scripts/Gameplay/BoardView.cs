using System.Collections.Generic;
using Curlaway.Core;
using UnityEngine;

namespace Curlaway.Gameplay
{
    // Draws the board's lines and plays their animations; Core decides what happens, this only shows it.
    public sealed class BoardView : MonoBehaviour
    {
        enum AnimKind
        {
            Slide,
            Nudge,
            Flash,
            Hint,
        }

        struct Anim
        {
            public AnimKind Kind;
            public LineVisual Visual;
            public float Time;
        }

        const int AnimCapacity = 32;
        const int PrewarmLines = 64;

        [SerializeField] GameplayConfig config;
        [SerializeField] Material lineMaterial;

        readonly Dictionary<int, LineVisual> visuals = new Dictionary<int, LineVisual>();
        readonly List<Anim> anims = new List<Anim>(AnimCapacity);
        LinePool pool;
        int boardWidth;
        int boardHeight;

        public int ActiveCount => visuals.Count;

        // Slides, nudges and flashes hold the result overlay back; a hint pulse does not.
        public bool IsAnimating
        {
            get
            {
                for (int i = 0; i < anims.Count; i++)
                    if (anims[i].Kind != AnimKind.Hint) return true;
                return false;
            }
        }

        public void Build(Board board)
        {
            if (pool == null) pool = new LinePool(transform, lineMaterial, config, PrewarmLines);

            for (int i = 0; i < anims.Count; i++)
                if (anims[i].Kind == AnimKind.Slide) pool.Release(anims[i].Visual);
            anims.Clear();
            foreach (LineVisual visual in visuals.Values) pool.Release(visual);
            visuals.Clear();

            boardWidth = board.Width;
            boardHeight = board.Height;
            foreach (Line line in board.Lines)
            {
                LineVisual visual = pool.Get();
                visual.Bind(line, boardWidth, boardHeight);
                visuals.Add(line.Id, visual);
            }
        }

        // The line leaves along its own curve, accelerating and fading past the board edge.
        public void Remove(int id)
        {
            LineVisual visual;
            if (!visuals.TryGetValue(id, out visual)) return;
            visuals.Remove(id);
            CancelAnims(visual);
            visual.SetWidthScale(1f);
            Begin(AnimKind.Slide, visual);
        }

        // The tapped line pushes toward its blocker and shakes back; the blocker flashes.
        public void Nudge(int id, int blockerId)
        {
            LineVisual visual, blocker;
            if (visuals.TryGetValue(id, out visual)) Begin(AnimKind.Nudge, visual);
            if (visuals.TryGetValue(blockerId, out blocker)) Begin(AnimKind.Flash, blocker);
        }

        public void Hint(int id)
        {
            LineVisual visual;
            if (visuals.TryGetValue(id, out visual)) Begin(AnimKind.Hint, visual);
        }

        public bool IsHinting(int id)
        {
            if (!visuals.TryGetValue(id, out LineVisual visual)) return false;
            for (int i = 0; i < anims.Count; i++)
                if (anims[i].Kind == AnimKind.Hint && anims[i].Visual == visual) return true;
            return false;
        }

        void Begin(AnimKind kind, LineVisual visual)
        {
            for (int i = 0; i < anims.Count; i++)
            {
                if (anims[i].Kind != kind || anims[i].Visual != visual) continue;
                Anim again = anims[i];
                again.Time = 0f;
                anims[i] = again;
                return;
            }
            anims.Add(new Anim { Kind = kind, Visual = visual });
        }

        void CancelAnims(LineVisual visual)
        {
            for (int i = anims.Count - 1; i >= 0; i--)
                if (anims[i].Visual == visual) RemoveAnim(i);
        }

        void RemoveAnim(int index)
        {
            int last = anims.Count - 1;
            anims[index] = anims[last];
            anims.RemoveAt(last);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            int i = 0;
            while (i < anims.Count)
            {
                Anim anim = anims[i];
                anim.Time += dt;
                if (Advance(ref anim))
                {
                    anims[i] = anim;
                    i++;
                }
                else
                {
                    FinishAnim(anim);
                    RemoveAnim(i);
                }
            }
        }

        // False once the animation is over.
        bool Advance(ref Anim anim)
        {
            LineVisual v = anim.Visual;
            switch (anim.Kind)
            {
                case AnimKind.Slide:
                {
                    float s = LineMotion.SlideDistance(anim.Time, config.slideSpeed, config.slideAcceleration);
                    if (s >= v.Slide.Travel) return false;
                    v.ShowSliding(s, Vector2.zero);
                    v.Tint(0f, LineMotion.FadeAlpha(s, v.Slide.Travel, config.fadeDistance));
                    return true;
                }
                case AnimKind.Nudge:
                {
                    if (anim.Time >= LineMotion.NudgeDuration(config)) return false;
                    float offset = LineMotion.NudgeOffset(anim.Time, config);
                    v.ShowResting(new Vector2(v.Line.HeadDirection.Dx(), v.Line.HeadDirection.Dy()) * offset);
                    return true;
                }
                case AnimKind.Flash:
                    if (anim.Time >= config.flashSeconds) return false;
                    v.Tint(LineMotion.FlashBlend(anim.Time, config.flashSeconds), 1f);
                    return true;
                default:
                    if (anim.Time >= config.hintSeconds) return false;
                    v.SetWidthScale(Mathf.Lerp(1f, config.hintWidthScale, LineMotion.FlashBlend(anim.Time, config.hintSeconds)));
                    return true;
            }
        }

        void FinishAnim(Anim anim)
        {
            LineVisual v = anim.Visual;
            switch (anim.Kind)
            {
                case AnimKind.Slide:
                    pool.Release(v);
                    break;
                case AnimKind.Nudge:
                    v.ShowResting(Vector2.zero);
                    break;
                case AnimKind.Flash:
                    v.Tint(0f, 1f);
                    break;
                default:
                    v.SetWidthScale(1f);
                    break;
            }
        }
    }
}
