Shader "Stilstill/Imprint"
{
    Properties { _MainTex ("Chalk", 2D)="white" {} }
    SubShader {
        Tags { "Queue"="Transparent-10" "RenderType"="Transparent" }
        Pass {
            ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha Offset -1, -1
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _Mark; // age, lifetime, ink (1 child, 2 chalk), pressure
            half4 frag(v2f_img i):SV_Target {
                float2 p = (i.uv-.5)*2;
                half age = _Mark.x;
                half fade = 1-smoothstep(_Mark.y*.46,_Mark.y,age);
                float2 g = floor(i.uv*float2(96,164));
                half grit = frac(52.982 * frac(dot(g,float2(.06711056,.00583715))));
                if (_Mark.z > 1.5) {
                    half ink = tex2D(_MainTex,i.uv).a;
                    half stroke = 1-smoothstep(age*.61,age*.61+.1,i.uv.x);
                    return half4(.93,.88,.69,ink*fade*stroke*(.56+.42*grit));
                }
                half toe = length(float2(p.x*1.3,(p.y-.34)*1.75));
                half heel = max(abs(p.x)*1.74,abs(p.y+.61)*3.45);
                half sole = 1-smoothstep(.87,1,min(toe,heel)+grit*.08);
                half tread = smoothstep(.18,.24,abs(frac(p.y*5.5+abs(p.x)*.86)-.5));
                half child = _Mark.z;
                half rim = smoothstep(.71,.89,min(toe,heel));
                half3 col = lerp(half3(.045,.048,.045),half3(.69,.58,.41),child*exp(-age*.12));
                col += half3(.43,.48,.54)*rim*(.62+.38*grit);
                return half4(col,sole*fade*(.39+.38*tread)*(.76+.24*grit)*_Mark.w);
            }
            ENDCG
        }
    }
}
