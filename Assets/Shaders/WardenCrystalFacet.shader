Shader "BossRush/WardenCrystalFacet"
{
    Properties
    {
        _BaseColor ("Base Crystal Color", Color) = (0.14, 0.78, 0.84, 1)
        _ShadowColor ("Shadow Recess Color", Color) = (0.03, 0.12, 0.24, 1)
        _RimColor ("Fresnel & Bevel Color", Color) = (0.82, 0.99, 1.0, 1)
        _PrismColor ("Prismatic Accent Color", Color) = (0.64, 0.52, 1.0, 1)
        _FractureColor ("Internal Fracture Color", Color) = (0.76, 0.96, 1.0, 1)
        _CoreBreathColor ("Core Breath Color", Color) = (0.64, 0.38, 1.0, 1)
        _EmissionColor ("Inner Emission", Color) = (0.03, 0.20, 0.26, 1)
        _CrystalAlpha ("Crystal Opacity", Range(0.2, 1.0)) = 0.62
        _EdgeAlphaBoost ("Edge Opacity Boost", Range(0.0, 0.5)) = 0.34
        _EdgeWidth ("Bevel Edge Width", Range(0.5, 4.0)) = 1.05
        _EdgeStrength ("Bevel Edge Glow", Range(0.0, 2.0)) = 0.28
        _FractureStrength ("Internal Fracture Strength", Range(0.0, 2.0)) = 0.36
        _BreathSpeed ("Core Breath Speed", Range(0.2, 8.0)) = 1.85
        _BreathDepth ("Core Breath Intensity", Range(0.0, 2.0)) = 0.85
        _CoreWorldPos ("Core World Position", Vector) = (0, 3.7, 0, 1)
        _RimPower ("Rim Sharpness", Range(0.8, 6.0)) = 2.2
        _RimStrength ("Rim Strength", Range(0.0, 2.0)) = 0.95
        _SpecStrength ("Facet Specular", Range(0.0, 2.0)) = 0.90
        _SpecPower ("Specular Tightness", Range(4.0, 64.0)) = 26.0
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
        LOD 200

        // Pass 1: Depth-only prepass writes front crystal depth so limbs never sort inside-out,
        // while keeping the already-drawn opaque Inner Prism Core intact behind it.
        Pass
        {
            Name "CrystalDepthPrepass"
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

        // Pass 2: Cut-crystal faceted shading + anti-aliased edge bevels + parallax internal fractures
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
                float3 positionOS : TEXCOORD2;
                float3 bary       : TEXCOORD3;
                float  fogFactor  : TEXCOORD4;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _ShadowColor;
                half4 _RimColor;
                half4 _PrismColor;
                half4 _FractureColor;
                half4 _CoreBreathColor;
                half4 _EmissionColor;
                half  _CrystalAlpha;
                half  _EdgeAlphaBoost;
                half  _EdgeWidth;
                half  _EdgeStrength;
                half  _FractureStrength;
                half  _BreathSpeed;
                half  _BreathDepth;
                float4 _CoreWorldPos;
                half  _RimPower;
                half  _RimStrength;
                half  _SpecStrength;
                half  _SpecPower;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS);

                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS = normInputs.normalWS;
                output.positionOS = input.positionOS.xyz;
                output.bary = input.color.xyz;
                output.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return output;
            }

            float EvaluateAngularFractures(float3 samplePos, float scale, float lineWidth)
            {
                float3 p = samplePos * scale;
                float3 angularWarp = abs(frac(p.yzx * 0.42 + 0.19) - 0.5);
                float3 q = p + angularWarp * 0.88;

                // Two sparse non-orthogonal cleavage planes so fractures look like rare stress cracks, not a grid
                float c1 = abs(frac(dot(q, float3(0.76, 0.48, 0.44)) + 0.17) - 0.5);
                float c2 = abs(frac(dot(q, float3(-0.42, 0.82, 0.39)) + 0.61) - 0.5);
                float minDist = min(c1, c2);
                return 1.0 - smoothstep(0.0, lineWidth, minDist);
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 dpdx = ddx(input.positionWS);
                float3 dpdy = ddy(input.positionWS);
                float3 flatNormal = normalize(cross(dpdy, dpdx));
                if (dot(flatNormal, input.normalWS) < 0.0)
                {
                    flatNormal = -flatNormal;
                }

                float3 viewDir = normalize(GetWorldSpaceViewDir(input.positionWS));
                Light mainLight = GetMainLight();
                float3 lightDir = normalize(mainLight.direction);

                // Stepped crisp faceted lighting with strong light/dark crystal plane contrast
                float ndotl = dot(flatNormal, lightDir);
                float primaryBand = smoothstep(-0.22, 0.68, ndotl);
                float3 fillDir = normalize(float3(-0.62, 0.52, -0.58));
                float fillBand = saturate(dot(flatNormal, fillDir)) * 0.30;
                float topFacet = saturate(flatNormal.y * 0.5 + 0.5) * 0.20;

                float shade = saturate(primaryBand * 0.80 + fillBand + topFacet);
                half3 crystalBody = lerp(_ShadowColor.rgb, _BaseColor.rgb, shade);

                // Asymmetrical clustered stress mask so fractures concentrate off-center while leaving clean glassy planes
                float3 viewDirOS = normalize(TransformWorldToObjectDir(viewDir));
                float asymCluster = sin(dot(input.positionOS, float3(1.85, 0.95, -1.25)) + 0.7) * 0.5 + 0.5;
                float stressMask = smoothstep(0.36, 0.82, asymCluster + (input.positionOS.x * 0.28));

                float shallowCrack = EvaluateAngularFractures(input.positionOS - (viewDirOS * 0.14), 1.55, 0.022);
                float deepCrack = EvaluateAngularFractures(input.positionOS - (viewDirOS * 0.34), 1.15, 0.030) * 0.45;
                float fractureMask = saturate(shallowCrack + deepCrack) * stressMask;

                // Carved-in crystal groove around each fracture: darkens subtly on exhale, replaces cyan with glowing core violet on inhale!
                float carvedGroove = EvaluateAngularFractures(input.positionOS - (viewDirOS * 0.15), 1.55, 0.075) * stressMask;
                float fractureActive = saturate(_FractureStrength);
                float distFromCore = length(input.positionWS - _CoreWorldPos.xyz);
                float rawWave = sin((_Time.y * _BreathSpeed) - (distFromCore * 0.65)) * 0.5 + 0.5;
                float breathPulse = smoothstep(0.08, 0.92, rawWave);
                float coreProximity = saturate(1.25 - (distFromCore * 0.14));

                // Replace cyan inside the carved groove with recessed shadow (exhale) -> saturated core glow (inhale)
                half3 recessedDark = _ShadowColor.rgb * 0.65;
                half3 breathingCore = _CoreBreathColor.rgb * (1.20 + (breathPulse * 0.65 * _BreathDepth));
                half3 grooveFill = lerp(recessedDark, breathingCore, breathPulse * coreProximity);
                float grooveWeight = saturate(carvedGroove * fractureActive * (0.35 + (breathPulse * 0.60)));
                crystalBody = lerp(crystalBody, grooveFill, grooveWeight);

                // Razor-thin bevel glint gated by light + Fresnel so shadowed seams stay dark instead of neon wireframe
                float3 fw = max(fwidth(input.bary), float3(0.0005, 0.0005, 0.0005));
                float3 edgeAA = smoothstep(float3(0.0, 0.0, 0.0), fw * _EdgeWidth, input.bary);
                float rawBevel = 1.0 - min(edgeAA.x, min(edgeAA.y, edgeAA.z));

                float3 halfVec = normalize(lightDir + viewDir);
                float spec = pow(saturate(dot(flatNormal, halfVec)), _SpecPower) * _SpecStrength;
                float fresnel = pow(1.0 - saturate(dot(flatNormal, viewDir)), _RimPower);
                half3 prismRim = lerp(_RimColor.rgb, _PrismColor.rgb, saturate(fresnel * 0.85 - 0.15));

                float bevelLightGate = saturate(primaryBand * 0.65 + fresnel * 0.70 + spec * 0.85);
                float bevelEdge = rawBevel * bevelLightGate;

                half3 edgeColor = _RimColor.rgb * (bevelEdge * _EdgeStrength);
                half3 activeCrackTint = lerp(_FractureColor.rgb * 0.75, _CoreBreathColor.rgb * 1.65, saturate(0.25 + (breathPulse * 0.75)));
                half3 crackColor = activeCrackTint * (fractureMask * _FractureStrength * (0.35 + (breathPulse * 0.95 * _BreathDepth)));
                half3 specColor = _RimColor.rgb * spec;
                half3 rimGlow = prismRim * (fresnel * _RimStrength);

                half3 finalRgb = crystalBody + edgeColor + crackColor + specColor + rimGlow + _EmissionColor.rgb;
                finalRgb = MixFog(finalRgb, input.fogFactor);

                half alpha = saturate(_CrystalAlpha + (fresnel * _EdgeAlphaBoost) + (bevelEdge * 0.14) + (carvedGroove * fractureActive * 0.22) + (spec * 0.22));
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
