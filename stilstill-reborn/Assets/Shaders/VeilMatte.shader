Shader "Stilstill/VeilMatte"
{
    Properties
    {
        _MainTex ("Фактура", 2D) = "white" {}
        _Color ("Цвет", Color) = (1,1,1,1)
        _Tiles ("Повторов на метр (0 = UV модели)", Float) = 0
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
        float _Tiles, _Glow;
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
            half3 tex = tex2D(_MainTex,i.uv).rgb * i.tint.rgb;
            #if defined(UNITY_PASS_FORWARDADD)
                half3 light = _LightColor0.rgb * atten * (.18 + .82*saturate(dot(l,n)));
            #else
                half3 light = half3(.61,.63,.67) * (.93 + .22*n.y) + _Glow;
                light += _LightColor0.rgb * atten * (.08 + .32*saturate(dot(l,n)));
            #endif
            half4 result = half4(tex * light,1);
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
