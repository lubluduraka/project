using MistAndEcho.Evidence;
using MistAndEcho.Localization;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MistAndEcho.Tests.EditMode
{
    public sealed class Task07EvidenceEditModeTests
    {
        const string Root = "Assets/_Game/";
        EvidenceInventory inventory;
        GameObject player;

        static EvidenceItemSO Item(string id) =>
            AssetDatabase.LoadAssetAtPath<EvidenceItemSO>(Root + "ScriptableObjects/Evidence/EV_" + id + ".asset");

        [SetUp]
        public void SetUp()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/Player/Player.prefab");
            var template = prefab.GetComponent<EvidenceInventory>();
            Assert.IsNotNull(template);
            player = new GameObject("Pocket");
            inventory = player.AddComponent<EvidenceInventory>();
            inventory.catalog = template.catalog;
        }

        [TearDown]
        public void CleanUp() => Object.DestroyImmediate(player);

        [TestCase("BurnedLetter_Part1", "BurnedLetter_Part2", "BurnedLetter_Combined")]
        [TestCase("BurnedLetter_Part2", "BurnedLetter_Part1", "BurnedLetter_Combined")]
        [TestCase("Photo_Ashwick_A", "Photo_Ashwick_B", "Photo_Ashwick_Full")]
        [TestCase("Photo_Ashwick_B", "Photo_Ashwick_A", "Photo_Ashwick_Full")]
        public void CombinesOnceAndRestoresWithoutReplay(string a, string b, string whole)
        {
            int combinations = 0;
            inventory.ItemCombined += (first, second, result) =>
            {
                Assert.AreEqual(Item(whole), result);
                combinations++;
            };
            Assert.IsTrue(inventory.AddItem(Item(a)));
            Assert.IsTrue(inventory.HasItem(a));
            Assert.IsFalse(inventory.AddItem(Item(a)));
            Assert.IsTrue(inventory.AddItem(Item(b)));
            Assert.IsFalse(inventory.AddItem(Item(a)));
            CollectionAssert.AreEqual(new[] { whole }, inventory.ExportIds());
            var ids = inventory.ExportIds();
            Assert.IsTrue(inventory.RemoveItem(Item(whole)));
            Assert.IsTrue(inventory.ImportIds(ids));
            Assert.IsTrue(inventory.ImportIds(new[] { a, b, whole }));
            Assert.IsFalse(inventory.ImportIds(new[] { a, "missing" }));
            CollectionAssert.AreEqual(ids, inventory.ExportIds());
            Assert.AreEqual(1, combinations);
        }

        [Test]
        public void TranslatesLetterAndPreview()
        {
            var strings = LocalizationService.ActiveStringTable;
            var textures = LocalizationService.ActiveTextureTable;
            string language = LocalizationService.CurrentLanguage;
            const string folder = Root + "ScriptableObjects/Localization/";
            try
            {
                LocalizationService.RegisterTables(
                    AssetDatabase.LoadAssetAtPath<LocalizedStringTableSO>(folder + "LocalizationStrings.asset"),
                    AssetDatabase.LoadAssetAtPath<LocalizedTextureTableSO>(folder + "LocalizationTextures.asset"));
                var letter = Item("BurnedLetter_Combined");
                LocalizationService.SetLanguage("ru", false);
                StringAssert.Contains("Сынок", letter.Description);
                StringAssert.Contains("маяке", letter.Description);
                StringAssert.Contains("Full_ru", letter.Preview.name);
                LocalizationService.SetLanguage("en", false);
                StringAssert.Contains("lighthouse", letter.Description);
                StringAssert.Contains("Full_en", letter.Preview.name);
            }
            finally
            {
                LocalizationService.RegisterTables(strings, textures);
                LocalizationService.SetLanguage(language, false);
            }
        }
    }
}