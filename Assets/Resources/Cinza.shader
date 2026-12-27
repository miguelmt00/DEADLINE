Shader "Deadline/Cinza"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha One
        ZWrite Off
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float alpha : TEXCOORD1;
            };

            v2f vert(float4 vertex : POSITION, float2 uv : TEXCOORD0)
            {
                v2f output;
                float3 caixa = float3(30, 8, 30);
                float3 p = vertex.xyz * caixa + _Time.y * float3(0.35, -0.12, 0.2);
                p.x += sin(_Time.y * 0.7 + vertex.z * 40.0) * 0.4;
                p = (frac((p - _WorldSpaceCameraPos) / caixa + 0.5) - 0.5) * caixa + _WorldSpaceCameraPos;

                float2 deslocamento = (uv - 0.5) * 0.045;
                p += UNITY_MATRIX_V[0].xyz * deslocamento.x;
                p += UNITY_MATRIX_V[1].xyz * deslocamento.y;

                output.pos = mul(UNITY_MATRIX_VP, float4(p, 1.0));
                output.uv = uv;
                output.alpha = saturate(distance(p, _WorldSpaceCameraPos) - 1.5);
                return output;
            }

            fixed4 frag(v2f input) : SV_Target
            {
                float mascara = saturate(1.0 - length(input.uv - 0.5) * 2.0);
                return fixed4(0.6, 0.65, 0.7, mascara * 0.35 * input.alpha);
            }
            ENDCG
        }
    }
}
