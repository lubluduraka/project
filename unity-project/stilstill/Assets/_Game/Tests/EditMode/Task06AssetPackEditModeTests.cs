using System.Collections.Generic;
using MistAndEcho.Editor;
using NUnit.Framework;

namespace MistAndEcho.Tests.EditMode
{
    public sealed class Task06AssetPackEditModeTests
    {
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
