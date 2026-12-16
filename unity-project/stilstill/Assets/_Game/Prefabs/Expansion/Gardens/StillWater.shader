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
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Skyline); SAMPLER(sampler_Skyline);
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_Grain); SAMPLER(sampler_Grain);
            // xy = contact in world XZ, z = age in [0,1], w = impulse.
            float4 _GardenImpacts[6];
            // Two damped radial crests. Return the height and its horizontal gradient
            // so reflections move with the displaced surface at sub-grid resolution.
            float3 wake(float2 p)
            {
                float3 displacement = 0;
                [unroll] for (int k = 0; k < 6; k++)
                {
                    float4 source = _GardenImpacts[k];
                    float2 delta = p-source.xy;
                    float d2 = dot(delta,delta);
                    if (source.w > 0 && d2 < 4)
                    {
                        float r = sqrt(max(d2, .0001));
                        float age = source.z;
                        float u = r - (.067 + 1.56*age);
                        float spread = 1.0 / (.041 + age*.063);
                        float2 x = float2(u,u+.178)*spread;
                        float2 lobes = exp2(-x*x)*float2(1,.51);
                        float amp = .015*source.w*(1-age)*(1-age)*smoothstep(0,.09,r);
                        float slope = dot(lobes,x)*(-1.3863*spread)*amp;
                        displacement += float3(amp*(lobes.x+lobes.y),slope*delta/r);
                    }
                }
                return displacement;
            }
            struct Varyings
            {
                float4 clip : SV_POSITION;
                float3 world : TEXCOORD0;
                float2 uv : TEXCOORD1;
            };
            Varyings Vert(float3 position : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;

                o.world = TransformObjectToWorld(position);
                o.world.y += wake(o.world.xz).x;
                o.clip = TransformWorldToHClip(o.world);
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
                float3 ripples = wake(p + (float2(a,b)-.5)*.064);
                float3 n = normalize(float3((b-.51)*.058-ripples.y,1,(a-.51)*.063-ripples.z));
                float3 ray = reflect(-view,n);
                float along = smoothstep(13,19,p.y);
                half3 farLane = lerp(horizon(ray,p,float2(-9.5,10.45),2),horizon(ray,p,float2(-9.5,21),3),along);
                half3 nearLane = lerp(horizon(ray,p,float2(0,7.8),0),horizon(ray,p,float2(-3.8,10.5),1),smoothstep(0,4,-p.x));
                half3 reflected = lerp(nearLane,farLane,smoothstep(4,9,-p.x));
                half3 bed = SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;
                half3 col = bed*half3(.065,.092,.10) + half3(.018,.026,.032);
                col += reflected/(1.0+reflected*1.48)*half3(.335,.39,.455)*(.65+.21*a);
                half ripple = pow(saturate(a*.7+b*.56),5);
                col += half3(.52,.272,.128)*(streak(i.world,view,float2(3.76,8.11),2.6,ripple)
                   + streak(i.world,view,float2(-11.67,7.88),2.6,ripple)
                   + streak(i.world,view,float2(-7.89,22.17),2.6,ripple));
                col += half3(.042,.05,.058)*smoothstep(.91,1,ripple);
                col = lerp(col,half3(.34,.405,.43),saturate((ripples.x*17 + length(ripples.yz)*.29)*(.64+.65*a)));
                float fog = ComputeFogFactor(TransformWorldToHClip(i.world).z);
                return half4(MixFog(col,fog),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
