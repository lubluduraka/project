using MistAndEcho.Evidence;
using MistAndEcho.Localization;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MistAndEcho.Tests.EditMode
{
    public sealed class Task36InventoryInspectEditModeTests
    {
        private const string Root = "Assets/_Game/";

        private static readonly string[] StoryItemPaths =
        {
            Root + "ScriptableObjects/Evidence/EV_ColdLighter.asset",
            Root + "ScriptableObjects/Evidence/EV_BurnedLetter_Part1.asset",
            Root + "ScriptableObjects/Evidence/EV_BurnedLetter_Part2.asset",
            Root + "ScriptableObjects/Evidence/EV_BurnedLetter_Combined.asset",
            Root + "ScriptableObjects/Evidence/EV_Photo_Ashwick_A.asset",
            Root + "ScriptableObjects/Evidence/EV_Photo_Ashwick_B.asset",
            Root + "ScriptableObjects/Evidence/EV_Photo_Ashwick_Full.asset",
            Root + "ScriptableObjects/Evidence/EV_Key_ShoreGate.asset",
            Root + "ScriptableObjects/Evidence/EV_Key_Attic.asset",
            Root + "ScriptableObjects/Evidence/EV_Key_TowerPath.asset",
            Root + "ScriptableObjects/Quests/EV_Farewell.asset",
            Root + "ScriptableObjects/Quests/EV_Photo_Lamp.asset"
        };

        [Test]
        public void AllStoryEvidenceItemsHaveInspectPrefabsAndLocalizedText()
        {
            var prevStrings = LocalizationService.ActiveStringTable;
            var prevTextures = LocalizationService.ActiveTextureTable;
            string prevLang = LocalizationService.CurrentLanguage;
            try
            {
                LocalizationService.RegisterTables(
                    AssetDatabase.LoadAssetAtPath<LocalizedStringTableSO>(Root + "ScriptableObjects/Localization/LocalizationStrings.asset"),
                    AssetDatabase.LoadAssetAtPath<LocalizedTextureTableSO>(Root + "ScriptableObjects/Localization/LocalizationTextures.asset"));

                foreach (string path in StoryItemPaths)
                {
                    EvidenceItemSO item = AssetDatabase.LoadAssetAtPath<EvidenceItemSO>(path);
                    Assert.IsNotNull(item, $"Missing EvidenceItemSO at '{path}'.");
                    Assert.IsNotNull(item.inspectPrefab, $"Missing inspectPrefab on '{item.itemId}'.");
                    Assert.IsNotNull(item.iconSprite, $"Missing iconSprite on '{item.itemId}'.");

                    foreach (string lang in new[] { "ru", "en" })
                    {
                        LocalizationService.SetLanguage(lang, false);
                        Assert.IsFalse(string.IsNullOrWhiteSpace(item.Title), $"Empty Title ({lang}) on '{item.itemId}'.");
                        Assert.IsFalse(string.IsNullOrWhiteSpace(item.Description), $"Empty Description ({lang}) on '{item.itemId}'.");
                        Assert.IsNotNull(item.Preview, $"Null Preview ({lang}) on '{item.itemId}'.");
                    }
                }
            }
            finally
            {
                LocalizationService.RegisterTables(prevStrings, prevTextures);
                LocalizationService.SetLanguage(prevLang, false);
            }
        }

        [Test]
        public void PhotoDescriptionsDoNotSpoilCipherDigitsInPlainText()
        {
            var prevStrings = LocalizationService.ActiveStringTable;
            var prevTextures = LocalizationService.ActiveTextureTable;
            string prevLang = LocalizationService.CurrentLanguage;
            try
            {
                LocalizationService.RegisterTables(
                    AssetDatabase.LoadAssetAtPath<LocalizedStringTableSO>(Root + "ScriptableObjects/Localization/LocalizationStrings.asset"),
                    AssetDatabase.LoadAssetAtPath<LocalizedTextureTableSO>(Root + "ScriptableObjects/Localization/LocalizationTextures.asset"));

                string[] photoIds = { "Photo_Ashwick_A", "Photo_Ashwick_B", "Photo_Ashwick_Full" };
                foreach (string id in photoIds)
                {
                    EvidenceItemSO item = AssetDatabase.LoadAssetAtPath<EvidenceItemSO>(
                        Root + "ScriptableObjects/Evidence/EV_" + id + ".asset");
                    Assert.IsNotNull(item);

                    StringAssert.DoesNotContain("4", item.description ?? string.Empty, $"Cached description leaks '4' on '{id}'.");
                    StringAssert.DoesNotContain("17", item.description ?? string.Empty, $"Cached description leaks '17' on '{id}'.");

                    foreach (string lang in new[] { "ru", "en" })
                    {
                        LocalizationService.SetLanguage(lang, false);
                        string desc = item.Description;
                        StringAssert.DoesNotContain("4", desc, $"Localized ({lang}) description leaks '4' on '{id}'.");
                        StringAssert.DoesNotContain("17", desc, $"Localized ({lang}) description leaks '17' on '{id}'.");
                    }
                }
            }
            finally
            {
                LocalizationService.RegisterTables(prevStrings, prevTextures);
                LocalizationService.SetLanguage(prevLang, false);
            }
        }

        [Test]
        public void PhotoBackTexturesExistAndDifferFromFront()
        {
            string[] photoIds = { "Photo_Ashwick_A", "Photo_Ashwick_B", "Photo_Ashwick_Full" };
            foreach (string id in photoIds)
            {
                EvidenceItemSO item = AssetDatabase.LoadAssetAtPath<EvidenceItemSO>(
                    Root + "ScriptableObjects/Evidence/EV_" + id + ".asset");
                Assert.IsNotNull(item);
                Assert.IsNotNull(item.inspectSprite, $"Missing front sprite on '{id}'.");
                Assert.IsNotNull(item.backInspectSprite, $"Missing back sprite on '{id}'.");
                Assert.AreNotSame(item.inspectSprite, item.backInspectSprite, $"Front and back sprites should differ on '{id}'.");
            }
        }

        [Test]
        public void EvidenceViewerPrefabHasInspectStageAndControlsWired()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/UI/PF_EvidenceViewerUI.prefab");
            Assert.IsNotNull(prefab);

            EvidenceViewerUI viewer = prefab.GetComponent<EvidenceViewerUI>();
            Assert.IsNotNull(viewer);
            Assert.IsNotNull(viewer.inspectStage);
            Assert.IsNotNull(viewer.inspectViewport);
            Assert.IsNotNull(viewer.inspectImage);
            Assert.IsNotNull(viewer.flipButton);
            Assert.IsNotNull(viewer.resetButton);
            Assert.IsNotNull(viewer.controlsHint);
            Assert.IsNotNull(viewer.sideBadge);
            Assert.IsNotNull(viewer.categoryBadge);
            Assert.IsNotNull(viewer.preview);
            Assert.IsNotNull(viewer.slotTemplate);
            Assert.IsFalse(viewer.preview.raycastTarget);
            Assert.IsTrue(viewer.inspectViewport.GetComponent<UnityEngine.UI.Graphic>().raycastTarget);
        }
    }
}
