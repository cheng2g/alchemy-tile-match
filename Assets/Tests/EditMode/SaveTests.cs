using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace AlchemyTileMatch.Tests
{
    public sealed class SaveTests
    {
        [Test]
        public void Serializer_RejectsEmptyAndBrokenJson()
        {
            Assert.IsFalse(SaveSerializer.TryFromJson("", out _, out _));
            Assert.IsFalse(SaveSerializer.TryFromJson("{ not json", out _, out string error));
            Assert.IsNotEmpty(error);
        }

        [Test]
        public void Serializer_UpgradesSaveWithoutVersion()
        {
            Assert.IsTrue(SaveSerializer.TryFromJson("{\"gold\":40}", out SaveData data, out _));
            Assert.AreEqual(SaveData.CurrentVersion, data.saveVersion);
            Assert.AreEqual(40, data.gold);
        }

        [Test]
        public void Serializer_RejectsNewerVersion()
        {
            string json = "{\"saveVersion\":" + (SaveData.CurrentVersion + 1) + "}";
            Assert.IsFalse(SaveSerializer.TryFromJson(json, out SaveData data, out string error));
            Assert.IsNull(data);
            StringAssert.Contains("mới hơn", error);
        }

        [Test]
        public void Service_AutoSavesOnChange_AndReloads()
        {
            var catalog = new FakeCatalog();
            var storage = new MemorySaveStorage();
            var service = new SaveService(storage, catalog);
            service.Progress.AddGold(300);
            service.Progress.CompleteLevel(1);

            Assert.AreEqual(2, storage.WriteCount);
            var reloaded = new SaveService(storage, catalog);
            Assert.AreEqual(300, reloaded.Progress.Gold);
            Assert.AreEqual(2, reloaded.Progress.CurrentLevel);
        }

        [Test]
        public void Service_FallsBackToBackup_WhenMainIsBroken()
        {
            var catalog = new FakeCatalog();
            var storage = new MemorySaveStorage();
            var service = new SaveService(storage, catalog);
            service.Progress.AddGold(10);   // lần ghi 1
            service.Progress.AddGold(5);    // lần ghi 2, lần 1 thành bản sao lưu
            storage.MainJson = "{ broken";

            LogAssert.Expect(LogType.Error, new Regex("Save chính bị hỏng"));
            LogAssert.Expect(LogType.Warning, new Regex("bản sao lưu"));
            var reloaded = new SaveService(storage, catalog);

            Assert.AreEqual(10, reloaded.Progress.Gold);
            Assert.AreEqual("{ broken", storage.BrokenJson);
        }

        [Test]
        public void Service_ResetToNewGame_ClearsProgress()
        {
            var catalog = new FakeCatalog { StartingGold = 7 };
            var storage = new MemorySaveStorage();
            var service = new SaveService(storage, catalog);
            service.Progress.AddGold(100);
            service.Progress.CompleteLevel(1);

            service.ResetToNewGame();
            Assert.AreEqual(7, service.Progress.Gold);
            Assert.AreEqual(1, service.Progress.CurrentLevel);
        }

        [Test]
        public void Service_WithWritingDisabled_DoesNotWrite()
        {
            var storage = new MemorySaveStorage();
            var service = new SaveService(storage, new FakeCatalog(), writingEnabled: false);
            service.Progress.AddGold(10);
            Assert.AreEqual(0, storage.WriteCount);
        }

        [Test]
        public void FileStorage_WritesKeepsBackupAndDeletes()
        {
            string directory = Path.Combine(Path.GetTempPath(), "atm_save_test_" + System.Guid.NewGuid().ToString("N"));
            try
            {
                var storage = new FileSaveStorage(directory);
                Assert.IsFalse(storage.TryRead(out _));

                storage.Write("first");
                storage.Write("second");
                Assert.IsTrue(storage.TryRead(out string main));
                Assert.IsTrue(storage.TryReadBackup(out string backup));
                Assert.AreEqual("second", main);
                Assert.AreEqual("first", backup);

                storage.Delete();
                Assert.IsFalse(storage.TryRead(out _));
                Assert.IsFalse(storage.TryReadBackup(out _));
            }
            finally
            {
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
            }
        }
    }
}
