Shader "Stilstill/VeilSky"
{
    Properties {
        _MainTex ("Облака",2D)="gray" {}
        _HorizonColor ("Туман",Color)=(.58,.59,.63,1)
        _ZenithTint ("Облака, тон",Color)=(1,1,1,1)
        _DawnColor ("Заря",Color)=(0,0,0,1)
        _DawnDir ("Откуда заря",Vector)=(0,0,1,0)
        _Cover ("Туман поверх неба",Range(0,1))=0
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
            float4 _ZenithTint, _DawnColor, _DawnDir;
            float _Cover;
            float4 _VeilWeather;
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
                float2 wind=float2(.0022,.00094)*_VeilWeather.z;
                half deck=tex2D(_MainTex,p*.105-wind).r;
                half wisps=tex2D(_MainTex,p*.33-wind*4.3+deck*.064).r;
                half openSky=smoothstep(.18,.83,deck*.72+wisps*.28);
                half glow=pow(saturate(dot(d,normalize(float3(-.45,.31,1)))),5);
                half3 sky=lerp(half3(.338,.33,.352),half3(.57,.565,.59),openSky);
                sky+=half3(.105,.094,.084)*glow*(.34+.66*openSky);
                sky*=lerp(.72,1.,smoothstep(.26,.64,unity_AmbientSky.b));
                sky*=_ZenithTint.rgb;
                float opening = _VeilWeather.y*(.24+.76*openSky);
                sky += half3(.28,.195,.075)*opening*(.36+.64*glow);
                sky *= lerp(half3(.94,1.,1.055),half3(1.,1.,1.),saturate(_VeilWeather.w+_VeilWeather.y));
                // Заря подсвечивает облака снизу и только со своей стороны: напротив неё небо ещё холодное.
                half side=saturate(dot(normalize(d.xz+1e-4),normalize(_DawnDir.xz+1e-4))*.5+.5);
                half low=exp(-max(0,d.y)*4.6);
                sky+=_DawnColor.rgb*pow(side,3)*low*(.35+.9*openSky);
                half3 rim=_HorizonColor.rgb+_DawnColor.rgb*pow(side,5)*.22;
                return half4(lerp(rim,sky,smoothstep(.008,.29,d.y)*(1-_Cover)),1);
            }
            ENDCG
        }
    }
}
