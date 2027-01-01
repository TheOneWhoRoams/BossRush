Shader "BossRush/WardenAlpineSky"
{
    Properties
    {
        _ZenithColor ("Zenith Color", Color) = (0.14, 0.34, 0.62, 1)
        _MidSkyColor ("Mid Sky Color", Color) = (0.42, 0.66, 0.86, 1)
        _HorizonColor ("Horizon Mist Color", Color) = (0.78, 0.86, 0.93, 1)
        _GroundColor ("Below Horizon Color", Color) = (0.36, 0.43, 0.52, 1)
        _SunColor ("Sun Halo Color", Color) = (1.0, 0.97, 0.88, 1)
        _SunDir ("Sun Direction", Vector) = (0.48, 0.62, -0.62, 0)
        _HorizonSharpness ("Horizon Blend", Range(0.5, 6.0)) = 2.2
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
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
                half4 _ZenithColor;
                half4 _MidSkyColor;
                half4 _HorizonColor;
                half4 _GroundColor;
                half4 _SunColor;
                float4 _SunDir;
                half _HorizonSharpness;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.dir = input.positionOS.xyz;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 d = normalize(input.dir);
                float h = d.y;

                half3 skyCol;
                if (h >= 0.0)
                {
                    float t1 = pow(saturate(h), 0.45);
                    float t2 = pow(saturate(h), 1.15);
                    skyCol = lerp(_HorizonColor.rgb, _MidSkyColor.rgb, t1);
                    skyCol = lerp(skyCol, _ZenithColor.rgb, t2);
                }
                else
                {
                    float g = pow(saturate(-h), 0.55);
                    skyCol = lerp(_HorizonColor.rgb, _GroundColor.rgb, g);
                }

                // Crisp high-altitude sun disc + soft atmospheric scatter halo
                float3 sunDir = normalize(_SunDir.xyz);
                float sunDot = saturate(dot(d, sunDir));
                float sunHalo = pow(sunDot, 10.0) * 0.28 + pow(sunDot, 64.0) * 0.45;
                float sunDisc = smoothstep(0.9985, 0.9994, sunDot) * 1.35;

                // Subtle alpine high-altitude wispy cloud band
                float cloudWave = sin(d.x * 5.0 + d.z * 3.2) * cos(d.z * 4.4 - d.x * 2.1);
                float cloudMask = smoothstep(0.06, 0.32, h) * (1.0 - smoothstep(0.32, 0.68, h));
                float cloudBand = saturate(cloudWave * 0.5 + 0.5) * cloudMask * 0.14;

                skyCol = skyCol + (_SunColor.rgb * (sunHalo + sunDisc)) + (half3(0.94, 0.97, 1.0) * cloudBand);
                return half4(skyCol, 1.0);
            }
            ENDHLSL
        }
    }
}
