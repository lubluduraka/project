Shader "Stilstill/RetroSky"
{
    Properties
    {
        _MainTex ("Sky Clouds", 2D) = "gray" {}
        _HorizonColor ("Horizon Color", Color) = (0.706, 0.706, 0.722, 1)
        _ZenithTint ("Sky Tint", Color) = (1, 1, 1, 1)
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Front
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float3 dir : TEXCOORD0;
            };

            sampler2D _MainTex;
            fixed4 _HorizonColor;
            fixed4 _ZenithTint;

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.dir = normalize(v.vertex.xyz);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float u = atan2(d.x, d.z) / (2.0 * 3.14159265) + 0.5;
                float v = saturate(d.y * 1.45);
                fixed4 sky = tex2D(_MainTex, float2(u, v)) * _ZenithTint;
                float horizonBlend = smoothstep(0.0, 0.22, d.y);
                return lerp(_HorizonColor, sky, horizonBlend);
            }
            ENDCG
        }
    }
    FallBack Off
}
