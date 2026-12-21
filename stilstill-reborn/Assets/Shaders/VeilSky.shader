Shader "Stilstill/VeilSky"
{
    Properties {
        _MainTex ("Облака",2D)="gray" {}
        _HorizonColor ("Туман",Color)=(.58,.59,.63,1)
    }
    SubShader {
        Tags { "Queue"="Background" "RenderType"="Background" }
        Cull Front ZWrite Off
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct v2f { float4 vertex:SV_POSITION; float3 ray:TEXCOORD0; };
            sampler2D _MainTex;
            half4 _HorizonColor;
            v2f vert(appdata_base v) {
                v2f o;
                o.vertex=UnityObjectToClipPos(v.vertex);
                o.ray=mul(unity_ObjectToWorld,v.vertex).xyz-_WorldSpaceCameraPos;
                return o;
            }
            half4 frag(v2f i):SV_Target {
                float3 d=normalize(i.ray);
                float2 p=d.xz/(max(0,d.y)+.22);
                float2 wind=float2(.002,.00028)*_Time.y;
                float clouds=tex2D(_MainTex,p*.13+wind).r*.77+tex2D(_MainTex,p*.41+wind*1.6).r*.23;
                half openSky=smoothstep(.22,.76,clouds);
                half glow=pow(saturate(dot(d,normalize(float3(-.45,.31,1)))),7);
                half3 sky=lerp(half3(.20,.24,.31),half3(.69,.7,.73),openSky);
                sky+=half3(.33,.26,.18)*glow*(.36+.65*openSky);
                return half4(lerp(_HorizonColor.rgb,sky,smoothstep(.008,.29,d.y)),1);
            }
            ENDCG
        }
    }
}
