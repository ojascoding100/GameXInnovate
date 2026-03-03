Shader "Custom/WallRunGrid"
{
    Properties
    {
        _GridColor ("Grid Color", Color) = (0, 1, 1, 1)
        _BaseColor ("Base Color", Color) = (0.1, 0.1, 0.1, 1)
        _GridThickness ("Grid Thickness", Range(0.01, 0.5)) = 0.05
        _GridScale ("Grid Scale", Float) = 10
        _ScrollSpeed ("Scroll Speed", Vector) = (0.1, 0.1, 0, 0)
        _PulseSpeed ("Pulse Speed", Float) = 2.0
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
                float3 worldPos : TEXCOORD1;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _GridColor;
                float4 _BaseColor;
                float _GridThickness;
                float _GridScale;
                float2 _ScrollSpeed;
                float _PulseSpeed;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.worldPos = TransformObjectToWorld(input.positionOS.xyz);
                return output;
            }

            float4 frag(Varyings input) : SV_Target
            {
                // Use World Position for UVs so the grid is seamless across scaled walls
                float2 gridUV = input.worldPos.xz + input.worldPos.xy; 
                gridUV = gridUV * _GridScale + (_Time.y * _ScrollSpeed);

                // Create the grid lines
                float2 grid = abs(frac(gridUV - 0.5) - 0.5);
                float lineThreshold = _GridThickness;
                float gridLine = smoothstep(lineThreshold, 0.0, min(grid.x, grid.y));

                // Add a pulse effect to the neon color
                float pulse = (sin(_Time.y * _PulseSpeed) * 0.5 + 0.5);
                float4 finalNeon = _GridColor * (1.0 + pulse * 2.0);

                // Blend base and neon
                float4 finalColor = lerp(_BaseColor, finalNeon, gridLine);

                return finalColor;
            }
            ENDHLSL
        }
    }
}