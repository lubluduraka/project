Shader "MistAndEcho/Garden/AmberMist"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend One One
            ColorMask RGB
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 delta : TEXCOORD0;
                half intensity : TEXCOORD1;
            };
            Varyings Vert(float3 position : POSITION)
            {
                Varyings o;
                float3 center = TransformWorldToView(TransformObjectToWorld(float3(0,0,0)));
                float size = length(TransformObjectToWorldDir(float3(1,0,0), false));
                o.intensity = smoothstep(.45,1.8,-center.z);
                o.delta = position.xy * 2;
                center.xy += position.xy * size;
                center.z += size*.079;
                o.position = mul(UNITY_MATRIX_P,float4(center,1));
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                half r = dot(i.delta,i.delta);
                half falloff = saturate(1-r);
                return half4(half3(.36,.148,.037)*i.intensity*falloff*falloff/(1+40*r),0);
            }
            ENDHLSL
        }
    }
}
