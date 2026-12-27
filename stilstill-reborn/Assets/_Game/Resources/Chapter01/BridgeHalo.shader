Shader "Stilstill/BridgeHalo"
{
 Properties { _Age ("Time", Float) = 0
              _Dir ("Direction", Float) = 1 _Origin ("Centre", Float) = 0 }
 SubShader
 {
  Tags { "RenderType"="Transparent" "Queue"="Transparent+7" "DisableBatching"="True" }
  // Local additive falloff around the long axis of each plank or rail.
  Pass
  {
   Cull Back ZWrite Off Blend One One
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex haloVert
   #pragma fragment haloFrag
   #include "UnityCG.cginc"
   float _Age, _Dir, _Origin, _Dissolve;
   struct Halo { float4 pos:SV_POSITION; float3 world:TEXCOORD0; float3 halfAxis:TEXCOORD1; float2 radius:TEXCOORD2; };
   Halo haloVert(appdata_base v) {
     Halo o;
     float3 x=unity_ObjectToWorld._m00_m10_m20;
     float3 y=unity_ObjectToWorld._m01_m11_m21;
     float3 z=unity_ObjectToWorld._m02_m12_m22;
     float3 axis=length(x)>length(y)?x:y;
     bool plank=length(z)>1;
     o.halfAxis=.5*(plank?z:axis);
     float radius=plank?.58:.24;
     o.radius=float2(radius,plank?.21:.87);
     float3 expand=normalize(x)*sign(v.vertex.x)+normalize(y)*sign(v.vertex.y)+normalize(z)*sign(v.vertex.z);
     o.world=mul(unity_ObjectToWorld,v.vertex).xyz+radius*expand;
     o.pos=UnityWorldToClipPos(o.world);
     return o;
   }
   float4 haloFrag(Halo i):SV_Target {
     float3 center=unity_ObjectToWorld._m03_m13_m23;
     float3 ray=normalize(i.world-_WorldSpaceCameraPos);
     float3 offset=center-_WorldSpaceCameraPos;
     float3 axis=i.halfAxis-ray*dot(ray,i.halfAxis);
     float u=clamp(-dot(offset,axis)/max(.00001,dot(axis,axis)),-1.,1.);
     float3 delta=offset+i.halfAxis*u;
     float3 radial=delta-ray*dot(delta,ray);
     float d2=dot(radial,radial)/(i.radius.x*i.radius.x);
     float front=exp(-7*abs(_Age-3.15-1.22*(1+_Dir*(center.x-_Origin)/1.69)));
     float glow=(.52*exp(-5*d2)+.48*exp(-24*d2))*(.27+.18*front)*i.radius.y;
     float order=saturate(.5-_Dir*(center.x-_Origin)/3.375);
     float start=i.radius.y<.5 ? .16+.42*order : 0;
     glow*=1-smoothstep(start,start+.36,_Dissolve);
     return float4(float3(1,.52,.20)*glow*.20,0);
   }
   ENDCG
  }
 }
}
