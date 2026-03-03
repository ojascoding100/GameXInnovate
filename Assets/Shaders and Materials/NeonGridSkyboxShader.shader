Shader "Custom/NeonGridSkybox"
{
    Properties
    {
        [HDR] _TintColor ("Sky Tint", Color) = (0.02, 0.02, 0.05, 1)
        [HDR] _GridColor ("Grid Neon Color", Color) = (1, 0, 1, 1)
        _GridFrequency ("Grid Density", Float) = 20.0
        _HorizonOffset ("Horizon Height", Float) = 0.5
        [HDR] _BloomBoost ("Bloom Multiplier", Range(1, 10)) = 3.0
    }

    SubShader
    {
        Tags { "RenderType"="Background" "Queue"="Background" "RenderPipeline"="UniversalPipeline" }
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 uv : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _TintColor;
                float4 _GridColor;
                float _GridFrequency;
                float _HorizonOffset;
                float _BloomBoost;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                // Standard skybox transformation
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            float4 frag(Varyings input) : SV_Target
            {
                // Normalize the UV to get a clean direction vector
                float3 dir = normalize(input.uv);
                
                // --- Dark Void Base ---
                float3 finalColor = _TintColor.rgb;

                // --- Procedural Grid (Shape Agnostic) ---
                // We use sin/cos of the direction vector to generate lines that wrap
                // perfectly around the sphere without texture stretching.
                float gridX = sin(dir.x * _GridFrequency);
                float gridY = sin((dir.y + _HorizonOffset) * _GridFrequency);
                float gridZ = sin(dir.z * _GridFrequency);
                
                float gridLines = gridX * gridY * gridZ;
                gridLines = smoothstep(0.85, 0.95, gridLines); // Sharpen the lines

                // --- Combine and Bloom Boost ---
                // Only the grid lines get the massive color boost to trigger Bloom
                float3 neonAccents = _GridColor.rgb * gridLines * _BloomBoost;
                finalColor += neonAccents;

                return float4(finalColor, 1.0);
            }
            ENDHLSL
        }
    }
}