Shader "Stilstill/VeilMatte"
{
    Properties
    {
        _MainTex ("Фактура", 2D) = "white" {}
        _Color ("Цвет", Color) = (1,1,1,1)
        _Tiles ("Повторов на метр (0 = UV модели)", Float) = 0
        _PatternContrast ("Pattern contrast", Range(0,1)) = 1
        _SoilBlend ("Soil softening", Range(0,1)) = 0
        _Relief ("Рельеф", Range(0,0.12)) = 0
        _Sheen ("Блеск", Range(0,1)) = 0
        _Rain ("Маска воды", Range(0,1)) = 0
        _Track ("Гравий", 2D) = "white" {}
        _SquareLamps ("Фонари площади XZ", Vector) = (0,0,0,0)
        _FarLamps ("Дальние фонари XZ", Vector) = (0,0,0,0)
        _CentreLamp ("Фонарь клумбы XZ", Vector) = (0,0,0,0)
        _Verge ("Обочина", 2D) = "white" {}
        _Weathering ("Потёртости остановки", Range(0,1)) = 0
        _Flow ("Скорость течения", Range(0,1)) = 0
        _Glow ("Самосвечение", Range(0,1.5)) = 0
    }
    SubShader
    {
        // Materials with object-space tiling use VeilMatteTiled and share these passes.
        Tags { "RenderType"="Opaque" }
        CGINCLUDE
        #include "UnityCG.cginc"
        #include "Lighting.cginc"
        #include "AutoLight.cginc"
        #include "VeilAir.cginc"
        #include "SchoolGesture.cginc"
        sampler2D _MainTex, _Track, _Verge;
        half _Weathering, _PatternContrast, _SoilBlend;
        float4 _SquareLamps, _FarLamps, _CentreLamp;
        // Виртуальный источник под плоскостью мостовой. Швы дробят отражение.
        half pavingLight(float2 p,float2 lamp,half3 view,half grain) {
            float3 dir=float3(lamp.x-p.x,3.37,lamp.y-p.y);
            float d2=dot(dir,dir);
            float3 ray=dir*rsqrt(d2);
            float lateral=ray.x*view.z-ray.z*view.x;
            float vertical=ray.y-view.y;
            float blur=175*lateral*lateral+7*vertical*vertical;
            return exp2(-blur)*saturate(-dot(ray.xz,view.xz)*3)*grain+1.35/d2;
        }
        half4 _Color;
        float _Tiles, _Glow, _Relief, _Sheen, _Rain, _Flow;
        struct Varyings {
            float4 pos : SV_POSITION;
            float2 uv : TEXCOORD0;
            float3 normal : TEXCOORD1;
            float3 world : TEXCOORD2;
            half4 tint : COLOR;
            UNITY_FOG_COORDS(3)
            SHADOW_COORDS(4)
        };
        Varyings vert(appdata_full v)
        {
            Varyings o;
            UNITY_SETUP_INSTANCE_ID(v);
            float3 rest = v.vertex.xyz;
            float3 restNormal = v.normal;
            ApplySchoolGesture(v.vertex,v.normal);
            o.pos = UnityObjectToClipPos(v.vertex);
            o.world = mul(unity_ObjectToWorld,v.vertex).xyz;
            o.normal = UnityObjectToWorldNormal(v.normal);
            o.tint = _Color * v.color;
            // Retain path paint and moisture, soften the half-metre vertex brightness grid.
            if (_SoilBlend > 0) {
                half value = dot(o.tint.rgb, half3(.28,.62,.10));
                o.tint.rgb *= lerp(1, lerp(.32,.45,saturate(o.tint.a*2.5))/max(.12,value),_SoilBlend);
            }
            o.uv = v.texcoord.xy;
            // Масштаб досок и камня не зависит от размеров стены.
            if (_Tiles > 0) {
                float3 p = rest * float3(length(unity_ObjectToWorld._m00_m10_m20),length(unity_ObjectToWorld._m01_m11_m21),length(unity_ObjectToWorld._m02_m12_m22));
                float3 n = abs(restNormal);
                o.uv = (n.y > .7 ? p.xz : n.x > .7 ? p.zy : p.xy) * _Tiles + .5;
            }
            UNITY_TRANSFER_FOG(o,o.pos);
            TRANSFER_SHADOW(o);
            return o;
        }
        half4 frag(Varyings i) : SV_Target
        {
            half3 n = normalize(i.normal);
            half3 l = normalize(UnityWorldSpaceLightDir(i.world));
            UNITY_LIGHT_ATTENUATION(atten, i, i.world);
            float2 uv=i.uv+_Time.y*_Flow*float2(.021,.11);
            half3 sampleRGB=tex2D(_MainTex,uv).rgb;
            sampleRGB=lerp(half3(.72,.70,.65),sampleRGB,_PatternContrast);
            if (_Flow>0) {
                // A second current breaks the straight scroll and moves the reflected sky.
                half3 crossCurrent=tex2D(_MainTex,i.uv.yx*1.65-_Time.y*_Flow*float2(.048,.014)).rgb;
                sampleRGB=lerp(sampleRGB,crossCurrent,.35);
            }
            #if defined(VEIL_APPROACH)
                // Начальный изгиб Lane из VeilLandscape. Плавно возвращаем исходный грунт за холмом.
                float2 p=i.world.xz;
                float laneDistance=abs(p.y < -31. ? i.uv.x/.42 : p.x-4*smoothstep(-27.,-4.,p.y));
                half edge=smoothstep(1.48,2.4,laneDistance+(sampleRGB.g-.6)*.85);
                half zone=(1-smoothstep(-11.,-4.,p.y))*(1-smoothstep(3.,5.,laneDistance));
                half3 gravel=tex2D(_Track,p*float2(.45,.34)).rgb;
                half3 verge=tex2D(_Verge,p*.55).rgb;
                half3 ground=lerp(gravel,verge,edge)*(.8+.42*sampleRGB.g);
                sampleRGB=lerp(sampleRGB,ground,zone*.92);
            #endif
            half3 tex=sampleRGB*i.tint.rgb;
            if (_Weathering>0) {
                half damp=1-smoothstep(.04,.64,i.world.y+.28*(sampleRGB.g-.44));
                half eaves=smoothstep(1.85,2.36,i.world.y);
                tex*=1-_Weathering*(.42*damp+.32*eaves);
            }
            half h=dot(sampleRGB,half3(.24,.67,.09));
            // Восстановление рельефа по перепадам яркости, в том числе на объединённых сетках без тангентов.
            float3 dx=ddx(i.world), dy=ddy(i.world);
            float3 a=cross(dy,n), b=cross(n,dx);
            float det=dot(dx,a);
            float3 slope=(ddx(h)*a+ddy(h)*b)*sign(det)/max(1e-7,abs(det));
            // Маска колеи задаётся ландшафтом. Два масштаба грунта дробят кромку воды.
            half wet=saturate(_Rain*i.tint.a);
            half pool=0;
            if (_Rain>0) {
                half patches=tex2D(_MainTex,i.world.xz*.19+float2(.37,.52)).g;
                #if defined(VEIL_SQUARE)
                    float2 stonePos=i.world.xz;
                    half hollows=.5+.24*sin(stonePos.x*1.41+sin(stonePos.y*1.8))+.27*cos(stonePos.y*1.87-stonePos.x*.76);
                    wet*=.35+1.65*smoothstep(.23,.82,hollows+.39*(patches-h));
                #endif
                pool=smoothstep(.22,.62,wet+(patches-h)*.56)*smoothstep(.72,.97,n.y);
                #if defined(VEIL_APPROACH)
                    // Более гладкая поверхность в продавленных колеях, без бликов на сухой кромке.
                    half hollow=1-smoothstep(.12,.39,abs(laneDistance-1.0));
                    pool=lerp(pool,smoothstep(.14,.46,wet+.16*hollow+(patches-h)*.29),zone*hollow);
                #endif
                wet=saturate(wet*.65+pool*.55);
            }
            float3 eye=UnityWorldSpaceViewDir(i.world);
            float dist=length(eye);
            half3 view=normalize(eye);
            n=normalize(n-slope*_Relief*(1-.83*wet)*saturate(1-dist/28));
            half shine=saturate(_Sheen+wet*.8);
            half spec=pow(saturate(dot(n,normalize(l+view))),lerp(17,89,shine))*shine;
            tex*=1-wet*.23;
            #if defined(UNITY_PASS_FORWARDADD)
                half3 light = _LightColor0.rgb * atten * (.18 + .82*saturate(dot(l,n)));
            #else
                // Матовая земля даёт тёплый рефлекс снизу, открытое небо — холодный сверху.
                half3 ambient=lerp(unity_AmbientEquator.rgb,unity_AmbientSky.rgb,saturate(n.y));
                half3 light=lerp(ambient,unity_AmbientGround.rgb,saturate(-n.y));
                light*=lerp(.83,1.,atten);
                light+=_Glow+_LightColor0.rgb*atten*(.055+.53*saturate(dot(l,n)));
            #endif
            half3 lit=tex*light+_LightColor0.rgb*atten*spec*.34;
            #if !defined(UNITY_PASS_FORWARDADD)
                half horizon=pow(1-saturate(dot(view,n)),3);
                half3 reflected=reflect(-view,n);
                half sky=saturate(reflected.y*2.8);
                half3 reflection=lerp(half3(.28,.29,.30),half3(.57,.61,.68),sky);
                reflection+=half3(.19,.16,.12)*pow(saturate(dot(reflected,l)),6);
                reflection*=.52+.48*atten;
                half fresnel=shine*(.026+.33*horizon)+pool*(.16+.15*horizon);
                if (_Flow>0) {
                    reflection=lerp(reflection,unity_FogColor.rgb,.4);
                    fresnel+=_Flow*(.17+.54*horizon)*saturate(n.y);
                }
                lit=lerp(lit,reflection,saturate(fresnel));
                #if defined(VEIL_SQUARE)
                    float2 pos=i.world.xz;
                    half grain=saturate((h-.23)*2.7)*(.29+.71*pool);
                    half halo=pavingLight(pos,_SquareLamps.xy,view,grain)+pavingLight(pos,_SquareLamps.zw,view,grain)
                             +pavingLight(pos,_FarLamps.xy,view,grain)+pavingLight(pos,_FarLamps.zw,view,grain);
                    halo+=pavingLight(pos,_CentreLamp.xy,view,grain);
                    lit+=half3(.94,.63,.31)*halo*saturate(n.y);
                #endif
            #endif
            #if defined(UNITY_PASS_FORWARDADD)
                lit*=1-VeilMist(i.world);
            #else
                lit=lerp(lit,unity_FogColor.rgb,VeilMist(i.world));
            #endif
            half4 result = half4(lit,1);
            UNITY_APPLY_FOG(i.fogCoord,result);
            return result;
        }
        ENDCG
        Pass {
            Name "BASE"
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #pragma multi_compile_instancing
            #pragma shader_feature_local _ VEIL_SQUARE
            #pragma shader_feature_local _ VEIL_APPROACH
            #pragma multi_compile_fog
            ENDCG
        }
        Pass {
            Name "ADD"
            Tags { "LightMode"="ForwardAdd" }
            Blend One One
            ZWrite Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdadd
            #pragma shader_feature_local _ VEIL_SQUARE
            #pragma shader_feature_local _ VEIL_APPROACH
            #pragma multi_compile_fog
            ENDCG
        }
        UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
    }
}
