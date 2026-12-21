Shader "MistAndEcho/Shore/Winter sedge"
{
    Properties
    {
        _Root ("Root", Color) = (.17,.17,.17,1)
        _Tip ("Dry blade", Color) = (.43,.41,.36,1)
        _WindStrength ("West wind", Range(0,.15)) = .062
        _WindSpeed ("Gust speed", Range(0,4)) = 1.65
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _Root, _Tip;
            float _WindStrength, _WindSpeed;
        CBUFFER_END
        struct Attributes { float3 pos : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct Varyings
        {
            float4 pos : SV_POSITION;
            float3 world : TEXCOORD0;
            half height : TEXCOORD1;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };
        Varyings Vert(Attributes input)
        {
            UNITY_SETUP_INSTANCE_ID(input);
            Varyings o;
            UNITY_TRANSFER_INSTANCE_ID(input, o);
            float3 p = TransformObjectToWorld(input.pos);
            // The three meshes have atlas UVs, not root-to-tip UVs. Bend in metres.
            float h = max(0, input.pos.y - .035);
            float t = _Time.y * _WindSpeed;
            float phase = dot(p.xz, float2(.45,-.086)) + t;
            float gust = sin((p.x-p.z)*.76 + t*1.37) * cos(phase*.43);
            float bend = (.35 + .65*sin(phase) + .58*gust) * _WindStrength * h * saturate(h*3) * 1.8;
            p.xz += float2(-1,.19)*bend;
            p.y -= abs(bend)*.18;
            o.world = p;
            o.pos = TransformWorldToHClip(p);
            o.height = smoothstep(0,.44,h);
            return o;
        }
        half4 Depth(Varyings i) : SV_Target { return 0; }
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma editor_sync_compilation
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
                half3 col = lerp(_Root.rgb,_Tip.rgb,i.height);
                col *= SampleSH(half3(0,1,0)) + .75 * sun.color * sun.shadowAttenuation;
                float z = max(0,-TransformWorldToView(i.world).z-_ProjectionParams.y);
                return half4(MixFog(col,ComputeFogFactorZ0ToFar(z)),1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Depth
            #pragma editor_sync_compilation
            #pragma multi_compile_instancing
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Depth
            #pragma editor_sync_compilation
            #pragma multi_compile_instancing
            ENDHLSL
        }
    }
    Fallback Off
}
