Shader "Stilstill/SchoolGlass" {
 Properties { _Color ("Glass", Color) = (.35,.39,.45,.25) }
 SubShader {
  Tags { "Queue"="Transparent-10" "RenderType"="Transparent" }
  ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
  Pass {
   CGPROGRAM
   #include "UnityCG.cginc"
   #include "../../../Shaders/SchoolGesture.cginc"
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fog
   half4 _Color;
   struct v2f {float4 pos:SV_POSITION;float3 world:TEXCOORD0; float3 n:TEXCOORD1; UNITY_FOG_COORDS(2) };
   v2f vert(appdata_base v){v2f o;ApplySchoolGesture(v.vertex,v.normal);o.pos=UnityObjectToClipPos(v.vertex);o.world=mul(unity_ObjectToWorld,v.vertex).xyz;o.n=UnityObjectToWorldNormal(v.normal);UNITY_TRANSFER_FOG(o,o.pos);return o;}
   half4 frag(v2f i):SV_Target {
    float a=abs(dot(i.n,normalize(_WorldSpaceCameraPos-i.world)));
    float f=pow(1-a,3);float streak=frac(sin(floor((i.world.x+i.world.z)*91.0))*343.57);
    half4 c=half4(_Color.rgb+f*.23+streak*.06,_Color.a+f*.37+.09*step(.96,streak));
    UNITY_APPLY_FOG(i.fogCoord,c);return c;
   }
   ENDCG
  }
 }
}
