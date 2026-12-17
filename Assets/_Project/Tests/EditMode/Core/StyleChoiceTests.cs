using System;
using Curlaway.Core;
using NUnit.Framework;

namespace Curlaway.Tests.Core
{
    public class StyleChoiceTests
    {
        static readonly string[] Names = { "MinimalLight", "MinimalDark", "Sumie" };

        static bool Open(int index) => index < 2;

        [Test]
        public void Resolve_UnlockedSavedName_IsChosen()
        {
            Assert.AreEqual(1, StyleChoice.Resolve(Names, "MinimalDark", Open));
        }

        [Test]
        public void Resolve_EmptyOrNull_FallsBackToFirst()
        {
            Assert.AreEqual(0, StyleChoice.Resolve(Names, "", Open));
            Assert.AreEqual(0, StyleChoice.Resolve(Names, null, Open));
        }

        [Test]
        public void Resolve_UnknownName_FallsBackToFirst()
        {
            Assert.AreEqual(0, StyleChoice.Resolve(Names, "Vaporwave", Open));
        }

        [Test]
        public void Resolve_LockedName_FallsBackToFirst()
        {
            Assert.AreEqual(0, StyleChoice.Resolve(Names, "Sumie", Open));
        }

        [Test]
        public void Resolve_IsCaseSensitive()
        {
            Assert.AreEqual(0, StyleChoice.Resolve(Names, "minimaldark", Open));
        }

        [Test]
        public void Resolve_EmptyCatalog_Throws()
        {
            Assert.Throws<ArgumentException>(() => StyleChoice.Resolve(new string[0], "x", Open));
            Assert.Throws<ArgumentException>(() => StyleChoice.Resolve(null, "x", Open));
        }
    }
}
