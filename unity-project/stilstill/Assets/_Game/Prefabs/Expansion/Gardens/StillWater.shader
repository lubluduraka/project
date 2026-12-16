Shader "MistAndEcho/Gardens/StillWater"
{
    Properties
    {
        _Skyline ("Orchard horizon", 2D) = "gray" {}
        _BaseMap ("Shallows", 2D) = "white" {}
        _Grain ("Capillary waves", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Name "Backwater"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Skyline); SAMPLER(sampler_Skyline);
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_Grain); SAMPLER(sampler_Grain);
            struct Varyings
            {
                float4 clip : SV_POSITION;
                float3 world : TEXCOORD0;
                float2 uv : TEXCOORD1;
            };
            Varyings Vert(float3 position : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.clip = TransformObjectToHClip(position);
                o.world = TransformObjectToWorld(position);
                o.uv = uv;
                return o;
            }
            // Four baked horizon strips; adjust for parallax on either side of the junctions.
            half3 horizon(float3 ray, float2 p, float2 origin, float row)
            {
                float3 d = ray * 7.5;
                d.xz += p - origin;
                float f = max(max(abs(d.x),abs(d.z)),.01);
                bool lateral = abs(d.x) > abs(d.z);
                float index = lateral ? (d.x > 0 ? 1 : 3) : (d.z > 0 ? 0 : 2);
                float2 uv = float2(lateral ? -sign(d.x)*d.z : sign(d.z)*d.x, d.y) / f;
                float2 atlas = (clamp(uv*.5+.5,.009,.991)+float2(index,row))*.25;
                half3 sky = SAMPLE_TEXTURE2D_LOD(_Skyline,sampler_Skyline,atlas,.44).rgb;
                return lerp(sky,half3(.24,.275,.29),smoothstep(.88,1.45,uv.y));
            }
            half streak(float3 p, float3 view, float2 lamp, float height, float ripple)
            {
                float3 r = normalize(float3(lamp.x-p.x,height,lamp.y-p.z));
                float a = length((r.xz + view.xz) * float2(1.0,1.0));
                return exp(-a*22 - abs(r.y-view.y)*4.6) * (.18 + 1.65*ripple);
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.world.xz;
                float3 view = GetWorldSpaceNormalizeViewDir(i.world);
                float2 wave = p * float2(.041,.122);
                float t = _Time.y*.012;
                half a = SAMPLE_TEXTURE2D(_Grain,sampler_Grain,wave.yx + float2(t,.35*t)).r;
                half b = SAMPLE_TEXTURE2D(_Grain,sampler_Grain,wave*float2(.85,1.75) - float2(t*.57,t)).r;
                float3 n = normalize(float3((b-.51)*.089,1,(a-.51)*.108));
                float3 ray = reflect(-view,n);
                float along = smoothstep(13,19,p.y);
                half3 farLane = lerp(horizon(ray,p,float2(-9.5,10.45),2),horizon(ray,p,float2(-9.5,21),3),along);
                half3 nearLane = lerp(horizon(ray,p,float2(0,7.8),0),horizon(ray,p,float2(-3.8,10.5),1),smoothstep(0,4,-p.x));
                half3 reflected = lerp(nearLane,farLane,smoothstep(4,9,-p.x));
                half3 bed = SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;
                half3 col = bed*half3(.065,.092,.10) + half3(.018,.026,.032);
                col += reflected/(1.0+reflected*1.48)*half3(.44,.49,.56)*(.65+.21*a);
                half ripple = pow(saturate(a*.7+b*.56),5);
                col += half3(.69,.324,.095)*(streak(i.world,view,float2(3.76,8.11),2.6,ripple)
                   + streak(i.world,view,float2(-11.67,7.88),2.6,ripple)
                   + streak(i.world,view,float2(-7.89,22.17),2.6,ripple));
                col += half3(.042,.05,.058)*smoothstep(.91,1,ripple);
                float fog = ComputeFogFactor(TransformWorldToHClip(i.world).z);
                return half4(MixFog(col,fog),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
