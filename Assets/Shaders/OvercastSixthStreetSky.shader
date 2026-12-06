Shader "ZenlessRunner/OvercastSixthStreetSky"
{
    Properties
    {
        _HorizonColor("Horizon Mist Color", Color) = (0.76, 0.82, 0.88, 1)
        _MidSkyColor("Mid Overcast Sky", Color) = (0.60, 0.68, 0.77, 1)
        _ZenithColor("Zenith Cloud Grey", Color) = (0.45, 0.54, 0.64, 1)
        _CloudHighlight("Cloud Highlight", Color) = (0.87, 0.91, 0.95, 1)
        _GroundColor("Below Horizon Slate", Color) = (0.30, 0.34, 0.39, 1)
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Background"
            "RenderType" = "Background"
            "PreviewType" = "Skybox"
        }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 dir        : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _HorizonColor;
                half4 _MidSkyColor;
                half4 _ZenithColor;
                half4 _CloudHighlight;
                half4 _GroundColor;
            CBUFFER_END

            float Hash21(float2 p)
            {
                p = frac(p * float2(127.1, 311.7));
                p += dot(p, p + 34.5);
                return frac(p.x * p.y);
            }

            float Noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(
                    lerp(Hash21(i), Hash21(i + float2(1.0, 0.0)), f.x),
                    lerp(Hash21(i + float2(0.0, 1.0)), Hash21(i + float2(1.0, 1.0)), f.x),
                    f.y);
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.dir = input.positionOS.xyz;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 d = normalize(input.dir);
                float y = d.y;

                if (y < 0.0)
                {
                    half groundMix = saturate((half)(-y * 4.0));
                    return half4(lerp(_HorizonColor.rgb, _GroundColor.rgb, groundMix), 1.0h);
                }

                half3 sky = lerp(_HorizonColor.rgb, _MidSkyColor.rgb, smoothstep(0.0h, 0.35h, (half)y));
                sky = lerp(sky, _ZenithColor.rgb, smoothstep(0.25h, 0.85h, (half)y));

                // Layer broad low banks and small wind-stretched breaks above the street.
                float2 uv = d.xz / (y + 0.12);
                uv += float2(_Time.y * 0.003, 0.0);
                uv += (Noise(uv * 0.75) - 0.5) * 0.65;
                float bank = Noise(uv * float2(1.15, 1.85)) * 0.55;
                bank += Noise(uv * 3.7 + 11.0) * 0.29;
                bank += Noise(uv * 9.0) * 0.12 + Noise(uv * 19.0) * 0.04;
                half fade = smoothstep(0.01, 0.14, y);
                half3 shadow = lerp(_ZenithColor.rgb, half3(0.21, 0.22, 0.26), 0.45h);
                half3 clouds = lerp(shadow, _CloudHighlight.rgb, smoothstep(0.29, 0.71, bank));
                sky = lerp(sky, clouds, 0.75h * fade);
                return half4(sky, 1.0h);
            }
            ENDHLSL
        }
    }
}
