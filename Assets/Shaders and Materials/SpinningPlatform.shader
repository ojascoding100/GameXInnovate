Shader "Custom/SpinningPlatform"
{
    Properties
    {
        [HDR] _BaseColor ("Base Color", Color) = (0.1, 0.1, 0.1, 1)
        [HDR] _EdgeColor ("Neon Accent Color", Color) = (0, 1, 0.5, 1)
        _LineFrequency ("Line Density", Float) = 15.0
        _LineGlow ("Glow Strength", Range(1, 10)) = 2.0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        LOD 100

        Pass
        {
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
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _EdgeColor;
                float _LineFrequency;
                float _LineGlow;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            float4 frag(Varyings input) : SV_Target
            {
                // Create a static "Circuit" or "Stripe" grid based on UVs
                // This will naturally "spin" with the object without needing internal animation
                float grid = sin(input.uv.x * _LineFrequency) * sin(input.uv.y * _LineFrequency);
                grid = smoothstep(0.7, 0.8, grid);

                // Mix the base dark material with the neon accents
                float3 finalColor = lerp(_BaseColor.rgb, _EdgeColor.rgb * _LineGlow, grid);

                return float4(finalColor, 1.0);
            }
            ENDHLSL
        }
    }
}