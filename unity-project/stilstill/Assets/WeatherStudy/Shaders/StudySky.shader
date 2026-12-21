Shader "MistAndEcho/WeatherStudy/Sky"
{
    Properties
    {
        _Zenith("Cloud ceiling", Color) = (.26,.27,.33,1)
        _Haze("Sea mist", Color) = (.64,.65,.69,1)
        _Wind("Cloud drift", Range(0,.1)) = .012
        _Contrast("Cloud contrast", Range(0,2)) = .7
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Background" "RenderType"="Background" }
        Cull Front ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Assets/_Game/Art/Shaders/ShoreNoise.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Zenith, _Haze;
                float _Wind, _Contrast;
            CBUFFER_END
            struct Sky { float4 clip:SV_POSITION; float3 ray:TEXCOORD0; };
            Sky Vert(float3 p:POSITION)
            {
                Sky o;
                o.clip = TransformObjectToHClip(p);
                o.ray = TransformObjectToWorld(p) - _WorldSpaceCameraPos;
                return o;
            }
            half4 Frag(Sky i):SV_Target
            {
                float3 d = normalize(i.ray);
                float2 uv = d.xz * (2.1 / (.25 + max(d.y,0))) + float2(_Time.y*_Wind,0);
                float cloud = fbm(uv);
                float noise = .68*cloud + .32*fbm(uv*2.7 + cloud*1.35);
                float h = smoothstep(-.042,.424,d.y + (noise-.5)*.38);
                float3 sky = lerp(_Haze.rgb,_Zenith.rgb,h);
                sky *= 1 + (noise-.5)*_Contrast*smoothstep(0,.2,d.y);
                return half4(sky,1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
