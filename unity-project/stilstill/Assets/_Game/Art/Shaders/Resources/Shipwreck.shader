Shader "MistAndEcho/Shipwreck"
{
    Properties
    {
        [Enum(Sky,0,Porthole,1,Breaker,2)] _View ("View", Float) = 0
        _Seconds ("Story time", Float) = 0
        _Sweep ("Passing light", Float) = 0
        _Mist ("Sea mist", Color) = (.5,.53,.56,1)
        _Storm ("Storm", Color) = (.2,.25,.3,1)
        _Frost ("White caps", Color) = (.83,.85,.87,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "../ShoreNoise.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Mist, _Storm, _Frost;
                float _Seconds, _Sweep, _View;
            CBUFFER_END

            struct Varyings
            {
                float4 clip : SV_POSITION;
                float3 pos : TEXCOORD0;
                float2 uv : TEXCOORD1;
            };
            Varyings Vert(float3 p : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                if (_View > 1.5)
                {
                    float t = _Seconds*6;
                    float roll = sin(t + p.x*5 + uv.y*7) + .47*sin(p.x*11 - t*1.7);
                    p.y += (.078*roll + .013*sin(17*p.x-t*2) + .009*cos(12*p.x+t))*uv.y;
                    p.z += .11*sin(roll + p.x*5 + t)*uv.y;
                }
                o.pos = TransformObjectToWorld(p);
                o.clip = TransformWorldToHClip(o.pos);
                o.uv = uv;
                return o;
            }

            // Raised cloud ceiling, long horizontal banks and a cold break in the overcast.
            half3 Sky(float3 ray)
            {
                float h = saturate(ray.y);
                float2 p = ray.xz * (1.95 / (.32 + h));
                p *= float2(.56,1.6);
                p.x += _Seconds*.018;
                float weather = fbm(p);
                float bank = fbm(2.4*p + weather*2.7);
                float cover = smoothstep(.34,.81, weather*.64 + bank*.36);
                float gap = pow(saturate(dot(ray, normalize(float3(-.43,.31,.82)))),9);
                half3 col = lerp(_Storm.rgb, _Mist.rgb * 1.14, .2+.62*cover);
                col += _Frost.rgb * (.26*gap) * (.38 + cover);
                col *= 1.12 - .55*h;
                return lerp(_Mist.rgb, col, smoothstep(.005,.235,h));
            }

            half3 Glass(float2 q)
            {
                float r = length(q);
                clip(1-r);
                float t = _Seconds;
                float roll = .14*cos((t-.18)*.935) + .04*sin(.43*t) + .35*smoothstep(25,31,t);
                float2 uv = float2(q.x,q.y - roll*q.x - .23*sin(t*.935) - 1.17*smoothstep(24,30,t));
                // The old pane catches beads of spray more strongly near the brass lip.
                float2 cell = q*11;
                float seed = hash21(floor(cell));
                float2 bead = frac(cell)-.5;
                bead.y *= .71;
                float wet = (1-smoothstep(.04,.18,length(bead))) * step(.66,seed);
                uv += bead*wet*.74;
                float cloud = fbm(uv*float2(2.6,4.2) + float2(t*.3,0));
                float wave = fbm(uv*float2(2.5,9) - float2(t*.72,t*.66));
                float crest = uv.y + .46*(wave-.45) + .087*sin(uv.x*4+t*2);
                float foam = smoothstep(.64,.83, wave + .12*sin(38*uv.y - 5*t));
                half3 sea = lerp(_Storm.rgb, _Mist.rgb, wave) + _Frost.rgb*foam;
                half3 sky = lerp(_Storm.rgb, _Mist.rgb*1.65, saturate(.62 - uv.y*.45 + (cloud-.5)*1.6));
                float waterline = abs(crest);
                sea += _Frost.rgb*.69*(1-smoothstep(.002,.047,waterline))*smoothstep(.19,.62,wave);
                half3 col = lerp(sea,sky,smoothstep(-.018,.012,crest));
                col += _Frost.rgb * (_Sweep*.34 + wet*(.48-bead.y*2));
                col += _Frost.rgb * (1-smoothstep(.015,.065,abs(q.x+.52*q.y+.84)))*.56;
                float2 run = float2(uv.x*23,q.y*4+.72*t);
                float trails = smoothstep(.67,.87,noise2(run+fbm(run*.24)));
                col = lerp(col,_Frost.rgb,.25*trails);
                return col * (1-.7*smoothstep(.83,1,r));
            }

            half3 Breaker(float2 uv)
            {
                float t = _Seconds*1.9;
                float2 flow=uv*float2(6.5,3.8)+float2(.21*t,t);
                float swirl=fbm(flow);
                float2 curl=flow+float2(swirl,noise2(flow*.71))*1.6;
                float foam=fbm(curl*float2(4,2.4)+float2(-t,.64*t));
                float crest=smoothstep(.72,1,uv.y+.23*(swirl-.5));
                float white=smoothstep(.55,.79,foam*.68+swirl*.32+crest*.17);
                float bubbles=noise2(curl*float2(21,13)-t*.41);
                white=saturate(white*.79+.24*crest+.19*smoothstep(.68,.95,bubbles));
                half3 trough=lerp(_Storm.rgb*.76,_Mist.rgb*float3(.43,.58,.67),swirl);
                return lerp(trough,_Frost.rgb,white);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                if (_View > 1.5) return half4(Breaker(i.uv), 1);
                if (_View > .5) return half4(Glass(i.uv*2-1), 1);
                return half4(Sky(normalize(i.pos-_WorldSpaceCameraPos)),1);
            }
            ENDHLSL
        }
    }
}
