using System;
using System.Collections.Generic;
using MistAndEcho.Localization;
using UnityEngine;
using UnityEngine.Audio;

namespace MistAndEcho.UI
{
    /// <summary>
    /// Central domain-reload-safe manager for persistent game settings (audio, camera, language, graphics).
    /// Persists via PlayerPrefs, applies AudioMixer/AudioListener + Screen/QualitySettings, and broadcasts
    /// live updates to scene systems (ThirdPersonCameraController, TASK-09 Pixelation pass, TASK-12 AudioManager).
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class SettingsManager
    {
        public const string MasterVolumeParam = "MasterVol";
        public const string MusicVolumeParam = "MusicVol";
        public const string SfxVolumeParam = "SFXVol";

        private const string PrefPrefix = "Reborn.Settings.";
        public const string MasterVolumePrefKey = PrefPrefix + "MasterVolume";
        public const string MusicVolumePrefKey = PrefPrefix + "MusicVolume";
        public const string SfxVolumePrefKey = PrefPrefix + "SfxVolume";
        public const string MouseSensitivityPrefKey = PrefPrefix + "MouseSensitivity";
        public const string InvertYPrefKey = PrefPrefix + "InvertY";
        public const string CameraFovPrefKey = PrefPrefix + "CameraFov";
        public const string CameraBobPrefKey = PrefPrefix + "CameraBobEnabled";
        private const string SubtitlePrefKey = PrefPrefix + "LargeSubtitles";
        private const string EchoPrefKey = PrefPrefix + "ToggleEcho";
        public const string FullscreenModePrefKey = PrefPrefix + "FullscreenMode";
        public const string ResolutionIndexPrefKey = PrefPrefix + "ResolutionIndex";
        public const string ResolutionWidthPrefKey = PrefPrefix + "ResolutionWidth";
        public const string ResolutionHeightPrefKey = PrefPrefix + "ResolutionHeight";
        public const string VSyncPrefKey = PrefPrefix + "VSync";
        public const string QualityLevelPrefKey = PrefPrefix + "QualityLevel";
        public const string PixelationPrefKey = PrefPrefix + "PixelationEnabled";

        private static readonly Vector2Int[] FallbackResolutions =
        {
            new Vector2Int(1920, 1080),
            new Vector2Int(1600, 900),
            new Vector2Int(1280, 720)
        };

        private static GameSettingsData _current = GameSettingsData.CreateDefault();
        private static bool _initialized;
        private static bool _suppressLanguageSync;
        private static AudioMixer _audioMixer;

        public static event Action<GameSettingsData> SettingsChanged;
        public static event Action<bool> PixelationToggled;

        public static bool IsInitialized => _initialized;
        public static AudioMixer ActiveAudioMixer => _audioMixer;

        public static GameSettingsData Current
        {
            get
            {
                if (!_initialized)
                    LoadAndApplyAll(applyGraphics: false);
                return _current;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetStaticState()
        {
            LocalizationService.LanguageChanged -= HandleExternalLanguageChanged;
            _current = GameSettingsData.CreateDefault();
            _initialized = false;
            _suppressLanguageSync = false;
            _audioMixer = null;
            SettingsChanged = null;
            PixelationToggled = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void InitializeBeforeSceneLoad()
        {
            LoadAndApplyAll(applyGraphics: true);
        }

        public static void RegisterAudioMixer(AudioMixer mixer)
        {
            _audioMixer = mixer;
            if (_initialized)
                ApplyAudio();
        }

        /// <summary>
        /// Converts linear volume [0..1] to decibels safely without ever returning -Infinity or NaN.
        /// 0.0 maps to -80 dB; 1.0 maps to 0 dB.
        /// </summary>
        public static float LinearToDecibels(float linearVolume)
        {
            if (float.IsNaN(linearVolume) || float.IsInfinity(linearVolume))
                linearVolume = 0f;

            float clamped = Mathf.Clamp(linearVolume, 0.0001f, 1f);
            return 20f * Mathf.Log10(clamped);
        }

        public static GameSettingsData LoadFromPrefs()
        {
            GameSettingsData defaults = GameSettingsData.CreateDefault();

            GameSettingsData loaded = new GameSettingsData
            {
                masterVolume = PlayerPrefs.GetFloat(MasterVolumePrefKey, defaults.masterVolume),
                musicVolume = PlayerPrefs.GetFloat(MusicVolumePrefKey, defaults.musicVolume),
                sfxVolume = PlayerPrefs.GetFloat(SfxVolumePrefKey, defaults.sfxVolume),
                mouseSensitivity = PlayerPrefs.GetFloat(MouseSensitivityPrefKey, defaults.mouseSensitivity),
                invertY = PlayerPrefs.GetInt(InvertYPrefKey, defaults.invertY ? 1 : 0) != 0,
                cameraFov = PlayerPrefs.GetFloat(CameraFovPrefKey, defaults.cameraFov),
                cameraBobEnabled = PlayerPrefs.GetInt(CameraBobPrefKey, defaults.cameraBobEnabled ? 1 : 0) != 0,
                toggleEcho = PlayerPrefs.GetInt(EchoPrefKey, 0) != 0,
                largeSubtitles = PlayerPrefs.GetInt(SubtitlePrefKey, 0) != 0,
                languageCode = PlayerPrefs.GetString(LocalizationService.LanguagePrefKey, defaults.languageCode),
                fullscreenMode = (DisplayWindowMode)PlayerPrefs.GetInt(FullscreenModePrefKey, (int)defaults.fullscreenMode),
                resolutionIndex = PlayerPrefs.GetInt(ResolutionIndexPrefKey, defaults.resolutionIndex),
                resolutionWidth = PlayerPrefs.GetInt(ResolutionWidthPrefKey, defaults.resolutionWidth),
                resolutionHeight = PlayerPrefs.GetInt(ResolutionHeightPrefKey, defaults.resolutionHeight),
                vSyncEnabled = PlayerPrefs.GetInt(VSyncPrefKey, defaults.vSyncEnabled ? 1 : 0) != 0,
                qualityLevel = PlayerPrefs.GetInt(QualityLevelPrefKey, defaults.qualityLevel),
                pixelationEnabled = PlayerPrefs.GetInt(PixelationPrefKey, defaults.pixelationEnabled ? 1 : 0) != 0
            };

            return loaded.Clamped();
        }

        public static void SaveToPrefs(GameSettingsData data)
        {
            GameSettingsData clamped = data.Clamped();
            PlayerPrefs.SetFloat(MasterVolumePrefKey, clamped.masterVolume);
            PlayerPrefs.SetFloat(MusicVolumePrefKey, clamped.musicVolume);
            PlayerPrefs.SetFloat(SfxVolumePrefKey, clamped.sfxVolume);
            PlayerPrefs.SetFloat(MouseSensitivityPrefKey, clamped.mouseSensitivity);
            PlayerPrefs.SetInt(InvertYPrefKey, clamped.invertY ? 1 : 0);
            PlayerPrefs.SetFloat(CameraFovPrefKey, clamped.cameraFov);
            PlayerPrefs.SetInt(CameraBobPrefKey, clamped.cameraBobEnabled ? 1 : 0);
            PlayerPrefs.SetInt(SubtitlePrefKey, clamped.largeSubtitles ? 1 : 0);
            PlayerPrefs.SetInt(EchoPrefKey, clamped.toggleEcho ? 1 : 0);
            PlayerPrefs.SetString(LocalizationService.LanguagePrefKey, clamped.languageCode);
            PlayerPrefs.SetInt(FullscreenModePrefKey, (int)clamped.fullscreenMode);
            PlayerPrefs.SetInt(ResolutionIndexPrefKey, clamped.resolutionIndex);
            PlayerPrefs.SetInt(ResolutionWidthPrefKey, clamped.resolutionWidth);
            PlayerPrefs.SetInt(ResolutionHeightPrefKey, clamped.resolutionHeight);
            PlayerPrefs.SetInt(VSyncPrefKey, clamped.vSyncEnabled ? 1 : 0);
            PlayerPrefs.SetInt(QualityLevelPrefKey, clamped.qualityLevel);
            PlayerPrefs.SetInt(PixelationPrefKey, clamped.pixelationEnabled ? 1 : 0);
            PlayerPrefs.Save();
        }

        public static void LoadAndApplyAll(bool applyGraphics = true)
        {
            EnsureLanguageSyncSubscription();
            _current = LoadFromPrefs();
            _initialized = true;

            ApplyLanguageInternal(_current.languageCode, savePreference: false);
            ApplyAudio();
            if (applyGraphics)
                ApplyGraphics(savePixelationPref: false);

            SettingsChanged?.Invoke(_current);
        }

        public static void ApplySettings(GameSettingsData data, bool saveToPrefs = true, bool applyGraphics = true)
        {
            EnsureLanguageSyncSubscription();
            _current = data.Clamped();
            _initialized = true;

            if (saveToPrefs)
                SaveToPrefs(_current);

            ApplyLanguageInternal(_current.languageCode, savePreference: saveToPrefs);
            ApplyAudio();
            if (applyGraphics)
                ApplyGraphics(savePixelationPref: saveToPrefs);

            SettingsChanged?.Invoke(_current);
        }

        public static void SetLanguage(string languageCode, bool saveToPrefs = true)
        {
            EnsureLanguageSyncSubscription();
            if (!_initialized)
                _current = LoadFromPrefs();
            _initialized = true;

            string normalized = GameSettingsData.NormalizeSupportedLanguage(languageCode);
            _current.languageCode = normalized;

            if (saveToPrefs)
            {
                PlayerPrefs.SetString(LocalizationService.LanguagePrefKey, normalized);
                PlayerPrefs.Save();
            }

            ApplyLanguageInternal(normalized, savePreference: saveToPrefs);
            SettingsChanged?.Invoke(_current);
        }

        public static void ApplyAudio()
        {
            if (!_initialized)
                _current = LoadFromPrefs();

            // Veil exposes RoomDecay only. Each source applies its category gain;
            // global volume belongs to the listener, including UI and the wet return.
            AudioListener.volume = Mathf.Clamp01(_current.masterVolume);
        }

        public static void ApplyGraphics(bool savePixelationPref = false)
        {
            if (!_initialized)
                _current = LoadFromPrefs();

            int maxQuality = Mathf.Max(0, QualitySettings.names.Length - 1);
            if (maxQuality > 0)
            {
                int targetQuality = _current.qualityLevel switch
                {
                    0 => Mathf.Min(1, maxQuality),
                    1 => Mathf.Min(2, maxQuality),
                    _ => Mathf.Min(3, maxQuality)
                };
                if (QualitySettings.GetQualityLevel() != targetQuality)
                    QualitySettings.SetQualityLevel(targetQuality, applyExpensiveChanges: true);
            }

            // Unity's quality switch also replaces the VSync setting.
            QualitySettings.vSyncCount = _current.vSyncEnabled ? 1 : 0;

            if (!Application.isBatchMode)
            {
                List<Vector2Int> resolutions = GetUniqueResolutions();
                if (resolutions.Count > 0 && (_current.resolutionIndex >= 0 || (_current.resolutionWidth > 0 && _current.resolutionHeight > 0)))
                {
                    int idx = ResolveEffectiveResolutionIndex(_current, resolutions);
                    Vector2Int res = resolutions[idx];
                    if (Screen.width != res.x || Screen.height != res.y || Screen.fullScreenMode != _current.ToUnityFullScreenMode())
                        Screen.SetResolution(res.x, res.y, _current.ToUnityFullScreenMode());
                }
                else
                {
                    FullScreenMode mode = _current.ToUnityFullScreenMode();
                    if (Screen.fullScreenMode != mode)
                        Screen.fullScreenMode = mode;
                }
            }

            PixelationToggled?.Invoke(_current.pixelationEnabled);
        }

        public static GameSettingsData ResetToDefaults(bool saveToPrefs = true, bool applyGraphics = true)
        {
            GameSettingsData defaults = GameSettingsData.CreateDefault();
            ApplySettings(defaults, saveToPrefs: saveToPrefs, applyGraphics: applyGraphics);
            return _current;
        }

        public static List<Vector2Int> GetUniqueResolutions()
        {
            var unique = new List<Vector2Int>();
            var seen = new HashSet<long>();

            Resolution[] raw = Screen.resolutions;
            if (raw != null)
            {
                for (int i = 0; i < raw.Length; i++)
                {
                    int w = raw[i].width;
                    int h = raw[i].height;
                    if (w <= 0 || h <= 0)
                        continue;

                    long key = ((long)w << 32) | (uint)h;
                    if (seen.Add(key))
                        unique.Add(new Vector2Int(w, h));
                }
            }

            if (unique.Count == 0)
            {
                unique.AddRange(FallbackResolutions);
            }
            else
            {
                unique.Sort((a, b) =>
                {
                    int cmp = b.x.CompareTo(a.x);
                    return cmp != 0 ? cmp : b.y.CompareTo(a.y);
                });
            }

            return unique;
        }

        public static int ResolveEffectiveResolutionIndex(GameSettingsData data, List<Vector2Int> uniqueResolutions)
        {
            if (uniqueResolutions == null || uniqueResolutions.Count == 0)
                return 0;

            if (data.resolutionWidth > 0 && data.resolutionHeight > 0)
            {
                for (int i = 0; i < uniqueResolutions.Count; i++)
                {
                    if (uniqueResolutions[i].x == data.resolutionWidth && uniqueResolutions[i].y == data.resolutionHeight)
                        return i;
                }

                int bestIdx = 0;
                long bestDist = long.MaxValue;
                for (int i = 0; i < uniqueResolutions.Count; i++)
                {
                    long dx = uniqueResolutions[i].x - data.resolutionWidth;
                    long dy = uniqueResolutions[i].y - data.resolutionHeight;
                    long dist = dx * dx + dy * dy;
                    if (dist < bestDist)
                    {
                        bestDist = dist;
                        bestIdx = i;
                    }
                }
                return bestIdx;
            }

            return ResolveEffectiveResolutionIndex(data.resolutionIndex, uniqueResolutions);
        }

        public static int ResolveEffectiveResolutionIndex(int requestedIndex, List<Vector2Int> uniqueResolutions)
        {
            if (uniqueResolutions == null || uniqueResolutions.Count == 0)
                return 0;

            if (requestedIndex >= 0 && requestedIndex < uniqueResolutions.Count)
                return requestedIndex;

            int currentW = Screen.width;
            int currentH = Screen.height;
            for (int i = 0; i < uniqueResolutions.Count; i++)
            {
                if (uniqueResolutions[i].x == currentW && uniqueResolutions[i].y == currentH)
                    return i;
            }

            return 0;
        }

        public static void DeleteSavedPrefs()
        {
            PlayerPrefs.DeleteKey(MasterVolumePrefKey);
            PlayerPrefs.DeleteKey(MusicVolumePrefKey);
            PlayerPrefs.DeleteKey(SfxVolumePrefKey);
            PlayerPrefs.DeleteKey(MouseSensitivityPrefKey);
            PlayerPrefs.DeleteKey(InvertYPrefKey);
            PlayerPrefs.DeleteKey(CameraFovPrefKey);
            PlayerPrefs.DeleteKey(CameraBobPrefKey);
            PlayerPrefs.DeleteKey(SubtitlePrefKey);
            PlayerPrefs.DeleteKey(EchoPrefKey);
            PlayerPrefs.DeleteKey(FullscreenModePrefKey);
            PlayerPrefs.DeleteKey(ResolutionIndexPrefKey);
            PlayerPrefs.DeleteKey(ResolutionWidthPrefKey);
            PlayerPrefs.DeleteKey(ResolutionHeightPrefKey);
            PlayerPrefs.DeleteKey(VSyncPrefKey);
            PlayerPrefs.DeleteKey(QualityLevelPrefKey);
            PlayerPrefs.DeleteKey(PixelationPrefKey);
            PlayerPrefs.DeleteKey(LocalizationService.LanguagePrefKey);
            PlayerPrefs.Save();
        }

        private static void EnsureLanguageSyncSubscription()
        {
            LocalizationService.LanguageChanged -= HandleExternalLanguageChanged;
            LocalizationService.LanguageChanged += HandleExternalLanguageChanged;
        }

        private static void ApplyLanguageInternal(string languageCode, bool savePreference)
        {
            _suppressLanguageSync = true;
            try
            {
                LocalizationService.SetLanguage(languageCode, savePreference: savePreference);
            }
            finally
            {
                _suppressLanguageSync = false;
            }
        }

        private static void HandleExternalLanguageChanged(string newLanguage)
        {
            if (_suppressLanguageSync)
                return;

            string normalized = GameSettingsData.NormalizeSupportedLanguage(newLanguage);
            if (!string.Equals(_current.languageCode, normalized, StringComparison.Ordinal))
            {
                _current.languageCode = normalized;
                if (_initialized)
                    SettingsChanged?.Invoke(_current);
            }
        }
    }
}
