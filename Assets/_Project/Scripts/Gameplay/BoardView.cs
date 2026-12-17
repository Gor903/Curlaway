using System.Collections.Generic;
using System;
using Curlaway.Core;
using Curlaway.Themes;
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
            public bool Last;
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
        public StyleAsset Style { get; private set; }
        public int PressedId { get; private set; } = Board.Empty;

        // Takes effect at the next Build; a board already on screen keeps the look it was built with.
        public void SetStyle(StyleAsset style)
        {
            Style = style;
        }

        public bool Shows(int id)
        {
            return visuals.ContainsKey(id);
        }

        // Marks the line under the finger; an id that is not on the board, or Board.Empty, clears the mark.
        public void SetPressed(int id)
        {
            if (visuals.TryGetValue(PressedId, out LineVisual previous)) previous.SetPressed(false);
            PressedId = Board.Empty;
            if (!visuals.TryGetValue(id, out LineVisual next)) return;
            next.SetPressed(true);
            PressedId = id;
        }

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
            if (Style == null) throw new InvalidOperationException("BoardView has no style; call SetStyle before Build.");
            if (pool == null) pool = new LinePool(transform, lineMaterial, config, PrewarmLines);

            for (int i = 0; i < anims.Count; i++)
                if (anims[i].Kind == AnimKind.Slide) pool.Release(anims[i].Visual);
            anims.Clear();
            foreach (LineVisual visual in visuals.Values) pool.Release(visual);
            visuals.Clear();
            PressedId = Board.Empty;

            boardWidth = board.Width;
            boardHeight = board.Height;
            foreach (Line line in board.Lines)
            {
                LineVisual visual = pool.Get();
                visual.Bind(line, boardWidth, boardHeight, Style);
                visuals.Add(line.Id, visual);
            }
        }

        // The line leaves along its own curve, accelerating and fading past the board edge.
        public void Remove(int id, bool last)
        {
            LineVisual visual;
            if (!visuals.TryGetValue(id, out visual)) return;
            visuals.Remove(id);
            if (PressedId == id) PressedId = Board.Empty;
            visual.SetPressed(false);
            CancelAnims(visual);
            visual.SetWidthScale(1f);
            Begin(AnimKind.Slide, visual, last);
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

        void Begin(AnimKind kind, LineVisual visual, bool last = false)
        {
            for (int i = 0; i < anims.Count; i++)
            {
                if (anims[i].Kind != kind || anims[i].Visual != visual) continue;
                Anim again = anims[i];
                again.Time = 0f;
                again.Last = last;
                anims[i] = again;
                return;
            }
            anims.Add(new Anim { Kind = kind, Visual = visual, Last = last });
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
                    float duration = LineMotion.SlideDurationFor(v.Slide.Travel, config, anim.Last);
                    float s = LineMotion.EasedSlide(anim.Time, duration, v.Slide.Travel, v.Easing);
                    if (s >= v.Slide.Travel) return false;
                    v.ShowSliding(s, Vector2.zero);
                    v.Tint(LineMotion.FadeAlpha(s, v.Slide.Travel, config.fadeDistance));
                    return true;
                }
                case AnimKind.Nudge:
                {
                    if (anim.Time >= LineMotion.NudgeDuration(config)) return false;
                    float offset = LineMotion.NudgeOffset(anim.Time, config);
                    // Along the line's own track, so the body bends round its curves like a slide that stops short.
                    v.ShowSliding(Mathf.Max(0f, offset), Vector2.zero);
                    return true;
                }
                case AnimKind.Flash:
                {
                    if (anim.Time >= config.flashSeconds) return false;
                    float blink = LineMotion.Blink(anim.Time, config.flashSeconds, config.flashCycles);
                    v.Tint(Mathf.Lerp(1f, config.flashMinAlpha, blink));
                    v.SetWidthScale(Mathf.Lerp(1f, config.flashWidthScale, blink));
                    return true;
                }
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
                    v.Tint(1f);
                    v.SetWidthScale(1f);
                    break;
                default:
                    v.SetWidthScale(1f);
                    break;
            }
        }
    }
}
