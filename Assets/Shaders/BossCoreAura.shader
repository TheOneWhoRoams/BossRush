Shader "BossRush/BossCoreAura"
{
    Properties
    {
        [HDR] _AuraColor ("Aura Color", Color) = (1.0, 0.14, 0.48, 1.0)
        _Falloff ("Radial Falloff", Float) = 2.0
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent+10"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "BossCoreAuraForward"
            Tags { "LightMode" = "UniversalForward" }

            Blend One One
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _AuraColor;
                half _Falloff;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionHCS = TransformWorldToHClip(OUT.positionWS);
                OUT.normalWS = half3(TransformObjectToWorldNormal(IN.normalOS));
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half3 normalWS = normalize(IN.normalWS);
                half3 viewDirWS = half3(normalize(GetWorldSpaceViewDir(IN.positionWS)));
                half ndv = max((half)0.0001, saturate(dot(normalWS, viewDirWS)));
                half glow = pow(ndv, max((half)0.15, _Falloff));
                return half4(_AuraColor.rgb * glow, (half)1.0);
            }
            ENDHLSL
        }
    }
}
