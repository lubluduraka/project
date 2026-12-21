Shader "MistAndEcho/Shore/Rainwashed"
{
    Properties
    {
        [Enum(Sea,0,Planks,1)] _Planks ("Surface", Float) = 0
        _BaseMap ("Larch grain", 2D) = "white" {}
        _BaseColor ("Surface tint", Color) = (.25,.31,.35,1)
        _Wetness ("Sheen", Range(0,1)) = .8
        _Rain ("Rain", Range(0,1)) = 0
        _Lamp ("Mast position and light", Vector) = (0,0,0,0)
        _Signals ("Lit wicks centre and light", Vector) = (0,0,0,0)
        _Amber ("Lamplight", Color) = (1,.68,.39,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "ShoreNoise.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor, _Amber;
                float4 _Lamp, _Signals;
                float _Wetness, _Rain, _Planks;
            CBUFFER_END
            struct Varyings { float4 clip : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; };
            Varyings Vert(float3 pos : POSITION, float3 normal : NORMAL)
            {
                Varyings o;
                o.world = TransformObjectToWorld(pos);
                o.clip = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(normal);
                return o;
            }
            float Rings(float2 p)
            {
                float2 cell = floor(p);
                float seed = hash21(cell);
                float phase = frac(_Time.y * 1.21 + seed * 31);
                float radius = length(frac(p) - .32 - .36 * float2(seed,hash21(cell+8)));
                float edge = max(.012, fwidth(radius));
                float crest = 1 - smoothstep(0,edge,abs(radius - phase*.29));
                return crest * (1-phase) * saturate(.07/edge) * step(.46,seed);
            }
            // Stretch the broken glint along the sight line even when looking across the pier.
            float Pool(float3 p, float3 view, float4 lamp, float sheen)
            {
                float3 delta = lamp.xyz - p;
                float3 dir = SafeNormalize(delta);
                float diffuse = saturate(dir.y) / (1 + dot(delta,delta));
                float2 side = SafeNormalize(float3(view.z,0,-view.x)).xz;
                float2 error = dir.xz + view.xz;
                float across = dot(error,side);
                float spec = exp2(-80*across*across - 9*dot(error,error) - 3*abs(dir.y-view.y));
                return lamp.w * (diffuse*1.65 + spec*sheen);
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float3 p = i.world, view = SafeNormalize(_WorldSpaceCameraPos-p);
                float2 uv = p.xz;
                float3 col = _BaseColor.rgb;
                float shine = _Wetness, broken;
                float up = 1;
                if (_Planks > .5)
                {
                    up = saturate(i.normal.y);
                    float3 tex = SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,uv*float2(.21,.32)).rgb;
                    float fibre = dot(tex,float3(.25,.65,.1));
                    float wet = fbm(uv*float2(1.7,3.4)) + .09*noise2(uv*39);
                    shine *= smoothstep(.32,.68,wet+.35*fibre);
                    broken = saturate(.17+fibre*2.2+noise2(uv*float2(4,28))*.52);
                    col *= (.34+3.1*fibre)*(.58+.42*up);
                    col += up*shine*(.4+.6*broken)*lerp(float3(.003,.006,.009),unity_FogColor.rgb*.56,pow(saturate(1-abs(view.y)),3));
                }
                else
                {
                    float swell = fbm(uv*float2(.48,1.82)+float2(.17,-.28)*_Time.y);
                    float r = noise2(uv*float2(2.2,12)+swell*3+_Time.y*.51);
                    float wave = .38*r+.62*swell;
                    col *= .18+wave*1.7;
                    col += smoothstep(.59,.83,wave)*float3(.017,.027,.035);
                    broken = smoothstep(.35,.8,r)*(.18+.82*smoothstep(.28,.65,swell));
                }
                if (_Rain > 0) col += .021*up*shine*_Rain*Rings(uv*1.72);
                if (_Lamp.w + _Signals.w > 0)
                {
                    float light = Pool(p,view,_Lamp,broken*shine) + Pool(p,view,_Signals,broken*shine);
                    col += up*_Amber.rgb*light*(.96+.04*sin(_Time.y*6.4));
                }
                float z = max(0,-TransformWorldToView(p).z-_ProjectionParams.y);
                return half4(MixFog(col,ComputeFogFactorZ0ToFar(z)),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
    Fallback Off
}
