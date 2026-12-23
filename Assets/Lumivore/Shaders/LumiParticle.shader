Shader "Lumivore/Particle"{
Properties{ _MainTex("Tex",2D)="white"{} _Add("Additive",Range(0,1))=1 _Boost("Boost",Float)=1.5 _Tint("Tint",Color)=(1,1,1,1) _Side("1 under water, -1 in the air, 0 both",Float)=1 }
SubShader{ Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10"} Pass{ Tags{"LightMode"="UniversalForward"} Blend One OneMinusSrcAlpha ZWrite Off Cull Off
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "LumiWater.hlsl"
TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex); CBUFFER_START(UnityPerMaterial) float4 _MainTex_ST; float4 _Tint; float _Add,_Boost,_Side; CBUFFER_END
struct A{float4 p:POSITION;float2 uv:TEXCOORD0;half4 c:COLOR;};struct V{float4 p:SV_POSITION;float2 uv:TEXCOORD0;float2 wp:TEXCOORD1;half4 c:COLOR;};
V vert(A v){V o;float3 w=TransformObjectToWorld(v.p.xyz);o.wp=w.xy;o.p=TransformWorldToHClip(w);o.uv=v.uv;o.c=v.c;return o;}
half4 frag(V i):SV_Target{half4 t=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv)*i.c*_Tint;t.a*=saturate(1-_Side*(i.wp.y-SeaLine(i.wp.x))*4);return half4(t.rgb*t.a*_Boost,t.a*(1-_Add));}
ENDHLSL }}}
