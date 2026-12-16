using System;
using System.Collections.Generic;
using MistAndEcho.Localization;
using MistAndEcho.Rendering;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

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

        private const string PrefPrefix = "MistAndEcho.Settings.";
        public const string MasterVolumePrefKey = PrefPrefix + "MasterVolume";
        public const string MusicVolumePrefKey = PrefPrefix + "MusicVolume";
        public const string SfxVolumePrefKey = PrefPrefix + "SfxVolume";
        public const string MouseSensitivityPrefKey = PrefPrefix + "MouseSensitivity";
        public const string InvertYPrefKey = PrefPrefix + "InvertY";
        public const string CameraFovPrefKey = PrefPrefix + "CameraFov";
        public const string CameraBobPrefKey = PrefPrefix + "CameraBobEnabled";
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
        private static UniversalRenderPipelineAsset _desktopPipeline;
        private static UniversalRenderPipelineAsset _runtimePipeline;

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
            ReleaseGraphicsProfile();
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
            else
                SyncPixelationSetting(saveToPrefs: false);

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
            else
                SyncPixelationSetting(saveToPrefs: saveToPrefs);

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

            if (_audioMixer != null)
            {
                _audioMixer.SetFloat(MasterVolumeParam, LinearToDecibels(_current.masterVolume));
                _audioMixer.SetFloat(MusicVolumeParam, LinearToDecibels(_current.musicVolume));
                _audioMixer.SetFloat(SfxVolumeParam, LinearToDecibels(_current.sfxVolume));
            }

            AudioListener.volume = _audioMixer != null ? 1f : Mathf.Clamp01(_current.masterVolume);
        }

        public static void ApplyGraphics(bool savePixelationPref = false)
        {
            if (!_initialized)
                _current = LoadFromPrefs();

            if (Application.isPlaying)
                ApplyDesktopProfile();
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

            SyncPixelationSetting(savePixelationPref);
        }

        // Standalone only includes PC. Mobile has no TASK-09 renderer feature.
        // Change a session-local copy so the Editor never writes preferences into PC_RPAsset.
        private static void ApplyDesktopProfile()
        {
            if (_runtimePipeline == null)
            {
                int pc = Array.IndexOf(QualitySettings.names, "PC");
                if (pc >= 0 && pc != QualitySettings.GetQualityLevel())
                    QualitySettings.SetQualityLevel(pc, applyExpensiveChanges: true);

                _desktopPipeline = QualitySettings.renderPipeline as UniversalRenderPipelineAsset;
                if (_desktopPipeline == null)
                    return;

                _runtimePipeline = UnityEngine.Object.Instantiate(_desktopPipeline);
                _runtimePipeline.hideFlags = HideFlags.HideAndDontSave;
                RenderPipelineManager.activeRenderPipelineCreated += ApplyUpscaler;
                QualitySettings.renderPipeline = _runtimePipeline;
                Application.quitting += ReleaseGraphicsProfile;
            }

            var profile = GraphicsProfile(_current.qualityLevel);
            _runtimePipeline.renderScale = profile.scale;
            _runtimePipeline.shadowDistance = profile.distance;
            _runtimePipeline.shadowCascadeCount = profile.cascades;
            _runtimePipeline.mainLightShadowmapResolution = profile.shadowMap;
            ApplyUpscaler();
        }

        private static void ApplyUpscaler()
        {
            // URP can create the pipeline after BeforeSceneLoad. Keep TASK-09 pixels sharp
            // when a sub-native frame is scaled back up for the display.
            if (RenderPipelineManager.currentPipeline is UniversalRenderPipeline pipeline)
                pipeline.SetUpscaler(_current.pixelationEnabled ? "unity.point" : "unity.auto");
        }

        internal static (float scale, int distance, int cascades, int shadowMap, PixelationPreset retro) GraphicsProfile(int quality)
        {
            return quality switch
            {
                0 => (0.70f, 24, 1, 1024, PixelationPreset.Retro270p),
                2 => (1.25f, 80, 4, 4096, PixelationPreset.Retro360p),
                _ => (1.00f, 55, 2, 2048, PixelationPreset.Retro360p)
            };
        }

        private static void ReleaseGraphicsProfile()
        {
            Application.quitting -= ReleaseGraphicsProfile;
            RenderPipelineManager.activeRenderPipelineCreated -= ApplyUpscaler;
            if (_runtimePipeline != null)
            {
                if (QualitySettings.renderPipeline == _runtimePipeline)
                    QualitySettings.renderPipeline = _desktopPipeline;
                UnityEngine.Object.Destroy(_runtimePipeline);
            }
            _runtimePipeline = null;
            _desktopPipeline = null;
        }

        private static void SyncPixelationSetting(bool saveToPrefs)
        {
            PixelationRuntimeSettings.SetPreset(_current.pixelationEnabled
                ? GraphicsProfile(_current.qualityLevel).retro : PixelationPreset.Off, saveToPrefs);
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
