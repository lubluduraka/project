Shader "MistAndEcho/Tide"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "ShoreNoise.hlsl"
            struct Wave {float4 clip:SV_POSITION;float3 world:TEXCOORD0;};
            Wave vert(float3 p:POSITION)
            {
                Wave o;
                o.world=TransformObjectToWorld(p);
                o.clip=TransformWorldToHClip(o.world);
                return o;
            }
            half4 frag(Wave i):SV_Target
            {
                float2 p=i.world.xz;
                float t=_Time.y;
                float crest=fbm(p*float2(.33,1.35)-t*.27);
                float ripple=fbm(p*float2(2.4,12)+crest*2+t*.46);
                float swell=.5+.5*sin(p.y*3.4+crest*4.6-t*2);
                float foam=smoothstep(.71,.95,swell*.36+crest*.31+ripple*.42)*smoothstep(-22,-9,p.y);
                float3 col=lerp(float3(.028,.046,.057),float3(.22,.255,.27),saturate(crest*.5+swell*.24+ripple-.44));
                col+=foam*.32+smoothstep(.72,.93,ripple)*.21;
                return half4(MixFog(col,ComputeFogFactorZ0ToFar(max(0,-TransformWorldToView(i.world).z-_ProjectionParams.y))),1);
            }
            ENDHLSL
        }
    }
}