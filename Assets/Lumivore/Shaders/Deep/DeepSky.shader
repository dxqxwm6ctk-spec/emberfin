Shader "Lumivore/DeepSky"{
SubShader{ Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Background" "RenderType"="Background"}
Pass{ Cull Front ZWrite Off ZTest LEqual
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#pragma target 3.0
#include "DeepWater.hlsl"
struct V{float4 p:SV_POSITION;float3 d:TEXCOORD0;};
V vert(float4 p:POSITION){ V o; o.d=TransformObjectToWorld(p.xyz)-GetCameraPositionWS(); o.p=TransformWorldToHClip(o.d+GetCameraPositionWS()); return o; }
half4 frag(V i):SV_Target{ float3 v=normalize(i.d); half3 c=DWater(v);
 // shafts of day, seen looking up, gone by 400 m
 float a=atan2(v.x,v.z); half s=sin(a*9+_Time.y*.11)*sin(a*5.3-_Time.y*.07)+.5*sin(a*17+_Time.y*.05); c*=1+saturate(s)*saturate(v.y*1.4)*saturate(1-v.y*.6)*.55*_DParam.w;
 c+=_DFogUp.rgb*pow(saturate(v.y),14)*1.1*_DParam.w; c+=DInscatter(GetCameraPositionWS(),v,90);
 half n=frac(sin(dot(i.p.xy,float2(12.99,78.23)))*43758.5)-.5; return half4(c+n/255.,1); }
ENDHLSL }}}
