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
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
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
                float _RevealProgress;
                float _FadeAlpha;
                float _FlashAmount;
                float _EmissionBoost;
                float _UnlitGroovePreview;
                float4 _SlabCenterXZ;
                float _SlabWorldRadius;
                float _UseSlabMask;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionHCS = TransformWorldToHClip(OUT.positionWS);
                OUT.uv = TRANSFORM_TEX(IN.uv, _MainTex);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 centered = (IN.uv - 0.5) * 2.0;
                float radialDist = length(centered) / 0.96;
                clip(1.04 - radialDist);

                half4 mask = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv);
                half runeStroke = mask.r;
                half carveGroove = mask.g;
                float jitter = (mask.b - 0.5) * 0.055;

                float localRadius = radialDist + jitter;

                // Spatial color strictly by proximity to the tree (blue near trunk -> violet -> crimson at blast edge)
                float innerToMid = smoothstep(0.14, 0.56, radialDist);
                float midToOuter = smoothstep(0.48, 0.92, radialDist);
                half3 spatialColor = lerp(_InnerColor.rgb, _MidColor.rgb, innerToMid);
                spatialColor = lerp(spatialColor, _OuterColor.rgb, midToOuter);

                // Progressive outward formation mask
                float litMask = 1.0 - smoothstep(_RevealProgress - 0.065, _RevealProgress + 0.015, localRadius);

                // Bright advancing inscription spark right at the moving frontier while forming
                float frontierDist = (localRadius - _RevealProgress) * 18.0;
                float frontierSpark = exp(-(frontierDist * frontierDist)) * saturate((1.06 - _RevealProgress) * 5.0);

                // Subtle preplaced carved groove slightly ahead of the expanding glow
                float grooveLead = 1.0 - smoothstep(_RevealProgress + 0.04, _RevealProgress + 0.24, localRadius);
                float groovePresence = carveGroove * max(litMask * 0.78, grooveLead * _UnlitGroovePreview);

                // Outer crimson containment seal surge on detonation
                float outerSealBand = smoothstep(0.88, 0.96, radialDist);
                float impactBoost = _FlashAmount * (1.25 + (outerSealBand * 1.15));

                float strokePresence = runeStroke * litMask;

                // World-space shattered stone slab mask: runes break cleanly across cracks & central crater at ANY blast radius
                float stonePresence = 1.0;
                float fractureEdgeEnergy = 0.0;
                if (_UseSlabMask > 0.5)
                {
                    float invDiam = 1.0 / max(1.0, _SlabWorldRadius * 2.0);
                    float2 slabUv = ((IN.positionWS.xz - _SlabCenterXZ.xy) * invDiam) + 0.5;
                    half2 slabSample = SAMPLE_TEXTURE2D(_SlabMaskTex, sampler_SlabMaskTex, slabUv).rg;
                    stonePresence = slabSample.r;
                    // Subtle arcane fissure edge glint along shattered stone edges when actively lit
                    fractureEdgeEnergy = slabSample.g * litMask * saturate((_EmissionBoost - 0.65) * 0.45) * 0.35;
                }

                groovePresence = groovePresence * stonePresence;
                strokePresence = saturate((strokePresence * stonePresence) + fractureEdgeEnergy);

                half3 glowingColor = lerp(spatialColor, half3(1.0, 0.82, 0.75), (_FlashAmount * 0.38) + (frontierSpark * 0.22));
                half3 emissiveRgb = glowingColor * (_EmissionBoost + impactBoost + (frontierSpark * 1.15));

                float combinedAlpha = saturate(max(groovePresence, strokePresence * (1.0 + _FlashAmount * 0.35))) * _FadeAlpha;
                half3 finalRgb = lerp(_GrooveColor.rgb, emissiveRgb, saturate(strokePresence * 1.45));

                return half4(finalRgb, combinedAlpha);
            }
            ENDHLSL
        }
    }
}
