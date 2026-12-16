Shader "MistAndEcho/Menu/Beacon"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend One One
            ColorMask RGB
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float intensity : TEXCOORD1;
            };
            Varyings Vert(float3 vertex : POSITION)
            {
                Varyings o;
                float t = vertex.x + .5;
                float3 axis = TransformObjectToWorldDir(float3(0,0,1));
                float3 origin = TransformObjectToWorld(float3(0,0,0));
                float3 eye = GetWorldSpaceNormalizeViewDir(origin);
                float3 up = normalize(cross(axis, eye));
                float3 world = origin + axis * (t * 22) + up * vertex.y * (1.1 + 5.6 * t);
                o.position = TransformWorldToHClip(world);
                o.uv = float2(t, vertex.y * 2);
                o.intensity = .56 + .38 * dot(eye, axis);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float v = i.uv.y;
                float mist = exp2(-5 * i.uv.x) * (1 - smoothstep(.65,1,i.uv.x));
                float core = exp2(-14 * v * v) + .42 * exp2(-5 * v * v);
                return half4(half3(.54,.43,.28) * i.intensity * core * mist,0);
            }
            ENDHLSL
        }
    }
}
