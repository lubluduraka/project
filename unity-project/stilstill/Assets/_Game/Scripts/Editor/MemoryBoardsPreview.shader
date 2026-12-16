Shader "Hidden/MistAndEcho/MemoryBoardsPreview"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Origin;
                float4 _Wood;
                float4 _Light;
                float _Reveal;
                float _Travel;
                float _Wisp;
                float _Glint;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 plank : TEXCOORD0;
                float3 world : TEXCOORD1;
                half fog : TEXCOORD2;
                half variation : TEXCOORD3;
            };

            Varyings Vert(float3 positionOS : POSITION)
            {
                Varyings o;
                o.plank = positionOS;
                o.world = TransformObjectToWorld(positionOS);
                o.positionCS = TransformWorldToHClip(o.world);
                o.fog = ComputeFogFactor(o.positionCS.z);
                float3 pivot = TransformObjectToWorld(float3(0, 0, 0));
                o.variation = sin(dot(pivot.xz, float2(5.4, 7.2)));
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                if (_Wisp > 0)
                {
                    // On the spherical markers, soften the silhouette around a small bright core.
                    float facing = saturate(dot(TransformObjectToWorldNormal(i.plank), GetWorldSpaceNormalizeViewDir(i.world)));
                    float core = pow(facing, 23);
                    return half4(_Light.rgb * (1.5 + core) + core * .4, .35 * pow(facing, 4) + .65 * core);
                }

                // Fade fine grain before it aliases at 270p. Keep the slat ends distinct.
                float2 p = i.plank.xz;
                float y = p.y + .032 * sin(6 * p.x + i.variation * 3) + .02 * sin(10 * p.y);
                float grain = sin(y * 25 + i.variation * 4) * (1 - smoothstep(.03, .12, fwidth(y)));
                float reach = saturate(length(i.world.xz - _Origin.xz) / _Origin.w);
                float t = _Reveal * (1 + _Travel) - reach * _Travel;
                float alpha = smoothstep(0, 1, t + 0.085 * grain * saturate(4 * t * (1 - t)));
                float bevel = smoothstep(0.45, 0.5, max(abs(p.x), abs(p.y)));
                float top = smoothstep(0.42, 0.5, i.plank.y);
                float front = 4 * alpha * (1 - alpha);
                half3 tint = lerp(_Wood.rgb, _Light.rgb, 0.21 + 0.035 * grain + 0.09 * i.variation + 0.19 * bevel);
                tint *= lerp(0.42, 1.0, top);
                tint += _Light.rgb * (0.65 * front + 0.08 * bevel);
                // A softer second reflection travels down both edges while the path is fully visible.
                float glint = 1 - smoothstep(0, .14, abs(reach - _Glint));
                float ends = smoothstep(.21, .48, abs(p.x));
                tint += _Light.rgb * glint * (.11 + .44 * ends) * top;
                return half4(MixFog(tint, i.fog), alpha * _Light.a);
            }
            ENDHLSL
        }
    }
}
