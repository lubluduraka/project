#if UNITY_EDITOR
using System.Collections.Generic;
using MistAndEcho.Audio;
using MistAndEcho.Localization;
using MistAndEcho.Puzzles;
using MistAndEcho.UI;
using NUnit.Framework;
using UnityEngine;

namespace MistAndEcho.Tests.EditMode
{
    public sealed class Review5PolishEditModeTests
    {
        private GameObject root;

        [SetUp]
        public void SetUp()
        {
            SettingsManager.ResetStaticState();
            SettingsManager.DeleteSavedPrefs();
            LocalizationService.Reset();
            root = new GameObject("Review5_EditRoot");
        }

        [TearDown]
        public void TearDown()
        {
            if (root != null)
                Object.DestroyImmediate(root);
            SettingsManager.ResetStaticState();
            SettingsManager.DeleteSavedPrefs();
            LocalizationService.Reset();
        }

        [Test]
        public void ResolutionByDimensions_ResolvesExactAndNearestWhenListOrderShifts()
        {
            var reorderedList = new List<Vector2Int>
            {
                new Vector2Int(2560, 1440),
                new Vector2Int(1920, 1080),
                new Vector2Int(1600, 900),
                new Vector2Int(1280, 720)
            };

            GameSettingsData settings = GameSettingsData.CreateDefault();
            settings.resolutionIndex = 0; // previously pointed somewhere else on another display
            settings.resolutionWidth = 1600;
            settings.resolutionHeight = 900;

            int resolved = SettingsManager.ResolveEffectiveResolutionIndex(settings, reorderedList);
            Assert.AreEqual(2, resolved, "Resolution matching by width x height must override stale index.");

            SettingsManager.ApplySettings(settings, saveToPrefs: true, applyGraphics: false);
            SettingsManager.ResetStaticState();
            SettingsManager.LoadAndApplyAll(applyGraphics: false);

            Assert.AreEqual(1600, SettingsManager.Current.resolutionWidth);
            Assert.AreEqual(900, SettingsManager.Current.resolutionHeight);

            settings.resolutionWidth = 1366;
            settings.resolutionHeight = 768;
            int nearest = SettingsManager.ResolveEffectiveResolutionIndex(settings, reorderedList);
            Assert.AreEqual(3, nearest, "Missing dimensions should fall back to nearest resolution (1280x720).");
        }

        [Test]
        public void CameraBobEnabled_DefaultsTruePersistsAndResets()
        {
            GameSettingsData defaults = GameSettingsData.CreateDefault();
            Assert.IsTrue(defaults.cameraBobEnabled);
            Assert.IsTrue(SettingsManager.Current.cameraBobEnabled);

            GameSettingsData custom = defaults;
            custom.cameraBobEnabled = false;
            SettingsManager.ApplySettings(custom, saveToPrefs: true, applyGraphics: false);

            SettingsManager.ResetStaticState();
            SettingsManager.LoadAndApplyAll(applyGraphics: false);
            Assert.IsFalse(SettingsManager.Current.cameraBobEnabled);

            GameSettingsData reset = SettingsManager.ResetToDefaults(saveToPrefs: true, applyGraphics: false);
            Assert.IsTrue(reset.cameraBobEnabled);
        }

        [Test]
        public void KeyLockInteractable_AndCipherBox_MaintainConsistentState()
        {
            CipherBoxPuzzle box = root.AddComponent<CipherBoxPuzzle>();
            box.targetCode = "0417";
            Assert.IsTrue(box.CanInteract());
            Assert.IsFalse(box.TrySubmitCode("0000"));
            Assert.IsTrue(box.TrySubmitCode("0417"));
            Assert.IsFalse(box.CanInteract());

            KeyLockInteractable keyLock = root.AddComponent<KeyLockInteractable>();
            Assert.IsTrue(keyLock.CanInteract());
            Assert.AreEqual("Открыть (нужен ключ)", keyLock.GetPromptText());
        }
    }
}
#endif
