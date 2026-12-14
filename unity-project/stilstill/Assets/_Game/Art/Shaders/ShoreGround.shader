Shader "MistAndEcho/Shore Ground"
{
    Properties
    {
        _Beach ("Gravel", 2D)="white" {}
        _Moor ("Moor", 2D)="white" {}
        _Bump ("Stone normal",2D)="bump" {}
        _FieldNormal ("Field normal",2D)="bump" {}
        _Photo ("Surface texture",Range(0,1))=0
        _Gain ("Brightness",Float)=1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "ShoreNoise.hlsl"
            TEXTURE2D(_Beach); SAMPLER(sampler_Beach);
            TEXTURE2D(_Moor); SAMPLER(sampler_Moor);
            TEXTURE2D(_FieldNormal); TEXTURE2D(_Bump); SAMPLER(sampler_Bump);
            CBUFFER_START(UnityPerMaterial)
            float _Photo, _Gain;
            CBUFFER_END
            struct GroundVaryings { float4 clip:SV_POSITION;float3 world:TEXCOORD0;float3 normal:TEXCOORD1;float fog:TEXCOORD2; };
            GroundVaryings vert(float3 p:POSITION,float3 n:NORMAL)
            {
                GroundVaryings o;
                o.world=TransformObjectToWorld(p);
                o.clip=TransformWorldToHClip(o.world);
                o.normal=TransformObjectToWorldNormal(n);
                o.fog=ComputeFogFactor(o.clip.z);
                return o;
            }
            half4 frag(GroundVaryings i):SV_Target
            {
                float2 p=i.world.xz;
                float z=p.y;
                float x=(z>12 && z<192)?6*sin((z-12)*.06981317):0;
                float large=fbm(p*.24);
                float small=fbm(p*3.1);
                float grit=noise2(p*41);
                float d=abs(p.x-x+(large-.5)*1.38);
                float path=1-smoothstep(.72,2.1,d+small*1.1-.6);
                float beach=1-smoothstep(6,15,z+4*(large-.5));
                float shore=max(path,beach);
                float2 q=p+float2(small,large)*.065;
                float3 gravel=SAMPLE_TEXTURE2D(_Beach,sampler_Beach,q*.29).rgb;
                float3 field=SAMPLE_TEXTURE2D(_Moor,sampler_Moor,q*.057).rgb;
                float3 detail=lerp(gravel,field,saturate(.31+.58*large+.24*(1-shore)));
                float shade=dot(detail,float3(.212,.715,.073));
                float3 tone=lerp(float3(.131,.147,.122),float3(.09,.084,.08),path);
                tone=lerp(tone,float3(.114,.112,.119),beach);
                float variation=.55+.47*large+.36*small+.22*(grit-.5);
                float3 albedo=tone*variation*lerp(1,clamp((.55*shade+.45*detail)*4.6+.21,.32,2.7),_Photo);
                float wet=1-smoothstep(-8,-3,z+2*large);
                albedo*=1-.39*wet;
                float3 nrm=UnpackNormal(SAMPLE_TEXTURE2D(_Bump,sampler_Bump,q*.29));
                nrm=lerp(nrm,UnpackNormal(SAMPLE_TEXTURE2D(_FieldNormal,sampler_Bump,q*.057)),.7*(1-shore));
                half3 normalWS=normalize(i.normal+float3(nrm.x,0,nrm.y)*.45*_Photo);
                Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
                half3 lighting=half3(.4,.439,.49)+sun.color*saturate(dot(normalWS,sun.direction))*sun.shadowAttenuation*.64;
                InputData inputData=(InputData)0;
                inputData.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.clip);
                inputData.positionWS=i.world;
                uint count=GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(count)
                    Light lamp=GetAdditionalLight(lightIndex,i.world);
                    lighting+=lamp.color*lamp.distanceAttenuation*saturate(dot(normalWS,lamp.direction));
                LIGHT_LOOP_END
                return half4(MixFog(albedo*lighting*_Gain,ComputeFogFactorZ0ToFar(max(0,-TransformWorldToView(i.world).z-_ProjectionParams.y))),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}