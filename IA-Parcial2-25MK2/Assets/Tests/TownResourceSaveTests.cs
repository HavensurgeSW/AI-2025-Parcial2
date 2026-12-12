using System;
using System.IO;
using IA_Library_MK2.ECS;
using NUnit.Framework;

namespace IA_Library_MK2.Tests
{
    public class TownResourceSaveTests
    {
        [Test]
        public void TownResources_SaveAndLoad_PreservesValues()
        {
            string filePath = Path.Combine(
                Path.GetTempPath(),
                "town-resources-" + Guid.NewGuid().ToString("N") + ".json");

            try
            {
                SaveSystem.SaveTownResources(
                    filePath,
                    new SaveSystem.TownResourceSaveData(123, 456, 789));

                SaveSystem.TownResourceSaveData loaded =
                    SaveSystem.LoadTownResources(filePath);

                Assert.That(loaded, Is.Not.Null);
                Assert.That(loaded.Gold, Is.EqualTo(123));
                Assert.That(loaded.Wood, Is.EqualTo(456));
                Assert.That(loaded.Food, Is.EqualTo(789));
            }
            finally
            {
                if (File.Exists(filePath))
                    File.Delete(filePath);
            }
        }
    }
}