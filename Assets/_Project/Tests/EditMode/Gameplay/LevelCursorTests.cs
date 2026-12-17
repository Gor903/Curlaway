using Curlaway.Core;
using Curlaway.Gameplay;
using NUnit.Framework;

namespace Curlaway.Tests.Gameplay
{
    public class LevelCursorTests
    {
        static LevelSet Set(params int[] counts)
        {
            var set = new LevelSet { chapters = new ChapterLevels[counts.Length] };
            for (int i = 0; i < counts.Length; i++) set.chapters[i] = new ChapterLevels { levels = new LevelData[counts[i]] };
            return set;
        }

        [Test]
        public void Next_WrapsChapterThenSet()
        {
            LevelSet set = Set(2, 3);
            LevelCursor c = new LevelCursor(0, 0).Next(set);
            Assert.AreEqual((0, 1), (c.Chapter, c.Level));
            c = c.Next(set);
            Assert.AreEqual((1, 0), (c.Chapter, c.Level));
            c = new LevelCursor(1, 2).Next(set);
            Assert.AreEqual((0, 0), (c.Chapter, c.Level));
        }

        [Test]
        public void GlobalNumber_Chapter2Level1_Is31()
        {
            LevelSet set = Set(30, 30);
            Assert.AreEqual(31, new LevelCursor(1, 0).GlobalNumber(set));
            Assert.AreEqual(1, new LevelCursor(0, 0).GlobalNumber(set));
        }
    }
}
