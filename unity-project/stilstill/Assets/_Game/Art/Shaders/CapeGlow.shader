Shader "MistAndEcho/Cape/Lantern mist"
{
    Properties
    {
        [HDR] _Tint ("Scattered light", Color) = (1,.65,.32,1)
        _Intensity ("Intensity", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+15" "RenderType"="Transparent" "DisableBatching"="True" }
        Pass
        {
            Blend One One
            ColorMask RGB
            Cull Off ZWrite Off
            HLSLPROGRAM
            #pragma editor_sync_compilation
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                float _Intensity;
            CBUFFER_END
            struct Varyings { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; half visibility : TEXCOORD1; };
            Varyings Vert(float3 p : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                float3 centre = TransformWorldToView(TransformObjectToWorld(0));
                float size = length(unity_ObjectToWorld._m00_m10_m20);
                float depth = -centre.z;
                centre.xy += p.xy * size;
                centre.z += size * .046;
                o.clip = mul(UNITY_MATRIX_P, float4(centre, 1));
                o.uv = uv * 2 - 1;
                float fog = ComputeFogFactorZ0ToFar(max(0, depth - _ProjectionParams.y));
                o.visibility = MixFogColor(half3(1,1,1), half3(0,0,0), fog).r * smoothstep(.3, 1.3, depth);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float d = dot(i.uv, i.uv);
                half halo = exp2(-86*d) + .17*exp2(-10*d);
                return half4(_Tint.rgb * (halo * i.visibility * _Intensity), 0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
