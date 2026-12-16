Shader "MistAndEcho/Gardens/Orchard"
{
    Properties { _Grain("Weathered wood", 2D) = "gray" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Cull Off
        Pass
        {
            Name "Orchard"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_Grain);
            SAMPLER(sampler_Grain);
            struct Attributes
            {
                float4 position : POSITION;
                float3 normal : NORMAL;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 clip : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                float3 uvFog : TEXCOORD2;
                half4 color : COLOR;
            };
            Varyings Vert(Attributes v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Varyings o;
                o.world = TransformObjectToWorld(v.position.xyz);
                o.clip = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(v.normal);
                o.uvFog = float3(v.uv, ComputeFogFactor(o.clip.z));
                o.color = v.color;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                half3 n = SafeNormalize(i.normal);
                half3 eye = GetWorldSpaceNormalizeViewDir(i.world);
                n *= dot(n,eye) < 0 ? -1 : 1;
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
                half3 tint = SRGBToLinear(i.color.rgb);
                half mode = i.color.a * 255;
                half3 grain = SAMPLE_TEXTURE2D(_Grain,sampler_Grain,i.uvFog.xy).rgb;
                half side = saturate(dot(n,sun.direction) * .68 + .32);
                half3 diffuse = half3(.61,.65,.71) * (.66 + .33*n.y)
                              + half3(.76,.71,.65)*side*lerp(.36,1,sun.shadowAttenuation);
                if (mode > .5 && mode < 1.5)
                {
                    tint *= .46 + grain.r*1.04;
                    tint = lerp(tint,half3(.132,.157,.142),grain.g*.35);
                    tint *= .72 + .28*smoothstep(.15,.83,i.world.y);
                }
                else if (mode >= 1.5 && mode < 2.5)
                {
                    tint *= .66 + grain.b*.67;
                    diffuse = .54 + .47 * diffuse;
                }
                else if (mode >= 2.5 && mode < 3.5)
                {
                    diffuse += half3(.068,.073,.079);
                }
                if (mode < 1.5 || mode >= 2.5)
                {
                    half value = dot(tint,half3(.2126,.7152,.0722));
                    tint = lerp(tint,value*half3(.91,.97,1),.46);
                }
                return half4(MixFog(tint*diffuse,i.uvFog.z),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
