Shader "NhipViet/Wrist Fire"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Phase ("Animation Phase", Float) = 0
        _Intensity ("Intensity", Range(0, 2)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One One
        ColorMask RGB

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"

            float _Phase;
            float _Intensity;

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            Varyings Vert(appdata_full input)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.uv = input.texcoord;
                output.color = input.color;
                return output;
            }

            float Hash(float value)
            {
                return frac(sin(value * 127.1 + 41.7) * 43758.5453);
            }

            float Tongue(float2 p, float width, float height, float lean)
            {
                float y = max(0, p.y / height);
                float taper = sqrt(saturate(1 - y)) * (1 - 0.48 * y);
                float side = abs(p.x - lean * y * y) / width;
                return (1 - smoothstep(taper - 0.10, taper + 0.09, side)) *
                       (1 - smoothstep(0.88, 1, y)) * smoothstep(-0.16, 0.045, p.y);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = float2(input.uv.x - 0.5, input.uv.y - 0.27);
                float t = _Time.y + _Phase;
                float flicker = sin(t * 13) * 0.035 + sin(t * 21.3) * 0.023;
                float2 plume = p;
                plume.x += max(0, p.y) * (0.26 * sin(p.y * 19 - t * 9) +
                                          0.11 * sin(p.y * 39 - t * 15));
                float orange = max(Tongue(plume, 0.155, 0.51 + flicker, -0.035),
                               max(Tongue(plume + float2(0.089, 0.025), 0.102, 0.30 - flicker, -0.15),
                                   Tongue(plume - float2(0.092, 0), 0.095, 0.38 + flicker, 0.12)));
                float inner = Tongue(plume, 0.118, 0.35 - flicker, 0.024);
                float core = Tongue(p, 0.069, 0.22 + flicker, -0.018);
                float2 glow = (p - float2(0, 0.10)) * float2(3.6, 2.8);
                float halo = pow(saturate(1 - length(glow)), 2.7);
                float3 color = float3(0.54, 0.072, 0.008) * halo +
                               float3(0.66, 0.092, 0.008) * orange +
                               float3(0.47, 0.45, 0.03) * inner +
                               float3(0.18, 0.38, 0.53) * core;

                [unroll] for (int i = 0; i < 10; i++)
                {
                    float life = t * (0.64 + Hash(i + 22) * 0.68) + i * 0.347;
                    float age = frac(life);
                    float seed = i * 37.1 + floor(life) * 2.17;
                    float2 ember = float2((Hash(seed) - 0.5) * (0.22 + age * 0.50),
                                          0.03 + age * (0.41 + Hash(seed + 63) * 0.29));
                    float2 delta = (p - ember) * float2(1, 0.52);
                    float radius = lerp(0.014, 0.004, age);
                    float spark = (1 - smoothstep(radius * 0.42, radius, length(delta))) *
                                  smoothstep(0, 0.12, age) * (1 - smoothstep(0.54, 1, age));
                    color += float3(1, 0.38, 0.055) * spark;
                }

                return half4(color * input.color.rgb * input.color.a * _Intensity, 0);
            }
            ENDHLSL
        }
    }
}
