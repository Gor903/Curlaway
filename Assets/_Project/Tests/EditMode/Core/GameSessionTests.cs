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
    
        [Test]
        public void HintIsLowestFreeIdAndEmptyOnceOver()
        {
            var level = LevelData.FromBoard(B(3, 1, L(0, Direction.Up, 0, 0), L(1, Direction.Up, 1, 0), L(2, Direction.Up, 2, 0)));
            var session = new GameSession(level, Rules);
            Assert.AreEqual(0, session.Hint());
            session.Tap(0);
            session.Tap(1);
            session.Tap(2);
            Assert.AreEqual(Board.Empty, session.Hint());
        }

        [Test]
        public void RestartAfterLossClearsTheLostLifeFlag()
        {
            var session = new GameSession(Chain(), Rules);
            session.Tap(0);
            session.Tap(0);
            session.Tap(0);
            session.Restart();
            Assert.IsFalse(session.LostLifeThisAttempt);
        }

        [Test]
        public void RejectsBadRules()
        {
            Assert.Throws<System.ArgumentException>(() => new GameSession(Chain(), new RulesConfig { livesPerAttempt = 0 }));
            Assert.Throws<System.ArgumentNullException>(() => new GameSession(null, Rules));
        }

        [Test]
        public void LevelIndicesAreRowMajor()
        {
            var level = new LevelData { width = 3, height = 2, lines = new[] { new LineData { path = new[] { 4 }, head = Direction.Up } } };
            Assert.AreEqual(0, level.ToBoard().LineAt(new GridPos(1, 1)));
        }

        [Test]
        public void RoundTripCompactsIds()
        {
            Board original = B(3, 1, L(2, Direction.Up, 0, 0), L(5, Direction.Up, 1, 0), L(7, Direction.Up, 2, 0));
            Board copy = LevelData.FromBoard(original).ToBoard();
            Assert.AreEqual(1, copy.LineAt(new GridPos(1, 0)));
        }

        [Test]
        public void BrokenLevelsAreRejected()
        {
            Assert.Throws<System.ArgumentException>(() => new LevelData { width = -3, height = 2 }.ToBoard());
            var offBoard = new LevelData { width = 2, height = 2, lines = new[] { new LineData { path = new[] { 4 } } } };
            Assert.Throws<System.ArgumentException>(() => offBoard.ToBoard());
            var nullPath = new LevelData { width = 2, height = 2, lines = new[] { new LineData { path = null } } };
            Assert.Throws<System.ArgumentException>(() => nullPath.ToBoard());
        }

        static GameSession Lost()
        {
            var session = new GameSession(Chain(), Rules);
            for (int i = 0; i < Rules.livesPerAttempt; i++) session.Tap(0);
            Assert.AreEqual(SessionState.Lost, session.State);
            return session;
        }

        [Test]
        public void Revive_ContinuesALostAttemptOnTheSameBoard()
        {
            GameSession session = Lost();
            Assert.IsTrue(session.Revive(1));
            Assert.AreEqual(SessionState.Playing, session.State);
            Assert.AreEqual(1, session.Lives);
            Assert.AreEqual(1, session.Revives);
            Assert.IsTrue(session.Board.HasLine(0), "The board is not reset.");
            Assert.IsTrue(session.LostLifeThisAttempt, "A revived attempt is not flawless.");
            Assert.AreEqual(TapOutcome.Removed, session.Tap(1).Outcome);
        }

        [Test]
        public void Revive_OnlyWhenLost()
        {
            var session = new GameSession(Chain(), Rules);
            Assert.IsFalse(session.Revive(1));
            Assert.AreEqual(3, session.Lives);
            Assert.Throws<System.ArgumentOutOfRangeException>(() => Lost().Revive(0));
        }

        [Test]
        public void Restart_ClearsRevives()
        {
            GameSession session = Lost();
            session.Revive(1);
            session.Restart();
            Assert.AreEqual(0, session.Revives);
        }
    }
}
