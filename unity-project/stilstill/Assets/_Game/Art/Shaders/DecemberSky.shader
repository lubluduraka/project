Shader "MistAndEcho/December Sky"
{
    Properties
    {
        _Sky ("Overcast panorama", 2D) = "gray" {}
        _CloudMix ("Panorama weight", Range(0,1)) = 0
        _Exposure ("Sky light", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "ShoreNoise.hlsl"
            TEXTURE2D(_Sky); SAMPLER(sampler_Sky);
            CBUFFER_START(UnityPerMaterial)
            float _CloudMix, _Exposure;
            CBUFFER_END
            struct SkyVaryings { float4 clip:SV_POSITION; float3 ray:TEXCOORD0; };
            SkyVaryings vert(float3 p:POSITION)
            {
                SkyVaryings o;
                o.clip=TransformObjectToHClip(p);
                o.ray=p;
                return o;
            }
            half4 frag(SkyVaryings i):SV_Target
            {
                float3 d=normalize(i.ray);
                float h=saturate(d.y);
                float2 uv=float2(.5-atan2(d.z,d.x)/6.2831853,.5+asin(d.y)/3.14159265);
                float2 p=d.xz/(.18+h)*2.65;
                float n=fbm(p+float2(.004*_Time.y,0));
                float a=fbm(p*2.7+n*1.6);
                float3 clouds=lerp(float3(.105,.122,.16),float3(.46,.484,.515),smoothstep(.2,.8,.67*n+.33*a));
                float3 hdr=SAMPLE_TEXTURE2D(_Sky,sampler_Sky,uv).rgb*_Exposure;
                float l=dot(hdr,float3(.21,.72,.07));
                float3 color=lerp(clouds,lerp(l.xxx,hdr,.26)*float3(.93,.975,1.08),_CloudMix);
                color*=1.0-h*.36;
                float horizon=smoothstep(-.02,.185,h);
                color=lerp(unity_FogColor.rgb*1.12,color,horizon);
                return half4(color,1);
            }
            ENDHLSL
        }
    }
}