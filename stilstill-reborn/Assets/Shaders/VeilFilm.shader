Shader "Stilstill/VeilFilm"
{
    Properties {
        _MainTex ("Кадр", 2D) = "white" {}
        _Rows ("Высота кадра", Range(240,1440)) = 900
        _Amount ("Интенсивность VHS", Range(0,1)) = .18
        [HideInInspector] _Echo ("Echo", Range(0,1)) = 0
        [HideInInspector] _EchoStart ("Echo start", Float) = 0
        _Contact ("Контактные тени", Range(0,1)) = .74
        _Halation ("Ореол ламп", Range(0,1)) = .42
        _Dusk ("Сумерки", Range(0,1)) = .84
    }
    SubShader {
        Cull Off ZWrite Off ZTest Always
        Pass {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
            float4 _MainTex_TexelSize;
            float _Rows, _Amount, _Contact, _Halation, _Dusk, _Echo, _EchoStart;
            half warmLight(float2 uv) {
                half3 s=tex2D(_MainTex,saturate(uv)).rgb;
                return smoothstep(.70,.97,s.r)*smoothstep(.48,.83,s.g)*smoothstep(-.02,.16,s.r-s.b);
            }
            float hash(float2 p) {
                float3 q = frac(p.xyx * float3(.1031,.103,.0973));
                q += dot(q,q.yzx+33.33);
                return frac((q.x+q.y)*q.z);
            }
            float depthAt(float2 uv) { return LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture,uv)); }
            // Сравниваем парные точки по обе стороны пикселя: ровный склон не становится тенью.
            float contact(float2 uv, float2 delta, float depth, float radius) {
                float2 diff=depth-float2(depthAt(uv+delta),depthAt(uv-delta));
                float2 horizon=diff*rsqrt(radius*radius+diff*diff);
                horizon*=saturate(1-abs(diff)*1.6);
                return saturate(horizon.x+horizon.y-.08);
            }
            half4 frag(v2f_img i):SV_Target {
                float2 res = round(_MainTex_TexelSize.zw * min(1.,_Rows/_MainTex_TexelSize.w));
                float2 px = floor(i.uv*res);
                float2 uv = (px+.5)/res;
                half3 c = tex2D(_MainTex,uv).rgb;
                if (_Echo>0) {
                    float2 off = float2(.48*_Amount/res.x,0);
                    c.r = lerp(c.r,tex2D(_MainTex,uv+off).r,.42);
                    c.b = lerp(c.b,tex2D(_MainTex,uv-off).b,.42);
                }
                float2 depthUV=uv;
                #if UNITY_UV_STARTS_AT_TOP
                    if (_MainTex_TexelSize.y<0) depthUV.y=1-depthUV.y;
                #endif
                float z=depthAt(depthUV);
                if(z<24 && _Contact>0) {
                    float2 r=.5*float2(UNITY_MATRIX_P._m00,UNITY_MATRIX_P._m11)/max(z,1.0);
                    float shade=contact(depthUV,r*float2(.055,0),z,.055)+contact(depthUV,r*float2(0,.055),z,.055)
                        +contact(depthUV,r*float2(.102,.102),z,.144)+contact(depthUV,r*float2(.102,-.102),z,.144);
                    c*=1-min(.49,shade*.26)*_Contact*saturate(1-z/24);
                }
                float2 v=uv-.5;
                half y=dot(c,half3(.24,.67,.09));
                half lights=smoothstep(.35,.85,y);
                c=lerp(y,c,lerp(.87,.96,lights));
                // Мягкий контраст без обрезания деталей в тенях и светах.
                c+=c*(1-c)*(c-.36)*.48;
                c+=half3(.011,.019,.032)*(1-smoothstep(.05,.4,y));
                c*=lerp(half3(.97,.994,1.01),half3(1.02,1.,.966),lights);
                // Прижимаем серый дневной свет, сохраняя детали в тенях и свет ламп.
                half lamp=smoothstep(.64,.94,y)*smoothstep(-.04,.12,c.r-c.b);
                half mid=smoothstep(.025,.19,y);
                half3 dusk=lerp(dot(c,half3(.24,.67,.09)),c,.89);
                dusk*=lerp(.83,.69,mid)+.055*smoothstep(.32,.68,y);
                dusk+=half3(.012,.006,.003)*(1-lights);
                c=lerp(c,dusk,_Dusk*(1-lamp));
                if (_Halation>0 && z<35) {
                    float2 r=float2(_MainTex_TexelSize.w/_MainTex_TexelSize.z,1)*.005;
                    float2 d=r*float2(1,-1);
                    half glow=warmLight(uv+r)+warmLight(uv-r)+warmLight(uv+d)+warmLight(uv-d);
                    glow+=.6*(warmLight(uv+float2(r.x*2,0))+warmLight(uv-float2(r.x*2,0))
                             +warmLight(uv+float2(0,r.y*2))+warmLight(uv-float2(0,r.y*2)));
                    c+=half3(1.,.66,.35)*(1-c)*glow*(_Halation/6.4)*(1-smoothstep(25.,35.,z));
                }
                half edge=dot(v,v);
                if (_Echo>0) {
                    // A single warm front on entry; holding Q does not repeat it.
                    float elapsed=max(0.,_Time.y-_EchoStart);
                    half pulse=1-smoothstep(.02,.24,abs(length(v)-elapsed*1.28));
                    half3 memory=half3(1.13,.97,.74)*dot(c,half3(.24,.67,.09));
                    c=lerp(c,memory,.53*_Echo)+half3(.049,.021,.005)*_Echo;
                    c+=half3(.13,.069,.016)*(1-c)*_Echo*(pulse+edge);
                    float t=floor(_Time.y*15);
                    c+=_Amount*((hash(px+t)-.5)*.084+(hash(float2(px.y,t))-.5)*.016-fmod(px.y,2)*.012);
                }
                c*=1-edge*lerp(.54,.91,_Echo);
                return half4(c,1);
            }
            ENDCG
        }
    }
}
