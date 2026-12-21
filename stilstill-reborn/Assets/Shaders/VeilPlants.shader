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
            sampler2D _MainTex;
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half3 tint:COLOR; UNITY_FOG_COORDS(1) };
            v2f vert(appdata_full v) {
                v2f o;
                float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
                float t=_Time.y;
                float gust=sin(dot(p.xz,float2(.71,.34))+t*1.35)+.32*sin(p.z*2.7+t*3.1);
                p.xz+=v.color.a*float2(.088,.032)*gust;
                o.pos=mul(UNITY_MATRIX_VP,float4(p,1));
                o.uv=v.texcoord.xy;
                o.tint=v.color.rgb*(.82+.13*gust+.06*v.color.a);
                UNITY_TRANSFER_FOG(o,o.pos);
                return o;
            }
            half4 frag(v2f i):SV_Target {
                half4 c=tex2D(_MainTex,i.uv);
                clip(c.a-.27);
                c.rgb*=i.tint;
                UNITY_APPLY_FOG(i.fogCoord,c);
                return half4(c.rgb,1);
            }
            ENDCG
        }
    }
}
