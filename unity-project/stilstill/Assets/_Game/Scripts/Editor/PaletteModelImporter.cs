using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MistAndEcho.Editor
{
    /// <summary>
    /// Automatically enforces TASK-06 / 02_Art_Bible rules on every 3D model imported into
    /// Assets/_Game/Art/Models/:
    /// - Strips embedded Blender/store cameras, lights, and unused blendshapes.
    /// - Maps every material slot to canonical URP palette materials in Assets/_Game/Art/Materials/.
    /// - Configures Characters/* models as Humanoid rigs (Mixamo-compatible) and static props as AnimationType.None.
    /// </summary>
    public sealed class PaletteModelImporter : AssetPostprocessor
    {
        const string Closeups = "Assets/_Game/Art/Prologue/";
        public const string ModelsRoot = "Assets/_Game/Art/Models/";
        public const string CharactersRoot = "Assets/_Game/Art/Models/Characters/";
        public const string MaterialsRoot = "Assets/_Game/Art/Materials/";

        public const string MatTimberDark = MaterialsRoot + "M_TimberDark.mat";
        public const string MatGroundMuted = MaterialsRoot + "M_GroundMuted.mat";
        public const string MatFoliageDry = MaterialsRoot + "M_FoliageDry.mat";
        public const string MatShadowCool = MaterialsRoot + "M_ShadowCool.mat";
        public const string MatHeroPrimary = MaterialsRoot + "M_HeroPrimary.mat";
        public const string MatHeroSecondary = MaterialsRoot + "M_HeroSecondary.mat";
        public const string MatAccentWarm = MaterialsRoot + "M_AccentWarm_Emissive.mat";
        public const string MatAccentMemory = MaterialsRoot + "M_AccentMemory_Emissive.mat";
        public const string MatGlassMist = MaterialsRoot + "M_GlassMist.mat";
        public const string MatBurnedLetterPaper = MaterialsRoot + "M_BurnedLetter_Paper.mat";

        public override uint GetVersion() => 1;

        private bool IsManagedModel =>
            !string.IsNullOrEmpty(assetPath) &&
            (assetPath.StartsWith(ModelsRoot, StringComparison.OrdinalIgnoreCase) || assetPath.StartsWith(Closeups, StringComparison.OrdinalIgnoreCase));

        private bool IsCharacterModel =>
            !string.IsNullOrEmpty(assetPath) &&
            assetPath.Replace('\\', '/').StartsWith(CharactersRoot, StringComparison.OrdinalIgnoreCase);

        private void OnPreprocessModel()
        {
            if (!IsManagedModel)
                return;

            var importer = assetImporter as ModelImporter;
            if (importer == null)
                return;

            importer.importCameras = false;
            importer.importLights = false;
            importer.importVisibility = false;
            importer.importBlendShapes = assetPath == CharactersRoot + "SK_Rye_Base.fbx";
            // The prologue poses and straw wind need CPU access. Preserve exact strand IDs in UV2.
            bool wind = assetPath == ModelsRoot + "Environment/SM_Scarecrow.fbx";
            importer.isReadable = wind || assetPath is Closeups + "Characters/SM_Rye_PrintGrip.obj"
                or Closeups + "Characters/SM_Rye_Striker.obj" or ModelsRoot + "Props/SM_Fisherman.fbx";
            importer.meshCompression = (wind || IsCharacterModel) ? ModelImporterMeshCompression.Off : ModelImporterMeshCompression.Medium;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.materialLocation = ModelImporterMaterialLocation.InPrefab;

            // Wavefront grip sculpts have no skeleton or clips. Asking for a humanoid
            // avatar on these meshes reports a missing Hips bone on every clean import.
            if (IsCharacterModel && !assetPath.EndsWith(".obj", StringComparison.OrdinalIgnoreCase))
            {
                importer.animationType = ModelImporterAnimationType.Human;
                importer.importAnimation = true;
                importer.animationCompression = ModelImporterAnimationCompression.Optimal;
            }
            else
            {
                importer.animationType = ModelImporterAnimationType.None;
                importer.importAnimation = false;
            }
        }

        private void OnPostprocessModel(GameObject root)
        {
            if (!IsManagedModel || root == null)
                return;

            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                Material[] mats = renderer.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    Material src = mats[i];
                    string srcPath = src != null ? AssetDatabase.GetAssetPath(src) : string.Empty;
                    if (src != null && srcPath.StartsWith(MaterialsRoot, StringComparison.OrdinalIgnoreCase))
                        continue;

                    string slotName = src != null ? src.name : string.Empty;
                    string targetPath = ResolvePaletteMaterialPath(slotName, assetPath);
                    Material target = AssetDatabase.LoadAssetAtPath<Material>(targetPath);
                    if (target == null && !string.Equals(targetPath, MatTimberDark, StringComparison.OrdinalIgnoreCase))
                        target = AssetDatabase.LoadAssetAtPath<Material>(MatTimberDark);

                    if (target != null)
                    {
                        mats[i] = target;
                        changed = true;
                    }
                }

                if (changed)
                    renderer.sharedMaterials = mats;
            }
        }

        /// <summary>
        /// Resolves any Blender or third-party free asset material slot name to a canonical
        /// Art Bible URP material path in Assets/_Game/Art/Materials/.
        /// </summary>
        public static string ResolvePaletteMaterialPath(string materialName, string modelAssetPath = "")
        {
            string lower = (materialName ?? string.Empty).Trim().ToLowerInvariant();
            string pathLower = (modelAssetPath ?? string.Empty).Replace('\\', '/').ToLowerInvariant();

            // Preserve the character artist's named material slots on reimport.
            if (lower.StartsWith("m_rye", StringComparison.Ordinal) &&
                !materialName.Contains("/") && !materialName.Contains("\\"))
                return MaterialsRoot + materialName + ".mat";

            // 1. Exact / canonical Art Bible prefixes
            if (lower.Contains("glass") || lower.Contains("globe") || lower.Contains("window"))
                return MatGlassMist;

            if (lower.Contains("accentwarm") || lower.Contains("accent_warm") ||
                lower.Contains("flame") || lower.Contains("fire") ||
                lower.Contains("ember") || lower.Contains("warm") ||
                lower.Contains("glow") || lower.Contains("lamp") ||
                lower.Contains("lantern_light"))
                return MatAccentWarm;

            if (lower.Contains("accentmemory") || lower.Contains("accent_memory") ||
                lower.Contains("memory") || lower.Contains("echo") ||
                lower.Contains("teal") || lower.Contains("cyan"))
                return MatAccentMemory;

            if (lower.Contains("herosecondary") || lower.Contains("hero_secondary") ||
                lower.Contains("scarf") || lower.Contains("collar") ||
                lower.Contains("ceramic") || lower.Contains("insulator") ||
                lower.Contains("dial") || lower.Contains("white") || lower.Contains("pale"))
                return MatHeroSecondary;

            if (lower.Contains("heroprimary") || lower.Contains("hero_primary") ||
                lower.Contains("coat") || lower.Contains("cloak") ||
                lower.Contains("hair") || lower.Contains("crow") || lower.Contains("raven"))
                return MatHeroPrimary;

            if (lower.Contains("foliage") || lower.Contains("grass") ||
                lower.Contains("leaf") || lower.Contains("leaves") ||
                lower.Contains("moss") || lower.Contains("bush") || lower.Contains("reed"))
                return MatFoliageDry;

            if (lower.Contains("ground") || lower.Contains("rock") ||
                lower.Contains("stone") || lower.Contains("cliff") ||
                lower.Contains("dirt") || lower.Contains("sand") ||
                lower.Contains("chimney") || lower.Contains("brick"))
                return MatGroundMuted;

            if ((lower.Contains("burnedletter") || lower.Contains("letter_paper") || lower.Contains("parchment")) &&
                !lower.Contains("charred") && !lower.Contains("edge"))
                return MatBurnedLetterPaper;

            if (lower.Contains("shadow") || lower.Contains("iron") ||
                lower.Contains("metal") || lower.Contains("steel") ||
                lower.Contains("charred") || lower.Contains("burn") ||
                lower.Contains("ash") || lower.Contains("boot"))
                return MatShadowCool;

            if (lower.Contains("timber") || lower.Contains("wood") ||
                lower.Contains("plank") || lower.Contains("bark") ||
                lower.Contains("fence") || lower.Contains("boat") || lower.Contains("roof"))
                return MatTimberDark;

            // 2. Fallback by model filename if external pack had generic material names (e.g. "Material.001")
            string fileName = Path.GetFileNameWithoutExtension(pathLower);
            if (fileName.Contains("grass") || fileName.Contains("bush") || fileName.Contains("foliage"))
                return MatFoliageDry;
            if (fileName.Contains("rock") || fileName.Contains("stone") || fileName.Contains("cliff"))
                return MatGroundMuted;
            if (fileName.Contains("crow") || fileName.Contains("raven") || fileName.Contains("rye"))
                return MatHeroPrimary;

            return MatTimberDark;
        }
    }
}
