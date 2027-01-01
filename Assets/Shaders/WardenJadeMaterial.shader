Shader "BossRush/WardenJadeMaterial"
{
    Properties
    {
        _BaseColor ("Base Mineral Color", Color) = (0.10, 0.44, 0.31, 1)
        _DeepColor ("Deep Mineral Color", Color) = (0.02, 0.14, 0.11, 1)
        _MottleColor ("Cloudy Mineral Mottle", Color) = (0.34, 0.72, 0.56, 1)
        _SubsurfaceColor ("Backlit Jade Glow", Color) = (0.32, 0.88, 0.52, 1)
        _RimColor ("Fresnel Sheen Tint", Color) = (0.78, 0.96, 0.88, 1)
        _CoreBleedColor ("Core Bleed & Seam Glow", Color) = (1.00, 0.28, 0.10, 1)
        _KintsugiColor ("Kintsugi Gold Edge Color", Color) = (0.94, 0.76, 0.40, 1)
        _EmissionColor ("Ambient Emission", Color) = (0.01, 0.04, 0.03, 1)

        _CrystalAlpha ("Opacity", Range(0.25, 1.0)) = 0.84
        _EdgeAlphaBoost ("Fresnel Opacity Boost", Range(0.0, 0.5)) = 0.16
        _Smoothness ("Surface Smoothness", Range(0.05, 0.98)) = 0.78
        _Metallic ("Metallic", Range(0.0, 1.0)) = 0.0
        _ReflectionStrength ("Sky Reflection Strength", Range(0.0, 2.0)) = 0.95
        _FresnelPower ("Fresnel Sharpness", Range(1.0, 6.0)) = 3.2
        _FresnelStrength ("Fresnel Rim Strength", Range(0.0, 2.0)) = 0.70
        _SubsurfaceStrength ("Subsurface Jade Glow", Range(0.0, 2.0)) = 0.75
        _MottleStrength ("Seamless Mineral Mottling", Range(0.0, 1.0)) = 0.48
        _MottleScale ("Mineral Scale", Range(0.2, 4.0)) = 0.95
        _FacetBlend ("Faceted vs Smooth Normal", Range(0.0, 1.0)) = 0.75
        _MicroBumpStrength ("Stone Micro Grain", Range(0.0, 0.4)) = 0.06
        _VerticalGroundStrength ("Base Grounding Darken", Range(0.0, 1.0)) = 0.35

        _KintsugiWidth ("Seam Edge Width", Range(0.4, 3.5)) = 1.15
        _KintsugiStrength ("Kintsugi Seam Strength", Range(0.0, 2.5)) = 0.12
        _MatCapStrength ("Stylized MatCap Blend", Range(0.0, 1.0)) = 0.0

        _CoreBleedStrength ("Inner Core Light Bleed", Range(0.0, 2.5)) = 0.85
        _CoreFalloff ("Core Bleed Falloff", Range(0.2, 3.0)) = 0.78
        _BreathSpeed ("Core Breath Speed", Range(0.2, 8.0)) = 1.65
        _BreathDepth ("Core Breath Depth", Range(0.0, 1.5)) = 0.55

        _BossRootPos ("Boss Root World Position", Vector) = (0, 0, 0, 1)
        _CoreWorldPos ("Core World Position", Vector) = (0, 3.7, 0, 1)
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
        LOD 250

        // Pass 1: Depth prepass keeps all 28 overlapping plates sorting cleanly without cutting out the opaque inner core
        Pass
        {
            Name "WardenDepthPrepass"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Back
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex vertDepth
            #pragma fragment fragDepth
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings vertDepth(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            half4 fragDepth(Varyings input) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }

        // Pass 2: Seamless boss-space jade / terracotta / kintsugi / matcap shading with URP reflections and shadows
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull Back
            ZWrite Off
            ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 color      : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float3 bary       : TEXCOORD2;
                float  fogFactor  : TEXCOORD3;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _DeepColor;
                half4 _MottleColor;
                half4 _SubsurfaceColor;
                half4 _RimColor;
                half4 _CoreBleedColor;
                half4 _KintsugiColor;
                half4 _EmissionColor;

                half _CrystalAlpha;
                half _EdgeAlphaBoost;
                half _Smoothness;
                half _Metallic;
                half _ReflectionStrength;
                half _FresnelPower;
                half _FresnelStrength;
                half _SubsurfaceStrength;
                half _MottleStrength;
                half _MottleScale;
                half _FacetBlend;
                half _MicroBumpStrength;
                half _VerticalGroundStrength;

                half _KintsugiWidth;
                half _KintsugiStrength;
                half _MatCapStrength;

                half _CoreBleedStrength;
                half _CoreFalloff;
                half _BreathSpeed;
                half _BreathDepth;

                float4 _BossRootPos;
                float4 _CoreWorldPos;
            CBUFFER_END

            float Hash31(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float ValueNoise3D(float3 p)
            {
                float3 i = floor(p);
                float3 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);

                float n000 = Hash31(i + float3(0.0, 0.0, 0.0));
                float n100 = Hash31(i + float3(1.0, 0.0, 0.0));
                float n010 = Hash31(i + float3(0.0, 1.0, 0.0));
                float n110 = Hash31(i + float3(1.0, 1.0, 0.0));
                float n001 = Hash31(i + float3(0.0, 0.0, 1.0));
                float n101 = Hash31(i + float3(1.0, 0.0, 1.0));
                float n011 = Hash31(i + float3(0.0, 1.0, 1.0));
                float n111 = Hash31(i + float3(1.0, 1.0, 1.0));

                float nx00 = lerp(n000, n100, f.x);
                float nx10 = lerp(n010, n110, f.x);
                float nx01 = lerp(n001, n101, f.x);
                float nx11 = lerp(n011, n111, f.x);

                float nxy0 = lerp(nx00, nx10, f.y);
                float nxy1 = lerp(nx01, nx11, f.y);
                return lerp(nxy0, nxy1, f.z);
            }

            float MineralFbm(float3 bossPos)
            {
                float3 p = bossPos * _MottleScale;
                float n1 = ValueNoise3D(p);
                float n2 = ValueNoise3D(p * 2.15 + float3(4.3, 1.7, 9.2));
                return n1 * 0.65 + n2 * 0.35;
            }

            half3 EvaluateStylizedMatCap(float3 normalWS, half3 baseAlbedo, half3 rimTint)
            {
                float3 nView = normalize(TransformWorldToViewDir(normalWS));
                float2 uv = nView.xy;

                // Studio jade/porcelain dome: upper-left softbox key, soft teal sky fill, warm ground bounce
                float keySpot = smoothstep(0.55, 0.06, length(uv - float2(-0.34, 0.42)));
                float softBand = smoothstep(-0.35, 0.72, uv.y);
                float rimRing = pow(saturate(1.0 - saturate(nView.z)), 2.2);
                float warmBounce = smoothstep(0.15, -0.82, uv.y) * 0.22;

                half3 dome = lerp(baseAlbedo * 0.42, baseAlbedo * 1.18, softBand);
                dome += rimTint * (keySpot * 0.62 + rimRing * 0.42);
                dome += _SubsurfaceColor.rgb * warmBounce;
                return dome;
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS);

                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS = normInputs.normalWS;
                output.bary = input.color.xyz;
                output.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                // Seamless boss-root space so mineral mottling and gradients flow smoothly across all 28 plates
                float3 bossPos = input.positionWS - _BossRootPos.xyz;

                // Blend geometric facet normal with smooth normal + subtle seamless stone micro-grain
                float3 dpdx = ddx(input.positionWS);
                float3 dpdy = ddy(input.positionWS);
                float3 flatNormal = normalize(cross(dpdy, dpdx));
                if (dot(flatNormal, input.normalWS) < 0.0)
                {
                    flatNormal = -flatNormal;
                }

                float3 smoothNormal = normalize(input.normalWS);
                float3 N = normalize(lerp(smoothNormal, flatNormal, _FacetBlend));

                if (_MicroBumpStrength > 0.001)
                {
                    float3 gPos = bossPos * 5.2;
                    float gx = ValueNoise3D(gPos + float3(0.08, 0.0, 0.0)) - ValueNoise3D(gPos - float3(0.08, 0.0, 0.0));
                    float gy = ValueNoise3D(gPos + float3(0.0, 0.08, 0.0)) - ValueNoise3D(gPos - float3(0.0, 0.08, 0.0));
                    float gz = ValueNoise3D(gPos + float3(0.0, 0.0, 0.08)) - ValueNoise3D(gPos - float3(0.0, 0.0, 0.08));
                    N = normalize(N + float3(gx, gy, gz) * _MicroBumpStrength);
                }

                float3 viewDir = normalize(GetWorldSpaceViewDir(input.positionWS));
                float ndotv = saturate(dot(N, viewDir));

                // Real URP main light + soft self-shadows
                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                float3 lightDir = normalize(mainLight.direction);
                float shadowAtten = lerp(0.32, 1.0, mainLight.shadowAttenuation * mainLight.distanceAttenuation);
                float ndotl = saturate(dot(N, lightDir));

                // Seamless cloudy jade/stone mottling + vertical grounding gradient (darker ankles -> richer upper body)
                float mottle = MineralFbm(bossPos);
                float cloudBand = smoothstep(0.28, 0.78, mottle);
                float heightT = saturate(bossPos.y / 5.4);
                float groundMask = lerp(1.0 - _VerticalGroundStrength, 1.0, smoothstep(0.04, 0.52, heightT));

                half3 mineralAlbedo = lerp(_DeepColor.rgb, _BaseColor.rgb, saturate(0.28 + cloudBand * 0.72));
                mineralAlbedo = lerp(mineralAlbedo, _MottleColor.rgb, smoothstep(0.54, 0.90, mottle) * _MottleStrength);
                mineralAlbedo *= groundMask;

                // Diffuse + ambient sky/ground SH irradiance
                half3 ambientGI = SampleSH(N) * 0.58;
                half3 directDiffuse = mainLight.color * (ndotl * shadowAtten);
                half3 diffuseTerm = mineralAlbedo * (1.0 - _Metallic) * (directDiffuse + ambientGI);

                // Jade subsurface backlit translucency (warm luminous edges when light passes through stone)
                float wrapLight = saturate((dot(N, lightDir) + 0.48) / 1.48) * lerp(0.50, 1.0, mainLight.shadowAttenuation);
                float backScatter = pow(saturate(dot(viewDir, -normalize(lightDir + N * 0.42))), 2.5);
                float thinEdgeMask = pow(1.0 - ndotv, 1.55) * 0.65 + 0.35;
                half3 sssTerm = _SubsurfaceColor.rgb * _SubsurfaceStrength * (backScatter * 0.85 + wrapLight * 0.30) * thinEdgeMask * mainLight.color;

                // Physical-inspired Schlick Fresnel + URP Reflection Probe / Skybox reflection + tight GGX-style specular
                half perceptualRoughness = saturate(1.0 - _Smoothness);
                half3 f0 = lerp(half3(0.045, 0.045, 0.045), mineralAlbedo, _Metallic);
                float fresnelRaw = pow(1.0 - ndotv, _FresnelPower);
                half3 fresnelTerm = f0 + (1.0 - f0) * fresnelRaw;

                half3 reflectDir = reflect(-viewDir, N);
                half3 envReflect = GlossyEnvironmentReflection(reflectDir, perceptualRoughness, 1.0);
                half3 reflectionTerm = envReflect * fresnelTerm * _ReflectionStrength * lerp(0.35, 1.0, _Smoothness);

                float3 halfVec = normalize(lightDir + viewDir);
                float ndoth = saturate(dot(N, halfVec));
                float specPower = exp2(2.0 + _Smoothness * 7.2);
                float specNorm = (specPower + 8.0) * 0.0398;
                float specHighlight = pow(ndoth, specPower) * specNorm * shadowAtten * lerp(0.18, 1.0, _Smoothness);
                half3 specColor = lerp(_RimColor.rgb, mineralAlbedo, _Metallic) * mainLight.color * (specHighlight * 0.38);

                half3 rimSheen = _RimColor.rgb * (fresnelRaw * _FresnelStrength * lerp(0.25, 1.0, _Smoothness));

                // Inner Core radial light bleed + organic breathing wave unifying adjacent plates
                float3 coreVec = _CoreWorldPos.xyz - input.positionWS;
                float distFromCore = length(coreVec);
                float3 toCoreDir = coreVec / max(distFromCore, 0.001);
                float coreRadial = exp(-distFromCore * _CoreFalloff);
                float rawWave = sin((_Time.y * _BreathSpeed) - (distFromCore * 0.72)) * 0.5 + 0.5;
                float breathPulse = smoothstep(0.10, 0.90, rawWave);
                float coreBreathScale = 0.72 + (breathPulse * 0.58 * _BreathDepth);

                // Crevice/inward faces catch more internal core warmth so joints look alive
                float inwardMask = saturate(dot(-N, toCoreDir) * 0.55 + 0.45);
                half3 coreBleed = _CoreBleedColor.rgb * (coreRadial * inwardMask * _CoreBleedStrength * coreBreathScale);

                // Organic broken Kintsugi edge seams (modulated by seamless boss noise so never a uniform grid)
                float3 fw = max(fwidth(input.bary), float3(0.0005, 0.0005, 0.0005));
                float3 edgeAA = smoothstep(float3(0.0, 0.0, 0.0), fw * _KintsugiWidth, input.bary);
                float rawEdge = 1.0 - min(edgeAA.x, min(edgeAA.y, edgeAA.z));
                float edgeBreakup = smoothstep(0.28, 0.78, mottle + coreRadial * 0.42);
                half3 seamCol = lerp(_KintsugiColor.rgb, _CoreBleedColor.rgb * 1.45, saturate(coreRadial * 1.15 * breathPulse));
                half3 kintsugiTerm = seamCol * (rawEdge * edgeBreakup * _KintsugiStrength);

                half3 pbrColor = diffuseTerm + sssTerm + reflectionTerm + specColor + rimSheen + coreBleed + kintsugiTerm + _EmissionColor.rgb;

                // Optional stylized MatCap blend (Option 3) while keeping real shadows and core bleed
                if (_MatCapStrength > 0.001)
                {
                    half3 matCapCol = EvaluateStylizedMatCap(N, mineralAlbedo, _RimColor.rgb) * lerp(0.55, 1.0, shadowAtten);
                    pbrColor = lerp(pbrColor, matCapCol + coreBleed + kintsugiTerm + specColor * 0.45, _MatCapStrength);
                }

                half3 finalRgb = MixFog(pbrColor, input.fogFactor);
                half alpha = saturate(_CrystalAlpha + (fresnelRaw * _EdgeAlphaBoost) + (rawEdge * _KintsugiStrength * 0.10));
                return half4(finalRgb, alpha);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings vertShadow(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            half4 fragShadow(Varyings input) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
