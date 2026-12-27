Shader "Deadline/Ceu" {
SubShader {
Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
Cull Off ZWrite Off
Pass {
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
float3 _Lua;
struct v2f { float4 pos:SV_POSITION; float3 dir:TEXCOORD0; };
v2f vert(float4 v:POSITION) { v2f o; o.pos=UnityObjectToClipPos(v); o.dir=v.xyz; return o; }
float h(float2 p) { return frac(sin(dot(p,float2(12.9898,78.233)))*43758.5453); }
float ruido(float2 p) {
  float2 i=floor(p), f=frac(p); f=f*f*(3-2*f);
  return lerp(lerp(h(i),h(i+float2(1,0)),f.x), lerp(h(i+float2(0,1)),h(i+1),f.x), f.y);
}
float fbm(float2 p) { float s=0,a=.5; for(int k=0;k<4;k++){ s+=a*ruido(p); p*=2.03; a*=.5; } return s; }
fixed4 frag(v2f i):SV_Target {
  float3 d=normalize(i.dir);
  float alt=saturate(d.y);
  float lua=saturate(dot(d,normalize(_Lua)));
  // dispersão aproximada: horizonte claro, topo escuro, halo na lua
  float3 cor=lerp(float3(.20,.25,.27), float3(.015,.025,.07), pow(alt,.45));
  cor+=float3(.25,.32,.45)*pow(lua,12)*.5;
  cor+=smoothstep(.9994,.9997,lua)*float3(.95,.95,.85);
  // nuvens em camadas de ruído
  float2 uv=d.xz/(alt+.15)*1.6+_Time.y*.015;
  float n=smoothstep(.42,.75,fbm(uv));
  float borda=saturate(n-smoothstep(.42,.75,fbm(uv+_Lua.xz*.12)));
  float3 nuvem=float3(.07,.09,.13)+borda*float3(.25,.3,.4);
  cor=lerp(cor,nuvem,n*smoothstep(0,.2,d.y));
  return fixed4(cor,1);
}
ENDCG
}}}
