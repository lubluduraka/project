Shader "Hidden/MistAndEcho/PixelationBlit"
{
    Properties
    {
        _PixelGridSize ("Pixel Grid Size", Vector) = (640, 360, 0, 0)
        _MidGridSize ("Mid-Res Grid Size", Vector) = (1280, 720, 0, 0)
        _DownsampleOffset ("Downsample Offset", Vector) = (0.001, 0.001, 0, 0)
        _DitherIntensity ("Bayer 4x4 Dither Intensity (sRGB)", Range(0.0, 0.05)) = 0.008
        _ColorSteps ("Color Quantization Steps (0 = Off)", Range(0, 64)) = 64
        _DepthParams ("Depth Params (NearStart, NearEnd, FarStart, FarEnd)", Vector) = (2.0, 8.5, 16.0, 52.0)
        _SmoothParams ("Smooth Params (NearMidBlend, BaseEdge, FarEdge, HasDepth)", Vector) = (0.32, 0.16, 0.32, 1.0)
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
        }

        ZWrite Off
        ZTest Always
        Cull Off

        Pass
        {
            Name "MistAndEchoPixelationDownsample"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragDownsample

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float4 _DownsampleOffset;

            half4 FragDownsample(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float2 uv = input.texcoord;
                float2 d = _DownsampleOffset.xy * 0.25;

                // 4-tap bilinear box filter averages the full footprint uniformly so
                // thin wires, spruce needles, and fences never shimmer or pop on motion.
                float4 c0 = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv + float2(-d.x, -d.y), 0);
                float4 c1 = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv + float2( d.x, -d.y), 0);
                float4 c2 = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv + float2(-d.x,  d.y), 0);
                float4 c3 = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv + float2( d.x,  d.y), 0);

                return half4((c0 + c1 + c2 + c3) * 0.25);
            }
            ENDHLSL
        }

        Pass
        {
            Name "MistAndEchoPixelationUpscale"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragUpscale

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            TEXTURE2D_X(_MidResTexture);

            float4 _PixelGridSize;
            float4 _MidGridSize;
            float _DitherIntensity;
            float _ColorSteps;
            float4 _DepthParams;
            float4 _SmoothParams;

            static const float kBayer4x4[16] =
            {
                 0.0 / 16.0,  8.0 / 16.0,  2.0 / 16.0, 10.0 / 16.0,
                12.0 / 16.0,  4.0 / 16.0, 14.0 / 16.0,  6.0 / 16.0,
                 3.0 / 16.0, 11.0 / 16.0,  1.0 / 16.0,  9.0 / 16.0,
                15.0 / 16.0,  7.0 / 16.0, 13.0 / 16.0,  5.0 / 16.0
            };

            float SampleBayer4x4(int2 pixelCoord)
            {
                int x = pixelCoord.x & 3;
                int y = pixelCoord.y & 3;
                return kBayer4x4[y * 4 + x] - 0.5;
            }

            float2 SampleSharpBilinearUV(float2 uv, float2 gridSize, float edgeSoftness)
            {
                float2 texelPos = uv * gridSize;
                float2 texelIndex = floor(texelPos);
                float2 fracPos = texelPos - texelIndex;

                float w = clamp(edgeSoftness, 0.001, 0.499);
                float2 delta = fracPos - 0.5;
                float2 absDelta = abs(delta);
                float2 edgeT = smoothstep(0.5 - w, 0.5, absDelta);
                float2 offset = sign(delta) * (edgeT * 0.5);

                return (texelIndex + 0.5 + offset) / gridSize;
            }

            half4 FragUpscale(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float2 uv = input.texcoord;
                float2 lowGrid = max(_PixelGridSize.xy, float2(1.0, 1.0));
                float2 midGrid = max(_MidGridSize.xy, float2(1.0, 1.0));

                float nearDetail = 0.0;
                float farSoften = 0.0;
                if (_SmoothParams.w > 0.5)
                {
                    float rawDepth = SampleSceneDepth(saturate(uv));
                    float eyeDepth = LinearEyeDepth(rawDepth, _ZBufferParams);
                    nearDetail = 1.0 - smoothstep(_DepthParams.x, _DepthParams.y, eyeDepth);
                    farSoften = smoothstep(_DepthParams.z, _DepthParams.w, eyeDepth);
                }

                float edgeSoftness = lerp(_SmoothParams.y, _SmoothParams.z, farSoften);
                float2 lowUV = SampleSharpBilinearUV(uv, lowGrid, edgeSoftness);
                float4 lowColor = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, lowUV, 0);

                float4 color = lowColor;
                float midBlend = saturate(nearDetail * _SmoothParams.x);
                if (midBlend > 0.001)
                {
                    float2 midUV = SampleSharpBilinearUV(uv, midGrid, lerp(edgeSoftness, 0.35, 0.5));
                    float4 midColor = SAMPLE_TEXTURE2D_X_LOD(_MidResTexture, sampler_LinearClamp, midUV, 0);
                    color = lerp(lowColor, midColor, midBlend);
                }

                float activeDither = _DitherIntensity * lerp(1.0, 0.35, farSoften);
                if (activeDither > 0.0001 || _ColorSteps >= 2.0)
                {
                    int2 lowResPixel = int2(floor(uv * lowGrid));
                    float bayer = SampleBayer4x4(lowResPixel);

                    // Perform ordered dithering & color quantization in perceptual sRGB space
                    // so dark shadows never develop harsh checkerboard artifacts.
                    float3 linearRgb = max(0.0, color.rgb);
                    float3 ldrLinear = saturate(linearRgb);
                    float3 hdrExcess = max(0.0, linearRgb - ldrLinear);
                    float3 srgb = LinearToSRGB(ldrLinear);

                    if (activeDither > 0.0001)
                    {
                        srgb = saturate(srgb + bayer * activeDither);
                    }

                    if (_ColorSteps >= 2.0)
                    {
                        float steps = max(_ColorSteps, 2.0);
                        srgb = floor(srgb * steps + 0.5) / steps;
                    }

                    color.rgb = SRGBToLinear(saturate(srgb)) + hdrExcess;
                }

                return half4(color);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
