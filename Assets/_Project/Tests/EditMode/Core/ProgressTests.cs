using System;
using Curlaway.Core;
using NUnit.Framework;
using static Curlaway.Tests.Core.TestBoards;

namespace Curlaway.Tests.Core
{
    public class ProgressTests
    {
        static readonly ProgressConfig Config = new ProgressConfig { startingHints = 3, hintCap = 10, stylesAtStart = 2 };

        static Progress Fresh(params int[] chapters)
        {
            return new Progress(null, Config, chapters.Length > 0 ? chapters : new[] { 3, 3 });
        }

        [Test]
        public void NewGameStartsAtTheFirstLevelWithStartingHints()
        {
            Progress p = Fresh();
            Assert.AreEqual(0, p.NextLevel);
            Assert.AreEqual(3, p.Data.hints);
            Assert.AreEqual(6, p.LevelCount);
            Assert.AreEqual(SaveRules.CurrentVersion, p.Data.version);
        }

        [Test]
        public void LevelsUnlockInOrder()
        {
            Progress p = Fresh();
            Assert.IsTrue(p.IsUnlocked(0));
            Assert.IsFalse(p.IsUnlocked(1));
            p.RecordClear(0, false);
            Assert.IsTrue(p.IsUnlocked(1));
            Assert.IsFalse(p.IsUnlocked(2));
            Assert.AreEqual(1, p.NextLevel);
            Assert.Throws<InvalidOperationException>(() => p.RecordClear(3, true));
        }

        [Test]
        public void FlawlessClearEarnsAHintUpToTheCap()
        {
            Progress p = Fresh(20);
            Assert.IsFalse(p.RecordClear(0, false));
            Assert.AreEqual(3, p.Data.hints);
            for (int i = 1; i < 12; i++) p.RecordClear(i, true);
            Assert.AreEqual(10, p.Data.hints);
            Assert.IsFalse(p.RecordClear(12, true));
        }

        [Test]
        public void ReplayingAClearedLevelIsAllowedButEarnsNoHint()
        {
            Progress p = Fresh();
            p.RecordClear(0, false);
            Assert.IsFalse(p.RecordClear(0, true));
            Assert.AreEqual(3, p.Data.hints);
            Assert.AreEqual(1, p.NextLevel);
        }

        [Test]
        public void SpendingHintsStopsAtZero()
        {
            Progress p = Fresh();
            Assert.IsTrue(p.TrySpendHint());
            Assert.IsTrue(p.TrySpendHint());
            Assert.IsTrue(p.TrySpendHint());
            Assert.IsFalse(p.TrySpendHint());
            Assert.AreEqual(0, p.Data.hints);
        }

        [Test]
        public void ChaptersMapToGlobalIndices()
        {
            Progress p = Fresh(3, 4, 2);
            Assert.AreEqual(5, p.IndexOf(1, 2));
            LevelRef r = p.Locate(7);
            Assert.AreEqual(2, r.Chapter);
            Assert.AreEqual(0, r.Level);
            Assert.Throws<ArgumentOutOfRangeException>(() => p.IndexOf(1, 4));
        }

        [Test]
        public void StylesOpenTwoAtStartThenOnePerChapter()
        {
            Progress p = Fresh(2, 2);
            Assert.IsTrue(p.IsStyleUnlocked(0));
            Assert.IsTrue(p.IsStyleUnlocked(1));
            Assert.IsFalse(p.IsStyleUnlocked(2));
            p.RecordClear(0, false);
            p.RecordClear(1, false);
            Assert.IsTrue(p.IsChapterComplete(0));
            Assert.IsTrue(p.IsStyleUnlocked(2));
            Assert.IsFalse(p.IsStyleUnlocked(3));
            Assert.IsFalse(p.IsStyleUnlocked(9));
        }

        [Test]
        public void UnlockAllStylesOpensEveryStyleWithoutTouchingTheSave()
        {
            Progress p = Fresh(2, 2);
            p.UnlockAllStyles = true;
            Assert.IsTrue(p.IsStyleUnlocked(2));
            Assert.IsTrue(p.IsStyleUnlocked(8));
            Assert.IsFalse(p.IsStyleUnlocked(-1));
            Assert.IsFalse(p.IsChapterComplete(0));
            p.UnlockAllStyles = false;
            Assert.IsFalse(p.IsStyleUnlocked(2));
        }

