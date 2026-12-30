Shader "Stilstill/VeilPlants"
{
    Properties { _MainTex ("Трава и листва", 2D) = "white" {} }
    SubShader {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        Cull Off
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "VeilAir.cginc"
            sampler2D _MainTex;
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float depth:TEXCOORD2; half4 tint:COLOR; UNITY_FOG_COORDS(1) };
            v2f vert(appdata_full v) {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
                float t=VeilTime();
                // Atlas columns 2–3 are crowns. The ground cover uses world space vertices.
                if (v.texcoord.x > .5 && v.vertex.y > .85)
                    p.xz += VeilBend(p, v.vertex.y);
                float phase=dot(p.xz,float2(.71,.34));
                float wave=smoothstep(-.4,.95,sin(phase*.28-t*.82)+.35*sin(t*.43+p.z*.21));
                float gust=.23*sin(phase-t*1.35)+wave*(.85+.28*sin(p.z*2.7-t*3.1));
                p.xz+=v.color.a*float2(.115,.049)*gust;
                o.pos=mul(UNITY_MATRIX_VP,float4(p,1));
                o.depth=o.pos.w;
                o.uv=v.texcoord.xy;
                half sun=VeilPast(p);
                half3 tint=lerp(half3(.94,1.,1.04),half3(1.34,1.22,.91),sun);
                o.tint=half4(v.color.rgb*tint*(.68+.26*v.color.a+.035*gust),VeilMist(p));
                UNITY_TRANSFER_FOG(o,o.pos);
                return o;
            }
            half4 frag(v2f i):SV_Target {
                half4 c=tex2D(_MainTex,i.uv);
                clip(c.a-.27);
                // Perspective clip w is eye depth. Thin only the cards between the
                // lens and Daniel, keeping the tree silhouette behind him intact.
                if (i.depth < 3.65) {
                    float edge = smoothstep(.45, 1.1, length((i.pos.xy / _ScreenParams.xy - .5) * 2));
                    float visible = smoothstep(lerp(2.9, 1.25, edge), lerp(3.65, 2.25, edge), i.depth);
                    float threshold = frac(52.982 * frac(dot(floor(i.pos.xy), float2(.06711056, .00583715))));
                    clip(visible - max(.0001, threshold));
                }
                c.rgb=lerp(c.rgb*i.tint.rgb,unity_FogColor.rgb,i.tint.a);
                UNITY_APPLY_FOG(i.fogCoord,c);
                return half4(c.rgb,1);
            }
            ENDCG
        }
    }
}
