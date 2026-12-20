Shader "MistAndEcho/Prologue/Light"
{
    Properties
    {
        [HDR] _Tint("Light", Color) = (1,1,1,1)
        _Shape("Halo / shaft / caustic / shadow / glass", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off ZWrite Off Blend One OneMinusSrcAlpha
            ColorMask RGB
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "../ShoreNoise.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Tint;
                float _Shape;
            CBUFFER_END
            struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 bead : TEXCOORD1; };
            Varyings Vert(float3 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.uv = uv;
                float3 local=positionOS;
                if (_Shape>10.5) local=(positionOS-float3(0,.162,0))/float3(.058,.068,.058);
                o.bead = TransformWorldToViewDir(TransformObjectToWorldDir(local));
                if (_Shape < .5)
                {
                    float3 c = TransformWorldToView(TransformObjectToWorld(0));
                    float2 scale = float2(length(unity_ObjectToWorld._m00_m10_m20), length(unity_ObjectToWorld._m01_m11_m21));
                    c.xy += positionOS.xy * scale;
                    o.pos = mul(UNITY_MATRIX_P, float4(c,1));
                }
                else o.pos = TransformObjectToHClip(positionOS);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.uv * 2 - 1;
                float r2 = dot(p,p);
                float mask = pow(saturate(1 - sqrt(r2)), 3.6);
                if (_Shape > 10.5)
                {
                    // Glass around a narrow, flickering wick. Only shade the near wall.
                    clip(i.bead.z);
                    float h=i.uv.y/6-.162;
                    float x=i.bead.x;
                    float t=_Time.y;
                    float sway=.067*sin(t*5.2)+.033*sin(t*11.7);
                    float core=exp(-pow(abs(x-sway*saturate(9*h+.32))*3.9,2)-pow(abs(h+.009)*26,2));
                    float glow=saturate(1-.9*abs(x)-5*abs(h));
                    float glint=pow(saturate(1-abs(x+.76)*12),3);
                    float3 glass=float3(.28,.155,.066)+float3(1,.425,.081)*glow*1.53;
                    return half4(glass+float3(4,2.4,.74)*core+.72*glint,.89);
                }
                if (_Shape > 9.5)
                {
                    // Backlit steam: two scales of rising eddies, fading at the lip and top.
                    float h=i.uv.y, time=_Time.y;
                    float2 uv=float2(p.x*3,h*3.4-time*.66);
                    float curl=noise2(uv*.81)-.5;
                    float w=p.x+.37*curl+.16*sin(5*h-time*1.35);
                    float mist=smoothstep(.35,.8,noise2(uv+curl)+.18*noise2(uv*2.7));
                    float alpha=.31*mist*(1-smoothstep(.06,.48+.39*h,abs(w)))
                        *smoothstep(0,.14,h)*(1-smoothstep(.24,.96,h));
                    return half4(_Tint.rgb*alpha,alpha);
                }
                if (_Shape > 8.5)
                {
                    // Water beads, thin trails and cold condensation at the pane edges.
                    float2 grid=i.uv*float2(43,14);
                    float seed=hash21(float2(floor(grid.x),7));
                    grid.y+=seed*11+_Time.y*(.045+.37*seed*seed);
                    float2 cell=frac(grid)-.5;
                    cell.x+=.22*sin(32*seed)+.035*sin(grid.y*4);
                    float2 bead=cell*float2(1,2.1);
                    float d=length(bead);
                    float wet=smoothstep(.24,.85,hash21(floor(grid)));
                    float trail=(1-smoothstep(.01,.055,abs(cell.x)))*smoothstep(0,.14,cell.y)*(1-smoothstep(.2,.48,cell.y));
                    float sparkle=1-smoothstep(.016,.075,length(bead-float2(-.031,-.04)));
                    float edge=smoothstep(.67,1,max(abs(p.x),abs(p.y))+.19*noise2(i.uv*8));
                    float alpha=.09+.26*edge+wet*(.21*trail+.38*(1-smoothstep(.052,.105,d)));
                    return half4(_Tint.rgb*(alpha*.32+wet*(sparkle*.77+.15*trail)),alpha);
                }
                if (_Shape > 7.5)
                {
                    float alpha = .34 * pow(saturate(1-r2),1.6) * smoothstep(.5,1.75,i.pos.w);
                    return half4(_Tint.rgb*alpha,alpha);
                }
                if (_Shape > 6.5)
                {
                    clip(1-r2);
                    float glint=pow(saturate(1-abs(p.x+.36*p.y-.51)*5),4);
                    return half4(_Tint.rgb*(.18+.15*glint),.24);
                }
                if (_Shape > 5.5) return half4(_Tint.rgb*.4,.39);
                if (_Shape > 4.5)
                {
                    float3 n = normalize(i.bead);
                    clip(n.z);
                    float rim = pow(1-saturate(n.z),2);
                    float glint = pow(saturate(dot(n,normalize(float3(-.6,.41,.8)))),27);
                    return half4(_Tint.rgb*(.038+.28*rim)+glint*.82,.18+rim*.43);
                }
                if (_Shape > 3.5)
                {
                    float rim = smoothstep(.925, .996, max(abs(p.x),abs(p.y)));
                    float band = abs(p.x + .46*p.y + .45);
                    float light = .12 + .5*rim + .32*(1-smoothstep(.04,.31,band));
                    return half4(_Tint.rgb * light, light);
                }
                if (_Shape > 2.5) return half4(0,0,0,_Tint.r * pow(saturate(1-r2),2));
                if (_Shape > 1.5)
                {
                    float n = noise2(p * 4 + _Time.y * .6);
                    mask = smoothstep(.54, .02, abs(r2 - .37 + .24 * n)) * (.15 + n);
                }
                else if (_Shape > .5)
                {
                    float across = p.x / (1.0 - i.uv.y * .46);
                    float bands = .42 + .58 * noise2(float2(across * 14, _Time.y * .05));
                    mask = smoothstep(1, .34, abs(across)) * smoothstep(0,.84,i.uv.y) * bands;
                }
                return half4(_Tint.rgb * mask, 0);
            }
            ENDHLSL
        }
    }
}
