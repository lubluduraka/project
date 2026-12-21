Shader "MistAndEcho/Cape/Closing sky"
{
    Properties
    {
        _HorizonColor ("Sea mist", Color) = (.28,.345,.38,1)
        _TopColor ("Cloud ceiling", Color) = (.067,.106,.145,1)
        _Drift ("Cloud speed", Float) = .015
        _Contrast ("Cloud contrast", Float) = 1.48
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma editor_sync_compilation
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "CoastalClouds.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _HorizonColor, _TopColor;
                float _Drift, _Contrast;
            CBUFFER_END
            struct Varyings { float4 clip : SV_POSITION; float3 ray : TEXCOORD0; };
            Varyings Vert(float3 p : POSITION)
            {
                Varyings o;
                o.clip = TransformObjectToHClip(p);
                o.ray = p;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float3 ray = normalize(i.ray);
                half3 sky = CoastalClouds(ray, _HorizonColor.rgb, _TopColor.rgb, _Time.y * _Drift, _Contrast);
                // The ending controller warms the horizon as the clouds part.
                half dawn = saturate((_HorizonColor.r - _HorizonColor.b) * 5);
                float band = saturate(1 - abs(ray.y - .106) * 7) * smoothstep(0, .08, ray.y);
                sky += dawn * band * band * half3(.15,.077,.034);
                return half4(sky, 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
