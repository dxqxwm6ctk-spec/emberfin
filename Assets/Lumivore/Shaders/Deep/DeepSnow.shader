Shader "Lumivore/DeepSnow"{
// Marine snow: one static mesh whose points wrap around the camera, lit by whatever light is near.
Properties{ _MainTex("Dot",2D)="white"{} _Box("Box",Float)=36 }
SubShader{ Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent"}
Pass{ Blend One One ZWrite Off Cull Off
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#pragma target 3.0
#include "DeepWater.hlsl"
TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex); float _Box;
struct A{float4 p:POSITION;float2 uv:TEXCOORD0;float2 r:TEXCOORD1;}; struct V{float4 p:SV_POSITION;float2 uv:TEXCOORD0;half3 c:TEXCOORD1;};
V vert(A v){ V o; float3 cam=GetCameraPositionWS(); float t=_Time.y; float3 q=v.p.xyz*_Box+float3(sin(t*.13+v.r.x*40)*.8,-t*(.12+.2*v.r.x),cos(t*.11+v.r.y*40)*.8); q=frac((q-cam)/_Box)*_Box-_Box*.5; float D=length(q); float3 w=q+cam; float s=(.010+.030*v.r.y*v.r.y*v.r.y)*(1+D*.02); float3 R=UNITY_MATRIX_V[0].xyz,U=UNITY_MATRIX_V[1].xyz; w+=(R*(v.uv.x-.5)+U*(v.uv.y-.5))*s*2; o.p=TransformWorldToHClip(w);
 float3 c=_DHeroCol.rgb*DAtten(length(w-_DHero.xyz),_DHero.w)*.55; for(int i=0;i<6;i++) c+=_DLampCol[i].rgb*DAtten(length(w-_DLamp[i].xyz),max(_DLamp[i].w,.01))*.5; c+=lerp(_DAmbLow.rgb,_DAmbTop.rgb,exp(min(w.y,0)*_DParam.y))*.35; float pd=length(w-_DPulse.xyz)-_DPulse.w; c+=_DPulseCol.rgb*_DPulseCol.a*exp(-abs(pd)*1.4)*.8;
 o.c=c*exp(-D*_DParam.x)*saturate((D-1.2)*.6)*saturate((_Box*.5-D)*.3); o.uv=v.uv; return o; }
half4 frag(V i):SV_Target{ half a=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).a; return half4(i.c*a,0); }
ENDHLSL }}}
