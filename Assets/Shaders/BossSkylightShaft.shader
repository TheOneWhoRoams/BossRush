Shader "BossRush/BossSkylightShaft"
{
    Properties
    {
        _Color ("Shaft Color", Color) = (1.0, 0.94, 0.78, 0.14)
        _Intensity ("Intensity", Float) = 1.0
        _TopFade ("Top Fade", Float) = 0.24
        _BottomFade ("Bottom Fade", Float) = 0.30
        _FresnelPower ("Fresnel Power", Float) = 2.2
        _DustSpeed ("Dust Speed", Float) = 0.35
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent+10"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "SkylightShaftForward"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Intensity;
                float _TopFade;
                float _BottomFade;
                float _FresnelPower;
                float _DustSpeed;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionHCS = TransformWorldToHClip(OUT.positionWS);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                // Soft vertical fade: zero hard edge at skylight top (uv.y = 1) and stone floor bottom (uv.y = 0)
                float safeBottom = max(0.04, _BottomFade);
                float safeTop = max(0.04, _TopFade);

                float bottomFade = smoothstep(0.02, safeBottom, IN.uv.y);
                bottomFade = bottomFade * bottomFade;

                float topFade = 1.0 - smoothstep(1.0 - safeTop, 0.99, IN.uv.y);
                topFade = topFade * topFade;

                float verticalFade = bottomFade * topFade;

                // Grazing-angle volumetric Fresnel dissolve so cone silhouette edges melt softly into air
                float3 normalWS = normalize(IN.normalWS);
                float3 viewDirWS = normalize(GetWorldSpaceViewDir(IN.positionWS));
                float ndotv = abs(dot(normalWS, viewDirWS));
                float edgeFade = pow(saturate(ndotv), max(0.1, _FresnelPower));

                // Natural brightness attenuation down from the skylight opening
                float heightAttenuation = lerp(0.70, 1.15, IN.uv.y);

                // Seamless periodic god-ray streaks + gentle downward drifting dust shimmer
                float angle = IN.uv.x * 6.2831853;
                float timeVal = _Time.y * _DustSpeed;

                float rayA = 0.5 + (0.5 * sin((angle * 5.0) + (IN.uv.y * 1.1) + (timeVal * 0.28)));
                float rayB = 0.5 + (0.5 * cos((angle * 9.0) - (IN.uv.y * 1.7) - (timeVal * 0.21)));
                float rayMod = lerp(0.76, 1.22, (rayA * 0.62) + (rayB * 0.38));

                float dustA = sin((angle * 13.0) + (IN.uv.y * 15.0) + (timeVal * 1.45));
                float dustB = cos((angle * 19.0) - (IN.uv.y * 11.0) + (timeVal * 1.95));
                float dustShimmer = 1.0 + ((dustA * dustB) * 0.14);

                float finalAlpha = saturate(_Color.a * verticalFade * edgeFade * heightAttenuation * rayMod * dustShimmer);
                half3 finalRgb = _Color.rgb * _Intensity;

                return half4(finalRgb, finalAlpha);
            }
            ENDHLSL
        }
    }
}
