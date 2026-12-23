Shader "Stilstill/BridgeWood"
{
 Properties { _Age ("Time", Float) = 0
              _Dir ("Direction", Float) = 1 _Origin ("Centre", Float) = 0 }
 SubShader
 {
  Tags { "RenderType"="Opaque" "DisableBatching"="True" }
  Pass
  {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   float _Age, _Dir, _Origin;
   struct V {float4 pos:SV_POSITION; float3 local:TEXCOORD0; float3 normal:TEXCOORD1; float3 world:TEXCOORD2;};
   V vert(appdata_base v) {
     V o; o.pos=UnityObjectToClipPos(v.vertex); o.local=v.vertex.xyz;
     o.normal=UnityObjectToWorldNormal(v.normal); o.world=mul(unity_ObjectToWorld,v.vertex).xyz; return o;
   }
   float4 frag(V i):SV_Target {
     float3 n=normalize(i.normal);
     float3 view=normalize(_WorldSpaceCameraPos-i.world);
     float3 p=floor(i.local*float3(40,40,180));
     float grain=sin(p.x*15.1+p.y*5.7+sin(p.z*.11)+i.world.x*7);
     float shine=pow(1-saturate(dot(n,view)),4);
     float edge=smoothstep(.465,.5,max(abs(i.local.x),abs(i.local.z)))*saturate(n.y);
     float3 col=float3(.21,.138,.085)*(.65+.48*n.y+.14*grain);
     float contact=3.15+1.22*(1+_Dir*(unity_ObjectToWorld._m03-_Origin)/1.6875);
     float flash=exp(-9*abs(_Age-contact));
     bool board=length(unity_ObjectToWorld._m02_m12_m22)>1;
     float seam=board?smoothstep(.39,.49,abs(i.local.x)):0;
     col+=float3(1.55,.355,.035)*(.32+.26*shine+.42*edge+.78*flash+.14*pow(saturate(grain),8));
     if (board) {
       col *= lerp(.48,1.,saturate(n.y))*(1-.66*seam);
       float lip=smoothstep(.41,.5,i.local.x*sign(_Dir));
       col+=float3(1,.50,.12)*lip*(.22+.61*flash);
     }
     return float4(col,1);
   }
   ENDCG
  }
 }
}
