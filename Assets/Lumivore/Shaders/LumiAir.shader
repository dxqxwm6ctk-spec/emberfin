Shader "Lumivore/Air"{
// Sky, bay and the waterline itself, on one plane just behind the fish. The bay is baked in Blender as sunlight and skylight apart (Art/src/shore.py);
// both are coloured here from the sea below, so one bay is noon over the reef, dusk over the gardens and moonlight after dark.
Properties{ _NoiseTex("Noise",2D)="gray"{} _ShoreSun("Bay in sunlight",2D)="black"{} _ShoreSky("Bay in skylight",2D)="black"{} _ShoreFar("Mountains: R sun, G sky",2D)="black"{} }
SubShader{ Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Transparent"} Pass{ Tags{"LightMode"="UniversalForward"} Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#pragma target 3.0
#include "LumiWater.hlsl"
TEXTURE2D(_NoiseTex);SAMPLER(sampler_NoiseTex);TEXTURE2D(_ShoreSun);SAMPLER(sampler_ShoreSun);TEXTURE2D(_ShoreSky);TEXTURE2D(_ShoreFar);SAMPLER(sampler_ShoreFar);
#define BEACH .85
#define SPAN 29.0
#define TALL (SPAN*.1875)
struct V{float4 p:SV_POSITION;float3 wp:TEXCOORD0;};
V vert(float4 p:POSITION){V o;o.wp=TransformObjectToWorld(p.xyz);o.p=TransformWorldToHClip(o.wp);return o;}
float Hash(float2 p){ return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453); }
half N(float2 p){ return SAMPLE_TEXTURE2D(_NoiseTex,sampler_NoiseTex,p).r; }
half Cloud(float2 p){ return N(p*float2(.017,.050)+float2(_Time.y*.0016,0))*.62+N(p*float2(.047,.125)+float2(_Time.y*.0026,.3))*.26+N(p*float2(.13,.31)-float2(_Time.y*.002,.1))*.12; }
half4 Bay(float2 p,half3 sun,half3 sky){ float2 uv=float2(p.x/SPAN,p.y/TALL); half a0=step(0,uv.y)*step(uv.y,.995); uv.y=saturate(uv.y); half4 k=SAMPLE_TEXTURE2D(_ShoreSun,sampler_ShoreSun,uv); half3 s=SAMPLE_TEXTURE2D(_ShoreSky,sampler_ShoreSun,uv).rgb; return half4(k.rgb*sun+s*sky,k.a*a0); }
half4 frag(V i):SV_Target{ float d=i.wp.y-SeaLine(i.wp.x); clip(d+.02); float t=_Time.y; float2 q=i.wp.xy-float2(_WorldSpaceCameraPos.x,_SeaBounds.y+1.6); float cam=_WorldSpaceCameraPos.x; float2 near=float2(i.wp.x-cam*.86,q.y),far=float2(i.wp.x-cam*.95,q.y);
 half3 sun=_SunColor.rgb/max(max(_SunColor.r,_SunColor.g),max(_SunColor.b,.01)); half warm=saturate((_SeaTop.r-_SeaTop.b)*1.6+.15);
 half3 low=lerp(lerp(_SeaTop.rgb,sun,.52)*.88,_SeaTop.rgb*.62+sun*.05,_Night),high=lerp(_SeaTop.rgb*lerp(.42,.50,warm)+half3(.0,.06,.20)*(1-warm*.4),_SeaDeep.rgb*.42,_Night);
 half3 sky=lerp(low,high,smoothstep(.5,12.5,q.y));
 // sun by day, moon by night, with a glow that pools along the horizon
 float2 o=q-float2(5.2,lerp(6.6,4.9,warm*(1-_Night))); float r=length(o); half3 disc=lerp(sun*2.3,half3(.95,1,1.08)*1.25,_Night); half glow=exp(-r*.42)*.55+exp(-r*1.5)*.5; sky+=sun*glow*lerp(.62,.26,_Night)+sun*exp(-abs(q.y-1.4)*.62-abs(o.x)*.11)*lerp(.24,.07,_Night);
 float2 g=far*2.2,id=floor(g); float h=Hash(id); float2 at=frac(g)-.5-(float2(Hash(id+3),Hash(id+7))-.5)*.7; sky+=_Night*step(.78,h)*smoothstep(.075,0,length(at))*(.5+.5*sin(t*1.7+h*90))*(h-.7)*4*smoothstep(1.5,6,q.y);
 half face=smoothstep(.64,.58,r); sky=lerp(sky,disc*lerp(1,.80+.35*N(o*.45+.2),_Night),face);
 // clouds: thicker away from the light is darker, toward it they catch fire
 half n=Cloud(far),n2=Cloud(far-normalize(o)*1.1); half m=smoothstep(.47,.66,n)*smoothstep(1.6,4.2,q.y); half lit=saturate(.55+(n-n2)*5.5); half rim=(1-m)*m*4*exp(-r*.20);
 half3 cl=lerp(lerp(high,low,.55)*.92,lerp(half3(1,1,1),sun,.55)*1.02,lit)+sun*rim*.7; cl=lerp(cl,lerp(high*1.25,low*1.05+sun*.10,lit)+sun*rim*.30,_Night); sky=lerp(sky,cl,m*lerp(.88,.62,_Night));
 half3 c=sky;
 // mountains, mostly air by the time you see them
 half3 key=sun*lerp(1.12,.30,_Night),amb=lerp(lerp(_SeaTop.rgb,half3(.75,.85,1),.45)*.80,_SeaTop.rgb*.62,_Night);
 float2 fu=float2(far.x/44,(q.y-BEACH-.35)/5.5); half4 f=SAMPLE_TEXTURE2D(_ShoreFar,sampler_ShoreFar,float2(fu.x,saturate(fu.y))); half3 hill=(half3(.34,.44,.50)*(f.r*key*1.1+f.g*amb)); c=lerp(c,lerp(hill,low+sun*exp(-r*.3)*.25,lerp(.80,.52,saturate(fu.y*1.8))),f.a*step(0,fu.y)*step(fu.y,1));
 half4 b=Bay(near-float2(0,BEACH),key,amb); b.rgb=lerp(b.rgb,low+sun*exp(-r*.35)*.3,.10+.10*exp(-r*.4));
 // the sheltered water in front of the beach: it mirrors the bay and carries the sun's path
 float w=BEACH+.30-q.y; if(w>0){ float far01=saturate(w/BEACH); float2 rp=float2(near.x*.22,q.y*lerp(5,1.6,far01)); half wob=N(rp+float2(t*.02,t*.035))+N(rp*2.3-float2(t*.03,-t*.02))-1; half4 mir=Bay(float2(near.x+wob*.5,(BEACH+.12-q.y)*2.6+wob*.35),key,amb); half3 up=lerp(low,high,.35); half3 sea=lerp(_SeaTop.rgb*lerp(.62,.55,_Night),up,.42+wob*.35); sea=lerp(sea,mir.rgb*.8,mir.a*.45*smoothstep(.12,.62,w+wob*.25));
  half path=exp(-abs(o.x+wob*1.4)*lerp(1.5,.75,far01)); half spark=smoothstep(.10,.42,wob+path*.22); sea+=sun*path*(.22+spark*1.25)*lerp(1,.6,_Night); float shoreD=q.y-BEACH; sea=lerp(sea,sun*lerp(.95,.45,_Night),smoothstep(.10,.0,abs(shoreD+.03-wob*.10-.03*sin(t*.9+near.x*.7)))*.35); c=lerp(sea,c,step(BEACH+.30,q.y)); }
 c=lerp(c,b.rgb,b.a);
 // light spills over whatever stands in front of it
 c+=sun*exp(-r*.75)*lerp(.20,.08,_Night)*(1-face);
 // foam rides the edge
 half e=exp(-max(d,0)*13); half fo=N(float2(i.wp.x*.23-t*.03,t*.05)); c=lerp(c,lerp(_SeaTop.rgb,sun,.55)*lerp(1.12,.75,_Night),saturate(e*(.40+fo*.9))); return half4(c,saturate((d+.02)*22)); }
ENDHLSL }}}
