// Вещь, которую отголосок возвращает на место: тёплое дерево и железо, собранные из зерна, а не чертёж.
Shader "Stilstill/VeilEcho"
{
    Properties { _Color ("Цвет", Color) = (.7,.78,.72,.35) }
    SubShader
    {
        Tags { "Queue"="AlphaTest+20" "RenderType"="TransparentCutout" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            struct v2f { float4 pos:SV_POSITION; float3 world:TEXCOORD0; float3 n:TEXCOORD1; float3 p:TEXCOORD2; float3 on:TEXCOORD3; UNITY_FOG_COORDS(4) };
            half4 _Color;
            float4 _EchoWave;
            float hash(float2 p) { return frac(sin(dot(p,float2(41.3,289.1)))*43758.5); }
            float noise(float2 p)
            {
                float2 i = floor(p), f = frac(p); f *= f*(3-2*f);
                return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);
            }
            v2f vert(appdata_base v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld,v.vertex).xyz;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.n = UnityObjectToWorldNormal(v.normal);
                // Размер вещи, а не её масштаб: волокно одинаковое на доске и на ручке.
                o.p = v.vertex.xyz*float3(length(unity_ObjectToWorld._m00_m10_m20),length(unity_ObjectToWorld._m01_m11_m21),length(unity_ObjectToWorld._m02_m12_m22));
                o.on = abs(v.normal);
                UNITY_TRANSFER_FOG(o,o.pos);
                return o;
            }
            half4 frag(v2f i) : SV_Target
            {
                float3 view = normalize(_WorldSpaceCameraPos-i.world), n = normalize(i.n);
                float front = _EchoWave.w-distance(i.world,_EchoWave.xyz);
                // Плотность берётся из цвета материала: кромка держится крепче, тело просвечивает.
                float seen = saturate(front*.8)*saturate(.66+_Color.a*.72);
                float2 cell = floor(i.pos.xy);
                float grain = frac(dot(cell,float2(.75487766,.56984029))+floor(_Time.y*4)*.618);
                clip(seen-grain*.98-.01);
                float2 q = i.on.y>.6 ? i.p.xz : i.on.x>.6 ? i.p.zy : i.p.xy;
                float3 size = float3(length(unity_ObjectToWorld._m00_m10_m20),length(unity_ObjectToWorld._m01_m11_m21),length(unity_ObjectToWorld._m02_m12_m22));
                float2 span = i.on.y>.6 ? size.xz : i.on.x>.6 ? size.zy : size.xy;
                float2 longways = span.x>span.y ? q.yx : q;
                float fibre = noise(float2(longways.x*34,longways.y*2.3))*.62+noise(float2(longways.x*95,longways.y*7))*.38;
                half3 wood = lerp(half3(.17,.135,.10),half3(.47,.385,.285),smoothstep(.15,.85,fibre));
                wood *= .78+.44*noise(q*2.3+7);
                half3 l = _WorldSpaceLightPos0.xyz;
                half3 ambient = lerp(unity_AmbientGround.rgb,unity_AmbientSky.rgb,n.y*.5+.5)*.7+half3(.23,.215,.19);
                // A stripe of the late light passes across the doors. Keep the handle legible
                // against the louvres even when both share the same wood material.
                half stripe = 1-smoothstep(.15,.55,abs(i.world.y + (i.world.x-4.5)*.54 - 1.14));
                half brass = smoothstep(.32,.39,_Color.a);
                wood = lerp(wood,half3(.81,.54,.24)*(.86+.26*fibre),brass);
                half3 lit = wood*(ambient+_LightColor0.rgb*.45*saturate(dot(n,l))+half3(.68,.42,.18)*stripe+.6*brass);
                half rim = pow(1-saturate(abs(dot(view,n))),2.6);
                half3 warm = half3(1,.66,.30);
                lit += warm*(rim*.30+_Color.a*.05);
                lit += warm*exp(-abs(front)*3.2)*.8;
                half4 c = half4(lit,1);
                UNITY_APPLY_FOG(i.fogCoord,c);
                return c;
            }
            ENDCG
        }
    }
}
