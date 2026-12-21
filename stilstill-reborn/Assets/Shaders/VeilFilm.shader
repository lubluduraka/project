Shader "Stilstill/VeilFilm"
{
    Properties {
        _MainTex ("Кадр", 2D) = "white" {}
        _Rows ("Высота кадра", Range(240,1080)) = 432
        _Amount ("Интенсивность VHS", Range(0,1)) = .52
    }
    SubShader {
        Cull Off ZWrite Off ZTest Always
        Pass {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float _Rows, _Amount;
            float hash(float2 p) {
                float3 q = frac(p.xyx * float3(.1031,.103,.0973));
                q += dot(q,q.yzx+33.33);
                return frac((q.x+q.y)*q.z);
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
                float2 v = uv-.5;
                c = (c-.32)*1.055+.32;
                c *= 1-dot(v,v)*.53;
                c += _Amount*((hash(px+t)-.5)*.084 + (hash(float2(px.y,t))-.5)*.016 - fmod(px.y,2)*.012);
                return half4(c,1);
            }
            ENDCG
        }
    }
}
