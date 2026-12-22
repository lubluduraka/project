Shader "Stilstill/VeilEcho"
{
    Properties { _Color ("Цвет", Color) = (.7,.78,.72,.35) }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct v2f { float4 pos:SV_POSITION; float3 grid:TEXCOORD0; float2 uv:TEXCOORD1; };
            half4 _Color;
            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.grid = mul(unity_ObjectToWorld,v.vertex).xyz * (1-abs(v.normal))*9;
                o.uv = v.texcoord.xy;
                return o;
            }
            half4 frag(v2f i) : SV_Target
            {
                float3 d = abs(frac(i.grid)-.5) / max(fwidth(i.grid),.0001);
                float gridLine = 1-saturate(min(min(d.x,d.y),d.z));
                float2 edge = min(i.uv,1-i.uv)/max(fwidth(i.uv),.0001);
                float rim = 1-saturate(min(edge.x,edge.y)*.45);
                // Несколько граней накладываются друг на друга: оставляем видимой стену за сеткой.
                half opacity=_Color.a*.32 + rim*.46 + gridLine*.24 + .018*sin(i.grid.y*13+_Time.y*4);
                return half4(_Color.rgb*.84, saturate(opacity));
            }
            ENDCG
        }
    }
}
