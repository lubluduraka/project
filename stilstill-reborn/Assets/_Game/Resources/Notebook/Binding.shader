Shader "Hidden/Veil/FieldBook" {
 Properties { _MainTex ("Paper",2D)="white" {} _Back ("Verso",2D)="white" {} }
 SubShader {
  ZTest Always ZWrite Off Cull Off
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"
   sampler2D _MainTex, _Back;
   float4 _Tint;
   float _Kind, _Side, _Hinge, _Shadow, _ShadowSide, _Offset;
   struct input { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
   struct interpolator { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 xyz : TEXCOORD1; };
   interpolator vert(input v) {
     interpolator o;
     // Blender XY plane, converted to metres and Y-up by the FBX importer.
     float3 p = v.vertex.xzy * float3(-4000,-4000,4000);
     float a = _Hinge;
     p.xz = float2(p.x*cos(a)+p.z*sin(a),p.z*cos(a)-p.x*sin(a));
     float2 xy = p.xy*(1+p.z*.000125) + float2(p.z*.043,p.z*.008);
     o.pos = UnityObjectToClipPos(float4(xy+float2(640+_Offset,436),0,1));
     o.uv=v.uv; o.xyz=p;
     return o;
   }
   float4 frag(interpolator i) : SV_Target {
     float2 uv=i.uv;
     float3 c=_Tint.rgb;
     if (_Kind==1) c*=tex2D(_MainTex,uv).rgb;
     if (_Kind>=2) {
       float3 normal=normalize(cross(ddx(i.xyz),ddy(i.xyz)));
       float side=_Side;
       if (_Kind==3) {
         // The UV derivative reverses locally as the curled corner crosses the spine.
         side=ddx(uv.x)>=0 ? 1 : -1;
       }
       float2 at=float2(.5+side*.4997*uv.x,uv.y);
       float3 front=tex2D(_MainTex,at).rgb;
       float3 back=tex2D(_Back,at).rgb;
       c*=(_Kind==3 && side<0) ? back : front;
       float margin=min(1-uv.x,min(uv.y,1-uv.y));
       float shade=1-.145*exp(-uv.x*23)-.06*exp(-margin*80)+.022*sin(uv.x*5);
       if (_Kind==3) shade*=.64+.37*abs(normal.z);
       else {
         float distance=abs(i.xyz.x);
         float penumbra=saturate((_ShadowSide*i.xyz.x+28)/56);
         float reach=abs(_ShadowSide)*500+80;
         float cast=1-smoothstep(reach-70,reach+90,distance);
         shade*=1-_Shadow*(.085*exp(-distance/225)+.37*penumbra*cast);
         shade*=1-.15*sin(_Hinge);
         float fold=(uv.x-uv.y-.89)*14;
         if (_Side>0 && fold>0) shade*=.98-.19*exp(-abs(fold-.43)*6)+.10*smoothstep(.43,.58,fold);
         float stitch=abs(frac((i.xyz.y+303)/173)-.263);
         shade*=1-.43*saturate(1-length(float2(distance,(stitch-.263)*173))/9);
       }
       c*=shade;
     }
     return float4(c,1);
   }
   ENDCG
  }
  Pass {
   Blend SrcAlpha OneMinusSrcAlpha
   ColorMask RGB
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   float4 _Ink;
   struct output { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
   output vert(appdata_base v) { output o; o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.texcoord.xy; return o; }
   float4 frag(output i):SV_Target { return float4(_Ink.rgb,_Ink.a*tex2D(_MainTex,i.uv).a); }
   ENDCG
  }
 }
}
