Shader "Custom/GrappleHook"
{
    Properties
    {
        [HDR] _BeamColor ("Beam Core Color", Color) = (0, 1, 0.8, 1) // Cyan/Turquoise
        [HDR] _PulseColor ("Pulse Accent Color", Color) = (1, 1, 1, 1)  // White/Bright
        _FlowSpeed ("Energy Flow Speed", Float) = 10.0
        _CoilFrequency ("Coil Density", Float) = 20.0
        _BeamWidth ("Fresnel Width", Range(0.1, 1.0)) = 0.5
    }

    SubShader
    {
        // Trailing glow effect requires transparent sorting
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        LOD 100
        Blend One One // Additive Blending for maximum glow
        ZWrite Off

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
                float4 color        : COLOR; // Pulls from Line Renderer gradient
            };

            struct Varyings
            {
                float4 positionCS   : SV_POSITION;
                float2 uv           : TEXCOORD0;
                float4 color        : COLOR;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _BeamColor;
                float4 _PulseColor;
                float _FlowSpeed;
                float _CoilFrequency;
                float _BeamWidth;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            float4 frag(Varyings input) : SV_Target
            {
                float time = _Time.y;
                
                // --- Energy Flow & Coiling ---
                // We generate a pulsing 'coil' along the line's length (input.uv.x)
                float flow = _Time.y * _FlowSpeed;
                float coil = sin((input.uv.x * _CoilFrequency) - flow);
                coil = smoothstep(0.4, 0.6, coil * 0.5 + 0.5); // Sharp, clean lines

                // --- Beam Core (Fresnel/Edges) ---
                // input.uv.y is the width of the line renderer. 
                // We use this to make the edges brighter than the center.
                float edgeGlow = smoothstep(_BeamWidth, 1.0, abs(input.uv.y - 0.5) * 2.0);

                // --- Combining Effects ---
                // Base beam (with edge glow)
                float3 coreBeam = _BeamColor.rgb * edgeGlow * input.color.rgb;
                
                // Scrolling Pulse (White accent that "travels" down the beam)
                float3 pulseData = _PulseColor.rgb * coil * 0.8;

                // Combine layers (Additive)
                float3 finalRGB = coreBeam + pulseData;

                // Intensity for Bloom (Make it VERY bright to trigger Bloom)
                finalRGB *= 2.5;

                return float4(finalRGB, 1.0);
            }
            ENDHLSL
        }
    }
}