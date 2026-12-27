Shader "Deadline/Cinza" {
SubShader {
Tags { "Queue"="Transparent" "RenderType"="Transparent" }
Blend SrcAlpha One ZWrite Off Cull Off
Pass {
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float a:TEXCOORD1; };
v2f vert(float4 v:POSITION, float2 uv:TEXCOORD0) {
  v2f o;
  float3 caixa=float3(30,8,30);
  float3 p=v.xyz*caixa+_Time.y*float3(.35,-.12,.2);
  p.x+=sin(_Time.y*.7+v.z*40)*.4;
  p=(frac((p-_WorldSpaceCameraPos)/caixa+.5)-.5)*caixa+_WorldSpaceCameraPos;
  float2 c=(uv-.5)*.045;
  p+=UNITY_MATRIX_V[0].xyz*c.x+UNITY_MATRIX_V[1].xyz*c.y;
  o.pos=mul(UNITY_MATRIX_VP,float4(p,1));
  o.uv=uv;
  o.a=saturate(distance(p,_WorldSpaceCameraPos)-1.5);
  return o;
}
fixed4 frag(v2f i):SV_Target {
  float m=saturate(1-length(i.uv-.5)*2);
  return fixed4(.6,.65,.7,m*.45*i.a);
}
ENDCG
}}}
