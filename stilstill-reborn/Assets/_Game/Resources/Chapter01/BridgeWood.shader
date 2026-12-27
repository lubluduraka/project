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
   float hash(float2 p) { return frac(sin(dot(p,float2(41.3,289.1)))*43758.5); }
   float noise(float2 p) {
     float2 c=floor(p), f=frac(p); f*=f*(3-2*f);
     return lerp(lerp(hash(c),hash(c+float2(1,0)),f.x),lerp(hash(c+float2(0,1)),hash(c+1),f.x),f.y);
   }
   V vert(appdata_base v) {
     V o; o.pos=UnityObjectToClipPos(v.vertex); o.local=v.vertex.xyz;
     o.normal=UnityObjectToWorldNormal(v.normal); o.world=mul(unity_ObjectToWorld,v.vertex).xyz; return o;
   }
   float4 frag(V i):SV_Target {
     float3 n=normalize(i.normal);
     float3 view=normalize(_WorldSpaceCameraPos-i.world);
     float shine=pow(1-saturate(dot(n,view)),4);
     float edge=smoothstep(.465,.5,max(abs(i.local.x),abs(i.local.z)))*saturate(n.y);
     float contact=3.15+1.22*(1+_Dir*(unity_ObjectToWorld._m03-_Origin)/1.6875);
     float flash=exp(-9*abs(_Age-contact));
     float3 size=float3(length(unity_ObjectToWorld._m00_m10_m20),length(unity_ObjectToWorld._m01_m11_m21),length(unity_ObjectToWorld._m02_m12_m22));
     bool board=size.z>1;
     float seam=board?smoothstep(.39,.49,abs(i.local.x)):0;
     // Remembered timber, not lit plastic: the same fibre as everything else the echo brings back.
     float3 metres=i.local*size;
     float along=size.x>size.y&&size.x>size.z?metres.x:size.y>size.z?metres.y:metres.z;
     float across=size.x>size.y&&size.x>size.z?metres.y+metres.z:size.y>size.z?metres.x+metres.z:metres.x+metres.y;
     float piece=hash(floor(unity_ObjectToWorld._m03_m13*17));
     float fibre=noise(float2(across*34+piece*51,along*2.3+piece*9))*.62+noise(float2(across*95,along*7+piece*5))*.38;
     float3 wood=lerp(float3(.15,.105,.072),float3(.45,.335,.225),smoothstep(.15,.85,fibre))*(.80+.34*piece);
     wood*=.80+.40*noise(float2(across,along)*2.3+piece*30);
     float3 col=wood*(.30+.50*saturate(n.y*.5+.5)+.22*saturate(n.y));
     // It is still an echo. Light lives in the seams and runs through a board as it lands.
     float3 warm=float3(1,.60,.25);
     col+=warm*(.05+.20*shine+.13*edge+.62*flash*(.45+.55*fibre));
     if (board) {
       col *= lerp(.55,1.,saturate(n.y))*(1-.58*seam);
       float lip=smoothstep(.41,.5,i.local.x*sign(_Dir));
       col+=warm*lip*(.07+.55*flash);
     }
     if (board && _Trail.z>0) {
       float ahead=(_Dir*(_Origin-unity_ObjectToWorld._m03)-_Trail.x*_Trail.y);
       float light=exp(-3.2*abs(ahead-.32))*(.82+.18*sin(_Trail.w*9));
       col+=float3(1,.58,.22)*light*_Trail.z*.62;
     }
     if (_Dissolve>0) {
       // A world-locked grain breaks the receding edge into small embers.
       float order=saturate(.5-_Dir*(unity_ObjectToWorld._m03-_Origin)/3.375);
       float railOrder=saturate(.5-_Dir*(i.world.x-_Origin)/3.77);
       float f=board?(_Dissolve-.16-.42*order)/.34:(_Dissolve-.17*railOrder)/.25;
       float3 cell=floor(i.local*float3(64,48,180));
       float ash=frac(sin(dot(cell,float3(12.37,33.71,7.29)))*4315.7);
       float life=1-smoothstep(0,1,f);
       clip(life-ash-.00001);
       col*=.36+.64*life;
       col+=float3(1,.50,.16)*smoothstep(.05,.4,f)*(1-smoothstep(0,.14,life-ash));
     }
     return float4(col,1);
   }
   ENDCG
  }
 }
}
