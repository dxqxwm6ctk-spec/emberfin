Shader "Lumivore/Prop"{
Properties{ _MainTex("Tex",2D)="white"{} _Tint("Tint",Color)=(1,1,1,1) _Sway("sway amp,freq,phase,blur",Vector)=(0,1,0,0) _Lit("sun,glow,fogbias,sink",Vector)=(1,0,0,0) }
SubShader{ Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Transparent-50" "RenderType"="Transparent"}
Pass{ Tags{"LightMode"="UniversalForward"} Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "LumiWater.hlsl"
TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex);
CBUFFER_START(UnityPerMaterial) float4 _MainTex_ST,_Tint,_Sway,_Lit; CBUFFER_END
struct A{float4 p:POSITION;float2 uv:TEXCOORD0;}; struct V{float4 p:SV_POSITION;float2 uv:TEXCOORD0;float3 wp:TEXCOORD1;};
V vert(A v){ V o; o.wp=TransformObjectToWorld(v.p.xyz); float k=v.uv.y*v.uv.y; float t=_Time.y*_Sway.y+_Sway.z+o.wp.x*.15; o.wp.x+=(sin(t+v.uv.y*2.6)+.4*sin(t*2.3+v.uv.y*5))*k*_Sway.x;
 // plants lean away from the player as they pass
 float3 d=o.wp-_LumiPos.xyz; float push=saturate(1-length(d.xy)/2.6)*step(.001,_Sway.x)*step(abs(d.z),3.5); o.wp.x+=sign(d.x)*push*push*.7*k;
 o.p=TransformWorldToHClip(o.wp); o.uv=v.uv*_MainTex_ST.xy+_MainTex_ST.zw; return o; }
half4 frag(V i):SV_Target{ half4 t=SAMPLE_TEXTURE2D_BIAS(_MainTex,sampler_MainTex,i.uv,_Sway.w); float h=SeaHeight(i.wp.y); half3 c=t.rgb*_Tint.rgb; half lum=dot(t.rgb,half3(.3,.59,.11)); half sat=max(t.r,max(t.g,t.b))-min(t.r,min(t.g,t.b));
 half dep=saturate(i.wp.z*.045); half3 l=lerp(_SeaDeep.rgb*1.7,_SeaTop.rgb*.55+.05,.25+.45*h)+_SunColor.rgb*lerp(.42,.80,h)*_Lit.x*(1-dep*.45); c=lerp(dot(c,half3(.3,.59,.11)).xxx,c,1.22); half3 lit=c*l; lit+=c*_SunColor.rgb*Caustics(i.wp.xy*1.15+i.wp.z)*lum*1.1*(1-dep)*_SeaBounds.w*lerp(.35,1,h)*_Lit.x;
 float3 d=_LumiPos.xyz-i.wp; d.z*=.55; float a=saturate(1-length(d)/max(_LumiPos.w*1.25,.01)); lit+=c*_LumiColor.rgb*_LumiColor.a*a*a*1.15; lit+=c*LureLight(float3(i.wp.xy,i.wp.z*.4),float3(0,0,-1),.8)*1.3;
 half g=saturate(lum*1.5-.55)*saturate(sat*3+.15)*_Lit.y; lit+=t.rgb*g*(1.4+.35*sin(_Time.y*1.4+i.wp.x*1.3+i.wp.y)); lit=SeaFog(lit,i.wp,_Lit.z); lit=lerp(lit,SeaColor(i.wp.y)*.55,_Lit.w*saturate(1-i.uv.y*3.2)); return half4(lit,t.a*_Tint.a*smoothstep(0,lerp(.03,.34,saturate((i.wp.z-5)*.12)),i.uv.y)); }
ENDHLSL }}}
