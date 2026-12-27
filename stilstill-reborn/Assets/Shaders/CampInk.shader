Shader "Stilstill/Camp/Ink"
{
    Properties
    {
        _MainTex ("Font atlas", 2D) = "white" {}
        _Reflectance ("Paint reflectance", Range(0,2)) = 1.5
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Back
        ZTest LEqual
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "Lighting.cginc"

            sampler2D _MainTex;
            half _Reflectance;
            struct Varyings {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 ink : COLOR;
                UNITY_FOG_COORDS(1)
            };
            Varyings vert(appdata_full v)
            {
                Varyings o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                // TextMesh faces local -Z. Use the same diffuse light as the board, never GUI emission.
                half3 n = UnityObjectToWorldNormal(float3(0,0,-1));
                half3 light = unity_AmbientEquator.rgb + _LightColor0.rgb * (.055 + .53 * saturate(dot(n,_WorldSpaceLightPos0.xyz)));
                o.ink = half4(v.color.rgb * saturate(light * _Reflectance), v.color.a);
                UNITY_TRANSFER_FOG(o,o.pos);
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                half4 col = i.ink;
                col.a *= tex2D(_MainTex,i.uv).a;
                UNITY_APPLY_FOG(i.fogCoord,col);
                return col;
            }
            ENDCG
        }
    }
    Fallback Off
}
