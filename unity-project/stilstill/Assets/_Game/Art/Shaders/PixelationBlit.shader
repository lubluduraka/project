Shader "Hidden/MistAndEcho/PixelationBlit"
{
    Properties
    {
        _PixelGridSize ("Pixel Grid Size", Vector) = (480, 270, 0, 0)
        _DitherIntensity ("Bayer 4x4 Dither Intensity (sRGB)", Range(0.0, 0.05)) = 0.018
        _ColorSteps ("Color Quantization Steps (0 = Off)", Range(0, 64)) = 56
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
            Name "MistAndEchoPixelationUpscale"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            float4 _PixelGridSize;
            float _DitherIntensity;
            float _ColorSteps;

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

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float2 uv = input.texcoord;
                float4 color = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_PointClamp, uv, 0);

                if (_DitherIntensity > 0.0001 || _ColorSteps >= 2.0)
                {
                    float2 grid = max(_PixelGridSize.xy, float2(1.0, 1.0));
                    int2 lowResPixel = int2(floor(uv * grid));
                    float bayer = SampleBayer4x4(lowResPixel);

                    // Perform ordered dithering & color quantization in perceptual sRGB space
                    // so dark shadows never develop harsh checkerboard artifacts.
                    float3 linearRgb = max(0.0, color.rgb);
                    float3 ldrLinear = saturate(linearRgb);
                    float3 hdrExcess = max(0.0, linearRgb - ldrLinear);
                    float3 srgb = LinearToSRGB(ldrLinear);

                    if (_DitherIntensity > 0.0001)
                    {
                        srgb = saturate(srgb + bayer * _DitherIntensity);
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
