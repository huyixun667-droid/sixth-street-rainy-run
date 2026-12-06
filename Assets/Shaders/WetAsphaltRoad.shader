Shader "ZenlessRunner/WetAsphaltRoad"
{
    Properties
    {
        _Paving("Use Sidewalk Pavers", Float) = 0
        _AsphaltColor("Dry Asphalt Color", Color) = (0.17, 0.19, 0.23, 1)
        _WetColor("Wet Puddle Asphalt Color", Color) = (0.08, 0.095, 0.125, 1)
        _LineColor("Road Marking Color", Color) = (0.90, 0.93, 0.96, 1)
        _ReflectionStrength("Planar Reflection Strength", Range(0.0, 1.2)) = 0.68
        _LaneHalfWidth("Lane Half Width", Float) = 1.5
        _EdgeHalfWidth("Edge Line Half Width", Float) = 4.65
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
            Name "WetRoadForward"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float4 screenPos  : TEXCOORD2;
                float  fogFactor  : TEXCOORD3;
            };

            TEXTURE2D(_RoadReflectionTex);
            SAMPLER(sampler_RoadReflectionTex);

            CBUFFER_START(UnityPerMaterial)
                float _Paving;
                half4 _AsphaltColor;
                half4 _WetColor;
                half4 _LineColor;
                half _ReflectionStrength;
                float _LaneHalfWidth;
                float _EdgeHalfWidth;
            CBUFFER_END

            float _RunnerRainStrength;

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float ValueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = Hash21(i);
                float b = Hash21(i + float2(1.0, 0.0));
                float c = Hash21(i + float2(0.0, 1.0));
                float d = Hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.screenPos = ComputeScreenPos(posInputs.positionCS);
                output.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 xz = input.positionWS.xz;

                float absX = abs(xz.x);
                float gutter = smoothstep(_EdgeHalfWidth - 1.9, _EdgeHalfWidth, absX);
                float poolBoundary = ValueNoise(xz * float2(1.27, 0.52)) * 0.53
                    + ValueNoise(xz * float2(3.2, 1.25)) * 0.29
                    + ValueNoise(xz * float2(7.1, 4.6)) * 0.18;
                float puddleShape = poolBoundary;
                float poolDepth = poolBoundary + gutter * 0.21;
                float wetMask = smoothstep(0.67, 0.76, poolDepth)
                    * lerp(0.14, 1.0, gutter);

                // Shallow troughs along each kerb hold separate stretches of rainwater.
                float bank = xz.x < 0 ? 11.7 : 37.2;
                float shoreNoise = ValueNoise(float2(bank, xz.y * 0.31));
                float poolRun = ValueNoise(float2(bank + 9.0, xz.y * 0.13))
                    + 0.12 * (puddleShape - 0.5);
                float shore = _EdgeHalfWidth - 1.1 + (shoreNoise - 0.5) * 0.95;
                float gutterPool = smoothstep(shore - 0.06, shore + 0.10, absX)
                    * smoothstep(0.29, 0.57, poolRun) * smoothstep(0.22, 0.50, puddleShape);
                wetMask = max(wetMask, gutterPool * 0.96);
                // Subpixel aggregate fades to its average instead of sparkling during a run.
                float footprint = max(fwidth(xz.x), fwidth(xz.y));
                float aggregateFade = 1.0 - smoothstep(0.007, 0.035, footprint);
                float grit = Hash21(floor(xz * 43.0));
                float grain = lerp(0.5, grit, aggregateFade);

                float innerDist = abs(absX - _LaneHalfWidth);
                float dashMask = step(frac(xz.y * 0.14), 0.56);
                float innerLine = (1.0 - smoothstep(0.055, 0.085, innerDist)) * dashMask;

                float outerDist = abs(absX - _EdgeHalfWidth);
                float outerLine = 1.0 - smoothstep(0.065, 0.10, outerDist);

                float lineMask = saturate(max(innerLine, outerLine));

                half3 roadAlbedo = lerp(_AsphaltColor.rgb, _WetColor.rgb, wetMask);
                float coarse = ValueNoise(xz * float2(3.4, 2.9));
                float track = 1.0 - smoothstep(0.16, 0.41, abs(frac((absX + 0.7) / 1.45) - 0.5));
                float streak = ValueNoise(xz * float2(6.8, 0.22));
                roadAlbedo *= lerp(0.85, 1.16, grain) * lerp(0.84, 1.13, coarse);
                roadAlbedo *= 1.0 - 0.13 * track * streak;
                // Longitudinal hairline repairs weave across the coarse aggregate.
                float crackWave = ValueNoise(xz * float2(1.1, 0.22)) * 0.72
                    + ValueNoise(xz * 1.95) * 0.12;
                float crackDist = abs(frac(xz.x / 2.63 + crackWave) - 0.5) * 2.63;
                float crack = (1.0 - smoothstep(0.005, 0.014 + footprint, crackDist))
                    * (1.0 - smoothstep(0.012, 0.06, footprint)) * smoothstep(0.47, 0.72, coarse);
                roadAlbedo *= 1.0 - 0.42 * crack;
                // Small clusters of missing paint are visible along the dash edges.
                float paintEdge = saturate(max(innerDist / 0.085 * innerLine,
                                               outerDist / 0.1 * outerLine));
                float paintNoise = ValueNoise(xz * float2(30.0, 12.0));
                float paintWear = smoothstep(0.26 + paintEdge * 0.17, 0.54 + paintEdge * 0.17, paintNoise);
                lineMask *= lerp(0.26, 0.96, lerp(0.72, paintWear, aggregateFade));

                if (_Paving > 0.5)
                {
                    // Staggered slate slabs, sampled in metres to align across pooled segments.
                    float2 tile = xz / float2(0.58, 0.90);
                    tile.y += 0.5 * fmod(abs(floor(tile.x)), 2.0);
                    float2 edge = (0.5 - abs(frac(tile) - 0.5)) * float2(0.58, 0.90);
                    float joint = min(edge.x, edge.y);
                    float pixel = max(0.001, max(fwidth(xz.x), fwidth(xz.y)));
                    float seam = 1.0 - smoothstep(0.004, 0.010 + pixel, joint);
                    seam *= 1.0 - smoothstep(0.025, 0.09, pixel);
                    float slab = Hash21(floor(tile));
                    float walkingPool = ValueNoise(xz * float2(1.5, .53));
                    wetMask = smoothstep(.48, .70, walkingPool * .78 + coarse * .22);
                    roadAlbedo = lerp(_AsphaltColor.rgb, _WetColor.rgb, wetMask * 0.73)
                        * lerp(0.86, 1.16, slab) * lerp(0.93, 1.07, grain)
                        * lerp(1.0, 0.64, seam);
                    // A cast-iron drain bed beside the kerb, staggered across the two pavements.
                    float drainZ = (frac((xz.y + bank) / 14.0) - 0.5) * 14.0;
                    float2 drainOffset = float2(absX - 5.80, drainZ);
                    float drainDistance = max(abs(drainOffset.x) - 0.19, abs(drainZ) - 0.46);
                    float ironPlate = (1.0 - smoothstep(-pixel, pixel, drainDistance))
                        * (1.0 - smoothstep(0.08, 0.25, pixel));
                    float inset = 1.0 - smoothstep(-0.036 - pixel, -0.036 + pixel, drainDistance);
                    float slotDistance = abs(frac(drainZ / 0.103) - 0.5) * 0.103;
                    float slots = (1.0 - smoothstep(0.013, 0.013 + pixel, slotDistance))
                        * inset * (1.0 - smoothstep(0.016, 0.055, pixel));
                    float halo = 1.0 - smoothstep(-0.03, 0.48, drainDistance + 0.11 * coarse);
                    roadAlbedo *= 1.0 - 0.20 * halo;
                    roadAlbedo = lerp(roadAlbedo, half3(0.135h, 0.146h, 0.152h)
                        * lerp(1.32h, 0.82h, inset) * (1.0h - 0.84h * slots), ironPlate);
                    wetMask = max(wetMask, halo * 0.78);
                    lineMask = 0.0;
                }
                roadAlbedo = lerp(roadAlbedo, _LineColor.rgb, (half)(lineMask * 0.88));

                // Lighting + real-time cast shadows
                float3 normalWS = normalize(input.normalWS);
                float3 viewDirWS = normalize(GetCameraPositionWS() - input.positionWS);
                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord);

                half NdotL = saturate(dot(normalWS, mainLight.direction));
                half shadow = lerp(0.45h, 1.0h, mainLight.shadowAttenuation);
                half3 ambient = SampleSH(normalWS) * 0.55h;
                half3 litRoad = roadAlbedo * (mainLight.color * NdotL * shadow + ambient);

                // Evaluate shop lamps in world space so their pools of light follow recycled segments.
                #if defined(_ADDITIONAL_LIGHTS) || defined(_ADDITIONAL_LIGHTS_VERTEX) || USE_CLUSTER_LIGHT_LOOP
                    InputData inputData = (InputData)0;
                    inputData.positionWS = input.positionWS;
                    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                    uint lampCount = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(lampCount)
                        Light lamp = GetAdditionalLight(lightIndex, input.positionWS);
                        half facing = saturate(dot(normalWS, lamp.direction));
                        half3 halfVector = SafeNormalize(lamp.direction + viewDirWS);
                        half highlight = pow(saturate(dot(normalWS, halfVector)), lerp(11.0h, 34.0h, wetMask));
                        half3 radiance = lamp.color * lamp.distanceAttenuation * facing;
                        litRoad += radiance * (roadAlbedo + highlight * lerp(0.013h, 0.42h, wetMask));
                    LIGHT_LOOP_END
                #endif
                // Walkways are included in the reflection camera. Use ambient sheen
                // here so the reflection pass never reads its own active target.
                if (_RunnerRainStrength > 0.001)
                {
                    float2 cell = xz * 4.2;
                    float2 id = floor(cell);
                    float phase = frac(_Time.y * 1.65 + Hash21(id));
                    float2 offset = (float2(Hash21(id + 11.2), Hash21(id - 7.1)) - .5) * .25;
                    float radius = length(frac(cell) - .5 - offset);
                    float width = max(.018, fwidth(radius));
                    float ring = 1.0 - smoothstep(0.0, width, abs(radius - phase * .34));
                    ring *= (1.0 - phase) * smoothstep(.04, .30, phase);
                    ring *= 1.0 - smoothstep(.09, .32, width);
                    litRoad += half3(.57h, .68h, .79h) * ring * wetMask * _RunnerRainStrength * .34h;
                }

                if (_Paving > 0.5)
                {
                    half grazing = pow(1.0h - saturate(dot(normalWS, viewDirWS)), 2.0h);
                    half3 skySheen = max(0.0h, SampleSH(reflect(-viewDirWS, normalWS)));
                    litRoad += skySheen * wetMask * (.22h + .78h * grazing) * _ReflectionStrength;
                    return half4(MixFog(litRoad, input.fogFactor), 1.0h);
                }
                // Planar reflection from _RoadReflectionTex (mirrored vertically)
                float2 screenUV = input.screenPos.xy / max(0.0001, input.screenPos.w);
                float ripple = ValueNoise(xz * float2(3.0, 6.0) + float2(0.0, _Time.y * 0.35)) - 0.5;
                float distortion = lerp(0.009, 0.002, wetMask);
                float2 reflUV = saturate(float2(screenUV.x, 1.0 - screenUV.y)
                    + float2(ripple * distortion * 0.4, ripple * distortion));
                float blur = lerp(0.0055, 0.001, wetMask);
                half3 reflColor = SAMPLE_TEXTURE2D(_RoadReflectionTex, sampler_RoadReflectionTex, reflUV).rgb * 0.55h;
                reflColor += SAMPLE_TEXTURE2D(_RoadReflectionTex, sampler_RoadReflectionTex, saturate(reflUV + float2(0.0, blur))).rgb * 0.225h;
                reflColor += SAMPLE_TEXTURE2D(_RoadReflectionTex, sampler_RoadReflectionTex, saturate(reflUV - float2(0.0, blur))).rgb * 0.225h;

                half fresnel = 0.30h + 0.70h * pow(1.0h - saturate(dot(normalWS, viewDirWS)), 3.0h);
                half edgeFade = smoothstep(0.0h, 0.022h, min(min(reflUV.x, 1.0 - reflUV.x), min(reflUV.y, 1.0 - reflUV.y)));
                half reflFactor = saturate(lerp(0.012h, 1.0h, wetMask) * _ReflectionStrength * fresnel
                    * edgeFade * (1.0h - (half)lineMask * 0.8h));

                // Overcast sky stays a muted glint, with the strongest reflections in curb pools.
                half reflectionLuma = dot(reflColor, half3(0.2126h, 0.7152h, 0.0722h));
                reflColor *= rcp(1.0h + 0.75h * reflectionLuma);
                half warmReflection = smoothstep(0.02h, 0.16h, reflColor.r - reflColor.b);
                // Preserve the reflected leaves and the warm shop windows where water collects.
                half waterReflectance = saturate(reflFactor * 0.81h + (half)gutterPool
                    * (0.13h + 0.27h * warmReflection) * edgeFade * (1.0h - (half)lineMask));
                half3 finalColor = lerp(litRoad, reflColor, waterReflectance);
                finalColor = MixFog(finalColor, input.fogFactor);
                return half4(finalColor, 1.0h);
            }
            ENDHLSL
        }
    }
}
