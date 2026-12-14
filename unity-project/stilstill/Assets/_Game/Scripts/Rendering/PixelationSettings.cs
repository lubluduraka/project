using System;
using UnityEngine;

namespace MistAndEcho.Rendering
{
    /// <summary>
    /// Retro pixelation vertical resolution presets defined in TASK-09.
    /// Width is computed dynamically from the camera aspect ratio.
    /// </summary>
    public enum PixelationPreset
    {
        /// <summary>Native resolution (pixelation pass bypassed).</summary>
        Off = 0,
        /// <summary>480x270 at 16:9 (4x integer scale to 1080p, closest to video reference).</summary>
        Retro270p = 270,
        /// <summary>640x360 at 16:9 (softer retro look, clearer distant wires and character face).</summary>
        Retro360p = 360,
    }

    /// <summary>
    /// Central runtime state & PlayerPrefs persistence for TASK-09 retro pixelation.
    /// Designed to be driven directly by TASK-10 SettingsManager / SettingsMenuUI
    /// and inspected every frame by <see cref="PixelationRendererFeature"/>.
    /// </summary>
    public static class PixelationRuntimeSettings
    {
        public const string PrefKeyPreset = "MistAndEcho.Graphics.PixelationPreset";
        public const string PrefKeyDitherEnabled = "MistAndEcho.Graphics.PixelationDitherEnabled";
        public const string PrefKeyDitherIntensity = "MistAndEcho.Graphics.PixelationDitherIntensity";
        public const string PrefKeyColorSteps = "MistAndEcho.Graphics.PixelationColorSteps";

        public const PixelationPreset DefaultPreset = PixelationPreset.Retro270p;
        public const bool DefaultDitheringEnabled = true;
        public const float DefaultDitherIntensity = 0.018f;
        public const int DefaultColorSteps = 56;

        private static bool _initialized;
        private static PixelationPreset _preset = DefaultPreset;
        private static PixelationPreset _lastActivePreset = DefaultPreset;
        private static bool _ditheringEnabled = DefaultDitheringEnabled;
        private static float _ditherIntensity = DefaultDitherIntensity;
        private static int _colorSteps = DefaultColorSteps;

        public static event Action Changed;

        public static PixelationPreset Preset
        {
            get
            {
                EnsureInitialized();
                return _preset;
            }
        }

        public static bool IsEnabled => Preset != PixelationPreset.Off;

        public static bool DitheringEnabled
        {
            get
            {
                EnsureInitialized();
                return _ditheringEnabled;
            }
        }

        public static float DitherIntensity
        {
            get
            {
                EnsureInitialized();
                return _ditherIntensity;
            }
        }

