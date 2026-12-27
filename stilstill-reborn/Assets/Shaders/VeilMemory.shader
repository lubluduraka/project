// Память не прозрачная и не голубая. Она складывается из зерна, теплеет по краям
// и проступает волной от того, кто вспоминает.
Shader "Stilstill/VeilMemory"
{
    Properties
    {
        _MainTex ("Фактура", 2D) = "white" {}
        _Color ("Цвет", Color) = (1,1,1,1)
        _Tiles ("Повторов на метр (0 = UV модели)", Float) = 0
        _Presence ("Присутствие", Range(0,1.3)) = 1
        _Amber ("Янтарь", Range(0,1)) = .5
        _Cold ("Нестабильность", Range(0,1)) = 0
        _Fade ("Растворение снизу, м", Float) = 0
        _Sway ("Дыхание", Range(0,.03)) = 0
        [Enum(UnityEngine.Rendering.CompareFunction)] _Test ("Глубина", Float) = 4
        _Steady ("Не ждёт волны", Range(0,1)) = 0
        _Mirror ("Отражение под водой", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="AlphaTest+20" "RenderType"="TransparentCutout" "DisableBatching"="True" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            ZTest [_Test]
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            sampler2D _MainTex;
            half4 _Color;
            float _Tiles, _Presence, _Amber, _Cold, _Fade, _Sway, _Mirror, _Steady, _Glow;
            float4 _EchoWave;   // центр и радиус волны
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 world:TEXCOORD1; float3 n:TEXCOORD2; half4 tint:COLOR; float foot:TEXCOORD3; UNITY_FOG_COORDS(4) };
            float hash(float2 p) { return frac(sin(dot(p,float2(41.3,289.1)))*43758.5); }
            v2f vert(appdata_full v)
            {
                v2f o;
                float3 pivot = unity_ObjectToWorld._m03_m13_m23;
                float3 world = mul(unity_ObjectToWorld,v.vertex).xyz;
                float high = saturate((world.y-pivot.y)*.7);
                world.x += _Sway*high*sin(_Time.y*1.1+pivot.z*3);
                world.z += _Sway*high*cos(_Time.y*.83+pivot.x*2)*.6;
                // Ложное эхо рвётся по горизонтали: строка не помнит, где стояла.
                float slip = hash(float2(floor(world.y*11),floor(_Time.y*9)));
                world.x += _Cold*(slip>.86 ? (slip-.93)*2.4 : 0);
                o.world = world;
                o.pos = mul(UNITY_MATRIX_VP,float4(world,1));
                o.n = UnityObjectToWorldNormal(v.normal);
                o.tint = _Color*v.color;
                o.foot = world.y-pivot.y;
                o.uv = v.texcoord.xy;
                if (_Tiles>0) {
                    float3 n = abs(v.normal), p = v.vertex.xyz;
                    o.uv = (n.y>.7 ? p.xz : n.x>.7 ? p.zy : p.xy)*_Tiles+.5;
                }
                UNITY_TRANSFER_FOG(o,o.pos);
                return o;
            }
            half4 frag(v2f i) : SV_Target
            {
                float3 toEye = _WorldSpaceCameraPos-i.world;
                float range = length(toEye);
                float3 view = toEye/range, n = normalize(i.n);
                float front = lerp(_EchoWave.w-distance(i.world,_EchoWave.xyz),99,_Steady);
                float seen = saturate(front*.8)*_Presence;
                if (_Fade>0) seen *= saturate(i.foot/_Fade+.14);
                // Мелкое зерно живёт, но не мельтешит: шаг четыре раза в секунду.
                float2 cell = floor(i.pos.xy);
                float grain = frac(dot(cell,float2(.75487766,.56984029))+floor(_Time.y*4)*.618);
                seen *= smoothstep(.35,1.1,range);
                clip(seen-grain*.98-.01);
                half3 tex = tex2D(_MainTex,i.uv).rgb*i.tint.rgb;
                half up = n.y*.5+.5;
                half3 ambient = lerp(unity_AmbientGround.rgb,unity_AmbientSky.rgb,up)*.55+half3(.235,.22,.20);
                half3 l = _WorldSpaceLightPos0.xyz;
                half3 lit = tex*(ambient+_LightColor0.rgb*.4*saturate(dot(n,l)));
                half rim = pow(1-saturate(abs(dot(view,n))),2.4);
                half3 warm = half3(1,.66,.30), ice = half3(.50,.70,.80);
                half3 edge = lerp(warm,ice,_Cold);
                lit = lerp(lit,dot(lit,half3(.3,.59,.11))*edge*1.35,.16+.55*_Cold);
                lit += edge*rim*(.16+.52*_Amber);
                lit += warm*exp(-abs(front)*3.2)*.75*(1-_Cold);
                lit *= (1-.5*_Mirror)*(1+_Glow);
                half4 c = half4(lit,1);
                UNITY_APPLY_FOG(i.fogCoord,c);
                return c;
            }
            ENDCG
        }
    }
}
