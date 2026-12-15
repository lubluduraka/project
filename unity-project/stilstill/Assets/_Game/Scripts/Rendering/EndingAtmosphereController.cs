using MistAndEcho.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MistAndEcho.Rendering
{
    /// <summary>
    /// Atmospheric mood states defined in 02_Art_Bible and TASK-09/TASK-11.
    /// </summary>
    public enum AtmosphereMood
    {
        /// <summary>Default bleak overcast mist (FogMist #7E878E).</summary>
        OvercastBaseline = 0,
        /// <summary>Ending A (Redemption): fog softens and directional light warms subtly into dawn.</summary>
        EndingARedemption = 1,
        /// <summary>Ending B (Escape): fog thickens to near-zero visibility and light cools/darkens.</summary>
        EndingBEscape = 2,
    }

    /// <summary>
    /// Smoothly blends fog density/color, directional light, ambient lighting, and skybox colors
    /// between the Overcast baseline and the two story endings (Ending A / Ending B).
    /// </summary>
    public sealed class EndingAtmosphereController : MonoBehaviour
    {
        private const float GameplayFogDensity = .048f;

        // Existing scenes and their controllers serialize the old art baseline.
        // Leave custom densities and both ending presets alone.
        private static float GameplayDensity(float density) =>
            Mathf.Approximately(density, .032f) ? GameplayFogDensity : density;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void RegisterGameplayFog()
        {
            SceneManager.activeSceneChanged -= ApplyGameplayFog;
            SceneManager.activeSceneChanged += ApplyGameplayFog;
        }

        private static void ApplyGameplayFog(Scene previous, Scene scene)
        {
            if (scene.name is SceneLoader.Shore or SceneLoader.House or SceneLoader.Tower or "Sandbox_Test")
                RenderSettings.fogDensity = GameplayDensity(RenderSettings.fogDensity);
        }

        private static readonly int TopColorId = Shader.PropertyToID("_TopColor");
        private static readonly int HorizonColorId = Shader.PropertyToID("_HorizonColor");
        private static readonly int BottomColorId = Shader.PropertyToID("_BottomColor");
        private static readonly int CloudDarkColorId = Shader.PropertyToID("_CloudDarkColor");
        private static readonly int CloudLightColorId = Shader.PropertyToID("_CloudLightColor");

        [Header("Scene References (optional — auto-resolves RenderSettings.sun)")]
        [SerializeField] private Light directionalLight;

        [Header("Baseline Overcast")]
        [SerializeField, Range(0.01f, 0.08f)] private float baselineFogDensity = GameplayFogDensity;
        [SerializeField, Range(0.5f, 1.6f)] private float baselineLightIntensity = 1.15f;

        [Header("Ending A — Redemption / Dawn")]
        [SerializeField, Range(0.004f, 0.04f)] private float endingAFogDensity = 0.014f;
        [SerializeField, Range(0.5f, 2.0f)] private float endingALightIntensity = 1.32f;

        [Header("Ending B — Escape / Deep Fog")]
        [SerializeField, Range(0.03f, 0.12f)] private float endingBFogDensity = 0.068f;
        [SerializeField, Range(0.2f, 1.2f)] private float endingBLightIntensity = 0.68f;

        private AtmosphereMood _currentMood = AtmosphereMood.OvercastBaseline;
        private AtmosphereSnapshot _baselineSnapshot;
        private bool _hasCapturedBaseline;
        private AtmosphereSnapshot _from;
        private AtmosphereSnapshot _target;
        private float _transitionDuration;
        private float _transitionElapsed;
        private bool _isTransitioning;
        private Material _originalSkybox;
        private Material _runtimeSkyboxInstance;

        public AtmosphereMood CurrentMood => _currentMood;
        public bool IsTransitioning => _isTransitioning;

        private struct AtmosphereSnapshot
        {
            public Color FogColor;
            public float FogDensity;
            public Color LightColor;
            public float LightIntensity;
            public Color AmbientSky;
            public Color AmbientEquator;
            public Color AmbientGround;
            public Color SkyTopColor;
            public Color SkyBottomColor;
            public Color CloudDarkColor;
            public Color CloudLightColor;
        }

        private void Awake()
        {
            if (directionalLight == null)
                directionalLight = RenderSettings.sun;

            if (!_hasCapturedBaseline)
            {
                _baselineSnapshot = CaptureCurrentSnapshot();
                _baselineSnapshot.FogDensity = GameplayDensity(baselineFogDensity);
                _baselineSnapshot.LightIntensity = directionalLight != null ? directionalLight.intensity : baselineLightIntensity;
                _hasCapturedBaseline = true;
            }
        }

        private void OnDestroy()
        {
            if (_runtimeSkyboxInstance != null)
            {
                if (RenderSettings.skybox == _runtimeSkyboxInstance)
                    RenderSettings.skybox = _originalSkybox;

                Destroy(_runtimeSkyboxInstance);
                _runtimeSkyboxInstance = null;
                _originalSkybox = null;
            }
        }

        private void Update()
        {
            if (!_isTransitioning)
                return;

            _transitionElapsed += Time.deltaTime;
            float t = _transitionDuration > 0.001f
                ? Mathf.Clamp01(_transitionElapsed / _transitionDuration)
                : 1f;
            float eased = t * t * (3f - 2f * t);

            ApplySnapshot(LerpSnapshot(_from, _target, eased));

            if (t >= 1f)
                _isTransitioning = false;
        }

        public void SetAtmosphereMood(AtmosphereMood mood, float transitionDuration = 3.5f)
        {
            if (directionalLight == null)
                directionalLight = RenderSettings.sun;

            _currentMood = mood;
            _target = BuildPresetSnapshot(mood);

            if (transitionDuration <= 0.001f || !Application.isPlaying)
            {
                _isTransitioning = false;
                ApplySnapshot(_target);
                return;
            }

            _from = CaptureCurrentSnapshot();
            _transitionDuration = transitionDuration;
            _transitionElapsed = 0f;
            _isTransitioning = true;
        }

        private AtmosphereSnapshot BuildPresetSnapshot(AtmosphereMood mood)
        {
            Color defaultCloudDark = Color.Lerp(Palette.OvercastSky, Palette.ShadowCool, 0.22f);
            Color defaultCloudLight = Color.Lerp(Palette.FogMist, Palette.HeroSecondary, 0.32f);
            Color defaultBottom = Color.Lerp(Palette.FogMist, Palette.GroundMuted, 0.35f);

            switch (mood)
            {
                case AtmosphereMood.EndingARedemption:
                    Color warmMist = Color.Lerp(Palette.FogMist, Palette.AccentWarm, 0.22f);
                    return new AtmosphereSnapshot
                    {
                        FogColor = warmMist,
                        FogDensity = endingAFogDensity,
                        LightColor = Color.Lerp(Color.white, Palette.AccentWarm, 0.38f),
                        LightIntensity = endingALightIntensity,
                        AmbientSky = Color.Lerp(Palette.OvercastSky, Palette.AccentWarm, 0.18f),
                        AmbientEquator = warmMist,
                        AmbientGround = Color.Lerp(Palette.ShadowCool, Palette.GroundMuted, 0.45f),
                        SkyTopColor = Color.Lerp(Palette.OvercastSky, Palette.AccentWarm, 0.20f),
                        SkyBottomColor = Color.Lerp(warmMist, Palette.GroundMuted, 0.30f),
                        CloudDarkColor = Color.Lerp(defaultCloudDark, Palette.AccentWarm, 0.16f),
                        CloudLightColor = Color.Lerp(defaultCloudLight, Palette.AccentWarm, 0.28f),
                    };

                case AtmosphereMood.EndingBEscape:
                    Color denseMist = Color.Lerp(Palette.FogMist, Palette.ShadowCool, 0.28f);
                    return new AtmosphereSnapshot
                    {
                        FogColor = denseMist,
                        FogDensity = endingBFogDensity,
                        LightColor = Color.Lerp(Palette.FogMist, Palette.ShadowCool, 0.30f),
                        LightIntensity = endingBLightIntensity,
                        AmbientSky = Color.Lerp(Palette.OvercastSky, Palette.ShadowCool, 0.40f),
                        AmbientEquator = denseMist,
                        AmbientGround = Palette.ShadowCool,
                        SkyTopColor = Color.Lerp(Palette.OvercastSky, Palette.ShadowCool, 0.45f),
                        SkyBottomColor = Color.Lerp(denseMist, Palette.ShadowCool, 0.40f),
                        CloudDarkColor = Color.Lerp(defaultCloudDark, Palette.ShadowCool, 0.45f),
                        CloudLightColor = Color.Lerp(defaultCloudLight, Palette.ShadowCool, 0.35f),
                    };

                default:
                    if (_hasCapturedBaseline)
                        return _baselineSnapshot;

                    return new AtmosphereSnapshot
                    {
                        FogColor = Palette.FogMist,
                        FogDensity = GameplayDensity(baselineFogDensity),
                        LightColor = Color.Lerp(Color.white, Palette.FogMist, 0.45f),
                        LightIntensity = baselineLightIntensity,
                        AmbientSky = Color.Lerp(Palette.OvercastSky, Palette.HeroSecondary, 0.35f),
                        AmbientEquator = Color.Lerp(Palette.FogMist, Palette.HeroSecondary, 0.28f),
                        AmbientGround = Color.Lerp(Palette.ShadowCool, Palette.GroundMuted, 0.58f),
                        SkyTopColor = Palette.OvercastSky,
                        SkyBottomColor = defaultBottom,
                        CloudDarkColor = defaultCloudDark,
                        CloudLightColor = defaultCloudLight,
                    };
            }
        }

        private AtmosphereSnapshot CaptureCurrentSnapshot()
        {
            Color skyTop = Palette.OvercastSky;
            Color skyBottom = Color.Lerp(Palette.FogMist, Palette.GroundMuted, 0.35f);
            Color cloudDark = Color.Lerp(Palette.OvercastSky, Palette.ShadowCool, 0.22f);
            Color cloudLight = Color.Lerp(Palette.FogMist, Palette.HeroSecondary, 0.32f);

            Material sky = RenderSettings.skybox;
            if (sky != null)
            {
                if (sky.HasProperty(TopColorId)) skyTop = sky.GetColor(TopColorId);
                if (sky.HasProperty(BottomColorId)) skyBottom = sky.GetColor(BottomColorId);
                if (sky.HasProperty(CloudDarkColorId)) cloudDark = sky.GetColor(CloudDarkColorId);
                if (sky.HasProperty(CloudLightColorId)) cloudLight = sky.GetColor(CloudLightColorId);
            }

            return new AtmosphereSnapshot
            {
                FogColor = RenderSettings.fogColor,
                FogDensity = RenderSettings.fogDensity,
                LightColor = directionalLight != null ? directionalLight.color : Color.Lerp(Color.white, Palette.FogMist, 0.45f),
                LightIntensity = directionalLight != null ? directionalLight.intensity : baselineLightIntensity,
                AmbientSky = RenderSettings.ambientSkyColor,
                AmbientEquator = RenderSettings.ambientEquatorColor,
                AmbientGround = RenderSettings.ambientGroundColor,
                SkyTopColor = skyTop,
                SkyBottomColor = skyBottom,
                CloudDarkColor = cloudDark,
                CloudLightColor = cloudLight,
            };
        }

        private static AtmosphereSnapshot LerpSnapshot(in AtmosphereSnapshot a, in AtmosphereSnapshot b, float t)
        {
            return new AtmosphereSnapshot
            {
                FogColor = Color.Lerp(a.FogColor, b.FogColor, t),
                FogDensity = Mathf.Lerp(a.FogDensity, b.FogDensity, t),
                LightColor = Color.Lerp(a.LightColor, b.LightColor, t),
                LightIntensity = Mathf.Lerp(a.LightIntensity, b.LightIntensity, t),
                AmbientSky = Color.Lerp(a.AmbientSky, b.AmbientSky, t),
                AmbientEquator = Color.Lerp(a.AmbientEquator, b.AmbientEquator, t),
                AmbientGround = Color.Lerp(a.AmbientGround, b.AmbientGround, t),
                SkyTopColor = Color.Lerp(a.SkyTopColor, b.SkyTopColor, t),
                SkyBottomColor = Color.Lerp(a.SkyBottomColor, b.SkyBottomColor, t),
                CloudDarkColor = Color.Lerp(a.CloudDarkColor, b.CloudDarkColor, t),
                CloudLightColor = Color.Lerp(a.CloudLightColor, b.CloudLightColor, t),
            };
        }

        private void ApplySnapshot(in AtmosphereSnapshot state)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = state.FogColor;
            RenderSettings.fogDensity = state.FogDensity;

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = state.AmbientSky;
            RenderSettings.ambientEquatorColor = state.AmbientEquator;
            RenderSettings.ambientGroundColor = state.AmbientGround;

            if (directionalLight != null)
            {
                directionalLight.color = state.LightColor;
                directionalLight.intensity = state.LightIntensity;
            }

            if (Application.isPlaying && RenderSettings.skybox != null &&
                RenderSettings.skybox.HasProperty(HorizonColorId))
            {
                if (_runtimeSkyboxInstance == null)
                {
                    _originalSkybox = RenderSettings.skybox;
                    _runtimeSkyboxInstance = new Material(_originalSkybox);
                    RenderSettings.skybox = _runtimeSkyboxInstance;
                }

                _runtimeSkyboxInstance.SetColor(HorizonColorId, state.FogColor);
                if (_runtimeSkyboxInstance.HasProperty(TopColorId))
                    _runtimeSkyboxInstance.SetColor(TopColorId, state.SkyTopColor);
                if (_runtimeSkyboxInstance.HasProperty(BottomColorId))
                    _runtimeSkyboxInstance.SetColor(BottomColorId, state.SkyBottomColor);
                if (_runtimeSkyboxInstance.HasProperty(CloudDarkColorId))
                    _runtimeSkyboxInstance.SetColor(CloudDarkColorId, state.CloudDarkColor);
                if (_runtimeSkyboxInstance.HasProperty(CloudLightColorId))
                    _runtimeSkyboxInstance.SetColor(CloudLightColorId, state.CloudLightColor);
            }
        }
    }
}
