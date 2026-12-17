using System;
using Curlaway.Core;

namespace Curlaway.Gameplay
{
    // A position in the shipped level set: chapter and level, both zero-based.
    public readonly struct LevelCursor
    {
        public readonly int Chapter;
        public readonly int Level;

        public LevelCursor(int chapter, int level)
        {
            Chapter = chapter;
            Level = level;
        }

        // The following level, rolling into the next chapter and back to the start after the last one.
        public LevelCursor Next(LevelSet set)
        {
            if (set == null) throw new ArgumentNullException(nameof(set));
            int chapter = Chapter, level = Level + 1;
            for (int guard = 0; guard <= set.chapters.Length; guard++)
            {
                if (chapter < set.chapters.Length && level < set.chapters[chapter].levels.Length)
                    return new LevelCursor(chapter, level);
                chapter = chapter + 1 < set.chapters.Length ? chapter + 1 : 0;
                level = 0;
            }
            return new LevelCursor(0, 0);
        }

        // One-based position across all chapters, for the level label.
        public int GlobalNumber(LevelSet set)
        {
            if (set == null) throw new ArgumentNullException(nameof(set));
            int number = Level + 1;
            for (int c = 0; c < Chapter && c < set.chapters.Length; c++) number += set.chapters[c].levels.Length;
            return number;
        }
    }
}
