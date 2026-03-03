Shader "Custom/TechnicalCircuitWeapon"
{
    Properties
    {
        [HDR] _CoreColor ("Base Cylinder Color", Color) = (0, 0, 0, 1)
        
        [Header(Circuit Layer Blue)]
        [HDR] _BlueColor ("Blue Circuit Color", Color) = (0, 0.6, 1, 1)
        _BlueSpeed ("Blue Flow Speed", Float) = 0.5
        _BlueDensity ("Blue Density", Float) = 15.0
        
        [Header(Circuit Layer Red)]
        [HDR] _RedColor ("Red Circuit Color", Color) = (1, 0.1, 0.1, 1)
        _RedSpeed ("Red Flow Speed", Float) = -0.3
        _RedDensity ("Red Density", Float) = 25.0

        _GlowIntensity ("Glow Intensity", Range(1, 10)) = 3.0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        LOD 100

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS   : POSITION;
                float2 uv           : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS   : SV_POSITION;
                float2 uv           : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _CoreColor;
                float4 _BlueColor;
                float4 _RedColor;
                float _BlueSpeed;
                float _RedSpeed;
                float _BlueDensity;
                float _RedDensity;
                float _GlowIntensity;
            CBUFFER_END

            // Helper function to create a "Circuit" grid look
            float CircuitGrid(float2 uv, float density, float speed)
            {
                float time = _Time.y * speed;
                // Create a blocky grid by snapping the UVs
                float2 gridUV = frac(uv * density + time);
                
                // Draw horizontal and vertical lines (90-degree angles)
                float hLine = smoothstep(0.02, 0.0, abs(gridUV.y - 0.5));
                float vLine = smoothstep(0.02, 0.0, abs(gridUV.x - 0.5));
                
                // Randomly mask parts of the lines to look like "Traces"
                float noise = frac(sin(dot(floor(uv * density), float2(12.9898, 78.233))) * 43758.5453);
                return (hLine + vLine) * step(0.6, noise);
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            float4 frag(Varyings input) : SV_Target
            {
                // --- Base Black Background ---
                float3 finalRGB = _CoreColor.rgb;

                // --- Circuit Animations ---
                // Blue Trace Layer
                float blueTraces = CircuitGrid(input.uv, _BlueDensity, _BlueSpeed);
                
                // Red Trace Layer (with slight UV offset for variation)
                float redTraces = CircuitGrid(input.uv + 0.33, _RedDensity, _RedSpeed);

                // --- Pulse Effect ---
                float pulse = (sin(_Time.y * 2.0) * 0.5 + 0.5);

                // Apply Layers
                finalRGB += _BlueColor.rgb * blueTraces * (1.0 + pulse * 0.5);
                finalRGB += _RedColor.rgb * redTraces * (1.0 + pulse * 0.8);

                // Intensity for Bloom
                finalRGB *= _GlowIntensity;

                return float4(finalRGB, 1.0);
            }
            ENDHLSL
        }
    }
}