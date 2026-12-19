using System;
using System.Collections.Generic;

namespace Curlaway.Core
{
    // Every player-visible string, one table per language; views hold keys, never literals.
    public static class Strings
    {
        public const string Lang_English = "en";
        public const string Lang_Russian = "ru";

        static string current = Lang_English;

        static readonly Dictionary<string, Dictionary<string, string>> Tables;

        // A static constructor, because field initialisers run in textual order and a table declared below would still be null.
        static Strings()
        {
            Tables = new Dictionary<string, Dictionary<string, string>>
            {
                [Lang_English] = English,
                [Lang_Russian] = Russian,
            };
        }

        public static string CurrentLanguage => current;

        public static event Action LanguageChanged;

        // An unshipped code falls back to English.
        public static void SelectLanguage(string code)
        {
            string next = code != null && Tables.ContainsKey(code) ? code : Lang_English;
            if (next == current) return;
            current = next;
            LanguageChanged?.Invoke();
        }

        // The saved choice wins when shipped, else the system language when shipped, else English; "" means follow the system.
        public static string Resolve(string choice, string systemCode)
        {
            if (choice != null && Tables.ContainsKey(choice)) return choice;
            if (systemCode != null && Tables.ContainsKey(systemCode)) return systemCode;
            return Lang_English;
        }

        // Cycles system -> English -> Russian -> system.
        public static string NextChoice(string choice)
        {
            if (choice == Lang_English) return Lang_Russian;
            if (choice == Lang_Russian) return "";
            return Lang_English;
        }

        public static bool TryGet(string lang, string key, out string value)
        {
            value = null;
            return lang != null && Tables.TryGetValue(lang, out Dictionary<string, string> table) && table.TryGetValue(key, out value);
        }

        // A key missing in a translation is a content bug, not a crash: English, then the key itself so it shows in a screenshot.
        public static string Get(string key)
        {
            if (TryGet(current, key, out string value)) return value;
            return TryGet(Lang_English, key, out value) ? value : key;
        }

        public static string Get(string key, object arg0) => string.Format(Get(key), arg0);

        // Keys as constants, so a typo fails to compile instead of showing a key to a player.
        public static class Key
        {
            public const string Play = "play";
            public const string Levels = "levels";
            public const string Settings = "settings";
            public const string Back = "back";
            public const string Chapter = "chapter";
            public const string LevelNumber = "level_number";
            public const string Lives = "lives";
            public const string Hint = "hint";
            public const string LevelCleared = "level_cleared";
            public const string HintEarned = "hint_earned";
            public const string Next = "next";
            public const string OutOfLives = "out_of_lives";
            public const string Retry = "retry";
            public const string Sound = "sound";
            public const string Music = "music";
            public const string Haptics = "haptics";
            public const string On = "on";
            public const string Off = "off";
            public const string Language = "language";
            public const string LanguageSystem = "language_system";
            public const string LanguageEnglish = "language_english";
            public const string LanguageRussian = "language_russian";
            public const string Privacy = "privacy";
            public const string Credits = "credits";
            public const string PrevChapter = "prev_chapter";
            public const string NextChapter = "next_chapter";
            public const string Styles = "styles";
            public const string StyleLocked = "style_locked";
            public const string StyleLockedOrAd = "style_locked_or_ad";
            public const string HintAd = "hint_ad";
            public const string ReviveAd = "revive_ad";
            public const string RemoveAds = "remove_ads";
            public const string AdsRemoved = "ads_removed";
        }

        static readonly Dictionary<string, string> English = new Dictionary<string, string>
        {
            [Key.Play] = "Play",
            [Key.Levels] = "Levels",
            [Key.Settings] = "Settings",
            [Key.Back] = "Back",
            [Key.Chapter] = "Chapter {0}",
            [Key.LevelNumber] = "Level {0}",
            [Key.Lives] = "Lives {0}",
            [Key.Hint] = "Hint {0}",
            [Key.LevelCleared] = "Level cleared",
            [Key.HintEarned] = "+1 hint",
            [Key.Next] = "Next",
            [Key.OutOfLives] = "Out of lives",
            [Key.Retry] = "Retry",
            [Key.Sound] = "Sound: {0}",
            [Key.Music] = "Music: {0}",
            [Key.Haptics] = "Haptics: {0}",
            [Key.On] = "On",
            [Key.Off] = "Off",
            [Key.Language] = "Language: {0}",
            [Key.LanguageSystem] = "System",
            [Key.LanguageEnglish] = "English",
            [Key.LanguageRussian] = "Русский",
            [Key.Privacy] = "Privacy policy",
            [Key.Credits] = "Credits",
            [Key.PrevChapter] = "<",
            [Key.NextChapter] = ">",
            [Key.Styles] = "Styles",
            [Key.StyleLocked] = "Clear chapter {0}",
            [Key.StyleLockedOrAd] = "Clear chapter {0}\nor watch an ad",
            [Key.HintAd] = "Hint: ad",
            [Key.ReviveAd] = "Watch ad: +{0} life",
            [Key.RemoveAds] = "Remove ads {0}",
            [Key.AdsRemoved] = "Ads removed",
        };

        static readonly Dictionary<string, string> Russian = new Dictionary<string, string>
        {
            [Key.Play] = "Играть",
            [Key.Levels] = "Уровни",
            [Key.Settings] = "Настройки",
            [Key.Back] = "Назад",
            [Key.Chapter] = "Глава {0}",
            [Key.LevelNumber] = "Уровень {0}",
            [Key.Lives] = "Жизни {0}",
            [Key.Hint] = "Подсказка {0}",
            [Key.LevelCleared] = "Уровень пройден",
            [Key.HintEarned] = "+1 подсказка",
            [Key.Next] = "Далее",
            [Key.OutOfLives] = "Жизни кончились",
            [Key.Retry] = "Ещё раз",
            [Key.Sound] = "Звук: {0}",
            [Key.Music] = "Музыка: {0}",
            [Key.Haptics] = "Вибрация: {0}",
            [Key.On] = "Вкл",
            [Key.Off] = "Выкл",
            [Key.Language] = "Язык: {0}",
            [Key.LanguageSystem] = "Системный",
            [Key.LanguageEnglish] = "English",
            [Key.LanguageRussian] = "Русский",
            [Key.Privacy] = "Политика конфиденциальности",
            [Key.Credits] = "Авторы",
            [Key.PrevChapter] = "<",
            [Key.NextChapter] = ">",
            [Key.Styles] = "Стили",
            [Key.StyleLocked] = "Пройдите главу {0}",
            [Key.StyleLockedOrAd] = "Пройдите главу {0}\nили посмотрите рекламу",
            [Key.HintAd] = "Подсказка: реклама",
            [Key.ReviveAd] = "Реклама: +{0} жизнь",
            [Key.RemoveAds] = "Убрать рекламу {0}",
            [Key.AdsRemoved] = "Реклама отключена",
        };
    }
}
