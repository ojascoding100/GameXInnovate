Shader "Custom/CheckpointGlow"
{
    Properties
    {
        [HDR] _GlowColor ("Glow Color", Color) = (0, 1, 0, 1)
        _FresnelPower ("Fresnel Power", Range(0.1, 5.0)) = 2.0
        _PulseSpeed ("Pulse Speed", Float) = 1.5
        _PulseStrength ("Pulse Strength", Range(0, 1)) = 0.5
    }

    SubShader
    {
        // Transparent queue so we can see through the center
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        LOD 100
        ZWrite Off
        Blend One One // Additive blending for a "light" effect

        Pass
        {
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
                float4 positionCS : SV_POSITION;
                float3 worldNormal : TEXCOORD0;
                float3 viewDir : TEXCOORD1;
                float3 worldPos : TEXCOORD2;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _GlowColor;
                float _FresnelPower;
                float _PulseSpeed;
                float _PulseStrength;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = posInputs.positionCS;
                output.worldNormal = TransformObjectToWorldNormal(input.normalOS);
                output.viewDir = GetWorldSpaceViewDir(posInputs.positionWS);
                output.worldPos = posInputs.positionWS;
                return output;
            }

            float4 frag(Varyings input) : SV_Target
            {
                float3 normal = normalize(input.worldNormal);
                float3 viewDir = normalize(input.viewDir);

                // Fresnel effect: 1.0 at edges, 0.0 at center
                float fresnel = pow(1.0 - saturate(dot(normal, viewDir)), _FresnelPower);

                // Vertical Pulse Effect
                float pulse = sin(input.worldPos.y * 10.0 - _Time.y * _PulseSpeed) * _PulseStrength;
                
                // Combine Fresnel with the pulse
                float alpha = fresnel + (fresnel * pulse);

                return _GlowColor * alpha;
            }
            ENDHLSL
        }
    }
}