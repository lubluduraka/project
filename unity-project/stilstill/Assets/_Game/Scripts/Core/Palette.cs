using UnityEngine;

namespace MistAndEcho.Core
{
    /// <summary>
    /// Single source of truth for Mist & Echo Art Bible colors.
    /// </summary>
    public static class Palette
    {
        public static readonly Color FogMist = FromHex("#7E878E");
        public static readonly Color OvercastSky = FromHex("#5A636C");
        public static readonly Color GroundMuted = FromHex("#535852");
        public static readonly Color FoliageDry = FromHex("#676E60");
        public static readonly Color TimberDark = FromHex("#312F2E");
        public static readonly Color HeroPrimary = FromHex("#222428");
        public static readonly Color HeroSecondary = FromHex("#D5D8DC");
        public static readonly Color ShadowCool = FromHex("#1B1F24");
        public static readonly Color AccentWarm = FromHex("#E89B4C");
        public static readonly Color AccentMemory = FromHex("#78B7B2");

        public static Color FromHex(string hex)
        {
            if (ColorUtility.TryParseHtmlString(hex, out Color color))
                return color;

            Debug.LogWarning($"[Palette] Invalid hex color '{hex}', falling back to magenta.");
            return Color.magenta;
        }
    }
}
