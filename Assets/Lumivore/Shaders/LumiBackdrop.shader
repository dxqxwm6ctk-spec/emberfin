Shader "Lumivore/Backdrop"{
Properties{ _NoiseTex("Noise",2D)="gray"{} }
SubShader{ Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Background"} Pass{ Tags{"LightMode"="UniversalForward"} ZWrite Off Cull Off
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "LumiWater.hlsl"
TEXTURE2D(_NoiseTex);SAMPLER(sampler_NoiseTex);
struct V{float4 p:SV_POSITION;float3 wp:TEXCOORD0;float4 sp:TEXCOORD1;};
V vert(float4 p:POSITION){V o;o.wp=TransformObjectToWorld(p.xyz);o.p=TransformWorldToHClip(o.wp);o.sp=ComputeScreenPos(o.p);return o;}
half4 frag(V i):SV_Target{ float2 s=i.sp.xy/i.sp.w; float cy=_WorldSpaceCameraPos.y; float y=cy+(s.y-.5)*22; half3 c=SeaColor(y); float h=SeaHeight(y);
 float2 q=(s-float2(.62,1.12))*float2(1.5,1); float dq=length(q); float g=exp(-pow(dq/.42,1.4)); c+=(_SunColor.rgb*.42+_SeaTop.rgb*.55)*g*lerp(.25,.72,SeaHeight(cy)); 
 float n=SAMPLE_TEXTURE2D(_NoiseTex,sampler_NoiseTex,s*float2(1.1,.7)+float2(_Time.y*.006+_WorldSpaceCameraPos.x*.004,_Time.y*.004)).r; n*=SAMPLE_TEXTURE2D(_NoiseTex,sampler_NoiseTex,s*float2(2.3,1.6)-_Time.y*.008).r*1.7; c*=.80+.42*n;
 float2 d=(s-.5); c+=_LumiColor.rgb*_Bloom01*.05*exp(-dot(d,d)*5); c+=(frac(sin(dot(i.p.xy,float2(12.9898,78.233)))*43758.5453)-.5)/255.*1.5; return half4(c,1);} 
ENDHLSL }}}
