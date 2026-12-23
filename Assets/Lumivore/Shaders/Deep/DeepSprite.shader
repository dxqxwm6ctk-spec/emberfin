Shader "Lumivore/DeepSprite"{
// Camera-facing cards in one mesh: vent smoke (rises, blends) and food sparks (glow, add). uv2 = seed, column
Properties{ _MainTex("Dot",2D)="white"{} _Color("Colour",Color)=(1,1,1,1) _Rise("height, speed, start size, end size",Vector)=(16,.10,.5,3.4) [Enum(UnityEngine.Rendering.BlendMode)]_Dst("Dst",Float)=10 _Add("Add",Float)=0 _Wake("Answers a pulse",Float)=0 }
SubShader{ Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Transparent-5" "RenderType"="Transparent"}
Pass{ Blend One [_Dst] ZWrite Off Cull Off
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#pragma target 3.0
#include "DeepWater.hlsl"
TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex); half4 _Color; float4 _Rise; float _Add,_Wake;
struct A{float4 p:POSITION;float2 uv:TEXCOORD0;float2 r:TEXCOORD1;}; struct V{float4 p:SV_POSITION;float2 uv:TEXCOORD0;float3 wp:TEXCOORD1;half a:TEXCOORD2;};
V vert(A v){ V o; float3 b=TransformObjectToWorld(v.p.xyz); float t=_Time.y,s; float3 w=b; if(_Add>.5){ w+=float3(sin(t*.9+v.r.x*60),cos(t*.7+v.r.y*50),sin(t*.6+v.r.x*90))*.16; s=_Rise.z*(.7+.6*v.r.x)*(1+.18*sin(t*3+v.r.x*30)); o.a=_Wake>0?.35+.65*saturate(sin(t*(.4+v.r.x)+v.r.y*50)*1.6):1; }
 else { float k=frac(v.r.x+t*_Rise.y); w.y+=k*_Rise.x; float d=k*k; w.x+=(sin(t*.31+v.r.x*20)*1.0+1.6)*d*2.2+sin(k*9+v.r.x*30)*.35*k; w.z+=cos(t*.27+v.r.x*24)*d*2.4; s=lerp(_Rise.z,_Rise.w,sqrt(k)); o.a=smoothstep(0,.08,k)*(1-k)*(1-k); }
 float an=v.r.x*6.28+t*(v.r.x-.5)*.5*(1-_Add),sn,cs; sincos(an,sn,cs); float2 q=(v.uv-.5)*s*2; q=float2(q.x*cs-q.y*sn,q.x*sn+q.y*cs); w+=UNITY_MATRIX_V[0].xyz*q.x+UNITY_MATRIX_V[1].xyz*q.y; o.wp=w; o.p=TransformWorldToHClip(w); o.uv=v.uv; return o; }
half4 frag(V i):SV_Target{ half a=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).a; float D=length(i.wp-GetCameraPositionWS()); if(_Add>.5){ float pd=length(i.wp-_DPulse.xyz)-_DPulse.w; half woke=(_DPulseCol.a*exp(-abs(pd)*(pd>0?1.2:.09))+_DStorm*pow(saturate(sin((pd+_DPulse.w)*.13-_Time.y*2.4)),5)*1.3)*_Wake; return half4(_Color.rgb*(a*a+pow(a,8)*2)*exp(-D*_DParam.x)*(1+woke)*i.a,0); }
 a*=i.a*_Color.a*saturate((D-1.)*.4); DLit l=DLight(i.wp,half3(0,1,0),normalize(GetCameraPositionWS()-i.wp),0,.9); half3 c=DFog(_Color.rgb*l.diff,i.wp); return half4(c*a,a); }
ENDHLSL }}}
