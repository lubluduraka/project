Shader "MistAndEcho/FeatheredDirtPath"
{
    Properties
    {
        _BaseColor ("Worn Dirt Center Color", Color) = (0.42, 0.44, 0.42, 1)
        _EdgeColor ("Edge Mud Tint", Color) = (0.31, 0.33, 0.30, 1)
        _EdgeSoftness ("Edge Feather Width", Range(0.05, 0.48)) = 0.30
        _NoiseScale ("Organic Edge Noise Scale", Range(0.2, 6.0)) = 1.35
        _NoiseStrength ("Organic Edge Breakup", Range(0.0, 0.35)) = 0.16
        _GrainStrength ("Surface Earth Grain", Range(0.0, 0.35)) = 0.14
        _MaxAlpha ("Path Opacity", Range(0.1, 1.0)) = 0.90
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent-100"
        }

        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Back
        Offset -1, -1

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _EdgeColor;
                float _EdgeSoftness;
                float _NoiseScale;
                float _NoiseStrength;
                float _GrainStrength;
                half _MaxAlpha;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS   : TEXCOORD2;
                float  fogFactor  : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float Hash21(float2 p)
            {
                p = frac(p * float2(127.1, 311.7));
                p += dot(p, p + 34.23);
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

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionWS = posWS;
                output.positionCS = TransformWorldToHClip(posWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = input.uv;
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                // Organic world-space noise breaks up straight path edges & adds worn rut grain
                float n1 = ValueNoise(input.positionWS.xz * _NoiseScale);
                float n2 = ValueNoise(input.positionWS.xz * (_NoiseScale * 2.7) + float2(19.3, 7.1));
                float combined = n1 * 0.65 + n2 * 0.35;

                // Distance from path center along cross-road UV.x (0..1)
                float edgeDist = abs(input.uv.x * 2.0 - 1.0);
                float noisyEdge = edgeDist + (combined - 0.5) * _NoiseStrength;
                float alphaMask = 1.0 - smoothstep(max(0.05, 1.0 - _EdgeSoftness * 2.0), 1.0, noisyEdge);

                // Subtle soft end-caps along UV.y
                float endFade = smoothstep(0.0, 0.04, input.uv.y) * smoothstep(1.0, 0.96, input.uv.y);
                half alpha = saturate(alphaMask * endFade) * _MaxAlpha;
                clip(alpha - 0.01h);

                // Subtle dual-wheel-rut / beaten center lightening
                float centerWear = 1.0 - saturate(edgeDist * 1.15);
                half3 albedo = lerp(_EdgeColor.rgb, _BaseColor.rgb, saturate(centerWear * 0.75 + combined * 0.35));
                albedo *= 1.0 + (n2 - 0.5) * _GrainStrength;

                float3 n = normalize(input.normalWS);
                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                half ndotl = saturate(dot(n, mainLight.direction));
                half3 direct = mainLight.color * (ndotl * mainLight.distanceAttenuation * mainLight.shadowAttenuation);

                #ifdef _ADDITIONAL_LIGHTS
                    uint lightCount = GetAdditionalLightsCount();
                    for (uint i = 0u; i < lightCount; ++i)
                    {
                        Light addLight = GetAdditionalLight(i, input.positionWS);
                        half addNdotL = saturate(dot(n, addLight.direction));
                        direct += addLight.color * (addNdotL * addLight.distanceAttenuation * addLight.shadowAttenuation);
                    }
                #endif

                half3 ambient = SampleSH(n);
                half3 color = albedo * (direct + ambient);
                color = MixFog(color, input.fogFactor);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
