using System;
using Curlaway.Core;
using NUnit.Framework;

namespace Curlaway.Tests.Core
{
    public class ToneScaleTests
    {
        static readonly ToneSettings Pentatonic = new ToneSettings { baseHz = 440, scale = new[] { 0, 2, 4, 7, 9 }, span = 10 };

        [Test]
        public void FirstRemovalPlaysTheBaseNote()
        {
            Assert.AreEqual(440, ToneScale.PitchHz(Pentatonic, 0, 20), 1e-9);
        }

        [Test]
        public void LastRemovalIsTheTopOfTheSpan()
        {
            // 10 pentatonic steps up = two octaves
            Assert.AreEqual(1760, ToneScale.PitchHz(Pentatonic, 19, 20), 1e-9);
        }

        [Test]
        public void PitchNeverFallsAsTheBoardEmpties()
        {
            double previous = 0;
            for (int removed = 0; removed < 37; removed++)
            {
                double hz = ToneScale.PitchHz(Pentatonic, removed, 37);
                Assert.GreaterOrEqual(hz, previous);
                previous = hz;
            }
        }

        [Test]
        public void SingleLineLevelPlaysTheBaseNote()
        {
            Assert.AreEqual(440, ToneScale.PitchHz(Pentatonic, 0, 1), 1e-9);
        }

        [Test]
        public void RejectsBadInput()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => ToneScale.PitchHz(Pentatonic, 5, 5));
            Assert.Throws<ArgumentException>(() => ToneScale.PitchHz(new ToneSettings { baseHz = 440 }, 0, 2));
        }
    }
}
