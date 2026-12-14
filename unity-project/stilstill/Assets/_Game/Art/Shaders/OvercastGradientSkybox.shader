Shader "MistAndEcho/OvercastGradientSkybox"
{
    Properties
    {
        _TopColor ("Top Color (OvercastSky)", Color) = (0.3529412, 0.3882353, 0.4235294, 1)
        _HorizonColor ("Horizon Color (FogMist)", Color) = (0.49411765, 0.5294118, 0.5568628, 1)
        _BottomColor ("Bottom Color (Mist Ground Bounce)", Color) = (0.435, 0.467, 0.490, 1)
        _SkyExponent ("Sky Gradient Exponent", Range(0.2, 4.0)) = 1.15
        _HorizonHeight ("Horizon Height Offset", Range(-0.2, 0.2)) = 0.0
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Background"
            "RenderType" = "Background"
            "PreviewType" = "Skybox"
        }

        Cull Off
        ZWrite Off

        Pass
        {
            Name "OvercastGradientSkybox"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _TopColor;
                half4 _HorizonColor;
                half4 _BottomColor;
                half _SkyExponent;
                half _HorizonHeight;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 viewDirWS  : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.viewDirWS = input.positionOS.xyz;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half3 dir = normalize(half3(input.viewDirWS));
                half y = dir.y - _HorizonHeight;

                half upFactor = y > 0.0h ? pow(saturate(y), _SkyExponent) : 0.0h;
                half downFactor = saturate(-y * 2.0h);

                half3 skyColor = lerp(_HorizonColor.rgb, _TopColor.rgb, upFactor);
                half3 finalColor = lerp(skyColor, _BottomColor.rgb, downFactor);

                return half4(finalColor, 1.0h);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
