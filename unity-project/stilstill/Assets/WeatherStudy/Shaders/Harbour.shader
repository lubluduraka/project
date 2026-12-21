Shader "MistAndEcho/WeatherStudy/Harbour"
{
    Properties
    {
        _Color("Dry tint", Color) = (.1,.12,.15,1)
        _Haze("Mist", Color) = (.28,.34,.36,1)
        _Density("Mist density", Range(0,.1)) = .032
        [MainTexture] _BaseMap("Timber or cutout", 2D) = "white" {}
        [Enum(Solid,0,Plank,1,Water,2,Foliage,3)] _Surface("Surface", Float) = 0
        _Wetness("Wet sheen", Range(0,2)) = 1
        _Lamp("Jetty lamp XYZ / energy", Vector) = (-1.35,3.35,7,.2)
        _Signals("Lantern rack XYZ / energy", Vector) = (4.8,1.35,10,.21)
        _Warm("Lantern hue", Color) = (1,.73,.45,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Cull Off
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Assets/_Game/Art/Shaders/ShoreNoise.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _Color, _Haze, _Lamp, _Signals, _Warm;
                float _Density, _Surface, _Wetness;
            CBUFFER_END
            struct Varyings { float4 clip:SV_POSITION; float3 pos:TEXCOORD0; float3 normal:TEXCOORD1; float2 uv:TEXCOORD2; };
            Varyings Vert(float3 p:POSITION,float3 n:NORMAL,float2 uv:TEXCOORD0)
            {
                Varyings o;
                o.pos=TransformObjectToWorld(p);
                o.clip=TransformWorldToHClip(o.pos);
                o.normal=TransformObjectToWorldNormal(n);
                o.uv=uv;
                return o;
            }
            // Approximate a broken, view-dependent light path without a reflection camera.
            float pool(float3 p, float3 view, float3 normal, float4 source, float ripple, float sheen)
            {
                float3 delta=source.xyz-p;
                float3 dir=normalize(delta);
                float diffuse=saturate(dot(normal,dir)) / (1 + dot(delta,delta));
                float3 reflection=reflect(-view,float3(0,1,0));
                float2 error=dir.xz-reflection.xz;
                float spec=exp2(-80*error.x*error.x-9*error.y*error.y-3*abs(dir.y-reflection.y));
                return source.w * (diffuse*1.65 + spec*sheen*ripple*max(0,normal.y));
            }
            // Short lived rings on the upward-facing wet surface, anchored in world space.
            float rings(float2 uv)
            {
                float2 cell = floor(uv);
                float seed = hash21(cell);
                float phase = frac(_Time.y * 1.21 + seed * 31);
                float radius = length(frac(uv) - .32 - .36*float2(seed,hash21(cell+8)));
                float edge = max(.012, fwidth(radius));
                float crest = 1 - smoothstep(0,edge,abs(radius - phase*.29));
                return crest*(1-phase)*saturate(.07/edge)*step(.46,seed);
            }
            half4 Frag(Varyings i):SV_Target
            {
                float3 p=i.pos, n=normalize(i.normal);
                float3 view=normalize(_WorldSpaceCameraPos-p);
                float distanceToEye=distance(_WorldSpaceCameraPos,p);
                float3 col=_Color.rgb*(.58+.42*max(n.y,0));
                float shine=0,broken=0;
                float2 uv=abs(n.y)>.6 ? p.xz : float2(abs(n.z)>.6?p.x:p.z,p.y);
                float4 tex=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,_Surface>2.5?i.uv:uv*float2(.21,.32));
                if (_Surface>2.5) clip(tex.a-.43);
                else if (_Surface>1.5)
                {
                    float t=_Time.y;
                    float swell=fbm(p.xz*float2(.48,1.82)+float2(.17,-.28)*t);
                    float r=noise2(p.xz*float2(2.2,12)+swell*3+t*.51);
                    float wave=.38*r+.62*swell;
                    col*=.18+wave*1.7;
                    col+=smoothstep(.59,.83,wave)*float3(.017,.027,.035);
                    broken=smoothstep(.35,.8,r)*(.18+.82*smoothstep(.28,.65,swell));
                    shine=_Wetness;
                }
                else if (_Surface>.5)
                {
                    float fibre=dot(tex.rgb,float3(.25,.65,.1));
                    float wet=fbm(uv*float2(1.7,3.4))+.09*noise2(uv*39);
                    shine=_Wetness*smoothstep(.32,.68,wet+.35*fibre);
                    broken=saturate(.17+fibre*2.2+noise2(p.xz*float2(4,28))*.52);
                    col*=.34+3.1*fibre;
                    col+=max(n.y,0)*shine*(.4+.6*broken)*lerp(float3(.003,.006,.009),_Haze.rgb*.56,pow(1-abs(view.y),3));
                }
                if (_Surface > .5 && _Surface < 2.5 && n.y > .7)
                    col += .021*shine*rings(p.xz*1.72);
                float light=pool(p,view,n,_Lamp,broken,shine);
                light+=pool(p,view,n,_Signals,broken,shine);
                col+=_Warm.rgb*light*(.96+.04*sin(_Time.y*6.4));
                float mist=distanceToEye*_Density*(1-.46*smoothstep(.7,9,p.y));
                float transmittance=exp2(-mist*mist);
                return half4(lerp(_Haze.rgb,col,transmittance),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
    Fallback Off
}
