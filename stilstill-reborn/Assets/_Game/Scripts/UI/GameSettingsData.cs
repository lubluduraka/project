using System;
using MistAndEcho.Localization;
using UnityEngine;

namespace MistAndEcho.UI
{
    public enum DisplayWindowMode
    {
        Fullscreen = 0,
        Borderless = 1,
        Windowed = 2
    }

    /// <summary>
    /// Serializable snapshot of player-configurable audio, camera, language, and graphics settings.
    /// Every value is validated against safe bounds via <see cref="Clamped"/>.
    /// </summary>
    [Serializable]
    public struct GameSettingsData : IEquatable<GameSettingsData>
    {
        public const float DefaultMasterVolume = 0.85f;
        public const float DefaultMusicVolume = 0.75f;
        public const float DefaultSfxVolume = 0.85f;

        public const float MinMouseSensitivity = 0.2f;
        public const float MaxMouseSensitivity = 3.0f;
        public const float DefaultMouseSensitivity = 1.0f;

        public const float MinCameraFov = 45f;
        public const float MaxCameraFov = 75f;
        public const float DefaultCameraFov = 55f;

        public const int MinQualityLevel = 0;
        public const int MaxQualityLevel = 2;
        public const int DefaultQualityLevel = 1;
        public const bool DefaultCameraBobEnabled = true;

        [Header("Audio")]
        [Range(0f, 1f)] public float masterVolume;
        [Range(0f, 1f)] public float musicVolume;
        [Range(0f, 1f)] public float sfxVolume;

        [Header("Controls & Camera")]
        [Range(MinMouseSensitivity, MaxMouseSensitivity)] public float mouseSensitivity;
        public bool invertY;
        [Range(MinCameraFov, MaxCameraFov)] public float cameraFov;
        public bool cameraBobEnabled;
        public bool largeSubtitles;
        public bool toggleEcho;

        [Header("Localization")]
        public string languageCode;

        [Header("Graphics & Display")]
        public DisplayWindowMode fullscreenMode;
        public int resolutionIndex;
        public int resolutionWidth;
        public int resolutionHeight;
        public bool vSyncEnabled;
        [Range(MinQualityLevel, MaxQualityLevel)] public int qualityLevel;
        public bool pixelationEnabled;

        public static GameSettingsData CreateDefault()
        {
            return new GameSettingsData
            {
                masterVolume = DefaultMasterVolume,
                musicVolume = DefaultMusicVolume,
                sfxVolume = DefaultSfxVolume,
                mouseSensitivity = DefaultMouseSensitivity,
                invertY = false,
                cameraFov = DefaultCameraFov,
                cameraBobEnabled = DefaultCameraBobEnabled,
                languageCode = LocalizationService.DefaultLanguage,
                fullscreenMode = DisplayWindowMode.Borderless,
                resolutionIndex = -1,
                resolutionWidth = 0,
                resolutionHeight = 0,
                vSyncEnabled = true,
                qualityLevel = DefaultQualityLevel,
                pixelationEnabled = true
            };
        }

        public GameSettingsData Clamped()
        {
            GameSettingsData copy = this;
            copy.masterVolume = SanitizeRange(copy.masterVolume, 0f, 1f, DefaultMasterVolume);
            copy.musicVolume = SanitizeRange(copy.musicVolume, 0f, 1f, DefaultMusicVolume);
            copy.sfxVolume = SanitizeRange(copy.sfxVolume, 0f, 1f, DefaultSfxVolume);
            copy.mouseSensitivity = SanitizeRange(copy.mouseSensitivity, MinMouseSensitivity, MaxMouseSensitivity, DefaultMouseSensitivity);
            copy.cameraFov = SanitizeRange(copy.cameraFov, MinCameraFov, MaxCameraFov, DefaultCameraFov);
            copy.languageCode = NormalizeSupportedLanguage(copy.languageCode);

            if (!Enum.IsDefined(typeof(DisplayWindowMode), copy.fullscreenMode))
                copy.fullscreenMode = DisplayWindowMode.Borderless;

            if (copy.resolutionIndex < -1)
                copy.resolutionIndex = -1;
            if (copy.resolutionWidth < 0)
                copy.resolutionWidth = 0;
            if (copy.resolutionHeight < 0)
                copy.resolutionHeight = 0;

            copy.qualityLevel = Mathf.Clamp(copy.qualityLevel, MinQualityLevel, MaxQualityLevel);
            return copy;
        }

        public FullScreenMode ToUnityFullScreenMode()
        {
            switch (fullscreenMode)
            {
                case DisplayWindowMode.Fullscreen:
                    return FullScreenMode.ExclusiveFullScreen;
                case DisplayWindowMode.Windowed:
                    return FullScreenMode.Windowed;
                default:
                    return FullScreenMode.FullScreenWindow;
            }
        }

        public static string NormalizeSupportedLanguage(string code)
        {
            string normalized = LocalizationService.NormalizeLanguageCode(code);
            return string.Equals(normalized, LocalizationService.EnglishLanguage, StringComparison.Ordinal)
                ? LocalizationService.EnglishLanguage
                : LocalizationService.DefaultLanguage;
        }

        private static float SanitizeRange(float value, float min, float max, float fallback)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
                return fallback;

            return Mathf.Clamp(value, min, max);
        }

        public bool Equals(GameSettingsData other)
        {
            return Mathf.Approximately(masterVolume, other.masterVolume) &&
                   Mathf.Approximately(musicVolume, other.musicVolume) &&
                   Mathf.Approximately(sfxVolume, other.sfxVolume) &&
                   Mathf.Approximately(mouseSensitivity, other.mouseSensitivity) &&
                   invertY == other.invertY &&
                   Mathf.Approximately(cameraFov, other.cameraFov) &&
                   cameraBobEnabled == other.cameraBobEnabled &&
                   largeSubtitles == other.largeSubtitles && toggleEcho == other.toggleEcho &&
                   string.Equals(languageCode, other.languageCode, StringComparison.Ordinal) &&
                   fullscreenMode == other.fullscreenMode &&
                   resolutionIndex == other.resolutionIndex &&
                   resolutionWidth == other.resolutionWidth &&
                   resolutionHeight == other.resolutionHeight &&
                   vSyncEnabled == other.vSyncEnabled &&
                   qualityLevel == other.qualityLevel &&
                   pixelationEnabled == other.pixelationEnabled;
        }

        public override bool Equals(object obj)
        {
            return obj is GameSettingsData other && Equals(other);
        }

        public override int GetHashCode()
        {
            HashCode hash = new HashCode();
            hash.Add(masterVolume);
            hash.Add(musicVolume);
            hash.Add(sfxVolume);
            hash.Add(mouseSensitivity);
            hash.Add(invertY);
            hash.Add(cameraFov);
            hash.Add(cameraBobEnabled);
            hash.Add(largeSubtitles);
            hash.Add(toggleEcho);
            hash.Add(languageCode);
            hash.Add((int)fullscreenMode);
            hash.Add(resolutionIndex);
            hash.Add(resolutionWidth);
            hash.Add(resolutionHeight);
            hash.Add(vSyncEnabled);
            hash.Add(qualityLevel);
            hash.Add(pixelationEnabled);
            return hash.ToHashCode();
        }
    }
}
