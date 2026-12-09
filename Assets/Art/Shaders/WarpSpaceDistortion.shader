Shader "Pulsar/Warp Space Distortion"
{
    Properties
    {
        _WarpStrength("Bend Distance", Float) = 0.5
        _WarpProgress("Arrival Progress", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off
        ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Name "WarpRefraction"
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D_X(_CameraSortingLayerTexture);
            SAMPLER(sampler_CameraSortingLayerTexture);
            CBUFFER_START(UnityPerMaterial)
                float _WarpStrength;
                float _WarpProgress;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 screenPosition : TEXCOORD0;
                float2 uv : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
            };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.screenPosition = ComputeScreenPos(output.positionCS);
                output.uv = input.uv;
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = input.uv * 2.0 - 1.0;
                float radius = length(p);
                clip(1.0 - radius);
                // Local +Y points toward the nose: keep only the forward half.
                clip(p.y);
                float fade = 1.0 - saturate(_WarpProgress);
                float edge = 1.0 - smoothstep(0.65, 1.0, radius);
                edge *= smoothstep(0.0, 0.18, p.y);
                float wave = sin(radius * 24.0 - _Time.y * 18.0);
                float bow = exp(-pow((radius - 0.65) * 9.0, 2.0));
                float2 radial = p / max(radius, 0.01);
                // Water-like bow waves ahead of the ship.
                float2 bend = radial * (wave * 0.3 + bow);
                float3 bendWS = TransformObjectToWorldDir(float3(bend, 0), false);
                bendWS /= max(length(TransformObjectToWorldDir(float3(1, 0, 0), false)), 0.001);
                float3 displacedWS = input.positionWS + bendWS *
                    (_WarpStrength * fade * edge);
                float4 displacedScreen = ComputeScreenPos(TransformWorldToHClip(displacedWS));
                float2 screenUV = displacedScreen.xy / displacedScreen.w;
                float2 halfPixel = 0.5 / _ScaledScreenParams.xy;
                screenUV = clamp(screenUV, halfPixel, 1.0 - halfPixel);
                half3 background = SAMPLE_TEXTURE2D_X(_CameraSortingLayerTexture,
                    sampler_CameraSortingLayerTexture, screenUV).rgb;
                // A faint bow shimmer keeps the ripple readable against dark space.
                background += half3(0.035, 0.085, 0.12) * bow * fade;
                return half4(background, edge * fade);
            }
            ENDHLSL
        }
    }
}
