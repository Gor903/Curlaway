using Curlaway.Audio;
using NUnit.Framework;

namespace Curlaway.Tests.Audio
{
    public class HapticsServiceTests
    {
        sealed class FakeDriver : IHapticsDriver
        {
            public int Calls;
            public long LastMs;
            public int LastAmplitude;

            public void Vibrate(long milliseconds, int amplitude)
            {
                Calls++;
                LastMs = milliseconds;
                LastAmplitude = amplitude;
            }
        }

        [Test]
        public void Enabled_CallsDriverOnceWithArgs()
        {
            var driver = new FakeDriver();
            new HapticsService(() => true, driver).Buzz(22, 120);
            Assert.AreEqual(1, driver.Calls);
            Assert.AreEqual(22, driver.LastMs);
            Assert.AreEqual(120, driver.LastAmplitude);
        }

        [Test]
        public void Disabled_NeverCalls()
        {
            var driver = new FakeDriver();
            new HapticsService(() => false, driver).Buzz(22, 120);
            Assert.AreEqual(0, driver.Calls);
        }

        [Test]
        public void ToggleReadPerCall()
        {
            var driver = new FakeDriver();
            bool on = false;
            var service = new HapticsService(() => on, driver);
            service.Buzz(10, 50);
            on = true;
            service.Buzz(10, 50);
            on = false;
            service.Buzz(10, 50);
            Assert.AreEqual(1, driver.Calls);
        }
    }
}
