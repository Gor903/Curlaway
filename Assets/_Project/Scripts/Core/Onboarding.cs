using System;

namespace Curlaway.Core
{
    // What each teaching level shows (PLAN.md §4.3), in order.
    public enum Lesson
    {
        None = 0,
        TapFree = 1,
        BlockedCostsALife = 2,
        Chains = 3,
        Curves = 4,
        Hints = 5,
    }

    public readonly struct PointerTarget
    {
        public readonly bool AtHintButton;
        // Board.Empty when the pointer is hidden or on the hint button.
        public readonly int LineId;

        public PointerTarget(bool atHintButton, int lineId)
        {
            AtHintButton = atHintButton;
            LineId = lineId;
        }

        public bool Visible => AtHintButton || LineId != Board.Empty;
    }

    public static class Onboarding
    {
        // Where the hand points now. It shows a blocked line until the player has felt the cost once,
        // and the hint button until a hint has been used.
        public static PointerTarget Target(Lesson lesson, GameSession session, bool hintUsed)
        {
            if (session == null) throw new ArgumentNullException(nameof(session));
            if (lesson == Lesson.None || session.State != SessionState.Playing) return new PointerTarget(false, Board.Empty);

            if (lesson == Lesson.BlockedCostsALife && !session.LostLifeThisAttempt)
            {
                foreach (Line line in session.Board.Lines)
                    if (!session.Board.IsFree(line.Id)) return new PointerTarget(false, line.Id);
            }

            if (lesson == Lesson.Hints && !hintUsed) return new PointerTarget(true, Board.Empty);

            return new PointerTarget(false, session.Hint());
        }
    }
}
