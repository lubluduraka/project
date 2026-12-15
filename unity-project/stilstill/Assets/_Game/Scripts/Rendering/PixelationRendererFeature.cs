using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace MistAndEcho.Rendering
{
    /// <summary>
    /// Unity 6 URP Render Graph feature implementing TASK-09 retro pixelation with anti-shimmer
    /// area downsampling and depth-progressive smooth pixelation transitions:
    /// - Downsamples 3D color through a 4-tap bilinear box filter (source -> 2x mid-res -> low-res)
    ///   so thin wires, spruce needles, and fences do not flicker on camera motion.
    /// - Upscales with C1-continuous sharp-bilinear interpolation and depth-based transition:
    ///   blends subtle mid-res detail near the player (3m-14m) and gradually softens pixel edges
    ///   into the fog in the distance (16m-52m).
    /// - Screen Space - Overlay UI renders afterward at native crisp resolution.
    /// </summary>
    public sealed class PixelationRendererFeature : ScriptableRendererFeature
    {
        public const string DefaultShaderName = "Hidden/MistAndEcho/PixelationBlit";

        [Serializable]
        public sealed class Settings
        {
            [Tooltip("Fullscreen anti-shimmer downsample + sharp-bilinear upscale shader (Hidden/MistAndEcho/PixelationBlit).")]
            public Shader blitShader;

            [Tooltip("Injection point before Screen Space - Overlay UI. AfterRenderingPostProcessing preserves crisp pixels & LDR Bayer dithering.")]
            public RenderPassEvent renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing;

            [Tooltip("When true, reads live preset/dither settings from PixelationRuntimeSettings (used by Settings UI & PlayMode tests).")]
            public bool respectRuntimeSettings = true;

            [Tooltip("Fallback preset when respectRuntimeSettings is false.")]
            public PixelationPreset fallbackPreset = PixelationPreset.Retro360p;

            [Tooltip("Enable subtle PS1/PS2 4x4 Bayer ordered dithering when respectRuntimeSettings is false.")]
            public bool fallbackDitheringEnabled = true;

            [Range(0f, 0.05f)]
            public float fallbackDitherIntensity = PixelationRuntimeSettings.DefaultDitherIntensity;

            [Range(0, 64)]
            public int fallbackColorSteps = PixelationRuntimeSettings.DefaultColorSteps;

            [Tooltip("Keep false so Unity Scene View stays sharp while Game View / Play Mode / Standalone builds are pixelated.")]
            public bool applyInSceneView = false;

            [Header("Anti-Shimmer & Depth Transition")]
            [Tooltip("Uses scene depth to blend near mid-res detail and progressively soften distant pixel edges into fog.")]
            public bool smoothTransitionEnabled = true;

            [Range(0f, 0.85f)]
            [Tooltip("Maximum blend weight of 2x mid-res detail close to the camera (fades out between NearDetailStart and NearDetailEnd).")]
            public float nearMidResBlend = 0.32f;

            [Min(0f)]
            public float nearDetailStart = 2f;

            [Min(0.5f)]
            public float nearDetailEnd = 8.5f;

            [Min(1f)]
            public float farSoftenStart = 16f;

            [Min(2f)]
            public float farSoftenEnd = 52f;

            [Range(0.01f, 0.48f)]
            [Tooltip("Sharp-bilinear edge softness in the foreground/midground (lower = crisper pixel blocks).")]
            public float baseEdgeSoftness = 0.16f;

            [Range(0.01f, 0.49f)]
            [Tooltip("Sharp-bilinear edge softness in the distance/sky (higher = smoother anti-shimmer transition into fog).")]
            public float farEdgeSoftness = 0.32f;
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
            _renderPass.ConfigureInput(settings.smoothTransitionEnabled
                ? ScriptableRenderPassInput.Depth
                : ScriptableRenderPassInput.None);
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
            _renderPass.ConfigureInput(settings.smoothTransitionEnabled
                ? ScriptableRenderPassInput.Depth
                : ScriptableRenderPassInput.None);
            _renderPass.Setup(_blitMaterial, activePreset, ditherIntensity, colorSteps, settings);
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
            private const string MidDownsamplePassName = "MistAndEcho Pixelation Mid-Res Downsample";
            private const string LowDownsamplePassName = "MistAndEcho Pixelation Low-Res Downsample";
            private const string UpscalePassName = "MistAndEcho Pixelation Smooth Upscale";

            private static readonly int BlitTextureId = Shader.PropertyToID("_BlitTexture");
            private static readonly int BlitScaleBiasId = Shader.PropertyToID("_BlitScaleBias");
            private static readonly int MidResTextureId = Shader.PropertyToID("_MidResTexture");
            private static readonly int DownsampleOffsetId = Shader.PropertyToID("_DownsampleOffset");
            private static readonly int PixelGridSizeId = Shader.PropertyToID("_PixelGridSize");
            private static readonly int MidGridSizeId = Shader.PropertyToID("_MidGridSize");
            private static readonly int DitherIntensityId = Shader.PropertyToID("_DitherIntensity");
            private static readonly int ColorStepsId = Shader.PropertyToID("_ColorSteps");
            private static readonly int DepthParamsId = Shader.PropertyToID("_DepthParams");
            private static readonly int SmoothParamsId = Shader.PropertyToID("_SmoothParams");

            private const int PropertyBlockPoolSize = 12;
            private readonly MaterialPropertyBlock[] _propertyBlockPool = CreatePropertyBlockPool(PropertyBlockPoolSize);
            private int _propertyBlockCursor;

            private Material _blitMaterial;
            private PixelationPreset _preset = PixelationPreset.Retro360p;
            private float _ditherIntensity;
            private int _colorSteps;
            private bool _smoothTransitionEnabled = true;
            private float _nearMidResBlend = 0.32f;
            private Vector4 _depthParams = new Vector4(2f, 8.5f, 16f, 52f);
            private float _baseEdgeSoftness = 0.16f;
            private float _farEdgeSoftness = 0.32f;

            private sealed class DownsamplePassData
            {
                internal Material material;
                internal MaterialPropertyBlock propertyBlock;
                internal TextureHandle source;
                internal TextureHandle destination;
                internal Vector4 downsampleOffset;
            }

            private sealed class UpscalePassData
            {
                internal Material material;
                internal MaterialPropertyBlock propertyBlock;
                internal TextureHandle lowRes;
                internal TextureHandle midRes;
                internal TextureHandle depthTexture;
                internal TextureHandle destination;
                internal Vector4 pixelGridSize;
                internal Vector4 midGridSize;
                internal float ditherIntensity;
                internal float colorSteps;
                internal Vector4 depthParams;
                internal Vector4 smoothParams;
            }

            public PixelationRenderPass()
            {
                requiresIntermediateTexture = true;
                ConfigureInput(ScriptableRenderPassInput.Depth);
            }

            public void Setup(
                Material blitMaterial,
                PixelationPreset preset,
                float ditherIntensity,
                int colorSteps,
                Settings featureSettings)
            {
                _blitMaterial = blitMaterial;
                _preset = preset;
                _ditherIntensity = Mathf.Clamp(ditherIntensity, 0f, 0.05f);
                _colorSteps = colorSteps;

                _smoothTransitionEnabled = featureSettings.smoothTransitionEnabled;
                _nearMidResBlend = Mathf.Clamp(featureSettings.nearMidResBlend, 0f, 0.85f);

                float nearStart = Mathf.Max(0f, featureSettings.nearDetailStart);
                float nearEnd = Mathf.Max(nearStart + 0.25f, featureSettings.nearDetailEnd);
                float farStart = Mathf.Max(1f, featureSettings.farSoftenStart);
                float farEnd = Mathf.Max(farStart + 0.5f, featureSettings.farSoftenEnd);
                _depthParams = new Vector4(nearStart, nearEnd, farStart, farEnd);

                _baseEdgeSoftness = Mathf.Clamp(featureSettings.baseEdgeSoftness, 0.01f, 0.48f);
                _farEdgeSoftness = Mathf.Clamp(featureSettings.farEdgeSoftness, _baseEdgeSoftness, 0.49f);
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

                Vector2Int midRes = new Vector2Int(
                    Mathf.Min(lowRes.x * 2, sourceWidth),
                    Mathf.Min(lowRes.y * 2, sourceHeight));

                // Prepare output descriptor
                TextureDesc outputDesc = sourceDesc;
                outputDesc.name = "_MistAndEchoPixelationOutput";
                outputDesc.sizeMode = TextureSizeMode.Explicit;
                outputDesc.width = sourceWidth;
                outputDesc.height = sourceHeight;
                outputDesc.filterMode = FilterMode.Bilinear;
                outputDesc.msaaSamples = MSAASamples.None;
                outputDesc.useMipMap = false;
                outputDesc.autoGenerateMips = false;
                outputDesc.depthBufferBits = 0;
                outputDesc.clearBuffer = false;
                TextureHandle destinationHandle = renderGraph.CreateTexture(outputDesc);

                TextureDesc lowResDesc = sourceDesc;
                lowResDesc.name = "_MistAndEchoPixelationLowRes";
                lowResDesc.sizeMode = TextureSizeMode.Explicit;
                lowResDesc.width = lowRes.x;
                lowResDesc.height = lowRes.y;
                lowResDesc.filterMode = FilterMode.Bilinear;
                lowResDesc.msaaSamples = MSAASamples.None;
                lowResDesc.useMipMap = false;
                lowResDesc.autoGenerateMips = false;
                lowResDesc.depthBufferBits = 0;
                lowResDesc.clearBuffer = false;
                TextureHandle lowResHandle = renderGraph.CreateTexture(lowResDesc);

                if (_blitMaterial == null)
                {
                    renderGraph.AddBlitPass(
                        sourceColor,
                        lowResHandle,
                        Vector2.one,
                        Vector2.zero,
                        filterMode: RenderGraphUtils.BlitFilterMode.ClampBilinear,
                        passName: LowDownsamplePassName);
                    renderGraph.AddBlitPass(
                        lowResHandle,
                        destinationHandle,
                        Vector2.one,
                        Vector2.zero,
                        filterMode: RenderGraphUtils.BlitFilterMode.ClampBilinear,
                        passName: UpscalePassName);
                    resourceData.cameraColor = destinationHandle;
                    return;
                }

                // 1. Optional 2x mid-res area-averaged intermediate for crisp foreground transition
                TextureHandle midSource = sourceColor;
                if (midRes.x < sourceWidth || midRes.y < sourceHeight)
                {
                    TextureDesc midResDesc = sourceDesc;
                    midResDesc.name = "_MistAndEchoPixelationMidRes";
                    midResDesc.sizeMode = TextureSizeMode.Explicit;
                    midResDesc.width = midRes.x;
                    midResDesc.height = midRes.y;
                    midResDesc.filterMode = FilterMode.Bilinear;
                    midResDesc.msaaSamples = MSAASamples.None;
                    midResDesc.useMipMap = false;
                    midResDesc.autoGenerateMips = false;
                    midResDesc.depthBufferBits = 0;
                    midResDesc.clearBuffer = false;
                    TextureHandle midResHandle = renderGraph.CreateTexture(midResDesc);

                    AddAreaDownsamplePass(
                        renderGraph,
                        MidDownsamplePassName,
                        sourceColor,
                        midResHandle,
                        midRes.x,
                        midRes.y);
                    midSource = midResHandle;
                }

                // 2. Area-averaged downsample into target low-res buffer
                AddAreaDownsamplePass(
                    renderGraph,
                    LowDownsamplePassName,
                    midSource,
                    lowResHandle,
                    lowRes.x,
                    lowRes.y);

                // 3. Sharp-bilinear upscale + depth-progressive near/far transition + gentle Bayer dithering
                bool useDepth = _smoothTransitionEnabled && resourceData.cameraDepthTexture.IsValid();
                TextureHandle depthHandle = useDepth ? resourceData.cameraDepthTexture : TextureHandle.nullHandle;

                using (var builder = renderGraph.AddRasterRenderPass<UpscalePassData>(UpscalePassName, out UpscalePassData passData))
                {
                    passData.material = _blitMaterial;
                    passData.propertyBlock = AcquirePropertyBlock();
                    passData.lowRes = lowResHandle;
                    passData.midRes = midSource;
                    passData.depthTexture = depthHandle;
                    passData.destination = destinationHandle;
                    passData.pixelGridSize = new Vector4(lowRes.x, lowRes.y, 1f / lowRes.x, 1f / lowRes.y);
                    passData.midGridSize = new Vector4(midRes.x, midRes.y, 1f / midRes.x, 1f / midRes.y);
                    passData.ditherIntensity = _ditherIntensity;
                    passData.colorSteps = _colorSteps;
                    passData.depthParams = _depthParams;
                    passData.smoothParams = new Vector4(
                        useDepth ? _nearMidResBlend : 0f,
                        _baseEdgeSoftness,
                        _farEdgeSoftness,
                        useDepth ? 1f : 0f);

                    builder.UseTexture(passData.lowRes, AccessFlags.Read);
                    builder.UseTexture(passData.midRes, AccessFlags.Read);
                    if (useDepth)
                        builder.UseTexture(passData.depthTexture, AccessFlags.Read);

                    builder.SetRenderAttachment(passData.destination, 0, AccessFlags.Write);
                    builder.SetRenderFunc(static (UpscalePassData data, RasterGraphContext rgContext) =>
                    {
                        MaterialPropertyBlock mpb = data.propertyBlock;
                        mpb.Clear();
                        mpb.SetTexture(BlitTextureId, data.lowRes);
                        mpb.SetTexture(MidResTextureId, data.midRes);
                        mpb.SetVector(BlitScaleBiasId, ComputeScaleBias(rgContext, in data.lowRes, in data.destination));
                        mpb.SetVector(PixelGridSizeId, data.pixelGridSize);
                        mpb.SetVector(MidGridSizeId, data.midGridSize);
                        mpb.SetFloat(DitherIntensityId, data.ditherIntensity);
                        mpb.SetFloat(ColorStepsId, data.colorSteps);
                        mpb.SetVector(DepthParamsId, data.depthParams);
                        mpb.SetVector(SmoothParamsId, data.smoothParams);

                        rgContext.cmd.DrawProcedural(
                            Matrix4x4.identity,
                            data.material,
                            1,
                            MeshTopology.Triangles,
                            3,
                            1,
                            mpb);
                    });
                }

                resourceData.cameraColor = destinationHandle;
            }

            private void AddAreaDownsamplePass(
                RenderGraph renderGraph,
                string passName,
                TextureHandle source,
                TextureHandle destination,
                int dstWidth,
                int dstHeight)
            {
                using (var builder = renderGraph.AddRasterRenderPass<DownsamplePassData>(passName, out DownsamplePassData passData))
                {
                    passData.material = _blitMaterial;
                    passData.propertyBlock = AcquirePropertyBlock();
                    passData.source = source;
                    passData.destination = destination;
                    passData.downsampleOffset = new Vector4(1f / Mathf.Max(1, dstWidth), 1f / Mathf.Max(1, dstHeight), 0f, 0f);

                    builder.UseTexture(passData.source, AccessFlags.Read);
                    builder.SetRenderAttachment(passData.destination, 0, AccessFlags.Write);
                    builder.SetRenderFunc(static (DownsamplePassData data, RasterGraphContext rgContext) =>
                    {
                        MaterialPropertyBlock mpb = data.propertyBlock;
                        mpb.Clear();
                        mpb.SetTexture(BlitTextureId, data.source);
                        mpb.SetVector(BlitScaleBiasId, ComputeScaleBias(rgContext, in data.source, in data.destination));
                        mpb.SetVector(DownsampleOffsetId, data.downsampleOffset);

                        rgContext.cmd.DrawProcedural(
                            Matrix4x4.identity,
                            data.material,
                            0,
                            MeshTopology.Triangles,
                            3,
                            1,
                            mpb);
                    });
                }
            }

            private MaterialPropertyBlock AcquirePropertyBlock()
            {
                MaterialPropertyBlock mpb = _propertyBlockPool[_propertyBlockCursor];
                _propertyBlockCursor = (_propertyBlockCursor + 1) % PropertyBlockPoolSize;
                return mpb;
            }

            private static Vector4 ComputeScaleBias(
                RasterGraphContext rgContext,
                in TextureHandle source,
                in TextureHandle destination)
            {
                RTHandle srcRt = source;
                Vector2 scale = srcRt is { useScaling: true }
                    ? new Vector2(srcRt.rtHandleProperties.rtHandleScale.x, srcRt.rtHandleProperties.rtHandleScale.y)
                    : Vector2.one;

                bool yflip = rgContext.GetTextureUVOrigin(in source) != rgContext.GetTextureUVOrigin(in destination);
                return yflip
                    ? new Vector4(scale.x, -scale.y, 0f, scale.y)
                    : new Vector4(scale.x, scale.y, 0f, 0f);
            }

            private static MaterialPropertyBlock[] CreatePropertyBlockPool(int size)
            {
                var pool = new MaterialPropertyBlock[size];
                for (int i = 0; i < size; i++)
                    pool[i] = new MaterialPropertyBlock();
                return pool;
            }
        }
    }
}
