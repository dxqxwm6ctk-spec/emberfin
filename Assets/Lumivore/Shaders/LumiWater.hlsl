#ifndef LUMI_WATER_INCLUDED
#define LUMI_WATER_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
// Global sea state, written once per frame by SeaLighting.cs
float4 _SeaTop, _SeaMid, _SeaDeep, _SunColor, _SeaRim;
float4 _SeaBounds;      // x bottomY, y topY, z fog density, w caustic strength
float4 _LumiPos;        // xyz player, w radius
float4 _LumiColor;      // rgb light, a intensity
float4 _LurePos[4];     // extra creature lights (xyz, radius)
float4 _LureColor[4];
float _Bloom01, _SeaDark, _Night;
float4 _Splash;         // x where, y seconds since, z strength of the last break in the surface
TEXTURE2D(_CausticTex); SAMPLER(sampler_CausticTex);

float SeaHeight(float y){ return saturate((y-_SeaBounds.x)/max(_SeaBounds.y-_SeaBounds.x,.01)); }
// The waterline on the play plane. Everything above it is sky.
float SeaLine(float x){ float t=_Time.y,d=x-_Splash.x,a=_Splash.y; return _SeaBounds.y+1.6+.15*sin(x*.85+t*1.25)+.08*sin(x*2.1-t*1.9)+_Splash.z*.55*exp(-a*2.1)*cos(abs(d)*2.3-a*8)*exp(-abs(d)*.42/(1+a*1.6)); }
half3 SeaColor(float y){ float h=SeaHeight(y); return h>.5? lerp(_SeaMid.rgb,_SeaTop.rgb,smoothstep(.5,1.05,h)) : lerp(_SeaDeep.rgb,_SeaMid.rgb,smoothstep(-.05,.5,h)); }
half Caustics(float2 p){ float t=_Time.y; half a=SAMPLE_TEXTURE2D(_CausticTex,sampler_CausticTex,p*.11+float2(t*.022,t*.013)).r; half b=SAMPLE_TEXTURE2D(_CausticTex,sampler_CausticTex,p*.083-float2(t*.017,-t*.011)).r; return min(a,b)*2.2; }
half3 LureLight(float3 wp,float3 n,half wrap){
  half3 c=0; for(int i=0;i<4;i++){ float3 d=_LurePos[i].xyz-wp; float r=max(_LurePos[i].w,.001); float a=saturate(1-length(d)/r); c+=_LureColor[i].rgb*a*a*saturate(dot(n,normalize(d+1e-4))*(1-wrap)+wrap);} return c; }
half3 SeaFog(half3 c,float3 wp,float bias){ float z=max(0,wp.z); float f=1-exp(-(z+bias)*_SeaBounds.z); return lerp(c,SeaColor(wp.y),saturate(f)); }
#endif
