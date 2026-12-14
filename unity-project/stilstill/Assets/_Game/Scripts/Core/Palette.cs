using UnityEngine;

namespace MistAndEcho.Core
{
    /// <summary>
    /// Single source of truth for the Mist & Echo color palette defined in 02_Art_Bible.
    /// All fog, skybox, material, lighting, and UI colors should reference this class or PaletteSettingsSO.
    /// </summary>
    public static class Palette
    {
        public const string FogMistHex = "#7E878E";
        public const string OvercastSkyHex = "#5A636C";
        public const string GroundMutedHex = "#535852";
        public const string FoliageDryHex = "#676E60";
        public const string TimberDarkHex = "#312F2E";
        public const string HeroPrimaryHex = "#222428";
        public const string HeroSecondaryHex = "#D5D8DC";
        public const string ShadowCoolHex = "#1B1F24";
        public const string AccentWarmHex = "#E89B4C";
        public const string AccentMemoryHex = "#78B7B2";

        /// <summary>Fog and skybox horizon (#7E878E).</summary>
        public static readonly Color FogMist = FromHex(FogMistHex);

        /// <summary>Overcast zenith sky (#5A636C).</summary>
        public static readonly Color OvercastSky = FromHex(OvercastSkyHex);

        /// <summary>Terrain, paths, distant slopes (#535852).</summary>
        public static readonly Color GroundMuted = FromHex(GroundMutedHex);

        /// <summary>Dry grass tufts and bushes (#676E60).</summary>
        public static readonly Color FoliageDry = FromHex(FoliageDryHex);

        /// <summary>Poles, wires, fences, ruined wooden houses (#312F2E).</summary>
        public static readonly Color TimberDark = FromHex(TimberDarkHex);

        /// <summary>Main hero clothing silhouette (#222428).</summary>
        public static readonly Color HeroPrimary = FromHex(HeroPrimaryHex);

        /// <summary>Light hero contrast details (#D5D8DC).</summary>
        public static readonly Color HeroSecondary = FromHex(HeroSecondaryHex);

        /// <summary>Deep shadows and subtitle/UI backing (#1B1F24).</summary>
        public static readonly Color ShadowCool = FromHex(ShadowCoolHex);

        /// <summary>Kerosene lantern, lighter, campfire, embers (#E89B4C).</summary>
        public static readonly Color AccentWarm = FromHex(AccentWarmHex);

        /// <summary>Memory flashes, active memory hints, evidence glint (#78B7B2).</summary>
        public static readonly Color AccentMemory = FromHex(AccentMemoryHex);

        public static Color FromHex(string hex)
        {
            if (ColorUtility.TryParseHtmlString(hex, out Color color))
                return color;

            Debug.LogError($"[Palette] Failed to parse hex color '{hex}'. Falling back to magenta.");
            return Color.magenta;
        }
    }
}
