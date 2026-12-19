using System.IO;
using System.Linq;
using Curlaway.Editor;
using NUnit.Framework;

namespace Curlaway.Tests.Release
{
    public class ManifestCheckTests
    {
        static string Shipped()
        {
            return File.ReadAllText(ReleaseSettings.ManifestPath);
        }

        static System.Collections.Generic.List<string> Check(string xml)
        {
            return ManifestCheck.Check(xml, ReleaseSettings.Permissions, ReleaseSettings.RemovedPermissions, ReleaseSettings.ActivityClass);
        }

        [Test]
        public void ShippedManifest_Passes()
        {
            CollectionAssert.IsEmpty(Check(Shipped()));
        }

        // Ads and billing need the network; stripping it would ship a game that silently shows no ads.
        [Test]
        public void InternetStripped_Fails()
        {
            string xml = Shipped().Replace("android.permission.INTERNET\"", "android.permission.INTERNET\" tools:node=\"remove\"");
            Assert.IsTrue(Check(xml).Any(p => p.Contains("INTERNET")));
        }

        [Test]
        public void RequiredRemovalMissing_Fails()
        {
            var problems = ManifestCheck.Check(Shipped(), ReleaseSettings.Permissions, new[] { "android.permission.READ_PHONE_STATE" }, ReleaseSettings.ActivityClass);
            Assert.IsTrue(problems.Any(p => p.Contains("READ_PHONE_STATE")));
        }

        [Test]
        public void ExtraPermission_Fails()
        {
            string xml = Shipped().Replace("<application", "<uses-permission android:name=\"android.permission.CAMERA\" />\n<application");
            Assert.IsTrue(Check(xml).Any(p => p.Contains("CAMERA")));
        }

        [Test]
        public void MissingVibrate_Fails()
        {
            string xml = Shipped().Replace("android.permission.VIBRATE", "android.permission.WAKE_LOCK_X");
            Assert.IsTrue(Check(xml).Any(p => p.Contains("VIBRATE")));
        }

        [Test]
        public void NoLauncher_Fails()
        {
            string xml = Shipped().Replace("android.intent.category.LAUNCHER", "android.intent.category.DEFAULT");
            Assert.IsTrue(Check(xml).Any(p => p.Contains("LAUNCHER")));
        }

        [Test]
        public void WrongActivity_Fails()
        {
            string xml = Shipped().Replace(ReleaseSettings.ActivityClass, "com.example.Other");
            Assert.IsTrue(Check(xml).Any(p => p.Contains(ReleaseSettings.ActivityClass)));
        }

        [Test]
        public void InvalidXml_ReturnsProblemNotThrow()
        {
            System.Collections.Generic.List<string> problems = null;
            Assert.DoesNotThrow(() => problems = Check("<manifest"));
            Assert.IsNotEmpty(problems);
        }
    }
}
