using System.IO;
using Curlaway.Core;
using Curlaway.Save;
using NUnit.Framework;

namespace Curlaway.Tests.Save
{
    public class SaveServiceTests
    {
        const int LevelCount = 30;
        static readonly ProgressConfig Config = new ProgressConfig { startingHints = 3, hintCap = 10, stylesAtStart = 2 };

        string dir;
        string path;

        [SetUp]
        public void SetUp()
        {
            dir = Path.Combine(Path.GetTempPath(), "curlaway-" + System.Guid.NewGuid().ToString("N"));
            path = Path.Combine(dir, "save.json");
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }

        static SaveData Normalise(SaveData d) => SaveRules.Normalise(d, Config, LevelCount);

        SaveService<SaveData> Open() => new SaveService<SaveData>(path, Normalise);

        [Test]
        public void NoFile_NewGameWith3Hints()
        {
            SaveService<SaveData> service = Open();
            Assert.AreEqual(3, service.Data.hints);
            Assert.AreEqual(LevelCount, service.Data.cleared.Length);
            Assert.IsFalse(service.LoadedCorrupt);
        }

        [Test]
        public void RoundTrip_ClearedHintsSettingsLanguage_SurviveNewService()
        {
            SaveService<SaveData> first = Open();
            first.Data.cleared[0] = true;
            first.Data.cleared[1] = true;
            first.Data.hints = 7;
            first.Data.sound = false;
            first.Data.music = false;
            first.Data.haptics = false;
            first.Data.language = "ru";
            Assert.IsTrue(first.Save());

            SaveData loaded = Open().Data;
            Assert.IsTrue(loaded.cleared[0]);
            Assert.IsTrue(loaded.cleared[1]);
            Assert.IsFalse(loaded.cleared[2]);
            Assert.AreEqual(7, loaded.hints);
            Assert.IsFalse(loaded.sound);
            Assert.IsFalse(loaded.music);
            Assert.IsFalse(loaded.haptics);
            Assert.AreEqual("ru", loaded.language);
        }

        [Test]
        public void RoundTrip_ChosenStyle_Survives()
        {
            SaveService<SaveData> first = Open();
            first.Data.chosenStyle = "Sumie";
            Assert.IsTrue(first.Save());

            Assert.AreEqual("Sumie", Open().Data.chosenStyle);
        }

        [Test]
        public void V1FileWithoutChosenStyle_LoadsEmpty()
        {
            Directory.CreateDirectory(dir);
            File.WriteAllText(path, "{\"version\":1,\"hints\":4}");

            Assert.AreEqual("", Open().Data.chosenStyle);
        }

        [Test]
        public void CorruptFile_FallsBackToNewGame_MarksCorrupt_NextSaveRecovers()
        {
            Directory.CreateDirectory(dir);
            File.WriteAllText(path, "{not json");

            SaveService<SaveData> service = Open();
            Assert.IsTrue(service.LoadedCorrupt);
            Assert.AreEqual(3, service.Data.hints);

            Assert.IsTrue(service.Save());
            SaveService<SaveData> again = Open();
            Assert.IsFalse(again.LoadedCorrupt);
            Assert.AreEqual(3, again.Data.hints);
        }

        [Test]
        public void PartialJson_IsNormalised()
        {
            Directory.CreateDirectory(dir);
            File.WriteAllText(path, "{\"hints\":99}");

            SaveData data = Open().Data;
            Assert.AreEqual(10, data.hints);
            Assert.AreEqual(LevelCount, data.cleared.Length);
        }

        [Test]
        public void Save_LeavesNoTmpFile()
        {
            SaveService<SaveData> service = Open();
            Assert.IsTrue(service.Save());
            Assert.IsTrue(File.Exists(path));
            Assert.IsFalse(File.Exists(path + ".tmp"));
        }

        [Test]
        public void OnlyTmpFileLeft_LoadsIt()
        {
            Directory.CreateDirectory(dir);
            File.WriteAllText(path + ".tmp", "{\"hints\":7}");

            SaveService<SaveData> service = Open();
            Assert.AreEqual(7, service.Data.hints);
            Assert.IsFalse(service.LoadedCorrupt);
        }

        [Test]
        public void Save_OverExistingFile_RoundTrips()
        {
            SaveService<SaveData> service = Open();
            Assert.IsTrue(service.Save());
            service.Data.hints = 5;
            Assert.IsTrue(service.Save());

            Assert.AreEqual(5, Open().Data.hints);
            Assert.IsFalse(File.Exists(path + ".tmp"));
        }
    }
}
