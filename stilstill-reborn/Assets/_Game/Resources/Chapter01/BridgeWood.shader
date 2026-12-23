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
   float4 _Trail;
   float _Age, _Dir, _Origin, _Dissolve;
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
     if (board && _Trail.z>0) {
       float ahead=(_Dir*(_Origin-unity_ObjectToWorld._m03)-_Trail.x*_Trail.y);
       float light=exp(-3.2*abs(ahead-.32))*(.82+.18*sin(_Trail.w*9));
       col+=float3(1,.51,.12)*light*_Trail.z;
     }
     if (_Dissolve>0) {
       // A world-locked grain breaks the receding edge into small embers.
       float order=saturate(.5-_Dir*(unity_ObjectToWorld._m03-_Origin)/3.375);
       float railOrder=saturate(.5-_Dir*(i.world.x-_Origin)/3.77);
       float f=board?(_Dissolve-.16-.42*order)/.34:(_Dissolve-.17*railOrder)/.25;
       float3 cell=floor(i.local*float3(64,48,180));
       float noise=frac(sin(dot(cell,float3(12.37,33.71,7.29)))*4315.7);
       float life=1-smoothstep(0,1,f);
       clip(life-noise-.00001);
       col*=.36+.64*life;
       col+=float3(1,.38,.04)*smoothstep(.05,.4,f)*(1-smoothstep(0,.14,life-noise));
     }
     return float4(col,1);
   }
   ENDCG
  }
 }
}
