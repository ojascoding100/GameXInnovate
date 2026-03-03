Shader "Custom/BlockShader"
{
    Properties
    {
        [HDR] _BaseColor("Glow Color", Color) = (0, 1, 1, 1)
        _ScanSpeed("Scan Speed", Float) = 2.0
        _ScanTiling("Scan Tiling", Float) = 10.0
        _FresnelPower("Rim Glow Power", Range(0.1, 10)) = 3.0
        _PulseSpeed("Pulse Speed", Float) = 1.5
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        LOD 100

        Pass
        {
            Name "ForwardLit"
            Blend One One 
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            
            // Standard URP includes
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
            };

            float4 _BaseColor;
            float _ScanSpeed;
            float _ScanTiling;
            float _FresnelPower;
            float _PulseSpeed;

            Varyings vert (Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                
                // Fixed Identifier
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                
                return output;
            }

            half4 frag (Varyings input) : SV_Target
            {
                float3 viewDir = normalize(GetWorldSpaceViewDir(input.positionWS));
                float fresnel = pow(1.0 - saturate(dot(normalize(input.normalWS), viewDir)), _FresnelPower);

                float scan = sin(input.positionWS.y * _ScanTiling - _Time.y * _ScanSpeed) * 0.5 + 0.5;
                scan = pow(scan, 10); 

                float pulse = lerp(0.5, 1.0, sin(_Time.y * _PulseSpeed) * 0.5 + 0.5);

                float finalAlpha = (fresnel + scan) * pulse;
                return _BaseColor * finalAlpha;
            }
            ENDHLSL
        }
    }
}