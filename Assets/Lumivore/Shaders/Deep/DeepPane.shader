Shader "Lumivore/DeepPane"{
// Thick clear acrylic, and the light that leaves a lamp. _BEAM: a cone of lit water; otherwise a dome that shows only its edge, the lamps it mirrors and a breath of haze. Vertex red = close to a frame.
Properties{ _Color("Colour",Color)=(.55,.85,.95,1) _Fade("Fade",Float)=1 [Toggle(_BEAM)]_Beam("Beam",Float)=0 }
SubShader{ Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent"}
Pass{ Blend One OneMinusSrcAlpha ZWrite Off Cull Off
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#pragma shader_feature_local _BEAM
#pragma target 3.0
#include "DeepWater.hlsl"
half4 _Color; float _Fade;
struct A{float4 p:POSITION;float3 n:NORMAL;half4 c:COLOR;}; struct V{float4 p:SV_POSITION;float3 wp:TEXCOORD0;half3 n:TEXCOORD1;half4 c:TEXCOORD2;};
V vert(A v){ V o; o.wp=TransformObjectToWorld(v.p.xyz); o.p=TransformWorldToHClip(o.wp); o.n=TransformObjectToWorldNormal(v.n); o.c=v.c; return o; }
half4 frag(V i,bool ff:SV_IsFrontFace):SV_Target{ float3 r=i.wp-GetCameraPositionWS(); float D=length(r); half3 v=-r/max(D,1e-3),n=normalize(i.n); half nv=abs(dot(n,v)); float f=exp(-D*_DParam.x);
#if _BEAM
 // brightest near the lamp and through its middle; nothing at the rim or the far end, so no edge is ever seen
 half a=pow(nv,2.2)*i.c.r*i.c.r*saturate((D-1.5)*.25)*_Fade; return half4(_Color.rgb*a*f,0);
#else
 if(!ff) n=-n; half fr=pow(saturate(1-nv),3.5); DLit l=DLight(i.wp,n,v,.8,.1); half edge=i.c.r*i.c.r; half back=ff?1:.45; half3 c=_Color.rgb*(l.diff*(.035+fr*.40+edge*.30)+(_DAmbTop.rgb*.10+DWater(reflect(-v,n))*.8)*(fr*.9+edge*.35))+min(l.spec,1)*.07*back; half al=saturate(.02+fr*.22+edge*.20)*back; return half4(c*f*_Fade*back+DWater(-v)*(1-f)*al*_Fade,al*_Fade);
#endif
}
ENDHLSL }}}
