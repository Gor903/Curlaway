using System;

namespace Curlaway.Core
{
    public enum SessionState
    {
        Playing,
        Won,
        Lost,
    }

    public enum TapOutcome
    {
        Ignored,
        Removed,
        Blocked,
    }

    public readonly struct TapResult
    {
        public readonly TapOutcome Outcome;
        public readonly int LineId;
        public readonly int BlockerId;

        public TapResult(TapOutcome outcome, int lineId, int blockerId)
        {
            Outcome = outcome;
            LineId = lineId;
            BlockerId = blockerId;
        }
    }

    [Serializable]
    public sealed class RulesConfig
    {
        public int livesPerAttempt;
    }

    // One attempt at one level: lives, taps, win and loss. Restart refills lives and the board.
    public sealed class GameSession
    {
        readonly LevelData level;
        readonly RulesConfig rules;

        public Board Board { get; private set; }
        public int Lives { get; private set; }
        public SessionState State { get; private set; }
        public bool LostLifeThisAttempt { get; private set; }
        // Continues bought with a rewarded ad this attempt; Restart clears them.
        public int Revives { get; private set; }

        public GameSession(LevelData level, RulesConfig rules)
        {
            if (level == null) throw new ArgumentNullException(nameof(level));
            if (rules == null) throw new ArgumentNullException(nameof(rules));
            if (rules.livesPerAttempt <= 0) throw new ArgumentException("livesPerAttempt must be positive.");
            this.level = level;
            this.rules = rules;
            Restart();
        }

        public void Restart()
        {
            Board = level.ToBoard();
            Lives = rules.livesPerAttempt;
            State = Board.IsEmpty ? SessionState.Won : SessionState.Playing;
            LostLifeThisAttempt = false;
            Revives = 0;
        }

        // A lost attempt continues on the same board with fresh lives; false when the attempt is not lost.
        public bool Revive(int lives)
        {
            if (State != SessionState.Lost) return false;
            if (lives <= 0) throw new ArgumentOutOfRangeException(nameof(lives));
            Lives = lives;
            State = SessionState.Playing;
            Revives++;
            return true;
        }

        // A tap on nothing (Board.Empty) or on a line already gone is ignored and never costs a life.
        public TapResult Tap(int lineId)
        {
            if (State != SessionState.Playing || !Board.HasLine(lineId))
                return new TapResult(TapOutcome.Ignored, lineId, Board.Empty);

            int blocker = Board.FindBlocker(lineId);
            if (blocker == Board.Empty)
            {
                Board.Remove(lineId);
                if (Board.IsEmpty) State = SessionState.Won;
                return new TapResult(TapOutcome.Removed, lineId, Board.Empty);
            }

            Lives--;
            LostLifeThisAttempt = true;
            if (Lives <= 0) State = SessionState.Lost;
            return new TapResult(TapOutcome.Blocked, lineId, blocker);
        }

        // Lowest-id free line, or Board.Empty when nothing is free.
        public int Hint()
        {
            if (State != SessionState.Playing) return Board.Empty;
            var free = Board.FreeLines();
            return free.Count > 0 ? free[0] : Board.Empty;
        }
    }
}
