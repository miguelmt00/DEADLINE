Shader "Deadline/Ceu"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float3 _Lua;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 dir : TEXCOORD0;
            };

            v2f vert(float4 vertex : POSITION)
            {
                v2f output;
                output.pos = UnityObjectToClipPos(vertex);
                output.dir = vertex.xyz;
                return output;
            }

            float Hash(float2 p)
            {
                return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453);
            }

            float Noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(
                    lerp(Hash(i), Hash(i + float2(1, 0)), f.x),
                    lerp(Hash(i + float2(0, 1)), Hash(i + 1.0), f.x),
                    f.y
                );
            }

            float Fbm(float2 p)
            {
                float soma = 0.0;
                float amplitude = 0.5;
                for (int i = 0; i < 4; i++)
                {
                    soma += amplitude * Noise(p);
                    p *= 2.03;
                    amplitude *= 0.5;
                }
                return soma;
            }

            fixed4 frag(v2f input) : SV_Target
            {
                float3 direcao = normalize(input.dir);
                float altura = saturate(direcao.y);
                float lua = saturate(dot(direcao, normalize(_Lua)));

                float3 cor = lerp(
                    float3(0.18, 0.23, 0.27),
                    float3(0.012, 0.022, 0.065),
                    pow(altura, 0.45)
                );

                cor += float3(0.22, 0.29, 0.42) * pow(lua, 12.0) * 0.5;
                cor += smoothstep(0.9993, 0.9997, lua) * float3(0.9, 0.92, 0.85);

                float2 uv = direcao.xz / (altura + 0.15) * 1.6 + _Time.y * 0.012;
                float nuvens = smoothstep(0.42, 0.75, Fbm(uv));
                cor = lerp(cor, float3(0.055, 0.075, 0.11), nuvens * smoothstep(0.0, 0.2, direcao.y));

                return fixed4(cor, 1.0);
            }
            ENDCG
        }
    }
}