        [Test]
        public void StyleUnlockChapter_StartStylesNone_ThenOnePerChapter()
        {
            Progress p = Fresh();
            Assert.AreEqual(-1, p.StyleUnlockChapter(0));
            Assert.AreEqual(-1, p.StyleUnlockChapter(1));
            Assert.AreEqual(0, p.StyleUnlockChapter(2));
            Assert.AreEqual(6, p.StyleUnlockChapter(8));
            Assert.Throws<ArgumentOutOfRangeException>(() => p.StyleUnlockChapter(-1));
        }

        [Test]
        public void AllClearedStillGivesAPlayTarget()
        {
            Progress p = Fresh(2);
            p.RecordClear(0, false);
            p.RecordClear(1, false);
            Assert.AreEqual(1, p.NextLevel);
        }

        [Test]
        public void NormaliseRepairsOldAndBrokenSaves()
        {
            var broken = new SaveData { version = 0, cleared = new[] { true, false, true, true, true, true, true, true }, hints = 99, chosenStyle = null, language = null };
            SaveData fixedSave = SaveRules.Normalise(broken, Config, 4);
            CollectionAssert.AreEqual(new[] { true, true, true, true }, fixedSave.cleared);
            Assert.AreEqual(10, fixedSave.hints);
            Assert.AreEqual("", fixedSave.chosenStyle);
            Assert.AreEqual("", fixedSave.language);
            Assert.AreEqual(SaveRules.CurrentVersion, fixedSave.version);
        }

        [Test]
        public void NormaliseGrowsTheClearListWhenLevelsAreAdded()
        {
            var old = new SaveData { cleared = new[] { true }, hints = -4 };
            SaveData grown = SaveRules.Normalise(old, Config, 3);
            CollectionAssert.AreEqual(new[] { true, false, false }, grown.cleared);
            Assert.AreEqual(0, grown.hints);
        }

        [Test]
        public void RejectsEmptyChapters()
        {
            Assert.Throws<ArgumentException>(() => new Progress(null, Config, new[] { 3, 0 }));
        }

        [Test]
        public void GrantHints_StopsAtTheCap()
        {
            Progress p = Fresh();
            Assert.AreEqual(2, p.GrantHints(2));
            Assert.AreEqual(5, p.Data.hints);
            Assert.AreEqual(5, p.GrantHints(50));
            Assert.AreEqual(10, p.Data.hints);
            Assert.AreEqual(0, p.GrantHints(1));
            Assert.Throws<ArgumentOutOfRangeException>(() => p.GrantHints(-1));
        }

        [Test]
        public void GrantStyle_OpensALockedStyleByName()
        {
            Progress p = Fresh();
            p.StyleNames = new[] { "A", "B", "C", "D" };
            Assert.IsFalse(p.IsStyleUnlocked(3));
            Assert.IsTrue(p.GrantStyle(3));
            Assert.IsTrue(p.IsStyleUnlocked(3));
            Assert.IsFalse(p.IsStyleUnlocked(2), "Only the granted style opens.");
            CollectionAssert.AreEqual(new[] { "D" }, p.Data.rewardedStyles);
        }

        [Test]
        public void GrantStyle_RefusesOpenOrUnknownStyles()
        {
            Progress p = Fresh();
            Assert.IsFalse(p.GrantStyle(3), "No names known yet.");
            p.StyleNames = new[] { "A", "B", "C", "D" };
            Assert.IsFalse(p.GrantStyle(0), "Open from the start.");
            Assert.IsFalse(p.GrantStyle(9));
            Assert.IsTrue(p.GrantStyle(2));
            Assert.IsFalse(p.GrantStyle(2), "Already granted.");
            Assert.AreEqual(1, p.Data.rewardedStyles.Length);
        }

