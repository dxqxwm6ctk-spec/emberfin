#ifndef DEEP_WATER_INCLUDED
#define DEEP_WATER_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
// Water for The Deep: fog by true distance, light that scatters on its way to the eye. Written once a frame by DeepLight.cs
float4 _DFogUp, _DFogSide, _DFogDown;   // water colour by view direction at the camera's depth
float4 _DAmbTop, _DAmbLow;              // daylight at 200 m, and what is left far below
float4 _DParam;                         // x fog density, y daylight falloff per unit, z in-scatter, w daylight at the camera
float4 _DHero, _DHeroCol;               // xyz + radius, rgb
float4 _DLamp[6], _DLampCol[6];         // creature lights, nearest first
float4 _DPulse, _DPulseCol;             // centre + radius, rgb + strength
float4 _DBeam, _DBeamDir, _DBeamCol;    // the visitors' headlamps: origin + reach, direction + cosine of the edge, rgb
float4 _DClear;                         // how plainly living things are seen: x neutral light on them, y 1 = no water in front of them when near
float _DStorm;                          // the trench answering a pulse in waves
TEXTURE2D(_CausticTex); SAMPLER(sampler_CausticTex);

half3 DWater(float3 v){ return v.y>0? lerp(_DFogSide.rgb,_DFogUp.rgb,pow(saturate(v.y),.8)) : lerp(_DFogSide.rgb,_DFogDown.rgb,pow(saturate(-v.y),.6)); }
/// Light scattered toward the eye by a point light, along v up to distance D.
half DScatter(float3 q,float3 v,float D){ float b=dot(v,q),c=sqrt(max(dot(q,q)-b*b,0)+.8); return (atan((D+b)/c)-atan(b/c))/c; }
half3 DInscatter(float3 cam,float3 v,float D){
  float h=DScatter(cam-_DHero.xyz,v,D); half3 s=_DHeroCol.rgb*h*h*(_DHero.w*.00019)*_DHeroCol.a; // w: how much the water around the hero shines
  [unroll] for(int i=0;i<3;i++) { h=DScatter(cam-_DLamp[i].xyz,v,D); s+=_DLampCol[i].rgb*h*h*(_DLamp[i].w*.0011); }
  return s*_DParam.z; }
half3 DFog(half3 c,float3 wp){ float3 cam=GetCameraPositionWS(),r=wp-cam; float D=length(r); r/=max(D,1e-3); float f=exp(-D*_DParam.x); return c*f+DWater(r)*(1-f)+DInscatter(cam,r,D); }
/// The same water for anything alive: next to nothing in front of it when near, and all of it again by 80 m, so nothing pops in.
half3 DFogLife(half3 c,float3 wp){ float3 cam=GetCameraPositionWS(),r=wp-cam; float D=length(r); r/=max(D,1e-3); float k=lerp(1,lerp(.12,1,smoothstep(10,80,D)),_DClear.y),f=exp(-D*k*_DParam.x); return c*f+DWater(r)*(1-f)+DInscatter(cam,r,D)*k; }
float DAtten(float d,float r){ float x=saturate(1-d*d/(r*r)); return x*x/(1+d*d*.018); }
struct DLit { half3 diff; half3 spec; };
DLit DLight(float3 wp,half3 n,half3 v,half gloss,half wrap){
  DLit o; half day=exp(min(wp.y,0)*_DParam.y); half3 amb=lerp(_DAmbLow.rgb,_DAmbTop.rgb,day); half up=n.y*.5+.5; o.diff=amb*(.16+.84*up*up); half pw=lerp(10,80,gloss);
  half3 H=normalize(half3(.2,1,.1)+v); o.spec=amb*pow(saturate(dot(n,H)),pw)*gloss*1.6;
  o.diff+=amb*day*min(SAMPLE_TEXTURE2D_LOD(_CausticTex,sampler_CausticTex,wp.xz*.07+_Time.y*.017,0).r,SAMPLE_TEXTURE2D_LOD(_CausticTex,sampler_CausticTex,wp.xz*.052-_Time.y*.013,0).r)*2.6*saturate(n.y)*saturate(day*1.6-.35);
  float3 d=_DHero.xyz-wp; float l=length(d); half3 L=d/max(l,1e-3); half a=DAtten(l,_DHero.w); half nl=saturate((dot(n,L)+wrap)/(1+wrap)); o.diff+=_DHeroCol.rgb*a*nl; o.spec+=_DHeroCol.rgb*a*pow(saturate(dot(n,normalize(L+v))),pw)*gloss*nl*1.4;
  [unroll] for(int i=0;i<6;i++){ d=_DLamp[i].xyz-wp; l=length(d); L=d/max(l,1e-3); a=DAtten(l,max(_DLamp[i].w,.01)); nl=saturate((dot(n,L)+wrap)/(1+wrap)); o.diff+=_DLampCol[i].rgb*a*nl; o.spec+=_DLampCol[i].rgb*a*pow(saturate(dot(n,normalize(L+v))),pw)*gloss*nl; }
  if(_DBeamCol.r>.001){ d=_DBeam.xyz-wp; l=length(d); L=d/max(l,1e-3); float x=saturate(1-l*l/(_DBeam.w*_DBeam.w)); a=x*x/(1+l*.055)*smoothstep(_DBeamDir.w,_DBeamDir.w+.09,dot(-L,_DBeamDir.xyz)); nl=saturate((dot(n,L)+wrap)/(1+wrap)); o.diff+=_DBeamCol.rgb*a*nl; o.spec+=_DBeamCol.rgb*a*pow(saturate(dot(n,normalize(L+v))),pw)*gloss*nl; }
  return o; }
/// The hero's call: a shell of light that sweeps outward and draws the edges it crosses.
half3 DPulse(float3 wp,half3 n,half3 v,half detail){ float d=length(wp-_DPulse.xyz)-_DPulse.w; half band=exp(-abs(d)*(d>0?1.6:.22)); half e=pow(1-saturate(dot(n,v)),1.5)*.8+.16+detail*.5; return _DPulseCol.rgb*_DPulseCol.a*band*e; }
#endif
