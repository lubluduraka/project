Shader "MistAndEcho/OvercastGradientSkybox"
{
    Properties
    {
        _TopColor ("Top Color (OvercastSky)", Color) = (0.3529412, 0.3882353, 0.4235294, 1)
        _HorizonColor ("Horizon Color (FogMist)", Color) = (0.49411765, 0.5294118, 0.5568628, 1)
        _BottomColor ("Bottom Color (Mist Ground Bounce)", Color) = (0.435, 0.467, 0.490, 1)
        _SkyExponent ("Sky Gradient Exponent", Range(0.2, 4.0)) = 1.15
        _HorizonHeight ("Horizon Height Offset", Range(-0.2, 0.2)) = 0.0

        [Header(Layered Overcast Clouds)]
        _CloudDarkColor ("Cloud Shadow Color", Color) = (0.285, 0.314, 0.345, 1)
        _CloudLightColor ("Cloud Mist Color", Color) = (0.555, 0.588, 0.612, 1)
        _CloudScale ("Cloud Scale", Range(0.4, 8.0)) = 2.1
        _CloudAltitude ("Cloud Dome Altitude", Range(0.08, 0.6)) = 0.24
        _CloudSpeed ("Cloud Wind Speed", Range(0.0, 0.08)) = 0.008
        _CloudWindDir ("Cloud Wind Direction (XY)", Vector) = (0.85, 0.35, 0, 0)
        _CloudCoverage ("Cloud Coverage", Range(0.0, 1.0)) = 0.62
        _CloudContrast ("Cloud Contrast", Range(0.1, 2.0)) = 0.85
        _CloudHorizonFadeStart ("Horizon Mist Start (dir.y)", Range(-0.05, 0.15)) = 0.02
        _CloudHorizonFadeEnd ("Horizon Mist End (dir.y)", Range(0.08, 0.45)) = 0.22
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Background"
            "RenderType" = "Background"
            "PreviewType" = "Skybox"
        }

        Cull Off
        ZWrite Off

        Pass
        {
            Name "OvercastGradientSkybox"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _TopColor;
                half4 _HorizonColor;
                half4 _BottomColor;
                half _SkyExponent;
                half _HorizonHeight;

                half4 _CloudDarkColor;
                half4 _CloudLightColor;
                float _CloudScale;
                float _CloudAltitude;
                float _CloudSpeed;
                float4 _CloudWindDir;
                float _CloudCoverage;
                float _CloudContrast;
                float _CloudHorizonFadeStart;
                float _CloudHorizonFadeEnd;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 viewDirWS  : TEXCOORD0;
            };

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float ValueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);

                float a = Hash21(i);
                float b = Hash21(i + float2(1.0, 0.0));
                float c = Hash21(i + float2(0.0, 1.0));
                float d = Hash21(i + float2(1.0, 1.0));

                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            float CloudFbm(float2 p)
            {
                float v = 0.0;
                float amp = 0.55;
                float2x2 rot = float2x2(0.80, -0.60, 0.60, 0.80);

                // 4 octaves for soft overcast stratus sheets without hard noise artifacts
                [unroll]
                for (int i = 0; i < 4; i++)
                {
                    v += amp * ValueNoise(p);
                    p = mul(rot, p) * 2.04 + float2(7.3, 13.7);
                    amp *= 0.5;
                }
                return v;
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.viewDirWS = input.positionOS.xyz;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 dir = normalize(input.viewDirWS);
                float y = dir.y - _HorizonHeight;

                // Base overcast gradient from FogMist horizon to OvercastSky zenith
                float upFactor = y > 0.0 ? pow(saturate(y), _SkyExponent) : 0.0;
                float downFactor = saturate(-y * 2.5);
                float3 baseSky = lerp(_HorizonColor.rgb, _TopColor.rgb, upFactor);

                // Layered drifting stratus clouds projected onto dome plane
                float2 wind = _CloudWindDir.xy * (_Time.y * _CloudSpeed);
                float2 domeUV = (dir.xz / (max(y, 0.0) + _CloudAltitude)) * _CloudScale;

                float layerA = CloudFbm(domeUV + wind);
                float layerB = CloudFbm(domeUV * 2.15 + float2(layerA * 0.85, -layerA * 0.55) + wind * 1.45);
                float cloudField = saturate(lerp(layerA, layerB, 0.38));

                // Softly shape stratus bands around coverage
                float shaped = smoothstep(0.18, 0.88, (cloudField - 0.5) * _CloudContrast + 0.5);
                float3 cloudTint = lerp(_CloudDarkColor.rgb, _CloudLightColor.rgb, shaped);

                // Seamless mist dissolution at the horizon (dir.y < 0.15..0.22 -> pure FogMist)
                float horizonMistMask = smoothstep(_CloudHorizonFadeStart, _CloudHorizonFadeEnd, y);
                float3 skyWithClouds = lerp(baseSky, cloudTint, horizonMistMask * _CloudCoverage);

                // Guarantee seamless horizon lock to FogMist so distant hills dissolve invisibly
                float hardHorizonBlend = smoothstep(0.0, max(_CloudHorizonFadeEnd * 0.72, 0.05), y);
                skyWithClouds = lerp(_HorizonColor.rgb, skyWithClouds, hardHorizonBlend);

                float3 finalColor = lerp(skyWithClouds, _BottomColor.rgb, downFactor);
                return half4(finalColor, 1.0h);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
