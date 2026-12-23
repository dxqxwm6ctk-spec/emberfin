Shader "Lumivore/DeepRock"{
Properties{ _MainTex("Rock (A height)",2D)="gray"{} _NormTex("Rock normal, gloss",2D)="bump"{} _SiltTex("Silt",2D)="gray"{} _SiltNorm("Silt normal",2D)="bump"{} _Tint("Tint",Color)=(1,1,1,1) _Growth("Growth",Color)=(.55,.16,.22,1) _Pale("Carbonate (A strength)",Color)=(.84,.86,.80,0) _Scale("Tiles per unit",Float)=.13 _Silt("Silt",Range(0,1))=1 [Enum(UnityEngine.Rendering.CullMode)]_Cull("Cull",Float)=2 _Swing("Swing: reach, speed",Vector)=(0,0,0,0) [Toggle(_UVMAP)]_UvMap("Use mesh UVs",Float)=0 }
SubShader{ Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque"}
Pass{ Name "Rock" Tags{"LightMode"="UniversalForward"} Cull [_Cull]
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#pragma shader_feature_local _UVMAP
#pragma target 3.0
#include "DeepWater.hlsl"
TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex);TEXTURE2D(_NormTex);SAMPLER(sampler_NormTex);TEXTURE2D(_SiltTex);SAMPLER(sampler_SiltTex);TEXTURE2D(_SiltNorm);SAMPLER(sampler_SiltNorm);
CBUFFER_START(UnityPerMaterial) half4 _Tint,_Growth,_Pale; float4 _Swing; float _Scale,_Silt,_UvMap,_Cull; CBUFFER_END
struct A{float4 p:POSITION;float3 n:NORMAL;float2 uv:TEXCOORD0;half4 c:COLOR;}; struct V{float4 p:SV_POSITION;float3 wp:TEXCOORD0;half3 n:TEXCOORD1;half4 c:TEXCOORD2;float2 uv:TEXCOORD3;};
V vert(A v){ V o; o.wp=TransformObjectToWorld(v.p.xyz); if(_Swing.x>0){ float t=_Time.y*_Swing.y,b=dot(floor(v.p.xz*.12),float2(1.7,2.3)); o.wp.xz+=float2(sin(t+b+v.p.y*.045),cos(t*.77+b*1.3+v.p.y*.06))*v.c.a*_Swing.x; v.c.a=1; } o.p=TransformWorldToHClip(o.wp); o.n=TransformObjectToWorldNormal(v.n); o.c=v.c; o.uv=v.uv; return o; }
half4 frag(V i,bool ff:SV_IsFrontFace):SV_Target{ half3 n=normalize(i.n); if(!ff) n=-n; half3 v=normalize(GetCameraPositionWS()-i.wp); half4 t; half3 nt;
#if _UVMAP
 t=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv); nt=SAMPLE_TEXTURE2D(_NormTex,sampler_NormTex,i.uv).rgb; float3 dx=ddx(i.wp),dy=ddy(i.wp); float2 ux=ddx(i.uv),uy=ddy(i.uv); half3 T=normalize(dx*uy.y-dy*ux.y+1e-6),B=normalize(dy*ux.x-dx*uy.x+1e-6); n=normalize(n+(T*(nt.x*2-1)+B*(nt.y*2-1))*1.1);
#else
 half3 w=pow(abs(n),5); w/=w.x+w.y+w.z; float3 q=i.wp*_Scale; half4 tx=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,q.zy),ty=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,q.xz),tz=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,q.xy); t=tx*w.x+ty*w.y+tz*w.z;
 half3 nx=SAMPLE_TEXTURE2D(_NormTex,sampler_NormTex,q.zy).rgb,ny=SAMPLE_TEXTURE2D(_NormTex,sampler_NormTex,q.xz).rgb,nz=SAMPLE_TEXTURE2D(_NormTex,sampler_NormTex,q.xy).rgb; nt=nx*w.x+ny*w.y+nz*w.z; half3 g=n;
 // a second, larger sample hides the repeat and gives the wall its big relief
 half3 bz=SAMPLE_TEXTURE2D(_NormTex,sampler_NormTex,q.xy*.21+.37).rgb*(w.z)+SAMPLE_TEXTURE2D(_NormTex,sampler_NormTex,q.zy*.21+.11).rgb*w.x+half3(.5,.5,0)*w.y; bz.xy=bz.xy*2-1;
 n+=half3(0,nx.y*2-1,nx.x*2-1)*w.x*1.15+half3(ny.x*2-1,0,ny.y*2-1)*w.y*1.15+half3(nz.x*2-1,nz.y*2-1,0)*w.z*1.15+(half3(bz.x,bz.y,0)*w.z+half3(0,bz.y,bz.x)*w.x)*.9; n=normalize(n);
#endif
 half3 al=t.rgb*_Tint.rgb*(.72+.56*i.c.g); half gloss=nt.b*.8;
 al=lerp(al,al*.4+_Growth.rgb*.5*t.a,smoothstep(.62,.80,i.c.b+(t.a-.5)*.35)*smoothstep(.35,.7,i.c.r)*_Growth.a);
 // where vent water met cold sea the rock is white and faintly wet
 half pale=saturate((1-i.c.a)*1.15+(t.a-.5)*.3*(1-i.c.a))*_Pale.a; al=lerp(al,_Pale.rgb*(.50+.5*t.a)*(.82+.36*i.c.g),pale); gloss=lerp(gloss,.42,pale*.7);
 half silt=smoothstep(.45,.80,i.n.y+(.5-t.a)*.5)*_Silt*(1-pale*.75); if(silt>.001){ half4 s=SAMPLE_TEXTURE2D(_SiltTex,sampler_SiltTex,i.wp.xz*.11); half3 sn=SAMPLE_TEXTURE2D(_SiltNorm,sampler_SiltNorm,i.wp.xz*.11).rgb; al=lerp(al,s.rgb*.9,silt); n=normalize(lerp(n,normalize(i.n+half3(sn.x*2-1,0,sn.y*2-1)*.9),silt)); gloss*=1-silt*.8; }
 half ao=i.c.r*lerp(.65,1,t.a); DLit l=DLight(i.wp,n,v,gloss,.12); half3 c=al*al*1.35*l.diff*ao+l.spec*ao*.45; c+=DPulse(i.wp,n,v,saturate(t.a*2-1)); return half4(DFog(c,i.wp),1); }
ENDHLSL }
Pass{ Name "DepthOnly" Tags{"LightMode"="DepthOnly"} ColorMask 0
HLSLPROGRAM
#pragma vertex v
#pragma fragment f
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
float4 v(float4 p:POSITION):SV_POSITION{return TransformObjectToHClip(p.xyz);} half4 f():SV_Target{return 0;}
ENDHLSL }}}
