Shader "Stilstill/BridgeWater"
{
 Properties { _Age ("Time", Float) = 0
              _Spray ("Runoff", Float) = 0
              _DestBlend ("Destination", Float) = 10 }
 SubShader
 {
  Tags { "Queue"="Transparent+5" "RenderType"="Transparent" }
  Pass
  {
   Cull Off ZWrite Off Blend SrcAlpha [_DestBlend]
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"
   float _Age, _Spray, _Fade, _Dissolve;
   float4 _InvScale, _Trail;
   struct V {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 world:TEXCOORD1;};
   V vert(appdata_base v) {
     V o;
     if (_Spray>1.5) {
       float seed=dot(v.vertex.xyz,float3(13.71,22.17,43.53));
       float r=frac(seed);
       float t=_Age*(.52+.55*r)+seed;
       float3 p=v.vertex.xyz+float3(.28*sin(1.41*t),.19*sin(t*1.9)+.09*sin(3.2*t),.3*cos(t));
       p.y+=_Dissolve*_Dissolve*(.52+.8*r);
       p.xz+=_Dissolve*.25*float2(cos(seed),sin(seed));
       if (_Trail.z>0) {
         float u=frac(seed*.63);
         float side=step(.5,r)*2-1;
         float3 path=float3(lerp(_Trail.x,_Trail.y*3.35,u),
             .36+.28*r+.13*sin(t*2.7),side*(.58+.18*sin(t)));
         p=lerp(p,path,_Trail.z*.94);
       }
       float3 eye=UnityObjectToViewPos(p);
       eye.xy+=(v.texcoord.xy-.5)*(.40+.34*r);
       o.pos=mul(UNITY_MATRIX_P,float4(eye,1));
       o.uv=v.texcoord.xy*2-1;
       o.world=float3(.12+.88*pow(.5+.5*sin(t*3.4),2),-eye.z,r);
       return o;
     }
     o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.texcoord.xy;
     o.world=mul(unity_ObjectToWorld,v.vertex).xyz; return o;
   }
   float hash(float n) { return frac(sin(n*51.31)*4375.3); }
   float4 frag(V i):SV_Target {
     float t=_Age;
     if (_Spray>1.5) {
       float d=dot(i.uv,i.uv);
       float core=1-smoothstep(.001,.007,d);
       float pulse=max(i.world.x,.64*_Trail.z)*smoothstep(.45,2.5,i.world.y)*smoothstep(.2,2.4,t-i.world.z);
       float glow=exp(-5*d)*.18+exp(-32*d)*.45+exp(-115*d)*.65;
       return float4(1,.52+core*.3,.22+core*.34,saturate((glow+core)*pulse)*_Fade*.55);
     }
     if (_Spray>.5) {
       float lane=i.uv.x*21+i.world.x*2;
       float seed=hash(floor(lane));
       float strand=1-smoothstep(.03,.16,abs(frac(lane)-.5));
       float drop=1-smoothstep(.01,.085,abs(frac(i.world.y*2+t*(1+seed)+seed*13)-.5));
       return float4(1,.53+.4*drop,.12+.5*drop,saturate((.14+strand*(.76+drop))*(.36+seed)*smoothstep(0,.14,i.uv.y))*(1-smoothstep(0,.45,_Dissolve)));
     }
     float2 p=(i.uv-.5)*10;
     float2 ray=_InvScale.xy*(i.world.xz-_WorldSpaceCameraPos.xz)/max(.18,_WorldSpaceCameraPos.y-i.world.y);
     // Keep the broad current at grazing angles, fade subpixel ripples before they shimmer.
     float2 footprint=fwidth(p);
     float detail=1-smoothstep(.018,.075,max(footprint.x,footprint.y));
     float wave=sin(p.y*81+sin(p.x*19+t)+t*3)*sin(36*p.x+42*p.y-t);
     wave=wave*detail*.82+.18*sin(6.7*p.x+9.3*p.y+t*1.35);
     float pulse=exp(-4*abs(abs(p.y)-1.32))*exp(-1.6*abs(t-3.8));
     ray+=wave*(.009+.033*smoothstep(5.5,7,t)+.04*pulse);
     // Mirror the intact deck and rails across the creek, independent of animated geometry.
     float2 q=p+ray*((.68+.056*p.x)/max(.25,1-.056*ray.x));
     float2 blur=clamp(fwidth(q)*.5,.008,.14);
     float2 edge=1-smoothstep(float2(4.53,1.31)-blur,float2(4.53,1.31)+blur,abs(q));
     float deck=edge.x*edge.y;
     float seam=smoothstep(.01,.08,abs(frac(q.x/.225+.5)-.5));
     float stripe=step(.95,frac((q.x+.11)/.225));
     float rails=0;
     for (int side=-1;side<=1;side+=2) {
       float h=(1.24*side-p.y)/(abs(ray.y)<.001?.001:ray.y);
       float x=p.x+ray.x*h;
       float y=h-.68-.056*x;
       float bars=min(abs(y-1),abs(y-.58));
       float post=abs(frac((x+.89)/1.78+.5)-.5);
       rails=max(rails,step(0,h)*step(abs(x),4.5)*step(abs(y-.52),.57)*max(step(bars,.052),step(post,.038)));
     }
     float fade=smoothstep(.65,1.94,t)*(1-smoothstep(4,4.95,max(abs(p.x),abs(p.y))));
     fade*=1-smoothstep(.35,1,_Dissolve);
     float shine=pow(saturate(wave),8)*(.3+pulse);
     float2 ringP=float2(p.x-lerp(-1.7,1.7,saturate((t-2.12)/2.44)),abs(p.y)-1.2);
     float ring=length(ringP);
     shine+=pow(saturate(cos(ring*32-t*14)),12)*exp(-ring*1.7)*smoothstep(2,2.6,t)*(1-smoothstep(5,5.9,t));
     float planks=lerp(.45,.11+.36*seam+.27*stripe,1-smoothstep(.025,.11,blur.x));
     float brightness=deck*planks+rails*.58+shine;
     float3 view=normalize(UnityWorldSpaceViewDir(i.world));
     float fresnel=pow(1-saturate(abs(view.y)),4);
     float3 water=lerp(float3(.062,.075,.088),unity_FogColor.rgb,.45*fresnel);
     float3 col=water+brightness*float3(1.2,.64,.21);
     return float4(col,fade*saturate(.31+.57*max(deck,rails)+shine)*(1-.55*smoothstep(5.65,7.35,t)));
   }
   ENDCG
  }
 }
}
