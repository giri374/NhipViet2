Shader "NhipViet/Lantern Glow"
{
    Properties
    {
        _Brightness("Brightness", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }
        Pass
        {
            Blend One One
            ColorMask RGB
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half _Brightness;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(float4 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(positionOS.xyz);
                output.uv = uv;
                return output;
            }

            // Interpolate between irregular samples so the flame never snaps between frames.
            float FlameNoise(float time)
            {
                float sampleIndex = floor(time);
                float blend = frac(time);
                blend = blend * blend * (3.0 - 2.0 * blend);
                float from = frac(sin(sampleIndex * 127.1) * 43758.5453);
                float to = frac(sin((sampleIndex + 1.0) * 127.1) * 43758.5453);
                return lerp(from, to, blend);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float time = _Time.y;
                float swell = FlameNoise(time * 4.2 + 8.0);
                float flutter = FlameNoise(time * 13.0 + 31.0);
                float lean = FlameNoise(time * 6.0 + 17.0) * 2.0 - 1.0;
                float flare = lerp(swell, flutter, 0.30);

                float2 offset = input.uv * 2.0 - 1.0;
                float radiusSquared = dot(offset, offset);
                half halo = exp2(-lerp(6.6, 4.6, swell) * radiusSquared)
                          * (1.0 - smoothstep(0.50, 1.0, radiusSquared));

                // Anchor the base and let the tip stretch upward and sway.
                float2 flame = offset + float2(0.0, 0.043);
                flame.y /= lerp(0.13, 0.23, flare);
                flame.x -= lean * 0.070 * saturate(flame.y);
                flame.x /= lerp(0.099, 0.120, flutter) * lerp(1.0, 0.46, saturate(flame.y));
                half flameBody = exp2(-2.7 * dot(flame - float2(0.0, 0.27), flame - float2(0.0, 0.27)));
                half core = exp2(-7.0 * dot(flame, flame));
                float2 innerOffset = offset - float2(lean * 0.017, 0.029);
                half innerGlow = exp2(-34.0 * dot(innerOffset, innerOffset));

                half3 light = halo * lerp(0.67, 1.12, swell) * half3(0.20, 0.068, 0.005)
                            + innerGlow * lerp(0.53, 0.90, flare) * half3(0.46, 0.15, 0.012)
                            + flameBody * lerp(0.60, 1.12, flare) * half3(0.70, 0.34, 0.036)
                            + core * half3(0.72, 0.60, 0.26);
                return half4(light * _Brightness, 0.0);
            }
            ENDHLSL
        }
    }
}
