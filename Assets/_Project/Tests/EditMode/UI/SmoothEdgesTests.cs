using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Curlaway.Tests.UI
{
    public class SmoothEdgesTests
    {
        [Test]
        public void PipelineUsesAtLeast4xMsaa()
        {
            int checkedLevels = 0;
            for (int i = 0; i < QualitySettings.count; i++)
            {
                var level = QualitySettings.GetRenderPipelineAssetAt(i) as UniversalRenderPipelineAsset;
                if (level == null) continue;
                Assert.GreaterOrEqual(level.msaaSampleCount, 4, "Thin lines need MSAA to look smooth: " + QualitySettings.names[i]);
                checkedLevels++;
            }
            Assert.Greater(checkedLevels, 0, "No quality level uses a URP asset.");
        }

        // The board is unlit 2D with no post effects, so an HDR target only costs phone memory and bandwidth.
        [Test]
        public void PipelineRendersWithoutHdr()
        {
            int checkedLevels = 0;
            for (int i = 0; i < QualitySettings.count; i++)
            {
                var level = QualitySettings.GetRenderPipelineAssetAt(i) as UniversalRenderPipelineAsset;
                if (level == null) continue;
                Assert.IsFalse(level.supportsHDR, "HDR is on in " + QualitySettings.names[i]);
                checkedLevels++;
            }
            Assert.Greater(checkedLevels, 0, "No quality level uses a URP asset.");
        }
    }
}
