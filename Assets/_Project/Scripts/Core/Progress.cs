using System;
using System.Collections.Generic;

namespace Curlaway.Core
{
    // Everything the player keeps between runs. Public fields for Unity's serializer; Normalise repairs what it reads.
    [Serializable]
    public sealed class SaveData
    {
        public int version;
        // By global level index, chapter after chapter.
        public bool[] cleared = new bool[0];
        public int hints;
        public string chosenStyle = "";
        public bool sound = true;
        public bool music = true;
        public bool haptics = true;
        // Empty means follow the system language.
        public string language = "";
        // Styles opened early by a rewarded ad, by name so a reordered catalog keeps them.
        public string[] rewardedStyles = new string[0];
        // Cached Remove ads purchase, so an offline launch still shows no interstitials.
        public bool adsRemoved;
        // Launches in a row on which the store clearly answered that the purchase is not there.
        public int removeAdsMissing;
    }

    [Serializable]
    public sealed class ProgressConfig
    {
        public int startingHints;
        public int hintCap;
        // Styles open before any chapter is complete; style i beyond these opens with chapter i - stylesAtStart.
        public int stylesAtStart;
    }

    public static class SaveRules
    {
        public const int CurrentVersion = 1;

        public static SaveData NewGame(ProgressConfig config, int levelCount)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            return new SaveData { version = CurrentVersion, cleared = new bool[levelCount], hints = Math.Max(0, Math.Min(config.hintCap, config.startingHints)) };
        }

        // Any save, old, partial, corrupt-but-parsed or null, comes out playable; a null becomes a new game.
        public static SaveData Normalise(SaveData loaded, ProgressConfig config, int levelCount)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            if (loaded == null) return NewGame(config, levelCount);
            var cleared = new bool[levelCount];
            if (loaded.cleared != null) Array.Copy(loaded.cleared, cleared, Math.Min(levelCount, loaded.cleared.Length));
            // Clears must be a prefix; a gap (edited file, reordered levels) is filled rather than losing later clears.
            int last = Array.LastIndexOf(cleared, true);
            for (int i = 0; i < last; i++) cleared[i] = true;

