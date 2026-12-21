Shader "MistAndEcho/Prologue/Horizon"
{
    Properties
    {
        _Sky ("Overcast", Color) = (.216,.231,.286,1)
        _Mist ("Sea fog", Color) = (.635,.647,.69,1)
        _Drift ("Cloud speed", Float) = .012
        _Contrast ("Cloud contrast", Float) = 1.4
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off ZWrite On ZTest LEqual
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "CoastalClouds.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Sky, _Mist;
                float _Drift, _Contrast;
            CBUFFER_END
            struct Varyings { float4 position : SV_POSITION; float3 ray : TEXCOORD0; };
            Varyings Vert(float3 positionOS : POSITION)
            {
                Varyings o;
                float3 world = TransformObjectToWorld(positionOS);
                o.ray = world - _WorldSpaceCameraPos;
                o.position = TransformWorldToHClip(world);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                return half4(CoastalClouds(normalize(i.ray), _Mist.rgb, _Sky.rgb, _Time.y * _Drift, _Contrast), 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
