Shader "MistAndEcho/Prologue/SilverPrint"
{
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Varyings
            {
                float4 clip : SV_POSITION;
                float2 paper : TEXCOORD0;
                half density : TEXCOORD1;
            };
            Varyings Vert(float3 p: POSITION, float3 n: NORMAL, float4 tint: COLOR)
            {
                Varyings o;
                // Orthographic portrait in the plane of the print. Preserve depth order
                // and the original model normals when the paper falls and turns over.
                o.paper = p.xy / float2(82,60);
                float3 print = float3(p.xy*.001, -.0017+p.z*.000012);
                o.clip = TransformObjectToHClip(print);
                half side = saturate(dot(n,normalize(float3(-.62,.73,-.69))));
                o.density = tint.r * (.59+.66*side);
                return o;
            }
            half4 Frag(Varyings i): SV_Target
            {
                float2 p=i.paper;
                clip(1-max(abs(p.x),abs(p.y)));
                float2 f=floor(p*float2(390,284));
                float grain=frac(52.982*frac(dot(f,float2(.06711,.005837))));
                half value = saturate(i.density + .065*(grain-.5) - .071*dot(p,p));
                half3 exposure=lerp(half3(.033,.026,.022),half3(.85,.70,.48),pow(value,1.52));
                // Irregular silvering at the edges and a shallow crease in the corner.
                float edge=max(abs(p.x),abs(p.y));
                exposure += .083*smoothstep(.84,1,edge+grain*.044);
                float fold=p.x-p.y-1.6;
                exposure += .085*(1-smoothstep(.0,.012,abs(fold)));
                exposure *= 1-.12*(1-smoothstep(0,.026,abs(fold+.017)));
                return half4(exposure,1);
            }
            ENDHLSL
        }
    }
}
