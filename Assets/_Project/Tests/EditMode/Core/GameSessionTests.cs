using Curlaway.Core;
using NUnit.Framework;
using static Curlaway.Tests.Core.TestBoards;

namespace Curlaway.Tests.Core
{
    public class GameSessionTests
    {
        static readonly RulesConfig Rules = new RulesConfig { livesPerAttempt = 3 };

        // 0 is blocked by 1; 1 is free.
        static LevelData Chain()
        {
            return LevelData.FromBoard(B(2, 1, L(0, Direction.Right, 0, 0), L(1, Direction.Right, 1, 0)));
        }

        [Test]
        public void TappingAFreeLineRemovesIt()
        {
            var session = new GameSession(Chain(), Rules);
            TapResult result = session.Tap(1);
            Assert.AreEqual(TapOutcome.Removed, result.Outcome);
            Assert.IsFalse(session.Board.HasLine(1));
            Assert.AreEqual(3, session.Lives);
        }

        [Test]
        public void TappingABlockedLineCostsALifeAndNamesTheBlocker()
        {
            var session = new GameSession(Chain(), Rules);
            TapResult result = session.Tap(0);
            Assert.AreEqual(TapOutcome.Blocked, result.Outcome);
            Assert.AreEqual(1, result.BlockerId);
            Assert.AreEqual(2, session.Lives);
            Assert.IsTrue(session.Board.HasLine(0));
            Assert.IsTrue(session.LostLifeThisAttempt);
        }

        [Test]
        public void TappingNothingIsFree()
        {
            var session = new GameSession(Chain(), Rules);
            Assert.AreEqual(TapOutcome.Ignored, session.Tap(Board.Empty).Outcome);
            Assert.AreEqual(TapOutcome.Ignored, session.Tap(42).Outcome);
            Assert.AreEqual(3, session.Lives);
        }

        [Test]
        public void ClearingTheBoardWins()
        {
            var session = new GameSession(Chain(), Rules);
            session.Tap(1);
            session.Tap(0);
            Assert.AreEqual(SessionState.Won, session.State);
            Assert.IsFalse(session.LostLifeThisAttempt);
        }

        [Test]
        public void RunningOutOfLivesLosesAndFreezesTheBoard()
        {
            var session = new GameSession(Chain(), Rules);
            session.Tap(0);
            session.Tap(0);
            session.Tap(0);
            Assert.AreEqual(SessionState.Lost, session.State);
            Assert.AreEqual(0, session.Lives);
            Assert.AreEqual(TapOutcome.Ignored, session.Tap(1).Outcome);
        }

        [Test]
        public void RestartRefillsLivesAndBoard()
        {
            var session = new GameSession(Chain(), Rules);
            session.Tap(1);
            session.Tap(0);
            session.Restart();
            Assert.AreEqual(SessionState.Playing, session.State);
            Assert.AreEqual(3, session.Lives);
            Assert.AreEqual(2, session.Board.LineCount);
        }

        [Test]
        public void HintPointsAtAFreeLine()
        {
            var session = new GameSession(Chain(), Rules);
            Assert.AreEqual(1, session.Hint());
        }

        [Test]
        public void LevelDataRoundTrips()
        {
            Board original = B(3, 2, L(0, Direction.Up, 0, 0, 1, 0, 1, 1), L(1, Direction.Down, 2, 1, 2, 0));
            Board copy = LevelData.FromBoard(original).ToBoard();
            Assert.AreEqual(original.LineCount, copy.LineCount);
            for (int y = 0; y < 2; y++)
                for (int x = 0; x < 3; x++)
                    Assert.AreEqual(original.LineAt(new GridPos(x, y)), copy.LineAt(new GridPos(x, y)));
            Assert.AreEqual(Direction.Down, copy.GetLine(1).HeadDirection);
        }
    }
}
