Shader "MistAndEcho/Prologue/WatchGlass"
{
    Properties
    {
        _Faces ("Portraits", 2D) = "white" {}
        _Lean ("Collar", Range(0,1)) = 0
        _Echo ("Memory", Range(0,1)) = 1
        _Dream ("Daylight", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "../ShoreNoise.hlsl"
            TEXTURE2D(_Faces); SAMPLER(sampler_Faces);
            CBUFFER_START(UnityPerMaterial)
                float _Lean, _Echo, _Dream;
            CBUFFER_END
            struct V { float4 position:SV_POSITION; float2 uv:TEXCOORD0; };
            V Vert(float3 positionOS:POSITION, float2 uv:TEXCOORD0)
            {
                V o; o.position=TransformObjectToHClip(positionOS); o.uv=uv; return o;
            }
            half4 Portrait(float2 uv,float which)
            {
                float2 q=clamp(uv,.002,.998);
                half4 c=SAMPLE_TEXTURE2D(_Faces,sampler_Faces,float2(.5*(q.x+which),q.y));
                c.a*=all(uv==saturate(uv)) ? 1:0;
                return c;
            }
            half4 Frag(V i):SV_Target
            {
                float2 q=i.uv;
                if(_Dream>.5)
                {
                    half4 boy=Portrait(q,1);
                    clip(boy.a-.48);
                    return half4(boy.rgb*float3(1.47,1.39,1.22)+float3(.025,.025,.02),1);
                }
                float2 p=q*2-1;
                float rain=noise2(q*float2(94,8)+float2(0,_Time.y*.38));
                float wear=noise2(q*float2(187,221));
                q.x+=p.x*(.033*p.x*p.x+.015*p.y*p.y)+.002*rain;
                half3 col=lerp(half3(.019,.028,.042), half3(.096,.14,.156),q.y);
                float2 ans=float2((q.x-.73)*1.31+.5,(q.y-.14)*1.35);
                ans.x+=_Lean*ans.y*.082;
                half4 second=Portrait(ans,1);
                col=lerp(col,second.rgb*.55,second.a*_Echo);
                float2 rye=float2((q.x-.28)*1.27+.5,(q.y-.04)*1.32);
                rye.y+=.078*_Lean*exp(-52*dot(rye-float2(.71,.34),rye-float2(.71,.34)));
                half4 first=Portrait(rye,0);
                col=lerp(col,first.rgb*.67,first.a);
                // The cuff follows the wrist from the edge of the mirror to Rye's turned-up collar.
                float2 hand=q-float2(.95-.51*_Lean,.025+.235*_Lean);
                hand.y+=hand.x*.49;
                float width=.054+hand.x*.15;
                if(hand.x>.064 && abs(hand.y)<width) col=lerp(col,half3(.056,.076,.067),_Echo);
                float fingers=length((hand-float2(.035,0))*float2(11,24));
                if(fingers<1) col=lerp(col,half3(.32,.186,.099)*(.8+.19*sin(hand.y*241)),_Echo);
                float edge=smoothstep(.72,1,max(abs(p.x),abs(p.y)));
                col*=float3(.76,.83,.94)*(.85-.61*edge+.14*wear);
                col+=float3(.066,.077,.081)*(.11+smoothstep(.72,.93,rain)+.6*edge);
                col+=float3(.23,.135,.048)*pow(saturate(1-length(p-float2(-.92,-.6))*.68),3);
                return half4(col,1);
            }
            ENDHLSL
        }
    }
}
