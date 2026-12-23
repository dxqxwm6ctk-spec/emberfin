Shader "Lumivore/DeepBody"{
// Everything alive. One of _FISH _WHALE _ARMS _SWAY _FLAP says how it moves; _ATLAS reads the older fish, whose skins carry no tangents; _GLASS lets the dark show through.
Properties{ _MainTex("Colour (A glow)",2D)="white"{} _NormTex("Normal XY, gloss",2D)="bump"{} _GlowColor("Glow",Color)=(1,1,1,1) _Hinge("Jaw hinge",Vector)=(.4,0,0,0) _Body("front x, length, waves, stiffness",Vector)=(.5,1,4.2,.55) _ArmLen("Arm length",Float)=1 _GlowGain("Glow gain",Float)=2 _Shine("Shine",Float)=.8 _Sss("Light through thin parts",Range(0,1))=.25 [Toggle(_GLASS)]_Glass("Glass",Float)=0 [HideInInspector]_Src("Src",Float)=1 [HideInInspector]_Dst("Dst",Float)=0 [HideInInspector]_ZW("Depth",Float)=1
 [HideInInspector]_Jaw("Jaw",Float)=0 [HideInInspector]_Swim("phase,amp,bend,flare",Vector)=(0,.1,0,0) [HideInInspector]_Fx("hit,reveal,fade,glow",Vector)=(0,0,1,1) [HideInInspector]_Hue("hue,sat,val",Vector)=(0,1,1,0) [HideInInspector]_Pitch("bend in pitch, reach",Vector)=(0,1,0,0) }
SubShader{ Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque"}
Pass{ Name "Body" Tags{"LightMode"="UniversalForward"} Cull Off Blend [_Src] [_Dst] ZWrite [_ZW]
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#pragma multi_compile_instancing
#pragma shader_feature_local _ _FISH _WHALE _ARMS _SWAY _FLAP
#pragma shader_feature_local _ATLAS
#pragma shader_feature_local _GLASS
#pragma target 3.0
#include "DeepWater.hlsl"
TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex);TEXTURE2D(_NormTex);SAMPLER(sampler_NormTex);
UNITY_INSTANCING_BUFFER_START(P) UNITY_DEFINE_INSTANCED_PROP(float4,_Swim) UNITY_DEFINE_INSTANCED_PROP(float4,_Fx) UNITY_DEFINE_INSTANCED_PROP(float4,_Hue) UNITY_DEFINE_INSTANCED_PROP(float4,_GlowColor) UNITY_DEFINE_INSTANCED_PROP(float4,_Pitch) UNITY_DEFINE_INSTANCED_PROP(float,_Jaw) UNITY_INSTANCING_BUFFER_END(P)
float4 _Hinge,_Body; float _ArmLen,_GlowGain,_Sss,_Shine;
struct A{float4 p:POSITION;float3 n:NORMAL;float4 t:TANGENT;float2 uv:TEXCOORD0;float4 m:TEXCOORD1;half4 c:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID};
struct V{float4 p:SV_POSITION;float2 uv:TEXCOORD0;float3 wp:TEXCOORD1;half3 n:TEXCOORD2;half4 t:TEXCOORD3;half2 thin:TEXCOORD4;UNITY_VERTEX_INPUT_INSTANCE_ID};
void Rot(inout float2 p,float2 c,float a){ float s,k; sincos(a,s,k); p-=c; p=float2(p.x*k-p.y*s,p.x*s+p.y*k)+c; }
V vert(A v){ V o; UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v,o); float4 sw=UNITY_ACCESS_INSTANCED_PROP(P,_Swim),pi_=UNITY_ACCESS_INSTANCED_PROP(P,_Pitch); float jaw=UNITY_ACCESS_INSTANCED_PROP(P,_Jaw); float3 p=v.p.xyz,n=v.n; float3 t=v.t.xyz; float ph=sw.x;
#if _FISH || _WHALE
 float a=-v.c.r*jaw*.72; 
 #if _ATLAS
 a+=v.c.g*jaw*.26;
 #endif
 Rot(p.xy,_Hinge.xy,a); Rot(n.xy,0,a); Rot(t.xy,0,a);
 float L=_Body.y,q=saturate((_Body.x-p.x)/L),w=q*q*(_Body.w+q)*sw.y*L,g=ph-q*_Body.z; float dz=(cos(g)*_Body.z*w)/L+2*sw.z*q; float off=sin(g)*w+sw.z*q*q*L; float py=pi_.x*q*q*L;
 #if _WHALE
 p.y+=off; n=normalize(n+float3(dz*n.y,0,0)); p.z+=py; p.y-=v.c.g*abs(p.z)*.22*sin(ph*.5+.6);
 #else
 p.z+=off; p.y+=py; n=normalize(n+float3(dz*n.z,0,0));
  #if _ATLAS
  p.z+=v.c.b*.045*sin(ph*1.35-p.x*9+p.y*6)*(1+sw.y*2); float pf=v.c.b*step(.75,v.c.a); p.y+=pf*.07*sin(ph*.8+1); p.x-=pf*.05*(.5+.5*sin(ph*.8));
  #else
  p.z+=v.c.b*.05*sin(ph*1.2-p.x*8+p.y*6); p.y+=v.c.g*.14*sin(ph*.7+p.x*3);
  #endif
 #endif
#elif _ARMS
 float s,k; sincos(v.m.y*6.2831853,s,k); float3 rad=float3(0,s,k),tan_=float3(0,k,-s); float at=v.m.x,sq=at*at; float isArm=step(.01,v.m.z),feed=step(.75,v.m.z); float amp=sw.y*_ArmLen;
 // curl opens the crown; waves run from the head to the tips
 p+=rad*sq*_ArmLen*(sw.w*(1-.75*feed)+sin(ph-at*5+v.m.y*25)*amp*.35/_ArmLen*(1-v.m.w*.7))*isArm; p+=tan_*sq*amp*.30*cos(ph*.83-at*4.2+v.m.y*37)*isArm*(1-v.m.w); p.x-=max(sw.w,0)*sq*_ArmLen*.55*isArm*(1-feed); p.x+=feed*at*_ArmLen*(pi_.y-1);
 p.y+=pi_.x*sq*_ArmLen*isArm; p.z+=sw.z*sq*_ArmLen*isArm; float br=1+.055*sin(ph)*saturate(-p.x*2/_ArmLen)*(1-isArm); p.yz*=br;
 p.y+=(v.c.b*.16+v.c.g*.30)*_Body.w*sin(ph*1.1+p.x*3.2/_Body.y*2)*(1-isArm); n=normalize(n+rad*sw.w*at*.4*isArm);
#elif _FLAP
 // wings: c.g is the share of the stroke, tips follow late, the leading edge tilts into it; _Body is (pivot x, bob, lag, tilt), _Hinge the shoulder
 float sd=p.z<0?-1:1,lag=ph-v.c.g*_Body.z,fa=v.c.g*sw.y*(sin(lag)+.12),fe=v.c.g*sw.y*_Body.w*cos(lag); float2 piv=float2(_Body.x,_Hinge.y); Rot(p.xy,piv,fe); Rot(n.xy,0,fe); Rot(t.xy,0,fe);
 float2 zy=float2(p.z*sd,p.y),nz=float2(n.z*sd,n.y),tz=float2(t.z*sd,t.y); Rot(zy,_Hinge.xy,fa); Rot(nz,0,fa); Rot(tz,0,fa); p.yz=float2(zy.y,zy.x*sd); n.yz=float2(nz.y,nz.x*sd); t.yz=float2(tz.y,tz.x*sd); p.y+=v.c.b*.13*sin(ph*.5+sd*1.3)-sin(ph-.5)*sw.y*.05*_Body.y;
#elif _SWAY
 float3 root=float3(UNITY_MATRIX_M._m03,UNITY_MATRIX_M._m13,UNITY_MATRIX_M._m23); float b=dot(root,float3(.21,.13,.17)); float2 sway=float2(sin(_Time.y*.7+b+p.y*.9),cos(_Time.y*.53+b*1.7+p.y*1.1))*v.c.b*.16*_Body.w; p.xz+=sway;
#endif
 o.wp=TransformObjectToWorld(p); 
#if _SWAY
 // soft life leans away from whoever swims past
 float3 push=o.wp-_DHero.xyz; float pd=length(push); o.wp+=push/max(pd,.1)*saturate(1-pd/3.2)*v.c.b*.7*_Body.w;
#endif
 o.p=TransformWorldToHClip(o.wp); o.n=TransformObjectToWorldNormal(n);
#if _ATLAS
 o.t=half4(TransformObjectToWorldDir(float3(-1,0,-dz)),1); o.thin=(v.uv.x<.5&&v.uv.y<.5)?1:0;
#elif _FLAP
 o.t=half4(TransformObjectToWorldDir(t),v.t.w); o.thin=half2(0,v.c.a);
#else
 o.t=half4(TransformObjectToWorldDir(t),v.t.w); o.thin=half2(saturate(v.c.b+v.c.g+v.m.w),v.c.a);
#endif
 o.uv=v.uv; return o; }
half3 HueShift(half3 c,float h){ const half3 k=.57735; float s,q; sincos(h,s,q); return c*q+cross(k,c)*s+k*dot(k,c)*(1-q); }
half4 frag(V i,bool ff:SV_IsFrontFace):SV_Target{ UNITY_SETUP_INSTANCE_ID(i); float4 fx=UNITY_ACCESS_INSTANCED_PROP(P,_Fx),hu=UNITY_ACCESS_INSTANCED_PROP(P,_Hue); half4 t=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv); half3 nt=SAMPLE_TEXTURE2D(_NormTex,sampler_NormTex,i.uv).rgb; half gloss=nt.b; half3 al=t.rgb;
#if _SWAY || _FLAP
 // what would fill the lens thins out instead
 clip(smoothstep(.45,2.1,length(i.wp-GetCameraPositionWS()))-frac(52.9829189*frac(dot(floor(i.p.xy),float2(.06711056,.00583715))))*.98-.01);
#endif
 half3 v=normalize(GetCameraPositionWS()-i.wp),n=normalize(i.n); 
 if(hu.y!=1||abs(hu.x)>.001){ al=saturate(HueShift(al,hu.x)); al=lerp(dot(al,half3(.3,.6,.1)).xxx,al,hu.y)*hu.z; }
 half3 T=normalize(i.t.xyz-n*dot(i.t.xyz,n)+1e-5);
#if _ATLAS
 if(dot(n,v)<0) n=-n; half3 B=cross(n,T); B*=sign(B.y+1e-4); n=normalize(n+(T*(nt.r*2-1)+B*(nt.g*2-1))*.75);
#else
 half3 B=cross(n,T)*i.t.w; half2 nn=(nt.rg*2-1)*lerp(1,1.45,_DClear.y); nn/=max(1,length(nn)*1.03); n=normalize(T*nn.x+B*nn.y+n*sqrt(saturate(1-dot(nn,nn)))); if(!ff) n=-n;
#endif
 DLit l=DLight(i.wp,n,v,gloss,.30); half known=saturate(hu.z*4+.06); half fr=pow(1-saturate(dot(n,v)),3)*known; l.spec*=known*known*lerp(1,.38,_DClear.y); fr*=lerp(1,.45,_DClear.y); /* skin, not wet plastic */ 
 // a soft white light from above the eye, so a skin shows its own colours and markings and not only the blue of the sea
 half3 K=normalize(v*.7+half3(0,.8,0)); half kd=saturate((dot(n,K)+.2)/1.2);
#if _SWAY
 kd*=.5;
#endif
 l.diff=lerp(l.diff,lerp(l.diff,dot(l.diff,half3(.3,.6,.1)).xxx,.45),_DClear.y)+half3(1,.97,.92)*_DClear.x*kd*(.35+.65*kd);
 half dk=1-saturate(dot(al,half3(.3,.6,.1))*2.2); al*=1+_DClear.y*1.5*dk*dk; /* dark skins keep their markings */
 half3 c=al*l.diff+l.spec*_Shine;
 // light passing through fins, webs and skirts
 c+=al*_DHeroCol.rgb*DAtten(length(_DHero.xyz-i.wp),_DHero.w)*i.thin.x*_Sss*.6; half day=exp(min(i.wp.y,0)*_DParam.y); c+=lerp(_DAmbLow.rgb,_DAmbTop.rgb,day)*fr*(.55+n.y*.45)*(1.1+gloss);
 half3 gc=UNITY_ACCESS_INSTANCED_PROP(P,_GlowColor).rgb; half pulse=.86+.14*sin(_Time.y*1.9+i.wp.x*1.3+i.wp.y); half3 base=c;
#if _ATLAS
 c+=gc*t.a*fx.w*pulse*_GlowGain;
#else
 c+=al*gc*t.a*fx.w*pulse*_GlowGain;
#endif
 c+=half3(.35,.95,1)*fx.y*(fr*1.5+.03); c=lerp(c,half3(1,.55,.4),fx.x*.6); c+=DPulse(i.wp,n,v,.3);
#if _GLASS
 // a clear shell keeps its highlights, glow and rim; only the organs block what is behind
 half a=lerp(.97,lerp(.10+fr*.55,.97,saturate(i.thin.y)),known)*fx.z; half3 bright=c-base+l.spec*.8; float far=length(i.wp-GetCameraPositionWS()); return half4(DFogLife(c,i.wp)*a+bright*(1-a)*.75*fx.z*exp(-far*_DParam.x),a); }
#else
 c=DFogLife(c,i.wp); if(fx.z<.999){ float3 r=normalize(i.wp-GetCameraPositionWS()); c=lerp(DWater(r),c,fx.z); } return half4(c,1); }
#endif
ENDHLSL }}}
