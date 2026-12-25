Shader "Stilstill/SchoolMemory"
{
    Properties
    {
        _MainTex ("Paper", 2D) = "white" {}
        _Color ("Ink", Color) = (1,1,1,1)
        _Furniture ("Wood",Float) = 0
        _Level ("Height", Float) = 100
        _Strength ("Presence", Float) = 1
        _Warmth ("Amber", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" "DisableBatching"="True" }
        Pass
        {
            Cull Off
            CGPROGRAM
            #include "UnityCG.cginc"
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            sampler2D _MainTex;
            float _Furniture, _Level, _Strength, _Warmth;
            fixed4 _Color;
            struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 world:TEXCOORD1; float3 n:TEXCOORD2; UNITY_FOG_COORDS(3) };
            V vert(appdata_base input)
            {
                V o;
                o.pos = UnityObjectToClipPos(input.vertex);
                o.world = mul(unity_ObjectToWorld,input.vertex).xyz;
                o.n = UnityObjectToWorldNormal(input.normal);
                o.uv = input.texcoord;
                UNITY_TRANSFER_FOG(o,o.pos);
                return o;
            }
            fixed4 frag(V i):SV_Target
            {
                float noise = frac(dot(floor(i.pos.xy),float2(.75487766,.56984029)));
                float delta = _Level - i.world.y;
                clip(min(_Strength,delta*14+.5)-noise);
                half3 col = tex2D(_MainTex,i.uv).rgb*_Color.rgb;
                if (_Furniture>.5)
                {
                    float grain=sin(i.world.z*130+i.world.y*127+sin(i.world.x*3)*2);
                    col *= (.7+.28*normalize(i.n).y+.04*grain);
                }
                half3 amber = half3(1,.63,.24);
                col += amber*(.44*saturate(1-abs(delta)*15)+_Warmth);
                fixed4 result = fixed4(col,1);
                UNITY_APPLY_FOG(i.fogCoord,result);
                return result;
            }
            ENDCG
        }
    }
}