        public static int ColorSteps
        {
            get
            {
                EnsureInitialized();
                return _colorSteps;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetDomainState()
        {
            _initialized = false;
            _preset = DefaultPreset;
            _lastActivePreset = DefaultPreset;
            _ditheringEnabled = DefaultDitheringEnabled;
            _ditherIntensity = DefaultDitherIntensity;
            _colorSteps = DefaultColorSteps;
            Changed = null;
        }

        public static void EnsureInitialized()
        {
            if (_initialized)
                return;

            LoadFromPrefs();
        }

        public static void LoadFromPrefs()
        {
            _initialized = true;
            int rawPreset = PlayerPrefs.GetInt(PrefKeyPreset, (int)DefaultPreset);
            _preset = SanitizePreset(rawPreset);
            if (_preset != PixelationPreset.Off)
                _lastActivePreset = _preset;

            _ditheringEnabled = PlayerPrefs.GetInt(PrefKeyDitherEnabled, DefaultDitheringEnabled ? 1 : 0) != 0;
            _ditherIntensity = Mathf.Clamp(PlayerPrefs.GetFloat(PrefKeyDitherIntensity, DefaultDitherIntensity), 0f, 0.05f);
            _colorSteps = SanitizeColorSteps(PlayerPrefs.GetInt(PrefKeyColorSteps, DefaultColorSteps));
        }

        public static void SetPreset(PixelationPreset preset, bool saveToPrefs = true)
        {
            EnsureInitialized();
            PixelationPreset sanitized = SanitizePreset((int)preset);
            if (_preset == sanitized)
                return;

            _preset = sanitized;
            if (_preset != PixelationPreset.Off)
                _lastActivePreset = _preset;

            if (saveToPrefs)
                SavePrefs();

            Changed?.Invoke();
        }

        /// <summary>
        /// Convenience toggle hook for TASK-10 Settings UI (on/off boolean).
        /// Restores the last chosen retro preset (270p or 360p) when re-enabled.
        /// </summary>
        public static void SetEnabled(bool enabled, bool saveToPrefs = true)
        {
            EnsureInitialized();
            PixelationPreset target = enabled
                ? (_lastActivePreset != PixelationPreset.Off ? _lastActivePreset : DefaultPreset)
                : PixelationPreset.Off;
            SetPreset(target, saveToPrefs);
        }

        public static void SetDithering(bool enabled, float intensity = DefaultDitherIntensity, int colorSteps = DefaultColorSteps, bool saveToPrefs = true)
        {
            EnsureInitialized();
            float clampedIntensity = Mathf.Clamp(intensity, 0f, 0.05f);
            int sanitizedSteps = SanitizeColorSteps(colorSteps);

            if (_ditheringEnabled == enabled &&
                Mathf.Approximately(_ditherIntensity, clampedIntensity) &&
                _colorSteps == sanitizedSteps)
                return;

            _ditheringEnabled = enabled;
            _ditherIntensity = clampedIntensity;
            _colorSteps = sanitizedSteps;

            if (saveToPrefs)
                SavePrefs();

            Changed?.Invoke();
        }

        public static PixelationPreset CyclePreset(bool saveToPrefs = false)
        {
            PixelationPreset next = Preset switch
            {
                PixelationPreset.Off => PixelationPreset.Retro270p,
                PixelationPreset.Retro270p => PixelationPreset.Retro360p,
                _ => PixelationPreset.Off,
            };
            SetPreset(next, saveToPrefs);
            return next;
        }

        public static void ResetToDefaults(bool saveToPrefs = true)
        {
            _initialized = true;
            _preset = DefaultPreset;
            _lastActivePreset = DefaultPreset;
            _ditheringEnabled = DefaultDitheringEnabled;
            _ditherIntensity = DefaultDitherIntensity;
            _colorSteps = DefaultColorSteps;

            if (saveToPrefs)
                SavePrefs();

            Changed?.Invoke();
        }

        /// <summary>
        /// Computes aspect-preserving low-resolution pixel dimensions for the given source target.
        /// Returns (sourceWidth, sourceHeight) unchanged when disabled or when source is already smaller.
        /// </summary>
        public static Vector2Int ComputeTargetResolution(int sourceWidth, int sourceHeight, PixelationPreset preset)
        {
            if (sourceWidth <= 0 || sourceHeight <= 0)
                return Vector2Int.zero;

            int targetHeight = (int)preset;
            if (targetHeight <= 0 || sourceHeight <= targetHeight)
                return new Vector2Int(sourceWidth, sourceHeight);

            float aspect = sourceWidth / (float)sourceHeight;
            int targetWidth = Mathf.Clamp(Mathf.RoundToInt(targetHeight * aspect), 1, sourceWidth);
            return new Vector2Int(targetWidth, targetHeight);
        }

        private static PixelationPreset SanitizePreset(int raw)
        {
            return raw switch
            {
                (int)PixelationPreset.Off => PixelationPreset.Off,
                (int)PixelationPreset.Retro270p => PixelationPreset.Retro270p,
                (int)PixelationPreset.Retro360p => PixelationPreset.Retro360p,
                _ => DefaultPreset,
            };
        }

        private static int SanitizeColorSteps(int raw)
        {
            if (raw <= 0)
                return 0;
            return Mathf.Clamp(raw, 8, 64);
        }

        private static void SavePrefs()
        {
            PlayerPrefs.SetInt(PrefKeyPreset, (int)_preset);
            PlayerPrefs.SetInt(PrefKeyDitherEnabled, _ditheringEnabled ? 1 : 0);
            PlayerPrefs.SetFloat(PrefKeyDitherIntensity, _ditherIntensity);
            PlayerPrefs.SetInt(PrefKeyColorSteps, _colorSteps);
            PlayerPrefs.Save();
        }
    }
}
