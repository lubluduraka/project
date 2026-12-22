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
            #include "UnityCG.cginc"
            #include "VeilAir.cginc"
            sampler2D _MainTex;
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half4 tint:COLOR; UNITY_FOG_COORDS(1) };
            v2f vert(appdata_full v) {
                v2f o;
                float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
                float t=_Time.y;
                float phase=dot(p.xz,float2(.71,.34));
                float wave=smoothstep(-.4,.95,sin(phase*.28-t*.82)+.35*sin(t*.43+p.z*.21));
                float gust=.23*sin(phase-t*1.35)+wave*(.85+.28*sin(p.z*2.7-t*3.1));
                p.xz+=v.color.a*float2(.115,.049)*gust;
                o.pos=mul(UNITY_MATRIX_VP,float4(p,1));
                o.uv=v.texcoord.xy;
                o.tint=half4(v.color.rgb*(.68+.26*v.color.a+.035*gust),VeilMist(p));
                UNITY_TRANSFER_FOG(o,o.pos);
                return o;
            }
            half4 frag(v2f i):SV_Target {
                half4 c=tex2D(_MainTex,i.uv);
                clip(c.a-.27);
                c.rgb=lerp(c.rgb*i.tint.rgb,unity_FogColor.rgb,i.tint.a);
                UNITY_APPLY_FOG(i.fogCoord,c);
                return half4(c.rgb,1);
            }
            ENDCG
        }
    }
}
