Shader "Hidden/MistAndEcho/LivingPast"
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
                float4 _Tint, _Silver, _Dark;
                float4 _Start; // position on water, first footprint, already raised
                float4 _Clock; // seconds, fade, continuous footfall index, seconds per step
                float _Kind, _Style, _Reveal;
            CBUFFER_END

            struct Varyings
            {
                float4 clip : SV_POSITION;
                float3 local : TEXCOORD0;
                float3 world : TEXCOORD1;
                float4 data : TEXCOORD2;
                half fog : TEXCOORD3;
            };

            Varyings Vert(float3 pos : POSITION, float3 uv : TEXCOORD0, float4 pivot : TEXCOORD1)
            {
                Varyings o;
                o.local = uv;
                o.world = TransformObjectToWorld(pos);
                o.data = 0;
                float t = _Clock.x;
                if (_Kind == 1)
                {
                    float delay = length(pivot.xy - _Start.xy) * .135;
                    float rise = smoothstep(delay, delay + .45, t);
                    float visible = max(_Start.w, rise);
                    // The wave lifts each loose end through the water before it comes to rest.
                    o.world.y += (1 - visible) * (-.19 + uv.x * .19)
                        + sin(visible * PI) * (.07 + .15 * uv.z);
                    o.data = float4(visible, pivot.z, sin(pivot.w * 42.63), rise);
                }
                if (_Kind == 2)
                {
                    float seed = uv.z, phase = seed * 82;
                    float age = t - length(o.world.xz - _Start.xy) * .135;
                    float s = age * (.48 + .43 * seed) + phase;
                    float size = .085 + .12 * seed;
                    float bright = smoothstep(0, .8, age);
                    if (_Style == 0)
                    {
                        // Pearls thrown up at the crest, then occasional small splashes.
                        float u = frac(max(age,0) * .51 + seed * .34);
                        o.world.y += .18 + (1.3 - saturate(age / 4)) * u * (1-u) * 2.2;
                        bright *= sin(u * PI) * (.28 + .72 * (1 - smoothstep(0, 3, age)));
                        size *= .52;
                    }
                    else if (_Style == 1)
                    {
                        o.world.y += .36 + frac(s * .19) * 3.6;
                        bright *= sin(PI * frac(s * .19));
                        size *= .64;
                    }
                    else
                    {
                        o.world.y += .36 + seed * 1.52 + .31 * sin(s * 1.67);
                        bright *= .24 + .76 * pow(.5 + .5 * sin(s * 3.7), 2);
                        size *= 1.43;
                    }
                    o.world.xz += float2(sin(s), cos(1.7*s)) * .43;
                    o.world += mul((float3x3)UNITY_MATRIX_I_V, float3(uv.xy * size, 0));
                    o.data.xy = float2(bright, s);
                }
                o.clip = TransformWorldToHClip(o.world);
                o.fog = ComputeFogFactor(o.clip.z);
                return o;
            }

            float lineAt(float d, float width)
            {
                return 1 - smoothstep(width, width + max(fwidth(d), .001), abs(d));
            }

            half4 Water(float2 p)
            {
                float t = _Clock.x;
                float dist = length(p - _Start.xy);
                float wave = dist - 7.4*t;
                float drift = sin(3.2*p.x + 1.8*t + sin(p.y*4)) + sin(p.y*13 - 2.5*t);
                float d = dist + drift * .036;
                float ripple = d - 2.25*t;
                float rings = lineAt(ripple, .033) + .77*lineAt(ripple+.44,.026) + .5*lineAt(ripple+.7,.016);
                rings *= 1 - smoothstep(2, 4.8, t);
                float flash = 1 - smoothstep(0, 1.18, abs(wave));
                float behind = smoothstep(0, 1.6, -wave) * (1 - smoothstep(7, 19, dist));
                float rim = lineAt(wave + .09*drift, .092);
                float glimmer;
                if (_Style == 0)
                {
                    float flow = sin(p.y*4 + t*1.5 + 2*sin(p.x*1.6 - t)) + .61*drift;
                    glimmer = .08 + .27*smoothstep(1.28, 2.0, flow);
                }
                else if (_Style == 1)
                {
                    float stipple = step(.48, frac((p.x + p.y) * 7.5));
                    glimmer = .04 + .36*step(.95, drift) * lerp(stipple, .5, saturate(fwidth(p.y)*11));
                    rim += .6*lineAt(wave + .36, .012);
                }
                else
                {
                    float reflection = sin(p.y*34 + 2*drift) * sin(p.x*3 + .6*t);
                    glimmer = .025 + .38*smoothstep(.63, 1, reflection) * smoothstep(.25, 1.3, drift);
                }
                float a = saturate(rings + .25*flash + rim + behind * glimmer);
                return half4(_Tint.rgb * (1.12 + .45*rings + .32*rim), a * _Clock.y);
            }

            half4 Board(Varyings i)
            {
                float2 p = i.local.xz;
                float seed = i.data.z;
                float y = p.y + .035*sin(p.x*7 + seed*5) + .024*sin(8*p.y);
                float grain = sin(46*y + 3*seed + sin(p.x*19 + 9*y)) * (1 - smoothstep(.012,.078,fwidth(y)));
                float edge = max(abs(p.x)*1.01, abs(p.y));
                float top = smoothstep(.38,.5,i.local.y);
                float bevel = smoothstep(.456, .503, edge);
                float glow = sin(PI*i.data.w);
                float front = i.data.x - (1-_Clock.y) + .065 * grain * glow;
                float alpha = smoothstep(0,.48,front) * _Reveal;
                float2 nail = (abs(p) - float2(.395,.201)) * float2(3.5,1);
                float nailHead = 1 - smoothstep(.022,.045,length(nail));
                float wood = .19 + .052*grain + .046*seed;
                if (_Style == 0)
                {
                    float water = sin(i.world.x*5 - _Clock.x*2 + sin(9*i.world.z)) + sin(i.world.z*7 + _Clock.x*1.6);
                    wood += .145 + .22*smoothstep(1.0, 2, water) + bevel * .27;
                }
                else if (_Style == 1)
                {
                    // A pale developing plate with broken borders and ink hatching.
                    wood = .76 + .11*seed - .42*step(.46, grain) - .56*bevel;
                    wood -= .39*lineAt(abs(p.x)-.433,.003);
                    alpha *= smoothstep(-.08, .08, front - .18 - grain*.16);
                }
                else
                {
                    float seam = pow(saturate(2*abs(p.x)), 7);
                    wood += .57*seam*(.74 + .26*sin(seed*7 + _Clock.x*2)) + .22*bevel;
                    wood += .34*step(.84,grain)*seam;
                }
                half3 rgb = lerp(_Dark.rgb, _Tint.rgb, saturate(wood - nailHead*.26));
                rgb *= lerp(.32, 1, top);
                rgb += _Tint.rgb * glow * (.45 + bevel);

                // One print per tread, alternating feet. The heel lands just ahead of the toe.
                float stepID = i.data.y;
                float age = (_Clock.z - stepID) * _Clock.w;
                float side = 1 - 2*frac(stepID*.5)*2;
                float2 foot = float2((p.x*side - .092)*3.55, -p.y);
                foot.x -= .13*foot.y;
                float sole = length((foot - float2(-.014, .133))*float2(5.55,4.55));
                float heel = length((foot - float2(.015,-.206))*float2(6.9,7.95));
                float shape = min(sole, heel);
                float landed = step(_Start.z, stepID) * smoothstep(-.03,.053,age - foot.y*.109);
                float wet = landed * (1 - smoothstep(4.7, 8.3, age)) * top;
                float tread = .78 + .22*smoothstep(.45, .66, sin(66*foot.y + abs(foot.x)*9));
                float ink = 1 - smoothstep(.86,1.07,shape);
                float shine = lineAt(shape - 1.015,.035);
                rgb = lerp(rgb, _Dark.rgb*.14, wet * ink * tread);
                rgb += _Silver.rgb * wet * shine * (.22 + .86 * saturate(1-age*1.6));
                rgb += _Tint.rgb * wet * (.33 * lineAt(shape - .6 - age*5,.07) + .4 * bevel * saturate(1-age*2));
                return half4(MixFog(rgb,i.fog), alpha * .97);
            }

            half4 Mote(Varyings i)
            {
                float2 uv = i.local.xy;
                float r = length(uv);
                float a = .28*pow(saturate(1-r),2) + 1-smoothstep(.07,.185,r);
                if (_Style == 1)
                {
                    // Folded wings above the silver plate.
                    float wing = abs(uv.x) / (.26 + .68*abs(sin(i.data.y*8)));
                    float height = uv.y + .28 - .7*wing;
                    a = (1-smoothstep(.72,1,wing)) * (1-smoothstep(.08,.43,abs(height)));
                }
                return half4(lerp(_Tint.rgb*1.36,_Silver.rgb*2,saturate(1-r*6)),
                    a * i.data.x * _Clock.y);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                if (_Kind == 0) return Water(i.world.xz);
                if (_Kind == 1) return Board(i);
                return Mote(i);
            }
            ENDHLSL
        }
    }
}
