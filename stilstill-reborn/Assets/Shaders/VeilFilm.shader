Shader "Stilstill/VeilFilm"
{
    Properties {
        _MainTex ("Кадр", 2D) = "white" {}
        _Rows ("Высота кадра", Range(240,1440)) = 900
        _Amount ("Интенсивность VHS", Range(0,1)) = .18
        _Contact ("Контактные тени", Range(0,1)) = .74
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
            float _Rows, _Amount, _Contact;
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
                float t = floor(_Time.y*15);
                float2 off = float2(.48*_Amount/res.x,0);
                half3 c = tex2D(_MainTex,uv).rgb;
                c.r = lerp(c.r,tex2D(_MainTex,uv+off).r,.42);
                c.b = lerp(c.b,tex2D(_MainTex,uv-off).b,.42);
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
                c=lerp(dot(c,half3(.24,.67,.09)),c,.91);
                c=(c-.32)*1.085+.32+half3(.002,.009,.018)*(1-saturate(c*3));
                c*=1-dot(v,v)*.58;
                c+=_Amount*((hash(px+t)-.5)*.084 + (hash(float2(px.y,t))-.5)*.016 - fmod(px.y,2)*.012);
                return half4(c,1);
            }
            ENDCG
        }
    }
}
