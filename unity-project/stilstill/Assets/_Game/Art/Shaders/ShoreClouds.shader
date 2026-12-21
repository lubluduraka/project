Shader "MistAndEcho/Shore/Low clouds"
{
    Properties
    {
        _Zenith ("Zenith", Color) = (.216,.231,.286,1)
        _Drift ("Cloud speed", Float) = .012
        _Contrast ("Cloud contrast", Float) = 1.34
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "CoastalClouds.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Zenith;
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
                // The path climbs uphill: keep a high band of mist behind the treetops.
                ray.y *= .72;
                return half4(CoastalClouds(ray, unity_FogColor.rgb, _Zenith.rgb, _Time.y*_Drift, _Contrast), 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
