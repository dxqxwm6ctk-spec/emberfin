Shader "Lumivore/DeepSwarm"{
// A few thousand small fish in one mesh, rising past the hero in a slow spiral. uv1 = four seeds each, _Swarm = centre and seconds since it began
Properties{ _Body("Body",Color)=(.10,.17,.22,1) _Spot("Lights",Color)=(.22,.75,1.5,1) [HideInInspector]_Swarm("Swarm",Vector)=(0,0,0,0) }
SubShader{ Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque"}
Pass{ Tags{"LightMode"="UniversalForward"} Cull Off
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#pragma target 3.0
#include "DeepWater.hlsl"
half4 _Body,_Spot; float4 _Swarm;
struct A{float4 p:POSITION;float3 n:NORMAL;float2 uv:TEXCOORD0;float4 s:TEXCOORD1;}; struct V{float4 p:SV_POSITION;float3 wp:TEXCOORD0;half3 n:TEXCOORD1;half3 uv:TEXCOORD2;};
float3 Way(float4 s,float k){ float y=-58+k*8.2; float a=s.y*6.2831853+k*.085+y*.016+sin(k*.5+s.z*6.28)*.10; float r=(5.5+30*sqrt(s.z))*(1+.16*sin(y*.055+s.y*12)); return float3(cos(a)*r,y+sin(k*.9+s.w*6.28)*1.1,sin(a)*r); }
V vert(A v){ V o; float k=_Swarm.w-v.s.x*17; float3 c=Way(v.s,k),d=normalize(Way(v.s,k+.25)-c); float3 side=normalize(cross(d,float3(.13,.2,1))),up=cross(side,d); float size=(.36+.30*v.s.w)*smoothstep(0,1.2,k); float3 p=v.p.xyz; p.z+=sin(_Time.y*13+v.s.w*60-p.x*5)*.10*saturate(.4-p.x);
 float3 w=_Swarm.xyz+c; float3 off=w-_DHero.xyz; float l=length(off); w+=off/max(l,.1)*max(0,4.2-l)*.9; // they part around whoever is watching
 w+=(d*p.x+up*p.y+side*p.z)*size; o.wp=w; o.n=d*v.n.x+up*v.n.y+side*v.n.z; o.p=TransformWorldToHClip(w); o.uv=half3(v.uv,.55+.45*sin(_Time.y*(1.5+v.s.w)+v.s.y*40)); return o; }
half4 frag(V i):SV_Target{ half3 n=normalize(i.n),v=normalize(GetCameraPositionWS()-i.wp); if(dot(n,v)<0) n=-n; DLit l=DLight(i.wp,n,v,.65,.35); half dots=pow(saturate(sin(i.uv.x*34)),4)*smoothstep(.55,.95,i.uv.y); half3 c=_Body.rgb*l.diff*(1.25-i.uv.y*.5)+l.spec*.9+_Spot.rgb*dots*i.uv.z*2.2; c+=DPulse(i.wp,n,v,.4); return half4(DFog(c,i.wp),1); }
ENDHLSL }}}
