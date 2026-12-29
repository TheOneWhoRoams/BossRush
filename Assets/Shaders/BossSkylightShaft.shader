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
                half3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Intensity;
                half _TopFade;
                half _BottomFade;
                half _FresnelPower;
                float _DustSpeed;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionHCS = TransformWorldToHClip(OUT.positionWS);
                OUT.normalWS = half3(TransformObjectToWorldNormal(IN.normalOS));
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half uvY = (half)IN.uv.y;

                // Soft vertical fade: zero hard edge at skylight top (uv.y = 1) and stone floor bottom (uv.y = 0)
                half safeBottom = max((half)0.04, _BottomFade);
                half safeTop = max((half)0.04, _TopFade);

                half bottomFade = smoothstep((half)0.02, safeBottom, uvY);
                bottomFade = bottomFade * bottomFade;

                half topFade = (half)1.0 - smoothstep((half)1.0 - safeTop, (half)0.99, uvY);
                topFade = topFade * topFade;

                half verticalFade = bottomFade * topFade;

                // Grazing-angle volumetric Fresnel dissolve so cone silhouette edges melt softly into air
                half3 normalWS = normalize(IN.normalWS);
                half3 viewDirWS = half3(normalize(GetWorldSpaceViewDir(IN.positionWS)));
                half ndotv = max((half)0.0001, saturate(abs(dot(normalWS, viewDirWS))));
                half edgeFade = pow(ndotv, max((half)0.1, _FresnelPower));

                // Natural brightness attenuation down from the skylight opening
                half heightAttenuation = lerp((half)0.70, (half)1.15, uvY);

                // Seamless periodic god-ray streaks + gentle downward drifting dust shimmer
                float angle = IN.uv.x * 6.2831853;
                float timeVal = _Time.y * _DustSpeed;

                half rayA = (half)0.5 + ((half)0.5 * (half)sin((angle * 5.0) + (IN.uv.y * 1.1) + (timeVal * 0.28)));
                half rayB = (half)0.5 + ((half)0.5 * (half)cos((angle * 9.0) - (IN.uv.y * 1.7) - (timeVal * 0.21)));
                half rayMod = lerp((half)0.76, (half)1.22, (rayA * (half)0.62) + (rayB * (half)0.38));

                half dustA = (half)sin((angle * 13.0) + (IN.uv.y * 15.0) + (timeVal * 1.45));
                half dustB = (half)cos((angle * 19.0) - (IN.uv.y * 11.0) + (timeVal * 1.95));
                half dustShimmer = (half)1.0 + ((dustA * dustB) * (half)0.14);

                half finalAlpha = saturate(_Color.a * verticalFade * edgeFade * heightAttenuation * rayMod * dustShimmer);
                half3 finalRgb = _Color.rgb * _Intensity;

                return half4(finalRgb, finalAlpha);
            }
            ENDHLSL
        }
    }
}
