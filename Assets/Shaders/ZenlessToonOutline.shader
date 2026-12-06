Shader "ZenlessRunner/ToonOutline"
{
    Properties
    {
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor("Base Color", Color) = (1, 1, 1, 1)
        _BumpMap("Normal Map", 2D) = "bump" {}
        _ShadowColor("Shadow Tint", Color) = (0.46, 0.52, 0.64, 1)
        _ShadowThreshold("Shadow Threshold", Range(-0.5, 0.5)) = 0.08
        _ShadowFeather("Shadow Feather", Range(0.005, 0.25)) = 0.055
        _RimColor("Rim Light Color", Color) = (0.85, 0.94, 1.0, 1)
        _RimPower("Rim Power", Range(1.0, 8.0)) = 3.5
        _RimIntensity("Rim Intensity", Range(0.0, 1.5)) = 0.36
        _SpecColor("Specular Color", Color) = (1, 1, 1, 1)
        _SpecThreshold("Specular Threshold", Range(0.5, 0.99)) = 0.92
        [HDR] _EmissionColor("Emission Color", Color) = (0, 0, 0, 1)
        _OutlineColor("Outline Color", Color) = (0.07, 0.08, 0.11, 1)
        _OutlineWidth("Outline Width", Range(0.0, 0.06)) = 0.016
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "ToonForward"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS  : SV_POSITION;
                float2 uv          : TEXCOORD0;
                float3 positionWS  : TEXCOORD1;
                float3 normalWS    : TEXCOORD2;
                float  fogFactor   : TEXCOORD3;
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _ShadowColor;
                half _ShadowThreshold;
                half _ShadowFeather;
                half4 _RimColor;
                half _RimPower;
                half _RimIntensity;
                half4 _SpecColor;
                half _SpecThreshold;
                half4 _EmissionColor;
                half4 _OutlineColor;
                half _OutlineWidth;
            CBUFFER_END

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS);

                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS = normInputs.normalWS;
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * _BaseColor;
                float3 normalWS = normalize(input.normalWS);
                float3 viewDirWS = normalize(GetCameraPositionWS() - input.positionWS);

                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord);

                half NdotL = dot(normalWS, mainLight.direction);
                half lightTerm = NdotL * lerp(0.35h, 1.0h, mainLight.shadowAttenuation);
                half celMask = smoothstep(_ShadowThreshold - _ShadowFeather, _ShadowThreshold + _ShadowFeather, lightTerm);

                half3 litBase = albedo.rgb * mainLight.color;
                half3 shadowBase = albedo.rgb * _ShadowColor.rgb;
                half3 diffuse = lerp(shadowBase, litBase, celMask);

                // Crisp cel specular highlight
                float3 halfVec = normalize(mainLight.direction + viewDirWS);
                half NdotH = saturate(dot(normalWS, halfVec));
                half specMask = smoothstep(_SpecThreshold - 0.02h, _SpecThreshold + 0.02h, NdotH) * celMask;
                half3 spec = _SpecColor.rgb * specMask * 0.28h;

                // Stylized Fresnel rim light for silhouette readability
                half fresnel = pow(1.0h - saturate(dot(normalWS, viewDirWS)), _RimPower);
                half rimMask = smoothstep(0.35h, 0.72h, fresnel);
                half3 rim = _RimColor.rgb * rimMask * _RimIntensity;

                // Subtle overcast sky ambient fill
                half3 ambient = SampleSH(normalWS) * albedo.rgb * 0.42h;

                half3 finalColor = diffuse + spec + rim + ambient + _EmissionColor.rgb;
                finalColor = MixFog(finalColor, input.fogFactor);
                return half4(finalColor, 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ComicOutline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            ZWrite On

            HLSLPROGRAM
            #pragma vertex VertOutline
            #pragma fragment FragOutline
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float  fogFactor  : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _ShadowColor;
                half _ShadowThreshold;
                half _ShadowFeather;
                half4 _RimColor;
                half _RimPower;
                half _RimIntensity;
                half4 _SpecColor;
                half _SpecThreshold;
                half4 _EmissionColor;
                half4 _OutlineColor;
                half _OutlineWidth;
            CBUFFER_END

            Varyings VertOutline(Attributes input)
            {
                Varyings output;
                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normWS = normalize(TransformObjectToWorldNormal(input.normalOS));
                float camDist = distance(GetCameraPositionWS(), posWS);
                float distScale = clamp(camDist * 0.11, 0.55, 1.65);

                posWS += normWS * (_OutlineWidth * distScale);
                output.positionCS = TransformWorldToHClip(posWS);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 FragOutline(Varyings input) : SV_Target
            {
                half3 col = MixFog(_OutlineColor.rgb, input.fogFactor);
                return half4(col, 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma vertex VertShadow
            #pragma fragment FragShadow

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings VertShadow(Attributes input)
            {
                Varyings output;
                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normWS = TransformObjectToWorldNormal(input.normalOS);
                output.positionCS = TransformWorldToHClip(ApplyShadowBias(posWS, normWS, _LightDirection));
                return output;
            }

            half4 FragShadow(Varyings input) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma vertex VertDepth
            #pragma fragment FragDepth

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings VertDepth(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            half4 FragDepth(Varyings input) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }
}
