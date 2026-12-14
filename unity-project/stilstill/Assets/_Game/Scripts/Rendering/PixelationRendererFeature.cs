using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace MistAndEcho.Rendering
{
    /// <summary>
    /// Unity 6 URP Render Graph feature implementing TASK-09 PS1/PS2 retro pixelation:
    /// downsamples the 3D camera color buffer to 270p/360p (aspect-preserving, Point filter, MSAA=1)
    /// and upscales back with Nearest-Neighbor filtering plus optional 4x4 Bayer ordered dithering.
    /// Screen Space - Overlay UI renders afterward at native crisp resolution.
    /// </summary>
    public sealed class PixelationRendererFeature : ScriptableRendererFeature
    {
        public const string DefaultShaderName = "Hidden/MistAndEcho/PixelationBlit";

        [Serializable]
        public sealed class Settings
        {
            [Tooltip("Fullscreen Point-upscale + 4x4 Bayer dithering shader (Hidden/MistAndEcho/PixelationBlit).")]
            public Shader blitShader;

            [Tooltip("Injection point before Screen Space - Overlay UI. AfterRenderingPostProcessing preserves crisp pixels & LDR Bayer dithering.")]
            public RenderPassEvent renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing;

            [Tooltip("When true, reads live preset/dither settings from PixelationRuntimeSettings (used by Settings UI & PlayMode tests).")]
            public bool respectRuntimeSettings = true;

            [Tooltip("Fallback preset when respectRuntimeSettings is false.")]
            public PixelationPreset fallbackPreset = PixelationPreset.Retro270p;

            [Tooltip("Enable subtle PS1/PS2 4x4 Bayer ordered dithering when respectRuntimeSettings is false.")]
            public bool fallbackDitheringEnabled = true;

            [Range(0f, 0.05f)]
            public float fallbackDitherIntensity = PixelationRuntimeSettings.DefaultDitherIntensity;

            [Range(0, 64)]
            public int fallbackColorSteps = PixelationRuntimeSettings.DefaultColorSteps;

            [Tooltip("Keep false so Unity Scene View stays sharp while Game View / Play Mode / Standalone builds are pixelated.")]
            public bool applyInSceneView = false;
        }

        [SerializeField] private Settings settings = new Settings();

        private Material _blitMaterial;
        private PixelationRenderPass _renderPass;

        public Settings FeatureSettings => settings;

        public override void Create()
        {
            if (settings == null)
                settings = new Settings();

            Shader shader = settings.blitShader != null ? settings.blitShader : Shader.Find(DefaultShaderName);
            if (_blitMaterial != null && (_blitMaterial.shader != shader || shader == null))
            {
                CoreUtils.Destroy(_blitMaterial);
                _blitMaterial = null;
            }

            if (_blitMaterial == null && shader != null)
                _blitMaterial = CoreUtils.CreateEngineMaterial(shader);

            _renderPass ??= new PixelationRenderPass();
            _renderPass.renderPassEvent = settings.renderPassEvent;
            _renderPass.requiresIntermediateTexture = true;
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (_renderPass == null || settings == null)
                return;

            ref readonly CameraData cameraData = ref renderingData.cameraData;
            CameraType camType = cameraData.cameraType;
            bool isSupportedCamera = camType == CameraType.Game || (settings.applyInSceneView && camType == CameraType.SceneView);
            if (!isSupportedCamera)
                return;

            // Only pixelate the final resolved camera target (avoids breaking URP camera stacking by swapping cameraColor mid-stack).
            if (!cameraData.resolveFinalTarget)
                return;

            PixelationPreset activePreset = settings.respectRuntimeSettings
                ? PixelationRuntimeSettings.Preset
                : settings.fallbackPreset;

            if (activePreset == PixelationPreset.Off)
                return;

            bool ditherEnabled = settings.respectRuntimeSettings
                ? PixelationRuntimeSettings.DitheringEnabled
                : settings.fallbackDitheringEnabled;

            float ditherIntensity = ditherEnabled
                ? (settings.respectRuntimeSettings ? PixelationRuntimeSettings.DitherIntensity : settings.fallbackDitherIntensity)
                : 0f;

            int colorSteps = ditherEnabled
                ? (settings.respectRuntimeSettings ? PixelationRuntimeSettings.ColorSteps : settings.fallbackColorSteps)
                : 0;

            _renderPass.renderPassEvent = settings.renderPassEvent;
            _renderPass.requiresIntermediateTexture = true;
            _renderPass.Setup(_blitMaterial, activePreset, ditherIntensity, colorSteps);
            renderer.EnqueuePass(_renderPass);
        }

        protected override void Dispose(bool disposing)
        {
            if (_blitMaterial != null)
            {
                CoreUtils.Destroy(_blitMaterial);
                _blitMaterial = null;
            }
            _renderPass = null;
        }

        private sealed class PixelationRenderPass : ScriptableRenderPass
        {
            private const string DownsamplePassName = "MistAndEcho Pixelation Downsample";
            private const string UpscalePassName = "MistAndEcho Pixelation Upscale & Dither";

            private static readonly int PixelGridSizeId = Shader.PropertyToID("_PixelGridSize");
            private static readonly int DitherIntensityId = Shader.PropertyToID("_DitherIntensity");
            private static readonly int ColorStepsId = Shader.PropertyToID("_ColorSteps");

            private const int PropertyBlockPoolSize = 4;
            private readonly MaterialPropertyBlock[] _propertyBlockPool =
            {
                new MaterialPropertyBlock(),
                new MaterialPropertyBlock(),
                new MaterialPropertyBlock(),
                new MaterialPropertyBlock(),
            };
            private int _propertyBlockCursor;

            private Material _blitMaterial;
            private PixelationPreset _preset = PixelationPreset.Retro270p;
            private float _ditherIntensity;
            private int _colorSteps;

            public PixelationRenderPass()
            {
                requiresIntermediateTexture = true;
            }

            public void Setup(Material blitMaterial, PixelationPreset preset, float ditherIntensity, int colorSteps)
            {
                _blitMaterial = blitMaterial;
                _preset = preset;
                _ditherIntensity = Mathf.Clamp(ditherIntensity, 0f, 0.05f);
                _colorSteps = colorSteps;
            }

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
            {
                UniversalResourceData resourceData = frameData.Get<UniversalResourceData>();

                // Never attempt to sample the backbuffer directly; requiresIntermediateTexture ensures an intermediate target.
                if (resourceData.isActiveTargetBackBuffer)
                    return;

                TextureHandle sourceColor = resourceData.activeColorTexture;
                if (!sourceColor.IsValid())
                    return;

                // Derive descriptors directly from activeColorTexture per Unity 6 URP Render Graph best practices.
                TextureDesc sourceDesc = sourceColor.GetDescriptor(renderGraph);
                RenderTargetInfo sourceInfo = renderGraph.GetRenderTargetInfo(sourceColor);
                int sourceWidth = sourceInfo.width > 0 ? sourceInfo.width : sourceDesc.width;
                int sourceHeight = sourceInfo.height > 0 ? sourceInfo.height : sourceDesc.height;

                Vector2Int lowRes = PixelationRuntimeSettings.ComputeTargetResolution(sourceWidth, sourceHeight, _preset);
                if (lowRes.x <= 0 || lowRes.y <= 0 || (lowRes.x == sourceWidth && lowRes.y == sourceHeight))
                    return;

                // 1. Low-resolution offscreen texture (Point, MSAA=None, no mipmaps)
                TextureDesc lowResDesc = sourceDesc;
                lowResDesc.name = "_MistAndEchoPixelationLowRes";
                lowResDesc.sizeMode = TextureSizeMode.Explicit;
                lowResDesc.width = lowRes.x;
                lowResDesc.height = lowRes.y;
                lowResDesc.filterMode = FilterMode.Point;
                lowResDesc.msaaSamples = MSAASamples.None;
                lowResDesc.useMipMap = false;
                lowResDesc.autoGenerateMips = false;
                lowResDesc.depthBufferBits = 0;
                lowResDesc.clearBuffer = false;

                TextureHandle lowResHandle = renderGraph.CreateTexture(lowResDesc);

                // Downsample camera color -> low-res texture with Point sampling
                renderGraph.AddBlitPass(
                    sourceColor,
                    lowResHandle,
                    Vector2.one,
                    Vector2.zero,
                    filterMode: RenderGraphUtils.BlitFilterMode.ClampNearest,
                    passName: DownsamplePassName);

                // 2. Upscale back to full resolution and swap resourceData.cameraColor (avoids extra copy-back)
                TextureDesc outputDesc = sourceDesc;
                outputDesc.name = "_MistAndEchoPixelationOutput";
                outputDesc.sizeMode = TextureSizeMode.Explicit;
                outputDesc.width = sourceWidth;
                outputDesc.height = sourceHeight;
                outputDesc.msaaSamples = MSAASamples.None;
                outputDesc.depthBufferBits = 0;
                outputDesc.clearBuffer = false;
                TextureHandle destinationHandle = renderGraph.CreateTexture(outputDesc);

                if (_blitMaterial != null)
                {
                    MaterialPropertyBlock mpb = _propertyBlockPool[_propertyBlockCursor];
                    _propertyBlockCursor = (_propertyBlockCursor + 1) % PropertyBlockPoolSize;
                    mpb.Clear();
                    mpb.SetVector(PixelGridSizeId, new Vector4(lowRes.x, lowRes.y, 1f / lowRes.x, 1f / lowRes.y));
                    mpb.SetFloat(DitherIntensityId, _ditherIntensity);
                    mpb.SetFloat(ColorStepsId, _colorSteps);

                    var blitParams = new RenderGraphUtils.BlitMaterialParameters(
                        lowResHandle,
                        destinationHandle,
                        _blitMaterial,
                        0,
                        mpb,
                        RenderGraphUtils.FullScreenGeometryType.ProceduralTriangle);

                    renderGraph.AddBlitPass(blitParams, UpscalePassName);
                }
                else
                {
                    renderGraph.AddBlitPass(
                        lowResHandle,
                        destinationHandle,
                        Vector2.one,
                        Vector2.zero,
                        filterMode: RenderGraphUtils.BlitFilterMode.ClampNearest,
                        passName: UpscalePassName);
                }

                resourceData.cameraColor = destinationHandle;
            }
        }
    }
}
