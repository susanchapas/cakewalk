// Full Screen Pass shader for the zoomies: a candy hologram tint, drifting glitter, twinkling four-point sparkles
// and a pulsing neon-lime edge glow. Strength is the global _Zoomies (0 to 1), set by DogController.
Shader "Cakewalk/Zoomies Glitter"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off Blend Off

        Pass
        {
            Name "Zoomies Glitter"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float _Zoomies;

            static const float3 Candy[5] =
            {
                float3(0.651, 0.961, 0.235),
                float3(1.000, 0.847, 0.290),
                float3(1.000, 0.557, 0.769),
                float3(0.765, 0.714, 0.949),
                float3(0.498, 0.698, 0.941)
            };

            float Hash(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float3 CandyAt(float x)
            {
                float i = frac(x) * 5;
                int a = (int)i;
                return SRGBToLinear(lerp(Candy[a], Candy[(a + 1) % 5], smoothstep(0, 1, frac(i))));
            }

            float3 Glitter(float2 pos, float t)
            {
                float2 g = (pos + float2(12, -40) * t) / 7;
                float2 cell = floor(g);
                float h = Hash(cell), h2 = Hash(cell + 17.13);
                float twinkle = pow(saturate(sin(t * (9 + h2 * 9) + h * 6.283)), 16) * step(0.86, h);
                float dotMask = saturate(1 - length(frac(g) - 0.5) * 2.2);
                float3 tint = h2 > 0.5 ? 1 : CandyAt(h2 * 2);
                return tint * twinkle * dotMask;
            }

            float Sparkles(float2 pos, float t)
            {
                float2 g = (pos + float2(0, -25) * t) / 140;
                float2 cell = floor(g);
                float h = Hash(cell);
                float2 jitter = float2(Hash(cell + 3.7), Hash(cell + 9.1)) - 0.5;
                float2 p = frac(g) - 0.5 - jitter * 0.5;
                float angle = t * 1.5 + h * 6.283;
                float s, c;
                sincos(angle, s, c);
                p = float2(c * p.x - s * p.y, s * p.x + c * p.y);
                float pop = pow(sin(frac(t * 1.3 + h) * PI), 3) * step(0.72, h);
                float r = 0.36 * pop + 1e-4;
                float ray = saturate(1 - abs(p.x) / (r * 0.14)) * saturate(1 - abs(p.y) / r)
                          + saturate(1 - abs(p.y) / (r * 0.14)) * saturate(1 - abs(p.x) / r);
                return saturate(ray) * pop;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;
                float3 color = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv).rgb;
                float z = saturate(_Zoomies) * 0.8;
                if (z <= 0.001)
                    return half4(color, 1);

                float t = _Time.y;
                float2 pos = uv * _ScreenParams.xy * (1080.0 / _ScreenParams.y);

                float luma = Luminance(color);
                color = max(0, lerp(luma, color, 1 + 0.3 * z));

                float3 holo = CandyAt(dot(pos, float2(0.6, 0.8)) / 700 - t * 0.4);
                color = lerp(color, color * (0.6 + holo * 0.9), 0.3 * z);

                float2 centre = (uv - 0.5) * float2(_ScreenParams.x / _ScreenParams.y, 1);
                float pulse = 0.65 + 0.35 * sin(t * TWO_PI / 0.5);
                float edge = smoothstep(0.6, 1.1, length(centre)) * pulse;
                color = lerp(color, SRGBToLinear(lerp(Candy[0], 1, 0.45)), edge * 0.25 * z);

                float3 neonWhite = SRGBToLinear(float3(0.92, 1, 0.82));
                color += (Glitter(pos, t) * 1.2 + Sparkles(pos, t) * 1.6 * neonWhite) * z;
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
