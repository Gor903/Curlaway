using System;

namespace Curlaway.Audio
{
    // The player can switch haptics off, so the toggle is read on every buzz rather than held here.
    public sealed class HapticsService
    {
        readonly Func<bool> isEnabled;
        readonly IHapticsDriver driver;

        public HapticsService(Func<bool> isEnabled, IHapticsDriver driver)
        {
            this.isEnabled = isEnabled;
            this.driver = driver;
        }

        public void Buzz(long milliseconds, int amplitude)
        {
            if (!isEnabled()) return;
            driver.Vibrate(milliseconds, amplitude);
        }
    }
}