            return new SaveData
            {
                version = CurrentVersion,
                cleared = cleared,
                hints = Math.Max(0, Math.Min(config.hintCap, loaded.hints)),
                chosenStyle = loaded.chosenStyle ?? "",
                sound = loaded.sound,
                music = loaded.music,
                haptics = loaded.haptics,
                language = loaded.language ?? "",
                rewardedStyles = CleanNames(loaded.rewardedStyles),
                adsRemoved = loaded.adsRemoved,
                removeAdsMissing = Math.Max(0, loaded.removeAdsMissing),
            };
        }

        static string[] CleanNames(string[] names)
        {
            var kept = new List<string>();
            if (names != null)
                foreach (string name in names)
                    if (!string.IsNullOrEmpty(name) && !kept.Contains(name)) kept.Add(name);
            return kept.ToArray();
        }
    }

    public readonly struct LevelRef
    {
        public readonly int Chapter;
        public readonly int Level;

        public LevelRef(int chapter, int level)
        {
            Chapter = chapter;
            Level = level;
        }
    }

    public sealed class Progress
    {
        readonly ProgressConfig config;
        readonly int[] chapterStart;
        readonly int[] chapterSize;

        // The store may answer from its own saved copy, so one answer alone never takes the purchase away.
        public const int MissingLaunchesBeforeAdsReturn = 2;

        public SaveData Data { get; }
        public int LevelCount { get; }
        public int ChapterCount => chapterSize.Length;

        public void GrantRemoveAds()
        {
            Data.adsRemoved = true;
            Data.removeAdsMissing = 0;
        }

        // Called at most once per launch, and only on a clear answer from the store.
        public void NoteRemoveAdsMissing()
        {
            if (!Data.adsRemoved || ++Data.removeAdsMissing < MissingLaunchesBeforeAdsReturn) return;
            Data.adsRemoved = false;
            Data.removeAdsMissing = 0;
        }

        public Progress(SaveData data, ProgressConfig config, IReadOnlyList<int> chapterSizes)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            if (chapterSizes == null) throw new ArgumentNullException(nameof(chapterSizes));
            this.config = config;
            chapterStart = new int[chapterSizes.Count];
            chapterSize = new int[chapterSizes.Count];
            int total = 0;
            for (int c = 0; c < chapterSizes.Count; c++)
            {
                if (chapterSizes[c] <= 0) throw new ArgumentException("Chapter " + (c + 1) + " has no levels.");
                chapterStart[c] = total;
                chapterSize[c] = chapterSizes[c];
                total += chapterSizes[c];
            }
            LevelCount = total;
            Data = SaveRules.Normalise(data, config, total);
        }

        // First uncleared level, or the last level once everything is cleared, so Play always has a target.
        public int NextLevel
        {
            get
            {
                for (int i = 0; i < LevelCount; i++) if (!Data.cleared[i]) return i;
                return LevelCount - 1;
            }
        }

        public bool IsCleared(int index)
        {
            return Data.cleared[Check(index)];
        }

        // Levels open in order; any cleared level can be replayed.
        public bool IsUnlocked(int index)
        {
            Check(index);
            return index == 0 || Data.cleared[index - 1];
        }

        public LevelRef Locate(int index)
        {
            Check(index);
            int c = ChapterCount - 1;
            while (chapterStart[c] > index) c--;
            return new LevelRef(c, index - chapterStart[c]);
        }

        public int IndexOf(int chapter, int level)
        {
            if (chapter < 0 || chapter >= ChapterCount || level < 0 || level >= chapterSize[chapter])
                throw new ArgumentOutOfRangeException(nameof(level), "No level " + (level + 1) + " in chapter " + (chapter + 1) + ".");
            return chapterStart[chapter] + level;
        }

        public bool IsChapterComplete(int chapter)
        {
            if (chapter < 0 || chapter >= ChapterCount) throw new ArgumentOutOfRangeException(nameof(chapter));
            for (int i = 0; i < chapterSize[chapter]; i++)
                if (!Data.cleared[chapterStart[chapter] + i]) return false;
            return true;
        }

        // Editor-only preview switch: every style opens, the save is untouched. Builds never set it.
        public bool UnlockAllStyles { get; set; }

        // Catalog order, set by the app; without it a style opens only by its chapter.
        public IReadOnlyList<string> StyleNames { get; set; }

        public bool IsStyleUnlocked(int styleIndex)
        {
            if (styleIndex < 0) return false;
            if (UnlockAllStyles) return true;
            if (styleIndex < config.stylesAtStart) return true;
            if (StyleNames != null && styleIndex < StyleNames.Count && Array.IndexOf(Data.rewardedStyles, StyleNames[styleIndex]) >= 0) return true;
            int chapter = styleIndex - config.stylesAtStart;
            return chapter < ChapterCount && IsChapterComplete(chapter);
        }

        // Opens a locked style early (the rewarded-ad unlock); false when it is already open or unknown.
        public bool GrantStyle(int styleIndex)
        {
            if (StyleNames == null || styleIndex < 0 || styleIndex >= StyleNames.Count || IsStyleUnlocked(styleIndex)) return false;
            var names = new List<string>(Data.rewardedStyles) { StyleNames[styleIndex] };
            Data.rewardedStyles = names.ToArray();
            return true;
        }

        // The chapter whose completion opens the style, or -1 when it is open from the start.
        public int StyleUnlockChapter(int styleIndex)
        {
            if (styleIndex < 0) throw new ArgumentOutOfRangeException(nameof(styleIndex));
            return styleIndex < config.stylesAtStart ? -1 : styleIndex - config.stylesAtStart;
        }

        // Returns true when this clear earned a hint: first flawless clear only, so replaying easy levels cannot farm hints.
        public bool RecordClear(int index, bool flawless)
        {
            Check(index);
            if (!IsUnlocked(index)) throw new InvalidOperationException("Level " + (index + 1) + " is still locked.");
            bool first = !Data.cleared[index];
            Data.cleared[index] = true;
            if (!first || !flawless || Data.hints >= config.hintCap) return false;
            Data.hints++;
            return true;
        }

        // Adds hints up to the cap and returns how many were added.
        public int GrantHints(int count)
        {
            if (count < 0) throw new ArgumentOutOfRangeException(nameof(count));
            int added = Math.Max(0, Math.Min(count, config.hintCap - Data.hints));
            Data.hints += added;
            return added;
        }

        public bool TrySpendHint()
        {
            if (Data.hints <= 0) return false;
            Data.hints--;
            return true;
        }

        int Check(int index)
        {
            if (index < 0 || index >= LevelCount) throw new ArgumentOutOfRangeException(nameof(index), "No level " + index + ".");
            return index;
        }
    }
}
