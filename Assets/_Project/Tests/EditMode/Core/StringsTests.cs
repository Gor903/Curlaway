using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using Curlaway.Core;
using NUnit.Framework;

namespace Curlaway.Tests.Core
{
    public class StringsTests
    {
        [TearDown]
        public void TearDown()
        {
            Strings.SelectLanguage(Strings.Lang_English);
        }

        static IEnumerable<string> Keys()
        {
            foreach (FieldInfo field in typeof(Strings.Key).GetFields(BindingFlags.Public | BindingFlags.Static))
                if (field.IsLiteral) yield return (string)field.GetRawConstantValue();
        }

        [Test]
        public void EveryKey_HasNonEmptyEnAndRu()
        {
            int count = 0;
            foreach (string key in Keys())
            {
                count++;
                foreach (string lang in new[] { Strings.Lang_English, Strings.Lang_Russian })
                {
                    Assert.IsTrue(Strings.TryGet(lang, key, out string value), lang + " is missing " + key);
                    Assert.IsNotEmpty(value, lang + " has an empty " + key);
                }
            }
            Assert.Greater(count, 0);
        }

        [Test]
        public void Placeholders_MatchAcrossLanguages()
        {
            foreach (string key in Keys())
            {
                Strings.TryGet(Strings.Lang_English, key, out string en);
                Strings.TryGet(Strings.Lang_Russian, key, out string ru);
                CollectionAssert.AreEquivalent(Holes(en), Holes(ru), "Placeholders differ for " + key);
            }
        }

        static List<string> Holes(string text)
        {
            var found = new List<string>();
            foreach (Match m in Regex.Matches(text, @"\{\d+\}")) found.Add(m.Value);
            return found;
        }

        [Test]
        public void StyleLocked_FormatsChapterInBothLanguages()
        {
            Assert.AreEqual("Styles", Get(Strings.Lang_English, Strings.Key.Styles));
            Assert.AreEqual("Стили", Get(Strings.Lang_Russian, Strings.Key.Styles));
            Assert.AreEqual("Clear chapter 3", string.Format(Get(Strings.Lang_English, Strings.Key.StyleLocked), 3));
            Assert.AreEqual("Пройдите главу 3", string.Format(Get(Strings.Lang_Russian, Strings.Key.StyleLocked), 3));
        }

        static string Get(string lang, string key)
        {
            Strings.TryGet(lang, key, out string value);
            return value;
        }

        [Test]
        public void Resolve_EmptyChoice_UsesShippedSystem_ElseEnglish()
        {
            Assert.AreEqual("ru", Strings.Resolve("", "ru"));
            Assert.AreEqual("en", Strings.Resolve("", "en"));
            Assert.AreEqual("en", Strings.Resolve("", "de"));
            Assert.AreEqual("en", Strings.Resolve("", ""));
        }

        [Test]
        public void Resolve_ExplicitChoice_BeatsSystem()
        {
            Assert.AreEqual("en", Strings.Resolve("en", "ru"));
            Assert.AreEqual("ru", Strings.Resolve("ru", "en"));
            Assert.AreEqual("ru", Strings.Resolve("xx", "ru"));
        }

        [Test]
        public void NextChoice_Cycles()
        {
            Assert.AreEqual("en", Strings.NextChoice(""));
            Assert.AreEqual("ru", Strings.NextChoice("en"));
            Assert.AreEqual("", Strings.NextChoice("ru"));
            Assert.AreEqual("en", Strings.NextChoice("xx"));
        }

        [Test]
        public void Get_UnknownKey_ReturnsTheKey_InAnyLanguage()
        {
            Strings.SelectLanguage(Strings.Lang_Russian);
            Assert.AreEqual("no_such_key", Strings.Get("no_such_key"));
            Strings.SelectLanguage(Strings.Lang_English);
            Assert.AreEqual("no_such_key", Strings.Get("no_such_key"));
        }

        [Test]
        public void Get_FormatsArguments_AndFollowsTheSelectedLanguage()
        {
            Strings.SelectLanguage(Strings.Lang_Russian);
            Strings.TryGet(Strings.Lang_Russian, Strings.Key.LevelNumber, out string ru);
            Assert.AreEqual(string.Format(ru, 7), Strings.Get(Strings.Key.LevelNumber, 7));
            Assert.AreEqual(Strings.Lang_Russian, Strings.CurrentLanguage);
        }

        [Test]
        public void LanguageChanged_FiresOnlyWhenTheLanguageChanges()
        {
            int fired = 0;
            void Count() => fired++;
            Strings.LanguageChanged += Count;
            try
            {
                Strings.SelectLanguage(Strings.Lang_English);
                Assert.AreEqual(0, fired);
                Strings.SelectLanguage(Strings.Lang_Russian);
                Assert.AreEqual(1, fired);
            }
            finally
            {
                Strings.LanguageChanged -= Count;
            }
        }
    }
}
