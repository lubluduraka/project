#if UNITY_EDITOR
using MistAndEcho.Localization;
using MistAndEcho.Puzzles;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MistAndEcho.Tests.EditMode
{
    public sealed class Task19MemoryPastLayerEditModeTests
    {
        private const string ExamplePrefabPath = "Assets/_Game/Prefabs/Expansion/Memory/PF_MemoryPastBoardsExample.prefab";

        private GameObject testRoot;
        private AudioClip testClip;
        private LocalizedStringTableSO tempTable;
        private LocalizedStringTableSO originalTable;
        private LocalizedTextureTableSO originalTextureTable;
        private string originalLanguage;

        [SetUp]
        public void SetUp()
        {
            originalTable = LocalizationService.ActiveStringTable;
            originalTextureTable = LocalizationService.ActiveTextureTable;
            originalLanguage = LocalizationService.CurrentLanguage;
            testRoot = new GameObject("Task19_EditModeRoot");
        }

        [TearDown]
        public void TearDown()
        {
            LocalizationService.RegisterTables(originalTable, originalTextureTable);
            LocalizationService.SetLanguage(originalLanguage, savePreference: false);
            if (testRoot != null)
                Object.DestroyImmediate(testRoot);
            if (testClip != null)
                Object.DestroyImmediate(testClip);
            if (tempTable != null)
                Object.DestroyImmediate(tempTable);
        }

        [Test]
        public void PrefabExampleHasDisabledPastBoardsNoCollidersAndValidWiring()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ExamplePrefabPath);
            Assert.IsNotNull(prefab, $"Prefab not found at '{ExamplePrefabPath}'.");

            MemoryAnchor anchor = prefab.GetComponent<MemoryAnchor>();
            MemoryPastLayer layer = prefab.GetComponent<MemoryPastLayer>();
            Assert.IsNotNull(anchor);
            Assert.IsNotNull(layer);
            Assert.AreEqual(MemoryAnchorMode.Local, anchor.mode);
            Assert.AreSame(anchor, layer.anchor);

            Assert.IsNotNull(layer.pastObjects);
            Assert.AreEqual(1, layer.pastObjects.Length);
            GameObject pastBoards = layer.pastObjects[0];
            Assert.IsNotNull(pastBoards);
            Assert.AreEqual("PastBoards", pastBoards.name);
            Assert.IsFalse(pastBoards.activeSelf, "PastBoards must start inactive in the prefab.");
            Assert.AreEqual(0, pastBoards.GetComponentsInChildren<Collider>(true).Length,
                "Ghost PastBoards must contain zero colliders.");

            Assert.IsNotNull(layer.presentObjectsToHide);
            Assert.AreEqual(1, layer.presentObjectsToHide.Length);
            GameObject presentReeds = layer.presentObjectsToHide[0];
            Assert.IsNotNull(presentReeds);
            Assert.AreEqual("PresentReeds", presentReeds.name);
            Assert.IsTrue(presentReeds.activeSelf, "PresentReeds must start active.");

            Assert.IsNotNull(layer.soundSourcePoint);
            Assert.IsNotNull(layer.soundBeaconVisual);
            Assert.IsFalse(layer.soundBeaconVisual.activeSelf);
            Assert.IsNotNull(layer.soundBeaconLight);
            Assert.IsFalse(layer.soundBeaconLight.enabled);
            Assert.IsNotNull(layer.localSoundClip);
            Assert.IsFalse(string.IsNullOrWhiteSpace(layer.soundCaptionKey));
            Assert.IsFalse(string.IsNullOrWhiteSpace(layer.soundCaptionFallbackRu));
            Assert.IsFalse(string.IsNullOrWhiteSpace(layer.soundCaptionFallbackEn));
        }

        [Test]
        public void SoundCaptionResolvesFromLocalizationTableAndFallsBackPerLanguage()
        {
            LocalizationService.RegisterTables(null, originalTextureTable);

            MemoryAnchor anchor = testRoot.AddComponent<MemoryAnchor>();
            anchor.whisperText = "Базовый шёпот";
            MemoryPastLayer layer = testRoot.AddComponent<MemoryPastLayer>();
            layer.anchor = anchor;
            layer.soundCaptionKey = "echo.test.boards";
            layer.soundCaptionFallbackRu = "[Скрип старых досок]";
            layer.soundCaptionFallbackEn = "[Creak of old boards]";
            layer.BindAnchor();

            LocalizationService.SetLanguage(LocalizationService.DefaultLanguage, savePreference: false);
            Assert.AreEqual("[Скрип старых досок]", layer.ResolvedSoundCaption);
            Assert.AreEqual("Базовый шёпот\n[Скрип старых досок]", anchor.Whisper);

            LocalizationService.SetLanguage(LocalizationService.EnglishLanguage, savePreference: false);
            Assert.AreEqual("[Creak of old boards]", layer.ResolvedSoundCaption);
            Assert.AreEqual("Базовый шёпот\n[Creak of old boards]", anchor.Whisper);

            tempTable = ScriptableObject.CreateInstance<LocalizedStringTableSO>();
            tempTable.SetEntry("echo.test.boards", LocalizationService.DefaultLanguage, "[Таблица RU]");
            tempTable.SetEntry("echo.test.boards", LocalizationService.EnglishLanguage, "[Table EN]");
            LocalizationService.RegisterTables(tempTable, originalTextureTable);

            Assert.AreEqual("[Table EN]", layer.ResolvedSoundCaption);
            LocalizationService.SetLanguage(LocalizationService.DefaultLanguage, savePreference: false);
            Assert.AreEqual("[Таблица RU]", layer.ResolvedSoundCaption);

            layer.enabled = false;
            Assert.AreEqual("Базовый шёпот", anchor.Whisper);
        }

        [Test]
        public void SuppressesDefaultAudioOnlyWhenEnabledWithLocalSound()
        {
            testClip = AudioClip.Create("TestLocalClip", 4410, 1, 44100, false);

            MemoryAnchor anchor = testRoot.AddComponent<MemoryAnchor>();
            MemoryPastLayer layer = testRoot.AddComponent<MemoryPastLayer>();
            layer.enabled = false;
            layer.anchor = anchor;
            layer.playLocalSound = true;
            layer.localSoundClip = testClip;

            Assert.IsFalse(anchor.SuppressDefaultEchoAudio);

            layer.enabled = true;
            layer.BindAnchor();
            Assert.IsTrue(anchor.SuppressDefaultEchoAudio);

            layer.playLocalSound = false;
            layer.BindAnchor();
            Assert.IsFalse(anchor.SuppressDefaultEchoAudio);

            layer.playLocalSound = true;
            layer.BindAnchor();
            Assert.IsTrue(anchor.SuppressDefaultEchoAudio);

            layer.enabled = false;
            Assert.IsFalse(anchor.SuppressDefaultEchoAudio);
        }

        [Test]
        public void PreviewPast_RestoresBeaconScaleIntensityMaterialAndLeavesNoSaveableHelpers()
        {
            GameObject pastGo = new GameObject("PastPlank");
            pastGo.transform.SetParent(testRoot.transform, false);
            var mf = pastGo.AddComponent<MeshFilter>();
            mf.sharedMesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            var mr = pastGo.AddComponent<MeshRenderer>();
            Material oakMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/Materials/M_RyeOak.mat");
            Assert.IsNotNull(oakMat);
            mr.sharedMaterial = oakMat;
            var overrides = new MaterialPropertyBlock();
            overrides.SetColor("_EmissionColor", Color.cyan);
            mr.SetPropertyBlock(overrides);
            pastGo.SetActive(false);

            GameObject beaconGo = new GameObject("Beacon");
            beaconGo.transform.SetParent(testRoot.transform, false);
            beaconGo.transform.localScale = new Vector3(0.25f, 0.25f, 0.25f);
            beaconGo.SetActive(false);

            GameObject lightGo = new GameObject("BeaconLight");
            lightGo.transform.SetParent(testRoot.transform, false);
            Light light = lightGo.AddComponent<Light>();
            light.color = Color.red;
            light.intensity = 2.25f;
            light.enabled = false;

            MemoryAnchor anchor = testRoot.AddComponent<MemoryAnchor>();
            MemoryPastLayer layer = testRoot.AddComponent<MemoryPastLayer>();
            layer.anchor = anchor;
            layer.pastObjects = new[] { pastGo };
            layer.soundBeaconVisual = beaconGo;
            layer.soundBeaconLight = light;
            layer.applyGhostHighlight = true;
            layer.playLocalSound = false;

            for (int i = 0; i < 3; i++)
            {
                layer.PreviewPast();
                Assert.IsTrue(layer.IsShowingPast);
                Assert.IsTrue(pastGo.activeSelf);
                Assert.IsTrue(beaconGo.activeSelf);
                Assert.IsTrue(light.enabled);
                Assert.AreNotSame(oakMat, mr.sharedMaterial, "Non-emissive material should receive runtime emissive ghost variant.");
                Assert.IsTrue(mr.sharedMaterial.IsKeywordEnabled("_EMISSION"));

                layer.RestoreAll();
                Assert.IsFalse(layer.IsShowingPast);
                Assert.IsFalse(pastGo.activeSelf);
                Assert.IsFalse(beaconGo.activeSelf);
                Assert.IsFalse(light.enabled);
                Assert.AreEqual(new Vector3(0.25f, 0.25f, 0.25f), beaconGo.transform.localScale);
                Assert.AreEqual(2.25f, light.intensity, 0.001f);
                Assert.AreEqual(Color.red, light.color);
                Assert.AreSame(oakMat, mr.sharedMaterial, "Original sharedMaterial must be restored cleanly.");
                mr.GetPropertyBlock(overrides);
                Assert.AreEqual(Color.cyan, overrides.GetColor("_EmissionColor"));
            }
        }
    }
}
#endif
