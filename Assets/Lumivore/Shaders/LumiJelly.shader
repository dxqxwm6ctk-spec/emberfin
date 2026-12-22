Shader "Lumivore/Jelly"{
Properties{ _Color("Body",Color)=(.7,.5,1,1) _Phase("Phase",Float)=0 }
SubShader{ Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Transparent+5"} Pass{ Tags{"LightMode"="UniversalForward"} Blend One OneMinusSrcAlpha ZWrite Off Cull Off
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#pragma multi_compile_instancing
#include "LumiWater.hlsl"
UNITY_INSTANCING_BUFFER_START(P) UNITY_DEFINE_INSTANCED_PROP(float4,_Color) UNITY_DEFINE_INSTANCED_PROP(float,_Phase) UNITY_INSTANCING_BUFFER_END(P)
struct A{float4 p:POSITION;float3 n:NORMAL;float2 uv:TEXCOORD0;half4 c:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID}; struct V{float4 p:SV_POSITION;float2 uv:TEXCOORD0;float3 wp:TEXCOORD1;half3 n:TEXCOORD2;half4 c:TEXCOORD3;UNITY_VERTEX_INPUT_INSTANCE_ID};
V vert(A v){V o;UNITY_SETUP_INSTANCE_ID(v);UNITY_TRANSFER_INSTANCE_ID(v,o);float ph=UNITY_ACCESS_INSTANCED_PROP(P,_Phase);float3 p=v.p.xyz;float b=sin(ph);float k=v.c.r;p.xz*=1-.20*k*b;p.y+=.05*k*b;float s=v.c.b;p.x+=s*s*(.10*sin(ph*.7-s*5+v.p.z*9)+.05*sin(ph*1.3+v.p.x*20));p.z+=s*.06*cos(ph*.6-s*4);p.y+=s*.07*b;o.wp=TransformObjectToWorld(p);o.p=TransformWorldToHClip(o.wp);o.n=TransformObjectToWorldNormal(v.n);o.uv=v.uv;o.c=v.c;return o;}
half4 frag(V i):SV_Target{UNITY_SETUP_INSTANCE_ID(i);half3 col=UNITY_ACCESS_INSTANCED_PROP(P,_Color).rgb;half3 Vv=normalize(GetCameraPositionWS()-i.wp);half f=1-abs(dot(normalize(i.n),Vv));bool bell=i.uv.y<.501&&i.c.b<.001;half a;half3 c;
 if(bell){half rib=pow(abs(cos(i.uv.x*50.26)),14)*.35*i.uv.y*2;half rim=smoothstep(.40,.5,i.uv.y);a=.16+f*f*.75+rib+rim*.35;c=lerp(col,half3(1,1,1),f*f*.55+rim*.35);}else{half fade=1-i.c.b;a=(i.c.a>.8?.42:.65)*fade;c=lerp(col,half3(1,.95,1),.25+.4*abs(i.uv.x-.5)*2);}
 a=saturate(a);half3 e=c*(.55+.25*sin(UNITY_ACCESS_INSTANCED_PROP(P,_Phase)))*1.6+c*_SunColor.rgb*.3;e=SeaFog(e,i.wp,0);return half4(e*a,a*.65);} 
ENDHLSL }}}
