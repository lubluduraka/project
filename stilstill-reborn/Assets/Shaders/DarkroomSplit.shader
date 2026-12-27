Shader "Game/Darkroom/Split"
{
    Properties
    {
        _MainTex ("Print", 2D) = "white" {}
        _Separation ("Focus separation", Range(0,0.06)) = 0.02
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float _Separation;
            fixed4 frag(v2f_img i) : SV_Target
            {
                float2 d = float2(_Separation, 0);
                return (tex2D(_MainTex, saturate(i.uv-d)) + tex2D(_MainTex, saturate(i.uv+d))) * .5;
            }
            ENDCG
        }
        UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
    }
    Fallback "Unlit/Texture"
}
