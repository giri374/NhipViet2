Shader "NhipViet/Drum Strike Particle"
{
    Properties
    {
        _Shape ("Shape", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Shape;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.color = input.color;
                output.uv = input.uv;
                return output;
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float2 p = input.uv * 2.0 - 1.0;
                float radius = length(p);
                float opacity;

                if (_Shape < 0.5)
                {
                    opacity = pow(saturate(1.0 - radius), 2.2);
                }
                else if (_Shape < 1.5)
                {
                    float angle = atan2(p.y, p.x);
                    float rays = pow(0.5 + 0.5 * cos(angle * 9.0), 4.0);
                    float edge = 0.28 + 0.61 * rays;
                    opacity = (1.0 - smoothstep(edge - 0.025, edge + 0.025, radius));
                }
                else if (_Shape < 2.5)
                {
                    float dist = abs(radius - 0.78);
                    opacity = 0.84 * (1.0 - smoothstep(0.012, 0.046, dist)) + 0.16 * exp(-dist * 19.0);
                    opacity *= 1.0 - smoothstep(0.93, 1.0, radius);
                }
                else if (_Shape < 3.5)
                {
                    opacity = pow(saturate(1.0 - abs(p.x)), 2.5) *
                              pow(saturate(1.0 - abs(p.y)), 1.4);
                }
                else
                {
                    // Curled lobes and a trailing ribbon.
                    p.x *= _Shape < 4.5 ? 1.0 : -1.0;
                    float2 q = p - float2(-0.26, 0.10);
                    float angle = atan2(q.y, q.x);
                    float curl = abs(length(q) - (0.34 + 0.047 * angle));
                    float lobe = abs(length(p - float2(0.28, -0.04)) - 0.22);
                    float tail = abs(p.y + 0.26 - 0.13 * sin(6.0 * p.x));
                    float ribbon = exp(-tail * 31.0) * smoothstep(-0.25, 0.02, p.x) *
                                   (1.0 - smoothstep(0.65, 0.95, p.x));
                    opacity = max(exp(-min(curl, lobe) * 23.0), ribbon);
                    opacity *= 1.0 - smoothstep(0.86, 1.0, radius);
                }

                return float4(input.color.rgb, input.color.a * opacity);
            }
            ENDHLSL
        }
    }
}

