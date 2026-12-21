using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MistAndEcho.Shore
{
    // The set is assembled in code. Keep references on the cabin scene, not in
    // Resources or a static cache that would keep the whole set alive on shore.
    [Serializable]
    internal sealed class CabinArt
    {
        [SerializeField] string[] paths;
        [SerializeField] Object[] assets;

        internal T Get<T>(string path) where T : Object
        {
#if UNITY_EDITOR
            if (assets == null || assets.Length == 0) Link();
#endif
            int index = Array.IndexOf(paths, path);
            if (index < 0 || !(assets[index] is T value) || !value)
                throw new InvalidOperationException("Missing cabin asset: " + path);
            return value;
        }

#if UNITY_EDITOR
        internal void Link()
        {
            paths = new[]
            {
                "ScriptableObjects/Localization/LocalizationStrings.asset",
                "ScriptableObjects/Localization/LocalizationTextures.asset",
                "ScriptableObjects/Evidence/EV_BurnedLetter_Part1.asset",
                "ScriptableObjects/Evidence/EV_ColdLighter.asset", "ScriptableObjects/Evidence/EV_Key_ShoreGate.asset",
                "Prefabs/UI/PF_NoteReaderUI.prefab", "Prefabs/Props/PF_Fisherman.prefab",
                "Prefabs/Props/PF_ColdLighter.prefab", "Art/Models/Props/AshwickProps/SM_OrchardCrate.fbx",
                "Art/Prologue/Characters/SM_Rye_PrintGrip.obj", "Art/Prologue/Characters/SM_Rye_Striker.obj",
                "Art/Prologue/Props/SM_CabinJoinery.obj", "Art/Prologue/Props/SM_Seafarer.obj",
                "Art/Prologue/Props/SM_EveningMetalwork.obj", "Art/Prologue/Props/SM_EveningCraft.obj",
                "Art/Materials/M_RyeOak.mat", "Art/Materials/M_RyeWool.mat", "Art/Materials/M_RyeTweed.mat",
                "Art/Materials/M_RyeFlax.mat", "Art/Materials/M_RyeSilver.mat", "Art/Materials/M_RyeCliff.mat",
                "Art/Materials/M_ShoreGround.mat", "Art/Shaders/PrologueHorizon.shader", "Art/Shaders/ProloguePrint.shader",
                "Art/Shaders/CoastalRain.shader", "Prefabs/Props/PF_KeroseneLantern.prefab",
                "Art/Woodland/Spruce_0.asset", "Art/Woodland/Spruce_1.asset", "Art/Woodland/Spruce_2.asset",
                "Art/Woodland/M_Cedar.mat", "Art/Woodland/M_Spruce.mat",
                "Art/Audio/Ambience/House.ogg", "Art/Audio/SFX/Wood0.ogg", "Art/Audio/SFX/Wood1.ogg",
                "Art/Audio/SFX/Click.ogg", "Art/Audio/SFX/Fold.ogg", "Art/Audio/SFX/Dial.ogg", "Art/Audio/SFX/Paper.ogg",
                "Art/Textures/Evidence/T_EveningBinding.png", "Art/Textures/Evidence/T_EveningChart.png",
                "Art/Textures/Evidence/T_EveningDial.png", "Art/Textures/Evidence/T_EveningFrontispiece.png",
                "Art/Textures/Evidence/T_EveningHoned.png", "Art/Textures/Evidence/T_EveningKnit.png",
                "Art/Textures/Evidence/T_EveningMatches.png", "Art/Textures/Evidence/T_EveningRusset.png",
                "Art/Textures/Evidence/T_EveningTwill.png",
                "Prefabs/Props/PF_SupperTableLayout.prefab", "Prefabs/Props/PF_Rock_A.prefab",
                "Prefabs/Props/PF_GrassTuft_A.prefab", "Prefabs/Props/PF_RustyKey.prefab",
                "Prefabs/Props/PF_UtilityPole.prefab"
            };
            assets = new Object[paths.Length];
            for (int i=0; i<paths.Length; i++)
            {
                assets[i] = UnityEditor.AssetDatabase.LoadMainAssetAtPath("Assets/_Game/" + paths[i]);
                if (!assets[i]) throw new InvalidOperationException("Cannot pack cabin asset: " + paths[i]);
            }
        }
#endif
    }
}
