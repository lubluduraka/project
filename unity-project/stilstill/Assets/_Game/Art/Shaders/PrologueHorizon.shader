Shader "MistAndEcho/Prologue/Horizon"
{
    Properties
    {
        _Sky ("Overcast", Color) = (.35,.39,.42,1)
        _Mist ("Sea fog", Color) = (.49,.53,.56,1)
        _Water ("Sea surface", Float) = 0
        _Dusk ("Dusk", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off ZWrite On ZTest LEqual
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "ShoreNoise.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Sky, _Mist;
                float _Dusk, _Water;
            CBUFFER_END
            struct Varyings { float4 position : SV_POSITION; float3 ray : TEXCOORD0; };
            Varyings Vert(float3 positionOS : POSITION)
            {
                Varyings o;
                float3 world = TransformObjectToWorld(positionOS);
                o.ray = world - _WorldSpaceCameraPos;
                o.position = TransformWorldToHClip(world);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float3 r = normalize(i.ray);
                float3 fog = _Mist.rgb * lerp(float3(2.12,2.18,2.25),float3(.56,.91,1.21),_Dusk);
                if (_Water>.5)
                {
                    float2 p = (i.ray + _WorldSpaceCameraPos).xz;
                    float a = fbm(p*float2(.7,3.1)+float2(.21,-.57)*_Time.y);
                    float b = noise2(p*float2(2.4,8.4)+float2(.32,.43)*_Time.y);
                    float lace = smoothstep(.54,.77,a*.74+b*.26);
                    float3 sea = lerp(_Sky.rgb*.46,_Mist.rgb*1.52,a) + .36*lace;
                    sea *= lerp(float3(1.7,1.74,1.8),float3(.39,.63,.85),_Dusk);
                    return half4(lerp(sea,fog,smoothstep(5,24,length(i.ray))),1);
                }
                float y = r.y + .027, t = _Time.y;
                float2 heading = normalize(r.xz + .00001);
                float2 uv = heading / (.18 + max(y,0.0));
                float a = fbm(uv * float2(2, 4) + float2(t*.026,0));
                float3 col = lerp(_Mist.rgb * 2.9, _Sky.rgb, smoothstep(-.05,.48, y + .17*(a-.5)));
                col *= .36 + 1.21*a;
                float beam = exp(-14*length(r-normalize(float3(-.26,.19,1))));
                col += beam * float3(1,.93,.8)*2;
                float2 p = heading * 3;
                float ridge = .16 * (fbm(p + 4.5) - .32);
                col = lerp(col,_Mist.rgb*1.48,1-smoothstep(ridge-.008,ridge+.008,y));
                float nearRidge = .13*(fbm(p*2)-.48);
                col = lerp(col,_Sky.rgb*1.35,1-smoothstep(nearRidge-.005,nearRidge+.005,y));
                col *= lerp(float3(1.29,1.35,1.43), float3(.28,.50,.72), _Dusk);
                return half4(lerp(fog,col,smoothstep(-.006,.15,y)),1);
            }
            ENDHLSL
        }
    }
}
