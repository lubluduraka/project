Shader "Stilstill/VeilMatte"
{
    Properties
    {
        _MainTex ("Фактура", 2D) = "white" {}
        _Color ("Цвет", Color) = (1,1,1,1)
        _Tiles ("Повторов на метр (0 = UV модели)", Float) = 0
        _Relief ("Рельеф", Range(0,0.12)) = 0
        _Sheen ("Блеск", Range(0,1)) = 0
        _Rain ("Маска воды", Range(0,1)) = 0
        _Flow ("Скорость течения", Range(0,1)) = 0
        _Glow ("Самосвечение", Range(0,1.5)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "DisableBatching"="True" }
        CGINCLUDE
        #include "UnityCG.cginc"
        #include "Lighting.cginc"
        #include "AutoLight.cginc"
        sampler2D _MainTex;
        half4 _Color;
        float _Tiles, _Glow, _Relief, _Sheen, _Rain, _Flow;
        struct Varyings {
            float4 pos : SV_POSITION;
            float2 uv : TEXCOORD0;
            float3 normal : TEXCOORD1;
            float3 world : TEXCOORD2;
            half4 tint : COLOR;
            UNITY_FOG_COORDS(3)
            SHADOW_COORDS(4)
        };
        Varyings vert(appdata_full v)
        {
            Varyings o;
            o.pos = UnityObjectToClipPos(v.vertex);
            o.world = mul(unity_ObjectToWorld,v.vertex).xyz;
            o.normal = UnityObjectToWorldNormal(v.normal);
            o.tint = _Color * v.color;
            o.uv = v.texcoord.xy;
            // Масштаб досок и камня не зависит от размеров стены.
            if (_Tiles > 0) {
                float3 p = v.vertex.xyz * float3(length(unity_ObjectToWorld._m00_m10_m20),length(unity_ObjectToWorld._m01_m11_m21),length(unity_ObjectToWorld._m02_m12_m22));
                float3 n = abs(v.normal);
                o.uv = (n.y > .7 ? p.xz : n.x > .7 ? p.zy : p.xy) * _Tiles + .5;
            }
            UNITY_TRANSFER_FOG(o,o.pos);
            TRANSFER_SHADOW(o);
            return o;
        }
        half4 frag(Varyings i) : SV_Target
        {
            half3 n = normalize(i.normal);
            half3 l = normalize(UnityWorldSpaceLightDir(i.world));
            UNITY_LIGHT_ATTENUATION(atten, i, i.world);
            float2 uv=i.uv+_Time.y*_Flow*float2(.021,.11);
            half3 sampleRGB=tex2D(_MainTex,uv).rgb;
            half3 tex=sampleRGB*i.tint.rgb;
            half h=dot(sampleRGB,half3(.24,.67,.09));
            // Восстановление рельефа по перепадам яркости, в том числе на объединённых сетках без тангентов.
            float3 dx=ddx(i.world), dy=ddy(i.world);
            float3 a=cross(dy,n), b=cross(n,dx);
            float det=dot(dx,a);
            float3 slope=(ddx(h)*a+ddy(h)*b)*sign(det)/max(1e-7,abs(det));
            half wet=_Rain*i.tint.a;
            float3 eye=UnityWorldSpaceViewDir(i.world);
            float dist=length(eye);
            half3 view=normalize(eye);
            n=normalize(n-slope*_Relief*(1-.83*wet)*saturate(1-dist/28));
            half shine=saturate(_Sheen+wet*.8);
            half spec=pow(saturate(dot(n,normalize(l+view))),lerp(17,89,shine))*shine;
            tex*=1-wet*.23;
            #if defined(UNITY_PASS_FORWARDADD)
                half3 light = _LightColor0.rgb * atten * (.18 + .82*saturate(dot(l,n)));
            #else
                half3 light = half3(.51,.56,.63) * (.96 + .24*n.y) + _Glow;
                light += _LightColor0.rgb * atten * (.06 + .50*saturate(dot(l,n)));
            #endif
            half3 lit=tex*light+_LightColor0.rgb*atten*spec*.34;
            #if !defined(UNITY_PASS_FORWARDADD)
                half horizon=pow(1-saturate(dot(view,n)),3);
                half3 reflection=half3(.52,.56,.61)*(.58+.42*atten);
                half pool=smoothstep(.35,.68,wet+.54*(h-.78));
                lit=lerp(lit,reflection,shine*(.04+.48*horizon)+pool*.21);
            #endif
            half4 result = half4(lit,1);
            UNITY_APPLY_FOG(i.fogCoord,result);
            return result;
        }
        ENDCG
        Pass {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #pragma multi_compile_fog
            ENDCG
        }
        Pass {
            Tags { "LightMode"="ForwardAdd" }
            Blend One One
            ZWrite Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdadd
            #pragma multi_compile_fog
            ENDCG
        }
        UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
    }
}
