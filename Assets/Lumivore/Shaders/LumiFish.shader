Shader "Lumivore/Fish"{
Properties{ _MainTex("Colour (A glow)",2D)="white"{} _NormTex("Normal XY, gloss",2D)="bump"{} _GlowColor("Glow",Color)=(.6,1,1,1) _Hinge("Jaw hinge",Vector)=(.4,0,0,0)
 [HideInInspector]_Jaw("Jaw",Float)=0 [HideInInspector]_Swim("phase,amp,bend,puff",Vector)=(0,.1,0,0) [HideInInspector]_Fx("hit,threat,fade,glow",Vector)=(0,0,1,1) [HideInInspector]_Hue("hue,sat,val",Vector)=(0,1,1,0) [HideInInspector]_Freq("wave",Float)=4.2 [HideInInspector]_Arch("Arch",Float)=0 }
SubShader{ Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque"}
Pass{ Name "Fish" Tags{"LightMode"="UniversalForward"} Cull Off
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#pragma multi_compile_instancing
#pragma target 3.0
#include "LumiWater.hlsl"
TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex);TEXTURE2D(_NormTex);SAMPLER(sampler_NormTex);
UNITY_INSTANCING_BUFFER_START(P) UNITY_DEFINE_INSTANCED_PROP(float4,_Swim) UNITY_DEFINE_INSTANCED_PROP(float4,_Fx) UNITY_DEFINE_INSTANCED_PROP(float4,_Hue) UNITY_DEFINE_INSTANCED_PROP(float4,_GlowColor) UNITY_DEFINE_INSTANCED_PROP(float,_Jaw) UNITY_DEFINE_INSTANCED_PROP(float,_Arch) UNITY_INSTANCING_BUFFER_END(P)
float4 _Hinge; float _Freq;
struct A{float4 p:POSITION;float3 n:NORMAL;float2 uv:TEXCOORD0;half4 c:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID};
struct V{float4 p:SV_POSITION;float2 uv:TEXCOORD0;float3 wp:TEXCOORD1;half3 n:TEXCOORD2;half3 t:TEXCOORD3;half fin:TEXCOORD4;UNITY_VERTEX_INPUT_INSTANCE_ID};
void Rot(inout float2 p,float2 c,float a){ float s,k; sincos(a,s,k); p-=c; p=float2(p.x*k-p.y*s,p.x*s+p.y*k)+c; }
V vert(A v){ V o; UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v,o); float4 sw=UNITY_ACCESS_INSTANCED_PROP(P,_Swim); float jaw=UNITY_ACCESS_INSTANCED_PROP(P,_Jaw); float3 p=v.p.xyz,n=v.n;
 float a=-v.c.r*jaw*.72+v.c.g*jaw*.26; Rot(p.xy,_Hinge.xy,a); Rot(n.xy,0,a);
 // inflate (puffers) keeps the tail thin
 float body=saturate((p.x+.34)*3); p.yz*=1+sw.w*.62*body*(1-.4*v.c.b);
 float q=saturate(.5-p.x); float w=q*q*(.55+q)*sw.y; float ph=sw.x-q*_Freq; float bend=sw.z*q*q;
 p.z+=sin(ph)*w+bend; float dz=(cos(ph)*_Freq*w+2*sw.z*q*.8); n=normalize(n+float3(dz*n.z,0,0));
 // fins: travelling flutter, paired fins row
 p.z+=v.c.b*.045*sin(sw.x*1.35-p.x*9+p.y*6)*(1+sw.y*2); float pf=v.c.b*step(.75,v.c.a); p.y+=pf*.07*sin(sw.x*.8+1); p.x-=pf*.05*(.5+.5*sin(sw.x*.8));
 // the back arches in a leap: nose and tail go down together
 float k=UNITY_ACCESS_INSTANCED_PROP(P,_Arch); if(abs(k)>.01){ float s,c; sincos(p.x*k,s,c); float r=1/k+p.y; p.xy=float2(r*s,r*c-1/k); n.xy=float2(n.x*c+n.y*s,n.y*c-n.x*s); }
 o.wp=TransformObjectToWorld(p); o.p=TransformWorldToHClip(o.wp); o.n=TransformObjectToWorldNormal(n); o.t=TransformObjectToWorldDir(float3(-1,0,-dz)); o.uv=v.uv; o.fin=(v.uv.x<.5&&v.uv.y<.5)?1:0; return o; }
half3 HueShift(half3 c,float h){ const half3 k=.57735; float s,q; sincos(h,s,q); return c*q+cross(k,c)*s+k*dot(k,c)*(1-q); }
half4 frag(V i,bool ff:SV_IsFrontFace):SV_Target{ UNITY_SETUP_INSTANCE_ID(i); float4 fx=UNITY_ACCESS_INSTANCED_PROP(P,_Fx),hu=UNITY_ACCESS_INSTANCED_PROP(P,_Hue); half4 t=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv); half3 nt=SAMPLE_TEXTURE2D(_NormTex,sampler_NormTex,i.uv).rgb; half gloss=nt.b;
 bool eye=i.uv.x>.5&&i.uv.x<.75&&i.uv.y>.25&&i.uv.y<.5; bool skin=i.uv.y>.5||i.fin>.5; half3 al=t.rgb; if(skin&&(abs(hu.x)>.001||hu.y!=1)){ al=saturate(HueShift(al,hu.x)); al=lerp(dot(al,half3(.3,.6,.1)).xxx,al,hu.y)*hu.z; }
 half3 V_=normalize(GetCameraPositionWS()-i.wp); half3 n=normalize(i.n); if(dot(n,V_)<0) n=-n; float3 tn=i.t-n*dot(i.t,n); half3 T=tn*rsqrt(max(dot(tn,tn),1e-4)); /* at the nose the tangent runs along the normal: a plain normalize divides by zero there and bloom turns it into a white disc */ half3 B=cross(n,T); B*=sign(B.y+1e-4); n=normalize(n+(T*(nt.r*2-1)+B*(nt.g*2-1))*.75);
 float h=SeaHeight(i.wp.y); half3 L=normalize(half3(.28,.86,-.42)); half ndl=saturate(dot(n,L)*.72+.28); ndl*=ndl; half3 sun=_SunColor.rgb*lerp(.35,1,h); half3 amb=lerp(_SeaDeep.rgb*1.25,_SeaTop.rgb*.85+.10,n.y*.5+.5);
 al=lerp(dot(al,half3(.3,.6,.1)).xxx,al,1.08); half3 lit=al*(amb*.72+.03+sun*ndl*1.45); lit+=al*sun*Caustics(i.wp.xy+i.wp.z*.6)*saturate(n.y*.8+.35)*_SeaBounds.w*lerp(.3,1,h);
 // fins let light through
 lit+=al*al*sun*i.fin*.55;
 half3 HV=normalize(L+V_); half sp=pow(saturate(dot(n,HV)),lerp(14,90,gloss))*gloss; half fr=pow(1-saturate(dot(n,V_)),3); half3 iri=.5+.5*cos(6.283*(fr*1.1+half3(0,.33,.62))+1.2); lit+=sp*sun*(eye?1.7:.75)+fr*iri*_SeaRim.rgb*(skin?.38:.15)*gloss;
 half back=saturate(dot(n,normalize(half3(-.35,.75,.75)))); lit+=back*back*_SeaRim.rgb*(.55+fr)*.85;
 // the player's own light and creature lures
 float3 d=_LumiPos.xyz+float3(0,0,-.8)-i.wp; float at=saturate(1-length(d)/max(_LumiPos.w,.01)); at*=at; lit+=(al+.04)*_LumiColor.rgb*_LumiColor.a*at*saturate(dot(n,normalize(d))*.6+.4); lit+=(al+.05)*LureLight(i.wp,n,.35)*1.6;
 half3 gc=UNITY_ACCESS_INSTANCED_PROP(P,_GlowColor).rgb; half pulse=.82+.18*sin(_Time.y*2.6+i.uv.x*9); lit+=gc*t.a*fx.w*pulse*1.9;
 half ed=pow(1-saturate(dot(n,V_)),1.8); lit+=fx.y>0? half3(1,.10,.05)*fx.y*(ed*2.6+.03) : half3(.12,1,.80)*(-fx.y)*ed*1.5;
 lit=lerp(lit,half3(1,1,1)*1.6,fx.x); lit=SeaFog(lit,i.wp,0); lit=lerp(SeaColor(i.wp.y),lit,fx.z); return half4(clamp(lit,0,6),1); }
ENDHLSL }
Pass{ Name "DepthOnly" Tags{"LightMode"="DepthOnly"} ColorMask 0 Cull Off
HLSLPROGRAM
#pragma vertex v
#pragma fragment f
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
float4 v(float4 p:POSITION):SV_POSITION{return TransformObjectToHClip(p.xyz);} half4 f():SV_Target{return 0;}
ENDHLSL }}}
