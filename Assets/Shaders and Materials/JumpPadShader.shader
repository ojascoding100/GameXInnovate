Shader "Custom/JumpPadShader"
{
    Properties
    {
        [HDR] _BaseColor ("Base Color", Color) = (0, 0.5, 1, 1)
        [HDR] _StripeColor ("Stripe Color", Color) = (1, 1, 1, 1)
        _ScrollSpeed ("Scroll Speed", Float) = 2.0
        _StripeDensity ("Stripe Density", Float) = 10.0
        _PulseSpeed ("Pulse Speed", Float) = 4.0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        LOD 100

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            
            // Standard URP includes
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
                float4 _BaseColor;
                float4 _StripeColor;
                float _ScrollSpeed;
                float _StripeDensity;
                float _PulseSpeed;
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
                // Create a scrolling effect on the Y axis
                float time = _Time.y * _ScrollSpeed;
                float pattern = frac((input.uv.y * _StripeDensity) - time);

                // Use a smoothstep to create clean, sharp stripes
                float stripeMask = smoothstep(0.45, 0.5, pattern) - smoothstep(0.95, 1.0, pattern);
                
                // Pulsing glow intensity
                float pulse = (sin(_Time.y * _PulseSpeed) * 0.5 + 0.5);
                
                // Combine colors
                float3 finalRGB = lerp(_BaseColor.rgb, _StripeColor.rgb * (1.0 + pulse), stripeMask);
                
                return float4(finalRGB, 1.0);
            }
            ENDHLSL
        }
    }
}