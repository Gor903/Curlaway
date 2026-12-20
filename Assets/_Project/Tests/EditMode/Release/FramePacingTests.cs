using NUnit.Framework;
using UnityEditor;

namespace Curlaway.Tests.Release
{
    public class FramePacingTests
    {
        // Swappy slowed frames to 6-15 fps on a Galaxy S24 Ultra under Samsung's 30 Hz game lock, worse the longer since a pause.
        [Test]
        public void OptimizedFramePacing_IsOff()
        {
            Assert.IsFalse(PlayerSettings.Android.optimizedFramePacing);
        }
    }
}
