using Curlaway.Audio;
using Curlaway.Core;
using NUnit.Framework;
using UnityEditor;

namespace Curlaway.Tests.Audio
{
    public class AudioConfigTests
    {
        const string AssetPath = "Assets/_Project/Config/Audio.asset";
        // AudioSource clamps pitch to this; a higher ratio would stop rising.
        const double MaxSourcePitch = 3.0;
        const int LargestBoard = 60;

        [Test]
        public void ShippedAsset_Exists_TopPitchUnder3()
        {
            var config = AssetDatabase.LoadAssetAtPath<AudioConfig>(AssetPath);
            Assert.IsNotNull(config, "Missing " + AssetPath);
            for (int total = 1; total <= LargestBoard; total++)
                for (int removed = 0; removed < total; removed++)
                    Assert.Less(ToneScale.PitchHz(config.tone, removed, total) / config.tone.baseHz, MaxSourcePitch, $"removed {removed} of {total}");
        }
    }
}
