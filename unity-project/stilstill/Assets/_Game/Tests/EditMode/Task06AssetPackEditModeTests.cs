using System.Collections.Generic;
using MistAndEcho.Editor;
using NUnit.Framework;
using System.Linq;
using MistAndEcho.Localization;
using UnityEngine;
using UnityEditor;

namespace MistAndEcho.Tests.EditMode
{
    public sealed class Task06AssetPackEditModeTests
    {
        const string Root = "Assets/_Game/";

        [TestCase("Scarecrow", 2.45f, 2.65f)]
        [TestCase("LighthouseTower", 20f, 22f)]
        [TestCase("Pier", 1.65f, 2.2f)]
        [TestCase("ColdLighter", .05f, .08f)]
        [TestCase("RustyKey", .10f, .12f)]
        [TestCase("RustyKey_Attic", .10f, .12f)]
        [TestCase("Fisherman", 1.68f, 1.9f)]
        [TestCase("Neighbour", 1.68f, 1.9f)]
        [TestCase("Keeper", 1.68f, 1.9f)]
        public void StoryPropHasExpectedHeightAndUV(string name, float min, float max)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + $"Prefabs/Props/PF_{name}.prefab");
            var instance = Object.Instantiate(prefab);
            try
            {
                var renderers = instance.GetComponentsInChildren<MeshRenderer>();
                var bounds = renderers[0].bounds;
                foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
                if (name == "ColdLighter")
                    Assert.IsTrue(renderers.Any(r => r.name == "HingedLid"));
                Assert.That(bounds.size.y, Is.InRange(min, max));
                Assert.That(bounds.min.y, Is.InRange(-.01f, .01f));
                Assert.IsTrue(instance.GetComponentInChildren<MeshFilter>().sharedMesh
                    .HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0));
                if (name == "Scarecrow")
                    Assert.IsNotNull(instance.transform.Find("CrowPerch"));
            }
            finally { Object.DestroyImmediate(instance); }
        }

        [TestCase(1)]
        [TestCase(2)]
        public void LetterUsesLocalizedPaperAfterRebuild(int part)
        {
            var oldLanguage = LocalizationService.CurrentLanguage;
            var oldStrings = LocalizationService.ActiveStringTable;
            var oldTextures = LocalizationService.ActiveTextureTable;
            var table = AssetDatabase.LoadAssetAtPath<LocalizedTextureTableSO>(
                Root + "ScriptableObjects/Localization/LocalizationTextures.asset");
            var instance = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
                Root + $"Prefabs/Props/PF_BurnedLetter_Part{part}.prefab"));
            try
            {
                LocalizationService.RegisterTables(oldStrings, table);
                var binding = instance.GetComponentInChildren<LocalizedRendererTexture>();
                var renderer = (Renderer)new SerializedObject(binding).FindProperty("targetRenderer").objectReferenceValue;
                var block = new MaterialPropertyBlock();
                Texture Read(string language)
                {
                    LocalizationService.SetLanguage(language, false);
                    binding.Refresh();
                    renderer.GetPropertyBlock(block, 0);
                    var texture = block.GetTexture("_BaseMap");
                    Assert.IsNotNull(texture);
                    Assert.AreSame(LocalizationService.GetTexture("tex.burned_letter.full"), texture);
                    return texture;
                }
                Assert.AreNotSame(Read("ru"), Read("en"));
            }
            finally
            {
                Object.DestroyImmediate(instance);
                LocalizationService.RegisterTables(oldStrings, oldTextures);
                LocalizationService.SetLanguage(oldLanguage, false);
            }
        }

        [Test]
        public void RyeKeepsGameplayComponentsAndHumanoidBaseMotions()
        {
            var player = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/Player/Player.prefab");
            Assert.IsNotNull(player.GetComponent<CharacterController>());
            Assert.IsNotNull(player.GetComponent<MistAndEcho.Player.ThirdPersonMover>());
            Assert.IsNotNull(player.GetComponent<MistAndEcho.Interaction.InteractionSensor>());
            Assert.IsNotNull(player.GetComponent<MistAndEcho.Evidence.EvidenceInventory>());
            var bridge = player.GetComponent<MistAndEcho.PlayerVisuals.PlayerAnimationBridge>();
            var rig = player.GetComponentInChildren<Animator>();
            Assert.AreSame(rig, new SerializedObject(bridge).FindProperty("animator").objectReferenceValue);
            Assert.IsTrue(rig.avatar.isValid && rig.avatar.isHuman);
            Assert.IsFalse(rig.applyRootMotion);
            var ac = rig.runtimeAnimatorController as UnityEditor.Animations.AnimatorController;
            Assert.IsNotNull(ac);
            Assert.IsTrue(ac.layers[0].iKPass, "Base layer IK Pass must be enabled for head Look-At.");
            var clips = rig.runtimeAnimatorController.animationClips.ToDictionary(c => c.name.Split('|').Last());
            var loopingClips = new HashSet<string> { "Idle", "Walk", "Run", "Inspect", "TurnLeft", "TurnRight" };
            foreach (var name in new[]
                     {
                         "Idle", "Walk", "Run",
                         "Interact", "PickupLow", "PickupMid", "ReadNote", "TalkListen", "UnlockDoor", "OperatePuzzle",
                         "Inspect", "MemoryFlash", "TurnLeft", "TurnRight", "WakeUpShore"
                     })
            {
                Assert.IsTrue(clips.ContainsKey(name), $"Missing Rye clip '{name}'.");
                Assert.IsTrue(clips[name].humanMotion, name);
                Assert.AreEqual(loopingClips.Contains(name), clips[name].isLooping, name);
            }
        }

        [Test]
        public void PaletteModelImporter_ResolvesArtBibleAndExternalMaterialNames()
        {
            Assert.AreEqual(PaletteModelImporter.MatGlassMist, PaletteModelImporter.ResolvePaletteMaterialPath("M_GlassMist"));
            Assert.AreEqual(PaletteModelImporter.MatAccentWarm, PaletteModelImporter.ResolvePaletteMaterialPath("Lantern_Flame"));
            Assert.AreEqual(PaletteModelImporter.MatAccentMemory, PaletteModelImporter.ResolvePaletteMaterialPath("M_AccentMemory_Emissive"));
            Assert.AreEqual(PaletteModelImporter.MatFoliageDry, PaletteModelImporter.ResolvePaletteMaterialPath("Grass_Leaf_01"));
            Assert.AreEqual(PaletteModelImporter.MatGroundMuted, PaletteModelImporter.ResolvePaletteMaterialPath("Coastal_Rock_Mat"));
            Assert.AreEqual(PaletteModelImporter.MatHeroPrimary, PaletteModelImporter.ResolvePaletteMaterialPath("M_HeroPrimary"));
            Assert.AreEqual(PaletteModelImporter.MatHeroSecondary, PaletteModelImporter.ResolvePaletteMaterialPath("Scarf_Pale"));
            Assert.AreEqual(PaletteModelImporter.MatAccentWarm, PaletteModelImporter.ResolvePaletteMaterialPath("Lantern_Light"));
            Assert.AreEqual(PaletteModelImporter.MatShadowCool, PaletteModelImporter.ResolvePaletteMaterialPath("Charred_Iron"));
            Assert.AreEqual(PaletteModelImporter.MatTimberDark, PaletteModelImporter.ResolvePaletteMaterialPath("Old_Wood_Plank"));

            // Edge cases: empty / generic material names fall back cleanly without null
            Assert.AreEqual(PaletteModelImporter.MatFoliageDry,
                PaletteModelImporter.ResolvePaletteMaterialPath("Material.001", "Assets/_Game/Art/Models/Environment/SM_GrassTuft_A.fbx"));
            Assert.AreEqual(PaletteModelImporter.MatGroundMuted,
                PaletteModelImporter.ResolvePaletteMaterialPath("", "Assets/_Game/Art/Models/Environment/SM_Rock_A.fbx"));
            Assert.AreEqual(PaletteModelImporter.MatTimberDark,
                PaletteModelImporter.ResolvePaletteMaterialPath(null, "Assets/_Game/Art/Models/Environment/SM_Unknown.fbx"));
        }

        [Test]
        public void CuratedAssetPack_PassesFullArtBibleAndCompactBudgetValidation()
        {
            string report = AssetPackBuilder.ValidateAssetPack(out List<string> errors);
            Assert.IsEmpty(errors, "TASK-06 Asset Pack validation errors:\n" + string.Join("\n", errors) + "\n\n" + report);
        }
    }
}