        [Test]
        public void RewardedStyle_SurvivesACatalogReorder()
        {
            Progress p = Fresh();
            p.StyleNames = new[] { "A", "B", "C", "D" };
            p.GrantStyle(3);
            p.StyleNames = new[] { "A", "B", "D", "C" };
            Assert.IsTrue(p.IsStyleUnlocked(2));
            Assert.IsFalse(p.IsStyleUnlocked(3));
        }

        [Test]
        public void Normalise_CleansRewardedStylesAndKeepsAdsRemoved()
        {
            var loaded = new SaveData { rewardedStyles = new[] { "Neon", null, "", "Neon", "Ocean" }, adsRemoved = true };
            SaveData data = SaveRules.Normalise(loaded, Config, 3);
            CollectionAssert.AreEqual(new[] { "Neon", "Ocean" }, data.rewardedStyles);
            Assert.IsTrue(data.adsRemoved);

            SaveData old = SaveRules.Normalise(new SaveData { rewardedStyles = null }, Config, 3);
            Assert.IsNotNull(old.rewardedStyles);
            Assert.IsFalse(old.adsRemoved);
        }

        [Test]
        public void RemoveAds_GoesOnlyAfterTheStoreMissesItOnEnoughLaunches()
        {
            Progress p = AdFree();
            for (int i = 1; i < Progress.MissingLaunchesBeforeAdsReturn; i++)
            {
                p.NoteRemoveAdsMissing();
                Assert.IsTrue(p.Data.adsRemoved);
            }
            p.NoteRemoveAdsMissing();
            Assert.IsFalse(p.Data.adsRemoved);
        }

        [Test]
        public void RemoveAds_SeenAgain_StartsTheCountOver()
        {
            Progress p = AdFree();
            for (int i = 1; i < Progress.MissingLaunchesBeforeAdsReturn; i++) p.NoteRemoveAdsMissing();
            p.GrantRemoveAds();
            p.NoteRemoveAdsMissing();
            Assert.IsTrue(p.Data.adsRemoved);
        }

        static Progress AdFree()
        {
            var progress = new Progress(SaveRules.NewGame(Config, 3), Config, new[] { 3 });
            progress.GrantRemoveAds();
            return progress;
        }

        [Test]
        public void Normalise_KeepsTheMissingCount()
        {
            Assert.AreEqual(1, SaveRules.Normalise(new SaveData { adsRemoved = true, removeAdsMissing = 1 }, Config, 3).removeAdsMissing);
        }
    }

    public class OnboardingTests
    {
        static readonly RulesConfig Rules = new RulesConfig { livesPerAttempt = 3 };

        // 0 is blocked by 1; 1 is free.
        static GameSession Chain()
        {
            return new GameSession(LevelData.FromBoard(B(2, 1, L(0, Direction.Right, 0, 0), L(1, Direction.Right, 1, 0))), Rules);
        }

        [Test]
        public void FirstLessonPointsAtAFreeLine()
        {
            PointerTarget t = Onboarding.Target(Lesson.TapFree, Chain(), false);
            Assert.AreEqual(1, t.LineId);
            Assert.IsFalse(t.AtHintButton);
        }

        [Test]
        public void BlockedLessonPointsAtABlockedLineUntilALifeIsLost()
        {
            GameSession session = Chain();
            Assert.AreEqual(0, Onboarding.Target(Lesson.BlockedCostsALife, session, false).LineId);
            session.Tap(0);
            Assert.AreEqual(1, Onboarding.Target(Lesson.BlockedCostsALife, session, false).LineId);
        }

        [Test]
        public void HintLessonPointsAtTheButtonUntilAHintIsUsed()
        {
            GameSession session = Chain();
            Assert.IsTrue(Onboarding.Target(Lesson.Hints, session, false).AtHintButton);
            Assert.AreEqual(1, Onboarding.Target(Lesson.Hints, session, true).LineId);
        }

        [Test]
        public void NoPointerOutsideLessonsOrAfterTheEnd()
        {
            GameSession session = Chain();
            Assert.IsFalse(Onboarding.Target(Lesson.None, session, false).Visible);
            session.Tap(1);
            session.Tap(0);
            Assert.IsFalse(Onboarding.Target(Lesson.TapFree, session, false).Visible);
        }
    }
}
