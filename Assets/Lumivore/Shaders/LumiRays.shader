Shader "Lumivore/Rays"{
Properties{ _NoiseTex("Noise",2D)="gray"{} _Strength("Strength",Float)=.5 _Seed("Seed",Float)=0 }
SubShader{ Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Transparent"} Pass{ Tags{"LightMode"="UniversalForward"} Blend One One ZWrite Off ZTest LEqual Cull Off
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "LumiWater.hlsl"
TEXTURE2D(_NoiseTex);SAMPLER(sampler_NoiseTex); float _Strength,_Seed;
struct V{float4 p:SV_POSITION;float2 uv:TEXCOORD0;float3 wp:TEXCOORD1;};
V vert(float4 p:POSITION,float2 uv:TEXCOORD0){V o;o.wp=TransformObjectToWorld(p.xyz);o.p=TransformWorldToHClip(o.wp);o.uv=uv;return o;}
half4 frag(V i):SV_Target{ float2 src=float2(_WorldSpaceCameraPos.x*.55+7,_SeaBounds.y+13); float2 d=i.wp.xy-src; float a=d.x/max(-d.y,.5); float t=_Time.y;
 float r=SAMPLE_TEXTURE2D(_NoiseTex,sampler_NoiseTex,float2(a*.55+_Seed,t*.012+_Seed)).r*SAMPLE_TEXTURE2D(_NoiseTex,sampler_NoiseTex,float2(a*1.35-_Seed*2-t*.004,.37-t*.017)).r; r=smoothstep(.20,.62,r); float h=SeaHeight(i.wp.y); float f=pow(h,1.5)*smoothstep(0,.12,i.uv.x)*smoothstep(1,.88,i.uv.x)*smoothstep(1.02,.86,i.uv.y)*smoothstep(1.6,.7,i.wp.y-_SeaBounds.y); return half4(_SunColor.rgb*r*f*_Strength,0);} 
ENDHLSL }}}
