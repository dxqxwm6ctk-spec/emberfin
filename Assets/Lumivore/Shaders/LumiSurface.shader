Shader "Lumivore/Surface"{
SubShader{ Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Transparent-60"} Pass{ Tags{"LightMode"="UniversalForward"} Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "LumiWater.hlsl"
struct V{float4 p:SV_POSITION;float3 wp:TEXCOORD0;};
V vert(float4 p:POSITION){V o;o.wp=TransformObjectToWorld(p.xyz);o.wp.y+=.25*sin(o.wp.x*.5+_Time.y*.9)+.15*sin(o.wp.z*.7+_Time.y*1.3);o.p=TransformWorldToHClip(o.wp);return o;}
half4 frag(V i):SV_Target{ clip(i.wp.z-3); /* nearer than this the sky plane takes over */ float2 q=i.wp.xz*float2(.55,.8); half c=Caustics(q*2)+Caustics(q*1.1+4)*.7; half3 k=_SeaTop.rgb*.62+_SunColor.rgb*(.02+c*.36); float far=saturate(i.wp.z/38); return half4(lerp(k,SeaColor(_SeaBounds.y),far*far),(.85)*(1-far*.7)); }
ENDHLSL }}}
