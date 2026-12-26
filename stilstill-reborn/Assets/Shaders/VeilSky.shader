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
                // The skybox view omits translation; the scene dome uses the regular camera view.
                o.ray=mul(UnityObjectToViewPos(v.vertex), (float3x3)UNITY_MATRIX_V);
                return o;
            }
            half4 frag(v2f i):SV_Target {
                float3 d=normalize(i.ray);
                float2 p=d.xz/(max(0,d.y)+.22);
                float2 wind=float2(.0022,.00094)*_Time.y;
                half deck=tex2D(_MainTex,p*.105-wind).r;
                half wisps=tex2D(_MainTex,p*.33-wind*4.3+deck*.064).r;
                half openSky=smoothstep(.18,.83,deck*.72+wisps*.28);
                half glow=pow(saturate(dot(d,normalize(float3(-.45,.31,1)))),5);
                half3 sky=lerp(half3(.338,.33,.352),half3(.57,.565,.59),openSky);
                sky+=half3(.105,.094,.084)*glow*(.34+.66*openSky);
                sky*=lerp(.72,1.,smoothstep(.26,.64,unity_AmbientSky.b));
                return half4(lerp(_HorizonColor.rgb,sky,smoothstep(.008,.29,d.y)),1);
            }
            ENDCG
        }
    }
}
