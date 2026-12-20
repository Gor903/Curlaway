using System;
using System.Collections.Generic;

namespace Curlaway.Core
{
    // Tunables of the Home screen decoration: the small knot that clears itself and the faint lines at the edges.
    [Serializable]
    public sealed class HomeDecorConfig
    {
        public int knotWidth;
        public int knotHeight;
        public double knotDensity;
        public int knotMinLength;
        public int knotMaxLength;
        public double knotTurnChance;
        // Rest between two lines leaving, and before an empty knot fills again.
        public float pauseSeconds;
        public float refillSeconds;
        public float fadeInSeconds;
        // Cells per second, and how far past the knot's edge a leaving line takes to fade out.
        public float slideSpeed;
        public float fadeDistance;
        // Edge lines: their colour as a share of the way from background to foreground, and their slow in-and-out drift.
        public float edgeStrength;
        public float driftCells;
        public float driftSeconds;
    }

    // The Home screen's living knot: every pause one free line slides out, and an empty knot is replaced by a new one.
    public sealed class HomeKnot
    {
        // Seeds tried per refill before giving up until the next one; small boards at this density rarely need more than a few.
        const int SeedTries = 32;
        const int GeneratorFailures = 200;

        readonly HomeDecorConfig config;
        readonly int arcSegments;
        readonly float headStraight;
        readonly Rng rng;
        float timer;
        float sinceRefill;
        float toEdge;

        public Board Board { get; private set; }
        // Bumped on every refill, so a view knows to rebuild what it cached for the old board.
        public int Generation { get; private set; }
        public int SlidingId { get; private set; } = Board.Empty;
        public SlideOut Slide { get; private set; }
        public float Distance { get; private set; }

        public HomeKnot(HomeDecorConfig config, ulong seed, int arcSegments, float headStraight)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            if (config.slideSpeed <= 0f || config.fadeDistance <= 0f)
                throw new ArgumentException("Home knot needs a positive slide speed and fade distance.");
            this.config = config;
            this.arcSegments = arcSegments;
            this.headStraight = headStraight;
            rng = new Rng(seed);
            Refill();
        }

        // 1 until the sliding line's head leaves the knot, then down to 0 over fadeDistance.
        public float SlideAlpha
        {
            get
            {
                if (SlidingId == Board.Empty) return 1f;
                float past = (Distance - toEdge) / config.fadeDistance;
                return 1f - Math.Max(0f, Math.Min(1f, past));
            }
        }

        // 0 to 1 over fadeInSeconds after a refill.
        public float Appear => config.fadeInSeconds <= 0f ? 1f : Math.Min(1f, sinceRefill / config.fadeInSeconds);

        public void Advance(float seconds)
        {
            sinceRefill += seconds;
            if (SlidingId != Board.Empty)
            {
                Distance += config.slideSpeed * seconds;
                if (Distance < toEdge + config.fadeDistance) return;
                Board.Remove(SlidingId);
                SlidingId = Board.Empty;
                Slide = null;
                timer = 0f;
                return;
            }

            timer += seconds;
            if (Board.IsEmpty)
            {
                if (timer >= config.refillSeconds) Refill();
                return;
            }
            if (timer < config.pauseSeconds) return;

            List<int> free = Board.FreeLines();
            if (free.Count == 0)
            {
                Refill();
                return;
            }
            SlidingId = free[rng.Next(free.Count)];
            Slide = new SlideOut(Board.GetLine(SlidingId), Board.Width, Board.Height, arcSegments, 0f, headStraight);
            toEdge = Slide.Travel - Slide.BodyLength;
            Distance = 0f;
        }

        void Refill()
        {
            var settings = new GeneratorSettings
            {
                width = config.knotWidth,
                height = config.knotHeight,
                targetDensity = config.knotDensity,
                minLength = config.knotMinLength,
                maxLength = config.knotMaxLength,
                turnChance = config.knotTurnChance,
                maxFailures = GeneratorFailures,
            };
            timer = 0f;
            for (int i = 0; i < SeedTries; i++)
            {
                LevelData level = Generator.Generate(settings, rng.NextULong());
                if (level == null) continue;
                Board = level.ToBoard();
                Generation++;
                sinceRefill = 0f;
                return;
            }
            if (Board == null) Board = new Board(config.knotWidth, config.knotHeight, new Line[0]);
        }
    }
}
