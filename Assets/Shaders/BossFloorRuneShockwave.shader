Shader "BossRush/BossFloorRuneShockwave"
{
    Properties
    {
        _MainTex ("Rune Mask (R=Stroke, G=Groove, B=Jitter)", 2D) = "black" {}
        _InnerColor ("Inner Color (Near Trunk)", Color) = (0.06, 0.56, 1.0, 1.0)
        _MidColor ("Mid Color", Color) = (0.50, 0.14, 0.90, 1.0)
        _OuterColor ("Outer Color (Blast Edge)", Color) = (0.92, 0.03, 0.05, 1.0)
        _GrooveColor ("Carved Groove Color", Color) = (0.05, 0.04, 0.07, 1.0)
        _RevealProgress ("Reveal Progress", Range(0.0, 1.25)) = 1.0
        _FadeAlpha ("Fade Alpha", Range(0.0, 1.0)) = 1.0
        _FlashAmount ("Detonation Flash", Range(0.0, 1.0)) = 0.0
        _EmissionBoost ("Emission Boost", Range(0.5, 4.0)) = 2.0
        _UnlitGroovePreview ("Ahead-of-Wave Carved Preview", Range(0.0, 0.6)) = 0.22
        _SlabMaskTex ("World Slab Stone Mask (R=Stone, G=FractureEdge)", 2D) = "white" {}
        _SlabCenterXZ ("World Slab Center XZ", Vector) = (3.05, -16.50, 0.0, 0.0)
        _SlabWorldRadius ("World Slab Radius", Float) = 22.5
        _UseSlabMask ("Use World Slab Fragment Mask", Range(0.0, 1.0)) = 0.0
        _ActiveBlastFraction ("Active Blast Fraction (Target / Slab)", Range(0.05, 1.0)) = 1.0
        _AmbientBreathPhase ("Ambient Breath Phase", Float) = 0.0
        _AmbientBreathRipple ("Ambient Breath Ripple Strength", Range(0.0, 1.0)) = 0.0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent-10"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "FloorRuneForward"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float4 uvAndSlabUv : TEXCOORD0;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_SlabMaskTex);
            SAMPLER(sampler_SlabMaskTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _InnerColor;
                half4 _MidColor;
                half4 _OuterColor;
                half4 _GrooveColor;
                half _RevealProgress;
                half _FadeAlpha;
                half _FlashAmount;
                half _EmissionBoost;
                half _UnlitGroovePreview;
                float4 _SlabCenterXZ;
                float _SlabWorldRadius;
                half _UseSlabMask;
                float _ActiveBlastFraction;
                float _AmbientBreathPhase;
                half _AmbientBreathRipple;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 positionWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionHCS = TransformWorldToHClip(positionWS);
                float invDiam = 1.0 / max(1.0, _SlabWorldRadius * 2.0);
                float2 slabUv = ((positionWS.xz - _SlabCenterXZ.xy) * invDiam) + 0.5;
                OUT.uvAndSlabUv = float4(TRANSFORM_TEX(IN.uv, _MainTex), slabUv);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 uv = IN.uvAndSlabUv.xy;
                float2 centered = (uv - 0.5) * 2.0;
                float radialDist = length(centered) * 1.0416667;
                float blastFrac = max(0.05, _ActiveBlastFraction);
                float blastDist = radialDist / blastFrac;
                clip(1.04 - max(radialDist, blastDist));

                half4 mask = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
                half runeStroke = mask.r;
                half carveGroove = mask.g;
                float jitter = ((float)mask.b - 0.5) * 0.055;

                float localBlast = blastDist + jitter;

                // Spatial color strictly by proximity to the tree relative to the intended blast radius
                half innerToMid = (half)smoothstep(0.14, 0.56, blastDist);
                half midToOuter = (half)smoothstep(0.48, 0.92, blastDist);
                half3 spatialColor = lerp(_InnerColor.rgb, _MidColor.rgb, innerToMid);
                spatialColor = lerp(spatialColor, _OuterColor.rgb, midToOuter);

                // Progressive outward formation mask within the intended blast radius
                float reveal = (float)_RevealProgress;
                half litMask = (half)(1.0 - smoothstep(reveal - 0.065, reveal + 0.015, localBlast));

                // Bright advancing inscription spark right at the moving frontier while forming
                half frontierDist = (half)((localBlast - reveal) * 18.0);
                half frontierSpark = exp(-(frontierDist * frontierDist)) * saturate(((half)1.06 - _RevealProgress) * (half)5.0);

                // Crisp crimson boundary ring at blastDist == 1.0 whenever targetRadius < full 22.5m carved slab
                half isSubSlab = (half)(1.0 - smoothstep(0.95, 0.995, blastFrac));
                float ringHalfWidth = 0.011 / blastFrac;
                half outerBoundRing = (half)(1.0 - smoothstep(ringHalfWidth * 0.45, ringHalfWidth * 1.45, abs(blastDist - 0.992))) * isSubSlab;
                half innerBoundRing = (half)(1.0 - smoothstep(ringHalfWidth * 0.25, ringHalfWidth * 0.85, abs(blastDist - 0.956))) * isSubSlab * (half)0.72;
                half boundRingMask = max(outerBoundRing, innerBoundRing);

                // Keep all strokes & grooves cleanly confined inside the intended blast boundary
                half withinBlast = (half)(1.0 - smoothstep(0.998, 1.028, blastDist));

                // Subtle preplaced carved groove slightly ahead of the expanding glow
                half grooveLead = (half)(1.0 - smoothstep(reveal + 0.04, reveal + 0.24, localBlast));
                half groovePresence = carveGroove * max(litMask * (half)0.78, grooveLead * _UnlitGroovePreview) * withinBlast;

                // Outer crimson containment seal surge on detonation
                half outerSealBand = (half)smoothstep(0.88, 0.96, blastDist);
                half impactBoost = _FlashAmount * ((half)1.25 + (outerSealBand * (half)1.15));

                half boundRingLit = boundRingMask * max(litMask, saturate(_RevealProgress * (half)0.32) * (half)0.28);
                half strokePresence = max(runeStroke * litMask * withinBlast, boundRingLit);

                // World-space shattered stone slab mask: runes & containment ring break cleanly across cracks & central crater
                half stonePresence = (half)1.0;
                half fractureEdgeEnergy = (half)0.0;
                half fractureEdgeMask = (half)0.0;
                if (_UseSlabMask > (half)0.5)
                {
                    half2 slabSample = SAMPLE_TEXTURE2D(_SlabMaskTex, sampler_SlabMaskTex, IN.uvAndSlabUv.zw).rg;
                    stonePresence = slabSample.r;
                    fractureEdgeMask = slabSample.g * litMask * withinBlast;
                    // Subtle arcane fissure edge glint along shattered stone edges when actively lit inside the blast zone
                    fractureEdgeEnergy = fractureEdgeMask * saturate((_EmissionBoost - (half)0.65) * (half)0.45) * (half)0.35;
                }

                half breathMod = (half)1.0;
                UNITY_BRANCH
                if (_AmbientBreathRipple > (half)0.001)
                {
                    half breathWave = (half)0.5 + ((half)0.5 * (half)sin((radialDist * 7.5) - _AmbientBreathPhase));
                    breathMod = lerp((half)1.0 - (_AmbientBreathRipple * (half)0.45), (half)1.0 + (_AmbientBreathRipple * (half)0.55), breathWave);
                    fractureEdgeEnergy = fractureEdgeEnergy + (fractureEdgeMask * _AmbientBreathRipple * breathWave * (half)0.18);
                }

                groovePresence = groovePresence * stonePresence;
                strokePresence = saturate((strokePresence * stonePresence) + fractureEdgeEnergy);

                half3 glowingColor = lerp(spatialColor, half3(1.0, 0.82, 0.75), (_FlashAmount * (half)0.38) + (frontierSpark * (half)0.22));
                half3 emissiveRgb = glowingColor * ((_EmissionBoost * breathMod) + impactBoost + (frontierSpark * (half)1.15));

                half combinedAlpha = saturate(max(groovePresence, strokePresence * ((half)1.0 + (_FlashAmount * (half)0.35)))) * _FadeAlpha;
                half3 finalRgb = lerp(_GrooveColor.rgb, emissiveRgb, saturate(strokePresence * (half)1.45));

                return half4(finalRgb, combinedAlpha);
            }
            ENDHLSL
        }
    }
}
