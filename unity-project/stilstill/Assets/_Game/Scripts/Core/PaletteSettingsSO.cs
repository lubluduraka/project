using UnityEngine;

namespace MistAndEcho.Core
{
    /// <summary>
    /// Inspector-editable ScriptableObject mirror of <see cref="Palette"/> for data-driven
    /// atmosphere presets (baseline overcast, Ending A dawn, Ending B dense fog).
    /// </summary>
    [CreateAssetMenu(
        fileName = "MistAndEchoPalette",
        menuName = "Mist & Echo/Art/Palette Settings",
        order = 0)]
    public sealed class PaletteSettingsSO : ScriptableObject
    {
        [Header("Atmosphere")]
        public Color fogMist = Palette.FogMist;
        public Color overcastSky = Palette.OvercastSky;

        [Header("Environment")]
        public Color groundMuted = Palette.GroundMuted;
        public Color foliageDry = Palette.FoliageDry;
        public Color timberDark = Palette.TimberDark;

        [Header("Hero & UI")]
        public Color heroPrimary = Palette.HeroPrimary;
        public Color heroSecondary = Palette.HeroSecondary;
        public Color shadowCool = Palette.ShadowCool;

        [Header("Navigation & Narrative Accents")]
        public Color accentWarm = Palette.AccentWarm;
        public Color accentMemory = Palette.AccentMemory;

        [Header("Baseline Fog Parameters (25-60m Visibility)")]
        [Range(0.005f, 0.1f)]
        public float fogDensity = 0.032f;

        public void ResetToArtBibleDefaults()
        {
            fogMist = Palette.FogMist;
            overcastSky = Palette.OvercastSky;
            groundMuted = Palette.GroundMuted;
            foliageDry = Palette.FoliageDry;
            timberDark = Palette.TimberDark;
            heroPrimary = Palette.HeroPrimary;
            heroSecondary = Palette.HeroSecondary;
            shadowCool = Palette.ShadowCool;
            accentWarm = Palette.AccentWarm;
            accentMemory = Palette.AccentMemory;
            fogDensity = 0.032f;
        }
    }
}
